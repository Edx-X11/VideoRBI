// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;
using UnityEngine.UI;
using VRC.SDKBase;
using VRC.Udon;

namespace RBI
{
    /// <summary>
    /// An in-world panel listing live values from components (a two-column key / value table).
    /// Components register for EVENT_UPDATE; every updateInterval seconds each one is asked to
    /// report its values with _SetValue. With more than one component, keys are prefixed with
    /// the component's context name.
    /// </summary>
    [UdonBehaviourSyncMode(BehaviourSyncMode.None)]
    public class DebugState : EventBase
    {
        public string title = "Component State";
        [Tooltip("Seconds between refreshes")]
        public float updateInterval = 1;

        [Header("UI")]
        public Text[] titleText;
        public Text[] keyCol;
        public Text[] valCol;

        public const int EVENT_UPDATE = 0;

        string[] contexts = new string[0];
        string keyText = "";
        string valueText = "";
        int rowCount;
        int reportingIndex = -1;
        bool refreshQueued;

        protected override int EventCount
        {
            get { return 1; }
        }

        void Start()
        {
            _EnsureInit();
        }

        void OnEnable()
        {
            if (Initialized)
                _RB_QueueRefresh();
        }

        protected override void _Init()
        {
            if (Utilities.IsValid(titleText))
            {
                foreach (Text t in titleText)
                {
                    if (t)
                        t.text = title;
                }
            }
            _RB_QueueRefresh();
        }

        protected override void _OnRegister(int eventIndex, int handlerIndex)
        {
            if (eventIndex == EVENT_UPDATE)
                contexts = (string[])UtilityRBI.ArrayAddElement(contexts, "Source " + handlerIndex, typeof(string));
        }

        protected override void _OnUnregister(int eventIndex, int handlerIndex)
        {
            if (eventIndex == EVENT_UPDATE)
                contexts = (string[])UtilityRBI.ArrayRemoveElement(contexts, handlerIndex, typeof(string));
        }

        /// <summary>Names the group a registered handler's values are shown under.</summary>
        public void _SetContext(Component handler, string eventName, string context)
        {
            int index = _FindHandlerIndex(EVENT_UPDATE, handler, eventName);
            if (index >= 0 && index < contexts.Length)
                contexts[index] = context;
        }

        /// <summary>Older name kept so existing calls still work: registers and sets the context.</summary>
        public void _Regsiter(Component handler, string eventName, string context)
        {
            _Register(EVENT_UPDATE, handler, eventName);
            _SetContext(handler, eventName, context);
        }

        void _RB_QueueRefresh()
        {
            if (refreshQueued || !enabled || !gameObject.activeInHierarchy)
                return;
            refreshQueued = true;
            SendCustomEventDelayedSeconds(nameof(_Update), Mathf.Max(0.1f, updateInterval));
        }

        /// <summary>Asks every registered component for its values, then redraws the panel.</summary>
        public void _Update()
        {
            refreshQueued = false;

            int count = handlerCount[EVENT_UPDATE];
            if (count > 0)
            {
                _Begin();
                Component[] list = handlers[EVENT_UPDATE];
                string[] methods = handlerEvents[EVENT_UPDATE];
                for (int i = 0; i < count; i++)
                {
                    UdonBehaviour target = (UdonBehaviour)list[i];
                    if (!Utilities.IsValid(target))
                        continue;
                    reportingIndex = i;
                    target.SendCustomEvent(methods[i]);
                }
                reportingIndex = -1;
                _End();
            }

            _RB_QueueRefresh();
        }

        public void _Begin()
        {
            keyText = "";
            valueText = "";
            rowCount = 0;
        }

        public void _SetValue(string key, string value)
        {
            if (handlerCount[EVENT_UPDATE] > 1 && reportingIndex >= 0 && reportingIndex < contexts.Length)
                key = contexts[reportingIndex] + ":" + key;
            _RB_AddRow(key, value);
        }

        public void _SetValueContext(string context, string key, string value)
        {
            _RB_AddRow(context + ":" + key, value);
        }

        void _RB_AddRow(string key, string value)
        {
            if (rowCount > 0)
            {
                keyText += "\n";
                valueText += "\n";
            }
            keyText += key;
            valueText += value == null ? "" : value;
            rowCount++;
        }

        public void _End()
        {
            if (Utilities.IsValid(keyCol))
            {
                foreach (Text t in keyCol)
                {
                    if (t)
                        t.text = keyText;
                }
            }
            if (Utilities.IsValid(valCol))
            {
                foreach (Text t in valCol)
                {
                    if (t)
                        t.text = valueText;
                }
            }
        }
    }
}
