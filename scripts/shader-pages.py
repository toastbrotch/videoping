#!/usr/bin/env python3
"""The shader pack's catalog page: isf-pack/{generators,effects}/*.fs -> website/generators-and-effects.html

usage: python3 scripts/shader-pages.py                  # the page, from the shader headers
       python3 scripts/shader-pages.py --thumbs [name...]  # first render pictures (all, or these)

Everything on the page comes from the shaders' own headers (isf-extensions.md): DESCRIPTION,
FOOTPRINT, DOC, the inputs (count, labels, descriptions), PASSES. Only the groups and display names
live here (GEN_GROUPS, FX_GROUPS); a shader that is not listed lands in "New" with a name made from
its file name. Saved looks ("save as" copies: name 2.fs, or any file whose VIDEOPING key names a
"from") are left out.

--thumbs renders each shader with its defaults in a real videoping (scripts/render-shaders.py,
build first: cargo build --release): a generator as it is, an effect on scripts/demo-scene.fs. Saves
website/img/generators/<name>.jpg and website/img/effects/<name>.jpg (480 x 270).
"""
import html
import importlib.util
import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
PAGE = ROOT / "website" / "generators-and-effects.html"
REPO = "https://github.com/toastbrotch/videoping"
RAW = "https://raw.githubusercontent.com/toastbrotch/videoping/main"
TW, TH = 480, 270

