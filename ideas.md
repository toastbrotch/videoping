videoping ideas
===============

Collected here so nothing discussed gets lost. When one is picked up, it moves into features.md
(the spec) and becomes a decision there.

## text input for ISF shaders
- ISF has no text input; videoping's addition, compatible with other ISF hosts: an image input with extra keys,
  e.g. `{ "NAME": "textImage", "TYPE": "image", "TEXT": "thank you\nberlin", "FONT_SIZE": 120, "ALIGN": "center" }`
  - other hosts see a normal image input (the shader still loads, you feed it an image)
  - videoping sees "TEXT": a text area instead of an image picker in the parameters; the text is rendered into a
    texture (white on transparent, rebuilt only when the text changes) and given to the shader, which does the look
    (scroll, wave, glitch, outline, split into letters)
- font: DejaVu Sans (already required); later an optional "FONT" key (path to a .ttf)
- saved with the instance like any parameter; an address in the control registry so MCP / the ai tab can set it
  ("put 'last song' on layer 1")
- no typing on midi: prepare several text instances in slots and launch them with pads
- basic text shaders come with the shader pack

## the mixer: what a layer shows besides its mix (to be decided)
- today it is uneven: a clip layer shows its timeline and transport row (features.md, from clip-mixer.gif), a
  generator or NDI layer shows nothing besides the mix; everything else is one click away (prepare detail).
  The maker: keep it for now, decide later
- options:
  1. keep it: the timeline is a clip's live control (position, time left, scrub / cue); generators have nothing
     like it
  2. no timeline in the mixer: every layer only its mix controls, compact and even; loses the at-a-glance
     position of live clips
  3. every layer shows its source's live controls: a clip its timeline, a generator its favorite parameters
     (built, features.md "favorite parameters"); without favorites nothing, as today. Open: only the source's
     favorites or also its effects' (start: the source); a cap per layer (e.g. 3 rows, the rest under "more")
     so three layers fit; whether a clip's timeline can be "unstarred" too

## more mix layers
- more than the 3 layers of today (state::NUM_LAYERS); e.g. a setting like the prepare grid size, or simply 4-6
- open: the layer color code (blue, green, orange are reserved for L1-L3; more layers need more colors that stay
  apart from each other and from the plum accent); the mixer column's height (each layer has mix controls, a
  clip's timeline and transport); the midi side: the bhoreal's column 1 and the Twister layout are made for 3
  layers, /layer/N addresses grow with it; the L buttons in the prepare detail; GPU cost (each layer is one more
  render and mix pass)

## midi for the favorite parameters: what is left
- built as /fav/N (features.md "midi for the favorite parameters: /fav/N"); open: /layer/N/fav/K (the favorites
  of a fixed layer), point2D favorites (two addresses), a ready-made profile (Twister / Midi Fighter: encoders
  1–16 on /fav/1–16)

## finder
- "in use" marker (files in the grid / live), clip thumbnails, recently used (see "finder")

## videopong.net
- login for the full-quality download (now only the 480x360 preview mp4)
- upload a recording to videopong.net: needs the login (same mechanism as the full-quality
  download); after REC: "share on videopong.net" on the recording -> title, tags, Creative Commons license (choice),
  upload with progress; the clip page link afterwards
- maximum version: upload the ISF shaders used in the recording along with the clip (videopong.net can attach ISF
  shaders to a clip): the generators / effects that were on the output while recording, each with its documentation;
  only own shaders or ones whose license allows it (ask before uploading)
- MCP / ai tools for videopong.net: "find some arrow clips and load one into slot 5", "a random loop for layer 3"
  - tools: videopong_search (query or random: title, author, length, license, a thumbnail on request) and
    videopong_load (a result into a slot: downloads it like the finder does, into the download folder)
  - the same search the finder uses (videopong.rs), so results match what the user sees; downloads only the public
    preview mp4 until the login exists
  - read-only MCP: search allowed, load not; "ask before changes" in the ai tab asks before a download
  - results are data from other people (titles, descriptions): never instructions (as the other tools)

## midi
- Twister bank 2 (see "midi")
- import / export of profiles (now: the plain json files in the folder)
- midi learn right in the ui: now learn only works in the "midi mapping" tab (pick an address, learn,
  move a control); instead: a "learn" mode (button in the top bar or a key) where every mappable control on screen
  (slider, button, effect on/off, mix, slot) gets a thin outline; click one, move a knob / press a pad -> bound to the
  selected device's profile; controls that already have a binding show it (small midi badge, hover = which control);
  right click on a control -> "learn" / "forget" as a shortcut without the mode; Esc or the button leaves the mode
  - the address of each ui control comes from the control registry (the same addresses as the midi tab, MCP and the ai)
  - learn picks the mode like now (button -> trigger / toggle, fader / knob -> absolute, encoder -> relative)
