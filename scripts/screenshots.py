#!/usr/bin/env python3
"""Make all screenshots of the website and the manual (website/img/*.png) from self-tests.

usage: scripts/screenshots.py [--recording <mp4>] [--query arrow] [--only overview,mixer,ai,play]

Sources in the pictures: a generator from the pack (melting blobs as a wireframe, transparent
background, on top), an NDI source (a second self-test videoping sends the pack's starfield warp with
big mixed geometric forms as "starfield", luma-keyed), your
last recording (the newest mp4 in ~/Videos/videoping, or --recording) and the first videopong.net
clip of the search (--query, default "arrow"; needs the internet). --only writes just those pictures
(names without .png / .mp4). The manual's movies (play, effects, animate, bake: website/img/*.mp4 with a
.jpg poster) come from a scripted mouse (src/script.rs) and need ffmpeg. Every self-test runs in its own temporary folder, never with your
session, config or autosave; the ai pictures use the mocks scripts/ai-mock-*.py (no key, nothing is
billed). The NDI library has to be installed (see install.md). The window has to come out 3000x1818
(the crops are made for that). Build first: cargo build --release
"""
import glob, json, os, shutil, subprocess, sys, tempfile, time, urllib.request
from PIL import Image, ImageDraw, ImageFont

args = sys.argv[1:]
if args and args[0] in ("-h", "--help"):
    sys.exit(__doc__)
def opt(name, default):
    return args[args.index(name) + 1] if name in args else default
recordings = sorted(glob.glob(os.path.expanduser("~/Videos/videoping/*.mp4")), key=os.path.getmtime)
recording = os.path.abspath(opt("--recording", recordings[-1] if recordings else ""))
query = opt("--query", "arrow")
only = set(opt("--only", "").split(",")) - {""}
if not os.path.isfile(recording):
    sys.exit("no recording: pass --recording <mp4>")
repo = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
out = os.path.join(repo, "website", "img")
exe = os.path.join(repo, "target", "release", "videoping")
pack = os.path.join(repo, "isf-pack")
W, H = 3000, 1818
port0 = 7800 + os.getpid() % 100


def start(name, env, session=None, mock=None):
    """A self-test videoping in its own folder; returns (process, folder, mock server)."""
    d = tempfile.mkdtemp(prefix=f"vp-shot-{name}-")
    env = dict(env)
    env.setdefault("VIDEOPING_SELFTEST_CLIP", "/nonexistent")
    if session is not None:
        p = os.path.join(d, "session.json")
        json.dump(session, open(p, "w"), indent=1)
        env["VIDEOPING_SELFTEST_SESSION"] = p
    server = None
    if mock:
        port = str(port0 + 50)
        server = subprocess.Popen([sys.executable, os.path.join(repo, "scripts", mock), port, os.path.join(d, "mock.jsonl")])
        time.sleep(1)
        env["VIDEOPING_SELFTEST_AI"] = f"http://127.0.0.1:{port}"
    proc = subprocess.Popen([exe], env=dict(os.environ, VIDEOPING_SELFTEST=d, **env), stdout=subprocess.DEVNULL, stderr=open(os.path.join(d, "stderr.txt"), "w"))
    return proc, d, server


def shot(name, env, session=None, mock=None):
    proc, d, server = start(name, env, session, mock)
    try:
        proc.wait(timeout=120)
    finally:
        if server:
            server.terminate()
    f = os.path.join(d, f"ui_{W}x{H}.rgba")
    if not os.path.exists(f):
        sys.exit(f"{name}: no {W}x{H} screenshot (other screen size? see {d})")
    print("took", name)
    return Image.frombytes("RGBA", (W, H), open(f, "rb").read()).convert("RGB"), d


def pal(im, n=160, method=Image.Quantize.MEDIANCUT):
    return im.quantize(colors=n, method=method, dither=Image.Dither.NONE)


