# Screen Manager

The Screen Manager puts the video, or a placeholder such as the loading screen, onto your screens.

## Render Textures

Custom render textures (CRTs) receive the video and act like any other texture, so they're the easiest way to show
the video on your own materials.

| Option | What it does |
|---|---|
| CRT | The render texture. One is made in your Assets for you. |
| CRT Size | Its resolution, also used for placeholder screens. |
| Target Aspect Ratio | The shape of the object the texture goes on (16:9 is 1.777). |
| Resize to Video | Resizes the CRT to the video's own resolution while playing. |
| Enlarge to Fit | Grows it if needed so the video fits the target shape. |
| Set Global VideoTex | Sets the `_Udon_VideoTex` global shader property, which some avatars and shaders read. Only one player should do this at a time. |
| Double Buffered | Repeats the last frame when AVPro drops one. Costs one extra texture copy. |

Keep your CRTs in your own Assets folder: anything inside the VideoRBI package is replaced when it updates.

## Shared Materials

Materials listed here are updated as the video changes. Each needs a **Property Map** telling the manager its
shader's property names (main texture, flip, gamma and so on). VideoRBI's own shaders don't need one.

## Material Property Blocks

Updates a renderer's material through a property block, so the shared material asset isn't changed.

## Object Material Overrides

Swaps the material on chosen objects and material slots.

## Texture Overrides

Replaces the placeholder screens (logo, loading, syncing, errors, audio-only) with your own. **Download Logo Texture**
can fetch the logo from a URL instead.

## Global Shader Properties

Sets global shader properties so any shader in the world can read the video.

## Integrations

**VRSL:** sends the DMX part of a stream to VRSL. Set the local UI control panel, mode and raw render texture, or press
**Link VRSL to this manager**.

## Debug Options

Logging and the Debug State panel. See [[CommonRBI]].
