videoping — development
=======================

`features.md` is the spec. Every design decision goes there first.

# setup

## rust

```sh
curl --proto '=https' --tlsv1.2 -sSf https://sh.rustup.rs | sh   # if not installed
rustup update stable                                              # needs Rust >= 1.92 (edition 2024)
```

## system packages (Ubuntu / Debian / Pop!_OS)

Runtime packages from `install.md`, plus:

```sh
sudo apt install build-essential pkg-config \
  libgstreamer1.0-dev libgstreamer-plugins-base1.0-dev \
  libasound2-dev
```

`libasound2-dev` is for MIDI (ALSA, crate `midir`).

That is all: the windowing libs (wayland, x11, xkbcommon) and OpenGL are loaded at runtime,
and NDI is loaded with `dlopen` (no NDI headers needed to build).

### without root (fallback)

If you can't install the `-dev` packages, extract them locally and point pkg-config there
(the runtime libs of the same version must be installed):

```sh
mkdir -p ~/gstdev && cd ~/gstdev
apt-get download libgstreamer1.0-dev libgstreamer-plugins-base1.0-dev
for f in *.deb; do dpkg-deb -x "$f" root; done
L=$PWD/root/usr/lib/x86_64-linux-gnu
for l in $L/*.so; do ln -sf /usr/lib/x86_64-linux-gnu/$(readlink $l) $l; done
sed -i "s#^libdir=.*#libdir=$L#; /^Requires.private/d" $L/pkgconfig/*.pc
export PKG_CONFIG_PATH=$L/pkgconfig:/usr/lib/x86_64-linux-gnu/pkgconfig   # keep the system path: alsa
```

# build, run, test

Only one videoping runs at a time (lock `$XDG_RUNTIME_DIR/videoping.lock`); the self-test is exempt
and does not touch the real MIDI controllers, so it can run beside a session (but a session window in
front of it slows it down on Wayland: hidden windows get almost no frames).

```sh
cargo run                 # debug build
cargo run --release       # use this for real playback performance
cargo test                # unit tests (state logic, isf parsing)
cargo clippy
cargo audit               # known vulnerabilities in the dependencies (cargo install cargo-audit)
```

Shaders: `scripts/render-shaders.py <outdir> <file.fs>... [--set P=value] [--base gen.fs] [--wait s] [--width px]
[--footprint]` loads shaders into a self-test videoping (via MCP): each into its own slot, put on a layer (so it
is really rendered; the self-test's click script cannot select another one), an effect on a generator (`--base`,
default melting blobs); `--set` sets the shader's (or effect's) parameter P; saves two frames of each as PNG and
prints compile errors. `--footprint` then measures each shader as the resource meter does
(`VIDEOPING_SELFTEST_FOOTPRINT`, effects on an ffmpeg test clip) and prints its step = the `FOOTPRINT` value. The
shader pack lives in `isf-pack/generators/` and `isf-pack/effects/` (committed, CC BY-NC-SA).

`scripts/mcp-test.sh` also checks that browsers are kept out of the MCP server (look-alike Origin
/ Host, `Origin: null`, `text/plain` -> 403 / 415) and that files outside the finder are refused.

Useful env vars:

