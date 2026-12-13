# Releasing VideoRBI

Releases are mostly automatic. You choose the version and merge a pull request; GitHub does the rest.

1. **Actions → Prepare Release → Run workflow.** Pick `patch`, `minor` or `major` (or type an exact version such
   as `1.2.0`), and say whether CommonRBI changes too. Optionally give it a **name** and a **tagline**
   (see below). It sets the version everywhere (both `package.json` files,
   VideoRBI's CommonRBI requirement and the Options panel label), drafts the changelog from the commits since the
   last release, and pushes a `release/v<version>` branch.
2. **Open the pull request** from the link in the run's summary. Rewrite the drafted changelog lines in plain words
   if you like. CI checks the version and changelog agree.
3. **Merge it.** The Release workflow tags `v<version>`, makes the GitHub release with both package zips and the
   changelog as notes, and publishes the website and Creator Companion listing from that tag.

Then the Creator Companion offers the update, and Unity's update checker tells people it's out.

## Names and taglines

Every release gets a name, shown after the version: **VideoRBI 1.1.0-Haar**. Leave the name box empty and it
takes the next unused Scots weather word from `tools/release-names.txt` (Dreich, Smirr, Haar, Blatter,
Gloaming…), or type your own single word.

The **tagline** is one fun line about the release, like *"The videoplayer now runs supa fast"*. It goes at the
top of the release notes and shows in Unity's update notice when people get the new version.

The name is only a label: the package version stays plain (`1.1.0`), so the Creator Companion still treats it
as a normal release.

## Good to know

- The Creator Companion listing always serves the **latest release**, not whatever is on main, so unreleased work
  never reaches people early.
- Without the workflow, `python3 tools/bump.py patch` does step 1 on your own computer. Commit, push and merge
  as usual.
- If a release run fails part-way, fix the problem and use **Actions → Release → Run workflow** to retry. It skips
  any version that already has a tag.
- Version numbers: `patch` for fixes, `minor` for new features, `major` for changes that need people to redo
  their setup.
