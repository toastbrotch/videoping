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
- a lighter first step (the maker, 2026-12-18: maybe not VDMX's full feature set, something like Mind The Beat,
  https://mindthebeat.app/, is enough): only the tempo, no bands
  - what Mind The Beat does (Mac / Windows only, sends Ableton Link and MIDI clock to Resolume, VDMX ...): live bpm
    that follows tempo jumps without tapping, the bar (which beat is 1), "detect" listens until it locks on,
    one click on the beat that is 1 to correct it, ÷2 / ×2, a latency offset (±300 ms), input device + channel,
    gain, level meter
  - enough (the maker, 2026-12-18): auto beat detection, and a press on the first beat dot aligns it (this beat
    is 1); so beat 1 is not detected, only the bpm and the beat phase
  - in videoping, two steps (the maker, 2026-12-18):
    1. audio input in the general config: a new group "audio" (device, channel, gain, on / off, level meter, latency
       offset); pulsesrc / pipewiresrc, only listened to, never played; off by default — built 2026-12-18
       (features.md "audio"), without the latency offset: it belongs to the detector (step 2)
    2. (built 2026-12-18, features.md "auto bpm", with the offset) auto bpm: only when the audio input is on (else greyed out, hover says where to switch it on); an "auto"
       switch on the global bpm tapper; the detected bpm and phase drive the 4 beat dots and everything that
       follows the bpm (clips and animations in bpm mode, jumpcut); ½x / 2x exist
  - performance meter (the maker, 2026-12-18; built 2026-12-18, both places): the audio input and the beat detector get a resource meter like the
    sources and effects (meter.rs, the grey level bars, off with the resource meters): CPU time of the analysis
    thread (ms per second, % of one core, measured with its thread CPU clock, cheap), shown in the audio group and
    next to "auto" on the bpm tapper; hover: CPU, audio buffer size / latency, dropped audio blocks; also in the MCP
    / ai `state`
  - aligning beat 1 (built 2026-12-18: a ring on the first dot): with auto on, the first beat dot is highlighted (a ring or "1" on it, so it reads as a button)
    and its hover says "press on the 1 to align the bar"; a press = now is beat 1 (the detector keeps the bpm and
    phase, only the count shifts); with auto off the dots stay as they are
  - how: onsets + tempo / beat tracking on the CPU (e.g. aubio, C, has tempo and beat tracking; or own: spectral
    flux + autocorrelation); finding beat 1 automatically is the hard part (Mind The Beat uses a neural model) and
    not needed: the press on the first dot sets it
  - Mind The Beat does not run on Linux and there is no ready app like it there (only libraries / command-line
    tools like aubio's), so it belongs in videoping; Ableton Link in videoping (section "videoping as
    the mixer of a Linux tool suite") would let it also send the tempo on, or take it from another tool
  - the bands (VDMX) stay the bigger second step

## more for the ai tab
- a cheaper model for quick questions ("what is on layer 2?", "set the bpm to 128"): the big model only when it
  has to think (writing shaders, planning a set); chosen automatically or by a switch next to the input

## Claude Code as a provider in the ai tab (other apps through its MCP servers)
- built 2026-12-18 (features.md "Claude Code in the ai tab"); what is below is how it was planned
- asked 2026-12-18: can the ai tab use other apps via MCP? today no: it knows only videoping's own tools; the
  other direction works (videoping is an MCP server, an outside agent like Claude Code combines it with other apps)
- the idea: a third provider "Claude Code" next to Anthropic and OpenAI-compatible; videoping starts
  `claude -p --input-format stream-json --output-format stream-json` and keeps it running for the conversation
  (or resumes its session), sends the chat messages in, shows its answers and tool calls (the JSON events) as chat
  lines like today
- what it brings: every MCP server added to Claude Code (videoping's own server is one of them, so our tools and
  `frame` images come through it), other apps in one chat without an MCP client in videoping; the user's Claude
  Code login instead of an API key (the gap in features.md "ai tab": a subscription login is only for Anthropic's
  own apps, and Claude Code is one of them)
- safety in a show: Claude Code can also edit files and run commands; started with a fixed list of allowed tools
  (videoping's MCP tools plus servers the user picks; no file edits, no shell); "ask before changes" through its
  permission prompt (a permission tool on our MCP server), shown as apply / skip in our chat
- limits: slower than the direct API (start, more per turn): for preparing sets; quick live tweaks stay with the
  direct API; the provider only shows when `claude` is installed
- alternative: an own MCP client in videoping (local servers over stdio, HTTP ones like ours), their tools offered
  next to ours, calls routed to their server; more work, independent of Claude Code; Anthropic's MCP connector in
  the Messages API does not help (it reaches servers from Anthropic's side, not localhost)
- fits "videoping as the mixer of a Linux tool suite": Claude Code as the hub, videoping as the mixer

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
- one chat for all tools: Claude Code as a provider in the ai tab (section "Claude Code as a provider in the ai tab")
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

## record the prepare
- REC for the selected prepare instance (its source with its effects), not the output: a slot becomes a clip
- why: a heavy generator / effect stack baked into a clip costs only decoding when it plays live; record a
  tweaking session; material to share (videopong.net upload, see above)
- two ways (to decide): live (records while you play with it, real time) or bake (renders a length as fast as
  the GPU can, at a fixed frame step: no dropped frames, also when the GPU is busy)
- a length in beats (e.g. 16 beats at the current bpm) so the clip fits the tempo; a seamless loop only where the
  source repeats (generators mostly do not)
- while recording, the instance renders every frame at the output size (the prepare priority normally slows
  preparing down under GPU pressure); the recorder as for the output (H.264, hardware encoder, crash-safe);
  output REC and prepare REC at the same time = two encoder sessions (NVENC allows several)
- the result in the recordings folder, and into the next free slot (ready to play)
- open: alpha (H.264 has none: a transparent generator comes out on black; a codec with alpha would be needed),
  where the button sits (prepare detail, next to L1 L2 L3), MIDI address (/sel/record?)

## GPU codecs: HAP (and DXV)
- checked 2026-12-17 (GStreamer 1.24, ffmpeg 6.1 on Pop!_OS 24.04): DXV and HAP do not play in videoping today;
  gst-libav has avdec_dxv / avdec_hap, but without caps (unknown/unknown) and qtdemux exposes HAP only as
  video/x-gst-fourcc-Hap1, so decodebin finds no decoder ("Missing decoder"); both live in .mov (ffmpeg refuses
  HAP in mp4; DXV in mp4 is not a thing)
- the point of these codecs: the frame stays compressed (DXT / BC) up to the GPU (glCompressedTexImage2D, S3TC
  is in Mesa and NVIDIA), almost no CPU, many clips at once; decoding them to RGBA on the CPU would lose that
- the maker: .mov is fine (no mp4 needed); HAP and DXV in .mov are the standards VJs use, so both belong in
  videoping (a VJ's existing library is often DXV from Resolume)
- HAP is open (Vidvox spec: snappy + DXT1 / DXT5 / BC7, HAP Q alpha), ffmpeg encodes it (`-c:v hap`), Resolume
  plays it too: the first step (documented, testable with ffmpeg); DXV (Resolume's DXV3) has no public spec, but
  ffmpeg's decoder (LGPL) shows the format: its own LZ-style compression around DXT1 / DXT5 / YCoCg blocks, so it
  can take the same GPU path (compressed blocks up to the GPU); the second step; test files need ffmpeg 7+ or
  Resolume's Alley
- how: filesrc ! qtdemux ! appsink of the raw HAP packets, own snappy decompress (crate snap), upload as compressed
  texture, a shader for YCoCg (HAP Q); the transport (rate seeks, backward, jumpcut) is built on playbin today and
  would need the same for this path
- three ways, compared:
  1. patch the caps between qtdemux and avdec_hap / avdec_dxv: small, but fragile (the decoder likely needs the
     codec details those caps would carry), guesswork against a GStreamer quirk
  2. ffmpeg's decoders directly (libavcodec from Rust, only for these files): reliable, a second video library
     next to GStreamer, and only plain playback: ffmpeg unpacks every frame to RGBA on the CPU, HAP's advantage
     is lost; a quick way to have them play at all
  3. our own path (above): the compressed blocks straight to the GPU; the most work, the only one that gives
     what VJs expect (many layers in high resolution, cheap scrubbing and backward); the real goal

## contrast: brighter text, an option for it
- the maker, 2026-12-18: the darkest text should be a bit brighter, everywhere: more contrast; or a general option
  "contrast" that brightens the text and the background / button greys together
- today: egui's dark visuals (`Visuals::dark()`, app.rs) plus greys written in place, `Color32::from_gray(..)` in
  about 40 spots (app.rs 22, widgets.rs, shader_editor.rs, midi_tab.rs, mapping_tab.rs ...: finder counts at 110-120, top bar figures 150, weak text =
  egui's weak_text_color), so a change now means hunting them down one by one
- step 1: the greys in one place (a small palette in widgets.rs: text, weak text, faint text, background, panel,
  button, button hover, unlit meter bar ...), every from_gray goes through it; then the darkest text a step brighter
  (e.g. weak text and the 110-120 counts up to ~150-160); check against WCAG contrast (4.5:1 for small text on the
  panel grey)
- step 2: general config → display → "contrast" (normal / high, or a slider): high lifts the text greys and spreads
  the backgrounds (darker panels, lighter buttons and borders), for bright rooms and tired eyes; applied to egui's
  Visuals (text, widgets, panel fill, strokes) and the palette at once
- the colors stay as they are: the layer colors (blue, green, orange), plum for selected, red for errors; only the
  greys move
- screenshots of the website and the manual are renewed after the change
