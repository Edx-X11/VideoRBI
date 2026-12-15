// VideoRBI - themes: E_DX Rose (default), E_DX Rose Dawn (light), neutral Black and neutral Gray.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RBI
{
    public enum VideoRbiThemeId { Rose, Dawn, Black, Gray }

    /// <summary>
    /// Switches a player between themes. Every theme uses the same 14 colour slots, so any colour in a player that
    /// matches a slot of one theme is swapped for the same slot of another: backgrounds, buttons, text, the
    /// colour profile, Options panel, queue entries, the banner. Screens and the audio ring swap to the theme's
    /// versions. Colours you've set yourself (anything not on a slot) and your own screen textures are left alone.
    /// </summary>
    public static class VideoRbiTheme
    {
        const string PackageRoot = "Packages/com.edx-x11.videorbi";
        const string ScreensRoot = PackageRoot + "/Runtime/Textures/Placeholder Screens";
        const string MaterialsRoot = PackageRoot + "/Runtime/Materials";
        const string SettingsPath = "ProjectSettings/VideoRBISettings.json";
        const float Match = 0.003f;
        // Black and Gray carry an invisible tint (+0.008 blue for Black, +0.008 red for Gray), so their colours can
        // never be confused with plain white or grey text, or with each other, when switching themes.
        const float Tint = 0.008f;

        // Slot order: night0-4, rose-mid, bloom0-2, petal0-3, red.
        static readonly Color[] RoseSlots =
        {
            C(0.059f, 0.031f, 0.047f), C(0.086f, 0.047f, 0.071f), C(0.141f, 0.074f, 0.106f), C(0.200f, 0.102f, 0.149f),
            C(0.290f, 0.153f, 0.208f), C(0.541f, 0.290f, 0.361f), C(0.769f, 0.420f, 0.471f), C(0.906f, 0.639f, 0.678f),
            C(0.953f, 0.757f, 0.788f), C(0.620f, 0.549f, 0.600f), C(0.726f, 0.627f, 0.655f), C(0.945f, 0.875f, 0.890f),
            C(1.000f, 0.957f, 0.965f), C(0.925f, 0.478f, 0.596f),
        };
        // E_DX Rose Dawn, the light version, from E_DX-Rose's palette.json (variant "dawn"): the same slots, so blush
        // backgrounds take the night slots and deep plum text the petal ones. rose-mid sits halfway between
        // night4 and bloom1, as it does in Rose.
        static readonly Color[] DawnSlots =
        {
            H(0xefe2e5), H(0xfbf4f5), H(0xf5e9ec), H(0xecd9de), H(0xdcc0c7), H(0xbd8391), H(0x933f53), H(0x9e475c),
            H(0x8a3449), H(0x725a68), H(0x5c4452), H(0x3a2430), H(0x22121a), H(0xae3249),
        };
        static readonly float[] BlackSlots = { .031f, .051f, .110f, .149f, .227f, .353f, .604f, .784f, .941f, .550f, .627f, .925f, .962f, .980f };
        static readonly float[] GraySlots = { .118f, .169f, .227f, .271f, .333f, .478f, .690f, .839f, .975f, .600f, .714f, .930f, .955f, .985f };

        static readonly string[] ScreenFields =
        {
            "logoTexture", "loadingTexture", "syncTexture", "audioTexture", "errorTexture",
            "errorInvalidTexture", "errorRateLimitedTexture", "errorBlockedTexture", "editorTexture",
        };

        static Color C(float r, float g, float b) => new Color(r, g, b, 1f);
        static Color H(int rgb) => C(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f);

        public static string Label(VideoRbiThemeId id)
        {
            switch (id)
            {
                case VideoRbiThemeId.Dawn: return "E_DX Rose Dawn";
                case VideoRbiThemeId.Black: return "Black";
                case VideoRbiThemeId.Gray: return "Gray";
                default: return "E_DX Rose";
            }
        }

        public static Color[] Slots(VideoRbiThemeId id)
        {
            if (id == VideoRbiThemeId.Rose)
                return RoseSlots;
            if (id == VideoRbiThemeId.Dawn)
                return DawnSlots;
            bool black = id == VideoRbiThemeId.Black;
            float[] g = black ? BlackSlots : GraySlots;
            Color[] slots = new Color[g.Length];
            for (int i = 0; i < g.Length; i++)
                slots[i] = black ? C(g[i], g[i], g[i] + Tint) : C(g[i] + Tint, g[i], g[i]);
            return slots;
        }

        // ---- The project's theme ----------------------------------------------

        [Serializable]
        class Settings { public string theme = "Rose"; }

        /// <summary>The theme new players get. Saved with the project (ProjectSettings/VideoRBISettings.json).</summary>
        public static VideoRbiThemeId Current
        {
            get
            {
                if (!File.Exists(SettingsPath))
                    return VideoRbiThemeId.Rose;
                Settings s = null;
                try { s = JsonUtility.FromJson<Settings>(File.ReadAllText(SettingsPath)); }
                catch (Exception) { }
                return s != null && Enum.TryParse(s.theme, out VideoRbiThemeId id) ? id : VideoRbiThemeId.Rose;
            }
            set
            {
                File.WriteAllText(SettingsPath, JsonUtility.ToJson(new Settings { theme = value.ToString() }, true));
            }
        }

        // ---- Applying ---------------------------------------------------------

        /// <summary>Re-themes a player and everything under it. Returns how many colours changed.</summary>
        public static int Apply(GameObject root, VideoRbiThemeId theme)
        {
            if (!root)
                return 0;

            Color[] to = Slots(theme);
            Color[][] from = { Slots(VideoRbiThemeId.Rose), Slots(VideoRbiThemeId.Dawn), Slots(VideoRbiThemeId.Black), Slots(VideoRbiThemeId.Gray) };
            int changed = 0;

            foreach (Component c in root.GetComponentsInChildren<Component>(true))
            {
                if (!c || c is Transform)
                    continue;
                changed += Recolour(c, from, to, theme == VideoRbiThemeId.Dawn);
            }

            foreach (ScreenManager sm in root.GetComponentsInChildren<ScreenManager>(true))
                SwapScreens(sm, theme);

            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
                SwapRing(mr, theme);

            return changed;
        }

        /// <summary>Re-themes every VideoRBI player in the open scene.</summary>
        public static int ApplyToScene(VideoRbiThemeId theme)
        {
            int players = 0;
            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid())
                return 0;
            Undo.SetCurrentGroupName("Apply VideoRBI Theme");
            int group = Undo.GetCurrentGroup();
            foreach (GameObject top in scene.GetRootGameObjects())
            {
                foreach (RBIVideoPlayer vp in top.GetComponentsInChildren<RBIVideoPlayer>(true))
                {
                    Apply(PlayerRoot(vp.gameObject), theme);
                    players++;
                }
                foreach (BasicSyncPlayer bp in top.GetComponentsInChildren<BasicSyncPlayer>(true))
                {
                    Apply(PlayerRoot(bp.gameObject), theme);
                    players++;
                }
            }
            Undo.CollapseUndoOperations(group);
            return players;
        }

        // The player's own object (its scripts sit on its top object), never a bigger world prefab around it.
        static GameObject PlayerRoot(GameObject go) => go;

        // Swaps every colour property on a component that sits on a theme slot.
        static int Recolour(Component c, Color[][] from, Color[] to, bool light)
        {
            // Text and icons that are plain grey or white (not on a slot) read well on the dark themes but vanish
            // on a light one, so a light theme turns them into its ink: the lighter the grey, the darker the ink.
            // Only a Graphic's own colour: button tints multiply, so darkening them would darken whole buttons,
            // and a mask's colour doesn't show.
            bool inkable = light && c is UnityEngine.UI.Graphic && !c.GetComponent<UnityEngine.UI.Mask>();
            SerializedObject so = new SerializedObject(c);
            SerializedProperty p = so.GetIterator();
            int changed = 0;
            bool enter = true;
            while (p.Next(enter))
            {
                enter = p.propertyType == SerializedPropertyType.Generic || p.isArray;
                if (p.propertyType != SerializedPropertyType.Color)
                    continue;
                Color v = p.colorValue;
                int slot = FindSlot(v, from);
                if (slot < 0 && inkable && p.propertyPath == "m_Color")
                    slot = InkSlot(v);
                if (slot < 0)
                    continue;
                Color n = to[slot];
                n.a = v.a;
                if (Same(n, v))
                    continue;
                p.colorValue = n;
                changed++;
            }
            if (changed > 0)
            {
                Undo.RecordObject(c, "Apply VideoRBI Theme");
                so.ApplyModifiedProperties();
                Record(c);
            }
            return changed;
        }

        static int FindSlot(Color v, Color[][] themes)
        {
            foreach (Color[] slots in themes)
            {
                for (int i = 0; i < slots.Length; i++)
                {
                    if (Mathf.Abs(slots[i].r - v.r) < Match && Mathf.Abs(slots[i].g - v.g) < Match && Mathf.Abs(slots[i].b - v.b) < Match)
                        return i;
                }
            }
            return -1;
        }

        // A light neutral grey or white as one of the text slots (petal0-3: 9-12), by lightness. -1 for anything else.
        static int InkSlot(Color v)
        {
            float hi = Mathf.Max(v.r, Mathf.Max(v.g, v.b)), lo = Mathf.Min(v.r, Mathf.Min(v.g, v.b));
            if (hi - lo > 0.02f || hi < 0.45f)
                return -1;
            if (hi >= 0.95f) return 12;
            if (hi >= 0.85f) return 11;
            if (hi >= 0.7f) return 10;
            return 9;
        }

        static bool Same(Color a, Color b) =>
            Mathf.Abs(a.r - b.r) < 0.0005f && Mathf.Abs(a.g - b.g) < 0.0005f && Mathf.Abs(a.b - b.b) < 0.0005f;

        // Placeholder screens from any theme folder are swapped for the same file in this theme's folder.
        static void SwapScreens(ScreenManager sm, VideoRbiThemeId theme)
        {
            SerializedObject so = new SerializedObject(sm);
            bool any = false;
            foreach (string field in ScreenFields)
            {
                SerializedProperty p = so.FindProperty(field);
                if (p == null || p.objectReferenceValue == null)
                    continue;
                string path = AssetDatabase.GetAssetPath(p.objectReferenceValue);
                if (!path.StartsWith(ScreensRoot + "/"))
                    continue; // the world's own texture: leave it
                string file = Path.GetFileName(path);
                string wanted = theme == VideoRbiThemeId.Rose ? ScreensRoot + "/" + file : ScreensRoot + "/" + theme + "/" + file;
                if (wanted == path)
                    continue;
                Texture tex = AssetDatabase.LoadAssetAtPath<Texture>(wanted);
                if (!tex)
                    continue; // no themed version (the plain black screen): keep it
                p.objectReferenceValue = tex;
                any = true;
            }
            if (any)
            {
                Undo.RecordObject(sm, "Apply VideoRBI Theme");
                so.ApplyModifiedProperties();
                Record(sm);
            }
        }

        // Package materials that come in one version per theme: the audio ring, and the screen whose idle picture
        // is the VideoRBI logo. Other materials are left alone.
        static readonly string[] ThemedMaterials = { "AudioRing", "VideoScreenRBI" };

        static void SwapRing(MeshRenderer mr, VideoRbiThemeId theme)
        {
            Material[] mats = mr.sharedMaterials;
            bool any = false;
            for (int i = 0; i < mats.Length; i++)
            {
                Material m = mats[i];
                if (!m)
                    continue;
                string path = AssetDatabase.GetAssetPath(m);
                if (!path.StartsWith(MaterialsRoot + "/"))
                    continue;
                string file = Path.GetFileNameWithoutExtension(path);
                foreach (string name in ThemedMaterials)
                {
                    if (file != name && file != name + " Dawn" && file != name + " Black" && file != name + " Gray")
                        continue;
                    string wanted = MaterialsRoot + "/" + name + (theme == VideoRbiThemeId.Rose ? "" : " " + theme) + ".mat";
                    Material themed = wanted == path ? null : AssetDatabase.LoadAssetAtPath<Material>(wanted);
                    if (themed)
                    {
                        mats[i] = themed;
                        any = true;
                    }
                    break;
                }
            }
            if (!any)
                return;
            Undo.RecordObject(mr, "Apply VideoRBI Theme");
            mr.sharedMaterials = mats;
            Record(mr);
        }

        static void Record(UnityEngine.Object o)
        {
            EditorUtility.SetDirty(o);
            if (PrefabUtility.IsPartOfPrefabInstance(o))
                PrefabUtility.RecordPrefabInstancePropertyModifications(o);
        }
    }

    /// <summary>VideoRBI > Theme: pick the project's theme and re-skin the players in the scene.</summary>
    public class VideoRbiThemeWindow : EditorWindow
    {
        VideoRbiThemeId selected;
        string status = "";

        void OnEnable() => selected = VideoRbiTheme.Current;

        [MenuItem("VideoRBI/Theme", false, 2)]
        public static void Open()
        {
            VideoRbiThemeWindow w = GetWindow<VideoRbiThemeWindow>(true, "VideoRBI Theme", true);
            w.minSize = w.maxSize = new Vector2(420, 380);
            w.selected = VideoRbiTheme.Current;
            w.Show();
        }

        void OnGUI()
        {
            GUILayout.Space(10);
            GUILayout.Label("Theme", EditorStyles.boldLabel);
            GUILayout.Label("New players use this theme. E_DX Rose is the default.", EditorStyles.wordWrappedMiniLabel);
            GUILayout.Space(6);

            foreach (VideoRbiThemeId id in (VideoRbiThemeId[])Enum.GetValues(typeof(VideoRbiThemeId)))
            {
                Rect row = EditorGUILayout.BeginHorizontal(EditorStyles.helpBox, GUILayout.Height(40));
                bool on = GUILayout.Toggle(selected == id, " " + VideoRbiTheme.Label(id) + (id == VideoRbiThemeId.Rose ? "  (default)" : ""),
                    EditorStyles.radioButton, GUILayout.Width(170), GUILayout.Height(34));
                if (on)
                    selected = id;
                GUILayout.FlexibleSpace();
                Rect sw = GUILayoutUtility.GetRect(200, 26, GUILayout.Width(200));
                DrawSwatches(sw, id);
                EditorGUILayout.EndHorizontal();
            }

            GUILayout.Space(10);
            using (new EditorGUI.DisabledScope(selected == VideoRbiTheme.Current))
            {
                if (GUILayout.Button("Use " + VideoRbiTheme.Label(selected) + " for new players", GUILayout.Height(26)))
                {
                    VideoRbiTheme.Current = selected;
                    status = VideoRbiTheme.Label(selected) + " is now this project's theme.";
                }
            }
            if (GUILayout.Button("Apply " + VideoRbiTheme.Label(selected) + " to every player in this scene", GUILayout.Height(26)))
            {
                int n = VideoRbiTheme.ApplyToScene(selected);
                status = n == 0 ? "There are no VideoRBI players in this scene." : $"Applied {VideoRbiTheme.Label(selected)} to {n} player{(n == 1 ? "" : "s")}.";
            }

            GUILayout.Space(6);
            if (status != "")
                EditorGUILayout.HelpBox(status, MessageType.Info);
            GUILayout.Label("Colours and screens you've changed yourself are left alone. Undo works as normal.", EditorStyles.wordWrappedMiniLabel);
        }

        // Background, button, slider, accent, highlight and text, from the theme's slots.
        static void DrawSwatches(Rect r, VideoRbiThemeId id)
        {
            Color[] s = VideoRbiTheme.Slots(id);
            int[] show = { 1, 2, 4, 6, 8, 11 };
            float w = r.width / show.Length;
            for (int i = 0; i < show.Length; i++)
                EditorGUI.DrawRect(new Rect(r.x + i * w + 1, r.y, w - 2, r.height), s[show[i]]);
        }
    }
}
