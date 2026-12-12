// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;
using VRC.SDK3.Data;
using VRC.SDKBase;

namespace RBI
{
    /// <summary>
    /// A zone that keeps a list of every player inside it, local and remote.
    ///
    /// VRChat's trigger events for remote players can be missed or arrive out of step, so in Position mode
    /// each event is confirmed against where the player actually is. A player whose position doesn't agree yet
    /// is "monitored" and rechecked often until it does. Occasional sweeps also catch anyone who slipped in or
    /// out without an event.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class TrackedZoneTrigger : ZoneTrigger
    {
        [Tooltip("Trust trigger events as they come, or confirm them against player positions")]
        [SerializeField] protected internal ZoneTriggerMode triggerMode = ZoneTriggerMode.Position;
        [Tooltip("How close (metres) to a collider counts as inside")]
        [SerializeField] protected internal float positionRadius = 0.1f;
        [Tooltip("Seconds between rechecks of a player whose position doesn't match their trigger event yet")]
        [SerializeField] protected internal float monitorTriggerInterval = 0.1f;
        [Tooltip("Regularly check that tracked players are still inside")]
        [SerializeField] protected internal bool checkForRemove = true;
        [Tooltip("Seconds between those checks")]
        [SerializeField] protected internal float removeCheckInterval = 5f;
        [Tooltip("Regularly check for players inside who weren't seen entering")]
        [SerializeField] protected internal bool checkForAdd = false;
        [Tooltip("Seconds between those checks")]
        [SerializeField] protected internal float addCheckInterval = 5f;
        [SerializeField] protected internal DebugLog debugLog;
        [SerializeField] protected internal bool vrcLog;

        // playerId -> player, for players inside
        protected DataDictionary trackingData;
        // playerId -> true (waiting to be inside) or false (waiting to be outside)
        protected DataDictionary monitoring;

        bool logOn;
        bool monitorQueued;
        VRCPlayerApi[] playerBuffer;

        public override bool IsTracking
        {
            get { return true; }
        }

        /// <summary>Players currently counted as inside.</summary>
        public virtual int TrackedPlayerCount
        {
            get
            {
                _EnsureInit();
                return trackingData.Count;
            }
        }

        /// <summary>Players whose position is still being confirmed.</summary>
        public virtual int MonitoringPlayerCount
        {
            get
            {
                _EnsureInit();
                return monitoring.Count;
            }
        }

        protected override void _Init()
        {
            base._Init();
            logOn = vrcLog || Utilities.IsValid(debugLog);
            trackingData = new DataDictionary();
            monitoring = new DataDictionary();

            // Start the sweeps at random offsets so many zones don't all check on the same frame
            if (checkForRemove && removeCheckInterval > 0)
                SendCustomEventDelayedSeconds(nameof(_InternalCheckMembership), removeCheckInterval * Random.value);
            if (checkForAdd && addCheckInterval > 0)
                SendCustomEventDelayedSeconds(nameof(_InternalCheckAdd), addCheckInterval * Random.value);
        }

        public override bool _PlayerInZone(VRCPlayerApi player)
        {
            _EnsureInit();
            return Utilities.IsValid(player) && trackingData.ContainsKey(player.playerId);
        }

        /// <summary>The players inside, as a list of VRCPlayerApi references.</summary>
        public virtual DataList _GetTrackedPlayers()
        {
            _EnsureInit();
            return trackingData.GetValues();
        }

        public override ZonePlayerType PlayerType
        {
            set
            {
                if (value == ZonePlayerType.Legacy || value == playerType)
                    return;

                playerType = value;
                _UpdateHandlers(EVENT_PLAYER_TYPE_CHANGED);
                _RB_Log($"Player type now {value}");

                // Drop players the new type excludes, then pick up anyone it now includes
                DataList tracked = trackingData.GetValues();
                for (int i = 0; i < tracked.Count; i++)
                {
                    if (!tracked.TryGetValue(i, out DataToken token))
                        continue;
                    VRCPlayerApi player = (VRCPlayerApi)token.Reference;
                    if (Utilities.IsValid(player) && !_PlayerValidForType(player))
                        _RB_Remove(player, "type change");
                }
                _InternalCheckAddOnce();
            }
        }

        // ---- Trigger and world events ----

        public override void _PlayerTriggerEnter(VRCPlayerApi player)
        {
            _EnsureInit();
            if (!_PlayerValidForType(player))
                return;
            _RB_Log($"Trigger enter: {player.displayName}");

            if (triggerMode == ZoneTriggerMode.CapsuleTrigger)
                _RB_Add(player, "trigger");
            else
                _RB_Confirm(player, true);
        }

        public override void _PlayerTriggerExit(VRCPlayerApi player)
        {
            _EnsureInit();
            if (!_PlayerValidForType(player))
                return;
            _RB_Log($"Trigger exit: {player.displayName}");

            if (triggerMode == ZoneTriggerMode.CapsuleTrigger)
                _RB_Remove(player, "trigger");
            else
                _RB_Confirm(player, false);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            _EnsureInit();
            if (triggerMode == ZoneTriggerMode.Position && _PlayerValidForType(player) && _RB_Inside(player))
                _RB_Add(player, "joined inside");
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            _EnsureInit();
            if (!Utilities.IsValid(player))
                return;
            monitoring.Remove(player.playerId);
            _RB_Remove(player, "left the instance");
        }

        // ---- Position checks ----

        bool _RB_Inside(VRCPlayerApi player)
        {
            return _PlayerPositionInZone(player, positionRadius);
        }

        // Apply the event if the player's position agrees; otherwise keep checking until it does
        void _RB_Confirm(VRCPlayerApi player, bool entering)
        {
            if (_RB_Inside(player) == entering)
            {
                monitoring.Remove(player.playerId);
                if (entering)
                    _RB_Add(player, "trigger");
                else
                    _RB_Remove(player, "trigger");
                return;
            }

            monitoring.SetValue(player.playerId, entering);
            _RB_QueueMonitor();
        }

        void _RB_QueueMonitor()
        {
            if (monitorQueued || monitoring.Count == 0)
                return;
            monitorQueued = true;
            SendCustomEventDelayedSeconds(nameof(_InternalOnMonitorUpdate), Mathf.Max(0.02f, monitorTriggerInterval));
        }

        public void _InternalOnMonitorUpdate()
        {
            monitorQueued = false;

            DataList ids = monitoring.GetKeys();
            for (int i = 0; i < ids.Count; i++)
            {
                if (!ids.TryGetValue(i, out DataToken idToken))
                    continue;
                int id = idToken.Int;
                VRCPlayerApi player = VRCPlayerApi.GetPlayerById(id);
                if (!Utilities.IsValid(player) || !_PlayerValidForType(player) || !monitoring.TryGetValue(id, out DataToken wantToken))
                {
                    monitoring.Remove(id);
                    continue;
                }

                bool wantInside = wantToken.Boolean;
                if (_RB_Inside(player) != wantInside)
                    continue;

                monitoring.Remove(id);
                if (wantInside)
                    _RB_Add(player, "position confirmed");
                else
                    _RB_Remove(player, "position confirmed");
            }

            _RB_QueueMonitor();
        }

        /// <summary>Sweep: removes tracked players who are no longer inside.</summary>
        public void _InternalCheckMembership()
        {
            if (triggerMode == ZoneTriggerMode.Position)
            {
                DataList ids = trackingData.GetKeys();
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!ids.TryGetValue(i, out DataToken idToken) || !trackingData.TryGetValue(idToken, out DataToken playerToken))
                        continue;
                    int id = idToken.Int;
                    VRCPlayerApi player = (VRCPlayerApi)playerToken.Reference;
                    if (!Utilities.IsValid(player))
                        trackingData.Remove(id);    // gone without a leave event; nobody to report
                    else if (!monitoring.ContainsKey(id) && !_RB_Inside(player))
                        _RB_Remove(player, "sweep");
                }
            }

