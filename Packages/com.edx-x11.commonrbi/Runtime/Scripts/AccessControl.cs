// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

namespace RBI
{
    /// <summary>
    /// Decides which players may control a component (a video player, a lock, a light switch...).
    ///
    /// Rules are checked in this order: if not enforced, everyone. Then each access handler, which can allow,
    /// deny or pass. Then the built-in rules: anyone, instance owner, instance master, the first player to join,
    /// and the whitelist (names typed here plus any user sources).
    ///
    /// Raises EVENT_VALIDATE whenever the local player's access may have changed.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
    [DefaultExecutionOrder(-1)]
    public class AccessControl : DebugEventBase
    {
        [Header("Who has access")]
        [Tooltip("The player who created the instance")]
        public bool allowInstanceOwner = true;
        [Tooltip("The instance master (usually the longest-present player)")]
        public bool allowMaster = true;
        [Tooltip("Not the master if the instance owner is present")]
        public bool restrictMasterIfOwnerPresent = false;
        [Tooltip("The first player who joined the instance")]
        public bool allowFirstJoin = false;
        [Tooltip("Not the first joiner if the instance owner is present")]
        public bool restrictFirstJoinIfOwnerPresent = false;
        [Tooltip("Players named in the whitelist or a user source")]
        public bool allowWhitelist = false;
        [Tooltip("Everyone")]
        public bool allowAnyone = false;

        [Header("Behaviour")]
        [Tooltip("When off, everyone has access")]
        public bool enforce = true;
        [Tooltip("Recheck access when players join or leave. Master, owner and first-join rules need this.")]
        public bool handleJoinLeaveEvents = true;

        [Header("Whitelist")]
        [Tooltip("Display names of players who have access when the whitelist is allowed")]
        public string[] userWhitelist;
        [Tooltip("Extra lists of player names, such as one loaded from the web")]
        public AccessControlUserSource[] whitelistSources;

        [Header("Custom rules")]
        [Tooltip("Asked first, in order. Each can allow, deny or pass to the next.")]
        public AccessControlHandler[] accessHandlers;

        [UdonSynced] string syncFirstJoin = "";
        [UdonSynced] int syncFirstJoinId = -1;

        public const int EVENT_VALIDATE = 0;
        public const int EVENT_ENFORCE_UPDATE = 1;
        public const int EVENT_USER_SOURCE_VALIDATE = 2;
        public const int EVENT_COUNT = 3;

        bool localWhitelisted;
        bool localIsFirstJoin;
        bool localFixedAccess;      // rules that can't change while we're here: owner, whitelist, anyone
        VRCPlayerApi knownOwner;
        VRCPlayerApi knownMaster;

        protected override int EventCount
        {
            get { return EVENT_COUNT; }
        }

        void Start()
        {
            _EnsureInit();
        }

        protected override void _Init()
        {
            base._Init();
            _SetComponentName("AccessControl", "CommonRBI");

            VRCPlayerApi local = Networking.LocalPlayer;
            if (Utilities.IsValid(local))
            {
                localWhitelisted = _PlayerWhitelisted(local);

                // The object's first owner is the first player in the instance
                if (string.IsNullOrEmpty(syncFirstJoin))
                {
                    if (Networking.IsOwner(gameObject))
                    {
                        syncFirstJoin = local.displayName;
                        syncFirstJoinId = local.playerId;
                        localIsFirstJoin = true;
                        RequestSerialization();
                    }
                }
                else
                    localIsFirstJoin = syncFirstJoin == local.displayName;
            }

            _RB_RefreshOwnerMaster();
            _RB_RefreshFixedAccess();

            if (_usingDebug)
            {
                _DebugLog($"Local player: owner={_RB_LocalIsOwner()} master={_RB_LocalIsMaster()} firstJoin={localIsFirstJoin} whitelisted={localWhitelisted}");
                _DebugLog($"Local access: {_LocalHasAccess()}");
            }

            if (Utilities.IsValid(whitelistSources))
            {
                foreach (AccessControlUserSource source in whitelistSources)
                {
                    if (Utilities.IsValid(source))
                        source._Register(AccessControlUserSource.EVENT_REVALIDATE, this, nameof(_RefreshWhitelistCheck));
                }
            }

            if (Utilities.IsValid(accessHandlers))
            {
                foreach (AccessControlHandler handler in accessHandlers)
                {
                    if (Utilities.IsValid(handler))
                        handler._Register(AccessControlHandler.EVENT_REVALIDATE, this, nameof(_RefreshAccessHandlerCheck));
                }
            }
        }

        protected override void _PostInit()
        {
            _UpdateHandlers(EVENT_VALIDATE);
        }

        // ---- Queries ----

        /// <summary>The first player who joined the instance, if they're still here.</summary>
        public VRCPlayerApi FirstJoin
        {
            get { return syncFirstJoinId >= 0 ? VRCPlayerApi.GetPlayerById(syncFirstJoinId) : null; }
        }

