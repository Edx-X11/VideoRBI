# Colour Profiles

The control panels take their colours from a **Control Color Profile**. VideoRBI comes with four, in
`Packages/VideoRBI/Runtime/Prefabs/UI/Color Profiles`:

- **Rose** (the default): E_DX Rose, soft pink on deep plum.
- **Dawn**: E_DX Rose Dawn, the light version: deep plum on soft blush, for bright and daytime worlds.
- **Gray** and **Black**: neutral alternatives.

To change a player's colours, drag a different profile into its controls' **Color Profile** field, or copy a profile
into your Assets and edit its colours. Don't edit the ones inside the package: updates replace them.

The placeholder screens (loading, errors, the idle logo) are set on the [[Screen Manager|Screen-Manager]] under
Texture Overrides.

To switch everything at once (controls, screens and the audio ring), use **VideoRBI > Theme**: it offers E_DX Rose,
E_DX Rose Dawn, Black and Gray, and can re-theme every player in the open scene.
