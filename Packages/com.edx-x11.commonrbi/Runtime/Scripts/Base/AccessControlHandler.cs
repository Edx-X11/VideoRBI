// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using VRC.SDKBase;

namespace RBI
{
    /// <summary>What an access handler decided: grant access, refuse it, or leave it to the next rule.</summary>
    public enum AccessHandlerResult
    {
        Allow,
        Deny,
        Pass,
    }

    /// <summary>
    /// A custom rule an AccessControl asks before its own rules. Raise EVENT_REVALIDATE whenever the
    /// rule's answer may have changed.
    /// </summary>
    public abstract class AccessControlHandler : EventBase
    {
        public const int EVENT_REVALIDATE = 0;
        public const int EVENT_COUNT = 1;

        protected override int EventCount
        {
            get { return EVENT_COUNT; }
        }

        void Start()
        {
            _EnsureInit();
        }

        public virtual AccessHandlerResult _CheckAccess(VRCPlayerApi player)
        {
            return AccessHandlerResult.Pass;
        }
    }
}
