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

## Why is YouTube only 360p?

At the moment (December 2026) VRChat can only play YouTube's combined 360p format: the higher-quality YouTube
formats come as separate video and audio, which VRChat's players don't join together. The player's **Max
Resolution** can't raise it, because there's nothing higher in the format VRChat can use.

Other sites and livestreams still play at full quality, including YouTube livestreams on the Stream player.

When YouTube breaks for VRChat (a bot check, a format change), it's fixed on VRChat's side, when they update the
`yt-dlp` they ship. Replacing `yt-dlp.exe` yourself doesn't fix it for your visitors: each player uses their own
VRChat's copy. The player shows **YouTube link failed, try again later** when that happens.

## Why does a YouTube link fail in Unity but work in VRChat (or the other way round)?

In Unity, VideoRBI uses the `yt-dlp` that came with your VRChat install, so both depend on YouTube accepting it.
When a link fails, the Console shows yt-dlp's own reason (for example "Sign in to confirm you're not a bot" or
"HTTP Error 403") and its version. Links and IP addresses are taken out of that line.

## The Console says "USharpVideo YTDL", not "VideoRBI YTDL". Is that a problem?

No. Another package in your project (USharpVideo) is resolving video links in the editor, and VideoRBI uses it rather
than running a second one. VideoRBI still checks what it returns, so livestream links get the message above.

## I posted a Console screenshot. Is there anything private in it?

Video links resolved by YouTube-DL contain your IP address. VideoRBI only logs which site a video comes from, but other
packages may print the whole link. Crop or blur long `googlevideo.com` links before sharing a screenshot.
