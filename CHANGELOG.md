# Changelog

## VideoRBI 1.3.2-Drookit

> Press the buttons in any order you like

### Fixed
- Changing the quality or switching between Video and Stream before anything had loaded could stop the player for the rest of the session in VRChat. 1.3.1 fixed the same fault for the per-frame checks; this fixes the places it was left: source switching, the video manager's time and length, the debug panel, and Stop on the Basic Sync player.
- The video manager never passed on its "play" event, so scripts listening for it heard nothing.

### Docs
- The install guide says to stay on Unity 2022.3 while VRChat's Unity 6 SDK is in beta.

## VideoRBI 1.3.1-Snell

> Quiet until there's something to play

### Fixed
- In VRChat, the Sync and Basic Sync players asked the video player for its time every frame even with nothing loaded. With nothing loaded, VRChat's player throws an error there, and Udon then stops the whole player for the rest of the session. They now ask only while a video is playing.

## VideoRBI 1.3.0-Gloaming

> Rose, now in daylight

### New
- **E_DX Rose Dawn**, a light theme: soft blush backgrounds, deep plum text and rose accents, from the E_DX Rose palette. Pick it in **VideoRBI > Theme**. It recolours the controls and swaps in its own placeholder screens (logo, loading, syncing, audio and error screens, redrawn for a light background), screen material and audio ring. There's also a **Dawn** Color Profile next to Rose, Gray and Black.

### Tidied
- The repo's Unity project now says Unity 2022.3.22f1, the version VRChat's SDK 3.10.7 needs. It still said 2019.4.31f1.
- `.gitignore` no longer lists `Packages/com.vrchat.vrcsdk3/`, a folder from before the VPM packages.

## VideoRBI 1.2.3-Smirr

> Every client shows when it gives up

