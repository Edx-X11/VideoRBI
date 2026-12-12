// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UnityEditor;
using UnityEngine;

namespace RBI
{
    /// <summary>Section headers and help boxes for RBI inspectors.</summary>
    public class RBIEditor
    {
        public static bool DrawFoldoutHeader(GUIContent label, bool expanded)
        {
            expanded = EditorGUILayout.Foldout(expanded, label, true);
            EditorGUILayout.Space();
            return expanded;
        }

        public static bool DrawFoldoutHeader(GUIContent label, ref bool expanded)
        {
            expanded = DrawFoldoutHeader(label, expanded);
            return expanded;
        }

        public static bool DrawMainHeader(GUIContent label, bool expanded)
        {
            expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, label);
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();
            return expanded;
        }

        /// <summary>A section header with a help button that opens <paramref name="helpUrl"/>.</summary>
        public static bool DrawMainHeaderHelp(GUIContent label, bool expanded, string helpUrl)
        {
            GUIStyle helpStyle = new GUIStyle(EditorStyles.foldoutHeaderIcon);
            helpStyle.normal.background = EditorGUIUtility.FindTexture("_Help");

            expanded = EditorGUILayout.BeginFoldoutHeaderGroup(expanded, label, null, _ => Application.OpenURL(helpUrl), helpStyle);
            EditorGUILayout.EndFoldoutHeaderGroup();
            EditorGUILayout.Space();
            return expanded;
        }

        public static bool DrawMainHeaderHelp(GUIContent label, ref bool expanded, string helpUrl)
        {
            expanded = DrawMainHeaderHelp(label, expanded, helpUrl);
            return expanded;
        }

        public static void IndentedHelpBox(int level, string message, MessageType messageType)
        {
            EditorGUI.indentLevel += level;
            EditorGUILayout.HelpBox(message, messageType);
            EditorGUI.indentLevel -= level;
        }

        public static void IndentedHelpBox(string message, MessageType messageType)
        {
            IndentedHelpBox(1, message, messageType);
        }
    }
}