        public string FirstJoinName
        {
            get { return syncFirstJoin; }
        }

        public VRCPlayerApi InstanceOwner
        {
            get { return knownOwner; }
        }

        public VRCPlayerApi Master
        {
            get { return knownMaster; }
        }

        public bool _LocalWhitelisted()
        {
            return localWhitelisted;
        }

        public bool _PlayerWhitelisted(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player))
                return false;

            string name = player.displayName;
            if (Utilities.IsValid(userWhitelist))
            {
                foreach (string entry in userWhitelist)
                {
                    if (entry == name)
                        return true;
                }
            }

            if (Utilities.IsValid(whitelistSources))
            {
                foreach (AccessControlUserSource source in whitelistSources)
                {
                    if (Utilities.IsValid(source) && source._ContainsName(name))
                        return true;
                }
            }
            return false;
        }

        /// <summary>True if the local player has access.</summary>
        public bool _LocalHasAccess()
        {
            if (!enforce)
                return true;

            VRCPlayerApi local = Networking.LocalPlayer;
            if (!Utilities.IsValid(local))
                return false;

            AccessHandlerResult custom = _RB_AskHandlers(local);
            if (custom != AccessHandlerResult.Pass)
                return custom == AccessHandlerResult.Allow;

            return localFixedAccess || _RB_ChangingRules(local, localIsFirstJoin);
        }

        /// <summary>True if the given player has access.</summary>
        public bool _HasAccess(VRCPlayerApi player)
        {
            if (!enforce)
                return true;
            if (!Utilities.IsValid(player))
                return false;
            if (player.isLocal)
                return _LocalHasAccess();

            AccessHandlerResult custom = _RB_AskHandlers(player);
            if (custom != AccessHandlerResult.Pass)
                return custom == AccessHandlerResult.Allow;

            if (allowAnyone)
                return true;
            if (allowInstanceOwner && player.isInstanceOwner)
                return true;
            if (allowWhitelist && _PlayerWhitelisted(player))
                return true;
            return _RB_ChangingRules(player, player.displayName == syncFirstJoin);
        }

        // Master and first-join rules depend on who is in the instance right now
        bool _RB_ChangingRules(VRCPlayerApi player, bool isFirstJoin)
        {
            bool ownerHere = Utilities.IsValid(knownOwner);
            if (allowMaster && player.isMaster && !(restrictMasterIfOwnerPresent && ownerHere))
                return true;
            if (allowFirstJoin && isFirstJoin && !(restrictFirstJoinIfOwnerPresent && ownerHere))
                return true;
            return false;
        }

        AccessHandlerResult _RB_AskHandlers(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(accessHandlers))
                return AccessHandlerResult.Pass;

            foreach (AccessControlHandler handler in accessHandlers)
            {
                if (!Utilities.IsValid(handler))
                    continue;
                AccessHandlerResult result = handler._CheckAccess(player);
                if (result != AccessHandlerResult.Pass)
                    return result;
            }
            return AccessHandlerResult.Pass;
        }

        bool _RB_LocalIsOwner()
        {
            return Utilities.IsValid(Networking.LocalPlayer) && Networking.LocalPlayer.isInstanceOwner;
        }

        bool _RB_LocalIsMaster()
        {
            return Utilities.IsValid(Networking.LocalPlayer) && Networking.LocalPlayer.isMaster;
        }

        bool _RB_RefreshFixedAccess()
        {
            bool before = localFixedAccess;
            localFixedAccess = allowAnyone
                || (allowInstanceOwner && _RB_LocalIsOwner())
                || (allowWhitelist && localWhitelisted);
            return before != localFixedAccess;
        }

        bool _RB_RefreshOwnerMaster()
        {
            VRCPlayerApi owner = Networking.InstanceOwner;
            VRCPlayerApi master = Networking.Master;
            bool changed = owner != knownOwner || master != knownMaster;
            knownOwner = owner;
            knownMaster = master;
            return changed;
        }

        // ---- Changes ----

        bool _RB_WatchesPlayers()
        {
            return handleJoinLeaveEvents && !allowAnyone && (allowMaster || allowInstanceOwner || allowFirstJoin);
        }

        public override void OnPlayerJoined(VRCPlayerApi player)
        {
            _RB_PlayersChanged();
        }

        public override void OnPlayerLeft(VRCPlayerApi player)
        {
            _RB_PlayersChanged();
        }

        void _RB_PlayersChanged()
        {
            if (!_RB_WatchesPlayers())
                return;

            bool ownerMasterChanged = _RB_RefreshOwnerMaster();
            bool accessChanged = _RB_RefreshFixedAccess();
            if (ownerMasterChanged || accessChanged)
                _UpdateHandlers(EVENT_VALIDATE);
        }

        public override void OnDeserialization()
        {
            VRCPlayerApi local = Networking.LocalPlayer;
            if (localIsFirstJoin || !Utilities.IsValid(local) || syncFirstJoin != local.displayName)
                return;

            localIsFirstJoin = true;
            if (_usingDebug) _DebugLog("Local player is the first joiner");
            _Validate();
        }

        /// <summary>Turns enforcement on or off for everyone listening.</summary>
        public void _Enforce(bool state)
        {
            enforce = state;
            _UpdateHandlers(EVENT_VALIDATE);
            _UpdateHandlers(EVENT_ENFORCE_UPDATE);
        }

        /// <summary>Rechecks the whitelist for the local player and tells listeners.</summary>
        public void _Validate()
        {
            _RefreshWhitelistCheck();
        }

        public void _RefreshWhitelistCheck()
        {
            if (Utilities.IsValid(Networking.LocalPlayer))
                localWhitelisted = _PlayerWhitelisted(Networking.LocalPlayer);
            _RB_RefreshFixedAccess();

            if (_usingDebug) _DebugLog($"Whitelist rechecked, local player whitelisted: {localWhitelisted}");
            _UpdateHandlers(EVENT_USER_SOURCE_VALIDATE);
            _UpdateHandlers(EVENT_VALIDATE);
        }

        public void _RefreshAccessHandlerCheck()
        {
            if (_usingDebug) _DebugLog("A custom rule changed");
            _UpdateHandlers(EVENT_VALIDATE);
        }

        public void _AddUserSource(AccessControlUserSource source)
        {
            if (!Utilities.IsValid(source) || _RB_IndexOf(whitelistSources, source) >= 0)
                return;

            whitelistSources = (AccessControlUserSource[])UtilityRBI.ArrayAddElement(whitelistSources, source, typeof(AccessControlUserSource));
            source._Register(AccessControlUserSource.EVENT_REVALIDATE, this, nameof(_RefreshWhitelistCheck));
            _Validate();
        }

        public void _RemoveUserSource(AccessControlUserSource source)
        {
            int index = _RB_IndexOf(whitelistSources, source);
            if (index < 0)
                return;

            whitelistSources = (AccessControlUserSource[])UtilityRBI.ArrayRemoveElement(whitelistSources, index, typeof(AccessControlUserSource));
            source._Unregister(AccessControlUserSource.EVENT_REVALIDATE, this, nameof(_RefreshWhitelistCheck));
            _Validate();
        }

        public void _AddAccessHandler(AccessControlHandler handler)
        {
            if (!Utilities.IsValid(handler) || _RB_IndexOf(accessHandlers, handler) >= 0)
                return;

            accessHandlers = (AccessControlHandler[])UtilityRBI.ArrayAddElement(accessHandlers, handler, typeof(AccessControlHandler));
            handler._Register(AccessControlHandler.EVENT_REVALIDATE, this, nameof(_RefreshAccessHandlerCheck));
            _Validate();
        }

        int _RB_IndexOf(AccessControlUserSource[] list, AccessControlUserSource item)
        {
            if (!Utilities.IsValid(list) || !Utilities.IsValid(item))
                return -1;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == item)
                    return i;
            }
            return -1;
        }

        int _RB_IndexOf(AccessControlHandler[] list, AccessControlHandler item)
        {
            if (!Utilities.IsValid(list) || !Utilities.IsValid(item))
                return -1;
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == item)
                    return i;
            }
            return -1;
        }

        // ---- Debug panel ----

        public override bool SupportsDebugState
        {
            get { return true; }
        }

        protected override void _UpdateDebugState()
        {
            debugState._SetValue("enforce", enforce.ToString());
            debugState._SetValue("localAccess", _LocalHasAccess().ToString());
            debugState._SetValue("localOwner", _RB_LocalIsOwner().ToString());
            debugState._SetValue("localMaster", _RB_LocalIsMaster().ToString());
            debugState._SetValue("localFirstJoin", localIsFirstJoin.ToString());
            debugState._SetValue("localWhitelisted", localWhitelisted.ToString());
            debugState._SetValue("allowOwner", allowInstanceOwner.ToString());
            debugState._SetValue("allowMaster", allowMaster.ToString());
            debugState._SetValue("allowFirstJoin", allowFirstJoin.ToString());
            debugState._SetValue("allowWhitelist", allowWhitelist.ToString());
            debugState._SetValue("allowAnyone", allowAnyone.ToString());
            debugState._SetValue("instanceOwner", Utilities.IsValid(knownOwner) ? knownOwner.displayName : "--");
            debugState._SetValue("master", Utilities.IsValid(knownMaster) ? knownMaster.displayName : "--");
            debugState._SetValue("firstJoin", string.IsNullOrEmpty(syncFirstJoin) ? "--" : syncFirstJoin);
        }
    }
}
