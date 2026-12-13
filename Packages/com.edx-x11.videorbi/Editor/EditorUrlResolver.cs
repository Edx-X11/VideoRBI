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
                    otherResolver(url, resolution, videoPlayer,
                        resolvedURL => PassOn(url.ToString(), resolvedURL, videoPlayer, urlResolvedCallback), errorCallback);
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
                    if (!process.HasExited)
                    {
                        //Debug.Log("Closing YTDL process");
                        process.Close();
                    }
                }

                _runningYtdlProcesses.Clear();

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

            var ytdlProcess = new System.Diagnostics.Process();

            ytdlProcess.StartInfo.WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden;
            ytdlProcess.StartInfo.CreateNoWindow = true;
            ytdlProcess.StartInfo.UseShellExecute = false;
            ytdlProcess.StartInfo.RedirectStandardOutput = true;
            ytdlProcess.StartInfo.FileName = _youtubeDLPath;
            ytdlProcess.StartInfo.Arguments = $"--no-check-certificate --no-cache-dir --rm-cache-dir -f \"mp4[height<=?{resolution}][protocol=https]/best[height<=?{resolution}][protocol=https]\" --get-url \"{url}\"";

            Debug.Log($"[<color=#A7D147>VideoRBI YTDL</color>] Attempting to resolve URL '{url}'");

            ytdlProcess.Start();
            _runningYtdlProcesses.Add(ytdlProcess);

            ((MonoBehaviour)videoPlayer).StartCoroutine(URLResolveCoroutine(url.ToString(), ytdlProcess, videoPlayer, urlResolvedCallback, errorCallback));

            _registeredBehaviours.Add((MonoBehaviour)videoPlayer);
        }

        private static IEnumerator URLResolveCoroutine(string originalUrl, System.Diagnostics.Process ytdlProcess, UnityEngine.Object videoPlayer, Action<string> urlResolvedCallback, Action<VideoError> errorCallback)
        {
            while (!ytdlProcess.HasExited)
                yield return new WaitForSeconds(0.1f);

            _runningYtdlProcesses.Remove(ytdlProcess);

            string resolvedURL = ytdlProcess.StandardOutput.ReadLine();

            // If a URL fails to resolve, YTDL will send error to stderror and nothing will be output to stdout
            if (string.IsNullOrEmpty(resolvedURL))
                errorCallback(VideoError.InvalidURL);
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