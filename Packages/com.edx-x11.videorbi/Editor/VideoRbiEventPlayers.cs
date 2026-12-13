// VideoRBI - ready-made layouts for clubs, events and lounges.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharpEditor;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDK3.Components;
using VRC.Udon;

namespace RBI
{
    /// <summary>
    /// Builds venue layouts out of the standard Sync Video Player, so they keep getting package updates:
    /// a club wall, an event stage and a lounge. Everything is placed relative to the player and can be
    /// moved afterwards.
    /// </summary>
    public static class VideoRbiEventPlayers
    {
        const string SyncPrefab = "Packages/com.edx-x11.videorbi/Runtime/Prefabs/Sync Video Player.prefab";
        const string SlimPrefab = "Packages/com.edx-x11.videorbi/Runtime/Prefabs/UI/LocalControlsSlim.prefab";

        // E_DX Rose
        static readonly Color Night2 = new Color(0x24 / 255f, 0x13 / 255f, 0x1b / 255f, 0.92f);
        static readonly Color Petal1 = new Color(0xb9 / 255f, 0xa0 / 255f, 0xa7 / 255f);
        static readonly Color Petal2 = new Color(0xf1 / 255f, 0xdf / 255f, 0xe3 / 255f);
        static readonly Color Bloom0 = new Color(0xc4 / 255f, 0x6b / 255f, 0x78 / 255f);
        static readonly Color Night3 = new Color(0x33 / 255f, 0x1a / 255f, 0x26 / 255f, 0.95f);

        [MenuItem("VideoRBI/Add Event Player/Club Wall", false, 30)]
        public static void MenuClubWall() => AddClubWall();

        [MenuItem("VideoRBI/Add Event Player/Event Stage", false, 31)]
        public static void MenuEventStage() => AddEventStage();

        [MenuItem("VideoRBI/Add Event Player/Lounge", false, 32)]
        public static void MenuLounge() => AddLounge();

        // ---- Layouts ----------------------------------------------------------

        /// <summary>A huge LED-wall screen, full controls at a DJ booth, small resync and volume pads for the crowd.</summary>
        public static GameObject AddClubWall()
        {
            Parts p = Begin("Add Club Wall", "RBI-Videoplayer (Club Wall)");
            if (p == null)
                return null;

            // Screen: about 14 m wide, starting 1.5 m off the floor.
            SetScreen(p, 3f, 1.5f);

            // Full controls at a DJ booth 4 m out from the wall, turned to face the DJ (who faces the crowd).
            Place(p.controls, new Vector3(0f, 1.15f, -4f), Quaternion.Euler(0f, 180f, 0f));

            // Crowd pads either side of the floor: resync, volume and mute only.
            AddCrowdPad(p, "Crowd Pad (Left)", new Vector3(-5.5f, 1.25f, -8f));
            AddCrowdPad(p, "Crowd Pad (Right)", new Vector3(5.5f, 1.25f, -8f));

            // Clubs mostly play streams: start on AVPro, and only DJs (or whoever you add) can change the video.
            SetPlayer(p, VideoSource.VIDEO_SOURCE_AVPRO, true);
            AddAccessControl(p);

            return Finish(p, "Club Wall added. Add your DJs to its Access Control so they can use the booth.");
        }

        /// <summary>A main screen with mirrored side screens, a "now playing" banner, and a staff desk at the back.</summary>
        public static GameObject AddEventStage()
        {
            Parts p = Begin("Add Event Stage", "RBI-Videoplayer (Event Stage)");
            if (p == null)
                return null;

            // Main screen: about 9.4 m wide, starting 1.2 m off the floor.
            SetScreen(p, 2f, 1.2f);

            // Side screens showing the same picture, angled in towards the crowd.
            Vector3 main = p.screen.transform.localScale;
            float sideScale = 0.5f;
            float sideX = main.x * 0.5f + 0.6f + main.x * sideScale * 0.5f;
            float sideY = p.screen.transform.localPosition.y;
            AddSideScreen(p, "Side Screen (Left)", new Vector3(-sideX, sideY, -1.2f), Quaternion.Euler(0f, -18f, 0f), sideScale);
            AddSideScreen(p, "Side Screen (Right)", new Vector3(sideX, sideY, -1.2f), Quaternion.Euler(0f, 18f, 0f), sideScale);

            // Banner under the main screen with the event name and what's playing.
            float bannerY = p.screen.transform.localPosition.y - main.y * 0.5f - 0.45f;
            AddBanner(p, new Vector3(0f, Mathf.Max(0.5f, bannerY), -0.02f), main.x);

            // Front-of-house desk at the back of the crowd, facing the stage.
            Place(p.controls, new Vector3(0f, 1.15f, -10f), Quaternion.identity);

            SetPlayer(p, VideoSource.VIDEO_SOURCE_NONE, true);
            AddAccessControl(p);

            return Finish(p, "Event Stage added. Set the banner's headline to your event's name, and add staff to its Access Control.");
        }