def save(im, name):
    if only and name[:-4] not in only:
        return
    im.save(os.path.join(out, name), optimize=True)
    print("wrote", name, im.size)


def anim(v, lo, hi):
    return {"Anim": [{"value": v, "lo": lo, "hi": hi, "mode": "Pause", "loop_mode": "Loop", "speed": {"bpm_mode": False, "free": 0.25, "beats": 4.0}, "phase": 0.0, "dir": 1.0}]}


OUTPUT = {"width": 1920, "height": 1080, "window_open": False, "fullscreen": False, "ndi_enabled": False, "ndi_name": "videoping", "ndi_lib_dir": "",
          "fps": 60, "screen": 0, "prefer_nvidia": False, "mapping": "", "mapping_on": False, "map_ndi": False, "map_rec": False}
MIX = lambda t="Alpha", a=1.0: {"mix_type": t, "amount": a, "rgb": [True, True, True]}
TRANSPORT = {"mode": "Forward", "loop_mode": "Loop", "speed": {"bpm_mode": False, "free": 1.0, "beats": 4.0}, "in_pt": 0.0, "out_pt": 1.0}


def session(slots, layers, selected, roots):
    full = slots + [None] * (32 - len(slots))
    return {"slots": full, "page": 0, "selected_instance": selected, "layers": layers, "selected_layer": 1, "bpm": 124.0, "output_effects": [],
            "master": {"brightness": 1.0}, "output": dict(OUTPUT), "finder_roots": roots, "finder_favs": [], "next_id": 100}


# the guide: the overview with a box and a label around each part of the live tab
PLUM = (139, 74, 135)
# boxes in the coordinates of the 1500 x 909 overview: (number, x0, y0, x1, y1, title, hint, label corner)
GUIDE = [
    # (number, box x0, y0, x1, y1, title, hint, label at (fx, fy) of the box, or below it with fy > 1)
    (1, 2, 1, 402, 17, "tabs", "live, shader editor, ai: for the show; apart: the setup tabs", (0.0, 1.3)),
    (2, 822, 1, 1498, 17, "top bar", "GPU, CPU, fps, session file, new / save / load, undo, help", (1.0, 1.3)),
    (3, 2, 20, 193, 907, "finder", "your clips, shaders, inputs and videopong.net: drag them into the grid", (0.5, 0.5)),
    (4, 198, 20, 530, 502, "prepare grid", "your material; a colored border = live on that layer", (0.5, 0.62)),
    (5, 198, 512, 530, 692, "master, bpm, record", "", (0.6, 0.48)),
    (6, 536, 20, 1011, 346, "the selected slot", "preview, timeline, load into L1 L2 L3, bake, duplicate", (0.5, 0.45)),
    (7, 536, 350, 1011, 907, "its effects", "in order from top to bottom; drop effects from the finder here", (0.5, 0.45)),
    (8, 1018, 20, 1497, 294, "output", "what the audience sees", (0.5, 0.88)),
    (9, 1018, 298, 1497, 605, "mixer", "3 layers, L1 on top: mix type, amount, the slot's timeline", (0.5, 0.97)),
    (10, 1018, 609, 1497, 907, "output effects", "on the whole mix, after the mixer", (0.5, 0.45)),
]


def wrap(d, text, font, width):
    lines, line = [], ""
    for w in text.split():
        t = (line + " " + w).strip()
        if line and d.textlength(t, font=font) > width:
            lines.append(line)
            line = w
        else:
            line = t
    return lines + ([line] if line else [])


