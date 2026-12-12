// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UnityEditor;
using UnityEngine;

namespace RBI
{
    /// <summary>
    /// The "Logging & Debug" section of an inspector: log provider, event logging, debug-state panel,
    /// plus any extra rows another block contributes (such as access logging).
    /// </summary>
    public class DebugInspectorBlock
    {
        public enum DebugBlockAddAction
        {
            None,
            LogProvider,
            DebugState,
        }

        static bool expanded = false;

        readonly SerializedObject serializedObject;
        readonly Object target;
        readonly SerializedProperty logProvider;
        readonly SerializedProperty eventLogging;
        readonly SerializedProperty debugState;

        readonly System.Collections.Generic.List<SerializedProperty> rowProps = new System.Collections.Generic.List<SerializedProperty>();
        readonly System.Collections.Generic.List<GUIContent> rowLabels = new System.Collections.Generic.List<GUIContent>();
        readonly System.Collections.Generic.List<bool> rowValid = new System.Collections.Generic.List<bool>();
        readonly System.Collections.Generic.List<int> rowIndent = new System.Collections.Generic.List<int>();
        readonly System.Collections.Generic.List<bool> rowNeedsProvider = new System.Collections.Generic.List<bool>();

        static readonly GUIContent labelSection = new GUIContent("Logging & Debug");
        static readonly GUIContent labelLog = new GUIContent("Debug Log", "Where this component's log messages go");
        static readonly GUIContent labelLogAdd = new GUIContent("+", "Create a Debug Log panel");
        static readonly GUIContent labelEvents = new GUIContent("Include Events", "Also log every event this component raises (very chatty)");
        static readonly GUIContent labelState = new GUIContent("Debug State", "An in-world panel showing this component's live values");
        static readonly GUIContent labelStateAdd = new GUIContent("+", "Create a Debug State panel");

        public bool Valid { get; private set; }
        public bool UsesDebugState { get; private set; }
        public bool HasProvider => Valid && logProvider.objectReferenceValue != null;
        public bool HasDebugState => debugState != null && debugState.objectReferenceValue != null;

        public DebugInspectorBlock(SerializedObject so, string logProviderField = "logProvider", string eventLoggingField = "includeEventLogging", string debugStateField = "debugState")
        {
            serializedObject = so;
            target = so.targetObject;
            logProvider = so.FindProperty(logProviderField);
            Valid = logProvider != null;
            if (!Valid)
                return;

            eventLogging = eventLoggingField != null ? so.FindProperty(eventLoggingField) : null;
            DebugEventBase behaviour = target as DebugEventBase;
            UsesDebugState = behaviour != null && behaviour.SupportsDebugState;
            if (UsesDebugState && debugStateField != null)
                debugState = so.FindProperty(debugStateField);
        }

        public void AddRow(SerializedProperty property, GUIContent label, bool valid = true, int indent = 0, bool needsProvider = true)
        {
            if (!Valid || property == null || label == null)
                return;
            rowProps.Add(property);
            rowLabels.Add(label);
            rowValid.Add(valid);
            rowIndent.Add(indent);
            rowNeedsProvider.Add(needsProvider);
        }

        public void AddRow(SerializedProperty property, string label, string tooltip, bool valid = true, int indent = 0, bool needsProvider = true)
        {
            AddRow(property, new GUIContent(label, tooltip), valid, indent, needsProvider);
        }

        public void Draw(GUIStyle foldoutStyle)
        {
            if (!Valid)
                return;

            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            expanded = EditorGUILayout.Foldout(expanded, labelSection, true, foldoutStyle);
            if (!expanded)
                return;
            EditorGUILayout.Space();

            if (debugState != null)
            {
                if (RBIGUI.DrawObjectFieldWithAdd(debugState, labelState, labelStateAdd))
                    _Assign(debugState, CommonMenu.AddDebugStateForComponent(target));
                EditorGUILayout.Space();
            }

            if (RBIGUI.DrawObjectFieldWithAdd(logProvider, labelLog, labelLogAdd))
                _Assign(logProvider, CommonMenu.AddDebugLogForComponent(target));

            bool hasProvider = HasProvider;
            EditorGUI.indentLevel++;
            if (eventLogging != null)
            {
                using (new EditorGUI.DisabledScope(!hasProvider))
                    EditorGUILayout.PropertyField(eventLogging, labelEvents);
            }
            EditorGUI.indentLevel--;

            for (int i = 0; i < rowProps.Count; i++)
            {
                EditorGUI.indentLevel += rowIndent[i];
                bool enabled = rowValid[i] && (hasProvider || !rowNeedsProvider[i]);
                using (new EditorGUI.DisabledScope(!enabled))
                    EditorGUILayout.PropertyField(rowProps[i], rowLabels[i]);
                EditorGUI.indentLevel -= rowIndent[i];
            }
        }

        void _Assign(SerializedProperty property, Object created)
        {
            if (!created)
                return;
            serializedObject.Update();
            property.objectReferenceValue = created;
            serializedObject.ApplyModifiedProperties();
        }
    }
}
