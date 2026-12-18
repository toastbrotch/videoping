# AGENTS.md: notes for coding agents

videoping is live VJ software for Linux, written in Rust (egui / eframe, OpenGL 3.3 via glow,
GStreamer, ALSA MIDI). Read this first, then the files it points to.

## Read before changing things

- `dev.md`: setup, build, tests and self-tests, architecture (modules), ISF support, gotchas, release.
- `features.md`: the spec. Every design decision, with the reasons and measurements. Check it before
  changing behavior; a change that contradicts it needs the maintainer's OK.
- `ideas.md`: ideas that are not built yet.
- `website/manual.html`: the end-user manual (HTML, written by hand).
- `isf-extensions.md`: how shaders document themselves in the ISF header.

## Commands

```sh
cargo build --release
cargo test                                   # unit tests (no GPU needed)
VIDEOPING_SELFTEST=/tmp/st target/release/videoping   # self-test in a real window, see dev.md
scripts/render-shaders.py <outdir> <shader.fs>... [--set P=v] [--base gen.fs] [--footprint]  # render, footprint
scripts/mcp-test.sh <port> <outdir>                    # MCP checks against a running self-test
python3 scripts/pages.py                               # install.md, isf-extensions.md -> website/*.html
scripts/screenshots.py                                 # all website / manual screenshots (website/img)
```

Release: set `version` in Cargo.toml, write its section in CHANGELOG.md (the release notes), tag
`v<version>`, push the tag; GitHub Actions builds the .deb and tar.gz into a draft release (dev.md,
"release").

## Rules

- **Docs with every change:** a design decision goes into `features.md`, a user-visible change into
  `website/manual.html` (and README / website when they mention it), a parked idea into `ideas.md`;
  when the ui looks different, renew the screenshots (`scripts/screenshots.py`).
- **Commit only when the maintainer asks.** Never commit `restart` or private shader folders; only
  `isf-pack/` holds shaders in the repository.
- **Never touch the user's data** in tests or self-tests: the autosave
  (`~/.local/share/videoping/`), the config and MIDI profiles (`~/.config/videoping/`), presets.
  The self-test keeps everything in its own folder.
- **Never print `~/.config/videoping/config.json`:** it holds API keys.
- Linux only (no Windows / macOS code paths). No sound playback (an audio input only listens: `audio.rs`). In the ui, colors are reserved for
  the layer color code (blue, green, orange); the plum accent marks selected / active things.
- Keep the user's existing ISF files unchanged; the shader pack is ours.

## Shader pack (`isf-pack/generators`, `isf-pack/effects`)

- ISF 2, compiled as GLSL 330. Every `TARGET` buffer is persistent, output size, **8 bits per
  channel** (FLOAT / WIDTH / HEIGHT are ignored); several passes may share a target.
- English labels; every input has LABEL, MIN, MAX, DEFAULT. The defaults look natural, the ranges
  reach far into the extreme. New inputs go at the end (renaming or reordering breaks saved settings
  and MIDI mappings).
- Straight (not premultiplied) alpha. Generators with a background have a
  "Background (0 = transparent)" slider (`bgAlpha`); dark backgrounds are pure black. An effect's alpha
  becomes the layer's alpha: effects that only change colors keep the input's alpha.
- `"CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0"`.
- Every shader documents itself in its header (`isf-extensions.md`): `DESCRIPTION` (one paragraph),
  `FOOTPRINT` (`light` / `medium` / `heavy`, measured with `VIDEOPING_SELFTEST_FOOTPRINT`, see dev.md;
  anything else, e.g. flashing, is information for `DOC`), `DOC` (markdown, one string per line:
  tips, background; not the title, license, ranges or defaults) and a plain-text `DESCRIPTION` in
  every input. No `.md` next to pack shaders (a unit test checks all of this).
- A new (or removed) pack shader goes onto the website: a row in the generator / effect table of
  `website/manual.html` ("The shader pack"; into its group there, A–Z within the group) and the counts there, in README.md ("shader pack"),
  `website/index.html` ("… come with videoping") and `isf-extensions.md` ("All N shaders", then
  `python3 scripts/pages.py`). Count without the numbered "save as" copies (`name 2.fs`).
- Test them in a running videoping, not only by compiling, but keep it minimal for shader-only work: one
  render with the defaults and its footprint: `scripts/render-shaders.py <outdir> <file.fs> --footprint`
  (it compiles it too; look at the PNG); renders of
  every mode or extreme only when asked or when something looks broken; no `cargo test` or screenshots
  while working, `cargo test pack_is_documented` once before the commit.

## Traps we ran into

- egui leaves GL blending on after painting the ui: reset the GL state before rendering.
- Self-test: its mouse script clears the session in the first ~8 s (wait before testing); slot 9 is
  live, use slots 20 and up; finder folders are the pack and the self-test folder.
- Background processes started in one shell call end with that call: start, test and stop in one go,
  and stop a test instance by its process ID, never by name (the user may have videoping running).
- The ai features call paid APIs: run real requests only when the maintainer agrees.