### Fixed
- When the Sync player stops retrying a link, every client's controls now say so. Before, the other clients kept showing "Video player error - Retrying as stream source" under the "Couldn't play this video" screen.
- A link to a web page (a site's front page, a folder ending in "/", or an .html/.php page) now ends on "That's a web page, not a video or stream link" instead of a general error. Radio stations need their stream link, not their home page.

### Added
- Adding the audio ring, from the setup window or GameObject > VideoRBI > Components > Audio Ring, offers to add AudioLink to the scene and link it to the player, so the ring's bars move with the music.
- The Screen Manager inspector warns when a player has an audio ring but no AudioLink is in the scene, or nothing feeds it, with an "Add and link AudioLink" button.

## VideoRBI 1.2.2-Smirr

> Queue mode you can actually see

**Fixed**

- **Queue mode is easy to see.** The ≡+ button next to the link box now fills with the accent colour while it's on.
  Before, only its small icon changed from pale pink to a slightly deeper pink, so it looked as if the button did
  nothing. In VRChat, press ≡+ before clicking the link box; if it doesn't light up, close the Enter URL box and
  press it again.
- **No more endless "Retrying as video / Retrying as stream".** A YouTube link that failed as a video was retried as a
  stream and the other way round, and each switch reset the retry count, so it never gave up. Each switch now counts
  as a retry, so after Max Retries the player stops on the error.
- **The screen follows the error.** The screen kept the first error picture of a run, so it could still say
  "Just a moment. Too many videos loading at once. Trying again shortly" after the controls had given up. It now
  updates with each error, and shows the rate-limit picture only while another try is coming.
- **Basic Sync Video Player is the right size.** Its prefab was built at 100 times the size (a 269 m screen). Its root
  is now scaled to 0.01, giving a 2.7 m screen. Players already in a scene keep the scale you gave them.

## VideoRBI 1.2.1-Blatter

> Says why YouTube said no

**New**

- **Failed links say why in the Console.** In Unity, every failed link used to read as "Invalid URL". Now the
  Console shows yt-dlp's own reason (its first `ERROR:` line), so "Sign in to confirm you're not a bot",
  "HTTP Error 403" and a bad link each read as what they are, with the version of VRChat's yt-dlp beside it.
- **YouTube failures say so on the player:** a YouTube link that fails shows "YouTube link failed, try again later"
  instead of "Invalid URL or source offline", and keeps saying so after the retries run out (other sites still say
  "Couldn't play this link"). YouTube is often broken on VRChat's side, not in your world.
- **FAQ: why YouTube is only 360p**, and why replacing yt-dlp.exe yourself doesn't fix a YouTube outage.

**Fixed**

- **A stuck yt-dlp no longer waits forever.** After 20 seconds it's stopped, the player gets an error and the
  Console says yt-dlp took too long. Leaving Play mode now stops any yt-dlp still running (before, it was only let
  go of and kept running in the background). On Windows the whole yt-dlp process tree is stopped, not just its
  launcher, so nothing is left running afterwards.
- **The same 20 seconds apply when another tool fetches links** (USharpVideo's editor resolver, if it's in your
  project): if it never answers, the player shows an error and the Console says the other tool didn't return a link.
- The repo's test project moves to VRChat SDK 3.10.7 (UdonSharp and ClientSim now come inside it). The package
  itself still works from SDK 3.8.0.

**Privacy**

- **Links and IP addresses are taken out** of yt-dlp's error line before it's logged, because they can hold your IP.
  Only the site a video comes from is ever logged, as before.
- **HTTPS is checked again:** the editor no longer runs yt-dlp with `--no-check-certificate`.
- **A link with a quote mark or line break is refused** with a plain message, rather than passed to yt-dlp, so a
  link can't slip extra options into it.

## VideoRBI 1.2.0-Haar

> Your night, your name in lights

**New**

- **Event or group name on the Now Playing Banner:** whoever can control the video player types an event or group
  name into a box on the banner, and everyone sees it, including people who join later. It follows the player's lock
  and Access Control, and every viewer checks the change came from someone allowed to make it. (VRChat doesn't let
  worlds read an instance's group, so it can't fill in by itself.) Event players get the box automatically; for
  banners you already have, use **VideoRBI > Add Event Name Box to Banners**.
- **The banner shows who made the video** after its title when that's known (**Show Author**, on by default).
- New banners no longer start with the "Your event" placeholder.

## VideoRBI 1.1.0-Smirr

> Smarter resync, event screens, and a few gremlins sent packing

**New**

- **Smarter resync:** when a video is playing fine and only out of time, resync jumps straight to where everyone else
  is. It only reloads when the video is actually stuck, broken or a livestream, and a reload carries on from the
  current spot instead of going back to the start. The controls say what happened ("Resynced", "Reloading video…").
- **Event players:** **VideoRBI > Add Event Player** builds a **Club Wall**, **Event Stage** or **Lounge** from the Sync
  Video Player, with crowd pads, mirrored side screens, a Now Playing banner and per-person queue limits.
- **Themes:** **VideoRBI > Theme** switches a project between E_DX Rose (the default) and neutral Black or Gray, and
  re-skins players, screens, the idle logo and the audio ring.
- **Trusted Sites Only** (off by default): refuses links from sites outside VRChat's trusted list plus any extra sites
  you add. Every viewer checks the link themselves, so nobody can use the player to grab viewers' IP addresses.
- **Gives up on broken links:** after 3 retries a link that won't play stops on *Couldn't play this link* instead of
  retrying forever. Livestreams keep waiting for the stream to come up. Change it with **Max Retries**.
- **Livestreams in Unity's Play mode:** instead of a red Unity error (`WindowsVideoMedia error 0xc00d36c4`), the
  controls show *Livestreams play in VRChat only: use Build & Test* and the Console explains why. This also works when
  another package (such as USharpVideo) resolves links in the editor. Picking the Stream player in Play mode gets a
  clearer message too.
- **Wiki:** a new FAQ page.

**Fixed**

- **Screens stuck on the logo while the sound played.** Adding side screens with an event player left one of the
  Screen Manager's lists a step short, which crashed it in VRChat (`ScreenManager.cs(1567)`). Event players now keep
  every list in step, the Screen Manager repairs short lists itself (with a warning), and selecting it in Unity
  repairs and saves them. The inspector no longer throws `IndexOutOfRangeException`.
- The same kind of crash can't happen in the URL Remapper, Dependent Source or Audio Fade Zone any more if one of
  their lists is shorter than another.
- **Basic Sync Video Player, Play Next:** it checked one track but played another. It now plays the track it checked,
  and only someone allowed to control the player can move the playlist on.
- **Trusted Sites Only:** a link with a backslash, like `https://bad.example\@www.youtube.com`, could pass as YouTube.
- **Resync** no longer jumps to the start when a video's length isn't known yet, and the Basic Sync Video Player
  doesn't seek in the last 2 seconds (where AVPro can trip over a seek).
- **Audio Fade Zone:** an inner and outer radius of the same size no longer breaks the volume.
- Screens set up with material property blocks skipped the wrong check when they had no texture property.

**Privacy**

- The editor no longer prints resolved video links in full, because they contain your IP address. It logs the site only.

**CommonRBI**

- New `UtilityRBI.ArrayAtLeast` helper: grows a list (or makes a missing one) so it can be read safely in Udon.

## CommonRBI 1.1.0

- 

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
