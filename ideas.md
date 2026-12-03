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

## bookmark a look
- a button on an effect / generator: "bookmark" saves a copy of the shader as a new ISF file, with the current
  values burned in as the DEFAULTs; the look is frozen exactly as it is (fixes to the original are not wanted)
- the videoping state goes into the header as an extra key, e.g. `"VIDEOPING": { "from": "effects/pixelate.fs",
  "saved": "…", "anim": { "<input>": { mode, lo, hi, speed, loop, sync } }, "bpm": 128, "transport": { speed,
  loop } }`; other ISF hosts ignore the key (they play the burned-in values), videoping restores the animations
  and the transport; fallback if a host is strict about unknown keys: the same json in a second
  `/* videoping … */` comment after the header (a plain GLSL comment)
- bpm is global: loading a bookmark does not change the running tempo; it shows the saved bpm, bpm-synced
  animations follow the current tempo
- saved next to the original (or in a bookmarks folder), named after it ("pixelate - dots.fs"); "based on x.fs"
  in the DESCRIPTION; a copy of the .md doc with the new defaults
- a copy starts with no saved settings and no midi mapping (it is a new file)
- discussed alternative: a parameter set per shader (preset file, small, gets the shader's fixes, works only in
  videoping); the maker prefers the copy: a liked look should stay exactly as it is

## favorite parameters
- fast access to the parameters one plays often
- a star on a parameter row; starred ones in a block at the top of the effect / generator, the rest below,
  foldable ("all parameters ▸"), so a shader with 15 sliders shows the 3 that are played
- the folding and "all parameters" appear only when at least one parameter is a favorite; without favorites
  everything stays as it is now
- stored in the shader's header, so it travels with the file (shareable between videopings): the same
  `"VIDEOPING"` key as a bookmarked look (see "bookmark a look"), e.g. `"VIDEOPING": { "favorites": ["pixelSize",
  "gap"] }`, by input NAME; other ISF hosts ignore the key, nothing breaks there
- open question: starring writes into the shader file: the user's own ISF files stay unchanged unless the user
  does it (starring is such an action, like saving in the editor); a file that is not writable (the installed
  pack in /usr/share) -> the star asks to save a copy, or is kept in the config for that path
- reordering: not important (the order in the file stays; reordering inputs would break saved settings and midi
  mappings anyway)
- later: the favorites of what is live shown compactly in the mixer under each layer (play without leaving the
  output column)
- only the view changes: control addresses, midi and the ai stay as they are

## ISF extensions: the doc inside the shader, one VIDEOPING key
- goal: one file to share (the .md next to a .fs gets lost), no double bookkeeping (today the slider table in the
  .md repeats the header, a unit test checks they match)
- the header gets three things, split by who can use them:
  - `DOC` with prose (generic, any host could show it; the standard DESCRIPTION stays a short line, hosts show it
    in lists): what the shader does, tips, the license line;
    markdown; json strings have no raw line breaks -> a list of strings, one per paragraph / list line
  - a parameters key with the description of each parameter (generic): by input NAME, e.g.
    `"PARAMETERS": { "pixelSize": "size of a cell in pixels", "gap": "space between the cells" }`; videoping builds
    the slider table from it and the INPUTS (label, range, default)
  - everything videoping-specific under one `"VIDEOPING"` key: favorites (see "favorite parameters"), the state
    of a bookmarked look (see "bookmark a look"), the text input's keys (see "text input for ISF shaders")
- ```
  "DESCRIPTION": "short, one line (the standard ISF key, hosts show it in lists)",
  "DOC": ["# Pixelate", "Cuts the picture into cells …", "- tip: …"],
  "PARAMETERS": { "pixelSize": "…", "sampleMode": "…" },
  "VIDEOPING": { "favorites": ["pixelSize"], "anim": { … }, "bpm": 128 }
  ```
- open: per-parameter text as one map (above) or a key inside each input (shorter, but mixes into the standard
  INPUTS)
- other hosts: no convention for extra keys found (the spec calls ISF "very loose, open-ended", new keys can be
  recognized later); hosts seem to skip unknown keys; test before relying on it: a shader with the keys in
  editor.isf.video (browser), VDMX, Resolume
- then: write it down in the repo (one page: the keys, examples), convert the pack (mechanical: the .md tables
  -> PARAMETERS, the prose -> DOC; shader_doc.rs reads the header, the .md stays readable as a fallback for
  shaders that have one), propose the generic keys (DOC, PARAMETERS) to VIDVOX as an issue on ISF_Spec

## finder
- "in use" marker (files in the grid / live), clip thumbnails, recently used (see "finder")

## videopong.net
- login for the full-quality download (now only the 480x360 preview mp4)
- upload a recording to videopong.net: needs the login (same mechanism as the full-quality
  download); after REC: "share on videopong.net" on the recording -> title, tags, Creative Commons license (choice),
  upload with progress; the clip page link afterwards
- maximum version: upload the ISF shaders used in the recording along with the clip (videopong.net can attach ISF
  shaders to a clip): the generators / effects that were on the output while recording, each with its .md doc;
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

## prepare grid size
- today fixed in src/state.rs: GRID_COLS 4 x GRID_ROWS 8 = SLOTS_PER_PAGE 32 (the Bhoreal's columns 2-5); a
  setting would help 8x8 controllers (Launchpad, APC mini, Push: 64 slots a page) and small 4x4 pad boxes
- a GLOBAL setting in the ui (decided by the user: global settings, not the output options and not the session):
  "prepare grid: columns x rows", 1..8 each, default 4 x 8; saved in config.json (it belongs to the controller
  setup, like the MIDI profiles); needs a global settings place in the ui (e.g. a "settings" button in the top bar
  that opens a settings window), which could also collect the other global options (meters, NDI library folder,
  MCP, render on NVIDIA, ...)
- changing it re-flows the flat slot list into the new pages: no clip is lost, /slot/N keeps pointing at the same
  clip, /page/slot/N follows the new page size (pads past the end: "not there now"; extra slots: no pad); the
  built-in Bhoreal profile stays 4 x 8
- about half a day with tests and the manual (27 places use the constants)

## streaming answers in the ai chats
- show the model's text while it is written (the Messages API's streaming), in the ai tab and the shader editor;
  today the answer appears when it is complete (each tool round is one blocking request)
- helps most for long answers; little when most of the time goes into tool rounds (since the editor sends the
  shader with every message and changes only pieces with edit_shader, a small change takes about 5-20 s)

