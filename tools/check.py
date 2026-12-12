#!/usr/bin/env python3
# VideoRBI checks. (c) 2026 Maddie/Matta (E_DX). MIT licence.
"""Checks that need no Unity: run before every pull request (CI runs it too).

- every file and folder in the packages has a .meta, and no .meta is left without its file
- no two assets share a GUID
- every GUID an asset points at belongs to the packages, or to Unity, UdonSharp or the VRChat SDK
  (listed in tools/external-guids.txt), so nothing points at a deleted or foreign asset
- package.json and .asmdef files are valid JSON
- C# braces and brackets balance, and nothing uses the old Texel namespace
"""
import json, os, re, sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PKGS = [os.path.join(ROOT, "Packages", p) for p in ("com.edx-x11.commonrbi", "com.edx-x11.videorbi")]
YAML_EXT = (".prefab", ".unity", ".mat", ".asset", ".controller", ".anim", ".renderTexture", ".physicMaterial", ".mixer", ".asmdef")
problems = []

def walk(top):
    for d, dirs, files in os.walk(top):
        dirs[:] = [x for x in dirs if not x.endswith("~") and not x.startswith(".")]
        yield d, dirs, files

owned = {}
for pkg in PKGS:
    for d, dirs, files in walk(pkg):
        for name in dirs + files:
            path = os.path.join(d, name)
            if name.endswith(".meta"):
                if not os.path.exists(path[:-5]):
                    problems.append(f"orphan .meta: {os.path.relpath(path, ROOT)}")
                continue
            if not os.path.exists(path + ".meta"):
                if d != pkg or name not in ("package.json",):
                    problems.append(f"missing .meta: {os.path.relpath(path, ROOT)}")
                continue
            g = re.search(r"^guid: ([0-9a-f]{32})", open(path + ".meta").read(), re.M)
            if not g:
                problems.append(f"no guid in {os.path.relpath(path, ROOT)}.meta"); continue
            if g.group(1) in owned:
                problems.append(f"duplicate guid {g.group(1)}: {owned[g.group(1)]} and {os.path.relpath(path, ROOT)}")
            owned[g.group(1)] = os.path.relpath(path, ROOT)

external = set()
ext_file = os.path.join(ROOT, "tools", "external-guids.txt")
if os.path.exists(ext_file):
    external = {l.split()[0] for l in open(ext_file) if l.strip() and not l.startswith("#")}

for pkg in PKGS:
    for d, _, files in walk(pkg):
        for f in files:
            path = os.path.join(d, f)
            rel = os.path.relpath(path, ROOT)
            if f.endswith(YAML_EXT):
                text = open(path, encoding="utf-8", errors="replace").read()
                for g in set(re.findall(r"guid: ([0-9a-f]{32})", text)) | set(re.findall(r'"GUID:([0-9a-f]{32})"', text)):
                    if g not in owned and g not in external:
                        problems.append(f"{rel} points at unknown asset {g}")
            if f.endswith((".json", ".asmdef")):
                try:
                    json.load(open(path, encoding="utf-8-sig"))
                except ValueError as e:
                    problems.append(f"{rel}: bad JSON ({e})")
            if f.endswith(".cs"):
                src = open(path, encoding="utf-8-sig").read()
                code = re.sub(r'//[^\n]*|/\*.*?\*/|@"(?:[^"]|"")*"|\$?"(?:\\.|[^"\\\n])*"|\'(?:\\.|[^\'\\])\'', '', src, flags=re.S)
                for o, c in ("{}", "()", "[]"):
                    if code.count(o) != code.count(c):
                        problems.append(f"{rel}: {code.count(o)} '{o}' but {code.count(c)} '{c}'")
                if re.search(r"\b(namespace|using) Texel\b", code):
                    problems.append(f"{rel}: uses the old Texel namespace")

if problems:
    print(f"{len(problems)} problem(s):")
    for p in problems:
        print("  " + p)
    sys.exit(1)
print(f"OK: {len(owned)} assets, all references resolve")
