// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using System;
using UdonSharp;
using UnityEngine;
using UnityEngine.UI;

namespace RBI
{
    /// <summary>
    /// A log provider that also shows the most recent messages on an in-world text panel.
    /// Components can write to it through a channel, or directly with _Write(component, message).
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DebugLog : DebugLogProvider
    {
        public string title;
        public Text titleText;
        public Text debugText;
        [Tooltip("How many lines the panel keeps")]
        public int lineCount = 27;
        [Tooltip("Start each line with the time it was written")]
        public bool timestamp = false;

        // Rose palette for the levels
        const string ColorTrace = "#9e8c99";
        const string ColorVerbose = "#b9a0a7";
        const string ColorWarning = "#f0a359";
        const string ColorError = "#ec7a98";
        const string ColorName = "#e7a3ad";

        string[] lines;
        int lineStart;
        int lineUsed;
        bool dirty;

        void Start()
        {
            _RB_EnsureLines();
            if (titleText)
                titleText.text = title;
            _Refresh();
        }

        void _RB_EnsureLines()
        {
            if (lines != null)
                return;
            lines = new string[Mathf.Max(1, lineCount)];
        }

        protected override void _WriteEntry(int channel, DebugLogLevel level, string message)
        {
            base._WriteEntry(channel, level, message);
            _RB_AddLine(_ChannelDisplayName(channel), message, _RB_LevelColor(level));
        }

        public void _Write(string component, string message)
        {
            _Write(component, message, DebugLogLevel.Info);
        }

        /// <summary>Writes a line in a rich-text colour such as "#f0a359". An empty colour uses the normal text colour.</summary>
        public void _Write(string component, string message, string color)
        {
            if (!enableLogging)
                return;
            if (vrcLogging)
                Debug.Log($"[{component}] {message}");
            _RB_AddLine(component, message, color);
        }

        public void _WriteWarning(string component, string message)
        {
            _Write(component, message, DebugLogLevel.Warning);
        }

        public void _WriteError(string component, string message)
        {
            _Write(component, message, DebugLogLevel.Error);
        }

        public void _Write(string component, string message, DebugLogLevel level)
        {
            if (!enableLogging || (int)level < (int)minLogLevel)
                return;

            if (vrcLogging)
            {
                string line = $"[{component}] {message}";
                if (level == DebugLogLevel.Error)
                    Debug.LogError(line);
                else if (level == DebugLogLevel.Warning)
                    Debug.LogWarning(line);
                else
                    Debug.Log(line);
            }

            _RB_AddLine(component, message, _RB_LevelColor(level));
        }

        string _RB_LevelColor(DebugLogLevel level)
        {
            if (level == DebugLogLevel.Error) return ColorError;
            if (level == DebugLogLevel.Warning) return ColorWarning;
            if (level == DebugLogLevel.Verbose) return ColorVerbose;
            if (level == DebugLogLevel.Trace) return ColorTrace;
            return "";
        }

        void _RB_AddLine(string component, string message, string color)
        {
            _RB_EnsureLines();

            string text = $"<color={ColorName}>{component}</color>  " + (color == "" ? message : $"<color={color}>{message}</color>");
            if (timestamp)
                text = DateTime.Now.ToString("HH:mm:ss") + "  " + text;

            int slot = (lineStart + lineUsed) % lines.Length;
            lines[slot] = text;
            if (lineUsed < lines.Length)
                lineUsed++;
            else
                lineStart = (lineStart + 1) % lines.Length;

            // Batch the panel update to once a frame, however many lines arrive
            if (!dirty)
            {
                dirty = true;
                SendCustomEventDelayedFrames(nameof(_Refresh), 1);
            }
        }

        /// <summary>Redraws the panel from the stored lines.</summary>
        public void _Refresh()
        {
            dirty = false;
            if (!debugText)
                return;

            _RB_EnsureLines();
            string text = "";
            for (int i = 0; i < lineUsed; i++)
            {
                if (i > 0)
                    text += "\n";
                text += lines[(lineStart + i) % lines.Length];
            }
            debugText.text = text;
        }
    }
}