def guide(im):
    """The overview with a box and a label around each part of the live tab."""
    s = im.width / 1500
    im = Image.blend(im.convert("RGB"), Image.new("RGB", im.size), 0.35)   # darker: the labels stand out
    d = ImageDraw.Draw(im)
    font = "/usr/share/fonts/truetype/dejavu/DejaVuSans"
    bold = ImageFont.truetype(font + "-Bold.ttf", round(15 * s))
    small = ImageFont.truetype(font + ".ttf", round(11.5 * s))
    pad, tline, hline = round(7 * s), round(19 * s), round(15 * s)
    for n, x0, y0, x1, y1, title, hint, (fx, fy) in GUIDE:
        box = [round(v * s) for v in (x0, y0, x1, y1)]
        d.rectangle(box, outline=(0, 0, 0), width=round(4 * s))
        d.rectangle(box, outline=(255, 255, 255), width=round(2 * s))
        # the label: a plum tag with the number and the title, the hint wrapped below
        t = f"{n}  {title}"
        # labels below a box (the top bar) stay narrow, above the finder column
        maxw = round(165 * s) if fy > 1 else min(round(330 * s), max(box[2] - box[0] - 4 * pad, round(170 * s)))
        lines = wrap(d, hint, small, maxw)
        lw = max([d.textlength(t, font=bold)] + [d.textlength(l, font=small) for l in lines]) + 2 * pad
        lh = tline + hline * len(lines) + 2 * pad
        lx = box[0] + 2 * pad + fx * (box[2] - box[0] - 4 * pad - lw)
        ly = box[3] + pad if fy > 1 else box[1] + 2 * pad + fy * (box[3] - box[1] - 4 * pad - lh)
        lx = min(max(lx, pad), im.width - lw - pad)
        d.rounded_rectangle([lx, ly, lx + lw, ly + lh], radius=round(5 * s), fill=PLUM, outline=(255, 255, 255), width=max(1, round(s)))
        d.text((lx + pad, ly + pad - round(2 * s)), t, font=bold, fill=(255, 255, 255))
        for i, l in enumerate(lines):
            d.text((lx + pad, ly + pad + tline + i * hline), l, font=small, fill=(240, 228, 238))
    return im


def run_script(name, steps, session, env=None):
    """A self-test with a scripted mouse (src/script.rs); returns its folder. Tried twice: a run
    seldom hangs (then it is stopped after 3 minutes)."""
    for attempt in (1, 2):
        d = tempfile.mkdtemp(prefix=f"vp-script-{name}-")
        sp = os.path.join(d, "script.json")
        json.dump({"steps": steps}, open(sp, "w"), indent=1)
        proc, folder, _ = start(name, dict(env or {}, VIDEOPING_SELFTEST_SCRIPT=sp), session)
        try:
            proc.wait(timeout=180)
            return folder
        except subprocess.TimeoutExpired:
            proc.kill()
            print(f"{name}: no end after 3 minutes" + (", once more" if attempt == 1 else ""))
    sys.exit(f"{name}: the script did not finish")


def movie(name, script, session):
    """An mp4 for the manual (website/img/<name>.mp4) and its poster (<name>.jpg, at `poster` s)."""
    if only and name not in only:
        return
    for attempt in (1, 2):
        tmp = tempfile.mkdtemp(prefix=f"vp-movie-{name}-")
        f = os.path.join(tmp, name + ".mp4")
        rec = dict(script["record"], record=f, fps=20, crf=30)
        d = run_script(name, [{"wait": 2.5}, rec, {"wait": 0.4}] + script["steps"] + [{"stop": True}, {"quit": True}], session)
        if not os.path.isfile(f):
            sys.exit(f"{name}: no movie (see script.log and stderr.txt in {d})")
        # a stall (the ui stood still for a moment, seldom: the machine was busy) shows in the movie
        log = open(os.path.join(d, "stderr.txt")).read()
        if ", 0 stalls" in log:
            break
        print(f"{name}: the ui stalled while recording" + (", once more" if attempt == 1 else f" (kept anyway, look at it; {d})"))
    shutil.copy(f, os.path.join(out, name + ".mp4"))
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-ss", str(script["poster"]), "-i", f, "-frames:v", "1", "-q:v", "4", os.path.join(out, name + ".jpg")], check=True)
    print("wrote", name + ".mp4", f"{os.path.getsize(f) // 1024} KB")


