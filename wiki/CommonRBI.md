# CommonRBI

CommonRBI is the shared library VideoRBI is built on. You only need this page if you write your own UdonSharp
components that work with VideoRBI.

## Events: `EventBase`

A component says how many events it raises (`EventCount`) and raises one with `_UpdateHandlers(index)` or
`_UpdateHandlers(index, argument)`. Others listen with:

```csharp
videoPlayer._Register(RBIVideoPlayer.EVENT_VIDEO_STATE_UPDATE, this, nameof(_OnVideoStateUpdate));
```

Pass a variable name as a fourth argument to receive the event's argument in that variable. Start-up runs once from
`_EnsureInit()`: `_Init()` straight away, `_PostInit()` a frame later.

## Logging: `DebugEventBase`

Adds `_DebugLog`, `_DebugWarning`, `_DebugError`, `_DebugVerbose` and `_DebugTrace`, written to the connected
**Debug Log**. Components that return `true` from `SupportsDebugState` can also fill a **Debug State** panel from
`_UpdateDebugState()`. Create both panels from **GameObject > CommonRBI**.

## Access: `AccessEventBase` and `AccessControl`

For synced components that only some players may control. Call `_AccessCheck()` before acting, or
`_AccessOwnershipCheck()` to check and take ownership in one go. See [[Access Control|Access-Control]].
Write a custom rule by extending `AccessControlHandler` and returning `Allow`, `Deny` or `Pass` from `_CheckAccess`.

## Zones: `ZoneTrigger` and `TrackedZoneTrigger`

Raise `EVENT_PLAYER_ENTER` and `EVENT_PLAYER_LEAVE` with the player as the argument. A Tracked Zone Trigger keeps a
list of everyone inside and double-checks VRChat's trigger events against player positions.

## Helpers

`UtilityRBI` has array helpers that work in Udon (add, remove, resize, compact, sort).
