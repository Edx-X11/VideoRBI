#!/usr/bin/env python3
"""Sets a new version everywhere it's written, ready for a release.

  python3 tools/bump.py 1.1.0                    VideoRBI 1.1.0, CommonRBI unchanged
  python3 tools/bump.py patch                    VideoRBI x.y.z -> x.y.(z+1)
  python3 tools/bump.py minor --commonrbi patch  also bump CommonRBI, and VideoRBI's requirement for it
  python3 tools/bump.py patch --notes notes.md   use notes.md as the changelog entry
  python3 tools/bump.py minor --name Haar --tagline "The videoplayer now runs supa fast"

Every release gets a name (the next unused Scots weather word in tools/release-names.txt unless --name is given)
and, optionally, a one-line tagline shown at the top of the release and in Unity's update notice.

Changes: both package.json files, VideoRBI's CommonRBI requirement, the version label in the Options panel,
and a new '## VideoRBI <version>-<Name>' section (and "## CommonRBI <version>" when bumped) at the top of CHANGELOG.md.
Prints the new VideoRBI version on the last line.
"""
import argparse, json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
VRBI = os.path.join(ROOT, "Packages", "com.edx-x11.videorbi", "package.json")
CRBI = os.path.join(ROOT, "Packages", "com.edx-x11.commonrbi", "package.json")
PANEL = os.path.join(ROOT, "Packages", "com.edx-x11.videorbi", "Runtime", "Prefabs", "UI", "Options Panel.prefab")
CHANGELOG = os.path.join(ROOT, "CHANGELOG.md")
NAMES = os.path.join(ROOT, "tools", "release-names.txt")
VERSION = re.compile(r"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$")


def has_section(log, product, version):
    return re.search(rf'^## {product} {re.escape(version)}(?:-[^\W\d_]+)?$', log, re.M) is not None


def next_name(log):
    used = set(re.findall(r'^## VideoRBI \d+\.\d+\.\d+-([^\W\d_]+)$', log, re.M))
    for line in read(NAMES).splitlines():
        name = line.split("|")[0].strip()
        if name and not name.startswith("#") and name not in used:
            return name
    return ""


def read(path):
    with open(path, encoding="utf-8", newline="") as f:
        return f.read()


def write(path, text):
    with open(path, "w", encoding="utf-8", newline="") as f:
        f.write(text)


def next_version(current, how):
    if how in (None, "", "keep"):
        return current
    if VERSION.match(how):
        return how
    major, minor, patch = (int(x) for x in current.split("-")[0].split("."))
    if how == "major":
        return f"{major + 1}.0.0"
    if how == "minor":
        return f"{major}.{minor + 1}.0"
    if how == "patch":
        return f"{major}.{minor}.{patch + 1}"
    sys.exit(f"'{how}' isn't a version (like 1.2.0) or one of patch, minor, major")


def set_json_version(path, version):
    # Replaces only the version line, so the rest of the file keeps its layout.
    text = read(path)
    new, n = re.subn(r'("version"\s*:\s*")[^"]*(")', lambda m: m.group(1) + version + m.group(2), text, count=1)
    if n != 1:
        sys.exit(f"no version in {path}")
    write(path, new)


def changelog_section(title, notes):
    return f"## {title}\n\n{notes.strip() or '- '}\n\n"


def main():
    ap = argparse.ArgumentParser(description="Set a new VideoRBI (and optionally CommonRBI) version everywhere.")
    ap.add_argument("videorbi", help="new version, or patch / minor / major")
    ap.add_argument("--commonrbi", default="keep", help="new CommonRBI version, or patch / minor / major / keep (default)")
    ap.add_argument("--notes", help="file with the changelog entry for VideoRBI (Markdown list)")
    ap.add_argument("--commonrbi-notes", help="file with the changelog entry for CommonRBI")
    ap.add_argument("--name", default="", help="release name (default: the next unused one in tools/release-names.txt)")
    ap.add_argument("--tagline", default="", help='one fun line about the release, e.g. "The videoplayer now runs supa fast"')
    args = ap.parse_args()

    old_v = json.loads(read(VRBI))["version"]
    old_c = json.loads(read(CRBI))["version"]
    new_v = next_version(old_v, args.videorbi)
    new_c = next_version(old_c, args.commonrbi)
    if new_v == old_v:
        sys.exit(f"VideoRBI is already {old_v}")

    set_json_version(VRBI, new_v)
    if new_c != old_c:
        set_json_version(CRBI, new_c)
        text = read(VRBI)
        text, n = re.subn(r'("com\.edx-x11\.commonrbi"\s*:\s*")[^"]*(")',
                          lambda m: m.group(1) + "^" + new_c + m.group(2), text, count=1)
        if n != 1:
            sys.exit("VideoRBI's package.json doesn't list CommonRBI")
        write(VRBI, text)

    typed = re.sub(r"[\W\d_]", "", args.name)
    name = (typed[:1].upper() + typed[1:]) if typed else next_name(read(CHANGELOG))
    label = f"{new_v}-{name}" if name else new_v

    panel = read(PANEL)
    panel, n = re.subn(r"(m_Text: VideoRBI )\S+", lambda m: m.group(1) + label, panel)
    if n != 1:
        sys.exit(f"expected one 'VideoRBI <version>' label in the Options panel, found {n}")
    write(PANEL, panel)

    log = read(CHANGELOG)
    tagline = " ".join(args.tagline.split())
    if not has_section(log, "VideoRBI", new_v):
        notes = read(args.notes) if args.notes else ""
        if tagline:
            notes = f"> {tagline}\n\n" + notes.strip()
        added = changelog_section(f"VideoRBI {label}", notes)
        if new_c != old_c and not has_section(log, "CommonRBI", new_c):
            cnotes = read(args.commonrbi_notes) if args.commonrbi_notes else ""
            added += changelog_section(f"CommonRBI {new_c}", cnotes)
        head = "# Changelog\n\n"
        log = head + added + log[len(head):] if log.startswith(head) else added + log
        write(CHANGELOG, log)

    print(f"VideoRBI {old_v} -> {label}" + (f": {tagline}" if tagline else ""))
    if new_c != old_c:
        print(f"CommonRBI {old_c} -> {new_c}")
    print(new_v)


if __name__ == "__main__":
    main()