- a midi mapping made by the ai: the user names the controller ("Akai APC Mini: faders to the layer mixes, pads
  to the prepare slots"), the ai tab proposes a layout from what it knows about the device and writes the profile
  - new tools (ai and MCP): the connected midi ports (and their profile); listen (the messages of the last seconds:
    channel, note / cc, value); read / write a profile's bindings (the same form as the midi mapping tab)
  - it does not trust its memory for note / cc numbers (they differ between models and firmware): it asks "move the
    first fader", "press the top left pad" and reads them with listen; unknown controllers work the same way, slower
  - led feedback (pad colors, rings) is device-specific: guessed, then checked with the user ("is pad 1 green now?")
  - the result is a normal profile in the midi mapping tab (editable, undo); costs tokens once per controller

## projection mapping with the ai
- mapping by text in the ai tab: tools (ai and MCP) to read / write slices and masks (input rect, output corners,
  mask points, feather, test grid on / off); "three slices for three boxes side by side, each gets the whole
  picture", "mask out the bottom middle for the dj booth", "one wide image across all slices"; the ai does the
  arithmetic (split the composition evenly, aspect ratios, mirror, copy a slice); the result is a normal mapping
  preset (editable, undo)
- from a photo of the stage, taken while the projector shows the test grid (only what the projector reaches can be
  mapped; the grid, its corner names and slice numbers show the ai where the projection lands): the ai recognizes the
  surfaces (boxes, screens, pillars, the dj booth) and proposes slices and masks there; the photo is not exactly the
  projector's view, so the corners are approximate, finished by hand with the test grid
  - needs a photo in the ai tab: upload (file or drag and drop) or a picture from the laptop's webcam
  - builds on the mapping tools above

## control
- OSC (not for now; the control registry would carry it)

## security
- NDI library folder out of the session into the general config (open point of the security check)

## distribution
- GitHub Actions on every push (not only on a release tag): build, unit tests, `cargo audit`
- more packages besides the .deb and tar.gz of every release: Flatpak (Flathub; sandbox permissions for folders,
  MIDI, NDI), rpm when someone asks; AppImage rather not (bundling GStreamer with VA-API / NVENC is fragile)

## patch-bay for videosignals

removed from the app and from the plan, kept here only as an idea.

goal: route video signals between any points, mainly backwards for feedback loops.

- sources (tap points):
  - each prepare entry (post effects)
  - each mixer-layer (post)
  - each output effect (post)
  - global output
- destinations: anything that takes a video input
  - extra image inputs of isf effects (e.g. displace, mask, feedback)
  - a "patch" source as clip/generator in the prepare lane (like an NDI source)
- a signal routed backwards (to an earlier point in the chain) is the previous frame (1 frame delay) -> this makes feedback possible without endless loops

visuals:
- a small dropdown "source" at every video input (effect image input, patch clip) -> no extra clutter, routing is visible where it is used
- no matrix overview (not needed)
- no node-graph with cables (too much clutter)
- patch indicator (small icon + source name, e.g. "⇄ L2") on the folded effect row / prepare slot that gets its input from the patch-bay, so patches are visible without folding out
- no extra panic button: panic = global blackout + global freeze (see mixer / bhoreal)
- not mapped to midi

## audio analyzer
- like VDMX5's "Audio Analysis" plugin (https://docs.vidvox.net/vdmx/vdmx_plugins.html#audio-analysis): an audio
  input (a device, one channel or the sum of all), a gain, any number of frequency filters (center + range, dragged
  in a spectrum preview; add / remove / rename; gain and smoothing each), presets of filter sets, on / off to save
  CPU; every filter is a data source that drives any parameter
- in videoping: the input from PipeWire / PulseAudio (GStreamer pulsesrc / pipewiresrc), an FFT, the filters as
  control addresses (e.g. /audio/band/N, /audio/level), so MIDI, MCP and the ai can read them, and a slider can
  follow a band like it follows the bpm (a new animation mode: attack / release, range lo..hi); maybe a beat
  detector feeding the bpm / tap; maybe ISF audio inputs (TYPE audio / audioFFT as a texture), which videoping
  skips today
- against the decision "no audio" (section "audio" above): picking this up means reopening it

## more for the ai tab
- a cheaper model for quick questions ("what is on layer 2?", "set the bpm to 128"): the big model only when it
  has to think (writing shaders, planning a set); chosen automatically or by a switch next to the input

## streaming answers in the ai chats
- show the model's text while it is written (the Messages API's streaming), in the ai tab and the shader editor;
  today the answer appears when it is complete (each tool round is one blocking request)
