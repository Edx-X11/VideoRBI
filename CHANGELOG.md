# Changelog

## Unreleased

- **Livestreams in Unity's Play mode:** instead of a red Unity error (`WindowsVideoMedia error 0xc00d36c4`), the controls
  show *Livestreams play in VRChat only: use Build & Test* and the Console explains why. The player doesn't keep
  retrying. This also works when another package (such as USharpVideo) resolves links in the editor.
- **Stream player in Play mode:** clearer message (*Streams play in VRChat only: use Build & Test*) plus a Console warning.
- **Privacy:** the editor no longer prints resolved video links in full (they contain your IP address), only the site.
- **Fixed: screens stuck on the logo.** If a Screen Manager's screen lists got out of step (for example after adding
  screens), it crashed in VRChat (`ScreenManager.cs(1567): … SystemObjectArray.__Get…`) and every screen stayed on the
  logo while the sound played. It now pads the lists itself and logs a warning, and the inspector repairs them when you
  select the Screen Manager (save the scene afterwards). The inspector no longer throws `IndexOutOfRangeException` either.
- **Fixed:** property-block screens with no texture property weren't skipped, because the check looked at the wrong name.
- **Wiki:** a new FAQ page.

## VideoRBI 1.0.0-Dreich

> It's dreich outside. Stay in and watch something.

The first VideoRBI release. It starts from VideoTXL 2.6.0-beta.2 (MIT) and changes:

- **New name and identity:** VideoRBI (`com.edx-x11.videorbi`), with new internal IDs so it can sit in the same
  project as VideoTXL without clashing. Code is in the `RBI` namespace; menus are under **GameObject > VideoRBI**
  and **Tools > VideoRBI**; the scripting define is `VIDEO_RBI`.
- **CommonRBI replaces CommonTXL:** a new shared library written for VideoRBI (`com.edx-x11.commonrbi`), so nothing
  from the TXL packages is needed. It provides the event system, access control, debug log and state panels,
  player zones and the editor helpers.
- **E_DX Rose look:** Rose control colours (the new default Rose colour profile), new Rose placeholder screens and
  idle screen, and a new icon set.
- **Setup window and VideoRBI menu:** a VideoRBI menu at the top of Unity and a setup window that opens on first import,
  adds a player in one click, and can make your own prefab copies (variants) in `Assets/VideoRBI/Prefabs`.
- **Audio screen:** a new retro Rose note, and an audio ring of bars around it that moves to the music with AudioLink
  (GameObject > VideoRBI > Components > Audio Ring; added to new players automatically). Without AudioLink the ring stays faint and still.
- **Update checker:** once a day the editor asks GitHub for the latest VideoRBI release and says when a newer one is
  out (Console, Scene view and the setup window). **VideoRBI > Check for Updates** checks now; the daily check can be
  turned off from the same menu. Editor only.
- **Video titles** in the Info tab, from the URL Info Resolver (added to new synced players automatically).
- **Website and Creator Companion listing** at https://edx-x11.github.io/VideoRBI/.
- **Removed:** the legacy zone components (`CompoundZoneTrigger`, `ZoneMembership`); use a Tracked Zone Trigger for
  the playback zone. Texelsaur's demo scenes were removed from the development project.

Moving a world from VideoTXL: see the wiki's [Moving from VideoTXL](https://github.com/Edx-X11/VideoRBI/wiki/Moving-from-VideoTXL) page.

## CommonRBI 1.0.0

- First release: `EventBase`, `DebugEventBase`, `AccessEventBase`, `AccessControl` with handlers and user sources,
  `DebugLog`, `DebugState`, `ZoneTrigger`, `TrackedZoneTrigger`, `UtilityRBI`, and the inspector helpers and blocks.
- Debug Log, Debug State and Access Control are created from **GameObject > CommonRBI**, built in code with Rose colours.
