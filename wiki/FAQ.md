# FAQ

## Why won't a livestream play when I press Play in Unity?

Unity's own video player can't play livestreams. In VRChat, livestreams play on the **Stream** (AVPro) player, and
AVPro only works inside the VRChat client, not in Unity's Play mode.

When you give the player a livestream link in Play mode, VideoRBI says so instead of failing with a Unity error:

- the controls show **Livestreams play in VRChat only: use Build & Test**
- the Console shows a `[VideoRBI]` warning naming the link

To try a livestream, use **VRChat SDK > Show Control Panel > Builder > Build & Test**. On **Auto**, the player switches
to the Stream player by itself; you can also pick **Stream** before pasting the link.

Ordinary videos (not livestreams) play in Play mode as usual.

## What does "Streams play in VRChat only" mean?

The player was set to **Stream** (AVPro) in Unity's Play mode. Switch it to **Auto** or **Video** to test ordinary
videos in Unity, or use **Build & Test** to try the Stream player.

## The Console says "USharpVideo YTDL", not "VideoRBI YTDL". Is that a problem?

No. Another package in your project (USharpVideo) is resolving video links in the editor, and VideoRBI uses it rather
than running a second one. VideoRBI still checks what it returns, so livestream links get the message above.

## I posted a Console screenshot. Is there anything private in it?

Video links resolved by YouTube-DL contain your IP address. VideoRBI only logs which site a video comes from, but other
packages may print the whole link. Crop or blur long `googlevideo.com` links before sharing a screenshot.
