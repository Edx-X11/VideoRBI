# Quick start

When VideoRBI is first imported, the **VideoRBI setup window** opens by itself. You can open it again any time from
the **VideoRBI** menu at the top of Unity.

1. In the setup window, press **Add to scene** on **Sync Video Player**. You can also use **VideoRBI > Add Sync Video
   Player to Scene**. A complete player appears where your Scene view is looking: screen, controls, speakers and the
   managers that run them.
2. Move and scale it into place. The screen and the control panel are separate objects, so you can put the controls
   wherever suits your world.
3. Optional: set a **Default URL** on the player, so something plays when the world loads.
4. Press **Play** in Unity, or use **Build & Test** in the VRChat SDK panel to try it with more than one client.

## In the editor

YouTube and most video sites need a URL resolver to play inside Unity. If VRChat's YouTube-DL (or yt-dlp) is found,
VideoRBI uses it automatically and logs `[VideoRBI YTDL]` lines in the Console. AVPro sources don't play in the editor
by default; the player falls back to the Unity video source there.

**Livestreams only play inside VRChat.** In Play mode, a livestream link shows *Livestreams play in VRChat only: use
Build & Test* on the controls and a `[VideoRBI]` warning in the Console. Use **Build & Test** to try them. See [[FAQ]].

## Other players

| Menu item (under GameObject > VideoRBI) | Use it for |
|---|---|
| Sync Video Player | The full player. Everyone sees the same thing; anyone allowed can change it. |
| Other Video Players > Basic Sync Video Player | A minimal synced player with fewer parts. |
| Other Video Players > Local Video Player AVPro / Unity | Each person controls their own playback. Good for background videos. |

## Your own prefab copies

VideoRBI's prefabs live inside the package. To drag them in from your Assets folder and change them, press **Make my
prefab copies** in the setup window, or use **VideoRBI > Make My Prefab Copies in Assets**. They go in
`Assets/VideoRBI/Prefabs`. They're prefab variants, so fixes from package updates still reach them, and anything you
change on them is kept.

Next: [[Sync Video Player|Sync-Video-Player]].