# the movies: what the mouse does (src/script.rs explains the steps); the crop in points, the width
# in pixels (3/4 of the points: the window's 2000 points become 1500 pixels)
DETAIL = [700, 0, 1360, 1212]               # the prepare detail column (points)
SEG = {"role": "Slider", "contains": "", "near": {"label": "Segments", "dx": 330}}
PIX = {"role": "Slider", "contains": "", "near": {"label": "Pixel size (px)", "dx": 330}}
MOVIES = {
    # playing a set: a generator from the finder into the grid, onto L3, then the NDI layer faded out and in
    "play": {"record": {"crop": [0, 0, 2000, 1212], "width": 1500}, "poster": 9.5, "steps": [
        {"click": {"label": "generators"}}, {"wait": 0.6},
        {"drag": {"label": "clockwork", "role": "Button"}, "to": {"label": "slot 5"}, "secs": 1.3}, {"wait": 0.7},
        {"click": {"label": "slot 5"}}, {"wait": 0.7},
        {"click": {"label": "L3", "role": "Button", "within": DETAIL}}, {"wait": 1.5},
        {"drag": {"contains": "luma fade", "at": [0.97, 0.5]}, "to": {"contains": "luma fade", "at": [0.03, 0.5]}, "secs": 2.2}, {"wait": 1.2},
        {"drag": {"contains": "luma fade", "at": [0.03, 0.5]}, "to": {"contains": "luma fade", "at": [0.99, 0.5]}, "secs": 1.6}, {"wait": 1.5}]},
    # effects: kaleido from the finder onto a clip's stack, its segments changed; mirror dropped on the
    # slot in the grid, then moved first with its arrow
    "effects": {"record": {"crop": [0, 0, 1356, 1212], "width": 1016}, "poster": 8.5, "steps": [
        {"click": {"label": "slot 3"}}, {"wait": 0.5},
        {"click": {"label": "effects", "within": [0, 0, 260, 1212]}}, {"wait": 0.5},
        {"drag": {"label": "kaleido", "role": "Button"}, "to": {"contains": "drop effects here", "within": DETAIL}, "secs": 1.3}, {"wait": 0.8},
        {"click": {"label": "▸ kaleido"}}, {"wait": 0.6},
        {"drag": dict(SEG, at=[0.079, 0.5]), "to": dict(SEG, at=[0.2, 0.5]), "secs": 1.6}, {"wait": 1.0},
        {"drag": {"label": "mirror", "role": "Button"}, "to": {"label": "slot 3"}, "secs": 1.3}, {"wait": 1.2},
        {"click": {"label": "↑", "within": DETAIL, "nth": 1}}, {"wait": 2.0}]},
    # a parameter animated: its range limited with "]", then play, bounce, to the bpm
    "animate": {"record": {"crop": [705, 0, 2000, 1212], "width": 972}, "poster": 6.0, "steps": [
        {"drag": dict(PIX, at=[1.0, 0.5], dx=-12), "to": dict(PIX, at=[0.3, 0.5]), "secs": 1.5}, {"wait": 0.6},
        {"click": {"label": "▶", "near": {"label": "Pixel size (px)", "dx": 100, "dy": 22}}}, {"wait": 2.5},
        {"click": {"label": "bounce", "near": {"label": "Pixel size (px)", "dx": 230, "dy": 22}}}, {"wait": 2.5},
        {"click": {"label": "bpm", "near": {"label": "Pixel size (px)", "dx": 300, "dy": 22}}}, {"wait": 3.0}]},
    # bake: the length typed (2 s), bake; the wait is left out of the movie; the clip in the next slot
    "bake": {"record": {"crop": [262, 24, 1356, 1212], "width": 820}, "poster": 5.0, "steps": [
        {"click": {"label": "slot 1"}}, {"wait": 0.6},
        {"click": {"role": "SpinButton", "label": "s", "near": {"label": "bake", "role": "Button"}}}, {"wait": 0.3},
        {"key": "A", "ctrl": True}, {"text": "2"}, {"wait": 0.3}, {"key": "Enter"}, {"wait": 0.5},
        {"click": {"label": "bake", "role": "Button"}}, {"wait": 2.0},
        {"pause": True}, {"wait_for": {"contains": "baked into slot"}, "timeout": 90}, {"resume": True}, {"wait": 1.0},
        {"click": {"label": "slot 5"}}, {"wait": 2.5}]},
}


