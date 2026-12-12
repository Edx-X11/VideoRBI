// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UnityEngine;
using VRC.SDK3.UdonNetworkCalling;
using VRC.SDKBase;
using VRC.Udon.Common;

namespace RBI
{
    /// <summary>
    /// DebugEventBase for synced components that only certain players may control, as decided by an AccessControl.
    ///
    /// With no AccessControl, everyone has access. With one:
    /// - enforceOwnershipTransfer: ownership can only move to a player with access.
    /// - reclaimOwnership: if ownership ends up with someone without access, the player with access and the
    ///   lowest player id takes it back.
    /// - syncGateEnabled: synced data from an owner without access is thrown away. The subclass keeps a copy of
    ///   the last accepted state (_CaptureSyncShadow) and puts it back (_RestoreSyncShadow).
    /// </summary>
    public abstract class AccessEventBase : DebugEventBase
    {
        [Header("Access Control")]
        [Tooltip("Decides who can control this component. Leave empty to let anyone.")]
        [SerializeField] protected internal AccessControl accessControl;
        [Tooltip("Only let ownership move to players with access")]
        [SerializeField] protected internal bool enforceOwnershipTransfer = true;
        [Tooltip("If someone without access ends up owning this, a player with access takes it back")]
        [SerializeField] protected internal bool reclaimOwnership = true;
        [Tooltip("Ignore synced changes from an owner without access")]
        [SerializeField] protected internal bool syncGateEnabled = false;
        [Tooltip("Log access and ownership decisions")]
        [SerializeField] protected internal bool includeAccessLogging;

        protected bool hasAccessControl = false;

        bool anyoneAllowed = true;
        bool ownershipFree = true;
        bool accessLogOn;
        int accessChannel = -1;
        bool reclaimPending;
        bool haveAcceptedState;
        VRCPlayerApi[] playerBuffer;

        public AccessControl AccessControl
        {
            get { return accessControl; }
        }

        public void _SetAccessControl(AccessControl accessControl)
        {
            this.accessControl = accessControl;
            _RefreshDebugFlags();
        }

        public bool AccessLogging
        {
            get { return includeAccessLogging; }
            set
            {
                includeAccessLogging = value;
                _RefreshDebugFlags();
            }
        }

        /// <summary>Override to return true if the subclass implements the sync-shadow methods.</summary>
        public virtual bool SupportsStrictSync
        {
            get { return false; }
        }

        public string OwnerName
        {
            get
            {
                VRCPlayerApi owner = Networking.GetOwner(gameObject);
                return Utilities.IsValid(owner) ? owner.displayName : "[INVALID]";
            }
        }

        protected override void _RefreshDebugFlags()
        {
            base._RefreshDebugFlags();

            hasAccessControl = accessControl;
            anyoneAllowed = !hasAccessControl;
            ownershipFree = anyoneAllowed || !enforceOwnershipTransfer;

            accessChannel = _RegisterLogChannel("access");
            accessLogOn = logProvider && includeAccessLogging;
        }

        void _RB_AccessLog(string message)
        {
            if (accessLogOn)
                logProvider._WriteInfo(accessChannel, message);
        }

        // ---- Access checks ----

        /// <summary>True if the local player may control this component.</summary>
        protected virtual bool _AccessCheck()
        {
            return anyoneAllowed || accessControl._LocalHasAccess();
        }

        /// <summary>True if the given player may control this component.</summary>
        protected virtual bool _AccessCheck(VRCPlayerApi player)
        {
            return anyoneAllowed || accessControl._HasAccess(player);
        }

        protected bool _OwnerHasAccess()
        {
            return _AccessCheck(Networking.GetOwner(gameObject));
        }

        /// <summary>If the local player has access, makes them the owner (if they aren't already) and returns true.</summary>
        protected bool _AccessOwnershipCheck()
        {
            if (!_AccessCheck())
                return false;

            if (!Networking.IsOwner(gameObject))
            {
                Networking.SetOwner(Networking.LocalPlayer, gameObject);
                _AccessOwnershipChange();
            }
            return true;
        }

        protected virtual void _AccessOwnershipChange() { }
        protected virtual void _OnOwnerChanged() { }

        // ---- Ownership ----

