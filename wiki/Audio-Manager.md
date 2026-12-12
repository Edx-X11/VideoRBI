# Audio Manager

The Audio Manager controls volume, mute and 2D/3D sound for every speaker the player uses.

| Option | What it does |
|---|---|
| Video Player | The player feeding this manager. |
| Enable Sync | Shares the manager's settings with everyone (local volume and fade zones stay personal). |
| Input Volume / Input Mute | The source's own level. Normally 1 and unmuted. |
| Master Volume / Master Mute | The starting volume and mute. Each person can change their own. |
| Master 2D | Start in 2D (non-positional) sound. |
| Persistence Key / Persist Master | Remembers each person's volume and mute between visits. Use a key unique to this player in this world. |
| Groups | The channel groups the player knows about. |

## Audio profiles

**Detected Audio Profiles** lists the profiles under the manager. **Add Audio Profile** adds one, and
**Update Audio Components** copies the profiles onto every video source's speakers.

## AudioLink and VRSL

Set **AudioLink** (or press **Link AudioLink to this manager**) so AudioLink follows whichever source is playing.
**VRSL Audio DMX** works the same way for VRSL.

## Audio fade zones

An **Audio Fade Zone** fades the player's volume as people walk between areas. Drag the **Audio Fade Zone** prefab
from `Packages/VideoRBI/Runtime/Prefabs/Component` into your scene.
