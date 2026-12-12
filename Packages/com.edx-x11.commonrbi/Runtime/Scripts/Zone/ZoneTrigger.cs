// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace RBI
{
    public enum ZoneTriggerMode
    {
        /// <summary>Trust VRChat's trigger events as they arrive.</summary>
        CapsuleTrigger,
        /// <summary>Confirm each trigger event against the player's actual position.</summary>
        Position,
    }

    public enum ZonePlayerType
    {
        None,
        Local,
        Remote,
        Both,
        /// <summary>Not set yet: worked out from the older localPlayerOnly option.</summary>
        Legacy
    }

    /// <summary>
    /// Raises EVENT_PLAYER_ENTER and EVENT_PLAYER_LEAVE (with the player as the argument) when players
    /// walk into or out of this object's trigger colliders.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class ZoneTrigger : EventBase
    {
        [Tooltip("Set up a listener here in the editor. Listeners can still register at runtime.")]
        public bool configureEvents = false;
        [Tooltip("The behaviour told about players entering and leaving")]
        public UdonBehaviour targetBehavior;
        [Obsolete("Use playerType")]
        [Tooltip("Older option: only react to the local player")]
        public bool localPlayerOnly = true;
        [Tooltip("Which players the zone reacts to")]
        [SerializeField] protected internal ZonePlayerType playerType = ZonePlayerType.Legacy;
        [Tooltip("Method called when a player enters. Leave blank for none.")]
        public string playerEnterEvent;
        [Tooltip("Method called when a player leaves. Leave blank for none.")]
        public string playerLeaveEvent;
        [Tooltip("Variable on the target set to the player before each call. Leave blank for none.")]
        public string playerTargetVariable;

        public const int EVENT_PLAYER_ENTER = 0;
        public const int EVENT_PLAYER_LEAVE = 1;
        public const int EVENT_PLAYER_TYPE_CHANGED = 2;

        protected Collider[] cachedColliders;
        bool localInside;

        protected override int EventCount
        {
            get { return 3; }
        }

        void Start()
        {
            _EnsureInit();
        }

        protected override void _Init()
        {
            cachedColliders = GetComponents<Collider>();

            if (playerType == ZonePlayerType.Legacy)
#pragma warning disable CS0618
                playerType = localPlayerOnly ? ZonePlayerType.Local : ZonePlayerType.Both;
#pragma warning restore CS0618

            if (configureEvents && Utilities.IsValid(targetBehavior))
            {
                if (!string.IsNullOrEmpty(playerEnterEvent))
                    _Register(EVENT_PLAYER_ENTER, targetBehavior, playerEnterEvent, playerTargetVariable);
                if (!string.IsNullOrEmpty(playerLeaveEvent))
                    _Register(EVENT_PLAYER_LEAVE, targetBehavior, playerLeaveEvent, playerTargetVariable);
            }
        }

        /// <summary>True for zones that keep a list of every player inside.</summary>
        public virtual bool IsTracking
        {
            get { return false; }
        }

        public virtual ZonePlayerType PlayerType
        {
            get { return playerType; }
            set
            {
                if (value == ZonePlayerType.Legacy || value == playerType)
                    return;
                if (value != ZonePlayerType.Local && value != ZonePlayerType.Both)
                    localInside = false;
                playerType = value;
                _UpdateHandlers(EVENT_PLAYER_TYPE_CHANGED);
            }
        }

        protected bool _PlayerValidForType(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || playerType == ZonePlayerType.None)
                return false;
            if (player.isLocal)
                return playerType != ZonePlayerType.Remote;
            return playerType != ZonePlayerType.Local;
        }

        public override void OnPlayerTriggerEnter(VRCPlayerApi player)
        {
            _PlayerTriggerEnter(player);
        }

        public override void OnPlayerTriggerExit(VRCPlayerApi player)
        {
            _PlayerTriggerExit(player);
        }

        public virtual void _PlayerTriggerEnter(VRCPlayerApi player)
        {
            _EnsureInit();
            if (!_PlayerValidForType(player))
                return;
            if (player.isLocal)
                localInside = true;
            _UpdateHandlers(EVENT_PLAYER_ENTER, player);
        }

        public virtual void _PlayerTriggerExit(VRCPlayerApi player)
        {
            _EnsureInit();
            if (!_PlayerValidForType(player))
                return;
            if (player.isLocal)
                localInside = false;
            _UpdateHandlers(EVENT_PLAYER_LEAVE, player);
        }

        [Obsolete("Use _PlayerInZone(Networking.LocalPlayer)")]
        public virtual bool _LocalPlayerInZone()
        {
            return localInside;
        }

        /// <summary>
        /// True if the player is inside. A basic zone only knows about the local player;
        /// TrackedZoneTrigger knows about everyone.
        /// </summary>
        public virtual bool _PlayerInZone(VRCPlayerApi player)
        {
            return Utilities.IsValid(player) && player.isLocal && localInside;
        }

        /// <summary>True if the player's position is within <paramref name="radius"/> metres of any enabled collider.</summary>
        public virtual bool _PlayerPositionInZone(VRCPlayerApi player, float radius = 0)
        {
            _EnsureInit();
            if (!Utilities.IsValid(player) || !Utilities.IsValid(cachedColliders))
                return false;

            Vector3 point = player.GetPosition();
            point.y += radius;
            float limit = radius * radius + 0.0001f;
            foreach (Collider c in cachedColliders)
            {
                if (!c || !c.enabled)
                    continue;
                if ((c.ClosestPoint(point) - point).sqrMagnitude <= limit)
                    return true;
            }
            return false;
        }

        public virtual bool _PlayerPositionInZoneTriggering(VRCPlayerApi player, float radius = 0)
        {
            return _PlayerPositionInZone(player, radius);
        }
    }
}
