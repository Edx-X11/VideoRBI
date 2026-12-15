/*
MIT License

Copyright (c) 2020 Merlin
Modifications Copyright (c) 2022 Texel

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
*/

using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UdonSharpEditor;
using UnityEngine;
using VRC.SDK3.Components.Video;
using VRC.SDK3.Video.Components;
using VRC.SDKBase;
using VRC.Udon;

namespace RBI.Video.Internal
{
    /// <summary>
    /// Allows people to put in links to YouTube videos and other supported video services and have links just work
    /// Hooks into VRC's video player URL resolve callback and uses the VRC installation of YouTubeDL to resolve URLs in the editor.
    /// </summary>
    public static class EditorUrlResolver
    {
        private static string _youtubeDLPath = "";
        private static HashSet<System.Diagnostics.Process> _runningYtdlProcesses = new HashSet<System.Diagnostics.Process>();
        private static readonly Dictionary<System.Diagnostics.Process, System.Text.StringBuilder> _errors = new Dictionary<System.Diagnostics.Process, System.Text.StringBuilder>();
        private static string _version;

        /// <summary>How long yt-dlp may take before it's stopped and the link counts as failed.</summary>
        private const float TimeoutSeconds = 20f;
        private static HashSet<MonoBehaviour> _registeredBehaviours = new HashSet<MonoBehaviour>();
        private static Action _undoHook;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void SetupURLResolveCallback()
        {
            EditorApplication.playModeStateChanged -= PlayModeChanged;
            EditorApplication.playModeStateChanged += PlayModeChanged;

            // If another script has hooked StartResolveURLCoroutine (like USharpVideo's resolver), keep using it,
            // but check the links it returns so livestreams get a clear message instead of a Unity player error.
            var otherResolver = VRCUnityVideoPlayer.StartResolveURLCoroutine;
            if (otherResolver != null)
            {
                VRCUnityVideoPlayer.StartResolveURLCoroutine = (url, resolution, videoPlayer, urlResolvedCallback, errorCallback) =>
                {
                    // The other tool gets the same 20 s as our own yt-dlp: if it never answers, the player shows an
                    // error instead of waiting forever. Whichever comes first (its answer or the timeout) wins; a
                    // late answer is dropped.
                    var pending = new Pending();
                    string original = url == null ? "" : url.ToString();
                    otherResolver(url, resolution, videoPlayer,
                        resolvedURL =>
                        {
                            if (pending.done || videoPlayer == null) return;
                            pending.done = true;
                            try { PassOn(original, resolvedURL, videoPlayer, urlResolvedCallback); }
                            catch (Exception e) { Debug.LogWarning($"[<color=#A7D147>VideoRBI YTDL</color>] Couldn't hand the link to the player: {e.Message}"); }
                        },
                        error =>
                        {
                            if (pending.done || videoPlayer == null) return;
                            pending.done = true;
                            try { errorCallback(error); }
                            catch (Exception e) { Debug.LogWarning($"[<color=#A7D147>VideoRBI YTDL</color>] Couldn't pass the error to the player: {e.Message}"); }
                        });
                    var behaviour = videoPlayer as MonoBehaviour;
                    if (!pending.done && behaviour != null && behaviour.isActiveAndEnabled)
                    {
                        behaviour.StartCoroutine(OtherResolverTimeout(pending, videoPlayer, errorCallback));
                        _registeredBehaviours.Add(behaviour);
                    }
                };
                _undoHook = () => VRCUnityVideoPlayer.StartResolveURLCoroutine = otherResolver;
                return;
            }

            string[] splitPath = Application.persistentDataPath.Split('/', '\\');
            _youtubeDLPath = string.Join("\\", splitPath.Take(splitPath.Length - 2)) + "\\VRChat\\VRChat\\Tools\\yt-dlp.exe";

            if (!File.Exists(_youtubeDLPath))
            {
                _youtubeDLPath = string.Join("\\", splitPath.Take(splitPath.Length - 2)) + "\\VRChat\\VRChat\\Tools\\youtube-dl.exe";
            }

            if (!File.Exists(_youtubeDLPath))
            {
                Debug.LogWarning("[<color=#A7D147>VideoRBI YTDL</color>] Unable to find VRC YouTube-DL or YT-DLP installation, URLs will not be resolved in editor test your videos in game.");
                return;
            }

            VRCUnityVideoPlayer.StartResolveURLCoroutine = ResolveURLCallback;
            _undoHook = () => VRCUnityVideoPlayer.StartResolveURLCoroutine = null;
        }

