// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UnityEditor;
using UnityEngine;

namespace RBI
{
    /// <summary>Small inspector-drawing helpers shared by RBI packages.</summary>
    public class RBIGUI
    {
        public static class Styles
        {
            static GUIStyle boldFoldout;

            /// <summary>A foldout with a bold label, for section headings.</summary>
            public static GUIStyle BoldFoldout
            {
                get
                {
                    if (boldFoldout == null)
                        boldFoldout = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold };
                    return boldFoldout;
                }
            }
        }

        public static float indentUnit = 15;
        public static GUIContent labelDefaultAdd = new GUIContent("+");

        /// <summary>Draws the label and returns the rectangle left for the field.</summary>
        protected static Rect DrawPrefix(Rect rect, int indentLevel, GUIContent label)
        {
            Rect field = EditorGUI.PrefixLabel(rect, label);
            field.x -= indentLevel * indentUnit;
            return field;
        }

        protected static Rect Indent(Rect rect, int indentLevel)
        {
            rect.x += indentLevel * indentUnit;
            return rect;
        }

        /// <summary>Two whole-number boxes, "width x height".</summary>
        public static Vector2Int DrawSizeField(Rect rect, int indentLevel, GUIContent label, Vector2Int size)
        {
            Rect field = DrawPrefix(Indent(rect, indentLevel), indentLevel, label);
            const float gap = 5, cross = 8;
            float boxWidth = (field.width - cross - gap * 2) / 2;

            Rect box = new Rect(field.x, field.y, boxWidth, field.height);
            int width = EditorGUI.DelayedIntField(box, size.x);
            box.x += boxWidth + gap;
            box.width = cross;
            EditorGUI.LabelField(box, "x");
            box.x += cross + gap;
            box.width = boxWidth;
            int height = EditorGUI.DelayedIntField(box, size.y);
            return new Vector2Int(width, height);
        }

        /// <summary>Two labelled tick boxes side by side on one line.</summary>
        public static void DrawToggle2(Rect rect, int indentLevel, GUIContent label, GUIContent label1, SerializedProperty prop1, GUIContent label2, SerializedProperty prop2)
        {
            Rect field = DrawPrefix(Indent(rect, indentLevel), indentLevel, label);
            float half = field.width / 2;
            _Toggle(new Rect(field.x, field.y, half, field.height), label1, prop1);
            _Toggle(new Rect(field.x + half, field.y, half, field.height), label2, prop2);
        }

        static void _Toggle(Rect rect, GUIContent label, SerializedProperty prop)
        {
            prop.boolValue = EditorGUI.Toggle(new Rect(rect.x, rect.y, 18, rect.height), prop.boolValue);
            EditorGUI.LabelField(new Rect(rect.x + 20, rect.y, rect.width - 20, rect.height), label);
        }

        /// <summary>An object field with a small button after it. Returns true when the button is pressed.</summary>
        public static bool DrawObjectFieldWithAdd(SerializedProperty property, GUIContent label)
        {
            return DrawObjectFieldWithAdd(property, label, labelDefaultAdd);
        }

        public static bool DrawObjectFieldWithAdd(SerializedProperty property, GUIContent label, GUIContent addLabel)
        {
            Rect rect = EditorGUILayout.GetControlRect();
            return DrawObjectFieldWithAdd(rect, EditorGUI.indentLevel, label, property, addLabel);
        }

        public static bool DrawObjectFieldWithAdd(Rect rect, int indentLevel, GUIContent label, SerializedProperty prop)
        {
            return DrawObjectFieldWithAdd(rect, indentLevel, label, prop, labelDefaultAdd);
        }

        public static bool DrawObjectFieldWithAdd(Rect rect, int indentLevel, GUIContent label, SerializedProperty prop, GUIContent addLabel)
        {
            return DrawObjectFieldWithAdd(rect, indentLevel, label, prop, addLabel, EditorGUIUtility.singleLineHeight + 4);
        }

        public static bool DrawObjectFieldWithAdd(Rect rect, int indentLevel, GUIContent label, SerializedProperty prop, GUIContent addLabel, float addWidth)
        {
            return DrawObjectFieldWithAdd(rect, indentLevel, label, prop, addLabel, addWidth, GUI.backgroundColor);
        }

        public static bool DrawObjectFieldWithAdd(Rect rect, int indentLevel, GUIContent label, SerializedProperty prop, GUIContent addLabel, float addWidth, Color buttonColor)
        {
            // EditorGUI.PrefixLabel already honours EditorGUI.indentLevel here
            Rect field = EditorGUI.PrefixLabel(rect, label);
            Rect button = new Rect(field.xMax - addWidth, field.y, addWidth, field.height);
            field.width -= addWidth + EditorGUIUtility.standardVerticalSpacing;

            int savedIndent = EditorGUI.indentLevel;
            EditorGUI.indentLevel = 0;
            EditorGUI.ObjectField(field, prop, GUIContent.none);
            EditorGUI.indentLevel = savedIndent;

            Color saved = GUI.backgroundColor;
            GUI.backgroundColor = buttonColor;
            bool pressed = GUI.Button(button, addLabel, EditorStyles.miniButton);
            GUI.backgroundColor = saved;
            return pressed;
        }
    }
}
