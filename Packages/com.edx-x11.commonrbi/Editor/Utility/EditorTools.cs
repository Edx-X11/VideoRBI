// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using UnityEditor;
using UnityEngine;

namespace RBI
{
    public class EditorTools
    {
        /// <summary>
        /// Draws one "Size" box that resizes several parallel arrays together, and keeps a matching
        /// array of foldout states the same length.
        /// </summary>
        public static bool[] MultiArraySize(SerializedObject serializedObject, bool[] foldoutArray, params SerializedProperty[] props)
        {
            if (props == null || props.Length == 0)
                return foldoutArray;

            int size = Mathf.Max(0, EditorGUILayout.DelayedIntField("Size", props[0].arraySize));
            bool changed = false;
            foreach (SerializedProperty prop in props)
            {
                if (prop.arraySize != size)
                {
                    prop.arraySize = size;
                    changed = true;
                }
            }
            if (changed)
                serializedObject.ApplyModifiedProperties();

            if (foldoutArray == null)
                foldoutArray = new bool[size];
            else if (foldoutArray.Length != size)
                Array.Resize(ref foldoutArray, size);
            return foldoutArray;
        }

        public static string GetObjectName(SerializedProperty list, int index)
        {
            UnityEngine.Object item = _Element(list, index);
            return item ? item.name : "";
        }

        public static string GetMeshRendererName(SerializedProperty list, int index)
        {
            return GetObjectName(list, index);
        }

        public static string GetMaterialName(SerializedProperty list, int index)
        {
            return GetObjectName(list, index);
        }

        static UnityEngine.Object _Element(SerializedProperty list, int index)
        {
            if (list == null || index < 0 || index >= list.arraySize)
                return null;
            return list.GetArrayElementAtIndex(index).objectReferenceValue;
        }
    }
}