# groups in page order: (title, subtitle, [(file name, display name)]); A-Z within a group
GEN_GROUPS = [
    ("Patterns & lines", "flat and graphic", [
        ("bauhaus-grid", "Bauhaus grid"), ("circuit-lightning", "Circuit lightning"), ("circuit-strike", "Circuit strike"), ("contour-map", "Contour map"), ("dot-matrix", "Dot matrix"),
        ("hex-pulse", "Hex pulse"), ("kaleido-flower", "Kaleido flower"), ("line-machine", "Line machine"), ("lissajous", "Lissajous"),
        ("moire", "Moire"), ("neon-mandala", "Neon mandala"), ("parallel-lines", "Parallel lines"), ("shape-morph", "Shape morph"), ("truchet-flow", "Truchet flow"),
        ("voronoi-cells", "Voronoi cells")]),
    ("Graphic & graffiti", "reduced, stylish shapes", [
        ("glyph-morph", "Glyph morph"), ("graffiti-flow", "Graffiti flow"), ("graffiti-shapes", "Graffiti shapes"),
        ("orbit-sketch", "Orbit sketch"), ("orbits", "Orbits"), ("particle-swarm", "Particle swarm")]),
    ("Organic", "soft and liquid", [("ferro-goo", "Ferro goo"), ("melting-blobs", "Melting blobs")]),
    ("Depth & flight", "3D, tunnels, cities", [
        ("endless-corridor", "Endless corridor"), ("fractal-machine", "Fractal machine"),
        ("halftone-sphere", "Halftone sphere"), ("highway-tunnel", "Highway tunnel"), ("iso-city", "Iso city"),
        ("iso-cubes", "Iso cubes"), ("scanline-terrain", "Scanline terrain"), ("sliced-object", "Sliced object"),
        ("starfield-warp", "Starfield warp"), ("synthwave", "Synthwave")]),
    ("Machines", "gears and mechanics", [("clockwork", "Clockwork")]),
    ("Retro screens", "", [("crt-tv", "CRT TV")]),
    ("Digital & glitch", "broken on purpose", [("block-mosh", "Block mosh"), ("block-mosh-xl", "Block mosh XL")]),
    ("Seasonal", "cheesy on purpose", [
        ("new-years-fireworks", "New year's fireworks"), ("xmas-tree", "Xmas tree"),
        ("xmas-ugly-sweater", "Xmas ugly sweater")]),
]
FX_GROUPS = [
    ("Basics", "natural at the defaults, every slider goes far into the extreme", [
        ("basic-color", "Basic color"), ("basic-picture", "Basic picture"), ("basic-time", "Basic time"),
        ("blur", "Blur"), ("chroma-key", "Chroma key"), ("color-adjust", "Color adjust"), ("edges", "Edges"),
        ("invert", "Invert"), ("kaleido", "Kaleido"), ("mirror", "Mirror"), ("pixelate", "Pixelate"),
        ("posterize", "Posterize"), ("rgb-split", "RGB split"), ("sharpen", "Sharpen"), ("strobe", "Strobe"),
        ("threshold", "Threshold"), ("trails", "Trails"), ("transform", "Transform"), ("vignette", "Vignette")]),
    ("Color", "", [
        ("color-isolate", "Color isolate"), ("color-reduce", "Color reduce"), ("duotone", "Duotone"),
        ("fold-colors", "Fold colors"), ("gradient-map", "Gradient map"), ("hue-rotate", "Hue rotate"),
        ("rgb-gain", "RGB gain")]),
    ("Light & glow", "", [
        ("aura-rings", "Aura rings"), ("light-contours", "Light contours"), ("light-curtain", "Light curtain"),
        ("neon-rim", "Neon rim")]),
    ("Analog & print", "", [
        ("composite-video-glitch", "Composite video glitch"), ("copy-machine", "Copy machine"),
        ("halftone-chaos", "Halftone chaos"), ("rutt-etra", "Rutt-Etra")]),
    ("Glitch", "", [("aurora-mosh", "Aurora mosh"), ("digital-breakdown", "Digital breakdown")]),
    ("Feedback", "", [
        ("feedback", "Feedback"), ("optical-feedback", "Optical feedback"),
        ("optical-feedback-keyer", "Optical feedback keyer"),
        ("optical-feedback-3tubes", "Optical feedback, three tubes")]),
    ("Motion & machine vision", "they react to movement: most to see on clips and cameras with a still background", [
        ("blob-detection", "Blob detection"), ("frame-diff", "Frame difference"), ("lidar-scan", "LiDAR scan"),
        ("motion-history", "Motion history"), ("tracking-hud", "Tracking HUD"), ("yolo-detect", "YOLO detect")]),
]
# the picture of an effect that looks natural (almost like its input) at the defaults is made with
# these values instead; the card says so ("picture with: ...")
SHOWCASE = {
    "basic-color": {"look": 4, "vibrance": 0.6},
    "basic-picture": {"angle": 10.0, "zoom": 0.82, "corners": 60.0, "border": 10.0, "outside": 1},
    "basic-time": {"rgbTime": 0.7, "recordEvery": 1.0, "echo": 0.7, "echoBlend": 1, "echoZoom": 0.5},
    "blur": {"radius": 22.0},
    "sharpen": {"amount": 20.0, "radius": 8.0},
    "color-adjust": {"contrast": 1.8, "saturation": 2.4, "hue": 0.12},
    "aura-rings": {"source": 1, "level": 0.5, "colorMode": 3, "amount": 2.0, "glow": 1.5},
    "aurora-mosh": {"source": 1, "level": 0.5, "overTheTop": 0.6},
    "neon-rim": {"amount": 3.0, "colorMode": 3, "dim": 0.85, "lineWidth": 4.0, "glow": 3.0},
    "trails": {"zoom": 0.4, "turn": 0.3, "hueDrift": 0.4},
    "feedback": {"uMix": 0.9, "uZoom": 0.6, "uRotate": 0.3},
    "tracking-hud": {"uThresh": 0.05, "uObjects": 1.0, "uDarken": 0.6},
    "rutt-etra": {"uColorMode": 2.0, "uLines": 45.0, "uThickness": 3.0, "uDisplace": 2.0, "uGlow": 0.8},
    "composite-video-glitch": {"uChaos": 2.0},
    "pixelate": {"size": 28.0, "shape": 1},
    "rgb-split": {"dist": 34.0},
    "transform": {"zoom": 0.55, "angle": 0.07, "edge": 1},
    "hue-rotate": {"uHue": 0.4},
    "rgb-gain": {"uRed": 1.7, "uBlue": 0.45},
    "vignette": {"size": 0.45},
    "strobe": {"mode": 2, "duty": 0.5},
    "frame-diff": {"uMode": 1.0, "uColor": 1.0, "uUnder": 0.35},
    "posterize": {"levels": 3.0},
    # generators whose picture depends on the moment: a moment where they have grown
    "circuit-lightning": {"strikeEvery": 10.0},
    "circuit-strike": {"strikeEvery": 0.7, "strokes": 10.0, "afterglow": 1.0},
    "line-machine": {"mode": 8, "count": 160.0, "palette": 1},
}

