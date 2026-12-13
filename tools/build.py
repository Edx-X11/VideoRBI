#!/usr/bin/env python3
# VideoRBI build tool. (c) 2026 Maddie/Matta (E_DX). MIT licence.
"""Builds the website and the VRChat Creator Companion (VCC) listing into _site/.

  python3 tools/build.py site    the website, VCC listing (vpm.json) and package zips, ready for GitHub Pages
  python3 tools/build.py zips    just the package zips, into dist/ (for a GitHub release)

The listing serves the versions in each package.json. Zips are built the same way every time, so a zip's
SHA-256 only changes when the package does.
"""
import hashlib, html, json, os, shutil, sys, zipfile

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
