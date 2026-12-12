// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System.Collections.Generic;
using UdonSharp;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace RBI
{
    /// <summary>Helpers for GameObject menu items: place prefabs under the selection with undo and unique names.</summary>
    public class MenuUtil
    {
        /// <summary>The T inside the selected (or a parent) M, or null.</summary>
        public static Transform GetComponentRoot<M, T>()
            where M : UdonSharpBehaviour
            where T : UdonSharpBehaviour
        {
            M root = GetObjectOrParent<M>();
            if (!root)
                return null;
            T found = root.GetComponentInChildren<T>(true);
            return found ? found.transform : null;
        }

        /// <summary>The T on the selected object or its nearest parent, or null.</summary>
        public static T GetObjectOrParent<T>() where T : UdonSharpBehaviour
        {
            Transform selected = Selection.activeTransform;
            return selected ? selected.GetComponentInParent<T>(true) : null;
        }

        public static GameObject GetActiveObject()
        {
            return Selection.activeTransform ? Selection.activeTransform.gameObject : null;
        }

        public static GameObject AddPrefabToScene(string path)
        {
            GameObject instance = _Instantiate(path);
            if (!instance)
                return null;

            instance.name = GetUniqueName(instance.name, instance.scene, instance.transform);
            _Finish(instance);
            return instance;
        }

        public static GameObject AddPrefabToActiveOrScene(string path)
        {
            GameObject active = GetActiveObject();
            return active ? AddPrefabToObject(path, active.transform) : AddPrefabToScene(path);
        }

        public static GameObject AddPrefabToObject(string path, Transform parent)
        {
            if (!parent)
                return null;
            GameObject instance = _Instantiate(path);
            if (!instance)
                return null;

            Undo.SetTransformParent(instance.transform, parent, "Parent " + instance.name);
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            instance.transform.localScale = Vector3.one;
            instance.name = GetUniqueName(instance.name, parent, instance.transform);
            _Finish(instance);
            return instance;
        }

        /// <summary>Adds an empty object under <paramref name="parent"/> (or to the scene), with undo.</summary>
        public static GameObject AddEmptyObject(string name, Transform parent)
        {
            GameObject created = new GameObject(name);
            Undo.RegisterCreatedObjectUndo(created, "Create " + name);
            if (parent)
            {
                Undo.SetTransformParent(created.transform, parent, "Parent " + name);
                created.transform.localPosition = Vector3.zero;
                created.transform.localRotation = Quaternion.identity;
                created.transform.localScale = Vector3.one;
                created.name = GetUniqueName(name, parent, created.transform);
            }
            else
                created.name = GetUniqueName(name, created.scene, created.transform);
            _Finish(created);
            return created;
        }

        static GameObject _Instantiate(string path)
        {
            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!asset)
            {
                Debug.LogError("[CommonRBI] Prefab not found: " + path);
                return null;
            }
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            Undo.RegisterCreatedObjectUndo(instance, "Add " + asset.name);
            return instance;
        }

        static void _Finish(GameObject instance)
        {
            EditorUtility.SetDirty(instance);
            EditorGUIUtility.PingObject(instance);
        }

        public static string GetUniqueName(string baseName, Transform parent, Transform exclude = null)
        {
            HashSet<string> taken = new HashSet<string>();
            if (parent)
            {
                foreach (Transform child in parent)
                {
                    if (child != exclude)
                        taken.Add(child.name);
                }
            }
            return GetUniqueName(baseName, taken);
        }

        public static string GetUniqueName(string baseName, Scene scene, Transform exclude = null)
        {
            HashSet<string> taken = new HashSet<string>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.transform != exclude)
                    taken.Add(root.name);
            }
            return GetUniqueName(baseName, taken);
        }

        /// <summary>"Name", or "Name (2)", "Name (3)"... if that's taken.</summary>
        public static string GetUniqueName(string baseName, HashSet<string> siblingNames)
        {
            if (!siblingNames.Contains(baseName))
                return baseName;
            for (int n = 2; ; n++)
            {
                string candidate = $"{baseName} ({n})";
                if (!siblingNames.Contains(candidate))
                    return candidate;
            }
        }
    }
}