# 0. the finder: the effects open with two favorites and the footprint bars, all category headers
# visible: the column below the preview, its long list cut (faded out) above the headers at the bottom
im, _ = shot("finder", {"VIDEOPING_SELFTEST_FINDER": "", "VIDEOPING_SELFTEST_FINDER_CAT": "effects"})
col = im.crop((0, 36 + 212, 390, H))
bg = col.getpixel((385, 1240))
cut, foot = 600, 80                       # list height kept, the last headers (NDI sources, videopong.net)
top = col.crop((0, 0, 390, cut))
fade = 60
for y in range(cut - fade, cut):
    k = (y - (cut - fade)) / fade
    for x in range(390):
        top.putpixel((x, y), tuple(round(a * (1 - k) + b * k) for a, b in zip(top.getpixel((x, y)), bg)))
fin = Image.new("RGB", (390, cut + 14 + foot), bg)
fin.paste(top, (0, 0))
fin.paste(col.crop((0, col.height - foot, 390, col.height)), (0, cut + 14))
save(fin, "finder.png")

# 1. videopong.net: the search, its finder picture and the first clip (downloaded into the folder)
im, vpdir = shot("videopong", {"VIDEOPING_SELFTEST_VP": query, "VIDEOPING_SELFTEST_STAY": "22"})
save(im.crop((0, 36, 390, 36 + 1060)), "videopong.png")
vpclips = [f for f in glob.glob(os.path.join(vpdir, "**", "*.mp4"), recursive=True)]
if not vpclips:
    sys.exit("videopong: no clip downloaded")
vpclip = vpclips[0]
print("videopong clip:", os.path.basename(vpclip))

# 2. the NDI source: a second videoping sends the starfield (big mixed geometric forms) as "starfield"
sender_session = session([{"id": 1, "name": "starfield", "source": {"Generator": {"path": f"{pack}/generators/starfield-warp.fs",
                          "params": [{"name": "style", "value": anim(8.0, 0.0, 8.0)}, {"name": "formSize", "value": anim(6.0, 0.3, 16.0)}]}}, "effects": [], "seed": 0.3}],
                         [{"instance": 1, "active": True, "mix": MIX()}, {"instance": None, "active": True, "mix": MIX()}, {"instance": None, "active": True, "mix": MIX()}], None, [pack])