        /// <summary>A TV-sized screen with a compact control strip, and a queue anyone can add to (five each).</summary>
        public static GameObject AddLounge()
        {
            Parts p = Begin("Add Lounge", "RBI-Videoplayer (Lounge)");
            if (p == null)
                return null;

            // TV: about 2.3 m wide, at eye height. The controls already sit just under it.
            SetScreen(p, 0.5f, 0.75f);

            // A queue beside the TV, with a per-person limit so one person can't fill it.
            Selection.activeGameObject = p.root;
            VideoRbiManager.AddQueueUIToScene();
            PlaylistQueueUI queueUI = p.root.GetComponentInChildren<PlaylistQueueUI>(true);
            if (queueUI)
            {
                GameObject queueRoot = PrefabUtility.GetNearestPrefabInstanceRoot(queueUI.gameObject);
                if (!queueRoot)
                    queueRoot = queueUI.gameObject;
                float x = p.screen.transform.localScale.x * 0.5f + 0.9f;
                Place(queueRoot.transform, new Vector3(x, 1.3f, -0.02f), Quaternion.identity);
            }
            LimitQueuePerPerson(p, 5);

            SetPlayer(p, VideoSource.VIDEO_SOURCE_NONE, false);

            return Finish(p, "Lounge added. Anyone can queue up to five tracks.");
        }

        // ---- Building blocks --------------------------------------------------

        class Parts
        {
            public GameObject root;
            public SyncPlayer player;
            public ScreenManager screens;
            public MeshRenderer screen;
            public Transform controls;
            public int undoGroup;
        }

        static Parts Begin(string undoName, string sceneName)
        {
            Undo.SetCurrentGroupName(undoName);
            int group = Undo.GetCurrentGroup();

            // The setup window's AddPlayer places it in front of the Scene view, on the floor, and adds the
            // URL Info Resolver and audio ring.
            GameObject root = VideoRbiSetupWindow.AddPlayer(SyncPrefab, sceneName);
            if (!root)
                return null;

            Parts p = new Parts { root = root, undoGroup = group };
            p.player = root.GetComponentInChildren<SyncPlayer>(true);
            p.screens = root.GetComponentInChildren<ScreenManager>(true);
            if (p.screens && p.screens.propMeshList != null)
            {
                foreach (MeshRenderer r in p.screens.propMeshList)
                    if (r) { p.screen = r; break; }
            }
            PlayerControls controls = root.GetComponentInChildren<PlayerControls>(true);
            if (controls)
            {
                GameObject controlsRoot = PrefabUtility.GetNearestPrefabInstanceRoot(controls.gameObject);
                p.controls = controlsRoot && controlsRoot != root ? controlsRoot.transform : controls.transform;
            }

            if (!p.player || !p.screen || !p.controls)
            {
                Debug.LogWarning("[VideoRBI] The Sync Video Player prefab isn't laid out as expected, so the event layout was only partly built.");
            }
            return p;
        }

        static GameObject Finish(Parts p, string message)
        {
            // Crowd pads, side screens and the banner were added after the theme was applied, so apply it again.
            if (VideoRbiTheme.Current != VideoRbiThemeId.Rose)
                VideoRbiTheme.Apply(p.root, VideoRbiTheme.Current);
            Selection.activeGameObject = p.root;
            EditorGUIUtility.PingObject(p.root);
            if (SceneView.lastActiveSceneView != null)
                SceneView.lastActiveSceneView.FrameSelected();
            Undo.CollapseUndoOperations(p.undoGroup);
            Debug.Log("[VideoRBI] " + message);
            return p.root;
        }

