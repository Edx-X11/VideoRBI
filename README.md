<p align="center"><img src="Website/icon.svg" width="96" height="96" alt=""></p>

# VideoRBI

**Synced video players for VRChat worlds, by E_DX.** Everyone in the instance watches the same video at the
same moment, with playlists, queues, livestreams, AudioLink and access control built in. Styled in
[E_DX Rose](https://github.com/Edx-X11/E_DX-Rose).

Website and install button: **https://videorbi.etworks.xyz/** · Guides: **[the wiki](https://github.com/Edx-X11/VideoRBI/wiki)**

> VideoRBI started as a fork of [VideoTXL](https://github.com/vrctxl/VideoTXL) by Texelsaur (MIT licence).
> It has since been renamed, restyled and given its own shared library, CommonRBI, so it needs nothing from
> the TXL packages. See [Credits and licence](https://github.com/Edx-X11/VideoRBI/wiki/Credits-and-Licence).

## Install

1. In the VRChat Creator Companion, add this listing (Settings, Packages, Add Repository):
   `https://videorbi.etworks.xyz/vpm.json`
   or press **Add to VCC** on the [website](https://videorbi.etworks.xyz/).
2. Open your world project, go to **Manage Project**, and add **VideoRBI**. **CommonRBI** comes with it.
3. In Unity, use **GameObject > VideoRBI > Sync Video Player**.

## What's in it

| | |
|---|---|
| **Sync and local players** | A full synced player, a simple synced player, and local-only players (AVPro or Unity video). |
| **Playlists and queues** | Ready-made playlists with a catalogue, and a queue players can add their own links to. |
| **Livestreams** | Streams and videos in one player, with automatic AVPro / Unity video fallback. |
| **Access control** | Limit control to the instance owner, master, first joiner, a whitelist or anyone. |
| **Screens** | Render textures sized to the video, shared material updates, per-object overrides and VRSL DMX. |
| **Audio** | Audio profiles and groups, fade zones, 2D/3D switching, AudioLink and VRSL Audio DMX. |
| **E_DX Rose** | Rose controls and placeholder screens, with a light E_DX Rose Dawn theme and neutral Gray and Black too. |

## Packages in this repo

| Package | Folder | |
|---|---|---|
| VideoRBI | `Packages/com.edx-x11.videorbi` | The video players, components, prefabs and UI. |
| CommonRBI | `Packages/com.edx-x11.commonrbi` | Shared building blocks: events, access control, debug log and state panels, player zones, editor helpers. |

The rest of the repo is a Unity project for working on the packages (`Assets/` holds test content only).

## Working on it

- `python3 tools/check.py` checks, without Unity, that every asset has its `.meta`, no two assets share an ID,
  every reference points at something that exists, and the C# is balanced. CI runs it on every pull request.
- `python3 tools/build.py site` builds the website and the Creator Companion listing into `_site/`.
- Releases: bump `version` in both `package.json` files and add a section to [CHANGELOG.md](CHANGELOG.md),
  then run **Actions > Release** with the new version. The website and listing update on their own.

## Licence

MIT. See [LICENSE](LICENSE). VideoRBI keeps VideoTXL's original copyright notice as its licence requires.
CommonRBI is entirely new code by E_DX.

Contact: matt@etworks.xyz · Discord: spano._
