#!/usr/bin/env python3
# VideoRBI build tool. (c) 2026 Maddie/Matta (E_DX). MIT licence.
"""Builds the website and the VRChat Creator Companion (VCC) listing into _site/.

  python3 tools/build.py site    the website, VCC listing (vpm.json) and package zips, ready for GitHub Pages
  python3 tools/build.py zips    just the package zips, into dist/ (for a GitHub release)

The listing serves the versions in each package.json. Zips are built the same way every time, so a zip's
SHA-256 only changes when the package does.
"""
import hashlib, html, io, json, os, re, shutil, sys, urllib.request, zipfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAGES = "https://videorbi.etworks.xyz"
LISTING_URL = f"{PAGES}/vpm.json"
PACKAGES = ["com.edx-x11.commonrbi", "com.edx-x11.videorbi"]
LISTING = {
    "name": "VideoRBI by E_DX",
    "id": "com.edx-x11.videorbi.vpm",
    "url": LISTING_URL,
    "author": "E_DX (Edx-X11)",
}

def manifest(name):
    with open(os.path.join(ROOT, "Packages", name, "package.json"), encoding="utf-8") as f:
        return json.load(f)

def zip_package(name, out_dir):
    m = manifest(name)
    src = os.path.join(ROOT, "Packages", name)
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, f"{name}-{m['version']}.zip")
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as z:
        for root, dirs, files in os.walk(src):
            dirs.sort()
            for f in sorted(files):
                full = os.path.join(root, f)
                info = zipfile.ZipInfo(os.path.relpath(full, src).replace(os.sep, "/"), date_time=(1980, 1, 1, 0, 0, 0))
                info.external_attr = 0o644 << 16
                info.compress_type = zipfile.ZIP_DEFLATED
                with open(full, "rb") as fh:
                    z.writestr(info, fh.read())
    return m, path

def build_zips(out_dir):
    return [zip_package(n, out_dir) for n in PACKAGES]

# ---- Older versions from GitHub releases --------------------------------------------------------------------------
# The site only hosts the newest zip of each package, so the listing would otherwise lose every older version the
# moment a new one is released, and VCC would refuse any project that still pins it ("Packages Missing").
# Every release keeps its zip as a release file, so each older version is listed with that permanent link.

def _github_json(url):
    """One GitHub API call. Uses GITHUB_TOKEN when the workflow provides it (a higher rate limit)."""
    request = urllib.request.Request(url, headers={"Accept": "application/vnd.github+json",
                                                   "User-Agent": "edx-vpm-listing"})
    token = os.environ.get("GITHUB_TOKEN")
    if token:
        request.add_header("Authorization", "Bearer " + token)
    with urllib.request.urlopen(request, timeout=30) as response:
        return json.load(response)


def _download(url):
    # No token here: release downloads redirect to a storage host that refuses a second sign-in.
    request = urllib.request.Request(url, headers={"User-Agent": "edx-vpm-listing"})
    with urllib.request.urlopen(request, timeout=120) as response:
        return response.read()


def _add_released_versions(packages, repo):
    """Adds every released version of these packages that isn't listed yet, linked to its GitHub release zip."""
    repo = os.environ.get("GITHUB_REPOSITORY", repo)
    names = set(packages)
    added = 0
    try:
        releases, page = [], 1
        while True:
            batch = _github_json("https://api.github.com/repos/%s/releases?per_page=100&page=%d" % (repo, page))
            releases += batch
            if len(batch) < 100:
                break
            page += 1
    except Exception as e:   # the newest versions are still listed; only the older ones are missing this time
        print("  note: couldn't read %s's releases (%s); listing the newest versions only" % (repo, e))
        return 0
    zip_name = re.compile(r"^(?P<name>[a-z0-9_.-]+)-(?P<version>\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?)\.zip$")
    for release in releases:
        if release.get("draft"):
            continue
        for asset in release.get("assets", []):
            m = zip_name.match(asset.get("name", ""))
            if not m or m.group("name") not in names:
                continue
            versions = packages[m.group("name")]["versions"]
            if m.group("version") in versions:
                continue
            try:
                data = _download(asset["browser_download_url"])
                with zipfile.ZipFile(io.BytesIO(data)) as z:
                    manifest = json.loads(z.read("package.json").decode("utf-8-sig"))
            except Exception as e:
                print("  note: skipped %s (%s)" % (asset["name"], e))
                continue
            if manifest.get("name") != m.group("name") or manifest.get("version") != m.group("version"):
                print("  note: skipped %s (its package.json says %s %s)" % (asset["name"], manifest.get("name"),
                                                                            manifest.get("version")))
                continue
            versions[m.group("version")] = dict(manifest, url=asset["browser_download_url"],
                                                zipSHA256=hashlib.sha256(data).hexdigest())
            added += 1
    print("  older versions listed from GitHub releases: %d" % added)
    return added


def build_site():
    out = os.path.join(ROOT, "_site")
    shutil.rmtree(out, ignore_errors=True)
    shutil.copytree(os.path.join(ROOT, "Website"), out)

    packages, rows = {}, []
    for m, path in build_zips(os.path.join(out, "vpm")):
        entry = dict(m)
        entry["url"] = f"{PAGES}/vpm/{os.path.basename(path)}"
        entry["zipSHA256"] = hashlib.sha256(open(path, "rb").read()).hexdigest()
        packages[m["name"]] = {"versions": {m["version"]: entry}}
        rows.append(f"<tr><td><code>{html.escape(m['displayName'])}</code></td><td>{html.escape(m['version'])}</td>"
                    f"<td>{html.escape(m['description'])}</td></tr>")

    _add_released_versions(packages, "Edx-X11/VideoRBI")
    with open(os.path.join(out, "vpm.json"), "w", encoding="utf-8") as f:
        json.dump(dict(LISTING, packages=packages), f, indent=2, ensure_ascii=False)

    index = os.path.join(out, "index.html")
    page = open(index, encoding="utf-8").read().replace("@LISTING@", LISTING_URL).replace("@PACKAGES@", "".join(rows))
    open(index, "w", encoding="utf-8").write(page)
    with open(os.path.join(out, "robots.txt"), "w") as f:
        f.write(f"User-agent: *\nAllow: /\nSitemap: {PAGES}/sitemap.xml\n")
    with open(os.path.join(out, "sitemap.xml"), "w") as f:
        f.write('<?xml version="1.0" encoding="UTF-8"?>\n<urlset xmlns="http://www.sitemaps.org/schemas/sitemap/0.9">\n'
                f"  <url><loc>{PAGES}/</loc></url>\n</urlset>\n")
    print(f"Site in _site/. VCC listing: {LISTING_URL}")

if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "site"
    if cmd == "site":
        build_site()
    elif cmd == "zips":
        for m, path in build_zips(os.path.join(ROOT, "dist")):
            print(path)
    else:
        sys.exit(__doc__)
