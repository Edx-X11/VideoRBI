// CommonRBI - shared building blocks for RBI's VRChat packages.
// Copyright (c) 2026 Maddie/Matta (E_DX). MIT licence: see LICENSE.md in this package.

using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

namespace RBI
{
    /// <summary>
    /// Base for behaviours that raise events other behaviours can listen to.
    ///
    /// A subclass says how many events it has (EventCount). Listeners call _Register(event, behaviour, method)
    /// and, optionally, name a variable that receives the event's argument. The subclass raises an event with
    /// _UpdateHandlers(event) or _UpdateHandlers(event, argument).
    ///
    /// Start-up runs once, from _EnsureInit: _PreInit, _OnInitDebug, the listener tables, _Init, then _PostInit
    /// one frame later.
    /// </summary>
    public abstract class EventBase : UdonSharpBehaviour
    {
        // Listener tables, one row per event
        protected int[] handlerCount;
        protected Component[][] handlers;
        protected string[][] handlerEvents;
        protected string[][] handlerArg1;

        // Events can raise further events. Each level of nesting gets a frame, so Udon's shared
        // local variables are never relied on across a SendCustomEvent call.
        const int MaxNesting = 4;
        int[] frameEvent;
        int[] frameNext;
        int[] frameSize;
        object[] frameTargets;
        object[] frameMethods;
        object[] frameArgNames;
        object[] frameArg;
        bool[] frameHasArg;
        int frameTop = -1;

        bool rbInitStarted;
        bool rbInitDone;
        bool rbPostInitDone;
        bool rbTablesReady;
        bool rbSuppressed;
        int rbEventCount;

        /// <summary>Set by DebugEventBase when every dispatched event should be written to the log.</summary>
        protected bool useEventDebug;

        /// <summary>How many events this behaviour raises. Event numbers run from 0 to EventCount - 1.</summary>
        protected virtual int EventCount
        {
            get { return 0; }
        }

        public bool Initialized
        {
            get { return rbInitDone; }
        }

        public bool PostInitialized
        {
            get { return rbPostInitDone; }
        }

        /// <summary>While true, raising an event does nothing.</summary>
        public bool SuppressEvents
        {
            get { return rbSuppressed; }
            set { rbSuppressed = value; }
        }

        public void _EnsureInit()
        {
            if (rbInitStarted)
                return;
            rbInitStarted = true;

            _PreInit();
            _OnInitDebug();
            _InitHandlers();
            _Init();

            rbInitDone = true;
            SendCustomEventDelayedFrames(nameof(_InternalPostInit), 1);
        }

        protected virtual void _PreInit() { }
        protected virtual void _OnInitDebug() { }
        protected virtual void _Init() { }
        protected virtual void _PostInit() { }
        protected virtual void _OnInitHandlers() { }
        protected virtual void _OnRegister(int eventIndex, int handlerIndex) { }
        protected virtual void _OnUnregister(int eventIndex, int handlerIndex) { }

        public void _InternalPostInit()
        {
            _PostInit();
            rbPostInitDone = true;
        }

        protected void _InitHandlers()
        {
            if (rbTablesReady)
                return;
            rbTablesReady = true;

            rbEventCount = EventCount;
            handlerCount = new int[rbEventCount];
            handlers = new Component[rbEventCount][];
            handlerEvents = new string[rbEventCount][];
            handlerArg1 = new string[rbEventCount][];
            for (int e = 0; e < rbEventCount; e++)
            {
                handlers[e] = new Component[0];
                handlerEvents[e] = new string[0];
                handlerArg1[e] = new string[0];
            }

            frameEvent = new int[MaxNesting];
            frameNext = new int[MaxNesting];
            frameSize = new int[MaxNesting];
            frameTargets = new object[MaxNesting];
            frameMethods = new object[MaxNesting];
            frameArgNames = new object[MaxNesting];
            frameArg = new object[MaxNesting];
            frameHasArg = new bool[MaxNesting];

            _OnInitHandlers();
        }

        /// <summary>
        /// Calls <paramref name="eventName"/> on <paramref name="handler"/> whenever the event is raised.
        /// If a first extra argument is given, it names a variable on the handler that is set to the event's
        /// argument just before the call. Registering the same handler and method twice does nothing.
        /// </summary>
        public void _Register(int eventIndex, Component handler, string eventName, params string[] args)
        {
            if (!_RB_ValidListener(eventIndex, handler, eventName, "register"))
                return;
            if (_FindHandlerIndex(eventIndex, handler, eventName) >= 0)
                return;

            string argName = "";
            if (args != null && args.Length > 0 && !string.IsNullOrEmpty(args[0]))
                argName = args[0];

            // New arrays each time, so an event being dispatched keeps the list it started with
            handlers[eventIndex] = (Component[])UtilityRBI.ArrayAddElement(handlers[eventIndex], handler, typeof(Component));
            handlerEvents[eventIndex] = (string[])UtilityRBI.ArrayAddElement(handlerEvents[eventIndex], eventName, typeof(string));
            handlerArg1[eventIndex] = (string[])UtilityRBI.ArrayAddElement(handlerArg1[eventIndex], argName, typeof(string));
            handlerCount[eventIndex] = handlers[eventIndex].Length;

            _OnRegister(eventIndex, handlerCount[eventIndex] - 1);
        }

