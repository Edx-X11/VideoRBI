# Sync Video Player

The main player. Select its root object to see these options.

## Playback

| Option | What it does |
|---|---|
| Default URL | Plays when the world loads. If a URL source (playlist, queue) is also set, this plays first. |
| Interruptible | Whether another source, such as a queue, can cut the default URL short. |
| URL Source Manager | Where playlists, queues and other URL sources are connected. Press **+** to create one. |
| URL Remapper | Swaps chosen URLs for others, per platform (for example a Quest-friendly version). |
| URL Info Resolver | Looks up and remembers titles and authors for URLs. |
| Loop | Starts the track again when it ends. |
| Retry on Error | Keeps trying the same URL after an error. |
| Max Retries | How many times to retry a link that won't play, then stop and show **Couldn't play this link** (default 3). Livestream links (Twitch, VRCDN, rtmp, rtsp, .m3u8) keep waiting for the stream to come up. 0 keeps retrying forever. |
| Auto Failover to AVPro | If the automatic source fails in some cases, tries AVPro instead. |
| Hold Loaded Videos | Loads videos but waits for a signal from another component before playing. |
| Default Video Source | Which video source to start with, or Auto to choose per URL. |
| Default Screen Fit | How videos that don't match the screen's shape are fitted. |

## Zones

| Option | What it does |
|---|---|
| Playback Enabled | Whether each player's own playback is on when they join. |
| Playback Zone | A Tracked Zone Trigger the player must stand in for video to keep playing. |
| Exclusion Zones | Tracked Zone Triggers that stop playback for whoever walks into them. |

## Sync

| Option | What it does |
|---|---|
| Sync Frequency | How often to check whether playback has drifted. |
| Sync Threshold | How far out of step playback must be before it's corrected. |
| Auto Internal AV Sync | Experimental: periodically re-lines-up sound and picture. Can stutter. |

### The resync button

The ⟳ button in the controls puts your copy of the video back in step with everyone else. It never sends the
video back to the start.

- **Playing fine, just out of time:** it jumps straight to the right moment, with no reload. The controls say
  **Resynced** (or **Already in sync**).
- **Stuck, frozen or broken:** it reloads the video and carries on from where everyone else is. The controls say
  **Reloading video…**
- **Livestreams** can't be jumped through, so it reloads the stream to catch up to live: **Catching up to live…**

The player also corrects small drift by itself while playing, so the button is for when something's clearly off.
On local players, resync reloads the video and carries on from the same spot.

## Security & Access Control

See [[Access Control|Access-Control]]. **Default Locked** starts the player locked to whoever the access control allows.

## Logging & Debug

Connect a **Debug Log** (and, on some components, a **Debug State** panel) to see what the player is doing.
Press **+** to create one next to the player. See [[CommonRBI]].
