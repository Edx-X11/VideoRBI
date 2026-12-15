// VideoRBI - setup window and top-level menu.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RBI
{
    /// <summary>
    /// The "VideoRBI" menu in Unity's top bar, and a setup window that opens once
    /// per project the first time VideoRBI is imported.
    /// </summary>
    [InitializeOnLoad]
    public class VideoRbiSetupWindow : EditorWindow
    {
        const string PackageRoot = "Packages/com.edx-x11.videorbi";
        const string PrefabRoot = PackageRoot + "/Runtime/Prefabs";
        const string AssetsPrefabRoot = "Assets/VideoRBI/Prefabs";
        const string WikiUrl = "https://github.com/Edx-X11/VideoRBI/wiki";
        const string RepoUrl = "https://github.com/Edx-X11/VideoRBI";

        // E_DX Rose
        static readonly Color Night1 = Hex(0x160c12);
        static readonly Color Night2 = Hex(0x24131b);
        static readonly Color Night3 = Hex(0x331a26);
        static readonly Color Petal1 = Hex(0xb9a0a7);
        static readonly Color Petal2 = Hex(0xf1dfe3);
        static readonly Color Bloom0 = Hex(0xc46b78);
        static readonly Color Bloom1 = Hex(0xe7a3ad);

        struct PlayerChoice
        {
            public string title;
            public string about;
            public string path;
            public string sceneName;
            public bool recommended;
        }

        static readonly PlayerChoice[] Players =
        {
            new PlayerChoice {
                title = "Sync Video Player",
                about = "Everyone in the instance watches the same video. Comes with a screen, controls, a queue, and 1080p AVPro (low-latency) and Unity video sources. Start here.",
                path = PrefabRoot + "/Sync Video Player.prefab",
                sceneName = "RBI-Videoplayer",
                recommended = true },
            new PlayerChoice {
                title = "Sync Video Player (full)",
                about = "The same synced player with more quality options: AVPro at 1080p, 720p and 360p (normal and low-latency), Unity at 720p and 360p, and the ARC 5.1 surround audio profile. Lets people on slow internet pick a lower quality.",
                path = PrefabRoot + "/Other Video Players/Sync Video Player Full.prefab",
                sceneName = "RBI-Videoplayer (Full)" },
            new PlayerChoice {
                title = "Basic Sync Video Player",
                about = "A smaller, simpler synced player: a screen and one control bar with a URL box, stop, sync, lock and volume. Good for side rooms.",
                path = PrefabRoot + "/Other Video Players/Basic Sync Video Player.prefab",
                sceneName = "RBI-Videoplayer (Basic)" },
            new PlayerChoice {
                title = "Local Video Player (AVPro)",
                about = "Plays for each person on their own, not synced. Handles livestreams. Good for looping background video.",
                path = PrefabRoot + "/Other Video Players/Local Video Player AVPro.prefab",
                sceneName = "RBI-Videoplayer (Local AVPro)" },
            new PlayerChoice {
                title = "Local Video Player (Unity)",
                about = "Plays for each person on their own, using Unity's video player. Best for short clips on a loop.",
                path = PrefabRoot + "/Other Video Players/Local Video Player Unity.prefab",
                sceneName = "RBI-Videoplayer (Local Unity)" },
        };

        // Prefab folders copied by "Make my prefab copies". Internal building blocks stay in the package.
        static readonly string[] CopySkip =
        {
            "/UI/Internal/",
            "/Component/Audio Source/",
            "/Component/Property Maps/",
            "/Component/RTBlank.prefab",
        };

        Vector2 scroll;
        GUIStyle titleStyle, headStyle, bodyStyle, cardStyle, buttonStyle, smallStyle;

        static VideoRbiSetupWindow()
        {
            EditorApplication.delayCall += OpenOnFirstImport;
        }

        static string FirstRunKey => "VideoRBI.SetupShown." + Application.dataPath.GetHashCode().ToString("x");

        static void OpenOnFirstImport()
        {
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (EditorPrefs.GetBool(FirstRunKey, false))
                return;
            EditorPrefs.SetBool(FirstRunKey, true);
            Open();
        }

        // ---- Top-level menu ------------------------------------------------

        [MenuItem("VideoRBI/Setup Window", false, 0)]
        public static void Open()
        {
            VideoRbiSetupWindow w = GetWindow<VideoRbiSetupWindow>(false, "VideoRBI", true);
            w.minSize = new Vector2(420, 520);
            w.Show();
        }

        [MenuItem("VideoRBI/Add Sync Video Player to Scene", false, 20)]
        public static void MenuAddSync() => AddPlayer(Players[0].path, Players[0].sceneName);

        [MenuItem("VideoRBI/Add Other Player/Sync Video Player (full)", false, 21)]
        public static void MenuAddFull() => AddPlayer(Players[1].path, Players[1].sceneName);

        [MenuItem("VideoRBI/Add Other Player/Basic Sync Video Player", false, 22)]
        public static void MenuAddBasic() => AddPlayer(Players[2].path, Players[2].sceneName);

        [MenuItem("VideoRBI/Add Other Player/Local Video Player (AVPro)", false, 23)]
        public static void MenuAddLocalAVPro() => AddPlayer(Players[3].path, Players[3].sceneName);

        [MenuItem("VideoRBI/Add Other Player/Local Video Player (Unity)", false, 24)]
        public static void MenuAddLocalUnity() => AddPlayer(Players[4].path, Players[4].sceneName);

        [MenuItem("VideoRBI/Make My Prefab Copies in Assets", false, 40)]
        public static void MenuMakeCopies() => MakePrefabCopies(true);

        [MenuItem("VideoRBI/Show Package Prefabs", false, 41)]
        public static void MenuShowPrefabs() => Ping(PrefabRoot);

        [MenuItem("VideoRBI/Repair Players in Scene", false, 60)]
        public static void MenuRepair() => VideoRbiManager.Repair();

        [MenuItem("VideoRBI/Help (Wiki)", false, 80)]
        public static void MenuWiki() => Application.OpenURL(WikiUrl);

        // ---- Actions -------------------------------------------------------

        /// <summary>Adds a player to the scene root, in front of the Scene view camera, and selects it.</summary>
        public static GameObject AddPlayer(string path, string sceneName = null)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                EditorUtility.DisplayDialog("VideoRBI", "Couldn't find the prefab:\n" + path + "\n\nTry reimporting the VideoRBI package.", "OK");
                return null;
            }

            GameObject instance = MenuUtil.AddPrefabToScene(path);
            if (!instance)
                return null;
            if (!string.IsNullOrEmpty(sceneName))
                NameInScene(instance, sceneName);

            SceneView view = SceneView.lastActiveSceneView;
            if (view != null && view.camera != null)
            {
                Undo.RecordObject(instance.transform, "Place " + instance.name);
                instance.transform.position = FloorBelow(view.pivot, instance);

                // Face the camera, snapped to the nearest 90 degrees so the player sits square to the world.
                Vector3 facing = view.camera.transform.forward;
                facing.y = 0f;
                float yaw = facing.sqrMagnitude > 0.001f ? Mathf.Atan2(facing.x, facing.z) * Mathf.Rad2Deg : 0f;
                yaw = Mathf.Round(yaw / 90f) * 90f;
                instance.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            }

            Selection.activeGameObject = instance;

            // Synced players get a URL Info Resolver, so the Info tab can show video titles.
            SyncPlayer sync = instance.GetComponentInChildren<SyncPlayer>(true);
            if (sync && sync.urlInfoResolver == null)
                AddUrlInfoResolver(sync);
            // Every player gets the audio ring: hidden until an audio-only stream plays.
            RBIVideoPlayer ringPlayer = instance.GetComponentInChildren<RBIVideoPlayer>(true);
            if (VideoRbiManager.AddAudioRing(ringPlayer))
                VideoRbiManager.OfferAudioLink(ringPlayer);
            // The project's theme (E_DX Rose is what the prefabs already are).
            if (VideoRbiTheme.Current != VideoRbiThemeId.Rose)
                VideoRbiTheme.Apply(instance, VideoRbiTheme.Current);
            Selection.activeGameObject = instance;
            EditorGUIUtility.PingObject(instance);
            if (view != null)
                view.FrameSelected();
            return instance;
        }

        /// <summary>Renames a new player, adding (1), (2)... if that name is already used next to it.</summary>
        public static void NameInScene(GameObject instance, string name)
        {
            Undo.RecordObject(instance, "Name " + name);
            instance.name = name;
            instance.name = GameObjectUtility.GetUniqueNameForSibling(instance.transform.parent, name);
        }

        /// <summary>The first surface below a point (or ground level), so new players stand on the floor.
        /// Ignores the new player's own colliders.</summary>
        static Vector3 FloorBelow(Vector3 point, GameObject ignore)
        {
            Vector3 start = point + Vector3.up * 2f;
            RaycastHit[] hits = Physics.RaycastAll(start, Vector3.down, 500f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 floor = new Vector3(point.x, 0f, point.z);
            foreach (RaycastHit hit in hits)
            {
                if (ignore && hit.collider.transform.IsChildOf(ignore.transform))
                    continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    floor = hit.point;
                }
            }
            return floor;
        }

        /// <summary>Adds a URL Info Resolver under this player and connects it.</summary>
        static void AddUrlInfoResolver(SyncPlayer sync)
        {
            GameObject resolverObj = MenuUtil.AddPrefabToObject(
                "Packages/com.edx-x11.videorbi/Runtime/Prefabs/Component/URL Info Resolver.prefab", sync.transform);
            if (!resolverObj)
                return;
            Undo.RecordObject(sync, "Set URL Info Resolver");
            sync.urlInfoResolver = resolverObj.GetComponent<UrlInfoResolver>();
            EditorUtility.SetDirty(sync);
            if (PrefabUtility.IsPartOfPrefabInstance(sync))
                PrefabUtility.RecordPrefabInstancePropertyModifications(sync);
        }

        /// <summary>
        /// Creates prefab variants of the usable VideoRBI prefabs under Assets/VideoRBI/Prefabs.
        /// Variants keep their link to the package, so package updates still reach them.
        /// </summary>
        public static int MakePrefabCopies(bool showResult)
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRoot });
            List<string> sources = new List<string>();
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                bool skip = false;
                foreach (string s in CopySkip)
                    if (path.Contains(s)) { skip = true; break; }
                if (!skip)
                    sources.Add(path);
            }

            int made = 0, existing = 0;
            // Saved one at a time (no StartAssetEditing): SaveAsPrefabAsset can fail inside a batch.
            try
            {
                for (int i = 0; i < sources.Count; i++)
                {
                    string src = sources[i];
                    string rel = src.Substring(PrefabRoot.Length).TrimStart('/');
                    string dst = AssetsPrefabRoot + "/" + rel;

                    EditorUtility.DisplayProgressBar("VideoRBI", "Making " + rel, (float)i / sources.Count);

                    if (File.Exists(dst))
                    {
                        existing++;
                        continue;
                    }
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));

                    GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(src);
                    if (!asset)
                        continue;
                    GameObject temp = (GameObject)PrefabUtility.InstantiatePrefab(asset);
                    try
                    {
                        if (PrefabUtility.SaveAsPrefabAsset(temp, dst) != null)
                            made++;
                    }
                    finally
                    {
                        DestroyImmediate(temp);
                    }
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
                AssetDatabase.Refresh();
            }

            Ping(AssetsPrefabRoot);

            if (showResult)
            {
                string msg = made > 0
                    ? $"Made {made} prefab copies in {AssetsPrefabRoot}."
                    : $"Your prefab copies are already in {AssetsPrefabRoot}.";
                if (made > 0 && existing > 0)
                    msg += $"\n{existing} were already there and were left alone.";
                msg += "\n\nThey're prefab variants, so they still get fixes when the VideoRBI package updates. Anything you change on them is kept.";
                EditorUtility.DisplayDialog("VideoRBI", msg, "OK");
            }
            return made;
        }

        static void Ping(string folder)
        {
            Object obj = AssetDatabase.LoadAssetAtPath<Object>(folder);
            if (!obj)
                return;
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = obj;
            EditorGUIUtility.PingObject(obj);
        }

        static int PlayersInScene()
        {
            int count = 0;
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
                return 0;
            foreach (GameObject root in scene.GetRootGameObjects())
                count += root.GetComponentsInChildren<RBIVideoPlayer>(true).Length;
            return count;
        }

        static string PackageVersion()
        {
            UnityEditor.PackageManager.PackageInfo info = UnityEditor.PackageManager.PackageInfo.FindForAssetPath(PackageRoot);
            return info != null ? info.version : "";
        }

        // ---- Window --------------------------------------------------------

        void OnFocus() => Repaint();
        void OnHierarchyChange() => Repaint();

        void OnEnable()
        {
            titleStyle = null;
            EditorApplication.playModeStateChanged += ResetStyles;
            VideoRbiUpdateChecker.Checked += Repaint;
        }

        void OnDisable()
        {
            EditorApplication.playModeStateChanged -= ResetStyles;
            VideoRbiUpdateChecker.Checked -= Repaint;
        }

        // Unity drops the pictures behind cached styles when Play mode starts or stops, so build them again.
        void ResetStyles(PlayModeStateChange change)
        {
            titleStyle = null;
            Repaint();
        }

        void MakeStyles()
        {
            if (titleStyle != null && buttonStyle != null && buttonStyle.normal.background != null)
                return;
            titleStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 22 };
            titleStyle.normal.textColor = Petal2;
            headStyle = new GUIStyle(EditorStyles.boldLabel) { fontSize = 13 };
            headStyle.normal.textColor = Bloom1;
            bodyStyle = new GUIStyle(EditorStyles.wordWrappedLabel) { fontSize = 12, richText = true };
            bodyStyle.normal.textColor = Petal2;
            smallStyle = new GUIStyle(EditorStyles.wordWrappedMiniLabel) { richText = true };
            smallStyle.normal.textColor = Petal1;
            cardStyle = new GUIStyle(EditorStyles.helpBox) { padding = new RectOffset(10, 10, 8, 10), margin = new RectOffset(0, 0, 4, 4) };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 12, fixedHeight = 26 };
        }

        void OnGUI()
        {
            MakeStyles();
            EditorGUI.DrawRect(new Rect(0, 0, position.width, position.height), Night1);

            scroll = EditorGUILayout.BeginScrollView(scroll);
            GUILayout.BeginVertical(new GUIStyle { padding = new RectOffset(16, 16, 14, 16) });

            GUILayout.BeginHorizontal();
            GUILayout.Label("VideoRBI", titleStyle);
            GUILayout.FlexibleSpace();
            string version = PackageVersion();
            if (version != "")
                GUILayout.Label("v" + version, smallStyle, GUILayout.ExpandWidth(false));
            GUILayout.EndHorizontal();
            GUILayout.Label("A video player for VRChat worlds, in E_DX Rose.", smallStyle);
            GUILayout.Space(10);

            if (VideoRbiUpdateChecker.UpdateAvailable)
                UpdateCard(version);

            // Scene status
            int inScene = PlayersInScene();
            Card(() =>
            {
                GUILayout.Label("This scene", headStyle);
                GUILayout.Label(inScene == 0
                    ? "No VideoRBI player yet. Pick one below and it'll be placed where your Scene view is looking."
                    : $"{inScene} VideoRBI player{(inScene == 1 ? " is" : "s are")} in this scene. Select one to set its URL, screen and access in the Inspector.", bodyStyle);
            });

            GUILayout.Space(6);
            GUILayout.Label("Add a player", headStyle);

            foreach (PlayerChoice p in Players)
            {
                PlayerChoice choice = p;
                Card(() =>
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(choice.title, new GUIStyle(bodyStyle) { fontStyle = FontStyle.Bold });
                    if (choice.recommended)
                    {
                        GUILayout.FlexibleSpace();
                        GUILayout.Label("Recommended", new GUIStyle(smallStyle) { normal = { textColor = Bloom1 } }, GUILayout.ExpandWidth(false));
                    }
                    GUILayout.EndHorizontal();
                    GUILayout.Label(choice.about, smallStyle);
                    GUILayout.Space(4);
                    Color old = GUI.backgroundColor;
                    GUI.backgroundColor = choice.recommended ? Bloom0 : Night3;
                    if (GUILayout.Button("Add to scene", buttonStyle))
                        EditorApplication.delayCall += () => AddPlayer(choice.path, choice.sceneName);
                    GUI.backgroundColor = old;
                });
            }

            GUILayout.Space(6);
            GUILayout.Label("For clubs and events", headStyle);
            EventCard("Club Wall", "A huge LED-wall screen, the full controls at a DJ booth, and small resync and volume pads for the crowd. Starts on AVPro for streams, locked to your DJs.", VideoRbiEventPlayers.AddClubWall);
            EventCard("Event Stage", "A main screen with two side screens showing the same picture, a banner with your event's name and what's playing, and a staff desk at the back.", VideoRbiEventPlayers.AddEventStage);
            EventCard("Lounge", "A TV-sized screen with the controls just under it, and a queue anyone can add to, up to five tracks each.", VideoRbiEventPlayers.AddLounge);

            GUILayout.Space(6);
            GUILayout.Label("Prefabs", headStyle);
            Card(() =>
            {
                bool haveCopies = AssetDatabase.IsValidFolder(AssetsPrefabRoot);
                GUILayout.Label(haveCopies
                    ? $"Your copies are in <b>{AssetsPrefabRoot}</b>. Drag any of them into the scene."
                    : "VideoRBI's prefabs live inside the package. Make your own copies in <b>Assets/VideoRBI/Prefabs</b> to drag them in and change them. They still get package updates.", bodyStyle);
                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = Night3;
                if (GUILayout.Button(haveCopies ? "Add any missing copies" : "Make my prefab copies", buttonStyle))
                    EditorApplication.delayCall += () => MakePrefabCopies(true);
                if (GUILayout.Button(haveCopies ? "Show my copies" : "Show package prefabs", buttonStyle))
                    Ping(haveCopies ? AssetsPrefabRoot : PrefabRoot);
                GUI.backgroundColor = old;
                GUILayout.EndHorizontal();
            });

            GUILayout.Space(6);
            GUILayout.Label("More", headStyle);
            Card(() =>
            {
                GUILayout.Label("Extra parts (playlists, queue, audio profiles, access control, video sources) are under <b>GameObject → VideoRBI</b>, or right-click in the Hierarchy.", smallStyle);
                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = Night3;
                if (GUILayout.Button("Theme: " + VideoRbiTheme.Label(VideoRbiTheme.Current), buttonStyle))
                    VideoRbiThemeWindow.Open();
                if (GUILayout.Button("Repair players", buttonStyle))
                    EditorApplication.delayCall += VideoRbiManager.Repair;
                if (GUILayout.Button("Wiki", buttonStyle))
                    Application.OpenURL(WikiUrl);
                if (GUILayout.Button("GitHub", buttonStyle))
                    Application.OpenURL(RepoUrl);
                GUI.backgroundColor = old;
                GUILayout.EndHorizontal();
            });

            GUILayout.Space(8);
            UpdateFooter();
            GUILayout.Label("Open this again any time from the VideoRBI menu at the top of Unity.", smallStyle);

            GUILayout.EndVertical();
            EditorGUILayout.EndScrollView();
        }

        void EventCard(string title, string about, System.Func<GameObject> add)
        {
            Card(() =>
            {
                GUILayout.Label(title, new GUIStyle(bodyStyle) { fontStyle = FontStyle.Bold });
                GUILayout.Label(about, smallStyle);
                GUILayout.Space(4);
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = Night3;
                if (GUILayout.Button("Add to scene", buttonStyle))
                    EditorApplication.delayCall += () => add();
                GUI.backgroundColor = old;
            });
        }

        void UpdateCard(string installed)
        {
            Card(() =>
            {
                GUILayout.Label($"VideoRBI {VideoRbiUpdateChecker.LatestLabel} is out", headStyle);
                if (VideoRbiUpdateChecker.LatestTagline != "")
                    GUILayout.Label("<i>\u201c" + VideoRbiUpdateChecker.LatestTagline + "\u201d</i>", bodyStyle);
                GUILayout.Label($"You have {installed}. To update, open the VRChat Creator Companion, choose this project under " +
                    "<b>Manage Project</b>, and update <b>VideoRBI</b> and <b>CommonRBI</b>.", bodyStyle);
                GUILayout.Space(4);
                GUILayout.BeginHorizontal();
                Color old = GUI.backgroundColor;
                GUI.backgroundColor = Bloom0;
                if (GUILayout.Button("See what's new", buttonStyle))
                    VideoRbiUpdateChecker.OpenLatest();
                GUI.backgroundColor = Night3;
                if (GUILayout.Button("Skip this version", buttonStyle))
                    VideoRbiUpdateChecker.SkipLatest();
                GUI.backgroundColor = old;
                GUILayout.EndHorizontal();
            });
            GUILayout.Space(6);
        }

        void UpdateFooter()
        {
            GUILayout.BeginHorizontal();
            string status;
            if (VideoRbiUpdateChecker.IsChecking)
                status = "Checking for updates…";
            else if (VideoRbiUpdateChecker.LastChecked is System.DateTime last)
                status = "Checked for updates " + last.ToLocalTime().ToString("d MMM, HH:mm") +
                    (VideoRbiUpdateChecker.UpdateAvailable ? "." : ": you're up to date.");
            else
                status = VideoRbiUpdateChecker.AutoEnabled ? "Not checked for updates yet." : "Automatic update checks are off.";
            if (VideoRbiUpdateChecker.LastChecked.HasValue && !VideoRbiUpdateChecker.IsChecking && !VideoRbiUpdateChecker.UpdateAvailable
                && VideoRbiUpdateChecker.Compare(VideoRbiUpdateChecker.LatestVersion, PackageVersion()) > 0)
                status = $"Checked for updates. You skipped {VideoRbiUpdateChecker.LatestVersion}.";
            GUILayout.Label(status, smallStyle);
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledScope(VideoRbiUpdateChecker.IsChecking))
                if (GUILayout.Button("Check now", EditorStyles.miniButton, GUILayout.ExpandWidth(false)))
                    VideoRbiUpdateChecker.Check(true);
            GUILayout.EndHorizontal();
            GUILayout.Space(2);
        }

        void Card(System.Action body)
        {
            Rect r = EditorGUILayout.BeginVertical(cardStyle);
            if (Event.current.type == EventType.Repaint)
            {
                EditorGUI.DrawRect(r, Night2);
                EditorGUI.DrawRect(new Rect(r.x, r.y, 3, r.height), Bloom0);
            }
            body();
            EditorGUILayout.EndVertical();
        }

        static Color Hex(int rgb) => new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f);
    }
}
