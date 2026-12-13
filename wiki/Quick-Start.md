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

## Clubs, events and lounges

The setup window also builds three venue layouts from the standard Sync Video Player (or use **VideoRBI > Add Event Player**):

- **Club Wall:** a screen about 14 m wide, the full controls at a DJ booth 4 m in front of it, and two small crowd pads with resync, volume and mute. It starts on AVPro, which suits streams, and is locked so only your DJs can change the video: add them to its Access Control.
- **Event Stage:** a main screen about 9 m wide, two angled side screens showing the same picture, a banner with your event's name and what's playing, and a staff desk 10 m back. Locked, with Access Control for your staff.
- **Lounge:** a TV-sized screen with the controls just under it and a queue beside it. Anyone can queue up to five tracks.

Everything is placed relative to the player, so move the booth, pads, desk or queue wherever your world needs them.

### The Now Playing Banner

The banner shows an event or group name, and the title of what's playing (with who made it, when that's known).

- **In VRChat:** anyone who can control the video player types the event or group name into the box on the banner's
  top right. Everyone sees it, including people who join later. Clearing the box clears the name. It follows the
  player's lock and Access Control, and every viewer checks the change came from someone allowed to make it.
- **In Unity:** **Headline** on the banner is shown until someone types a name. Leave it empty to show only the title.
  Untick **Allow Event Name** to hide the box, or **Show Author** to show the title alone.
- **Banners made before VideoRBI 1.2.0:** use **VideoRBI > Add Event Name Box to Banners** once.

VRChat doesn't let worlds read which group an instance belongs to, so the group name can't fill in by itself.

## Themes

VideoRBI comes in **E_DX Rose** (the default), and neutral **Black** and **Gray** for worlds that want something plainer.
Open **VideoRBI > Theme** (or the **Theme** button in the setup window):

- **Use … for new players** sets your project's theme. Every player you add after that, including the club and event layouts, comes in that theme. It's saved with your project.
- **Apply … to every player in this scene** re-skins the players already there: controls, Options panel, queue, the now-playing banner, the loading, error and audio screens, the idle logo and the audio ring.

Colours and screen pictures you've changed yourself are left alone, and Undo works as normal. You can switch back and forth as often as you like.

