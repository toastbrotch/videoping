#!/usr/bin/env python3
"""Render ISF shaders in a real videoping and save what they look like.

usage: scripts/render-shaders.py <outdir> <shader.fs>... [--set P=value ...] [--base generator.fs]
                                 [--wait seconds] [--width px] [--footprint]

Starts a self-test videoping (MCP on, its own folder, never your session) with the shaders' folders
linked into its finder. Each shader gets its own slot (20, 21, ...) and is put on a layer, so it is
really rendered (the self-test's own click script cannot select something else instead):
  - a generator is shown as it is;
  - an effect is put on a generator (--base, default scripts/demo-scene.fs, a test picture made for this) and shown on it.
--set P=value sets the shader's parameter P (numbered as the ui counts them, image inputs left out;
e.g. 1=2 picks the second choice); for an effect it sets the effect's parameter. Saves two frames of
each as PNG (<name>-1.png, <name>-2.png, --wait seconds apart), prints compile errors.
--footprint: afterwards measures each shader's GPU time as the resource meter does
(VIDEOPING_SELFTEST_FOOTPRINT) and prints its step: light / medium / heavy = the FOOTPRINT value.
Build first: cargo build --release
"""
import base64
import json
import os
import shutil
import subprocess
import sys
import tempfile
import time
import urllib.request

args = sys.argv[1:]
if not args:
    sys.exit(__doc__)
out = os.path.abspath(args.pop(0))
sets, files, wait, width, base, footprint = [], [], 1.5, 640, None, False
while args:
    a = args.pop(0)
    if a == "--set":
        sets.append(args.pop(0))
    elif a == "--wait":
        wait = float(args.pop(0))
    elif a == "--width":
        width = int(args.pop(0))
    elif a == "--base":
        base = os.path.abspath(args.pop(0))
    elif a == "--footprint":
        footprint = True
    else:
        files.append(os.path.abspath(a))
os.makedirs(out, exist_ok=True)
repo = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
base = base or os.path.join(repo, "scripts/demo-scene.fs")
binary = os.path.join(repo, "target/release/videoping")

# the self-test folder: the shaders' folders linked in (MCP only loads files of the finder)
tmp = tempfile.mkdtemp(prefix="vp-render-")
links = {}
for i, d in enumerate(sorted({os.path.dirname(f) for f in files + [base]})):
    link = os.path.join(tmp, f"shaders{i}")
    os.symlink(d, link)
    links[d] = link


def linked(f):
    return os.path.join(links[os.path.dirname(f)], os.path.basename(f))


def is_effect(f):
    head = open(f, encoding="utf-8").read()
    head = head[head.find("/*") + 2:head.find("*/")]
    try:
        inputs = json.loads(head).get("INPUTS", [])
    except ValueError:
        return False
    return any(i.get("NAME") == "inputImage" and i.get("TYPE") == "image" for i in inputs)


port = 7480 + os.getpid() % 100
env = dict(os.environ, VIDEOPING_SELFTEST=tmp, VIDEOPING_SELFTEST_MCP=str(port), VIDEOPING_SELFTEST_STAY="600",
           VIDEOPING_SELFTEST_CLIP="/nonexistent")
proc = subprocess.Popen([binary], env=env, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
URL = f"http://127.0.0.1:{port}/mcp"


def call(name, a):
    body = json.dumps({"jsonrpc": "2.0", "id": 1, "method": "tools/call", "params": {"name": name, "arguments": a}}).encode()
    req = urllib.request.Request(URL, body, {"Content-Type": "application/json"})
    return json.load(urllib.request.urlopen(req, timeout=30))["result"]


def text(r):
    return r["content"][0].get("text", "")


try:
    for _ in range(120):
        try:
            call("state", {})
            break
        except Exception:
            time.sleep(0.25)
    time.sleep(12)  # the self-test's own click script clears the session in its first seconds
    for n, f in enumerate(files):
        name = os.path.splitext(os.path.basename(f))[0]
        slot = 20 + n
        effect = is_effect(f)
        r = call("load_file", {"path": linked(base if effect else f), "slot": slot})
        if r.get("isError"):
            print(name, text(r))
            continue
        prefix = f"/slot/{slot}"
        if effect:
            r = call("add_effect", {"path": linked(f), "slot": slot})
            if r.get("isError"):
                print(name, text(r))
                continue
            prefix += "/fx/1"
        # on a layer: rendered every frame
        call("set", {"address": f"/slot/{slot}/load"})
        for s in sets:
            k, v = s.split("=", 1)
            r = call("set", {"address": f"{prefix}/param/{k}", "value": float(v)})
            if r.get("isError"):
                print(name, text(r))
        suffix = "".join("-" + s.replace("=", "") for s in sets)
        for i in (1, 2):
            time.sleep(wait)
            c = call("frame", {"source": f"slot {slot}", "width": width})["content"][0]
            if c.get("type") == "image":
                path = os.path.join(out, f"{name}{suffix}-{i}.png")
                open(path, "wb").write(base64.b64decode(c["data"]))
            else:
                print(name, c.get("text", ""))
        print(f"{name}{suffix}: {os.path.join(out, name + suffix)}-1.png, -2.png" + (f" (on {os.path.basename(base)})" if effect else ""))
    print(text(call("shader_errors", {})))
finally:
    proc.terminate()
    proc.wait()

if footprint and files:
    # each shader alone, as the resource meter measures it (3 s each)
    fdir = tempfile.mkdtemp(prefix="vp-footprint-")
    for f in files:
        shutil.copy(f, fdir)
    # effects are measured on the self-test's clip: a test picture (as in dev.md)
    clip = os.path.join(tmp, "testclip.mp4")
    subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-f", "lavfi", "-i", "testsrc2=size=1280x720:rate=30", "-t", "8",
                    "-c:v", "libx264", "-pix_fmt", "yuv420p", clip], check=False)
    fenv = dict(os.environ, VIDEOPING_SELFTEST=tmp, VIDEOPING_SELFTEST_FOOTPRINT=fdir,
                VIDEOPING_SELFTEST_STAY=str(5 + 3 * len(files)))
    if not os.path.exists(clip):
        print("footprint: no ffmpeg for the test clip, effects cannot be measured")
        fenv["VIDEOPING_SELFTEST_CLIP"] = "/nonexistent"
    res = subprocess.run([binary], env=fenv, capture_output=True, text=True, timeout=60 + 4 * len(files))
    for line in res.stderr.splitlines():
        if line.startswith("selftest footprint") and "done" not in line:
            print(line.replace(fdir + "/", "").replace("selftest footprint ", "footprint "))
    shutil.rmtree(fdir, ignore_errors=True)
shutil.rmtree(tmp, ignore_errors=True)
