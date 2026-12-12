// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharpEditor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace RBI
{
    /// <summary>
    /// Creates CommonRBI's components: from the GameObject menu, or from the "+" buttons in inspectors.
    /// Everything is built in code, so there are no prefabs to keep in step.
    /// </summary>
    public static class CommonMenu
    {
        // Rose palette
        static readonly Color PanelColor = new Color32(0x16, 0x0c, 0x12, 0xf0);
        static readonly Color TitleColor = new Color32(0xf3, 0xc1, 0xc9, 0xff);
        static readonly Color TextColor = new Color32(0xf1, 0xdf, 0xe3, 0xff);
        static readonly Color QuietColor = new Color32(0xb9, 0xa0, 0xa7, 0xff);

        [MenuItem("GameObject/CommonRBI/Access Control", false, 100)]
        static void MenuAccessControl()
        {
            Selection.activeObject = CreateAccessControl(Selection.activeTransform);
        }

        [MenuItem("GameObject/CommonRBI/Debug Log", false, 101)]
        static void MenuDebugLog()
        {
            Selection.activeObject = CreateDebugLog(Selection.activeTransform, "Debug Log");
        }

        [MenuItem("GameObject/CommonRBI/Debug State", false, 102)]
        static void MenuDebugState()
        {
            Selection.activeObject = CreateDebugState(Selection.activeTransform, "Component State");
        }

        public static GameObject CreateAccessControl(Transform parent)
        {
            GameObject obj = MenuUtil.AddEmptyObject("Access Control", parent);
            UdonSharpUndo.AddComponent<AccessControl>(obj);
            return obj;
        }

        public static GameObject CreateDebugLog(Transform parent, string title)
        {
            GameObject canvas = _Panel("Debug Log", parent, new Vector2(800, 900));
            Text titleText = _Text(canvas.transform, "Title", title, 40, TitleColor, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -70), new Vector2(-24, -16));
            Text body = _Text(canvas.transform, "Lines", "", 22, TextColor, FontStyle.Normal, new Vector2(0, 0), new Vector2(1, 1), new Vector2(24, 20), new Vector2(-24, -80));
            body.alignment = TextAnchor.LowerLeft;
            body.verticalOverflow = VerticalWrapMode.Truncate;

            DebugLog log = UdonSharpUndo.AddComponent<DebugLog>(canvas);
            log.title = title;
            log.titleText = titleText;
            log.debugText = body;
            log.vrcLogging = true;
            return canvas;
        }

        public static GameObject CreateDebugState(Transform parent, string title)
        {
            GameObject canvas = _Panel("Debug State", parent, new Vector2(700, 900));
            Text titleText = _Text(canvas.transform, "Title", title, 40, TitleColor, FontStyle.Bold, new Vector2(0, 1), new Vector2(1, 1), new Vector2(24, -70), new Vector2(-24, -16));
            Text keys = _Text(canvas.transform, "Keys", "", 22, QuietColor, FontStyle.Normal, new Vector2(0, 0), new Vector2(0.5f, 1), new Vector2(24, 20), new Vector2(-8, -80));
            Text values = _Text(canvas.transform, "Values", "", 22, TextColor, FontStyle.Normal, new Vector2(0.5f, 0), new Vector2(1, 1), new Vector2(8, 20), new Vector2(-24, -80));

            DebugState state = UdonSharpUndo.AddComponent<DebugState>(canvas);
            state.title = title;
            state.titleText = new[] { titleText };
            state.keyCol = new[] { keys };
            state.valCol = new[] { values };
            return canvas;
        }

        /// <summary>For an inspector's "+" button: adds a Debug Log next to the component.</summary>
        public static DebugLogProvider AddDebugLogForComponent(Object target)
        {
            Component component = target as Component;
            if (!component)
                return null;
            GameObject obj = CreateDebugLog(component.transform.parent, component.gameObject.name + " Log");
            return obj.GetComponent<DebugLog>();
        }

        public static DebugState AddDebugStateForComponent(Object target)
        {
            Component component = target as Component;
            if (!component)
                return null;
            GameObject obj = CreateDebugState(component.transform.parent, component.gameObject.name + " State");
            return obj.GetComponent<DebugState>();
        }

        public static AccessControl AddAccessControlForComponent(Object target)
        {
            Component component = target as Component;
            if (!component)
                return null;
            GameObject obj = CreateAccessControl(component.transform);
            return obj.GetComponent<AccessControl>();
        }

        // ---- Building the panels ----

        static GameObject _Panel(string name, Transform parent, Vector2 size)
        {
            GameObject obj = MenuUtil.AddEmptyObject(name, parent);
            Canvas canvas = Undo.AddComponent<Canvas>(obj);
            canvas.renderMode = RenderMode.WorldSpace;
            Undo.AddComponent<CanvasScaler>(obj);

            RectTransform rect = obj.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.localScale = Vector3.one * 0.001f;

            Image background = Undo.AddComponent<Image>(obj);
            background.color = PanelColor;
            return obj;
        }

        static Text _Text(Transform parent, string name, string text, int size, Color color, FontStyle style, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            GameObject obj = new GameObject(name, typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(obj, "Create " + name);
            obj.transform.SetParent(parent, false);

            RectTransform rect = (RectTransform)obj.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.offsetMin = offsetMin;
            rect.offsetMax = offsetMax;

            Text label = obj.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.text = text;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.supportRichText = true;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.alignment = TextAnchor.UpperLeft;
            label.raycastTarget = false;
            return label;
        }
    }
}
