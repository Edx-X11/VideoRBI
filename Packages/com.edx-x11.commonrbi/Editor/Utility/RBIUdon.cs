// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UnityEditor;
using UnityEngine;
using VRC.Udon;

namespace RBI
{
    /// <summary>Finds Udon behaviours by their program name, for linking to other systems (AudioLink and so on).</summary>
    public class RBIUdon
    {
        /// <summary>Returns the cached behaviour if it still runs the named program, otherwise searches the open scenes.</summary>
        public static UdonBehaviour FindExternal(UdonBehaviour cache, string scriptName)
        {
            if (cache)
            {
                UdonBehaviour found = FindBehaviour(cache.GetComponents<UdonBehaviour>(), scriptName);
                if (found)
                    return found;
            }
            return FindBehaviour(Object.FindObjectsOfType<UdonBehaviour>(), scriptName);
        }

        public static UdonBehaviour FindBehaviour(Component component, string scriptName)
        {
            return FindBehaviour(component.GetComponents<UdonBehaviour>(), scriptName);
        }

        public static UdonBehaviour FindBehaviour(UdonBehaviour[] behaviours, string scriptName)
        {
            if (behaviours == null)
                return null;
            foreach (UdonBehaviour behaviour in behaviours)
            {
                if (behaviour && behaviour.programSource && behaviour.programSource.name == scriptName)
                    return behaviour;
            }
            return null;
        }

        public static void LinkProperty(SerializedProperty property, UdonBehaviour component)
        {
            property.objectReferenceValue = component ? component : null;
        }
    }
}
