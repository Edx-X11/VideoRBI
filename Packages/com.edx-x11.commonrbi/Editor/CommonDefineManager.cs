// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RBI
{
    /// <summary>Adds the COMMON_RBI scripting define, so other code can check whether CommonRBI is installed.</summary>
    [InitializeOnLoad]
    public static class CommonDefineManager
    {
        static CommonDefineManager()
        {
            AddDefinesIfMissing(EditorUserBuildSettings.selectedBuildTargetGroup, "COMMON_RBI");
        }

        public static void AddDefinesIfMissing(BuildTargetGroup group, params string[] wanted)
        {
            List<string> defines = new List<string>(PlayerSettings.GetScriptingDefineSymbolsForGroup(group).Split(';'));
            defines.RemoveAll(string.IsNullOrEmpty);

            List<string> added = new List<string>();
            foreach (string define in wanted)
            {
                if (!defines.Contains(define))
                {
                    defines.Add(define);
                    added.Add(define);
                }
            }

            if (added.Count == 0)
                return;
            PlayerSettings.SetScriptingDefineSymbolsForGroup(group, string.Join(";", defines));
            Debug.Log("[CommonRBI] Added scripting define " + string.Join(", ", added));
        }
    }
}
