// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using VRC.SDKBase;

namespace RBI
{
    /// <summary>
    /// A list of player names an AccessControl can treat as its whitelist (for example one loaded from
    /// a web page). Raise EVENT_REVALIDATE whenever the list changes.
    /// </summary>
    public abstract class AccessControlUserSource : EventBase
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

        public virtual bool _ContainsName(string name)
        {
            return false;
        }

        public virtual bool _ContainsPlayer(VRCPlayerApi player)
        {
            return Utilities.IsValid(player) && _ContainsName(player.displayName);
        }

        public virtual bool _ContainsAnyPlayerInWorld()
        {
            VRCPlayerApi[] players = new VRCPlayerApi[VRCPlayerApi.GetPlayerCount()];
            VRCPlayerApi.GetPlayers(players);
            foreach (VRCPlayerApi player in players)
            {
                if (_ContainsPlayer(player))
                    return true;
            }
            return false;
        }
    }
}
