# Colour Profiles

The control panels take their colours from a **Control Color Profile**. VideoRBI comes with three, in
`Packages/VideoRBI/Runtime/Prefabs/UI/Color Profiles`:

- **Rose** (the default): E_DX Rose, soft pink on deep plum.
- **Gray** and **Black**: neutral alternatives.

To change a player's colours, drag a different profile into its controls' **Color Profile** field, or copy a profile
into your Assets and edit its colours. Don't edit the ones inside the package: updates replace them.

The placeholder screens (loading, errors, the idle logo) are set on the [[Screen Manager|Screen-Manager]] under
Texture Overrides.