# the two kinds: (key, folder, picture folder, groups)
KINDS = [
    ("generators", ROOT / "isf-pack" / "generators", ROOT / "website" / "img" / "generators", GEN_GROUPS),
    ("effects", ROOT / "isf-pack" / "effects", ROOT / "website" / "img" / "effects", FX_GROUPS),
]


def load_pages():
    """scripts/pages.py: the site bar, the inline markdown and the page style, so all pages match."""
    sys.dont_write_bytecode = True   # no __pycache__ in scripts/
    spec = importlib.util.spec_from_file_location("pages", ROOT / "scripts" / "pages.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def header(path: Path) -> dict:
    s = path.read_text(encoding="utf-8")
    a, b = s.index("/*"), s.index("*/")
    return json.loads(s[a + 2:b])


def saved_look(p: Path) -> bool:
    """a "save as" copy: numbered (name 2.fs) or any file whose header says where it came from"""
    if re.search(r" \d+\.fs$", p.name):
        return True
    try:
        return bool(header(p).get("VIDEOPING", {}).get("from"))
    except (ValueError, json.JSONDecodeError):
        return False


def shaders(folder: Path):
    files = sorted(p for p in folder.glob("*.fs") if not saved_look(p))
    return {p.stem: p for p in files}


def render_thumbs(names):
    from PIL import Image
    todo = []   # (name, file, picture folder)
    for _, folder, thumbs, _ in KINDS:
        for n, p in shaders(folder).items():
            if not names or n in names:
                todo.append((n, p, thumbs))
    tmp = Path(tempfile.mkdtemp(prefix="vp-thumbs-"))
    try:
        # render-shaders.py drops the first shader of a batch: a cheap one goes first
        dummy = tmp / "0_first.fs"
        shutil.copy(ROOT / "isf-pack" / "generators" / "moire.fs", dummy)
        out = tmp / "out"
        cmd = [sys.executable, str(ROOT / "scripts" / "render-shaders.py"), str(out), str(dummy)]
        # showcase values go into a copy of the shader (same file name, so the picture keeps its name)
        files = []
        for n, p, _ in todo:
            if n in SHOWCASE:
                src = p.read_text(encoding="utf-8")
                a, b = src.index("/*"), src.index("*/")
                h = json.loads(src[a + 2:b])
                for i in h.get("INPUTS", []):
                    if i.get("NAME") in SHOWCASE[n]:
                        i["DEFAULT"] = SHOWCASE[n][i["NAME"]]
                (tmp / "show").mkdir(exist_ok=True)
                p = tmp / "show" / p.name
                p.write_text(src[:a + 2] + json.dumps(h, indent=1) + src[b:], encoding="utf-8")
            files.append(str(p))
        cmd += files
        cmd += ["--width", "960", "--wait", "1.0"]
        subprocess.run(cmd, check=True)
        for n, _, thumbs in todo:
            src = out / f"{n}-2.png"
            if not src.exists():
                print(f"no render for {n}")
                continue
            thumbs.mkdir(parents=True, exist_ok=True)
            im = Image.open(src).convert("RGB")
            im = im.resize((TW, round(im.height * TW / im.width)), Image.LANCZOS)
            if im.height != TH:   # a screen that is not 16:9: crop the middle
                t = max((im.height - TH) // 2, 0)
                im = im.crop((0, t, TW, t + TH))
            im.save(thumbs / f"{n}.jpg", quality=82, optimize=True, progressive=True)
            print(f"picture {thumbs.name}/{n}")
    finally:
        shutil.rmtree(tmp, ignore_errors=True)


def doc_html(lines, inline):
    """the DOC lines (markdown: paragraphs, "- " lists, "## " headings) -> html"""
    out, items = [], []

    def flush():
        if items:
            out.append("<ul>" + "".join(f"<li>{inline(i)}</li>" for i in items) + "</ul>")
            items.clear()
    for l in lines:
        s = l.strip()
        if s.startswith("- "):
            items.append(s[2:])
            continue
        flush()
        if not s:
            continue
        if s.startswith("#"):
            out.append(f"<h4>{inline(s.lstrip('#').strip())}</h4>")
        else:
            out.append(f"<p>{inline(s)}</p>")
    flush()
    return "".join(out)


BARS = {"light": 1, "medium": 2, "heavy": 3}


def card(stem, name, h, inline, kind, thumbs):
    e = html.escape
    inputs = [i for i in h.get("INPUTS", []) if i.get("TYPE") not in ("image", "audio", "audioFFT")]
    names = {i.get("NAME", "") for i in inputs}
    fp = h.get("FOOTPRINT", "")
    passes = len(h.get("PASSES", [])) or 1
    tags = []
    if "pulseSpeed" in names:
        tags.append(("beat", "has a Pulse speed: animate it with the bpm"))
    if any("0 = transparent" in i.get("LABEL", "") for i in inputs):
        tags.append(("transparent bg", "a Background (or Paper) slider: 0 = transparent, for mix type A") if kind == "generators"
                    else ("transparency", "can make parts transparent (a slider with 0 = transparent), for mix type A"))
    if passes > 1:
        tags.append((f"{passes} passes", "renders in several passes"))
    if any(i.get("TYPE") == "event" for i in inputs):
        tags.append(("pad", "has a button input to map to a pad"))
    bars = "".join(f'<i{" class=\"on\"" if k < BARS.get(fp, 0) else ""}></i>' for k in range(3))
    thumb = f"img/{kind}/{stem}.jpg"
    has_thumb = (thumbs / f"{stem}.jpg").exists()
    img = (f'<img src="{thumb}" width="{TW}" height="{TH}" loading="lazy" alt="{e(name)}">' if has_thumb
           else '<div class="nothumb">no picture yet</div>')
    shown = ""
    if stem in SHOWCASE:
        labels = {i.get("NAME"): i for i in inputs}
        parts = []
        for k, v in SHOWCASE[stem].items():
            i = labels.get(k, {})
            if "LABELS" in i and isinstance(v, int) and v < len(i["LABELS"]):
                v = i["LABELS"][v]
            elif isinstance(v, float):
                v = f"{v:g}"
            parts.append(f"{i.get('LABEL', k)} {v}")
        shown = f'<div class="shown">picture with: {e(", ".join(parts))}</div>'
    params = "".join(
        f"<li><b>{e(i.get('LABEL', i.get('NAME', '')))}</b> {e(i.get('DESCRIPTION', ''))}</li>" for i in inputs)
    search = " ".join([name, stem, h.get("DESCRIPTION", ""), " ".join(h.get("CATEGORIES", [])), fp]).lower()
    return f"""<article class="g" id="{kind[0]}-{e(stem)}" data-s="{e(search)}">
  {img}{shown}
  <div class="b">
    <h3><a href="#{kind[0]}-{e(stem)}">{e(name)}</a></h3>
    <div class="m"><span class="fp" title="footprint {e(fp)}: GPU time on a laptop GPU at 1080p">{bars}{e(fp)}</span>
      <span>{len(inputs)} parameters</span>{''.join(f'<span title="{e(t)}">{e(x)}</span>' for x, t in tags)}</div>
    <p class="d" title="{e(h.get("DESCRIPTION", ""))}">{e(h.get("DESCRIPTION", ""))}</p>
    <details><summary>more</summary>{doc_html(h.get("DOC", []), inline)}
      <h4>Parameters</h4><ul class="pl">{params}</ul>
      <p class="file"><code>isf-pack/{kind}/{e(stem)}.fs</code></p></details>
    <a class="dl" href="{RAW}/isf-pack/{kind}/{e(stem)}.fs" download="{e(stem)}.fs">download .fs</a>
  </div>
</article>"""


STYLE_EXTRA = """
main { max-width:1240px; }
.intro { color:var(--muted); max-width:860px; }
.tools { display:flex; flex-wrap:wrap; gap:10px 16px; align-items:center; margin:16px 0 6px; font-size:14px; color:var(--muted); }
.tools input[type=search] { background:var(--card); color:var(--text); border:1px solid var(--line); border-radius:6px; padding:6px 10px; font:inherit; min-width:220px; }
.tools label { cursor:pointer; }
h2.kind { font-size:28px; margin:40px 0 4px; }
h2.kind span { color:var(--muted); font-weight:400; font-size:18px; margin-left:6px; }
h3.grp { font-size:19px; margin:26px 0 10px; }
h3.grp span { color:var(--muted); font-weight:400; font-size:14px; }
.grid { display:grid; grid-template-columns:repeat(auto-fill, minmax(225px, 1fr)); gap:12px; }
article.g { background:var(--card); border:1px solid var(--line); border-radius:8px; overflow:hidden; display:flex; flex-direction:column; scroll-margin-top:12px; }
article.g:target { border-color:var(--accent); }
article.g img, .nothumb { display:block; width:100%; height:auto; aspect-ratio:16/9; background:#000; object-fit:cover; }
.shown { font-size:11px; color:var(--muted); padding:3px 10px 0; }
.nothumb { display:flex; align-items:center; justify-content:center; color:var(--muted); font-size:13px; }
article.g .b { padding:7px 10px 8px; font-size:13px; line-height:1.4; }
article.g h3 { font-size:15px; margin:0 0 3px; }
article.g h3 a, article.g h3 a:visited { color:var(--text); text-decoration:none; }
article.g p { margin:5px 0; color:#cfccd5; }
p.d { display:-webkit-box; -webkit-line-clamp:3; line-clamp:3; -webkit-box-orient:vertical; overflow:hidden; }
article.g.open p.d { -webkit-line-clamp:unset; line-clamp:unset; }
.m { display:flex; flex-wrap:wrap; gap:2px 9px; font-size:11.5px; color:var(--muted); }
.m span { white-space:nowrap; }
.fp i { display:inline-block; width:4px; height:10px; margin-right:2px; background:#3a3a42; vertical-align:-1px; }
.fp i.on { background:#a8a5b0; }
.fp i:last-of-type { margin-right:5px; }
details { margin-top:4px; }
summary { cursor:pointer; color:var(--accent2); font-size:13px; }
details h4 { font-size:13px; margin:10px 0 2px; color:var(--muted); text-transform:uppercase; letter-spacing:.6px; }
details ul { margin:4px 0; padding-left:18px; }
details li { margin:2px 0; }
ul.pl { list-style:none; padding-left:0; }
ul.pl b { color:var(--text); font-weight:600; }
.file { font-size:12px; }
article.g.hide { display:none; }
.empty { color:var(--muted); display:none; }
.dlbox { background:var(--card); border:1px solid var(--line); border-left:3px solid var(--accent); border-radius:8px; padding:10px 14px; margin:14px 0 4px; font-size:14px; max-width:860px; }
.dlbox b { margin-right:6px; }
a.dl { display:inline-block; margin-top:4px; font-size:12px; color:var(--muted); }
a.dl:hover { color:var(--accent2); }
"""

SCRIPT = """<script>
(function () {
  var q = document.getElementById('q'), boxes = document.querySelectorAll('.tools input[type=checkbox]');
  function apply() {
    var t = q.value.trim().toLowerCase(), fps = [];
    boxes.forEach(function (b) { if (b.checked) fps.push(b.value); });
    document.querySelectorAll('section.grp').forEach(function (sec) {
      var n = 0;
      sec.querySelectorAll('article.g').forEach(function (a) {
        var s = a.getAttribute('data-s'), fp = a.querySelector('.fp').textContent.trim();
        var ok = (!t || s.indexOf(t) >= 0) && fps.indexOf(fp) >= 0;
        a.classList.toggle('hide', !ok); if (ok) n++;
      });
      sec.style.display = n ? '' : 'none';
    });
  }
  document.querySelectorAll('article.g details').forEach(function (d) {
    d.addEventListener('toggle', function () { d.closest('article').classList.toggle('open', d.open); });
  });
  q.addEventListener('input', apply);
  boxes.forEach(function (b) { b.addEventListener('change', apply); });
})();
</script>"""


def build():
    pages = load_pages()
    inline = pages.inline
    m = re.search(r"<style>\n(.*?)</style>", pages.PAGE, re.S)
    style = m.group(1).replace("{{", "{").replace("}}", "}") + STYLE_EXTRA
    nav = "".join(f'<a href="{h}"{" aria-current=\"page\"" if key == "shaders" else ""}>{t}</a>' for h, t, key in pages.NAV)
    body, counts, missing = [], {}, []
    for kind, folder, thumbs, kgroups in KINDS:
        files = shaders(folder)
        listed = {s for _, _, items in kgroups for s, _ in items}
        groups = [(t, sub, [(s, n) for s, n in items if s in files]) for t, sub, items in kgroups]
        new = [(s, s.replace("-", " ").capitalize()) for s in files if s not in listed]
        if new:
            groups.append(("New", "not sorted in yet", new))
        counts[kind] = sum(len(items) for _, _, items in groups)
        missing += [f"{kind}/{s}" for s in files if not (thumbs / f"{s}.jpg").exists()]
        body.append(f'<h2 class="kind" id="{kind}">{kind.capitalize()} <span>{counts[kind]}</span></h2>')
        if kind == "effects":
            body.append('<p class="intro">Each on the same test picture (a character before a green screen, a sky, '
                        'a checker floor, bouncing balls, color bars), with its default settings; an effect that looks '
                        'natural at its defaults is shown with stronger values, named under its picture. The motion '
                        'effects show most on clips and cameras with a still background.</p>')
        for t, sub, items in groups:
            if not items:
                continue
            cards = "\n".join(card(s, n, header(files[s]), inline, kind, thumbs) for s, n in items)
            sid = kind[0] + "-" + re.sub(r"[^a-z0-9]+", "-", t.lower()).strip("-")
            body.append(f'<section class="grp" id="{sid}"><h3 class="grp">{html.escape(t)}'
                        f'{" <span>· " + html.escape(sub) + "</span>" if sub else ""}</h3>\n<div class="grid">\n{cards}\n</div></section>')
    count = counts["generators"]
    page = f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>videoping: generators &amp; effects</title>
<meta name="description" content="The shaders of videoping's pack: {counts['generators']} generators and {counts['effects']} effects, each with a picture, footprint, parameters and documentation; plain ISF files, free to download for any ISF host.">
<link rel="icon" href="logo/videoping-v2-icon.svg">
<!-- generated from the shader headers in isf-pack/ by scripts/shader-pages.py: do not edit, run the script -->
<style>
{style}</style>
</head>
<body>
<div class="stripes"><i></i><i></i><i></i></div>
<header class="site"><div class="in">
  {nav}
</div></header>
<main>
<h1>Generators &amp; effects</h1>
<p class="intro">The shaders that come with videoping: <a href="#generators">{counts['generators']} generators</a>
(<code>isf-pack/generators/</code>), each as it looks with its default settings, and
<a href="#effects">{counts['effects']} effects</a> (<code>isf-pack/effects/</code>), each on a test picture; how to use
them: <a href="manual.html#pack">the manual</a>. The footprint is the
GPU time on a laptop GPU (Intel Iris Xe) at 1080p: light under 15 %, medium under 40 %, heavy above (of a 60 fps
frame). <i>beat</i>: a Pulse speed to put on the bpm; <i>transparent bg</i>: a Background slider for mix type A.
Everything here comes from the shaders' own headers (<a href="isf-extensions.html">ISF extensions</a>); in
videoping the same text is behind the <b>?</b>.</p>
<div class="dlbox"><b>Download</b> They are plain ISF 2 shaders: they also run in other ISF hosts (VDMX, Magic,
the <a href="https://editor.isf.video">ISF editor</a>, …), no videoping needed.
<a href="{REPO}/tree/main/isf-pack">the whole pack on GitHub</a> ·
<a href="{REPO}/archive/refs/heads/main.zip">the repository as zip</a> (the pack is in <code>isf-pack/</code>) ·
one shader: <i>download .fs</i> on its card. License:
<a href="{REPO}/blob/main/LICENSE-shaders.md">CC BY-NC-SA 4.0</a> (free to use and change with credit, not for sale).</div>
<div class="tools"><input id="q" type="search" placeholder="search: name, tag, word …" aria-label="search">
  <span>footprint:</span>
  <label><input type="checkbox" value="light" checked> light</label>
  <label><input type="checkbox" value="medium" checked> medium</label>
  <label><input type="checkbox" value="heavy" checked> heavy</label></div>
{chr(10).join(body)}
</main>
{SCRIPT}
</body>
</html>
"""
    PAGE.write_text(page, encoding="utf-8")
    shown = PAGE.relative_to(ROOT) if PAGE.is_relative_to(ROOT) else PAGE
    print(f"wrote {shown} ({counts['generators']} generators, {counts['effects']} effects)"
          + (f"; no picture: {', '.join(missing)}" if missing else ""))


def main():
    args = sys.argv[1:]
    if args and args[0] == "--thumbs":
        render_thumbs(args[1:])
    build()


if __name__ == "__main__":
    sys.exit(main())