        /// <summary>Scales the main screen from its default size (4.7 m wide) and stands it on the floor plus a gap.</summary>
        static void SetScreen(Parts p, float scale, float bottomHeight)
        {
            if (!p.screen)
                return;
            Transform t = p.screen.transform;
            Undo.RecordObject(t, "Size Screen");
            Vector3 s = t.localScale;
            t.localScale = new Vector3(s.x * scale, s.y * scale, s.z);
            t.localPosition = new Vector3(t.localPosition.x, bottomHeight + t.localScale.y * 0.5f, t.localPosition.z);
            Record(t);
        }

        static void Place(Transform t, Vector3 localPosition, Quaternion localRotation)
        {
            if (!t)
                return;
            Undo.RecordObject(t, "Place " + t.name);
            t.localPosition = localPosition;
            t.localRotation = localRotation;
            Record(t);
        }

        static void SetPlayer(Parts p, short source, bool locked)
        {
            if (!p.player)
                return;
            Undo.RecordObject(p.player, "Set Player Options");
            p.player.defaultVideoSource = source;
            p.player.defaultLocked = locked;
            Record(p.player);
        }

        static void AddAccessControl(Parts p)
        {
            if (!p.player || p.player.accessControl)
                return;
            Selection.activeGameObject = p.root;
            VideoRbiManager.AddAccessControlToScene(false);
        }

        /// <summary>A small pad with resync, mute and volume, for the crowd.</summary>
        static void AddCrowdPad(Parts p, string name, Vector3 localPosition)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SlimPrefab);
            if (!prefab || !p.player)
                return;

            GameObject pad = (GameObject)PrefabUtility.InstantiatePrefab(prefab, p.root.transform);
            Undo.RegisterCreatedObjectUndo(pad, "Add " + name);
            pad.name = name;
            pad.SetActive(true);

            // Match the size of the slim controls already inside the player.
            LocalControlsSlim template = FindInactiveSlim(p);
            RectTransform padRect = pad.GetComponent<RectTransform>();
            if (template && padRect)
            {
                RectTransform tr = template.GetComponent<RectTransform>();
                if (tr)
                {
                    padRect.anchorMin = tr.anchorMin;
                    padRect.anchorMax = tr.anchorMax;
                    padRect.pivot = tr.pivot;
                    padRect.sizeDelta = tr.sizeDelta;
                    padRect.localScale = tr.localScale;
                }
            }
            pad.transform.localPosition = localPosition;
            pad.transform.localRotation = Quaternion.identity;