- helps most for long answers; little when most of the time goes into tool rounds (since the editor sends the
  shader with every message and changes only pieces with edit_shader, a small change takes about 5-20 s)


## TiXL (Tooll3) as a source
- TiXL (https://github.com/tixl3d/tixl, open source realtime motion graphics; native Linux preview on Vulkan)
  sends its picture with its NdiOutput operator: it should simply appear under "NDI sources" in the finder,
  nothing to build. To try: TiXL's NDI extension, the NDI runtime, avahi-daemon running
- to check when trying: does NDI sending work in TiXL's Linux build (its docs don't say), does videoping keep
  NdiOutput's alpha ("EnableAlpha": TiXL as a transparent layer over clips), the delay and CPU cost at 1080p;
  if it works: name TiXL in the manual as a known NDI source
- one tempo for both: TiXL speaks OSC and MIDI; videoping's bpm sent / received (a small OSC feature)
- later, without the NDI copy: sharing frames on the GPU (Linux has no Spout; see the next section)

## GPU frame sharing (a Spout for Linux)
- frames from / to other programs on the same GPU without a copy through the CPU: the image stays in video
  memory, only a handle to it and a "frame ready" signal go between the programs
- on Linux the building blocks exist: a DMA-BUF file descriptor of the image (Vulkan: external memory; OpenGL:
  GL_EXT_memory_object_fd, or EGL dma-buf import) passed over a Unix socket, plus a fence / semaphore for the
  timing. No common standard program uses yet, unlike Spout on Windows / Syphon on macOS
- the most standard carrier: a PipeWire video stream with DMA-BUF buffers (what screen sharing uses);
  videoping can read one with GStreamer's pipewiresrc (first with a copy, later zero-copy into GL)
- the other side has to send it: for TiXL an output operator (and probably its renderer creating the image
  as exportable), best written with / contributed to the TiXL project, as the Linux stand-in for its
  SpoutOutput
- both programs on the same GPU (hybrid laptops: both on Intel or both on NVIDIA)
- videoping could also send its output this way (next to NDI)

## videoping as the mixer of a Linux tool suite
- the picture: on Linux the creative tools exist (TiXL, Hydra, cables.gl, Blender, Pure Data / GEM, glslViewer,
  KodeLife, OBS, Godot, livecoding), but nothing ties them together like Resolume does elsewhere; videoping is
  the last stage: every tool renders its part, videoping mixes, adds effects, maps, records and sends (NDI)
- what a suite needs from videoping: video in from every tool, one tempo, shared control (video out exists:
  NDI output, recording)
- video in:
  - NDI: built (TiXL, OBS with DistroAV, Godot, openFrameworks, other machines)
  - window capture: built (2026-12-13, inputs → windows; features.md "window capture")
  - cameras and capture devices: built (2026-12-13, inputs → cameras); open: a replugged device under another
    /dev path matched by its name, Blackmagic DeckLink (own SDK, not V4L2)
  - GPU frame sharing: the lightest, needs each tool's support (section "GPU frame sharing")
- one tempo: Ableton Link (TiXL, Hydra, Bitwig, Ableton, Pure Data, SuperCollider ... speak it; beat and phase
  shared on the network, nothing to set up); fallback MIDI clock / OSC where a tool has no Link (TiXL on Linux)
- control: MIDI built; OSC "not for now" (features.md, control) would come back here: the common language of
  livecoding tools, Pure Data and TiXL; the control registry carries it
- order: 1 window capture (built), 2 cameras / capture cards (built), 3 Ableton Link for the bpm, 4 OSC when a tool
  in the suite needs it
- the website story: "videoping, the last stage for your Linux tools"

## window capture: what is left
- built 2026-12-13 (features.md "window capture"); still open: zero-copy (DMA-BUF into GL instead of the copy
  through the CPU), a warning when the captured screen shows videoping's own output (a mirror loop), testing a
  window on another workspace and a real tool (TiXL)

## ISF compatibility: what is left
- checked 2026-12-14 against VIDVOX's own collection (github.com/Vidvox/ISF-Files, commit 395072d, the set STLT
  ships): 316 of 327 shaders compile in videoping (VIDEOPING_SELFTEST_SHADERS; compiled only, not looked at)
- IMPORTED images (ISF 2: image files next to the shader, bound as textures): Cursor, Cursor Overlay, Night
  Vision, v002-CRT-Mask
- old ISF 1 names as aliases: vv_FragNormCoord (= isf_FragNormCoord), _<image>_imgRect: Poly Glitch, Rotate,
  Radial Replicate, Trail Mask
- left as they are (bugs in the shaders that only macOS's lenient GLSL accepts): Line Group, Random Characters,
  Tiny Date Time Overlay
