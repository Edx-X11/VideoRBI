// VideoRBI - checks GitHub for a newer VideoRBI release.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;

namespace RBI
{
    /// <summary>
    /// Asks GitHub once a day for VideoRBI's latest release and says so in Unity when it's newer than the
    /// installed package. Editor only: nothing here goes into a world build. The request is a plain,
    /// signed-out read of GitHub's public releases API and sends nothing about the project.
    /// </summary>
    [InitializeOnLoad]
    public static class VideoRbiUpdateChecker
    {
        const string PackageRoot = "Packages/com.edx-x11.videorbi";
        const string ApiUrl = "https://api.github.com/repos/Edx-X11/VideoRBI/releases/latest";
        const string ReleasesUrl = "https://github.com/Edx-X11/VideoRBI/releases";
        const string MenuAuto = "VideoRBI/Check for Updates Automatically";

        const string KeyAuto = "VideoRBI.Update.Auto";
        const string KeyLastCheck = "VideoRBI.Update.LastCheck";
        const string KeyLatest = "VideoRBI.Update.Latest";
        const string KeyLatestUrl = "VideoRBI.Update.LatestUrl";
        const string KeyLatestLabel = "VideoRBI.Update.LatestLabel";
        const string KeyLatestTagline = "VideoRBI.Update.LatestTagline";
        const string KeySkipped = "VideoRBI.Update.Skipped";
        const string KeyAnnounced = "VideoRBI.Update.Announced";

        static readonly TimeSpan CheckEvery = TimeSpan.FromHours(24);

        [Serializable]
        class Release
        {
            public string tag_name;
            public string html_url;
            public string name;
            public string body;
            public bool draft;
            public bool prerelease;
        }

        static UnityWebRequest request;
        static bool requestFromMenu;

        /// <summary>Raised after every check, so open windows can repaint.</summary>
        public static event Action Checked;

        static VideoRbiUpdateChecker()
        {
            EditorApplication.delayCall += AutoCheck;
        }

        // ---- What other editor code reads ------------------------------------

        public static bool AutoEnabled
        {
            get => EditorPrefs.GetBool(KeyAuto, true);
            set => EditorPrefs.SetBool(KeyAuto, value);
        }

        public static bool IsChecking => request != null;

        public static string InstalledVersion
        {
            get
            {
                UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(PackageRoot);
                return info != null ? info.version : "";
            }
        }

        /// <summary>The newest release version GitHub reported, without the leading "v". Empty before the first check.</summary>
        public static string LatestVersion => EditorPrefs.GetString(KeyLatest, "");

        public static string LatestUrl => EditorPrefs.GetString(KeyLatestUrl, ReleasesUrl);

        /// <summary>The newest release's version with its name, like 1.1.0-Haar.</summary>
        public static string LatestLabel
        {
            get
            {
                string label = EditorPrefs.GetString(KeyLatestLabel, "");
                return label != "" ? label : LatestVersion;
            }
        }

        /// <summary>The newest release's one-line tagline, or empty.</summary>
        public static string LatestTagline => EditorPrefs.GetString(KeyLatestTagline, "");

        public static DateTime? LastChecked
        {
            get
            {
                string s = EditorPrefs.GetString(KeyLastCheck, "");
                return long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ticks)
                    ? new DateTime(ticks, DateTimeKind.Utc) : (DateTime?)null;
            }
        }

        /// <summary>True when a newer release is out and you haven't chosen to skip it.</summary>
        public static bool UpdateAvailable
        {
            get
            {
                string latest = LatestVersion;
                return latest != ""
                    && latest != EditorPrefs.GetString(KeySkipped, "")
                    && Compare(latest, InstalledVersion) > 0;
            }
        }

        public static void SkipLatest()
        {
            EditorPrefs.SetString(KeySkipped, LatestVersion);
            Checked?.Invoke();
        }

        public static void OpenLatest() => Application.OpenURL(LatestUrl);

        // ---- Menu --------------------------------------------------------------