            LocalControlsSlim slim = pad.GetComponentInChildren<LocalControlsSlim>(true);
            if (slim)
            {
                Undo.RecordObject(slim, "Connect " + name);
                slim.videoPlayer = p.player;
                slim.audioManager = p.player.AudioManager;
                if (template)
                    slim.colorProfile = template.colorProfile;
                Record(slim);
            }
        }

        static LocalControlsSlim FindInactiveSlim(Parts p)
        {
            foreach (LocalControlsSlim s in p.root.GetComponentsInChildren<LocalControlsSlim>(true))
            {
                if (!s.gameObject.name.StartsWith("Crowd Pad"))
                    return s;
            }
            return null;
        }

        /// <summary>A second screen showing the same picture as the main one.</summary>
        static void AddSideScreen(Parts p, string name, Vector3 localPosition, Quaternion localRotation, float scale)
        {
            if (!p.screen || !p.screens)
                return;

            GameObject side = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.DestroyImmediate(side.GetComponent<Collider>());
            side.name = name;
            Undo.RegisterCreatedObjectUndo(side, "Add " + name);
            Undo.SetTransformParent(side.transform, p.screen.transform.parent, "Parent " + name);
            side.layer = p.screen.gameObject.layer;
            Vector3 main = p.screen.transform.localScale;
            side.transform.localScale = new Vector3(main.x * scale, main.y * scale, main.z);
            side.transform.localPosition = localPosition;
            side.transform.localRotation = localRotation;

            MeshRenderer mr = side.GetComponent<MeshRenderer>();
            mr.sharedMaterials = p.screen.sharedMaterials;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            // Register it with the Screen Manager so it gets the video too.
            Undo.RecordObject(p.screens, "Register " + name);
            int n = p.screens.propMeshList.Length;
            p.screens.propMeshList = Grow(p.screens.propMeshList, mr);
            p.screens.propMaterialOverrideList = GrowInt(p.screens.propMaterialOverrideList, n);
            p.screens.propMaterialIndexList = GrowInt(p.screens.propMaterialIndexList, n);
            // All four lists must stay the same length: a short property map list crashed the Screen Manager in VRChat
            p.screens.propPropertyList = GrowMap(p.screens.propPropertyList, n);
            Record(p.screens);
        }

        static MeshRenderer[] Grow(MeshRenderer[] list, MeshRenderer add)
        {
            MeshRenderer[] grown = new MeshRenderer[(list?.Length ?? 0) + 1];
            if (list != null)
                list.CopyTo(grown, 0);
            grown[grown.Length - 1] = add;
            return grown;
        }

        // Grows a per-screen setting list to match, copying the main screen's value.
        static int[] GrowInt(int[] list, int count)
        {
            int[] grown = new int[count + 1];
            for (int i = 0; i < count; i++)
                grown[i] = list != null && i < list.Length ? list[i] : 0;
            grown[count] = list != null && list.Length > 0 ? list[0] : 0;
            return grown;
        }

        // Grows the per-screen property map list to match, copying the main screen's map.
        static ScreenPropertyMap[] GrowMap(ScreenPropertyMap[] list, int count)
        {
            ScreenPropertyMap[] grown = new ScreenPropertyMap[count + 1];
            for (int i = 0; i < count; i++)
                grown[i] = list != null && i < list.Length ? list[i] : null;
            grown[count] = list != null && list.Length > 0 ? list[0] : null;
            return grown;
        }

        /// <summary>The event name and the title of what's playing, under the main screen.</summary>
        static void AddBanner(Parts p, Vector3 localPosition, float widthMetres)
        {
            if (!p.player)
                return;

            const float metresPerUnit = 0.004f;
            float width = widthMetres / metresPerUnit;

            GameObject banner = new GameObject("Now Playing Banner", typeof(RectTransform), typeof(Canvas));
            Undo.RegisterCreatedObjectUndo(banner, "Add Now Playing Banner");
            Undo.SetTransformParent(banner.transform, p.root.transform, "Parent Now Playing Banner");
            banner.layer = p.screen ? p.screen.gameObject.layer : 0;
            Canvas canvas = banner.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            RectTransform rect = banner.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(width, 170f);
            rect.localScale = Vector3.one * metresPerUnit;
            rect.localPosition = localPosition;
            rect.localRotation = Quaternion.identity;

            Image background = AddChild<Image>(banner, "Background", Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            background.color = Night2;
            Image accent = AddChild<Image>(banner, "Accent", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(10f, 0f));
            accent.color = Bloom0;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            // The headline shares its row with the event name box on the right
            Text headline = AddChild<Text>(banner, "Headline", new Vector2(0f, 0.55f), new Vector2(0.6f, 1f), new Vector2(40f, 0f), new Vector2(-20f, -10f));
            headline.font = font;
            headline.fontSize = 44;
            headline.color = Petal1;
            headline.alignment = TextAnchor.LowerLeft;
            headline.text = "";
            Text title = AddChild<Text>(banner, "Title", new Vector2(0f, 0f), new Vector2(1f, 0.6f), new Vector2(40f, 10f), new Vector2(-40f, 0f));
            title.font = font;
            title.fontSize = 64;
            title.color = Petal2;
            title.alignment = TextAnchor.UpperLeft;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.text = "Nothing playing yet";

            NowPlayingBanner script = UdonSharpUndo.AddComponent<NowPlayingBanner>(banner);
            if (script)
            {
                script.videoPlayer = p.player;
                script.headline = "";
                script.headlineText = headline;
                script.titleText = title;
                EditorUtility.SetDirty(script);
                AddEventNameBox(banner, script);
            }
        }

        [MenuItem("VideoRBI/Add Event Name Box to Banners", false, 33)]
        static void AddEventNameBoxToBanners()
        {
            int added = 0;
            foreach (NowPlayingBanner banner in Object.FindObjectsByType<NowPlayingBanner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (banner.eventNameInput || EditorUtility.IsPersistent(banner))
                    continue;
                Undo.SetCurrentGroupName("Add Event Name Box");
                if (banner.headlineText)
                {
                    // Make room on the headline row
                    RectTransform head = banner.headlineText.rectTransform;
                    Undo.RecordObject(head, "Add Event Name Box");
                    head.anchorMax = new Vector2(Mathf.Min(head.anchorMax.x, 0.6f), head.anchorMax.y);
                    head.offsetMax = new Vector2(-20f, head.offsetMax.y);
                }
                AddEventNameBox(banner.gameObject, banner);
                added++;
            }
            EditorUtility.DisplayDialog("VideoRBI", added == 0
                ? "There are no Now Playing Banners without an event name box in this scene."
                : $"Added an event name box to {added} banner{(added == 1 ? "" : "s")}. Whoever can control the video player can now type the event or group name on it in VRChat.", "OK");
        }

        /// <summary>
        /// A box on the banner's top right where whoever can control the player types the event or group name.
        /// VRChat doesn't tell worlds which group an instance belongs to, so it has to be typed in.
        /// </summary>
        static void AddEventNameBox(GameObject banner, NowPlayingBanner script)
        {
            // VRChat needs these to let people point at and click a world-space canvas
            if (!banner.GetComponent<GraphicRaycaster>())
                Undo.AddComponent<GraphicRaycaster>(banner);
            if (!banner.GetComponent<VRCUiShape>())
                Undo.AddComponent<VRCUiShape>(banner);
            RectTransform rect = banner.GetComponent<RectTransform>();
            BoxCollider box = banner.GetComponent<BoxCollider>();
            if (!box)
                box = Undo.AddComponent<BoxCollider>(banner);
            box.isTrigger = true;
            box.size = new Vector3(rect.sizeDelta.x, rect.sizeDelta.y, 1f);

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Image field = AddChild<Image>(banner, "Event Name Box", new Vector2(0.6f, 0.58f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(-30f, -16f));
            field.color = Night3;
            field.raycastTarget = true;
            Undo.RegisterCreatedObjectUndo(field.gameObject, "Add Event Name Box");

            Text text = AddChild<Text>(field.gameObject, "Text", Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f));
            text.font = font;
            text.fontSize = 36;
            text.color = Petal2;
            text.alignment = TextAnchor.MiddleLeft;
            text.supportRichText = false;
            Text placeholder = AddChild<Text>(field.gameObject, "Placeholder", Vector2.zero, Vector2.one, new Vector2(18f, 4f), new Vector2(-18f, -4f));
            placeholder.font = font;
            placeholder.fontSize = 32;
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.color = Petal1;
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.text = "Type your event or group name";

            InputField input = Undo.AddComponent<InputField>(field.gameObject);
            input.textComponent = text;
            input.placeholder = placeholder;
            input.characterLimit = 60;
            input.lineType = InputField.LineType.SingleLine;
            input.targetGraphic = field;
            Navigation nav = input.navigation;
            nav.mode = Navigation.Mode.None;
            input.navigation = nav;

            UdonBehaviour behaviour = UdonSharpEditorUtility.GetBackingUdonBehaviour(script);
            if (behaviour)
                UnityEventTools.AddStringPersistentListener(input.onEndEdit, behaviour.SendCustomEvent, nameof(NowPlayingBanner._SubmitEventName));

            Undo.RecordObject(script, "Add Event Name Box");
            script.eventNameInput = input;
            Record(script);
            Record(input);
        }

        static T AddChild<T>(GameObject parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax) where T : Graphic
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(T));
            go.layer = parent.layer;
            go.transform.SetParent(parent.transform, false);
            RectTransform r = go.GetComponent<RectTransform>();
            r.anchorMin = anchorMin;
            r.anchorMax = anchorMax;
            r.offsetMin = offsetMin;
            r.offsetMax = offsetMax;
            T graphic = go.GetComponent<T>();
            graphic.raycastTarget = false;
            return graphic;
        }

        static void LimitQueuePerPerson(Parts p, int perPerson)
        {
            if (!p.player || !p.player.SourceManager || p.player.SourceManager.sources == null)
                return;
            foreach (VideoUrlSource source in p.player.SourceManager.sources)
            {
                PlaylistQueue queue = source as PlaylistQueue;
                if (!queue)
                    continue;
                Undo.RecordObject(queue, "Limit Queue");
                queue.limitEntriesPerPlayer = true;
                queue.maxEntriesPerPlayer = perPerson;
                Record(queue);
            }
        }

        static void Record(Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
    }
}
