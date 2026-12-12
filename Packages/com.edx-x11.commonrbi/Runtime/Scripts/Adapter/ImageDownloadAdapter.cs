// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace RBI.Adapter
{
    /// <summary>
    /// Lets a component use any image loader. When the image is ready, the adapter sets the texture in
    /// <c>textureArgName</c> on the handler and calls <c>eventName</c> on it.
    /// </summary>
    public abstract class ImageDownloadAdapter : UdonSharpBehaviour
    {
        public abstract void _RequestImage(VRCUrl url, Component handler, string eventName, string textureArgName);
        public abstract void _ReleaseImage(Texture texture);
    }
}