        public void _Unregister(int eventIndex, Component handler, string eventName)
        {
            if (!_RB_ValidListener(eventIndex, handler, eventName, "unregister"))
                return;

            int index = _FindHandlerIndex(eventIndex, handler, eventName);
            if (index < 0)
                return;

            handlers[eventIndex] = (Component[])UtilityRBI.ArrayRemoveElement(handlers[eventIndex], index, typeof(Component));
            handlerEvents[eventIndex] = (string[])UtilityRBI.ArrayRemoveElement(handlerEvents[eventIndex], index, typeof(string));
            handlerArg1[eventIndex] = (string[])UtilityRBI.ArrayRemoveElement(handlerArg1[eventIndex], index, typeof(string));
            handlerCount[eventIndex] = handlers[eventIndex].Length;

            _OnUnregister(eventIndex, index);
        }

        protected int _FindHandlerIndex(int eventIndex, Component handler, string eventName)
        {
            Component[] list = handlers[eventIndex];
            string[] names = handlerEvents[eventIndex];
            for (int i = 0; i < list.Length; i++)
            {
                if (list[i] == handler && names[i] == eventName)
                    return i;
            }
            return -1;
        }

        bool _RB_ValidListener(int eventIndex, Component handler, string eventName, string action)
        {
            if (!Utilities.IsValid(handler) || string.IsNullOrEmpty(eventName))
                return false;

            _InitHandlers();
            if (eventIndex >= 0 && eventIndex < rbEventCount)
                return true;

            _EventLogError($"{gameObject.name}: {handler.gameObject.name} tried to {action} '{eventName}' for event {eventIndex}, which doesn't exist");
            return false;
        }

        /// <summary>Raises an event with no argument.</summary>
        protected void _UpdateHandlers(int eventIndex)
        {
            _RB_Raise(eventIndex, null, false);
        }

        /// <summary>Raises an event, handing the argument to listeners that asked for it.</summary>
        protected void _UpdateHandlers(int eventIndex, object arg1)
        {
            _RB_Raise(eventIndex, arg1, true);
        }

        void _RB_Raise(int eventIndex, object arg, bool hasArg)
        {
            if (rbSuppressed || !rbTablesReady)
                return;

            if (eventIndex < 0 || eventIndex >= rbEventCount)
            {
                _EventLogError($"{gameObject.name}: event {eventIndex} doesn't exist");
                return;
            }
            if (handlerCount[eventIndex] == 0)
                return;
            if (frameTop + 1 >= MaxNesting)
            {
                _EventLogError($"{gameObject.name}: event {eventIndex} skipped, events nested more than {MaxNesting} deep");
                return;
            }

            frameTop++;
            frameEvent[frameTop] = eventIndex;
            frameNext[frameTop] = 0;
            frameSize[frameTop] = handlerCount[eventIndex];
            frameTargets[frameTop] = handlers[eventIndex];
            frameMethods[frameTop] = handlerEvents[eventIndex];
            frameArgNames[frameTop] = handlerArg1[eventIndex];
            frameArg[frameTop] = arg;
            frameHasArg[frameTop] = hasArg;

            // Everything is read back from the frame on each pass: a handler may raise another
            // event here, which reuses this method's locals before returning.
            int myFrame = frameTop;
            while (frameNext[myFrame] < frameSize[myFrame])
            {
                int i = frameNext[myFrame];
                frameNext[myFrame] = i + 1;

                Component[] targets = (Component[])frameTargets[myFrame];
                string[] methods = (string[])frameMethods[myFrame];
                UdonBehaviour target = (UdonBehaviour)targets[i];
                if (!Utilities.IsValid(target))
                {
                    _EventLogError($"{gameObject.name}: a listener for event {frameEvent[myFrame]} is missing or destroyed");
                    continue;
                }

                if (frameHasArg[myFrame])
                {
                    string argName = ((string[])frameArgNames[myFrame])[i];
                    if (argName != "")
                        target.SetProgramVariable(argName, frameArg[myFrame]);
                }

                if (useEventDebug)
                    _EventLogInfo($"[{myFrame + 1}] {gameObject.name}:{frameEvent[myFrame]} ({i + 1}/{frameSize[myFrame]}) -> {target.gameObject.name}.{methods[i]}");

                target.SendCustomEvent(methods[i]);

                // A nested event that ran above used this method's locals; restore ours
                myFrame = frameTop;
            }

            frameTargets[frameTop] = null;
            frameMethods[frameTop] = null;
            frameArgNames[frameTop] = null;
            frameArg[frameTop] = null;
            frameTop--;
        }

        protected virtual void _EventLogInfo(string message) { }

        protected virtual void _EventLogError(string message)
        {
            Debug.LogError(message);
        }
    }
}