        [MenuItem("VideoRBI/Check for Updates", false, 78)]
        public static void MenuCheckNow() => Check(true);

        [MenuItem(MenuAuto, false, 79)]
        static void MenuToggleAuto()
        {
            AutoEnabled = !AutoEnabled;
            if (AutoEnabled)
                AutoCheck();
        }

        [MenuItem(MenuAuto, true)]
        static bool MenuToggleAutoValidate()
        {
            Menu.SetChecked(MenuAuto, AutoEnabled);
            return true;
        }

        // ---- Checking ----------------------------------------------------------

        static void AutoCheck()
        {
            if (!AutoEnabled || Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            DateTime? last = LastChecked;
            if (last.HasValue && DateTime.UtcNow - last.Value < CheckEvery)
                return;
            Check(false);
        }

        /// <summary>Start a check. From the menu, the answer comes back in a dialog; otherwise only a newer release is mentioned.</summary>
        public static void Check(bool fromMenu)
        {
            if (request != null)
            {
                requestFromMenu |= fromMenu;
                return;
            }
            requestFromMenu = fromMenu;
            request = UnityWebRequest.Get(ApiUrl);
            request.timeout = 15;
            request.SetRequestHeader("Accept", "application/vnd.github+json");
            request.SetRequestHeader("User-Agent", "VideoRBI-Unity/" + InstalledVersion);
            request.SendWebRequest();
            EditorApplication.update += Poll;
            Checked?.Invoke();
        }

        static void Poll()
        {
            if (request == null || !request.isDone)
                return;
            EditorApplication.update -= Poll;

            UnityWebRequest done = request;
            bool fromMenu = requestFromMenu;
            request = null;

            string problem = null;
            if (done.result == UnityWebRequest.Result.Success)
            {
                Release release = null;
                try { release = JsonUtility.FromJson<Release>(done.downloadHandler.text); }
                catch (ArgumentException) { }
                if (release == null || string.IsNullOrEmpty(release.tag_name) || release.draft || release.prerelease)
                    problem = "GitHub's answer didn't name a release.";
                else
                {
                    EditorPrefs.SetString(KeyLatest, Clean(release.tag_name));
                    EditorPrefs.SetString(KeyLatestUrl, string.IsNullOrEmpty(release.html_url) ? ReleasesUrl : release.html_url);
                    EditorPrefs.SetString(KeyLatestLabel, LabelFrom(release.name, Clean(release.tag_name)));
                    EditorPrefs.SetString(KeyLatestTagline, TaglineFrom(release.body));
                }
            }
            else if (done.responseCode == 404)
                problem = "There's no VideoRBI release on GitHub yet.";
            else if (done.responseCode == 403 || done.responseCode == 429)
                problem = "GitHub is limiting requests from your network right now. Try again in an hour.";
            else
                problem = "Couldn't reach GitHub (" + done.error + ").";
            done.Dispose();

            // A failed check still counts, so a missing connection doesn't mean asking GitHub on every recompile.
            EditorPrefs.SetString(KeyLastCheck, DateTime.UtcNow.Ticks.ToString(CultureInfo.InvariantCulture));
            Checked?.Invoke();

            if (fromMenu)
                ShowResult(problem);
            else if (problem == null)
                AnnounceOnce();
        }

        static void ShowResult(string problem)
        {
            string installed = InstalledVersion;
            if (problem != null)
            {
                EditorUtility.DisplayDialog("VideoRBI updates", problem, "OK");
                return;
            }
            if (Compare(LatestVersion, installed) <= 0)
            {
                EditorUtility.DisplayDialog("VideoRBI updates",
                    $"You have the latest VideoRBI ({installed}).", "OK");
                return;
            }
            string tagline = LatestTagline != "" ? "\"" + LatestTagline + "\"\n\n" : "";
            int pick = EditorUtility.DisplayDialogComplex("VideoRBI updates",
                $"VideoRBI {LatestLabel} is out. You have {installed}.\n\n{tagline}" +
                "To update, open the VRChat Creator Companion, choose this project under Manage Project, and update VideoRBI and CommonRBI.",
                "See what's new", "Later", "Skip this version");
            if (pick == 0)
                OpenLatest();
            else if (pick == 2)
                SkipLatest();
        }

        // Says it once per new version: in the Console, and briefly over the Scene view.
        static void AnnounceOnce()
        {
            if (!UpdateAvailable || EditorPrefs.GetString(KeyAnnounced, "") == LatestVersion)
                return;
            EditorPrefs.SetString(KeyAnnounced, LatestVersion);
            string text = $"VideoRBI {LatestLabel} is out (you have {InstalledVersion}).";
            string tagline = LatestTagline != "" ? $" \"{LatestTagline}\"" : "";
            Debug.Log($"[VideoRBI] {text}{tagline} Update it in the VRChat Creator Companion. What's new: {LatestUrl}");
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.ShowNotification(new GUIContent(text + "\nSee VideoRBI → Setup Window."), 6);
        }

        // ---- Versions ----------------------------------------------------------

        // "VideoRBI 1.1.0-Haar" -> "1.1.0-Haar"; falls back to the plain version.
        static string LabelFrom(string releaseName, string version)
        {
            if (string.IsNullOrEmpty(releaseName))
                return version;
            string label = releaseName.Trim();
            if (label.StartsWith("VideoRBI ", StringComparison.OrdinalIgnoreCase))
                label = label.Substring("VideoRBI ".Length).Trim();
            return label.StartsWith(version, StringComparison.Ordinal) ? label : version;
        }

        // The tagline is the release notes' first line when it's a quote: "> The videoplayer now runs supa fast".
        static string TaglineFrom(string body)
        {
            if (string.IsNullOrEmpty(body))
                return "";
            string first = body.TrimStart().Split('\n')[0].Trim();
            if (!first.StartsWith(">"))
                return "";
            first = first.Substring(1).Trim();
            return first.Length > 120 ? first.Substring(0, 117) + "…" : first;
        }

        static string Clean(string tag)
        {
            tag = tag.Trim();
            return tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag.Substring(1) : tag;
        }

        /// <summary>Compares two versions like 1.2.0 and 1.10.0-beta.1. Above zero means a is newer.</summary>
        public static int Compare(string a, string b)
        {
            a = Clean(a ?? "");
            b = Clean(b ?? "");
            if (a == "" || b == "")
                return a == b ? 0 : (a == "" ? -1 : 1);

            Split(a, out string[] aCore, out string aPre);
            Split(b, out string[] bCore, out string bPre);
            for (int i = 0; i < Math.Max(aCore.Length, bCore.Length); i++)
            {
                int x = i < aCore.Length ? Number(aCore[i]) : 0;
                int y = i < bCore.Length ? Number(bCore[i]) : 0;
                if (x != y)
                    return x.CompareTo(y);
            }
            // 1.0.0 is newer than 1.0.0-beta
            if (aPre == bPre) return 0;
            if (aPre == "") return 1;
            if (bPre == "") return -1;

            string[] ap = aPre.Split('.');
            string[] bp = bPre.Split('.');
            for (int i = 0; i < Math.Max(ap.Length, bp.Length); i++)
            {
                if (i >= ap.Length) return -1;
                if (i >= bp.Length) return 1;
                bool an = int.TryParse(ap[i], out int ai);
                bool bn = int.TryParse(bp[i], out int bi);
                int c = an && bn ? ai.CompareTo(bi)
                    : an ? -1 : bn ? 1
                    : string.CompareOrdinal(ap[i], bp[i]);
                if (c != 0)
                    return c;
            }
            return 0;
        }

        static void Split(string v, out string[] core, out string pre)
        {
            int plus = v.IndexOf('+');
            if (plus >= 0) v = v.Substring(0, plus);
            int dash = v.IndexOf('-');
            pre = dash >= 0 ? v.Substring(dash + 1) : "";
            core = (dash >= 0 ? v.Substring(0, dash) : v).Split('.');
        }

        static int Number(string s) => int.TryParse(s, out int n) ? n : 0;
    }
}
