# Quick start

1. In Unity, choose **GameObject > VideoRBI > Sync Video Player**. A complete player appears: screen, controls,
   speakers and the managers that run them.
2. Move and scale it into place. The screen and the control panel are separate objects, so you can put the controls
   wherever suits your world.
3. Optional: set a **Default URL** on the player, so something plays when the world loads.
4. Press **Play** in Unity, or use **Build & Test** in the VRChat SDK panel to try it with more than one client.

## In the editor

YouTube and most video sites need a URL resolver to play inside Unity. If VRChat's YouTube-DL (or yt-dlp) is found,
VideoRBI uses it automatically and logs `[VideoRBI YTDL]` lines in the Console. AVPro sources don't play in the editor
by default; the player falls back to the Unity video source there.

## Other players

| Menu item (under GameObject > VideoRBI) | Use it for |
|---|---|
| Sync Video Player | The full player. Everyone sees the same thing; anyone allowed can change it. |
| Other Video Players > Basic Sync Video Player | A minimal synced player with fewer parts. |
| Other Video Players > Local Video Player AVPro / Unity | Each person controls their own playback. Good for background videos. |

Next: [[Sync Video Player|Sync-Video-Player]].
