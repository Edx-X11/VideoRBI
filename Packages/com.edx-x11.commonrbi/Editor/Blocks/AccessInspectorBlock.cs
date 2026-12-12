// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using UnityEditor;
using UnityEngine;

namespace RBI
{
    [Flags]
    public enum AccessBlockOptions
    {
        None = 0,
        ObjectField = 1 << 0,
        Ownership = 1 << 1,
        SyncGate = 1 << 2,
        Validation = 1 << 3,

        Synced = ObjectField | Ownership | SyncGate | Validation,
        SyncedUngated = ObjectField | Ownership | Validation,
        Unsynced = ObjectField | Validation,
        All = ~0
    }

    /// <summary>The "Security & Access Control" section of an inspector for an AccessEventBase component.</summary>
    public class AccessInspectorBlock
    {
        static bool expanded = true;

        readonly AccessBlockOptions options;
        readonly SerializedObject serializedObject;
        readonly UnityEngine.Object target;
        readonly SerializedProperty accessControl;
        readonly SerializedProperty enforceOwnershipTransfer;
        readonly SerializedProperty reclaimOwnership;
        readonly SerializedProperty syncGateEnabled;
        readonly SerializedProperty accessLogging;

        static readonly GUIContent labelSection = new GUIContent("Security & Access Control");
        static readonly GUIContent labelAccess = new GUIContent("Access Control", "Decides which players can control this. Leave empty to let anyone.");
        static readonly GUIContent labelAccessAdd = new GUIContent("+", "Create an Access Control");
        static readonly GUIContent labelEnforce = new GUIContent("Enforce Ownership Transfer", "Refuse to hand ownership to players without access. Can't stop every case.");
        static readonly GUIContent labelReclaim = new GUIContent("Reclaim Ownership", "If someone without access ends up owning this, a player with access takes it back and re-sends the last good state.");
        static readonly GUIContent labelGate = new GUIContent("Strict Sync", "Throw away synced changes from an owner without access, keeping the last good state. Players can fall out of step if nobody with access is present.");
        static readonly GUIContent labelLogging = new GUIContent("Include Access", "Log access decisions and ownership changes");

        public bool Valid { get; private set; }
        public bool SupportsStrictSync { get; private set; }
        public bool HasAccessControl => Valid && accessControl.objectReferenceValue != null;

        public AccessInspectorBlock(SerializedObject so, AccessBlockOptions options, string accessControlField = "accessControl", string accessLoggingField = "includeAccessLogging")
        {
            serializedObject = so;
            target = so.targetObject;
            this.options = options;

            accessControl = so.FindProperty(accessControlField);
            Valid = accessControl != null;
            if (!Valid)
                return;

            if ((options & AccessBlockOptions.Ownership) != 0)
            {
                enforceOwnershipTransfer = so.FindProperty("enforceOwnershipTransfer");
                reclaimOwnership = so.FindProperty("reclaimOwnership");
            }

            AccessEventBase behaviour = target as AccessEventBase;
            SupportsStrictSync = behaviour != null && behaviour.SupportsStrictSync;
            if (SupportsStrictSync && (options & AccessBlockOptions.SyncGate) != 0)
                syncGateEnabled = so.FindProperty("syncGateEnabled");

            if (accessLoggingField != null)
                accessLogging = so.FindProperty(accessLoggingField);
        }

        /// <summary>Puts the access-logging switch in the debug section.</summary>
        public void ContributeDebugRows(DebugInspectorBlock debug)
        {
            if (debug != null && accessLogging != null)
                debug.AddRow(accessLogging, labelLogging, Valid, indent: 1);
        }

        public void Draw(GUIStyle foldoutStyle)
        {
            if (!Valid)
                return;

            EditorGUILayout.LabelField("", GUI.skin.horizontalSlider);
            expanded = EditorGUILayout.Foldout(expanded, labelSection, true, foldoutStyle);
            if (!expanded)
                return;

            DrawObjectField();
            DrawOptions();
        }

        public void DrawObjectField()
        {
            if (!Valid || (options & AccessBlockOptions.ObjectField) == 0)
                return;

            if (RBIGUI.DrawObjectFieldWithAdd(accessControl, labelAccess, labelAccessAdd))
            {
                AccessControl created = CommonMenu.AddAccessControlForComponent(target);
                if (created)
                {
                    serializedObject.Update();
                    accessControl.objectReferenceValue = created;
                    serializedObject.ApplyModifiedProperties();
                }
            }
        }

        public void DrawOptions()
        {
            if (!Valid)
                return;

            using (new EditorGUI.DisabledScope(!HasAccessControl))
            {
                if (enforceOwnershipTransfer != null)
                    EditorGUILayout.PropertyField(enforceOwnershipTransfer, labelEnforce);
                if (reclaimOwnership != null)
                    EditorGUILayout.PropertyField(reclaimOwnership, labelReclaim);
                if (syncGateEnabled != null)
                    EditorGUILayout.PropertyField(syncGateEnabled, labelGate);
            }

            if ((options & AccessBlockOptions.Validation) != 0)
                DrawValidation();
        }

        public void DrawValidation()
        {
            if (Valid && syncGateEnabled != null && syncGateEnabled.boolValue)
                EditorGUILayout.HelpBox("Strict sync is on. Changes from players without access are thrown away, so players can fall out of step when nobody with access is in the instance.", MessageType.Warning);
        }
    }
}
