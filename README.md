<img src="website/logo/videoping-v2-logo.png" alt="videoping" width="420">

**Live VJ software for Linux, built on ISF shaders, with an AI in the booth.**

Website, manual and install guide: **[videoping.net](https://videoping.net)**

> **Early alpha.** videoping is completely vibecoded with Claude (Claude Code): about
> 18,000 lines of Rust, none of them typed by hand. Expect rough edges, few tested
> machines and formats that may still change.

![videoping](website/img/overview.png)

## why

I love Resolume and VDMX and played hundreds of gigs with them. But I love Linux too, and
waited a decade for a Linux release of either. It never came. Now, with AI, I can build the tool
I always wanted myself: videoping.

Most VJ setups are a stack of separate tools: a player, a mapper, a shader editor, a browser
full of footage tabs, a MIDI bridge. videoping is one program, built for playing live.

## features

- **made for your hands**: any MIDI controller (pads, faders, knobs, endless encoders): press
  learn, touch a control, done; LEDs and rings show the real state, knobs can follow the effect
  you open, one profile per device; example profiles for a pad grid and an encoder box built in
- **every effect is an ISF shader**: generators and effects are plain [ISF](https://isf.video)
  files (GLSL with a JSON header); videoping builds the controls from the header and reloads on save
- **ISF, a step further**: shaders carry their own documentation, footprint, favorite parameters and
  saved looks inside the header; other ISF programs still run them. The keys are an open proposal:
  [isf-extensions.md](isf-extensions.md) (also on the web:
  [videoping.net/isf-extensions.html](https://videoping.net/isf-extensions.html))
- **shader pack**: 40 generators in `isf-pack/generators/` ([all with a picture](https://videoping.net/generators-and-effects.html), also as plain ISF files without videoping: neon mandala, clockwork, glyph morph, block mosh, block mosh XL, particle swarm, parallel lines, line machine, circuit lightning, circuit strike, new year's fireworks, xmas tree, xmas ugly sweater, bauhaus grid, truchet flow, highway tunnel, fractal machine, iso cubes, iso city, contour map, synthwave, CRT TV, sliced object, ferro goo, graffiti shapes, graffiti flow, orbits, orbit sketch,
  dot matrix, melting blobs, endless corridor, halftone sphere ...), the 3D ones switchable to
  wireframe, outline, dots or x-ray; 46 effects in `isf-pack/effects/` (basic picture, basic color, basic time, neon rim, aura rings, light contours, aurora mosh, digital breakdown, color adjust, blur, edges, light curtain, copy machine,
  kaleido, pixelate, trails, strobe, halftone chaos, Rutt-Etra, optical feedback, motion history,
  tracking HUD, YOLO detect ...)
- **plays** mp4 clips (GStreamer, hardware decoding), ISF generators, NDI sources, cameras and
  HDMI capture devices, windows of other programs (window capture) and [videopong.net](https://www.videopong.net) clips
- **prepare, then go live**: tune every clip, generator and effect in a prepare lane before it
  reaches the output; the live mix always gets the GPU first
- **shader editor** with live preview, error lines mapped back to the file, and an AI that writes
  and fixes shaders
- **ai tab**: tell it "fade layer 2 out slowly"; it acts, looks at the output and lists every change
  with undo (Anthropic or any OpenAI-compatible API with your own key, or your Claude Code with its MCP
  servers); also an MCP server
- **projection mapping**: slices with perspective-correct corner pin, soft masks, a test grid and
  presets per venue
- **videopong.net built in**: search 27,000+ Creative Commons clips from the finder, preview, drag
  onto a slot; downloads stay on your disk (for now the public 480×360 preview mp4, not the
  original file)
- **output**: fullscreen on any screen, NDI out, hardware-encoded recording (NVENC / VA-API)
- no sound, by design: clips play silent; an audio input only listens: auto bpm from the music

| | |
|---|---|
| ![prepare](website/img/prepare.png) | ![shader editor](website/img/editor.png) |
| ![mapping](website/img/mapping.png) | ![videopong.net](website/img/videopong.png) |

## install

**Packages:** each release has a `.deb` (Ubuntu / Debian / Pop!_OS 22.04 or newer) and a `tar.gz`
on [GitHub Releases](https://github.com/toastbrotch/videoping/releases):

```sh
sudo apt install ./videoping_*_amd64.deb
```

**Without installing:** [videoping live](https://github.com/ratte/videoping-live) is a bootable USB image (Debian 13) that
starts videoping full screen: write it to a stick, boot, play. It brings the drivers, audio and
MIDI setup, the NVIDIA driver as a boot option, and leaves the machine's disk untouched.

**From source:**

```sh
git clone https://github.com/toastbrotch/videoping.git && cd videoping
cargo build --release
./target/release/videoping
```

Requirements (OpenGL 3.3, GStreamer 1.20+, optional NDI 6 runtime), the launcher entry and
running on NVIDIA in hybrid laptops: see [install.md](install.md) (also on the web:
[videoping.net/install.html](https://videoping.net/install.html)).

## documentation

- [videoping.net](https://videoping.net): the website
- [videoping.net/manual.html](https://videoping.net/manual.html): the end-user manual (source: `website/manual.html`)
- [install.md](install.md): installation
- [isf-extensions.md](isf-extensions.md): videoping's ISF extensions (documentation, favorites and saved looks in the shader header)
- [dev.md](dev.md): building, modules, self-tests
- [features.md](features.md): the spec, with every design decision
- [CHANGELOG.md](CHANGELOG.md): what changed in each release
- [ideas.md](ideas.md): ideas that are not built yet
- [AGENTS.md](AGENTS.md): notes for coding agents

## community

From the maker of [videopong.net](https://www.videopong.net), the non-profit share-and-remix
platform for VJs, and [linux4vjs.net](https://linux4vjs.net).

## license

- the program: [GPL 3.0 or later](LICENSE)
- the shaders that come with videoping: [CC BY-NC-SA 4.0](LICENSE-shaders.md)
- the name "videoping" and the logo are not covered by either license
