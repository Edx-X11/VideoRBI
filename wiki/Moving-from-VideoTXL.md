# Moving from VideoTXL

VideoRBI has new internal IDs, so a world built with VideoTXL won't switch over by itself. The two can be installed
side by side while you move.

1. Install VideoRBI ([[Installing]]).
2. Add a new player with **GameObject > VideoRBI > Sync Video Player**.
3. Copy your settings across: default URL, playlists, access rules, screens and audio. The options have the same
   names; the [[Sync Video Player|Sync-Video-Player]] page lists them.
4. Point your screens' materials at the new player's render texture.
5. Delete the old VideoTXL player, then remove the VideoTXL and CommonTXL packages if nothing else uses them.

## Differences

- Code is in the `RBI` namespace, and the scripting define is `VIDEO_RBI` (VideoTXL used `VIDEO_TXL`).
- Menus are under **GameObject > VideoRBI** and **GameObject > CommonRBI**.
- `CompoundZoneTrigger` and `ZoneMembership` are gone: use a Tracked Zone Trigger as the playback zone.
- Debug Log, Debug State and Access Control are created from the menu instead of prefabs.