            if (checkForRemove && removeCheckInterval > 0)
                SendCustomEventDelayedSeconds(nameof(_InternalCheckMembership), removeCheckInterval);
        }

        /// <summary>Sweep: adds players found inside who weren't tracked.</summary>
        public void _InternalCheckAdd()
        {
            _InternalCheckAddOnce();
            if (checkForAdd && addCheckInterval > 0)
                SendCustomEventDelayedSeconds(nameof(_InternalCheckAdd), addCheckInterval);
        }

        void _InternalCheckAddOnce()
        {
            int count = VRCPlayerApi.GetPlayerCount();
            if (playerBuffer == null || playerBuffer.Length < count)
                playerBuffer = new VRCPlayerApi[count];
            VRCPlayerApi.GetPlayers(playerBuffer);

            for (int i = 0; i < count; i++)
            {
                VRCPlayerApi player = playerBuffer[i];
                if (!_PlayerValidForType(player) || trackingData.ContainsKey(player.playerId) || monitoring.ContainsKey(player.playerId))
                    continue;
                if (_RB_Inside(player))
                    _RB_Add(player, "sweep");
            }
        }

        // ---- Membership ----

        void _RB_Add(VRCPlayerApi player, string reason)
        {
            if (!Utilities.IsValid(player) || trackingData.ContainsKey(player.playerId))
                return;

            trackingData.SetValue(player.playerId, new DataToken(player));
            _RB_Log($"{player.displayName} inside ({reason}), {trackingData.Count} tracked");
            _UpdateHandlers(EVENT_PLAYER_ENTER, player);
        }

        void _RB_Remove(VRCPlayerApi player, string reason)
        {
            if (!Utilities.IsValid(player) || !trackingData.Remove(player.playerId))
                return;

            _RB_Log($"{player.displayName} outside ({reason}), {trackingData.Count} tracked");
            _UpdateHandlers(EVENT_PLAYER_LEAVE, player);
        }

        void _RB_Log(string message)
        {
            if (!logOn)
                return;
            if (vrcLog)
                Debug.Log($"[CommonRBI:TrackedZoneTrigger] {gameObject.name}: {message}");
            if (Utilities.IsValid(debugLog))
                debugLog._Write("TrackedZone", $"{gameObject.name}: {message}");
        }
    }
}
