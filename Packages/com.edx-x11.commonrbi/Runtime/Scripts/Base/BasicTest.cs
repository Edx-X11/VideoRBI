// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;

namespace RBI
{
    /// <summary>A yes/no check other components can call, such as a custom rule for the URL remapper.</summary>
    public abstract class BasicTest : UdonSharpBehaviour
    {
        public abstract bool _Test();
    }
}
