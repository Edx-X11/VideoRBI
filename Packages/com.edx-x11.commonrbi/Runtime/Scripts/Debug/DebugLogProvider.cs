// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;

namespace RBI
{
    public enum DebugLogLevel
    {
        Trace = -2,
        Verbose = -1,
        Info = 0,
        Warning = 1,
        Error = 2
    }

    /// <summary>
    /// Receives log messages from components, sorted into named channels ("Namespace:Component:part").
    /// On its own it can copy messages to the VRChat output log; DebugLog adds an in-world panel.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DebugLogProvider : UdonSharpBehaviour
    {
        [Tooltip("Turn all logging through this provider on or off")]
        [SerializeField] internal bool enableLogging = true;
        [Tooltip("Also write messages to the VRChat output log")]
        [SerializeField] internal bool vrcLogging;
        [Tooltip("Messages below this level are ignored")]
        [SerializeField] internal DebugLogLevel minLogLevel = DebugLogLevel.Info;

        string[] chNamespace;
        string[] chName;
        string[] chSuffix;
        string[] chLabel;
        string[] chPrefix;
        int chCount;

        void _RB_EnsureChannels()
        {
            if (chName != null)
                return;

            chNamespace = new string[8];
            chName = new string[8];
            chSuffix = new string[8];
            chLabel = new string[8];
            chPrefix = new string[8];
            _OnProviderInit();
        }

        protected virtual void _OnProviderInit() { }
        protected virtual void _OnChannelRegistered(int channel) { }

        /// <summary>Returns the channel number for this namespace, name and optional suffix, adding it if new.</summary>
        public int _RegisterChannel(string ns, string name, string suffix)
        {
            _RB_EnsureChannels();
            ns = ns == null ? "" : ns;
            name = name == null ? "" : name;
            suffix = suffix == null ? "" : suffix;

            for (int i = 0; i < chCount; i++)
            {
                if (chName[i] == name && chNamespace[i] == ns && chSuffix[i] == suffix)
                    return i;
            }

            if (chCount == chName.Length)
            {
                int bigger = chCount * 2;
                chNamespace = (string[])UtilityRBI.ArraySetSize(chNamespace, bigger, typeof(string));
                chName = (string[])UtilityRBI.ArraySetSize(chName, bigger, typeof(string));
                chSuffix = (string[])UtilityRBI.ArraySetSize(chSuffix, bigger, typeof(string));
                chLabel = (string[])UtilityRBI.ArraySetSize(chLabel, bigger, typeof(string));
                chPrefix = (string[])UtilityRBI.ArraySetSize(chPrefix, bigger, typeof(string));
            }

            int channel = chCount++;
            chNamespace[channel] = ns;
            chName[channel] = name;
            chSuffix[channel] = suffix;
            chLabel[channel] = suffix == "" ? name : name + ":" + suffix;
            chPrefix[channel] = "[" + (ns == "" ? "" : ns + ":") + chLabel[channel] + "] ";

            _OnChannelRegistered(channel);
            return channel;
        }

        public void _WriteTrace(int channel, string message) { _Write(channel, message, DebugLogLevel.Trace); }
        public void _WriteVerbose(int channel, string message) { _Write(channel, message, DebugLogLevel.Verbose); }
        public void _WriteInfo(int channel, string message) { _Write(channel, message, DebugLogLevel.Info); }
        public void _WriteWarning(int channel, string message) { _Write(channel, message, DebugLogLevel.Warning); }
        public void _WriteError(int channel, string message) { _Write(channel, message, DebugLogLevel.Error); }

        public void _Write(int channel, string message, DebugLogLevel level)
        {
            if (!enableLogging || (int)level < (int)minLogLevel)
                return;

            if (channel < 0 || channel >= chCount)
                channel = _RegisterChannel("", "Unknown", "");

            _WriteEntry(channel, level, message);
        }

        /// <summary>Where a message goes once it passes the filters. Subclasses add their own output.</summary>
        protected virtual void _WriteEntry(int channel, DebugLogLevel level, string message)
        {
            if (vrcLogging)
                _WriteVrcEntry(channel, level, message);
        }

        protected virtual void _WriteVrcEntry(int channel, DebugLogLevel level, string message)
        {
            string line = chPrefix[channel] + message;
            if (level == DebugLogLevel.Error)
                Debug.LogError(line);
            else if (level == DebugLogLevel.Warning)
                Debug.LogWarning(line);
            else
                Debug.Log(line);
        }

        public virtual bool VrcLogging
        {
            get { return vrcLogging; }
            set { vrcLogging = value; }
        }

        public DebugLogLevel MinLogLevel
        {
            get { return minLogLevel; }
        }

        public int ChannelCount
        {
            get { return chCount; }
        }

        public string _ChannelDisplayName(int channel) { return _RB_InRange(channel) ? chLabel[channel] : ""; }
        public string _ChannelNamespace(int channel) { return _RB_InRange(channel) ? chNamespace[channel] : ""; }
        public string _ChannelName(int channel) { return _RB_InRange(channel) ? chName[channel] : ""; }
        public string _ChannelSuffix(int channel) { return _RB_InRange(channel) ? chSuffix[channel] : ""; }

        bool _RB_InRange(int channel)
        {
            return channel >= 0 && channel < chCount;
        }
    }
}