        public override bool OnOwnershipRequest(VRCPlayerApi requestingPlayer, VRCPlayerApi requestedOwner)
        {
            if (ownershipFree)
                return true;

            bool allowed = _AccessCheck(requestedOwner);
            _RB_AccessLog($"Ownership request for {_RB_Describe(requestedOwner)}: {(allowed ? "allowed" : "refused")}");
            return allowed;
        }

        public override void OnOwnershipTransferred(VRCPlayerApi player)
        {
            _RB_AccessLog($"Ownership moved to {_RB_Describe(player)}");
            _OnOwnerChanged();

            if (reclaimOwnership && !anyoneAllowed && !_OwnerHasAccess())
                _RB_QueueReclaim();
        }

        void _RB_QueueReclaim()
        {
            if (reclaimPending || !_AccessCheck() || !_RB_LocalIsFirstWithAccess())
                return;

            reclaimPending = true;
            SendCustomEventDelayedSeconds(nameof(_InternalReclaimOwnership), 0.5f);
        }

        public void _InternalReclaimOwnership()
        {
            reclaimPending = false;

            // Things may have settled in the half second since this was queued
            if (!reclaimOwnership || anyoneAllowed || Networking.IsOwner(gameObject) || _OwnerHasAccess())
                return;
            if (!_AccessCheck() || !_RB_LocalIsFirstWithAccess())
                return;

            _RB_AccessLog($"Taking ownership back from {_RB_Describe(Networking.GetOwner(gameObject))}");
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
            RequestSerialization();
        }

        // Exactly one player should reclaim: the one with access and the lowest player id
        bool _RB_LocalIsFirstWithAccess()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (!Utilities.IsValid(local))
                return false;

            int count = VRCPlayerApi.GetPlayerCount();
            if (playerBuffer == null || playerBuffer.Length < count)
                playerBuffer = new VRCPlayerApi[count];
            VRCPlayerApi.GetPlayers(playerBuffer);

            for (int i = 0; i < count; i++)
            {
                VRCPlayerApi other = playerBuffer[i];
                if (Utilities.IsValid(other) && other.playerId < local.playerId && accessControl._HasAccess(other))
                    return false;
            }
            return true;
        }

        /// <summary>Anyone can ask the owner to send its state again (for example after a rejected change).</summary>
        [NetworkCallable]
        public void RequestOwnerSync()
        {
            _RB_AccessLog("Owner sync requested");
            if (Networking.IsOwner(gameObject))
                RequestSerialization();
        }

        string _RB_Describe(VRCPlayerApi player)
        {
            return Utilities.IsValid(player) ? $"{player.displayName} ({player.playerId})" : "nobody";
        }

        // ---- Sync gate ----

        public override void OnDeserialization(DeserializationResult result)
        {
            base.OnDeserialization(result);

            if (!syncGateEnabled || anyoneAllowed || _OwnerHasAccess())
            {
                _CaptureSyncShadow();
                haveAcceptedState = true;
                _OnSyncApplied(result);
                return;
            }

            _RB_AccessLog($"Ignored synced change from {OwnerName}, who doesn't have access");
            _RestoreSyncShadow();
            if (haveAcceptedState)
                _OnSyncReverted(result);
            else
                _OnSyncBlocked(result);
        }

        public override void OnPostSerialization(SerializationResult result)
        {
            if (!result.success)
                _RB_AccessLog("Sending synced data failed");
        }

        /// <summary>Copy the synced fields somewhere safe: this is the last accepted state.</summary>
        protected virtual void _CaptureSyncShadow() { }
        /// <summary>Put the synced fields back to the last accepted state.</summary>
        protected virtual void _RestoreSyncShadow() { }
        protected virtual void _OnSyncApplied(DeserializationResult result) { }
        /// <summary>A change was refused and the earlier state put back.</summary>
        protected virtual void _OnSyncReverted(DeserializationResult result) { }
        /// <summary>A change was refused before any state had been accepted.</summary>
        protected virtual void _OnSyncBlocked(DeserializationResult result) { }

        /// <summary>Records the current state as accepted, then sends it.</summary>
        protected virtual void _CaptureRequestSerialization()
        {
            _CaptureSyncShadow();
            RequestSerialization();
        }
    }
}
