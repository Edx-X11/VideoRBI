// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System.Runtime.CompilerServices;
using UnityEngine;

[assembly: InternalsVisibleTo("com.edx-x11.commonrbi.Editor")]
[assembly: InternalsVisibleTo("com.edx-x11.videorbi")]
[assembly: InternalsVisibleTo("com.edx-x11.videorbi.Editor")]

namespace RBI
{
    /// <summary>
    /// EventBase with logging and an optional debug-state panel.
    /// Subclasses log with _DebugLog, _DebugWarning, _DebugError, _DebugVerbose and _DebugTrace;
    /// check the matching _usingX flag first to skip building messages nobody will see.
    /// </summary>
    public abstract class DebugEventBase : EventBase
    {
        [Tooltip("Where this component's log messages go. Leave empty for no logging.")]
        [SerializeField] protected internal DebugLogProvider logProvider;
        [Tooltip("Also log every event this component raises (very chatty)")]
        [SerializeField] protected internal bool includeEventLogging = false;
        [Tooltip("An in-world panel that shows this component's live values")]
        [SerializeField] protected internal DebugState debugState;

        protected string componentName = "";
        protected string componentNamespace = "CommonRBI";
        protected int logChannel = -1;
        int eventChannel = -1;

        protected bool _usingError;
        protected bool _usingWarning;
        protected bool _usingDebug;
        protected bool _usingVerbose;
        protected bool _usingTrace;

        protected override void _OnInitDebug()
        {
            _RefreshDebugFlags();
            if (SupportsDebugState && debugState)
                DebugState = debugState;
        }

        public DebugLogProvider LogProvider
        {
            get { return logProvider; }
            set
            {
                logProvider = value;
                _RefreshDebugFlags();
            }
        }

        public virtual void _SetLogProvider(DebugLogProvider provider)
        {
            LogProvider = provider;
        }

        public bool EventLogging
        {
            get { return includeEventLogging; }
            set
            {
                includeEventLogging = value;
                _RefreshDebugFlags();
            }
        }

        /// <summary>Sets the name this component logs under, as "namespace:name".</summary>
        public virtual void _SetComponentName(string componentName, string componentNamespace)
        {
            this.componentName = componentName;
            this.componentNamespace = componentNamespace;
            _RefreshDebugFlags();
        }

        /// <summary>Works out which log levels are live. Call again after changing the provider or names.</summary>
        protected virtual void _RefreshDebugFlags()
        {
            bool logging = logProvider;
            int level = logging ? (int)logProvider.MinLogLevel : (int)DebugLogLevel.Info;

            _usingError = logging && level <= (int)DebugLogLevel.Error;
            _usingWarning = logging && level <= (int)DebugLogLevel.Warning;
            _usingDebug = logging && level <= (int)DebugLogLevel.Info;
            _usingVerbose = logging && level <= (int)DebugLogLevel.Verbose;
            _usingTrace = logging && level <= (int)DebugLogLevel.Trace;

            useEventDebug = logging && includeEventLogging;
            logChannel = _RegisterLogChannel(null);
            eventChannel = _RegisterLogChannel("event");
        }

        protected int _RegisterLogChannel(string suffix)
        {
            if (!logProvider)
                return -1;
            return logProvider._RegisterChannel(componentNamespace, componentName, suffix);
        }

        protected override void _EventLogInfo(string message)
        {
            if (logProvider)
                logProvider._WriteVerbose(eventChannel, message);
        }

        protected override void _EventLogError(string message)
        {
            if (_usingError)
                logProvider._WriteError(eventChannel, message);
            else
                Debug.LogError(message);
        }

        protected virtual void _DebugLog(string message)
        {
            if (_usingDebug)
                logProvider._WriteInfo(logChannel, message);
        }

        protected virtual void _DebugWarning(string message)
        {
            if (_usingWarning)
                logProvider._WriteWarning(logChannel, message);
        }

        protected virtual void _DebugError(string message)
        {
            // Errors always reach the VRChat log, even with no provider
            if (_usingError)
                logProvider._WriteError(logChannel, message);
            else
                Debug.LogError(message);
        }

        protected virtual void _DebugVerbose(string message)
        {
            if (_usingVerbose)
                logProvider._WriteVerbose(logChannel, message);
        }

        protected virtual void _DebugTrace(string message)
        {
            if (_usingTrace)
                logProvider._WriteTrace(logChannel, message);
        }

        /// <summary>Override to return true if the component can fill a DebugState panel.</summary>
        public virtual bool SupportsDebugState
        {
            get { return false; }
        }

        public DebugState DebugState
        {
            get { return debugState; }
            set
            {
                if (debugState)
                    debugState._Unregister(DebugState.EVENT_UPDATE, this, nameof(_InternalUpdateDebugState));

                debugState = value;
                if (!debugState)
                    return;

                debugState._Register(DebugState.EVENT_UPDATE, this, nameof(_InternalUpdateDebugState));
                debugState._SetContext(this, nameof(_InternalUpdateDebugState), componentName);
            }
        }

        public void _InternalUpdateDebugState()
        {
            _UpdateDebugState();
        }

        /// <summary>Report values with debugState._SetValue(key, value).</summary>
        protected virtual void _UpdateDebugState() { }
    }
}