# 25 fps is plenty for a source, and leaves the GPU to the videoping in the pictures (its fps counter)
sender_session["output"].update({"ndi_enabled": True, "ndi_name": "starfield", "fps": 25})
sender, _, _ = start("ndi-sender", {"VIDEOPING_SELFTEST_STAY": "300", "VIDEOPING_SELFTEST_SHOT_AT": "290"}, sender_session)
try:
    # its full network name ("MACHINE (starfield)"), from a probe with MCP
    mport = str(port0 + 60)
    probe, _, _ = start("ndi-probe", {"VIDEOPING_SELFTEST_MCP": mport, "VIDEOPING_SELFTEST_STAY": "40"})
    ndi = None
    for _ in range(60):
        time.sleep(0.5)
        try:
            req = urllib.request.Request(f"http://127.0.0.1:{mport}/mcp", json.dumps({"jsonrpc": "2.0", "id": 1, "method": "tools/call", "params": {"name": "list_files", "arguments": {"kind": "ndi"}}}).encode(), {"Content-Type": "application/json"})
            text = json.load(urllib.request.urlopen(req, timeout=5))["result"]["content"][0]["text"]
            ndi = next((l.split(" | ", 1)[1] for l in text.splitlines() if l.startswith("ndi | ") and "(starfield)" in l), None)
            if ndi:
                break
        except Exception:
            pass
    probe.terminate()
    if not ndi:
        sys.exit("NDI: the sender was not found (NDI library installed?)")
    print("ndi source:", ndi)

    # 3. the session of the pictures; the finder shows only these clips (a folder of links to them)
    media = tempfile.mkdtemp(prefix="vp-shot-media-")
    rec_link = os.path.join(media, os.path.basename(recording))
    # a short name: a long one widens the finder column and shifts every crop to its right
    short = os.path.basename(vpclip).split(" - ")[0].split(" [")[0].strip()
    vp_link = os.path.join(media, (short or "videopong clip") + ".mp4")
    os.symlink(recording, rec_link)
    os.symlink(vpclip, vp_link)
    recording, vpclip = rec_link, vp_link
    slots = [
        {"id": 1, "name": "melting blobs", "source": {"Generator": {"path": f"{pack}/generators/melting-blobs.fs",
         "params": [{"name": "style", "value": anim(1.0, 0.0, 4.0)}, {"name": "bgAlpha", "value": anim(0.0, 0.0, 1.0)}]}}, "effects": [], "seed": 0.5},
        {"id": 2, "name": "starfield (NDI)", "source": {"Ndi": {"source": ndi}}, "effects": [], "seed": 0.5},
        {"id": 3, "name": os.path.splitext(os.path.basename(recording))[0], "source": {"Clip": {"path": recording, "transport": dict(TRANSPORT)}}, "effects": [], "seed": 0.5},
        {"id": 4, "name": os.path.splitext(os.path.basename(vpclip))[0], "source": {"Clip": {"path": vpclip, "transport": dict(TRANSPORT)}},
         "effects": [{"uid": 10, "path": f"{pack}/effects/pixelate.fs", "active": True, "mix": MIX(), "params": [{"name": "shape", "value": anim(1.0, 0.0, 4.0)}], "seed": 0.5, "open": True},
                     {"uid": 11, "path": f"{pack}/effects/rgb-split.fs", "active": True, "mix": MIX(), "params": [], "seed": 0.5, "open": True}], "seed": 0.5},
    ]
    layers = [{"instance": 1, "active": True, "mix": MIX()}, {"instance": 2, "active": True, "mix": MIX("LumaKey")}, {"instance": 3, "active": True, "mix": MIX()}]
    main = session(slots, layers, 4, [pack, media])
    # 30 fps output: a laptop decoding two clips, receiving NDI and drawing a 3000x1818 window reaches
    # it, so the fps counter shows no warning (at 60 it would read ~35 / 60 with a ⚠)
    main["output"]["fps"] = 30

    im, _ = shot("live", {"VIDEOPING_SELFTEST_SHOT_AT": "9"}, main)
    save(pal(im.resize((1500, 909), Image.LANCZOS)), "overview.png")
    save(pal(guide(im).resize((1500, 909), Image.LANCZOS), 200), "guide.png")
    # top bar without its empty middle: the tabs, then everything from the first text on the right
    bg = im.getpixel((1000, 18))
    right = next((x for x in range(760, W) if any(sum(abs(a - b) for a, b in zip(im.getpixel((x, y)), bg)) > 60 for y in range(6, 30))), 1740) - 16
    bar = Image.new("RGB", (720 + 20 + W - right, 36), bg)
    bar.paste(im.crop((0, 0, 720, 36)), (0, 0))
    bar.paste(im.crop((right, 0, W, 36)), (740, 0))
    save(bar, "topbar.png")
    # the columns (3000 px wide window): finder 0..390, prepare grid 392..1066, prepare detail 1068..2021,
    # mixer / output 2035..2988 (detail and mixer the same width)
    save(im.crop((392, 36, 392 + 674, 36 + 1440)), "prepare.png")
    # octree: median cut drops the small blue L1 button (to grey); octree keeps it at the same size
    save(pal(im.crop((1068, 36, 1068 + 953, 36 + 1700)), 256, Image.Quantize.FASTOCTREE), "detail.png")
    save(pal(im.crop((2035, 36, 2035 + 953, 36 + 1180))), "mixer.png")

    im, _ = shot("editor", {"VIDEOPING_SELFTEST_TAB": "shader", "VIDEOPING_SELFTEST_SHOT_AT": "9", "VIDEOPING_SELFTEST_EDIT": f"{pack}/effects/invert.fs"}, main, "ai-mock-shader.py")
    save(pal(im.resize((1500, 909), Image.LANCZOS), 200), "editor.png")

    im, _ = shot("ai", {"VIDEOPING_SELFTEST_TAB": "ai", "VIDEOPING_SELFTEST_SHOT_AT": "9"}, main, "ai-mock-live.py")
    save(pal(im.crop((0, 0, W, 640)).resize((1500, 320), Image.LANCZOS), 200), "ai.png")
    # 5. the movies of the manual (and their poster pictures): the same session, a scripted mouse
    # (VIDEOPING_SELFTEST_SCRIPT, src/script.rs; coordinates in points, the window is 2000 x 1212)
    # at 20 fps, the output too (the fps counter shows no warning while the window is recorded)
    mov = json.loads(json.dumps(main))
    mov["output"]["fps"] = 20
    for name, script in MOVIES.items():
        movie(name, script, mov)
    # the documentation window of an effect (its "?")
    if not only or "docs" in only:
        d = run_script("docs", [{"wait": 2.5}, {"click": {"label": "?", "near": {"label": "▾ pixelate"}}}, {"wait": 1.5},
                                {"shot": "docs", "crop": {"role": "Window", "label": "Pixelate", "pad": 2}}, {"wait": 0.5}, {"quit": True}], main)
        x0, y0, x1, y1 = json.load(open(os.path.join(d, "docs.json")))["crop"]
        im = Image.frombytes("RGBA", (W, H), open(os.path.join(d, f"docs_{W}x{H}.rgba"), "rb").read()).convert("RGB")
        save(pal(im.crop((x0, y0, x1, y1)), 200), "docs.png")