| var | effect |
|---|---|
| `NDI_RUNTIME_DIR_V6` | folder with `libndi.so.6` |
| `GST_DEBUG=3` | GStreamer warnings (codec / decoding problems) |
| `VIDEOPING_SELFTEST=<dir>` | self-test: builds a session (the hex-pulse generator from the pack over a clip with color-adjust), writes `out_WxH.rgba` (output, rows bottom-up) and `ui_WxH.rgba` (screenshot) into `<dir>`, also simulates mouse input (drags the "[" limiter, clicks "Lk" of mixer layer L2, clicks an empty prepare slot, opens "new" and clicks "clear everything", blackout + click on the brightness slider, then L3 in the prepare detail twice: onto L3, off L3) and prints `selftest drag: …` / `selftest click: …` / `selftest empty slot click: …` / `selftest new: …` / `selftest fade in: …` / `selftest layer button: …`, quits after ~7 s. Never touches the autosave or the stored ui layout. |
| `VIDEOPING_SELFTEST_CLIP=<mp4>` | clip for the self-test (default `<dir>/testclip.mp4`) |
| `VIDEOPING_PACK=<dir>` | where the shader pack is (default: `<exe>/../share/videoping/isf-pack`, the repository when run from `target/`, `./isf-pack`); a new session puts it into the finder |
| `VIDEOPING_SELFTEST_EFFECT=<fs>` | first (open) clip effect of the self-test (default `isf-pack/effects/color-adjust.fs`) |
| `VIDEOPING_SELFTEST_FAV=1` | the clip effect is a copy of pixelate in the self-test folder; real clicks on its stars: star "Shape" (prints the header's favorites, that the others folded away, 0 hot reloads after 3 s), make the file read-only and unstar (header unchanged, the config in the self-test folder has `[]`), then a real code change (1 hot reload); quits after ~12 s with `VIDEOPING_SELFTEST_STAY=12` |
| `VIDEOPING_SELFTEST_RESET=1` | change the first parameter of the first clip effect, right click its row, print value before / after (expected: default) |
| `VIDEOPING_SELFTEST_NOMETERS=1` | self-test with the resource meters off (overhead comparison: `time` both runs); with meters on, the self-test prints the meter of each instance |
| `VIDEOPING_SELFTEST_REC=<seconds>` | record from 1.5 s to the given time (default 4) into the self-test folder (without it the recording folder is the default and nothing is recorded); the self-test stays open until then; check the file with `cargo run --release --example transport_test -- <file>` |
| `VIDEOPING_SELFTEST_REC_OFF=1` | same timing without recording (CPU comparison) |
| `VIDEOPING_SELFTEST_HAP=1` | REC and bake write HAP (config tab → recording → format): with `_REC` a HAP .mov, with `_BAKE` a HAP Alpha .mov; check with `ffprobe` / `ffmpeg -i <file> -pix_fmt rgba x.png` (alpha) and the transport test |
| `VIDEOPING_SELFTEST_PREPARE=<generator.fs>` | put that generator into slot 3 and select it (not live): prepare priority test, prints its renders per second |
| `VIDEOPING_SELFTEST_NOPRIORITY=1` | old behaviour for comparison: prepare work every frame |
| `VIDEOPING_SELFTEST_L1MIX=a\|lk\|ilk\|ad` | mix-type of layer 1 (the generator over the clip; default lk), check the result in `out_*.rgba` |
| `VIDEOPING_SELFTEST_L1=clip` | clip in layer 1 over the generator (several brightness levels, for key checks) |
| `VIDEOPING_SELFTEST_L1AMOUNT=<0..100>` | mix of layer 1 in % (luma fade check with `_L1MIX=lk\|ilk`) |
| `VIDEOPING_SELFTEST_MIDI=1` | a virtual MIDI device "vp-selftest pads" (ALSA, Bhoreal profile; named so that no other running videoping picks it up) presses pads (select L3, load the copy of the generator, blackout, effect off), the LED feedback is checked, then cc 20 is learned onto /master/freeze and used, the orientation is calibrated, and a virtual "vp-selftest twister" turns and pushes encoder 1 (/fav/1: the clip's color-adjust brightness, starred in memory only); the mouse script is off |
| `VIDEOPING_SELFTEST_SCRIPT=<file.json>` | a scripted mouse (`src/script.rs`, the steps are explained at its top): moves a drawn pointer, clicks, drags and types, finds widgets by their label (egui's AccessKit tree; `"dump"` writes all of them), records the window into an mp4 (ffmpeg, `"record"` … `"stop"`, `"pause"` / `"resume"`), takes cropped stills (`"shot"`). The ordinary mouse test is off, REC and bake write into the self-test folder. Writes `script.log` (each step with where it went); a target not found in 10 s ends it with `selftest script FAIL` and `script-fail-nodes.txt`; prints the stalls of the ui while recording. Used by `scripts/screenshots.py` for the manual's movies |
| `VIDEOPING_SELFTEST_MIDIAI=1` | with `VIDEOPING_SELFTEST_AI=<url>` of `scripts/ai-mock-midi.py <port> <log>`: a virtual "vp-selftest ctrl" without a profile; at 9 s the midi tab's ai gets a message, the mock asks for three corner pads (`listen`), tests an LED, writes 4 bindings and asks for a check press on the pad bound to blackout; the virtual device presses whatever is asked. Prints the bindings, that blackout stayed off (listening fires nothing), the LED test and the chat (needs `_STAY=30`) |
| `VIDEOPING_SELFTEST_TAB=midi` | start in the midi mapping tab (screenshot of the tab; with `_MIDI` the virtual device is selected); also `shader`, `ai`, `mapping`, `config` (the settings, screenshot config.png) |
| `VIDEOPING_SELFTEST_MCP=<port>` | MCP server on that port (otherwise off in the self-test); `_MCP_RO=1`: read only |
| `VIDEOPING_SELFTEST_STAY=<seconds>` | keep the self-test open that long (for calls from outside, e.g. `scripts/mcp-test.sh <port> <outdir>`) |
| `VIDEOPING_SELFTEST_CONTROL=1` | at 2 s: drive the session through the control registry (6 sets incl. a layer alias and an invalid address), print the result and the reported changes |
| `VIDEOPING_SELFTEST_LAYERMIX=1` | layer 1's mix bounces in 0.2..0.8: prints the range its value moved through in 2 s, then that `/layer/1/mix` sets the value while the animation goes on |
| `VIDEOPING_SELFTEST_FOLD=1` | the clip's effects unfolded, the detail column scrolled to the bottom, effect 1 folded: prints the scroll position per frame (it must settle at once; with `VIDEOPING_SELFTEST_EFFECT` a long effect) |
| `VIDEOPING_SELFTEST_UNDO=1` | with `_MAP=1`: a parameter change, undo, redo; an effect removed, undo; a mapping slice moved, undo in the mapping tab; prints the values and that the clip kept playing (the midi self-test checks undo in the midi mapping tab) |
| `VIDEOPING_SELFTEST_SESSION=<json>` | that session instead of the built-in test session, without the mouse script (screenshots) |
| `VIDEOPING_SELFTEST_SHOT_AT=<seconds>` | take the screenshot later than at 4.5 s (e.g. until an NDI source shows); the self-test stays open 2 s longer |
| `VIDEOPING_SELFTEST_AI=<url>` | the ai tab talks to a mock Anthropic server at that url (key "selftest"); at 2 s it sends a message, at 5.5 s it prints the brightness and the chat. The mock (`scripts/ai-mock-live.py <port> <log>`) answers with `set /master/brightness 0.5` + `frame`, then a text (see features.md "ai tab") |
| `VIDEOPING_SELFTEST_FINDER=<search>` | two favorites (color-adjust, trails) and that search typed into the finder (screenshot of the accordion / search; empty = favorites only) |
| `VIDEOPING_SELFTEST_QUIT=1` | the quit question is active in the self-test: at 2 s the window's close is requested, at 3 s it must still run with the question open; then it quits (mouse script off) |
| `VIDEOPING_SELFTEST_LONGNAME=1` | the clip in slot 9 gets a very long name (screenshot: cut with "…" before the ×) |
| `VIDEOPING_SELFTEST_VP=<query>` | needs the internet: the finder's videopong category searches the query; at 3.5 s results and thumbnails are printed and the first clip is downloaded into slot 3 (into the self-test folder); the mouse script is off. Use `VIDEOPING_SELFTEST_STAY=22` (videopong.net can be slow) |
| `VIDEOPING_SELFTEST_MAP=1\|grid` | a mapping preset "selftest stage" (two slices, one corner-pinned, a soft mask) in the self-test folder, mapping on (grid: test grid); at 3 s pixels of the mapped output are checked (outside black, slices lit, mask black). With `VIDEOPING_SELFTEST_TAB=mapping`: the screenshot, and from 2 s a simulated press 12 px beside a corner of slice 2 in the output view, → → →, Shift+↓ (expected: grabbed, moved 3, 10 px) |
| `VIDEOPING_SELFTEST_AI_PROMPT=<text>` | with `_EDIT` (and `_TAB=shader`, a long `_STAY`, no `_AI`): the editor's ai **for real** (key from `ANTHROPIC_API_KEY`, costs API usage): sends the prompt at 1.5 s, waits for the whole turn, prints time, effort, rounds, tokens and whether it compiles, writes the editor text to `<dir>/ai-result.fs`, quits; `VIDEOPING_SELFTEST_AI_EFFORT=low|medium|high` overrides the effort |
| `VIDEOPING_SELFTEST_EDIT=<.fs>` | open it in the shader editor (with `VIDEOPING_SELFTEST_TAB=shader` for the screenshot); at 1.5 s an error is typed in, at 2.5 s the mapped error line is printed (and that the file on disk is unchanged), then fixed. With `VIDEOPING_SELFTEST_AI=<url>` the editor's ai runs against a mock instead (`scripts/ai-mock-shader.py <port> <log>`: get_shader, a broken set_shader, a fixed one + look) |
| `VIDEOPING_SELFTEST_DOC=<effect .fs>` | that effect first on the clip (slot 9), its documentation window ("?") open (screenshot of the shader docs) |
| `VIDEOPING_SELFTEST_SHADERS=<folder>` | compile every `.fs` in that folder on the GPU, print ok (with the compile time) / FAIL per file, quit |
| `VIDEOPING_SELFTEST_FINDER_CAT=effects\|generators\|inputs` | that finder category open instead of clips (screenshot of the shaders with their footprint) |
| `VIDEOPING_SELFTEST_CAMERA=<device>` | that camera (e.g. /dev/video0) into slot 17 at 9 s; at 14 s the device list (modes, best mode) and its status (size @ fps or the error) are printed. Uses a real camera: its light goes on |
| `VIDEOPING_SELFTEST_AUDIO=1\|<device key>` | the audio input on (1 = the system default, else that device, e.g. `<sink>.monitor`); at 6 s the device list and the audio line of the MCP state (format, peak / RMS, CPU, blocks, dropped) are printed. For a known signal: `pactl load-module module-null-sink sink_name=vp_selftest`, a tone into it (`gst-launch-1.0 audiotestsrc volume=0.5 is-live=true ! pulsesink device=vp_selftest`), `=vp_selftest.monitor` (expected: -6 dB peak), then `pactl unload-module` |
| `VIDEOPING_SELFTEST_CLAUDE=scripts/claude-mock.py` | with `VIDEOPING_SELFTEST_MCP=<port>` and `_STAY=15`: the ai tab's provider Claude Code with a stand-in that speaks its protocol (nothing goes to Anthropic); a message at 9 s, the other program's tool it announces is skipped, videoping's `set` goes through the MCP server; at 13 s the chat, the brightness (expected 0.50) and the arguments `claude` got are printed |
| `VIDEOPING_SELFTEST_AUTOBPM=1` | with `_AUDIO=<device>` and `_STAY=24`: auto bpm on at 9 s; from 13 s every 2 s the bpm line and the beat clock against the heard beats (0 = on them), at 17 s the first dot pressed (bar position ~0). With the null sink: `audiotestsrc wave=ticks freq=80 tick-interval=468750000 volume=0.7 is-live=true` (128 bpm; expected 128.0 bpm, within ±0.02 beats) |
| `VIDEOPING_SELFTEST_BAKE=<generator.fs>` | at 9 s that generator with invert into slot 20, baked for 2 s into the self-test folder; prints how long it took, the dropped output frames and the slot the clip went into (needs `_STAY` >= 16; check the file with `gst-discoverer-1.0`) |
| `VIDEOPING_SELFTEST_FXMOVE=1` | real clicks on the effect arrows of the selected instance: ↓ of the first, ↑ of the second; prints the order after each |
| `VIDEOPING_SELFTEST_CONTRAST=high` | the ui with high contrast (screenshots; default normal) |
| `VIDEOPING_SELFTEST_GRID=<cols>x<rows>` | the prepare grid size for the self-test (default 4x8; the user's config is never read for it) |
| `VIDEOPING_SELFTEST_FOOTPRINT=<dir>[:<dir>]` | every `.fs` there for 3 s, as the resource meter sees it: a generator live in L1, an effect alone on the clip in L2; prints its GPU ms, % of a 60 fps frame and the meter's step (= its `FOOTPRINT`), then quits. Run on an integrated laptop GPU (the reference), with `VIDEOPING_SELFTEST_STAY` ≥ 2 + 3 × the number of shaders |
| `VIDEOPING_SELFTEST_SAVEAS=1` | the clip effect is a copy of pixelate in the self-test folder; it gets an animated size (20..60 bounce), shape 1 and an Add mix at 70 %; real click on "save as…", Enter; prints the copy's DEFAULTs and VIDEOPING data, that the effect uses the copy, and the copy added again (same animation and mix, compiles); use `VIDEOPING_SELFTEST_STAY=9`; `=hold` keeps the dialog open until 6 s (in the screenshot) |
| `VIDEOPING_SELFTEST_FPS=25` | self-test with this output frame rate; prints the measured video and ui fps (from second 2 on) |
| `VIDEOPING_SELFTEST_FX=1` | instead of the default input script: drags the first clip effect by its "≡" handle onto the output effects and prints the effect counts before / after |
| `VIDEOPING_SELFTEST_NDI=1` | self-test also sends NDI and receives its own output as NDI input (slot 17, selected) |

Self-test end to end:

```sh
d=/tmp/vp-selftest; mkdir -p $d
ffmpeg -f lavfi -i testsrc2=size=1280x720:rate=30 -t 8 -c:v libx264 -pix_fmt yuv420p $d/testclip.mp4
VIDEOPING_SELFTEST=$d cargo run
ffmpeg -f rawvideo -pix_fmt rgba -s 1920x1080 -i $d/out_1920x1080.rgba -vf vflip $d/out.png
```

Dev examples (no ui):

```sh
cargo run --example transport_test -- clip.mp4   # forward / backward / bounce / bpm against GStreamer
```

HAP test files (ffmpeg 6.1 encodes HAP, sizes multiples of 4): `ffmpeg -f lavfi -i testsrc2=size=1280x720:rate=30:duration=4
-c:v hap -format hap|hap_alpha|hap_q [-chunks 8] out.mov` (ffmpeg writes no HAP Q Alpha); the transport test above runs
on them too. Load one via MCP (`load_file`, then `frame` of its slot, over black) to compare with the source picture.
Every variant (HAP Q Alpha, alpha only, chunked, odd sizes) as small files: ffmpeg's test suite, https://fate-suite.ffmpeg.org/hap/.

DXV: `src/dxv.rs` must decode bit-exactly like ffmpeg's decoder. The check, every frame of every DXV .mov in a
folder (ffmpeg's test files from https://fate-suite.ffmpeg.org/dxv/ and longer clips):

```sh
VIDEOPING_DXV_FILES=<folder> VIDEOPING_FFMPEG_DIR=<folder with ffmpeg, ffprobe> \
  cargo test --release dxv_matches_ffmpeg -- --ignored --nocapture
```

It needs **ffmpeg 7.0 or newer** (6.1 decodes DXV wrongly, see features.md "DXV playback"; the test refuses
it). Without one at hand, a small one from the signed release source (a few minutes):
`./configure --disable-everything --disable-x86asm --disable-doc --disable-network --disable-autodetect
--enable-decoder=dxv --enable-demuxer=mov --enable-protocol=file,pipe --enable-encoder=rawvideo
--enable-muxer=rawvideo,data --enable-filter=scale,format,null,copy --enable-swscale --prefix=<dir> && make && make install`.
Then the GPU path: a session with the clip paused on L1, the self-test's `out_1920x1080.rgba` (bottom row first)
against ffmpeg's first frame over black; and `cargo run --release --example transport_test -- <clip>`.

```sh
cargo run --example ndi_test -- /path/to/ndi/lib  # sends 2 s of test frames as "videoping-test"
cargo run --example ndi_loop_test -- [ndi lib dir] # NDI loopback: send, discover, receive, check pixels
```

# release

A release is a git tag; GitHub builds the packages (`.github/workflows/release.yml`):

1. set `version` in `Cargo.toml` (shown in the top bar and by `videoping --version`) and write its section
   in `CHANGELOG.md` (it becomes the release notes), set the version on the website's download
   button (`website/index.html`: `data-version="…"` and the text; the release build stops if it
   does not match), commit
2. `git tag v0.0.1 && git push origin main v0.0.1` (the tag must match the version, or the build stops)
3. GitHub Actions (Ubuntu 22.04, so the binary runs on 22.04 and newer): `cargo test`, `cargo deb`,
   `scripts/release-tar.sh`, then **publishes** the release with the .deb, the tar.gz and `SHA256SUMS`
   (notes from CHANGELOG.md, plus how to install); a few minutes after the push it is the latest
   release, and the website's download button points to it
4. a mistake afterwards: edit the release on GitHub, or delete it (and the tag) and tag again

A test build without a release: Actions → release → Run workflow (the files land in the run's
artifacts). Locally: `cargo install cargo-deb`, then `cargo deb && scripts/release-tar.sh`
(files in `target/release-files/`). The package layout (`[package.metadata.deb]` in Cargo.toml):
`/usr/bin/videoping`, the pack in `/usr/share/videoping/isf-pack`, `packaging/videoping.desktop`,
the icons, the docs and licenses; the tar.gz is the same tree under `bin/` and `share/`.

# documentation

| file | for whom |
|---|---|
| `features.md` | the spec: every design decision, thresholds, measurements, open points |
| `ideas.md` | ideas that are not built yet; one that is picked up moves into features.md |
| `AGENTS.md` | notes for coding agents (rules, commands, shader conventions, traps); `CLAUDE.md` includes it |
| `website/manual.html` | end users: how to play with videoping; one self-contained HTML page (styles inline), screenshots in `website/img/`; open it in a browser |
| `isf-extensions.md` | videoping's ISF extensions (DESCRIPTION, FOOTPRINT, DOC, input DESCRIPTION, the VIDEOPING key): why, the keys, a proposal for other hosts; the source of `website/isf-extensions.html` (`python3 scripts/pages.py`) |
| `install.md` | installation only; the source of `website/install.html` (`python3 scripts/pages.py`) |
| `website/logo/` | the logo (v1 calm, v2 glitch = official): SVG, PNG sizes, editable `videoping-logo.vectorcraft` (VectorCraft) |
| `packaging/videoping.desktop` | launcher entry; icons and install commands in install.md |
| `dev.md` | this file |

Screenshots of the website and the manual (`website/img/*.png`, 15 pictures) and the manual's 4 movies
(`website/img/{play,effects,animate,bake}.mp4`, each with a `.jpg` poster) come from self-tests:

```sh
cargo build --release
scripts/screenshots.py            # [--recording <mp4>] [--query arrow] [--only overview,mixer,ai,play]
```

The pictures show four kinds of sources: the pack's melting blobs as a wireframe (layer 1, transparent
background), an NDI source (a second self-test videoping sends the pack's starfield warp with big mixed
geometric forms as "starfield"; layer 2, luma key), your last recording (the newest mp4 in `~/Videos/videoping`; layer 3) and the first
videopong.net clip of the search "arrow" (selected, with pixelate and rgb split). Needs the internet
and the NDI library. Every self-test runs in its own temporary folder, never with your session or
config; the finder shows only the two clips (a folder of links); the ai pictures use the mocks
`scripts/ai-mock-live.py` / `scripts/ai-mock-shader.py` / `scripts/ai-mock-midi.py` (no key, nothing billed). The midi and
mapping pictures use the built-in test session. The crops are made for a 3000x1818 window; on another
screen size the script stops and says so.

The movies and `docs.png` come from a scripted mouse (`VIDEOPING_SELFTEST_SCRIPT`, `src/script.rs`) in the
same session: `MOVIES` in the script holds what the mouse does in each (widgets by their label, crops in
points, the window is 2000 x 1212 points), recorded at 20 fps (the output too, so the fps counter shows no
warning), H.264 (crf 30), poster at a chosen second. Needs ffmpeg. A movie whose ui stalled while recording
is made once more. To write a new scene: try the steps with a `{"dump": "nodes.txt"}` step, read
`script.log` in the self-test folder (`/tmp/vp-shot-<name>-*`, with `stderr.txt`). Things we ran into:
egui's tooltips and the scroll bar of a column (on the right edge, when the pointer comes near) take the
hover from what is under them (grab a slider's "]" a little left of the end); "nearest" prefers the same
row; a widget without a label gets one with `response.widget_info(...)` (the slots: "slot 5", the finder
headers, sliders: role Slider).

# architecture

```
website/
  index.html   the sales page (static, opens from the repo; everything it shows is inside website/: img/, logo/, manual.html, install.html)
  install.html, isf-extensions.html generated from install.md / isf-extensions.md: after changing one run `python3 scripts/pages.py` (never edit them by hand)
src/
  main.rs      eframe setup (glow / OpenGL renderer)
  app.rs       the "live" tab: 5 columns, drag & drop, autosave, output window, self-test
  widgets.rs   range slider, transport row, timeline, mix controls, texture painting
  state.rs     Session = everything that is saved (serde); animation logic (AnimParam, Speed)
  render.rs    render engine: instances, effect chains, mixer, output effects, master, NDI readback
  gfx.rs       OpenGL helpers: Target (texture+fbo), Program, Quad, built-in shaders (blit/mix/master)
  isf.rs       ISF parser + GLSL wrapper (files on disk stay unchanged)
  video.rs     GStreamer playbin -> appsink RGBA; transport via rate seeks; HAP frames reach the appsink as they are
  hap.rs       HAP frames: sections, snappy, chunks -> DXT1 / DXT5 blocks, uploaded compressed (gfx.rs)
  ndi.rs       NDI: libndi.so loaded once at runtime; sender, finder (discovery), receiver (one thread each)
  camera.rs    cameras / capture devices (V4L2): GStreamer device monitor (list, hotplug), modes from the
               caps (auto: most pixels at >= 25 fps), v4l2src -> decodebin -> appsink RGBA; the renderer
               opens each device once and shares it, closes it 1 s after nothing shows it
  audio.rs     audio input (only listened to): GStreamer device monitor (inputs, outputs as "what it plays"),
               pulsesrc by node name -> audioconvert F32 -> appsink, 10 ms blocks handled in the streaming
               thread: level (peak / RMS), gain, channel, CPU of that thread (the performance meter); the beat
               detector (auto bpm): spectral flux, bass curve, autocorrelation for the tempo, a comb for the beats
  claude_code.rs  the ai tab's provider "Claude Code": runs `claude -p` with stream-json in / out, no own tools,
               videoping's MCP server added, permission questions over stdio (can_use_tool) answered by the chat
  capture.rs   window capture: the ScreenCast portal over D-Bus (gio: picker, restore token), then
               pipewiresrc -> appsink RGBA on its own thread (gstreamer1.0-pipewire); not self-tested:
               the desktop's picker needs a person (tested by hand on COSMIC)
  control.rs   control registry: addresses (/layer/2/mix, /slot/5/load, /slot/9/fx/1/param/2 ...)
               list / get / set / snapshot+changes; the base for MIDI, MCP (and OSC); unit tested
  mcp.rs       MCP server: streamable HTTP on 127.0.0.1 (tiny_http thread), JSON-RPC (initialize,
               tools/list, tools/call), tool definitions; tool calls go to the app through a channel
  mcp_tools.rs the MCP tools, answered by the app at the next frame (child module of app); also used by the ai tab
  midi_tab.rs  the tab "midi mapping" (devices, bindings table, addresses + learn, or the ai); child module of app
  midi_ai.rs   the midi tab's ai: its tools (listen, set_bindings, led_test …) and the [device] line; child module of app
  midi.rs      MIDI engine: profiles of bindings (MIDI message <-> control address), modes, LED
               feedback, port scan every 2 s; built-in Bhoreal profile; unit tested
  ai.rs        ai tab client: Anthropic Messages API / OpenAI-compatible chat completions (ureq, blocking,
               worker thread); tool list from mcp.rs, request / answer formats
  ai_tab.rs    the chats (ai tab, shader editor ai, midi tab ai): tool loop (calls run at a frame), undo, ask before changes
  videopong.rs videopong.net in the finder: API (search / random), thumbnails, downloads into ~/Videos/videopong
  mapping.rs   projection mapping: slices, masks, presets (config folder), corner-pin homography
  mapping_tab.rs the tab "mapping": preset bar, slice / mask list, input + output views with handles
  shader_editor.rs the tab "shader editor": work copy + live preview, error line mapping, highlighting, the ai tools
  shader_doc.rs a shader's documentation (its ISF header keys): summary, parameter descriptions, footprint, view text
  favorites.rs  favorite parameters: in the header (VIDEOPING.favorites, edited in place) or the config for read-only files; with_videoping (edit the VIDEOPING key in place)
  look.rs       "save as": the copy of a shader with the current values as DEFAULTs and the animations / mix under VIDEOPING (header edited in place, checked)
  meter.rs     resource meters (GPU timer queries, VRAM bookkeeping, process CPU / RAM)
  record.rs    REC: NV12 frames -> hardware H.264 -> crash-safe mp4; or HAP (hapwrite.rs)
  script.rs    self-test script (VIDEOPING_SELFTEST_SCRIPT): a scripted mouse finding widgets by label
               (AccessKit, read by an egui plugin), the drawn pointer, recording through ffmpeg; the manual's movies
  dxv.rs       DXV frames (Resolume, .mov DXD3 / DXDI): header, DXV3 back references, LZF -> DXT blocks for
               the HAP upload path (premultiplied DXT5); follows ffmpeg's dxv.c; tests against ffmpeg >= 7
  hapwrite.rs  HAP writing: DXT blocks made on the GPU (gfx.rs DXT_FS) -> snappy -> our own crash-safe .mov
```

The app side of the registry is `App::control_list / control_get / control_set / control_changes`
(tap and record need the app, so `control::set` returns them as an `Effect`).

Frame flow (all on the ui thread, inside `App::ui`, same GL context as egui):

```
for each active instance (live in a layer, selected, or still without thumbnail):
    source  : mp4 frame upload -> flip blit  |  isf generator (all PASSES)
    effects : isf effect -> mix(input, effect, mix-type/amount/rgb) -> next
    thumb   : blit into 256x144
mixer  : black <- L3 <- L2 <- L1   (mix shader)
output : output effects -> freeze buffer -> master (brightness / blackout) -> out
NDI    : flip blit -> glReadPixels into PBO (async, 1 frame late) -> sender thread
egui   : paints textures via register_native_glow_texture (bottom-up -> flipped uv)
```

## ISF support

- the `.fs` is wrapped for `#version 330`: uniforms are declared, `gl_FragColor` →
  `isf_FragColor`, `varying` → `in`, `texture2D` → `texture`, `IMG_*` macros use `textureSize`.
- inputs: float, long (VALUES/LABELS → dropdown), bool, event, color, point2D, image
  (`inputImage` = effect input, other images: black for now), audio (black).
- `PASSES` with `TARGET` (all targets persist between frames), optional `.vs` next to the `.fs`.
- extra uniforms: `uInstanceSeed` (per instance, saved), `TIME`, `TIMEDELTA`, `RENDERSIZE`,
  `PASSINDEX`, `FRAMEINDEX`, `DATE`.
- pass `WIDTH`/`HEIGHT` expressions and `FLOAT` targets are not supported yet (full size, 8 bit).
- shaders hot-reload when the file changes (checked every second); compile errors are printed
  to stderr and shown as ⚠ / red text in the ui.

## gotchas

- edition 2024: `gen` is a reserved keyword.
- `move` closures capture only the fields they use (since edition 2021). The NDI thread must
  hold the whole `Lib` (`let lib = lib;`), otherwise libndi is unloaded and crashes after ~1 s.
- GL textures are bottom-up; video frames and NDI are top-down → flip blits.
- egui API is 0.37 (`App::ui(&mut self, ui, frame)`, `egui::Panel`, `show(ui, ..)`).
- `unsafe` only where it cannot be avoided: OpenGL through glow (`gfx.rs`, `render.rs`, `meter.rs`,
  one call in `app.rs`) and the NDI C library (`ndi.rs`). Plain GL state calls stay uncommented; a
  block that hands over a pointer or a size gets a `// SAFETY:` comment saying why it is right.
  Data from outside is checked before it reaches such a block: a video / NDI frame whose numbers
  do not fit its data is skipped and logged once (`gfx::upload_fits`, `ndi::frame_size`, unit
  tests in both).

# status of the prototype (milestone 1)

done: live tab with 5 resizable columns, finder (mp4 / isf generator / isf effect, search, folders),
prepare 4x8 grid with pages, detail panel (preview, clip transport, generator params, effect stack),
3 mixer layers, bpm tapper, master (blackout / freeze / brightness), output effects, output
window (fullscreen), NDI output, NDI input (finder discovery, receive), autosave + save / load, duplicate, drag & drop.

not yet: midi (bhoreal, twister), videopong / online shaders, sets,
audio, api / mcp, other tabs.