        /// <summary>
        /// Cleans up any remaining YTDL processes from this play.
        /// In some cases VRC's YTDL has hung indefinitely eating CPU so this is a precaution against that potentially happening.
        /// </summary>
        /// <param name="change"></param>
        private static void PlayModeChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode)
            {
                foreach (var process in _runningYtdlProcesses)
                {
                    // Stop it, not Close: Close only lets go of the handle and leaves yt-dlp running.
                    StopYtdl(process);
                    try { process.Dispose(); } catch (Exception) { }
                }

                _runningYtdlProcesses.Clear();
                lock (_errors) _errors.Clear();

                // Apparently the URLResolveCoroutine will run after this method in some cases magically. So don't because the process will throw an exception.
                foreach (MonoBehaviour behaviour in _registeredBehaviours)
                    behaviour.StopAllCoroutines();

                _registeredBehaviours.Clear();

                // Put the hook back as it was, so the next Play doesn't stack another one on top
                // (matters when domain reload on entering Play mode is turned off).
                _undoHook?.Invoke();
                _undoHook = null;
            }
        }

        private static void ResolveURLCallback(VRCUrl url, int resolution, UnityEngine.Object videoPlayer, Action<string> urlResolvedCallback, Action<VideoError> errorCallback)
        {
            // Broken for some unknown reason, when multiple rate limits fire off, only fires the first callback.
            //if ((System.DateTime.UtcNow - lastRequestTime).TotalSeconds < 5.0)
            //{
            //    Debug.LogWarning("Rate limited " + videoPlayer, videoPlayer);
            //    errorCallback(VideoError.RateLimited);
            //    return;
            //}

            string link = url == null ? "" : url.ToString();
            // A quote would end the link inside the command line and let the rest be read as more yt-dlp options.
            if (link.IndexOf('"') >= 0 || link.IndexOf('\n') >= 0 || link.IndexOf('\r') >= 0)
            {
                Debug.LogWarning("[<color=#A7D147>VideoRBI YTDL</color>] That link has a quote mark (\") or a line break in it, so it wasn't passed to yt-dlp. Check the link and try again.", videoPlayer);
                errorCallback(VideoError.InvalidURL);
                return;
            }

            var ytdlProcess = new System.Diagnostics.Process();

            ytdlProcess.StartInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
            ytdlProcess.StartInfo.CreateNoWindow = true;
            ytdlProcess.StartInfo.UseShellExecute = false;
            ytdlProcess.StartInfo.RedirectStandardOutput = true;
            ytdlProcess.StartInfo.RedirectStandardError = true;   // why it failed: bot check, 403, bad link...
            ytdlProcess.StartInfo.FileName = _youtubeDLPath;
            ytdlProcess.StartInfo.Arguments = $"--no-cache-dir --rm-cache-dir -f \"mp4[height<=?{resolution}][protocol=https]/best[height<=?{resolution}][protocol=https]\" --get-url \"{link}\"";

            Debug.Log($"[<color=#A7D147>VideoRBI YTDL</color>] Attempting to resolve URL '{url}'");

            var errors = new System.Text.StringBuilder();
            lock (_errors) _errors[ytdlProcess] = errors;
            // Read stderr as it comes (a full, unread pipe would stall yt-dlp).
            ytdlProcess.ErrorDataReceived += (sender, e) => { if (e.Data != null) lock (errors) errors.AppendLine(e.Data); };

            ytdlProcess.Start();
            ytdlProcess.BeginErrorReadLine();
            _runningYtdlProcesses.Add(ytdlProcess);

            ((MonoBehaviour)videoPlayer).StartCoroutine(URLResolveCoroutine(url.ToString(), ytdlProcess, videoPlayer, urlResolvedCallback, errorCallback));

            _registeredBehaviours.Add((MonoBehaviour)videoPlayer);
        }

        /// <summary>Whether a link request has been answered (by the other tool, or by our timeout).</summary>
        private class Pending { public bool done; }

        private static IEnumerator OtherResolverTimeout(Pending pending, UnityEngine.Object videoPlayer, Action<VideoError> errorCallback)
        {
            yield return new WaitForSecondsRealtime(TimeoutSeconds);
            if (pending.done || videoPlayer == null)
                yield break;
            pending.done = true;
            Debug.LogWarning($"[<color=#A7D147>VideoRBI YTDL</color>] Another tool (e.g. USharpVideo) didn't return a link in {TimeoutSeconds:0} s", videoPlayer);
            try { errorCallback(VideoError.Unknown); }
            catch (Exception e) { Debug.LogWarning($"[<color=#A7D147>VideoRBI YTDL</color>] Couldn't pass the error to the player: {e.Message}"); }
        }

        private static IEnumerator URLResolveCoroutine(string originalUrl, System.Diagnostics.Process ytdlProcess, UnityEngine.Object videoPlayer, Action<string> urlResolvedCallback, Action<VideoError> errorCallback)
        {
            float start = Time.realtimeSinceStartup;
            while (!ytdlProcess.HasExited)
            {
                if (Time.realtimeSinceStartup - start > TimeoutSeconds)
                {
                    StopYtdl(ytdlProcess);
                    try { ytdlProcess.Dispose(); } catch (Exception) { }
                    _runningYtdlProcesses.Remove(ytdlProcess);
                    lock (_errors) _errors.Remove(ytdlProcess);
                    Debug.LogWarning($"[<color=#A7D147>VideoRBI YTDL</color>] yt-dlp took too long on '{originalUrl}' (over {TimeoutSeconds:0} seconds), so it was stopped. {VersionNote()}", videoPlayer);
                    errorCallback(VideoError.Unknown);
                    yield break;
                }
                yield return new WaitForSeconds(0.1f);
            }

            _runningYtdlProcesses.Remove(ytdlProcess);

            string resolvedURL = ytdlProcess.StandardOutput.ReadLine();
            ytdlProcess.WaitForExit();   // lets the last stderr lines arrive
            System.Text.StringBuilder sb;
            lock (_errors)
            {
                _errors.TryGetValue(ytdlProcess, out sb);
                _errors.Remove(ytdlProcess);
            }
            string stderr = "";
            if (sb != null)
                lock (sb) stderr = sb.ToString();
            ytdlProcess.Dispose();

            // If a URL fails to resolve, yt-dlp writes why to stderr and nothing to stdout
            if (string.IsNullOrEmpty(resolvedURL))
            {
                Debug.LogWarning($"[<color=#A7D147>VideoRBI YTDL</color>] Couldn't resolve '{originalUrl}': {Reason(stderr)} {VersionNote()}", videoPlayer);
                errorCallback(VideoError.InvalidURL);
            }
            else
                PassOn(originalUrl, resolvedURL, videoPlayer, urlResolvedCallback);
        }

        /// <summary>
        /// Hands a resolved link to the player, unless it's a livestream: Unity's video player can't play those
        /// (Windows reports error 0xc00d36c4), so say why in the Console and on the player instead.
        /// The resolved link isn't logged in full because it holds the viewer's IP address.
        /// </summary>
        private static void PassOn(string originalUrl, string resolvedURL, UnityEngine.Object videoPlayer, Action<string> urlResolvedCallback)
        {
            if (IsStreamLink(resolvedURL))
            {
                Debug.LogWarning($"[<color=#A7D147>VideoRBI</color>] '{originalUrl}' is a livestream. Unity's Play mode can't play livestreams: " +
                                 "in VRChat they play on the Stream (AVPro) player. Use VRChat SDK > Build & Test to try it.", videoPlayer);
                ShowOnPlayer(videoPlayer);
                return;
            }

            Debug.Log($"[<color=#A7D147>VideoRBI YTDL</color>] Resolved '{originalUrl}' (video from {HostOf(resolvedURL)})");
            urlResolvedCallback(resolvedURL);
        }

        /// <summary>
        /// The first "ERROR:" line yt-dlp printed (or its last line), with any links and IP addresses taken out:
        /// they can hold the viewer's IP. So "Sign in to confirm you're not a bot", "HTTP Error 403" and a bad link
        /// each read as what they are.
        /// </summary>
        internal static string Reason(string stderr)
        {
            if (string.IsNullOrEmpty(stderr))
                return "yt-dlp gave no reason.";
            string[] lines = stderr.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            string line = lines.FirstOrDefault(l => l.TrimStart().StartsWith("ERROR:")) ?? lines.LastOrDefault() ?? "";
            line = System.Text.RegularExpressions.Regex.Replace(line, @"https?://\S+", "<link>");
            line = System.Text.RegularExpressions.Regex.Replace(line, @"\b\d{1,3}(\.\d{1,3}){3}\b", "<ip>");
            line = System.Text.RegularExpressions.Regex.Replace(line, @"\b[0-9a-fA-F]{1,4}(:[0-9a-fA-F]{0,4}){4,7}\b", "<ip>");
            return line.Trim();
        }

        /// <summary>
        /// Stops a yt-dlp run. On Windows yt-dlp.exe is a launcher that starts a second copy of itself,
        /// and Kill() only stops the launcher, so the copy doing the work carried on until it gave up by itself.
        /// taskkill /T stops the launcher and everything it started; Kill() stays as the fallback.
        /// </summary>
        private static void StopYtdl(System.Diagnostics.Process process)
        {
            try
            {
                if (process.HasExited)
                    return;
                if (Application.platform == RuntimePlatform.WindowsEditor)
                {
                    using (var taskkill = new System.Diagnostics.Process())
                    {
                        taskkill.StartInfo.FileName = Path.Combine(Environment.SystemDirectory, "taskkill.exe");
                        taskkill.StartInfo.Arguments = $"/PID {process.Id} /T /F";
                        taskkill.StartInfo.UseShellExecute = false;
                        taskkill.StartInfo.CreateNoWindow = true;
                        taskkill.Start();
                        taskkill.WaitForExit(3000);
                    }
                }
            }
            catch (Exception) { }
            try { if (!process.HasExited) process.Kill(); } catch (Exception) { }
        }

        /// <summary>yt-dlp's version, asked once per session, so a failure shows whether VRChat's copy is out of date.</summary>
        private static string VersionNote()
        {
            if (_version == null)
            {
                _version = "unknown";
                try
                {
                    using (var p = new System.Diagnostics.Process())
                    {
                        p.StartInfo.FileName = _youtubeDLPath;
                        p.StartInfo.Arguments = "--version";
                        p.StartInfo.UseShellExecute = false;
                        p.StartInfo.CreateNoWindow = true;
                        p.StartInfo.RedirectStandardOutput = true;
                        p.Start();
                        string v = p.StandardOutput.ReadLine();
                        if (!p.WaitForExit(5000)) StopYtdl(p);
                        if (!string.IsNullOrEmpty(v)) _version = v.Trim();
                    }
                }
                catch (Exception) { }
            }
            return $"VRChat's yt-dlp is {_version}. It updates itself when VRChat starts; a YouTube outage is fixed on VRChat's side, not by replacing it.";
        }

        private static bool IsStreamLink(string url)
        {
            if (string.IsNullOrEmpty(url))
                return false;
            string lower = url.ToLowerInvariant();
            return lower.Contains("yt_live_broadcast") || lower.Contains("/manifest/hls_") || lower.Contains(".m3u8");
        }

        private static string HostOf(string url)
        {
            return Uri.TryCreate(url, UriKind.Absolute, out Uri uri) ? uri.Host : "an unknown host";
        }

        /// <summary>Tells the VideoRBI source on this video player, so its controls show the reason.</summary>
        private static void ShowOnPlayer(UnityEngine.Object videoPlayer)
        {
            var component = videoPlayer as Component;
            if (component == null)
                return;

            foreach (UdonBehaviour behaviour in component.GetComponents<UdonBehaviour>())
            {
                if (UdonSharpEditorUtility.GetUdonSharpBehaviourType(behaviour) == typeof(VideoSource))
                    behaviour.SendCustomEvent(nameof(VideoSource._EditorStreamLink));
            }
        }
    }
}