finally:
    sender.terminate()

# 4. the tabs without video: the built-in test session
im, _ = shot("midi", {"VIDEOPING_SELFTEST_MIDI": "1", "VIDEOPING_SELFTEST_TAB": "midi"})
save(pal(im.crop((0, 0, W, 1000)).resize((1500, 500), Image.LANCZOS)), "midi.png")
# the midi tab's ai mapping a virtual controller (the mock asks for the corners, writes 4 bindings)
im, _ = shot("midi-ai", {"VIDEOPING_SELFTEST_MIDIAI": "1", "VIDEOPING_SELFTEST_SHOT_AT": "22", "VIDEOPING_SELFTEST_STAY": "26"}, mock="ai-mock-midi.py")
save(pal(im.crop((0, 0, W, 1000)).resize((1500, 500), Image.LANCZOS), 200), "midi-ai.png")
im, _ = shot("mapping", {"VIDEOPING_SELFTEST_MAP": "grid", "VIDEOPING_SELFTEST_TAB": "mapping"})
save(pal(im.crop((0, 0, 1800, H)).resize((900, 909), Image.LANCZOS)), "mapping.png")
im, _ = shot("config", {"VIDEOPING_SELFTEST_TAB": "config"})
save(pal(im.crop((0, 0, W, 1300)).resize((1500, 650), Image.LANCZOS)), "config.png")
