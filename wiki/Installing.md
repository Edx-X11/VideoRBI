# Installing

VideoRBI is installed with the VRChat Creator Companion (VCC).

1. Open https://videorbi.etworks.xyz/ and press **Add to VCC**. Or, in the Creator Companion, go to
   **Settings > Packages > Add Repository** and paste:

   ```
   https://videorbi.etworks.xyz/vpm.json
   ```
2. Open your world project in the Creator Companion and choose **Manage Project**.
3. Add **VideoRBI**. **CommonRBI** is added with it.
4. Open the project in Unity.

## Requirements

- A VRChat world project (VRChat Worlds SDK 3.8 or newer) on Unity 2022.3.
- Stay on Unity 2022.3 for now. The VRChat app itself runs on Unity 6, but the Unity 6 SDK (3.11) is still in beta and
  moving a project to it can't be undone.
- UdonSharp, which comes with the Worlds SDK.
- Optional: AudioLink or VRSL, if you want the player to drive them.

## Updating

The Creator Companion shows when a new version is out. Update both VideoRBI and CommonRBI together.
What changed is in the [changelog](https://github.com/Edx-X11/VideoRBI/blob/main/CHANGELOG.md).

Unity tells you too. Once a day, VideoRBI asks GitHub for its latest release. When a newer one is out, you get a
note in the Console and over the Scene view, and a card at the top of the setup window with **See what's new** and
**Skip this version**.

- **VideoRBI > Check for Updates** checks straight away.
- **VideoRBI > Check for Updates Automatically** turns the daily check off or on.

The check runs in the Unity editor only, never in your world. It's a signed-out read of GitHub's public releases
page and sends nothing about your project. Updating itself still happens in the Creator Companion.
