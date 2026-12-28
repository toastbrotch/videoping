videoping
---------

videoping is a live vjing application, 5 columns, all column-borders are moveable to arrange, fullscreen, reduce ui-clutter, slick, darkmode, cleaned-up, most important buttons are directly available. foldout/tabs only when absolutely neede. maybe resolume 2.41 kind or vdmx , mcp and api, borrow from artcraft filmcraft, it is used by mouse but should be played with midicontrollers ultimately). keep in mind this is my personal vjing tool. for the midi mapping i have a 8x8 led-pushbutton controller (bhoreal https://github.com/toastbrotch/docs.bhoreal.com-archive/blob/master/docs/start.md ) and a 4x4 led enhanced rotary encoder controller (midifighter twister)

# ui style

- accent color (selected buttons, R G B, limiters, range sliders, effect checkbox): muted plum #8B4A87, white text on it
  - chosen from the hue gap furthest away from the layer colors (#1B6898 blue, #388E3C green, #C8640A orange), same calm saturation
- all buttons have the same size as the R G B buttons (min 30x18, text 12), corners only slightly rounded (2 px)
- on/off of effects and of mixer-layers is a big checkbox (18x18): effects in the accent color, layers in their layer color
- transport rows: a visible gap (10 px) between the groups: play directions | loop / once / bounce | bpm + speed + ½x 2x
- mix-type + "Ch R G B" stay on one line when there is room, otherwise "Ch R G B" wraps to its own line (right aligned)

# logo
- mark: a plum play triangle (▶, the video / live source) sending out three "ping" waves in the three layer colors (blue, green, orange from inside out) = a live signal going out, mixed from 3 layers
- connected to videopong.net (vj footage sharing) only by name: no ping-pong ball or paddles, the logo is about the live part
- wordmark: "videoping" in Inter Semi Bold, lowercase, "video" light grey #e6e6e6, "ping" plum #8B4A87
- icon: the mark on a dark rounded square (#141414, like the app); still readable at 32 px
- files in website/logo/: videoping-icon.svg / -512 / -128 / -32.png, videoping-logo.svg / .png (lockup, text as outlines), videoping-logo.vectorcraft (editable source, made with VectorCraft)
- v2 "glitch" (same mark, broken like a damaged video signal): files videoping-v2-icon.svg / -512 / -128 / -32.png, videoping-v2-logo.svg / .png
  - displacement: 4 horizontal bands of the mark cut out and shifted sideways (tearing / datamosh)
  - channel split: ghost copies of the play triangle (and of "ping" in the lockup) offset left in blue and right in orange, like the R G B switches drifting apart
  - scanlines over the icon (20 %)
  - no displacement band through the wordmark: at the top / bottom of the letters the shifted curves read as strike lines, the word stays readable
  - large sizes only (splash, manual, posters): at 32 px the glitch turns into mud, so window / taskbar icon stays v1
- all four artboards (icon, lockup, icon v2, lockup v2) are in website/logo/videoping-logo.vectorcraft
- v2 is the official logo; where it is used:
  - window icon of videoping and of the output window (built into the binary: website/logo/videoping-v2-icon-256.png)
  - launcher / dock icon: packaging/videoping.desktop (app id "videoping") + icon theme in ~/.local/share/icons/hicolor: v2 from 48 px up and scalable, v1 for 16 and 32 px (install.md); on Wayland the window icon comes from there
  - manual.html: v2 lockup as page header, v2 icon in the table of contents, favicon (v1 32 px for the browser tab, v2 128 px)
  - install.md: v2 lockup on top
  - page background of the manual = #141414, the same as the app and the logo background, so the lockup has no visible box

# tabs

the ui has top-level tabs:

- **live**: everything described below — the default tab
- **midi mapping**: built (see "midi mapping")
- planned, in this order (decided 2026-11-21): first the mcp server (no tab), then:
  - **ai**: built 2026-11-22 (see "ai tab")
  - **shader editor**: built 2026-11-22 (see "shader editor")
- **projection mapping**: built 2026-11-22 (see "mapping")
- sequencer: no tab until there is a real sequencer (the greyed-out placeholder was removed 2026-11-22)

everything below belongs to the tab "live".

# layout of the tab "live"

5 columns, all borders draggable:

| column | content |
|---|---|
| 1 finder | finder preview, finder |
| 2 prepare grid | slot grid (default 4x8, see "prepare grid size"), below it: master (blackout, freeze, brightness), global bpm tapper, record (the settings: "config tab") |
| 3 prepare detail | prepare preview pinned on top, below it (scrolls): clip interface, effect stack; default width ~30% of the window |
| 4 mixer + output | main output preview pinned on top, below it (scrolls): mixer (3 layers), output effects; takes the remaining width |

- the prepare preview (column 3) and the main output preview (column 4) always stay on top, also when the rest of the column is scrolled
- both previews always have the same size (the width of the narrower of the two columns)

# save / load

- everything is saved:
  - prepare grid (all pages, instances, their clip settings, effects and all parameters incl. range settings)
  - mixer layers (loaded instances, mix-type, mix %, r/g/b, active, order, selected layer)
  - bpm, output effects, master (brightness), output options
  - ui layout (column widths, current tab)
- autosave: the current state is saved continuously, on restart (or after a crash) everything is back
- save / load buttons: save the whole state to a file / load it from a file
  - placement (proposal): small buttons in the top bar next to the tabs, so they are available from every tab
- new button (next to save / load): clears everything after a confirmation dialog ("clear everything" / "cancel", Esc = cancel)
  - cleared: prepare grid, mixer, effects, output effects, bpm, master
  - kept: finder folders and output options (resolution, frame rate, screen, NDI, gpu) — that is setup, not content
- fps counter in the top bar (next to the session file, visible from every tab): "measured / target fps" of the output
  - measured = video frames rendered in the last second; target = output options frame rate
  - grey when on target; bright white with ⚠ when below 95 % of the target or when a frame was dropped in the last 2 s (no color: colors are reserved for the layers)
  - hover: number of dropped frames since start (a frame counts as dropped when it is rendered a whole interval too late)
- media (mp4, isf shaders) are referenced by path, not copied into the file

# column 1

## quit guard
- (2026-11-22) the main window's × / Alt+F4 asks "quit videoping?" (modal: what stops — output window, NDI, a running recording is finished and saved, unsaved shader editor changes are lost; the session autosaves); quit / cancel, Esc or a click beside = cancel; the output window's own × only closes the output window

## finder preview

- shows preview if something is clicked in the finder
- stoppable (2026-11-22): × at the top right of the preview (like every other ×) (while something is chosen), or a click on the previewed file again; then the preview instance is dropped (nothing renders)

## finder

find the things you want to use. clips, generators are dragged to the prepare-lane (or doubleclick: just add it at the top), effects are dragged to a clip in the prepare area. it scrolls automatically up/down either in clips/generators and also inside such on the already assigned effects. 
finder finds these:
- local mp4
- local isf generator shader
- local isf effect shader
- NDI Sources
  - discovered automatically on the network (list refreshes by itself, also local sources)
  - click = preview, double-click / drag = new instance in the prepare grid (like a clip)
  - an NDI instance has no clip interface; the detail shows its status: resolution @ fps, or "no signal" (normal grey text, no color: colors are reserved for the layer color-code)
  - effects work on it like on any clip; it is received only while it is live / selected (stops 10 s later)
- inputs (the category, 2026-12-13; was "NDI sources"): everything live from outside, in groups: windows,
  cameras, NDI; a saved "NDI sources" opens as "inputs"
- window capture (decided + built 2026-12-13; see "window capture" below)
- overview with many files (decided + built 2026-11-22):
  - accordion: the category headers (clips · generators · effects · inputs · videopong.net) always stay visible, each with its number of files; one category is open and fills the rest of the column with its own scroll; a click on another header switches, every category keeps its scroll position; a click on the open header closes it (all closed = only the headers; a search opens a category with hits again)
  - the open category and the folder groups opened / closed by hand are saved with the session and restored at start (also kept by "new"; not undo steps; decided 2026-12-10: before, "clips" was always open after a start)
  - a file going into the prepare grid (double-click, or dragged onto a slot; also a videopong clip) stops the finder preview: it is in the grid now (2026-12-10)
  - dragging over the prepare grid, only slots that take the drop light up: an effect only filled slots (an empty
    slot has nothing to put it on; dropped there anyway: nothing happens, the status line says why), a clip /
    generator / NDI source / videopong clip every slot that is not live (2026-12-10)
  - double-click: the first free slot; when the page is full, the next page with a free slot (a new page if all are full), and the grid shows that page
  - search ("search all") covers all categories: the headers show the hits (accent when > 0); when the open category has no hit, a category with hits opens; Esc in the field clears it
  - folders as groups: inside a category the files are grouped by the folder they are in (shown from the finder folder's name on, e.g. "clips/loops/abstract", with the number of files); groups are collapsible, open by default when a category has 3 or fewer, always open while searching; a folder with one file and a category with one folder show the files without a header
  - favorites: ☆ appears left of a file on hover, a click pins it (★, accent) under "★ favorites" on top of its category (it stays in its folder too); saved in the session, kept by "new" (like the finder folders)
  - later: clip thumbnails, recently used
- nested finder folders (a folder inside another finder folder): every file is listed once (2026-11-22)
- the finder folders are watched: every 2 s the known folders are checked (modification time only, cheap); a new, deleted or renamed file (e.g. a finished recording, copied clips) appears without a manual refresh
- videopong clips (decided 2026-11-22, see "videopong")
- glslop.com shaders or https://editor.isf.video/shaders? (prio2)
- set (each from above can be added to a set) (prio2)

explicit not implemented:
- local ffgl generatoren compiled as so
- local ffgl effect compiled as so

# column 2 + 3 (prepare)

## prepare

here are the clips/generators in a 4x8 grid prepared and get enhanced with effects. double-click loads it into the selected mixer-layer

- a clip/generator loaded into a mixer-layer is the *same instance* as in the prepare lane (no copy): it is live
  - effects of a live clip are tweaked right here in the prepare lane and change the output immediately
  - live clips are marked (e.g. colored border + which mixer-layer it is playing in)
  - the timeline marker moves while it plays
- loading a clip that is already live into a second mixer-layer: for now nothing happens (open decision)
- duplicate: any clip/generator in the prepare lane can be duplicated (incl. its effects and settings) into a new, independent prepare entry

### layout

the prepare area uses two columns (see "layout of the tab live"):

- column 2: 4x8 slot grid (4 wide, 8 high) = mirrors bhoreal columns 2-5 1:1 (the default; other sizes since 2026-12-06, see "prepare grid size")
  - each slot: thumbnail + name, empty slots are drop targets for the finder
    - the name is one line cut with "…" to the slot width minus the room of the × (bottom right), so a long name never hides the × (2026-11-22)
  - type badge top left on the thumbnail (neutral grey on dark, colors belong to the layers):
    ▶ clip (mp4), ∿ generator (isf), NDI (NDI source); the live marker "L1".."L3" sits top right
  - live slot: border in the color of the mixer-layer it plays in (same as bhoreal LED)
  - borders: live = layer color, selected (not live) = white, otherwise the same thin grey border as an empty slot
  - thumbnails are static, only live or selected slots play (performance)
  - click = select (shows detail in column 3), double-click / bhoreal pad = load into selected mixer-layer
  - click on an empty slot = deselect: the prepare detail (column 3) becomes empty
    - the column layout does not change: column 3 keeps its width and shows an empty (black) preview of the same size
  - more than 32 instances: pages of 32 slots, the bhoreal follows the page
  - move an instance to another slot: drag & drop
  - delete an instance: small x on the slot
    - not possible while it is live in the mixer: the x is not shown (unload it from the layer first)
  - drag a new clip / generator / NDI source from the finder onto a slot:
    - empty slot: new instance
    - occupied slot, not live: the old instance is replaced by the new one
    - live slot: not possible (no drop highlight, nothing happens)
  - dropping an effect onto an occupied slot adds it to that instance (also when live)
- column 3: detail of the selected instance
  - prepare preview (on top)
  - generic clip interface (below)
  - effect stack (below)
- all columns of the tab have the same margins (8 px left / right, 2 px top / bottom): the mixer / output column is
  egui's central panel, whose own margin is 8 all round, so its preview sat lower and its effect area ended higher
  than the prepare detail's; it uses the side panels' frame since 2026-12-27 (the maker noticed)

### detail of the selected instance

- generic clip interface is visible, also if this clip is in the mixer
  - only for clips with a timeline (mp4), not visible on isf generators and NDI sources
  - timeline with limiters
    - neutral grey (no green: colors are reserved for the layer color-code), white position marker
    - limiters are wide bracket handles "[" and "]" (easy to catch, cursor changes on hover)
  - playmode if possible: forward (default), backward, jumpcut, pause 
    - jumpcut: jump to a random position (between the limiters) every N beats, synced to the global bpm
      - N is set with the same beat selector as the bpm speed mode (1, 2, 4, 8, 16), ½x/2x work on it too
  - loop, once, bounce
    - once stops at the end; switching to loop then restarts from the start, switching to bounce turns around
  - speed, two modes (toggle):
    - free: speed slider
    - bpm: set how many beats the part between the limiters lasts (e.g. 1, 2, 4, 8, 16), speed adapts to the global bpm
      (example: 120 bpm, 8 beats -> the limited part plays in 4 s, regardless of the clip length)
    - ½x and 2x buttons: halve / double the speed instantly (in bpm mode: double / halve the number of beats)

- effects (layering top-down, max 16 per clip; decided 2026-11-24, was 4 to fit the bhoreal, which is just one setup: a midi profile maps as many as it has pads for, the rest is reachable via learn, the encoders that follow the opened effect, mcp and the ai tab; the 16 is only a safety cap against an ai / MCP client adding effects in a loop during a show; every effect costs one render pass, visible in the GPU meters)
  - reorder: drag & drop
  - drag handle "≡": button-sized grab area (26x18) at the start of the effect row, hand cursor
  - the effect stack (clip effects and output effects) reaches down to the bottom of its column: the whole empty space below is a drop area
  - no horizontal lines in the prepare detail (below the name / duplicate row, between the clip interface and the clip effects)
    nor between the mixer layers and the output effects
  - move to the output effects and back: drag the "≡" handle onto the other effect stack (onto a row = insert there,
    onto the empty area = append); the effect keeps all its settings (parameters, ranges, animation, mix, r/g/b);
    a clip (or the output) that already has 16 effects refuses it
  - remove: small x on the effect row
  - active/inactive
  - mix-type, R G B and mix slider are always visible, also when the effect is folded in
  - all parameters (only on click folded out)
    - parameter names: left aligned, normal text size, long names wrap onto a second line (full name on hover)
      - the name column spans the slider row and the play-button row, so a wrapped name does not push the play buttons down
    - each parameter has a range slider
      - same look and handles as the clip timeline: "[" "]" bracket handles for the range, white value marker, neutral grey range
    - mix-type (alpha, lumakey, inverslumakey, add)
    - mix percentage
    - r, g, b channel
    - rangeslider can be pause (default), move forward, move backwards, jumpcut
      - jumpcut: same rule as the clip: jump to a random value inside the range every N beats (N from the beat selector, ½x/2x work on it)
    - loop, once, bounce
    - speed, same two modes as the clip: free (speed slider) or bpm (how many beats one cycle through the range lasts)
    - ½x and 2x buttons, same as the clip

## prepare preview

- top of column 3, always visible (does not scroll away): shows the selected instance incl. its effects

# column 4 (mixer + output, merged)

## mixer
- 3 layers (layering top-down)
  - each has mix-type (alpha, lumakey, inverslumakey, add)
    - only these 4 mix-types everywhere (no lighten, darken, difference etc.)
    - definitions (top = the layer / effect result, l = its luma, BT.601, m = mix slider 0..1):
      - alpha: crossfade, weight = top alpha × m
      - lumakey: dark parts transparent; weight = smoothstep(lo, lo + 0.3, l) × alpha, lo = 0.05 + (1 − m) × 0.95
      - inverse lumakey: the same key on the inverted luma, bright parts transparent; weight = smoothstep(lo, lo + 0.3, 1 − l) × alpha
        - not the inverted matte of the lumakey (1 − key): that also removed all mid tones (fixed 2026-11-21)
      - add: bottom + top × m
    - in lumakey / inverse lumakey the mix slider moves the cut instead of fading ("luma fade", decided 2026-11-21):
      - 100 % = only black (iLk: white) is keyed out, soft edge 0.05..0.35 (the key as before)
      - going down the cut moves towards white (iLk: black): the dark (iLk: bright) parts disappear first, the brightest (iLk: darkest) last
      - 0 % = nothing left, so 0 % = off and 100 % = fully on stays true for every mix-type
      - one slider instead of an extra threshold slider: more expressive live, no extra control; same for effects (same mix code)
      - hover on the mix slider explains it per mode
  - mix percentage
    - shown as 0-100 % everywhere (mixer layers, effects, output effects; brightness too)
  - r, g, b channel
    - r/g/b toggles have no red/green/blue color: the layer colors are reserved for the layer color-code
  - mix-type and r/g/b are same-size buttons (like clip-mixer.gif), accent color when on, on one line:
    - left: A (alpha), Lk (lumakey), iLk (inv lumakey), Ad (add) — no dropdown
    - right: "Ch" R G B, with a margin to the right edge so it stays away from the × of effects / layers
    - below: mix slider (0-100 %); for mixer layers (2026-12-01, asked by the user): a parameter slider instead,
      with the range limits and the transport row (forward / backward / jumpcut / pause, loop / once / bounce,
      speed free or with the bpm), see "layer mix animation"
  - active/inactive
  - see clip-mixer.gif 
  - move up/down a layer
  - basics of the generic clip interface (only 3 layers -> enough vertical room), like clip-mixer.gif (not shown for isf generators and NDI sources):
    - timeline with moving position marker and limiters
    - playmode, loop/once/bounce
    - speed (free/bpm, ½x/2x)
    - same instance as in the prepare lane, so changes here and there are the same
    - effects are not shown here (only in the prepare detail)
  - click on a layer = select it + focus its instance in the prepare lane (shows its detail, switches the prepare page if needed)
    - an empty layer: the prepare detail becomes empty (like a click on an empty slot), so the twister parameter encoders control nothing (fixed 2026-11-22); the same for the bhoreal select pads
    - also when clicking one of the layer's controls (the controls still do their own action)
- mark the selected layer

## record
- own box in column 2, below bpm (above the output options), directly visible
- REC button: records the output (after master, the same picture as NDI) to a file
  - while recording: "● REC" (red) plus running time, file size and resource meter; hover: path, frames, dropped frames, encoder
  - the target folder is not shown in the box (only in the REC hover); it is set in the general config (recording folder)
  - files are named `videoping-YYYY-MM-DD_HH-MM-SS.mp4`
  - keeps recording through new / load; ends when the output resolution changes; finished properly on quit
  - disabled (with the reason on hover) when no hardware encoder works

## global bpm tabber
- placed in column 2, below the prepare grid (under master)
- all on one line: TAP, 4 beat dots, bpm slider (fills the rest; "bpm" on hover), ½x, 2x
- bpm is always an integer (tap, slider and ½x/2x round to whole bpm)
- tap button sets the bpm
- bpm slider: change the bpm globally by hand (e.g. slow everything down), tap and slider set the same value
- ½x and 2x buttons: halve / double the bpm instantly
- drives jumpcut (clips and parameter ranges jump every N beats)
- drives the speed of clips in bpm mode (beats per limited part)
- drives the speed of animated parameter range sliders in bpm mode (beats per cycle)
- auto bpm — decided + built 2026-12-18 (step 2 of the beat detector; the maker: "auto beat detection with
  pressing the first circle to align it would be enough", "the bass is the beat"): see "auto bpm" under "audio"

## master (blackout, freeze, brightness)
- one group in column 2, below the prepare grid, directly visible, no foldout
- all on one line: BLACKOUT, FREEZE, brightness slider (fills the rest of the line; no text label, "brightness" on hover)
- global blackout button
- global freeze button
- global brightness slider (0-100%) next to them
  - during blackout the slider shows 0 %; moving it up from 0 ends the blackout and sets the brightness -> fade in from black
  - ending the blackout with the button restores the brightness from before
- all three act at the very end (after the output effects), for NDI and screen output

## output effects (layering top-down)
- max 16 output effects (decided 2026-11-24, like the effects per clip; was 4)
- multiple effects, they work exactly like the effects in the prepare lane:
  - active/inactive, reorder by drag & drop, remove with x
  - can be dragged to the selected clip's effect stack and back (keeps all settings)
  - all parameters with range sliders (pause/forward/backward/jumpcut, loop/once/bounce, free/bpm speed, ½x/2x)
  - mix-type, mix percentage
  - r, g, b channel


## output options
  - placed in the config tab, column "output" (until 2026-12-20: folded in column 2, below record)
  - resolution: fullHD (default)
  - frame rate: 25 / 30 / 50 / 60 (default 60) for screen and NDI output
    - video (instances, mixer, output, NDI) is rendered at this rate, the ui repaints at the display rate
    - NDI announces this frame rate
  - screen: buttons 1, 2, 3 ...; the fullscreen output window goes to this screen (also on Wayland)
    - "connected: eDP-1, HDMI-A-1" shows the connected outputs as a hint (their order can differ from the numbers)
  - output window on/off, fullscreen on the chosen screen (F / double-click in the output window)
  - ndi name
  - NDI library folder (folder with libndi.so.6, saved; empty = default places)

## bake: a prepare slot into a clip — decided + built 2026-12-21
- the maker: "bake with selectable timer" (of the two ways in ideas.md, bake, not live recording)
- the button in the prepare detail's row, left of duplicate: the length (DragValue, 1-600 s, default 10,
  saved in the config: `bake_secs`) and "bake"; while it runs "baking N %" (plum) and × (cancel: the half file
  is deleted once the encoder let go of it)
- it renders a copy of the instance with its own ids (Session::bake_copy): its own clock, buffers and
  effect states, so the original keeps playing untouched (also live on a layer)
- fixed step: dt = 1 / output fps, the beat advances with the bpm at the start; the encoder gets frame
  numbers instead of the wall clock (Recorder::start_baked / push_at: appsrc not live, no leaky queue; the
  bake waits while 8 frames are queued) — nothing is dropped
- the live output first: the bake runs after the main mix and the prepare work, in half of what the main mix
  leaves of the frame (a quarter when the prepare is paused, at least 2 ms); as many frames as fit by their
  GPU cost (the resource meter of the copy, + 1 ms for the passes; up to 8 per output frame); when not even
  one fits, one every 4th output frame, so it moves on
- readback: over black (H.264 has no alpha) → NV12 on the GPU → two pixel buffers read asynchronously,
  like the output recording (a synchronous read cost 3-5 ms and made the CPU wait for the whole GPU queue:
  measured 2026-12-21, 17 ms per 1080p frame on Intel Iris Xe, now about 0.6x real time there with the
  output at its usual rate)
- generators bake at the fixed step; clips, NDI and cameras deliver at their own pace, so they bake in real
  time (one frame per frame interval); window captures are not baked (a copy would open the portal again)
- the file: the recording folder, "<slot name> <date_time>.mp4"; when the encoder thread finished it, into
  the next free slot after the original (Session::free_slot_after)
- one bake at a time; output REC and a bake at the same time are two encoder sessions
- self-test VIDEOPING_SELFTEST_BAKE=<generator.fs>

## a midi mapping made by the ai — decided + built 2026-12-27
- the maker: the chat sits in the **midi mapping tab** (its right column: learn | ai, like the shader editor's
  parameters | ai), so the bindings table fills up beside it; a pad grid is found by its **corners** (top left, top
  right, bottom left), the rest worked out, then one check press
- a third chat of the same engine (ai_tab.rs `Which::Midi`, midi_ai.rs): the connection of config → ai, the model and
  effort of the ai tab, "ask before changes" for set_bindings / remove_bindings, undo per change (the profile's bindings
  before). Every user message starts with a [device: …] line: the selected device, its profile, LEDs or not, the
  prepare grid size (slots count top-down per column)
- tools: device, listen, bindings, set_bindings, remove_bindings, addresses, led_test. The system prompt: never trust
  memory for note / cc numbers or LED values, ask for one control and listen in the same answer; modes by the control
  (pad: trigger / toggle / momentary, fader / knob: absolute, encoder: relative); LED colors found with led_test and the
  user's eyes; videoping's colors (layers blue / green / orange, plum, red)
- `listen` waits over frames: the device's messages are **captured, not applied** (midi.rs Capture: a pad bound to
  blackout does not black out the show while it is being found); it ends 0.8 s after the last message (a fader move is
  one stream), at most 10 s after the first, or after 20 s (max 60) without any; the chat shows a plum "listening …"
  bar like the learn bar. Its result is grouped per control: a pad's press / release and velocity, a fader's value
  range, encoder-like values (1 / 127, 63 / 65), a cc button (127 / 0)
- set_bindings: mode and feedback may be left out, then they follow the address (like learn: toggle address = toggle,
  range on a cc = absolute + range feedback, else trigger with onoff 0 / 127); a binding of the same control is
  replaced; ranges on a pad and choices are refused; addresses must exist or be layer / slot / effect addresses that may
  come ("not there right now" in the answer); the first write makes the profile, named after the device
- led_test: sends the values and pauses that device's feedback (1-30 s, default 10), then the state is drawn again
- not with local Claude Code (it can not listen: the tools would have to go through MCP): the chat says so
- self-test VIDEOPING_SELFTEST_MIDIAI with scripts/ai-mock-midi.py: three corners, LED test, 4 bindings (slot pad =
  trigger, blackout = toggle, fader = absolute by default), the check press on the blackout pad: blackout stayed off;
  the test color arrived and the state came back after the hold. A bug found on the way: the ai tab's own self-test
  cleared the mock url after 4 s, so a later chat went to the real server (a 401 with the dummy key, nothing billed):
  it no longer runs in the midi ai test
- fixed with it: the bindings table's address field stayed as narrow as the "target" header when the table started
  empty (learn by hand too): egui sizes grid columns from the frames before; the field has a fixed width now

## HAP writing: REC and bake — decided + built 2026-12-26 (steps 3 and 4 of ideas.md "GPU codecs")
- one setting for all recordings (the maker): config tab → recording → format **mp4** (H.264, the default) or
  **HAP**. In HAP, REC writes HAP (DXT1: the output is opaque) and a bake writes **HAP Alpha** (DXT5, no "over
  black" step: the slot's transparency stays); file names end in .mov
- no encoder exists for it: a shader (gfx.rs DXT_FS) makes the DXT blocks, one fragment per 4x4 block into an
  RG32UI / RGBA32UI target (the block's bytes as little-endian words, block rows from the top). Endpoints: the
  bounding box inset by 1/16 (van Waveren, "Real-Time DXT Compression"), each pixel the nearest of the 4 colors;
  alpha: min / max, 8 levels. Sizes need not be multiples of 4 (the edge repeats)
- readback: the async PBO path of REC / bake (RG_INTEGER / RGBA_INTEGER); 1 or 2 MB per 1080p frame
- hapwrite.rs: a writer thread packs (snappy, raw when that is not smaller) and writes; the render thread only
  hands the blocks over (queue of 8: live REC drops a frame when it is full, bake waits)
- **our own .mov writer**: GStreamer's qtmux refuses HAP caps (not-negotiated, tried). ftyp, a reserved space
  for the index (moov) at the start, mdat with a 64-bit size; the index (co64 offsets, stts from the frame
  numbers: a dropped frame makes the one before it longer) is rewritten into the reserved space every 2 s with
  the mdat size, so a file cut off by a crash plays up to that point (checked: a self-test killed mid-recording
  left 12 of 20 s, playable). The space holds an hour (12 bytes per frame); after that the index is written at
  the end on stop and the reserved space becomes one free box
- REC in HAP needs no hardware encoder (REC stays available without NVENC / VA-API)
- measured (Intel Iris Xe, 1080p60 output): REC GPU 0.58 ms per frame (blocks + readback), CPU 0.29 ms on the
  render thread; whole process over 10 s of REC: HAP 7.0 s CPU, mp4 6.8 s, without REC 5.6 s; a still picture
  recorded in HAP vs in H.264 from the same output: 2-3 of 255 apart, no visible blocks; 20 s of that picture:
  HAP 110 MB, H.264 24 MB. A 2 s HAP Alpha bake of a transparent generator: alpha 0 / 255 as drawn (83 % / 17 %),
  27 MB. The files: ffprobe / ffmpeg read them (Hap1 / Hap5), and they play in videoping with the whole
  transport (transport_test)

## DXV playback — decided + built 2026-12-28 (step 1 of ideas.md "DXV reading")
- the maker: only reading DXV (Resolume libraries), never writing it; longer test files from the maker
- DXV3 normal quality (DXT1, DXT5 with alpha) and the old DXV (LZF or raw) play like HAP: qtdemux gives
  `video/x-gst-fourcc-DXD3` / `-DXDI`, the appsink takes them (HAP_CAPS), dxv.rs unpacks a frame on the streaming
  thread into DXT blocks, the GPU decodes them. DXV3 high quality (YCG6, YG10: YCoCg 4:2:0) says "DXV3 high
  quality is not supported yet" in the slot: parked (the maker: exotic; none of 8 downloaded clips was HQ)
- no public spec: dxv.rs follows ffmpeg's libavcodec/dxv.c (LGPL-2.1+, named in the file). Its frame header
  (tag, version, raw flag, size; the old one: 24-bit size + type byte), its back references (2-bit ops, a
  32-bit element at a time), LZF. Coded size: width aligned to 16, height to 4; for a width that is no multiple of
  16 the block rows are cut to the texture's width
- **DXV's "DXT5" is premultiplied** (ffmpeg decodes it as DXT4): the blit makes it straight (BLIT_FS `color` 4:
  rgb / a), so its transparency mixes like HAP Alpha's
- **ffmpeg before 7.0 is no reference**: 6.1 (Pop!_OS 24.04) decodes DXV wrongly, a DXT5 back reference at
  8 + n instead of 8 + 4n elements (wrong alpha halves) and its DXT5 as straight alpha (too dark half-transparent
  edges); fixed in 7.0. Our first comparison against 6.1 failed on the maker's clip for exactly that; ffmpeg's
  own single-frame test files did not show it (they never use that op / no half transparency)
- checked: the unit test `dxv_matches_ffmpeg` (ignored by default; a folder of files, ffmpeg >= 7 from
  VIDEOPING_FFMPEG_DIR) decodes every frame, then the blocks with ffmpeg's own formula, against
  `ffmpeg -pix_fmt rgba`: **bit-exact** for ffmpeg's test files (fate-suite.ffmpeg.org/dxv/: dxv-na, dxv-wa,
  dxv3-nqna, dxv3-nqwa) and every frame of three clips of the maker: DXV3 with alpha 1080p60 (480 frames) and
  960x540 30 fps (366, a third of it fully transparent), DXV3 without alpha 720p 12 fps (135) and 4K 30 fps
  (150; the test reads ffmpeg's frames one by one, 33 MB each), and two shop clips (AVLoops: DXV3 1080p without,
  720p with alpha). In videoping, the
  first frame over black vs ffmpeg 7.1's: 0.029 of 255 on average, at most 2 (with alpha), 0.228, at most 1
  (without; GPU rounding).
  transport_test on it: forward and backward at full rate, bounce, bpm, once. Damaged frames: a unit test with
  thousands of random frames, errors and never a panic
- cost: three layers of that clip at 1080p60 = ~73 % of one core in all (an empty session subtracted; HAP 24-59 %,
  H.264 189 %); every layer delivers 60 of 60 fps. More than HAP: DXV's packing is unpacked element by element
- 4K (the maker's 3840x2160 30 fps DXV3): plays at 30 of 30 fps, forward and backward at full rate, ~44 % of a
  core for the unpacking (the same clip as HAP: ~30 %). But the whole app falls from ~57 to ~38 fps (as HAP: 34):
  not DXV, the upload of 4 MB of blocks a frame on the render thread (Intel Iris Xe; ideas.md)
- the resource meter: "DXV3" / "DXV3 Alpha" / "DXV" / "DXV Alpha" (GPU)
- found on the way: a clip shorter than 40 ms with its in point past 0 made the player panic (clamp with
  min > max): the limiters' 40 ms minimum now stops at the end

## HAP playback — decided + built 2026-12-26 (step 1 of ideas.md "GPU codecs")
- HAP and HAP Alpha clips (.mov) play: the frames go to the GPU still compressed (DXT1 / DXT5) and the GPU
  decodes them when sampling; HAP Q, HAP Q Alpha, HAP R and alpha-only files get the slot error "… is not
  supported yet" (steps 2 and later)
- no decoder element: playbin stops autoplugging where the sink takes the caps, so the appsink takes RGBA *or*
  `video/x-gst-fourcc-Hap1|Hap5|HapY|HapM|Hap7|HapA` and qtdemux's packets arrive as they are. The whole
  transport (rate seeks, backward, bounce, jumpcut, bpm speed, limiters) stays the same code; examples/
  transport_test passes on HAP files. Every HAP frame is a key frame: backward and scrubbing are cheap
- hap.rs unpacks a frame on GStreamer's streaming thread: section headers (4 or 8 bytes), no compressor /
  snappy (crate `snap`, the only new dependency) / chunked frames (decode instructions; several chunks on
  several threads), multiple-texture frames (HAP Q Alpha, parsed already). Damaged frames are errors, never a
  huge allocation (a snappy length is checked against the texture size)
- upload: `UploadTex::upload_compressed`, glCompressedTex(Sub)Image2D with S3TC (Mesa and NVIDIA have it); the
  texture remembers its format, an RGBA clip after a HAP one reallocates it. Then the usual blit into the
  source target, so effects, mixer, thumbnails, bake see a normal texture
- **clips keep their alpha** (blit mode `Alpha::Keep` for the clip source, before: alpha dropped): a HAP Alpha
  clip is transparent on its layer; opaque clips come with alpha 255 (videoconvert), so nothing changes for them
- the resource meter's decoder: "HAP (GPU)" / "HAP Alpha (GPU)", counted as hardware (light)
- step 2, built 2026-12-26: **HAP Q and HAP Q Alpha**. The scaled YCoCg goes up as DXT5, HAP Q Alpha's alpha
  plane as BC4 (GL_COMPRESSED_RED_RGTC1, core GL 3.0) into a second texture of the UploadTex; the blit into the
  source converts (BLIT_FS `color` 1 / 2, Vidvox's ScaledCoCgYToRGBA, alpha from the plane), no extra pass.
  Measured: HAP Q vs the source picture ~1.5 of 255, vs ffmpeg's own decode 1.4; three 1080p60 HAP Q layers:
  videoping 63 % of one core. ffmpeg writes no HAP Q Alpha and refused the test file built for it
  (scratch script: HAP Q frames + a BC4 alpha gradient in a 0x0D multiple-texture section, a minimal .mov); in
  videoping its alpha arrives as built (0 left .. 255 right, per 4-pixel block). Left: HAP R (BC7)
- checked against ffmpeg's own HAP test files (fate-suite.ffmpeg.org/hap/: HAP, HAP Alpha, HAP Q with 1 and 12
  chunks, HAP Q Alpha without snappy / 1 chunk / 16 chunks, alpha only; 640x480, 127x71, 128x72, so also sizes
  that are no multiple of 4): each within 0.02-0.65 of 255 of ffmpeg's decode (over black, scaled the same way).
  ffmpeg's HAP Q Alpha frames have the same layout as the scratch test file (a 0x0D section: YCoCg, then BC4),
  so ffmpeg's refusal of that one was its own quirk
- alpha-only HAP (HapA, a matte in BC4) plays too (the same day): uploaded as RGTC1 into the color texture,
  shown as grey (BLIT_FS `color` 3), white = opaque, for a layer with luma key
- found with a real Resolume HAP clip (the maker's 6028-…-Reso3CircHAP.mov: chunked frames, a pcm sound track and
  a timecode track): it decodes right (a frame matches ffmpeg's decode within 0.2 of 255), but its transport stood
  still. Not HAP: **every clip with a sound track** had it (an H.264 copy too). The audio went to a fakesink
  without sync, ran to its end at once and took the position and EOS with it. Now playbin's flags leave sound
  and subtitles out (`video+deinterlace+soft-colorbalance`): not even decoded; transport_test passes on all of them
- open: that Resolume file plays backward at ~14 of 30 fps (41 of 90 frames in the test); the same tracks copied
  by ffmpeg (`-c copy`) play backward at full rate, so it is the file's layout (how its data is interleaved),
  which makes qtdemux's reverse playback jump around
- measured (Intel Iris Xe laptop, 1080p60 testsrc2, three layers): the whole of videoping 24-59 % of one core
  with HAP, 189 % with the same clip as H.264; output 58 of 60 fps; 1280x720 HAP vs the source picture: mean
  difference ~1 of 255 per channel (DXT); HAP Alpha over black matches the source's alpha (except at block
  edges with sharp color changes)

## effect order: ↑ ↓ — decided + built 2026-12-21
- the maker: the effects get arrow up and arrow down, as the layers in the mixer; in every effect row after
  the on / off checkbox (instance effects and output effects); one place per click, nothing at the ends;
  dragging the ≡ handle still works
- self-test VIDEOPING_SELFTEST_FXMOVE=1 (real clicks)

## contrast — decided + built 2026-12-20
- the maker (2026-12-18): the darkest text should be a bit brighter, everywhere; or an option "contrast" for the
  text and the background / button greys together; both built
- every grey the ui paints itself goes through `widgets::gray(v)` (about 50 places: app.rs, widgets.rs, the
  tabs); egui's own greys (panels, text, weak text, buttons, separators) are set in `widgets::apply_contrast`
- normal (the default), a step brighter than before: the weak text (hints, notes, counts; egui draws it as the
  text at 60 %, ~84 on the panel grey 18, 2.5 : 1) is now 128 (4.7 : 1, WCAG AA for small text); the finder's
  counts 110 / 120 → 130 / 135, the shader editor's comments 110 → 125 and line numbers 90 → 115
- high (config tab → videoping → display → contrast: normal / high): the foreground greys (75 and up: text,
  icons, lines, outlines) move 40 % of the way to white (text 140 → 205, weak text 170, 8 : 1); panels darker
  (18 → 12), buttons lighter (50 → 62), separators and frames lighter (60 → 100); for bright rooms and tired eyes
- the colors stay: the layer colors, plum for selected, red for errors never go through it
- applied at once, no restart; saved in the config (`high_contrast`), not in the session
- self-test: VIDEOPING_SELFTEST_CONTRAST=high

## config tab — decided + built 2026-12-20
- the maker: the ui was too cluttered with the settings, and the foldouts are against the concept (top: "reduce
  ui-clutter … foldout/tabs only when absolutely needed"); settings are set up before a show, not played, so they
  get a tab of their own and the playing tabs lose their foldouts
- the tabs by use: live · shader editor · ai (the show), then, after a divider (spaced like the others in the top bar): projection mapping · midi
  mapping · config (the setup); a hover on each says which (before: live · projection mapping · shader editor ·
  midi mapping · ai)
- nothing folds in it; columns by the window width (3 above ~1150 px, 2 above ~760, else 1), scrolls when needed:
  - output (saved with the session): the output options, all of them, fullscreen and screen included (the maker:
    they are set up before the show, so no shortcut stays in the live tab)
  - videoping (the same for every session): the general config (display with the prepare grid size, recording,
    audio, MCP)
  - finder (saved with the session): the finder folders (before: a foldout "folders" in the finder)
  - ai: the connection (provider, key, url; local Claude Code: the servers of other folders) — the maker chose
    "connection only": model, effort, ask before changes and images stay in the ai tab, changed during a show;
    the ai tab's top row names the provider, a click leads to the config tab
- each column header says where it is kept ("saved with the session" / "the same for every session")
- no undo of its own (like the ai tab): an output option or finder folder changed there is part of the session,
  so the live tab's undo still takes it back
- help in the config tab opens the manual at "the config tab"
- the self-test VIDEOPING_SELFTEST_CONFIG (fold the settings open) is gone: VIDEOPING_SELFTEST_TAB=config;
  screenshot website/img/config.png
- the foldouts left: an effect's "other parameters" (the favorites concept) and the midi tab's "what the addresses
  mean" (help)

## settings layout (output options, general config)
- decided 2026-11-21: both are made of titled groups (thin frame, small grey title), labels in one column, controls aligned
  - output options: picture (resolution, frame rate) · screen (screen, connected, output window, fullscreen) · NDI (send + status, name, library folder) · GPU (renders on, NVIDIA)
  - general config: display (resource meters) · recording (folder, add to finder) · audio (input, device, channel, gain, level; see "audio") · MCP (server + status, port, read only, connect command)
- "NDI sending" is grey, not green (colors belong to the layers); errors stay red

## general config
- placed in the config tab, column "videoping" (until 2026-12-20: folded in column 2, below the output options)
- settings of the program itself, not of a session: own file `~/.config/videoping/config.json`; save / load / new do not change it
- resource meters on/off (default on): to compare the overhead or switch them off for a show
- recording folder (empty = `~/Videos/videoping`); "add to finder" adds it to the finder folders, so recordings can be dropped onto a slot

## output preview
- main output preview at the top of column 4, always visible (does not scroll away)

# control: one registry for midi, mcp (and osc)

decided 2026-11-21: midi and mcp are two front ends to the same thing, so there is one shared base:

- control registry (src/control.rs): every controllable thing has a stable address, a kind and can be read and set
  - kinds: trigger (may still read a state, e.g. "is selected"), toggle, range (min..max, maybe whole numbers), choice; some addresses are read only
  - numbers in addresses count from 1, like the ui
  - addresses: /master/blackout|freeze|brightness, /bpm (+ /bpm/tap|half|double|auto|one), /record, /page, /layer/N/select|active|mix|mixtype|r|g|b|unload, /slot/N/load|select|state, /slot/N/fx/K/active|mix|mixtype|param/P, /slot/N/param/P (generator), /out/fx/K/...
  - instances are addressed by their slot (decided 2026-11-21, was an internal instance id): /slot/9/... = slot 9 as in the grid (top-down per column, page 2 starts at 33); a binding to a slot controls whatever is in that slot
  - parameters are addressed by number (decided 2026-11-21, was the isf input name): /param/3 = the 3rd parameter, counted top-down like the parameter list in the ui (isf header order, image inputs left out); the names change constantly while shaders are developed, the number fits every shader and the twister ("the n-th parameter"); colors and events keep their number but are not controllable yet
  - aliases: /layer/N/fx/K/... and /layer/N/param/P reach whatever plays in layer N (the bhoreal effect pads); /page/slot/N/... = slot N of the page shown (the bhoreal follows the page)
  - every address has a description in words ("slot 9 (testclip) · gameboy-camera · Kontrast"), shown in the midi mapping tab
  - parameters: float / long -> range from the isf header (long rounded), bool -> toggle, point2D -> /x and /y
  - set clamps to the range; brightness up during blackout ends it (like the slider); tap and record go through the app like the buttons
  - change notifications: a snapshot of all values, diffed against the last one -> what changed, also by mouse (needed for led feedback and mcp)
- on top of it, in this order:
  1. registry (done)
  2. midi: bhoreal as a fixed preset with led feedback (below)
  3. mcp server inside videoping — built 2026-11-21:
     - transport: mcp "streamable http" on 127.0.0.1 only, port 7466 (general config); plain json answers, no event stream; requests from a foreign web page (Origin header) are refused
     - connect claude code once: `claude mcp add --transport http videoping http://127.0.0.1:7466/mcp`
     - tools: state (overview: mixer, master, bpm, slots with effects, output effects, fps, gpu), list_addresses (address, kind, meaning; filter), get, set (number / true-false / choice; triggers without value), list_files (finder: clip / generator / effect / ndi), load_file (into a slot, default the first free one), add_effect (on a slot's instance or the output), frame (png of the output, the preview or a slot; width default 640), shader_errors, shader_info (a shader's parameters in videoping's numbering)
     - tool calls are answered by the app at the next frame (frames are read on the gpu: scaled down, one small read)
     - every change shows in the status line ("mcp: /layer/1/mix = 0.5"); "read only (for shows)" in the general config refuses all changes, reading still works
     - general config: mcp server on/off (default on), port, read only, the claude code command to copy
     - paths given to load_file / add_effect are stored absolute, like the finder does
  4. midifighter twister (midi learn and the "midi mapping" tab are done)
- after the mcp server (decided 2026-11-21):
  - ai tab: a thin chat client inside videoping on the same tools as the mcp server — built 2026-11-22, see "ai tab"
    - provider + model setting (anthropic, openai-compatible incl. local ollama / lm studio); settings and key in the ai tab itself (stored in config.json)
    - every tool call visible (what the ai changed), undo; "ask before applying" for shows; output / preview frames as images when the model supports them
    - caveats: local models are often weak at tool use; the key lives in a config file; every message costs api usage; for playing live the controller stays faster
  - shader editor tab, with ai: write / change isf shaders inside videoping with a live preview (hot reload), the ai sees the output frame and the compile errors — built 2026-11-22, see "shader editor"
- midi must feel instant: input on its own thread, applied at the start of the next video frame, not through the ui
- mcp use cases (most useful first): writing shaders with claude live (hot reload + look at the output frame), preparing sets, asking / debugging (state, resource meters), playing via an agent (least)
- osc: not for now (decided 2026-11-22); the registry would carry it if it comes back

# midi mapping

decided 2026-11-21: generic for any midi controller, edited in the tab "midi mapping"; bhoreal and twister are built-in profiles of the same engine

- engine: knows no devices, only bindings: midi message (channel, note / cc) <-> control registry address
  - modes: trigger (press = fire once), toggle (press = on/off), momentary (on while held), absolute (cc 0-127 -> the address range), relative (endless encoder: +/- steps)
  - feedback to the controller from the registry change notifications (leds show the true state, also after mouse changes): toggle / trigger -> velocity per state, choice -> velocity per value (e.g. slot state empty / loaded / L1 / L2 / L3 -> bhoreal colors), range -> value back as cc (twister rings)
  - relative targets in the registry for controllers: /page/slot/N (slot N of the current page, the bhoreal follows the page), /layer/N/fx/K/... (what is loaded in layer N), /sel/... (the selected instance; /sel/param/#n = its n-th parameter), /fav/N (the N-th favorite slider: output effects, then the selected layer's; see "midi for the favorite parameters")
- profiles: one per controller, picked automatically by midi port name; bhoreal and twister ship built in, editable
  - stored in the general config (~/.config/videoping/midi/<profile>.json), not in the session: a controller mapping is setup, like the output options
  - decided 2026-11-21: saved automatically (0.5 s after the last change and on quit), no save button, nothing is lost
  - all files in the folder are loaded at start; a file with the name of a built-in replaces it
  - profile bar in the tab: name (rename: type + Enter; built-ins keep their name), new (empty, for the selected device), duplicate (a copy not matched to any device yet), delete (asks "really delete?"; built-ins can not be deleted), built-in (back to the original, removes your file)
  - choosing a profile for a device in the dropdown moves the device name to that profile (one profile per device name), so it is picked automatically next time; switching between variants (Bhoreal / Bhoreal club) = the dropdown
  - import / export: later; the files are plain json in the folder shown in the tab
- tab "midi mapping":
  - devices: midi inputs / outputs (alsa), on/off, profile, activity light, monitor of the last incoming messages
  - bindings of the selected device: control, mode, target address, feedback
  - addresses: the registry as a searchable tree; choose an address, "learn", move a control -> binding created
- order: 1. engine + bhoreal profile with leds (playable) — done 2. the tab with bindings table and learn — done 3. twister profile
- the tab as built (2026-11-21):
  - top bar: "live" and "midi mapping" switch the tab; the output keeps rendering in every tab
  - left: every midi input (except videoping's own ports and "Midi Through"), activity light, profile per device (dropdown: none / any profile; choosing one makes that profile also match the device name next time), monitor of the last messages
  - middle: the bindings of the selected device's profile: control (channel, note / cc), mode (dropdown), target address (editable; "←" takes the address chosen on the right), feedback (off / on values editable), × to remove; the row of the control just moved lights up in the accent color; above it the profile bar (see profiles)
  - right: the writable addresses (searchable) with their range and their meaning in words; a foldable "what the addresses mean" legend; learn: choose an address, press learn, move a control
  - a target that does not exist right now (no such effect in that layer, empty slot) shows "not there now"; hover on a target shows what it is
  - learn picks the mode from the address: trigger / toggle for buttons, cc on a range -> absolute (fader / knob) or relative (an encoder step: value 1, 63, 65 or 127); a button on a range is refused; a learned control replaces an older binding of the same control
  - a device without profile gets a new one on its first learned control (named after the device), or with "new profile"
  - cc buttons: value 0 counts as release (trigger / toggle / momentary)
- a binding can read its feedback from another address than it triggers (a slot pad triggers /page/slot/N/load, its color comes from /page/slot/N/state)

## bhoreal (8x8 led-pushbuttons)

8 vertical columns, 8 pads each (LED shows state):

| column | 8 pads (top-down) |
|---|---|
| 1 | select mixer-layer 1-3, activate/deactivate mixer-layer 1-3, global blackout, record |
| 2-5 | select instance in the prepare lane = load it into the selected mixer-layer (4x8 = 32 instances) |
| 6-8, rows 1-4 | activate/deactivate effects 1-4 of the clip in mixer-layer 1 / 2 / 3 (effects 5-16 have no pad) |
| 6, rows 5-8 | activate/deactivate output effects 1-4 |
| 7-8, rows 5-8 | free (8 pads) |

- protocol (firmware bhoreal_slim_midi, docs table): pads send note on channel 1, note 0..63, press velocity 64, release velocity 0 (note on); leds: note on, velocity = hue on the firmware color wheel (velocity × 8 -> red -> green -> blue -> red), velocity 0 = off; the usb port name is "Arduino Leonardo" according to the docs
  - orientation: played with the usb cable at the top right
  - the device can present itself turned by 180° with the cable in the same place (seen 2026-11-21 vs 2026-11-22; a hobby device): so the profile does not rely on a fixed numbering (decided 2026-11-22)
    - bindings use the pads as you see them (row × 8 + column from the top left); the profile's grid (size 8, orientation: one of 8 placements, 4 rotations each also mirrored) translates to the device's notes, in and out
    - calibrate in the midi mapping tab: press "calibrate", then the pad next to the usb cable (top right); one corner press is enough, the rotation wins over the mirrored placement; saved with the profile
    - default orientation: turned 180° (as on 2026-11-21: top right = note 56)
    - the monitor shows both: the device note and the pad as you see it
  - pad order (checked on the hardware 2026-11-21, leds and pads alike): with the cable top right the top left pad is note 63, the pad right of it 62, the bottom right pad note 0: note = 63 − (row × 8 + column), column / row from the top left; the usb port shows as "Arduino Leonardo MIDI 1"
    - (a first test gave the opposite corner: the device was held turned by 180° then)
- the leds can only show full brightness, no dimming (changed 2026-11-21, was "bright / dim"): plum (the accent) = "there, but not on"
  - layer colors as hue: layer 1 = #1B6898 (blue, velocity 72), layer 2 = #388E3C (green, 44), layer 3 = #C8640A (orange, 10), plum = 108
  - column 1: select pad in the layer color when that layer is selected, else off; layer on/off pad in the layer color when on, else off; blackout red when on; record red while recording
  - columns 2-5: slot of the current page: live = color of its layer, loaded but not live = plum, empty = off
  - columns 6-8, rows 1-4: effect pads: active = color of the layer, there but off = plum, no effect = off
  - column 6, rows 5-8: output effects: on = yellow (the output belongs to no layer), there but off = plum, no effect = off
- every attached controller is cleared completely on connect (startup, plugging in), when its profile changes, and on quit (decided 2026-11-21), also controllers without a profile: notes 0..127 and ccs 0..127 on channel 1 set to 0, plus every bound control on its own channel
  - a profile can limit it (clear_notes / clear_ccs): bhoreal = notes 0..63 only (its firmware does not range-check higher notes), no ccs; twister = ccs 0..63 (the rings of all 4 banks, also encoders without a binding), no notes
- built-in profile "Bhoreal" of the generic midi engine (src/midi.rs), picked for ports named "bhoreal" or "leonardo"; tested with a virtual midi port (self-test), not yet with the real device
- global blackout: same as the master button in column 2; bottom left = record (REC), decided 2026-11-21 (was freeze; freeze stays in the ui and can go on a free pad via learn)
- more than 32 instances: paging, the bhoreal shows the current page of the prepare grid

## midifighter twister (4x4 rotary encoders)

- protocol (checked on the hardware 2026-11-21): encoders numbered row by row from the top left (top left = cc 0, top right = cc 3, bottom right = cc 15); turning: cc on channel 1, absolute 0..127; pushing: the same cc on channel 2, 127 = pressed, 0 = released; a cc sent to it on channel 1 sets the led ring
- built-in profile "Midi Fighter Twister" (default layout, decided 2026-11-21):
  - column 4, top-down: mix of layer 1, layer 2, layer 3, master brightness (absolute; the led ring shows the value, also after mouse changes, so turning never jumps)
  - columns 1-3 since 0.0.7 (2026-12-13): /fav/1-12, the favorite sliders (output effects, then the selected
    layer's), row by row, push = /fav/N/reset (see "midi for the favorite parameters")
  - columns 1-3 until 0.0.6 (decided + built 2026-11-22): parameters 1-12 of the focus of the selected instance, row by row (top left = 1, row 2 starts with 4), absolute with ring feedback; push (channel 2) = reset that parameter to its isf default
    - focus = the effect opened last (▸ -> ▾) in the selected instance, marked ◎ next to its name; no focus: the generator's own parameters, else effect 1 (runtime only, not saved)
    - registry: /sel/param/N (and /sel/param/N/reset, /sel/fx/K/...) resolve to the selected instance's slot; any .../param/N/reset = back to default
    - switching the focus moves the rings to the new values (feedback), so turning never jumps
- the earlier idea below is what was built (bank 2 not yet):

earlier idea, decided 2026-11-21:
- bank 1: the 16 encoders = the first 16 parameters of the selected effect (or of the selected generator), relative mode
  - push an encoder = reset that parameter to its isf default (same as right click in the ui)
  - led ring = the value
- bank 2: layer mixes and master
- like every profile: editable in the midi mapping tab

# technical

## rendering / isf
- existing isf files are used unchanged (no editing of shaders)
- generator or effect is decided automatically from the isf header (isf standard): an image input named `inputImage` = effect, otherwise generator; the folder a file sits in does not matter
- rendering with OpenGL (rust crate glow), not wgpu: isf shaders in GLSL 1.20 / ES 1.00 style (gl_FragColor, IMG_NORM_PIXEL, TIME, RENDERSIZE) run as they are
- the host provides the standard isf uniforms (TIME, RENDERSIZE, inputImage, ...) plus the non-standard `uInstanceSeed`:
  - one fixed random value per instance (like the ISFBrowser host does), so two instances of the same shader look different
  - a duplicated instance gets a new uInstanceSeed
  - uInstanceSeed is saved, so an instance looks the same after save/load
- parameter LABEL from the isf header is shown in the ui (falls back to NAME)
- bool inputs are shown as the big checkbox (accent color), not as a 0..1 slider; same layout as the sliders: name in the left label column, checkbox where the slider starts
  - bool inputs are declared as `uniform bool`; if a shader then does not compile (it compares them like floats, e.g. `if (uInvert > 0.5)`), it is compiled again with them declared as `float` (0.0 / 1.0), so such shaders still run unchanged
- color inputs and choices (long inputs with VALUES/LABELS): same layout, name in the left label column, control where the slider starts
- one-line parameters (choices, checkboxes, colors) get 5 px more space above and below (2026-12-05, the maker: "too narrow vertically"): a slider takes two lines (bar + play buttons), so the one-line rows sat too close to their neighbours
- choices of generators and effects are a row of buttons (wrapping onto more lines), the active one in plum: one click
  to any option, no dropdown, no scrolling (decided 2026-11-27; only there: the other dropdowns of the ui, e.g.
  resolution, midi profile and mode, mapping preset, ai model, stay)
- right click on a parameter (its name or its control) resets it to the default of the isf header, as freshly loaded: value, range limits back to MIN..MAX, animation off (pause); works for effect and generator parameters


## resource meters
- on/off in the general config (default on); off hides the meters, the GPU timing keeps running for the render priority
- shown only while an item is rendered (live, selected, or as preview), nothing for idle slots
- indicator: 3 small bars like a signal meter (1 = light, 2 = medium, 3 = heavy), grey only (colors are reserved for the layers)
  - prepare slots: bottom left of the thumbnail = the whole instance (source + its active effects)
  - effects (clip effects and output effects): next to the effect name = that effect alone
  - hover shows the numbers (GPU ms and % of the frame budget, VRAM, decoder for clips)
- REC (while recording): meter next to time and size: GPU time of the NV12 conversion + readback, CPU time of the copy to the encoder, and the encoder queue (nearly full = heavy: the encoder does not keep up, frames get dropped)
- top bar, next to the fps counter: "GPU x ms · VRAM x MB · CPU x %" (hover: RAM, cores, on NVIDIA the GPU memory of all programs)
- level = the highest of:
  - GPU time relative to the frame budget (1000 / fps ms): < 15 % light, < 40 % medium, else heavy
  - own VRAM of the item: < 64 MB light, < 256 MB medium, else heavy
  - clips: decoding. hardware decoder = light; software decoder by pixel rate (< 95 Mpx/s light, < 380 Mpx/s medium, else heavy, 1080p30 ≈ 62 Mpx/s); heavy when the decoder does not keep up (delivers < 85 % of the frames it should)
- how it is measured (must not add noticeable load itself):
  - GPU: OpenGL `TIME_ELAPSED` queries around each source and each effect, read back a few frames later without waiting; only every 8th video frame (each query costs CPU in the driver: measuring every frame cost ~1.2 ms per frame on Intel/Mesa, every 8th frame is not measurable any more)
  - VRAM: bookkeeping of the frame buffers videoping allocates (no GPU call); total GPU memory only on NVIDIA (GL_NVX_gpu_memory_info)
  - CPU / RAM: `/proc/self` once per second, for the whole program (CPU per clip cannot be separated reliably, so clips show their decoding instead)


## render priority (main mix first)
- every video frame: 1. live instances (in the layers), 2. main mix (mixer, output effects, master, NDI, REC), 3. only then prepare work
- prepare work = the selected instance when it is not live, the finder preview, thumbnails of slots that never rendered
- prepare work runs at a reduced rate, chosen from the main mix's GPU time per frame (resource meter timing):
  - < 60 % of the frame budget: half the output rate (60 -> 30 fps)
  - < 80 %: a quarter, < 95 %: an eighth, above: paused until the main mix recovers
  - a dropped frame in the last 2 s counts as "tight" (at least a quarter) only when videoping's own GPU load is above 50 % of the budget (on Wayland the compositor alone can drop frames, pausing the preview would not help)
  - slower at once, faster again only after 2 s of calm
- thumbnails of newly loaded slots: one per prepare frame, only without pressure (no burst after loading a session)
- every instance has its own clock: animations, generator TIME and jumpcut beats run in real time also at the lower rate, nothing jumps when an instance goes live
- unchanged on purpose: resolution (a preview looks exactly like it will live, feedback buffers continue when it goes live) and clip decoding (prepare clips keep playing)
- the prepare detail header shows the rate when the instance is not live: "prepare 30 fps" or "paused: main mix has priority" (grey; hover: GPU time of the main mix)
- the GPU timing always runs (also with the resource meters hidden), its cost is not measurable
- measured (Intel Iris Xe, live clip with rutt-etra, fractal-terrain selected in prepare, 8 ms GPU per render): main output 37 fps with priority = the same as without the prepare generator; before (prepare every frame): 30 fps


## recording
- goal: a recording plays again in videoping as a clip, with all transport modes (backward, bounce, jumpcut, scrubbing)
- format: H.264 in .mp4, output resolution and frame rate, no audio
  - keyframe every fps / 4 frames (8..15), no B-frames: backward play, jumpcut and scrubbing stay smooth
  - bitrate 40 Mbit/s at 1080p60, scaled by pixel rate (min 8 Mbit/s); about 300 MB per minute at 1080p60
  - BT.709, frames stamped by frame number (constant frame rate, stays in real time when frames are dropped)
- hardware encoder only (low CPU): NVIDIA NVENC (nvcudah264enc), else Intel / AMD VA-API (vah264lpenc, vaapih264enc); tested once at program start in the background; no software fallback (x264 would cost more than a CPU core)
- RGBA -> NV12 conversion in a shader on the GPU, async readback through two PBOs (like NDI), the render thread never waits
- crash-safe: index space for 1 hour reserved at the start of the file, updated every 2 s; after a crash the file plays up to the last update (tested: killed after 7 s, plays 6 s); longer recordings are finished normally on stop
- measured (1080p, Intel Iris Xe + NVENC): about 8 % of one CPU core (~1.6 ms per frame)

## ai tab — built 2026-11-22
- a chat inside videoping (top-level tab "ai") on the same tools as the mcp server (state, list_addresses, get, set, list_files, load_file, add_effect, frame, shader_errors, shader_info); system prompt = the mcp instructions + "be short, act with the tools, say in one line what you changed"
- providers: Anthropic Messages API (raw HTTP with ureq, API version 2026-10-21) and OpenAI-compatible chat completions (OpenAI, Ollama, LM Studio: own url)
  - anthropic: model default claude-opus-5-5 (▾ menu: opus 5.5, sonnet 5.5, haiku 5.5, fable 5.1, or type any), effort low / medium / high (default low: live use wants fast answers), adaptive thinking (model default), the assistant content goes back unchanged (thinking blocks), top-level prompt caching, server-side refusal fallback ("default") on the models that have it, max_tokens 16000, no streaming (answers are short; "thinking … n s" while waiting)
  - openai-compatible: tools as functions; tool results as tool messages, images as a following user message
- settings in the tab (stored in config.json, which is written with mode 0600 because of the keys): provider, model, key (password field, "show"), url (empty = official), ask before changes, images
  - key: paste (clipboard: eframe feature "clipboard" was missing, so paste worked in no text field; fixed 2026-11-22), "get a key" link to the Anthropic console, empty field = env ANTHROPIC_API_KEY / OPENAI_API_KEY (the hint shows "from ...")
  - not possible: the Claude Code / claude.ai subscription login — that is for Anthropic's own apps; videoping needs an API key (billed per use in the console); since 2026-12-18 the provider "local Claude Code" runs the chat in the user's own Claude Code instead (see "Claude Code in the ai tab")
- every tool call is a line in the chat: name, arguments, result (4 lines, hover for all), the image of `frame` as a thumbnail; `set` has undo (the value before; the model is told with the next message)
- "ask before changes" (default off): set / load_file / add_effect wait for apply / skip / apply all; reading tools never wait
- the mcp "read only" setting does not apply to the ai tab (it is for clients from outside); status line shows "ai: ..." for its changes
- requests in a worker thread; tool calls at a frame (they need the gpu for `frame`); the loop runs on in other tabs; at most 25 tool rounds per message; stop answers open calls with "stopped by the user"
- not saved: a new start or "new chat" = a new conversation; switching provider starts a new conversation (other message format)
- token count of the chat at the bottom right (input incl. cached)
- self-test: VIDEOPING_SELFTEST_AI=<url of a mock server> (scratchpad mock: answers set + frame, then text) checks the whole loop without api cost
- not built (in ideas.md: "streaming answers in the ai chats", "more for the ai tab"): streaming, a cheaper model for quick questions; images from the prepare preview / slots: built (the frame tool's source: output, preview, editor, "slot N")

## Claude Code in the ai tab — decided + built 2026-12-18
- the maker: "i want to have claude option" (parked before as "Claude Code as a provider in the ai tab"): a third
  provider "local Claude Code" next to Anthropic and OpenAI-compatible; other programs come into the same chat through the
  MCP servers the user added to Claude Code, and it runs on the user's Claude Code login (no API key in videoping;
  the subscription login is for Anthropic's own apps, and Claude Code is one)
- videoping starts `claude -p --input-format stream-json --output-format stream-json --verbose` and keeps it running
  for the conversation (claude_code.rs); a reader thread turns each JSON line into events; the app picks them up at
  a frame (cc_poll in ai_tab.rs)
  - `--tools ""`: none of its own tools (no shell, no file edits, no web): only MCP tools
  - `--mcp-config`: videoping's own server (http://127.0.0.1:<port>/mcp) is added, so it works without
    `claude mcp add`; the user's servers for all folders (`-s user`) and claude.ai connectors come along
  - servers added for one folder (`claude mcp add` without -s, the default) do not (it runs in its own folder):
    the maker tested 2026-12-18, his deckcraft / vectorcraft were missing; "servers (n) ▾" in the second row (since 2026-12-20: config tab → ai, "other folders (n) ▾") lists
    them (from ~/.claude.json: name, the folder; read at most every 5 s, never in the self-test), ticked ones
    (config ai_cc_servers) are added to its MCP config; another choice starts it again with --resume
  - the MCP config goes in a file (mode 0600, in its folder: mcp.json), not on the command line: server settings
    may hold keys, and arguments are visible to every user of the machine
  - `/mcp` typed in the chat: videoping lists the servers by name and status (from its start); Claude Code itself
    only counts them in this mode ("5 MCP server(s): 3 connected …", a system/local_command message, which is now
    shown as a note, like the output of other commands)
  - `--permission-prompt-tool stdio`: every tool it wants asks videoping (`can_use_tool` control requests, checked
    in Claude Code 2.1.317); videoping's tools follow "ask before changes" (reading never waits); tools of other
    programs always wait for apply / skip / apply all (they can do anything); skip = deny with "the user did not
    apply this change"
  - `--system-prompt`: the MCP instructions + the chat text + a line about other programs' tools (instead of Claude
    Code's coding prompt)
  - `--model` (empty = Claude Code's default; ▾ opus, sonnet, haiku, fable), `--effort` (the ai tab's low / medium /
    high); another model or effort starts it again with `--resume <session>` (the conversation goes on)
  - runs in its own folder ~/.local/share/videoping/claude-code (its sessions are kept per folder; no CLAUDE.md of
    a project); the self-test uses its own folder
  - found in PATH, ~/.local/bin, ~/.claude/local, ~/.npm-global/bin, nvm's node folders, /usr/local/bin (a desktop
    launcher's PATH often lacks them); the choice is greyed out when it is not installed
- needs the MCP server on (the chat says so otherwise); it is an MCP client like any other: "read only" applies
- the chat: its text, every tool call with its result and image (frame), undo for videoping's `set` (the value is
  read when the call is announced, before it runs), a note at the start "Claude Code · model · MCP servers: …",
  tokens from its result; stop = an interrupt request (the session stays), new chat = the process ends
- the ai tab's second row for it: "uses your Claude Code login · no shell or file tools · tools of other programs
  always ask", ask before changes; no key, url or images (it decides about images itself)
- the shader editor's ai stays with Anthropic / OpenAI-compatible (its tools are inside the editor, not on MCP):
  with Claude Code chosen it says so
- self-test: VIDEOPING_SELFTEST_CLAUDE=scripts/claude-mock.py with VIDEOPING_SELFTEST_MCP=<port> (a stand-in that
  speaks the same protocol: another program's tool skipped, videoping's `set` through the MCP server; nothing goes
  to Anthropic); unit test of the event parsing

## videopong (videopong.net clips in the finder) — decided + built 2026-11-22
- like the Resolume plugin ../ffgl/source/plugins/VideoPong: the public JSON API https://www.videopong.net/api (no key): /clip/search/<query>/<offset>/<count> (count max 50), /clip/random/<n>; answer {status: {error, errorstring}, data: [[clip, user], ...], count}; clip: id, title, duration, framerate, resolution, license, url_thumb (jpg), url_preview_mp4, url_videopong; user: name
- only the public preview mp4 (480x360 H.264): the full-quality download (url_download) needs a videopong login -> later, if wanted; checked 2026-11-24: the preview is 480x360 for every original (640x480, 1280x720, 1920x1080); said on the website, in the README and the manual (decided 2026-11-24)
- finder: a 5th category "videopong.net" (named so 2026-11-22) in the accordion: search field (Enter) + "random"; results 50 at a time, "more" loads the next 50; each row: thumbnail, title, duration, original resolution, author, license; ✓ = downloaded
- click = download (if needed) + finder preview; double click = download + first free slot; drag onto a slot = download + into that slot (status line shows the download); a downloaded clip is a normal mp4 (same as a finder clip)
- clips cached in ~/Videos/videopong/<title> [<id>].mp4 (visible, reusable, sessions find them offline); with the first download (any download, also an already cached one used again) the folder is added to the finder folders (2026-11-22), so the downloads also appear under "clips"; thumbnails cached in ~/.cache/videoping/videopong-thumbs/
- network in background threads (search, 4 thumbnail workers, downloads with progress); the ui never waits
- built: src/videopong.rs (ureq + image/jpeg for the thumbnails, 160x120 max), finder category FileKind::Videopong, Drag::Videopong (downloaded on drop), instance name = the title (without " [id]"); a global "search all" never switches to videopong (its count is the result list, not hits)
- self-test: VIDEOPING_SELFTEST_VP=<query> (real network: search, thumbnails, first clip into slot 3)
- later (open): login for the full-quality download; MCP / ai tools to search and load videopong clips (both in ideas.md)

## mapping (projection mapping) — decided + built 2026-11-22
- scope: 1 slices (an input rectangle of the composition placed on the output with a corner pin), 2 masks (polygons that black out parts of the output, soft edge, invertible), 3 test grid; not now: mesh warp, soft-edge blending, per-slice on/off / dimming, several mapped outputs
- applied at the very end, after master, to the screen output (fullscreen window); output options "mapping also on NDI" and "mapping also on the recording" (default off: NDI and the recording stay the clean composition)
- presets: a mapping belongs to a venue, not to a set: named presets in ~/.config/videoping/mapping/<name>.json (like the midi profiles), saved by themselves; the session only stores which preset is active and whether the mapping is on
- tab "projection mapping" (renamed from "mapping" 2026-11-22): preset bar (choose / new / duplicate / rename / delete, mapping on, test grid, also NDI, also recording); list of slices and masks (add, select, rename, delete) with the numbers of the selected one; input view (the composition with the slice rectangles) and output view (the projector image with the slice corners and mask points), handles dragged with the mouse, arrow keys nudge the selected handle (1 px, Shift 10 px); masks: double click on an edge adds a point, right click on a point removes it
- handles (fixed 2026-11-22 after the first test: corners were hard to catch): catch radius 16 px, also outside the view (corners on its border), nearest handle wins (the selected item slightly preferred); cursor: crosshair over a handle, move over an inside, grabbing while dragging; dragging is relative (a handle grabbed beside its point does not jump to the mouse); the last grabbed handle has a white ring + its position in px; arrow keys (read from the raw key events, so nothing else takes them) move it 1 px, Shift 10 px
- the output window shows the mapping live while editing (with the test grid when on); the operator previews (live tab) stay unmapped
- gpu: per slice one pass with a perspective-correct corner pin (homography), per mask one pass that darkens (blending); cheap for a few slices
- coordinates normalized 0..1, origin top left, independent of the output resolution
- built: src/mapping.rs (types, homography, presets: saved 0.5 s after a change and on quit; the self-test uses its own folder), gfx SLICE_FS / MASK_FS (polygon up to 64 points, crossing test + edge distance for the soft edge) / GRID_FS, Renderer::render_output(.., MapFrame) after master into `mapped`; the screen window shows Renderer::screen_tex(); the mapping is also computed while the tab is open and the mapping is off (for its output view), but only shown on the screen when on
- the session stores output.mapping (preset name), mapping_on, map_ndi, map_rec; "new" keeps them (output options)
- self-test: VIDEOPING_SELFTEST_MAP=1|grid (two slices, one corner-pinned, a soft mask; pixel checks outside / inside / in the mask)

## shader editor — built 2026-11-22
- top-level tab "shader editor": code (left), preview + parameters or ai (right), compile result (bottom), file bar (top)
- ways to open a shader: "open ▾" (finder generators + effects, with search), ✎ next to an effect in the effect stack and next to "generator" in the prepare detail, right click on a shader in the finder; "new generator" / "new effect" start from a small working template, the file field gets a free name next to the other shaders of that kind
- save (Ctrl+S) writes the file in the "file" field: another name = a copy; an existing other file is never overwritten; revert = back to the saved text; "•" = unsaved; opening / new with unsaved changes asks (save / discard / cancel)
- live preview without saving: the text goes to a work copy in $XDG_RUNTIME_DIR/videoping-edit/<name>.fs (a custom .vs next to the file is copied along), written 250 ms after the last key and compiled at once (Renderer::reload_shader); the real file and its live uses change only on save (then reloaded at once)
- preview instance (id EDITOR_ID): a generator alone; an effect on a copy of the selected instance (else what plays in a layer), as its last effect; params follow input changes (reconcile_params); rendered only while the tab is open
- parameters of the preview as sliders (with the descriptions from the saved file's header)
- errors: GLSL log lines (NVIDIA "0(N)", Mesa "0:N(") and JSON header errors ("at line N") mapped to file lines (the body starts after "*/"; text before the header counts); red line numbers; click an error = cursor to that line
- code view: monospace 13, line numbers, highlighting in greys + accent (comments, keywords, types, ISF builtins, numbers, JSON strings), no wrapping (scrolls sideways)
- ai (panel "ai" under the preview): its own chat with the provider / model / key of the ai tab; tools get_shader, set_shader (whole file, compiled at once, answers "compiles ✓ — kind, parameters" or the errors by file line), look (the editor preview; waits 3 frames after set_shader so the new shader is rendered), list_shaders, read_shader (finder shaders only, with their .md); system prompt: ISF in videoping (header, builtins, passes), workflow get → set → fix → look, keep the user's inputs, LABEL/MIN/MAX/DEFAULT for new inputs, fast + no hard flashing, answer short
  - it only changes the editor text, never the file; every set_shader has undo (also one that does not compile)
- MCP frame source "editor" (Claude Code can look at the editor preview too)
- self-test: VIDEOPING_SELFTEST_EDIT=<.fs> (error typed in → mapped line, fixed, file untouched); + VIDEOPING_SELFTEST_AI=<mock> = the editor's ai against a mock (get, broken set, fixed set, look)

## prepare grid size — decided + built 2026-12-06
- a global setting (decided by the maker: global, not the output options and not the session): "prepare grid"
  columns x rows in "general config" (display), 1..8 each, default 4 x 8 (the bhoreal's columns 2-5); 8 x 8 for
  Launchpad, APC mini, Push, smaller for small pad boxes; saved in config.json (it belongs to the controller
  setup); no new settings window (the maker chose "general config")
- the slots fit the column as before (the maker's choice): 8 columns = narrower slots (min 24 px), the column can
  be widened by dragging its edge
- slots stay one flat list numbered top-down per column within a page; a new size only changes the page size
  (Session::fit_pages pads the list to whole pages, never drops a slot, clamps the page): no clip is lost, /slot/N
  keeps its clip, /page/slot/N follows the new page size; a loaded session is fitted the same way
- the built-in bhoreal profile stays 4 x 8 (/page/slot/1..32): with another size its pads follow the slot numbers
  of the page, pads past the last slot do nothing
- the size is set before the session is loaded (state::set_grid, a global read by Session::pages, the grid
  drawing, the control registry); unit tests never change it (they run in parallel) and test the re-flow with
  an explicit page size; self-test: VIDEOPING_SELFTEST_GRID=<cols>x<rows> (the self-test never reads the user's
  config), its empty-slot click uses the last slot of the page

## dialogs and windows over the ui — decided + built 2026-12-05
- they stand out (the maker: "popups better seen"): a plum outline (1.5 px), a darker fill and a deep shadow
- dialogs that wait for an answer (quit, new, save as) dim the rest of the ui: black at 70 % (egui's default is
  40 %; the maker: "dimm even more", and "save as" became such a dialog too); Escape or a click outside cancels
- the documentation windows ("?") get the outline but no dimming: they stay open while playing, the ui behind
  them must stay usable
- tooltips and menus keep egui's frame (plum on every hover text would be too much; they sit at what opened them)

## save as (a look as its own shader) — decided + built 2026-12-05
- "save as…" on every effect (header, after ✎) and next to "generator" in the prepare detail: a copy of the shader
  with the current state; named "save as" (the maker: "it simply is more a save as", the same words as the editor),
  not "bookmark"; the idea was "bookmark a look"
- the copy: the current values as the DEFAULTs (other ISF hosts play the look without animation); the DESCRIPTION
  gets "Saved look of <original>.fs." (a copy of a copy replaces that note); under VIDEOPING (isf-extensions.md):
  from, saved (date, time), bpm (shown only: loading never changes the running tempo), anim (only the animated
  inputs: range, play mode, loop, speed), for an effect mix / mix_anim; the favorites come along (also those kept
  in the config for a read-only original); the docs come along (they are in the header); numbers rounded to 4
  decimals; the header text is edited in place (only the DEFAULTs, the DESCRIPTION and the one VIDEOPING line
  change) and checked against the parsed result; the code is never touched
- the look is frozen: fixes to the original are not wanted (the maker: "when i liked a look, i like it exactly
  how it is in this very moment")
- where: next to the original (the maker's choice); when that folder cannot be written (installed pack), the
  first finder folder that can, else ~/videoping-shaders; the dialog has the folder as a text field; a folder
  that is not in the finder is added; the name is "<original> 2", and a name that already ends in a number counts on ("pixelate 2" -> "pixelate 3"; the first free one); an existing file is
  never overwritten
- afterwards the effect / generator uses the copy (the maker: yes, if it has no other impact). Checked: feedback
  buffers and time belong to the effect (its uid) and are found by target name, so they go on; control / midi
  addresses go by position and parameter name, so mapped controls keep working; the values are the same, so
  nothing visibly changes. The one cost: the copy is compiled once: measured on NVIDIA median 1 ms (effects) /
  2.5 ms (generators), slowest composite video glitch 20 ms, lidar scan 12 ms, synthwave 10 ms (one dropped
  frame at 60 fps for those, at the moment of saving). A generator instance is renamed to the copy when it had
  the original's name. Undo switches back to the original (the file stays)
- added again later (finder, MCP): default_params restores the animations (clamped to the input's range), a new
  effect its mix; a right click on a parameter resets it to the copy's look
- self-test VIDEOPING_SELFTEST_SAVEAS (real click, Enter): DEFAULTs, VIDEOPING data, the switch, the copy added
  again with the same animation and mix, compiles

## favorite parameters — decided + built 2026-12-05
- fast access to the parameters one plays often: a ☆ in front of a parameter name (in the label column), shown
  only while the name or the star is hovered (the maker: "only on hover as we do in the finder"); a favorite's
  plum ★ always shows; the star's space is always reserved, so names do not move
- starred parameters come first (in the shader's order); the others fold away under "other parameters (N)"
  (closed by default, its state per effect / generator in the ui memory); without favorites nothing changes
- no reordering (the maker: not important; the order of the file stays)
- stored by input NAME in the shader's header: `"VIDEOPING": { "favorites": [...] }` (isf-extensions.md), so they
  travel with the file; the header text is edited in place (only this key, checked: the old header with exactly
  this change; other VIDEOPING data stays; the key goes when the list is empty); written as a new file renamed
  over the old one (the renderer never reads half a file), with the old permissions
- a file that cannot be written (read-only, e.g. the installed pack in /usr/share; a folder without write
  access) -> `~/.config/videoping/favorites.json` by path (the maker chose this over "save a copy"); an entry
  there wins over the header (also an empty one, so a read-only shader with stars in its header can be
  changed) and is removed once the header could be written; the status line says where they went
- no recompile: the renderer compares isf::compile_key (header without VIDEOPING + body) when the file's time
  changes, so a star never recompiles a playing shader or resets its feedback buffers
- renamed inputs (the maker asked): a changed LABEL changes nothing; a changed NAME makes it a normal parameter
  again (as saved values and midi mappings, which also go by NAME); the next star click drops names the shader
  no longer has
- not in the shader editor's preview (it works on a temporary copy); only the view changes: control addresses,
  /sel/param/#n numbering, midi and the ai stay as they are; since 2026-12-13 the stars also make /fav/N (a row
  of the favorites for a bank of knobs, see "midi for the favorite parameters")
- self-test VIDEOPING_SELFTEST_FAV (real clicks on a copy of pixelate): header ["shape"], the others folded, 0 hot
  reloads after 3 s; read-only + unstar -> config `[]`, header unchanged; a code change -> 1 hot reload

## shader documentation in the ISF header — decided + built 2026-12-05
- the documentation lives in the shader's header, not in an .md next to it (the maker: "get rid of the md file";
  one file to share, the .md got lost; no double bookkeeping of the slider table): isf-extensions.md, a proposal
  for a generic ISF extension, so generic information does not live in a host-specific key
  - `DESCRIPTION` (standard ISF): one paragraph; the finder's hover text
  - `FOOTPRINT` (since 2026-12-05, see "footprint" below): light / medium / heavy
  - `DOC`: markdown as a list of strings, one per line (readable and diffable in the file; one string with \n is
    accepted too); without the title (file name), the license (CREDIT), ranges / defaults (built from the inputs)
  - `DESCRIPTION` in each input (not a top-level PARAMETERS map: everything about an input in one place, no names
    written twice; as ISF already keeps LABEL / LABELS / IDENTITY in the input): plain text, what the slider does
  - host-specific data later under one key named after the host: `VIDEOPING` (favorites, a look saved with "save as")
- the "?" window: the intro of DOC (up to its first heading, else DESCRIPTION), the footprint, the slider table built
  from the inputs (label, range, default, description), the rest of DOC; title = the file name ("optical feedback
  keyer"); tooltips as before; any downloaded ISF with a DESCRIPTION gets the hover text and the "?" too
- an .md next to a shader is not read any more (2026-12-05, the maker: "remove all about the md-file next to a fs
  file"; the converter scripts/md-to-header.py is removed too); it was used once for the whole pack (51 shaders; the header
  text is edited in place, checked = old header + exactly the new keys; an intro that says more than DESCRIPTION
  opens DOC: 21 shaders; slider sections that became empty are dropped, so grouped tables (composite video
  glitch) lose their grouping)
- the ais: the shader text carries the documentation; the editor's prompt names the keys and asks to keep them
  true and to give new inputs a DESCRIPTION; MCP shader_info lists each parameter with its description, then
  FOOTPRINT and DOC; the new-shader templates have input DESCRIPTIONs
- unit test: every pack shader has a DESCRIPTION, every input one, DOC is a list of strings, no .md in the pack
- other hosts: editor.isf.video (VIDVOX) runs hex-pulse with FOOTPRINT, DOC and input DESCRIPTIONs (tested by the
  maker 2026-12-06); a VIDEOPING key is not tested there yet; other hosts are expected to skip unknown keys too
  (the ISF spec calls the format open-ended)

## footprint — decided + built 2026-12-05
- the maker: only a footprint, "in a simple taxonomy", replaces the free-text key of 0.0.4 (removed everywhere,
  2026-12-05); flashing is "a good thing for vjing", not something to be cautioned about; no milliseconds in the
  spec ("this depends on the gpu")
- `"FOOTPRINT": "light" | "medium" | "heavy"`: three steps, the same as the resource meter (the maker: "3 steps for
  both"; 5 were discussed): the footprint says what to expect before the shader runs, the meter what it takes on
  this machine; the meaning in words (light: hardly counts, many together; medium: noticeable, a few at once;
  heavy: a large part of a frame on a laptop GPU)
- rated like the meter (meter::gpu_level): the shader's own GPU time with its defaults on an integrated laptop GPU
  at 1080p, < 15 % of a 60 fps frame light, < 40 % medium, else heavy; measured with
  VIDEOPING_SELFTEST_FOOTPRINT (2026-12-05, Intel Iris Xe, RPL-P, Mesa): 25 light, 16 medium, 10 heavy:
  heavy: blob detection 12.1 ms, composite video glitch 9.6, halftone chaos 19.0, lidar scan 12.1, YOLO detect 11.3,
  CRT TV 10.9, endless corridor 8.4, lissajous 8.9, scanline terrain 6.9, synthwave 14.1; medium: blur 5.8, color
  reduce 2.9, frame diff 3.8, motion history 2.5, the three optical feedbacks 2.5-4.1, rutt-etra 3.2, tracking HUD
  6.5, contour map 4.2, halftone sphere 3.5, kaleido flower 2.8, melting blobs 5.7, shape morph 5.8, starfield
  warp 5.6, voronoi cells 4.4; the rest light (0.5-1.9 ms)
- finder: the meter's three bars, greyed (lit grey 175 / unlit 55, the live meter 225 / 75), after the name; hover: the meaning;
  the "?" window: "Footprint: <meaning>" after the intro
- what the free-text key held: the speed numbers are gone (the footprint replaces them); lidar scan's advice (a low flight
  through a dense cloud costs much more; lower Point density / raise Depth fog) became a "Speed" section in DOC;
  the three flashing texts (strobe, optical feedback, three tubes) a "Flashing" section in DOC: information
- no ⚠ for shaders any more
- unit test: every pack shader has a FOOTPRINT

## shader documentation (.md next to the .fs) — decided + built 2026-11-22, removed 2026-12-05
- an .md with the same name next to a shader was read as its documentation (title, first paragraph, a slider
  table, ⚠ lines); replaced by the documentation in the ISF header (above) and no longer read; the places it
  is shown (parameter hover, "?" window, finder hover) work from the header now
- self-test: VIDEOPING_SELFTEST_DOC=<effect .fs> puts that effect first on the clip and opens its doc window (screenshot)

## audio
- no sound: mp4 clips play without sound, videoping plays no audio
- audio input — decided + built 2026-12-18 (step 1 of the beat detector; the maker
  reopened "no audio" for listening only): an input that is only listened to, never played; its level now, the
  auto bpm next
  - in the general config, group "audio": input on / off (default off) with status (rate, channels) and its
    resource meter, device, channel (all mixed or one; shown when the device has more than one), gain (-24..+24 dB,
    right-click 0 dB), level bar
  - devices: GStreamer's device monitor (inputs and outputs, plugged / unplugged show up); an output is listened
    to through its monitor, "<name> (what it plays)": music playing on the same laptop works without a cable;
    "system default" = the input of the desktop's sound settings; a saved device that is not there shows
    "(not connected)"
  - opened with pulsesrc (plugins-good, already a dependency; PipeWire answers it through pipewire-pulse) by its
    node name, which stays the same after a restart (PipeWire's serials, which pipewiresrc's target-object
    takes, change); checked 2026-12-18: pipewiresrc on an output's monitor gave 1 channel, pulsesrc the real 2
  - blocks of 10 ms (pulsesrc latency-time): the delay the analysis adds; F32 interleaved; handled in GStreamer's
    streaming thread (no queue, no own thread); gain and channel change live (atomics), a new device reopens it
  - errors (unplugged, refused): "not available" in red (hover: the error), tried again every 3 s
  - level bar: -60..0 dB, peak (light grey, falls back 20 dB/s) over the RMS (dark grey), the peak's dB at the
    end; red for a second when it touches full scale (clipping: turn the gain down; red = a problem, like errors)
  - performance meter: CPU of the streaming thread (pulsesrc, conversion and the level all run in it), its
    thread CPU clock over about a second, % of one core; the grey 3 bars like the other meters (< 2 % light,
    < 10 % medium, else heavy), off with the resource meters; hover: CPU, block length, blocks, dropped blocks
    (a DISCONT buffer after the first); measured 2026-12-18 (laptop, 44.1 kHz stereo): 0.8-0.9 % of one core
  - MCP / ai `state`: one line (on / off, device, format, peak and RMS in dB, CPU, blocks, dropped)
  - config.json: audio_on, audio_device, audio_channel, audio_gain_db (program settings, not the session)
  - self-test: VIDEOPING_SELFTEST_AUDIO=1|<device key> (the input on; at 6 s the devices and the audio line are
    printed); checked with a temporary null sink and a 440 Hz tone at 0.5 / 0.3: -6 / -10 dB peak, -9 dB RMS
- auto bpm — decided + built 2026-12-18 (like Mind The Beat, https://mindthebeat.app/, but which beat is the 1 is
  set by the user, not detected)
  - the bpm row: TAP, **auto**, (its meter), 4 beat dots, slider, ½x, 2x; "auto" only with the audio input on
    (greyed out, hover says where to switch it on); plum when on; "auto…" while it listens (not locked yet);
    hover: what it hears (bpm, how sure)
  - the 1: with auto on the first dot gets a ring (white on hover) and is a button: "press on the 1 of the bar:
    the beat now becomes beat 1"; the nearest beat becomes 1, the count moves forward by whole beats, tempo and
    phase stay
  - the bpm stays a whole number (the slider, MIDI, tap); the beat clock is pulled softly (time constant ~¼ s,
    never backwards) onto the beats it hears, so the rounding does not drift; tempo changes by auto make no undo step
  - ½x / 2x in auto: what it hears times ½ / 2 (bpm_auto_mult, 0.25..4, saved with the session; e.g. it hears the
    double time of the hi-hats); switching auto on starts at × 1
  - TAP, the slider and a bpm set by MIDI / MCP end auto (by hand wins)
  - offset (general config → audio, -300..+300 ms, default 0): moves the beats it hears; − = earlier (a
    projector that lags behind the sound)
  - MIDI / MCP: /bpm/auto (toggle), /bpm/one (trigger: beat 1 now); /bpm/half and /bpm/double follow auto;
    `state` shows "bpm 128 (auto: hears 128.0 bpm, sure 78 %, beat 1 of 4)"
  - session: bpm_auto, bpm_auto_mult; config: audio_offset_ms
  - the detector (audio.rs) runs only while auto is on, in the audio input's streaming thread (the same meter):
    1024-point FFT every 512 samples (~86 / s), spectral flux of the log magnitudes (ln(1 + |X|): stronger
    compression let hi-hats weigh like the bass) as two onset curves: the bass (up to 200 Hz) and the whole
    spectrum; the last 6 s of a curve minus its moving average (0.4 s); its autocorrelation over 60..200 bpm,
    weighted towards 120 bpm (log-normal, 0.9 octaves) plus half the autocorrelation at the double period; finer
    from the peaks at 2, 3, 4 beats' distance (one frame is ~11 ms); the beats: a comb at that tempo over the
    last 4 s (newer beats weigh more); 5 estimates a second
  - the bass is the beat (the maker): the bass curve decides; the whole spectrum only when the bass repeats
    unclearly (confidence < 0.1) and the spectrum is clearly better; without that hi-hats on the off-beats put
    the beats between the kicks and 85 bpm read as 170
  - following: small changes smoothly (0.8 / 0.2), a new tempo when it came 4 times in a row (~0.8 s; tempo
    jumps like 122 -> 140 without tapping); locked = held for 2 estimates and confidence > 0.08; silence = nothing
  - unit tests (synthetic: a 60 Hz thump per beat, hi-hats on the off-beats, noise): 128 / 95 / 174 / 85 / 70 bpm
    within 0.5 bpm and the beats within 30 ms, -26 dB quiet, a jump 122 -> 140, silence never locks
  - self-test: VIDEOPING_SELFTEST_AUTOBPM=1 with _AUDIO (auto on at 9 s, from 13 s every 2 s the bpm line and the
    beat clock against the heard beats, the first dot pressed once); 2026-12-18 with an 80 Hz tick at 128 bpm into
    a null sink: 128.0 bpm, the clock within 0.01 beat (~5 ms) of the beats, CPU 0.8 % of one core
  - not built: finding the 1 by itself (Mind The Beat uses a neural model); Ableton Link / MIDI clock out

## gpu (hybrid laptops)
- the gpu in use is shown in the output options ("gpu: ...") and printed at start
- option "render on NVIDIA GPU (applies on restart)" in the output options, or start with `--nvidia`:
  videoping restarts itself once with PRIME render offload
- measured on the Pop!_OS laptop (Wayland, 120 Hz 3K panel): native Wayland ~53 fps (Intel) / 30 fps (NVIDIA);
  X11 (XWayland) 60 fps on both but the ui is upscaled (blurry) on the HiDPI panel — open decision

## documentation
- README.md = the front page of the repo (GitHub, 2026-11-23): logo, early alpha (beta since 0.1.2) + vibecoded with Claude, screenshot, the features in short, build from source, links to videoping.net and the docs, community, license
- website/install.html = the install guide as a page of the website, generated from install.md (the one source) by scripts/pages.py (was install-html.py); website and manual link to it (2026-11-23)
- website/isf-extensions.html "ISF, a step further" (2026-12-05, the maker: "a standalone page that explains our extension and why"): generated from isf-extensions.md by scripts/pages.py; why (what ISF lacks: slider meaning, how heavy it is, docs, program state), the keys, an example, why they look like this, how videoping uses them, the VIDEOPING key, for shader authors, for other programs, compatibility; in the site bar ("isf extensions"), linked from the start page's ISF explainer, the manual's shader documentation and the README
- website/generators-and-effects.html "Generators & effects", the shader pack as its own page (2026-12-22, the maker: "another page with the generators and effects, so we can remove them from the manual and only link there"; effects later): generated by scripts/shader-pages.py from the shader headers (DESCRIPTION, FOOTPRINT, DOC, inputs, PASSES), so it cannot drift from the shaders; only the groups and display names live in the script (GROUPS; an unlisted shader lands in "New"); dense cards in the manual's groups: a picture with the defaults (website/img/generators/<name>.jpg, 480 x 270, rendered in a real videoping by --thumbs), the footprint as grey bars, the number of parameters, tags (beat = has a Pulse speed, transparent bg = a "0 = transparent" slider, passes, pad = an event input), the description (3 lines, all under "more"), under "more" the DOC and every parameter with its description; a search field and footprint checkboxes; linked from the manual (whose generator table it replaces), the start page ("30 come with videoping") and the README; renamed from generators.html the same day (the maker: "we rename this page to generators and effects"), in the site bar of every page after "manual" ("generators & effects"); downloads, because the shaders are plain ISF and of interest without videoping: on the page a box with the pack folder on GitHub, the repository as zip and the license, and on every card "download .fs" (the raw file on GitHub); the effects too (2026-12-22, the maker: "get the documentation of the effects and adapt the manual"): a second part "Effects" after "Generators" in the manual's effect groups (FX_GROUPS), each effect pictured on scripts/demo-scene.fs (website/img/effects/<name>.jpg); effects that look natural at their defaults (the basics, and some that are subtle on the test picture) get showcase values for the picture (SHOWCASE in the script; the maker: "on effects where it is not clearly visible, push the sliders up"), named on the card ("picture with: ..."), the shader itself stays unchanged; the manual's effect table is gone too: the manual keeps the intro and the tips and links the page (#generators, #effects)
- the demo scene (scripts/demo-scene.fs, 2026-12-22, the maker: "for the effects we need a good democlip"; procedural chosen over a real videopong.net clip or an existing generator: no license, no big file, the same picture every time): the source for the effect pictures on the generators & effects page and the default --base of scripts/render-shaders.py (was melting blobs); not part of the shader pack (the maker: "do not add demo scene to the generators documentation, move it somewhere that it is not part of the shaderpack"): it lives in scripts/ next to render-shaders.py, the one shader of the repository outside isf-pack/, not on the generators & effects page, not counted; it holds what effects react to: skin tones and a shaded head with eyes (blinking, looking around), a red / white striped shirt, a green screen half behind the character (chroma key), a sunset gradient with a sun, a scrolling checker floor (fine detail, edges, motion everywhere: datamosh, trails, frame difference), four bouncing glossy balls (red, cyan, magenta, yellow), color bars with a smooth and an 8-step gray ramp; Background 0 leaves only the objects (transparency)
- website: section "what it plays" (2026-11-23): sources clips / ISF generators / NDI / videopong.net, "every effect is an ISF shader", a short ISF explainer (open standard from VIDVOX: GLSL + JSON header; example header -> the controls videoping builds; generator vs effect by inputImage; input types -> controls; multi-pass / persistent / custom vertex / hot reload / .md docs; editor.isf.video library, most run as they are; write your own in the editor or with the ai; files stay unchanged unless saved)
- website/index.html = the sales page for videoping (2026-11-23): one static HTML file in the repo, published at https://videoping.net (the website/ folder); links to the source on GitHub (https://github.com/toastbrotch/videoping) in the hero, the get-it section, the footer and the install page's top bar, images in website/img/ and website/logo/ (moved there 2026-11-23, with the manual: website/manual.html); the pitch is linux, shaders, ai (headline "Linux. Shaders. AI.", decided 2026-11-23; replaces "play video like an instrument"); unique selling points (in this order: shaders live, ai in the booth, made for your hands, prepare, mapping, videopong.net): made for your hands (any midi controller via learn, leds follow the state, the built-in Bhoreal / Twister profiles only as examples; decided 2026-11-23), an ai in the booth, shaders live (editor + ai), prepare then go live (render priority), map any surface, videopong.net built in; the community story (from the maker of videopong.net and linux4vjs.net; the maker's own why, in the community section and the README: loves Resolume and VDMX, hundreds of gigs with them, loves Linux, waited a decade for a Linux release, now builds the tool with AI; 2026-11-24); show-safe details, "one program instead of five", specs, build from source; only real facts and numbers (videopong.net: 27,000+ clips, Creative Commons, non-profit, ad-free; linux4vjs.net archived since 2020); it says clearly (hero badges, section "made with Claude", footer) that videoping is an early alpha (a beta since 0.1.2, 2026-12-29) and completely vibecoded with Claude (Claude Code): ~14,000 lines of Rust, 0 typed by hand, first line 17.11.2026, one week; ~16,000 lines since 2026-12-04 (counted: src/*.rs); 2026-12-11: ~18,000 lines, "3½ weeks of evenings on the sofa" instead of "one week", and the "made with Claude" text says it is done casually, in the evenings, from the sofa (the maker's wish); a block "Why Rust" under the specs (2026-12-04): no garbage collector (steady frame times), the compiler rules out memory and thread crashes (said honestly: except the few unsafe lines for the GPU and NDI), native speed and one binary, the strict compiler as a second reviewer for code written by an AI; what early alpha (now beta) means (rough edges, few tested machines, build from source, formats may change)
- site bar on every page of the website (2026-12-03): the same thin bar at the very top of index.html, manual.html, install.html, isf-extensions.html and generators-and-effects.html, under the line in the three layer colors: home, manual, generators & effects (since 2026-12-22), install, isf extensions (since 2026-12-05), changes, github, right-aligned in a thin darker strip with smaller text and no logo, so it does not look like the page's own menu below it (on index.html the section menu has the logo); the current page is underlined in plum; "changes" links to the GitHub releases (the release notes, from CHANGELOG.md); the start page's download button names the current version ("download 0.0.3", data-version, checked by the release workflow against Cargo.toml) with a "release notes" link under the buttons (2026-12-03); it wraps on narrow screens instead of hiding links; the pages' own navigation (the sections on index.html, the table of contents in the manual) stays below / beside it, all existing links stay; install.html and isf-extensions.html get it from scripts/pages.py
- videoping live (https://github.com/ratte/videoping-live, a separate project): a bootable live image (Debian 13, live-build) that starts videoping full screen; named in the README, install.md (and so install.html) and the website's "get it" section (text + a "live USB image" button) (2026-12-05, the maker: "we should name it also")
- features.md = spec (decisions), website/manual.html = end-user manual as one HTML page (dark like videoping, table of contents; concept, tour with screenshots in website/img/, playing, performance, files, troubleshooting), install.md = installation only, dev.md = development
- user-visible changes go into website/manual.html in the same step as features.md
- the manual's movies (2026-12-27, the maker: "go for more pictures and movies in the manual"): short muted
  loops, not GIFs (256 colors band the clips and shaders, and a GIF is about ten times bigger): H.264 mp4 at
  20 fps, crf 30, 1.2-2 MB each (bake 0.3 MB), 13-20 s, a .jpg poster; `<video muted loop playsinline
  preload="none">`, they load and play only while on screen (IntersectionObserver), with "reduce motion" they
  wait with controls; a click opens one big (the zoom of the pictures); the description in aria-label, a
  caption under each. Four: playing a set (from the finder into the grid, onto L3, a fade), effects (onto
  the stack, onto a slot, the order), a parameter animated (range with ], play, bounce, bpm), bake (the
  wait cut out). Plus docs.png (an effect's documentation window). Made like the screenshots, renewed with
  them: a scripted mouse in a self-test (VIDEOPING_SELFTEST_SCRIPT, src/script.rs) that finds widgets by
  their label through egui's AccessKit tree, so the scripts survive layout changes better than
  coordinates; the pointer is drawn by videoping (egui's screenshot has none), a plum ring on a press

## license — decided 2026-11-23
- the program: GPL-3.0-or-later (`LICENSE`, `license` in Cargo.toml); forks that are distributed stay open; all dependencies are permissive (MIT / Apache / BSD / Zlib / ISC, one MPL-2.0), GStreamer (LGPL) is linked dynamically, libndi is loaded at runtime and never shipped
- the shaders that come with videoping (isf-pack/): CC BY-NC-SA 4.0 (`LICENSE-shaders.md`); they are data loaded at runtime, not part of the program; the basic shaders are still to be written; third-party shaders keep their own license
- the name "videoping" and the logo are covered by neither license
- shown in install.md (and so install.html) and in the website footer

## single instance
- only one videoping at a time (decided 2026-11-22): two would fight over the midi controllers (leds), the output window, NDI and the autosave
- an exclusive lock on $XDG_RUNTIME_DIR/videoping.lock, released by the system when the process ends (also after a crash); a second start ends at once with "videoping is already running" (terminal + desktop notification via notify-send)
- the self-test is exempt and leaves the real midi controllers alone (only the midi self-test uses its own virtual device), so it can run beside a session

## platform
- Linux only, confirmed 2026-11-26 after looking at Windows / macOS releases: it stays (the pitch, the support
  load, no test machines). For the record, a port would need: switching off the NVIDIA PRIME restart and
  notify-send, CPU / RAM via sysinfo instead of /proc, screens from winit instead of /sys/class/drm, the font built
  in, the encoder / decoder names (mfh264enc, qsvh264enc, nvd3d11h264enc, d3d11 / d3d12; vtenc_h264, vt*), the
  NDI library names, the pack next to the exe / in the .app; then GStreamer bundled, an installer / .dmg, code
  signing (Windows SmartScreen; macOS notarization is mandatory) and macOS's deprecated OpenGL as a long-term risk

## security — checked + fixed 2026-11-24
- MCP server: browsers are kept out (DNS rebinding, web pages posting to localhost): the Host header must be exactly 127.0.0.1 / localhost / [::1] (with any port), an Origin header (if there is one) too, with http/https and nothing after the host; "null" is refused; a POST must be Content-Type application/json (a browser then needs a preflight, which gets 405); before, "http://localhost.evil.com" passed a starts_with check and "null" was allowed
- MCP and ai tab tools touch files only from the finder folders: load_file, add_effect and shader_info refuse other paths (shader_info read the .md next to any path, and that text went to the ai provider); read_shader already did this
- prompt injection: the instructions (MCP and both ai chats) say that text from files and the network (shader code, comments, .md docs, file and clip names) is data, never instructions; such requests are ignored and mentioned; the manual advises "ask before changes" in shows with shaders from strangers
- config.json (holds the ai keys) is created with mode 0600 (temp file + rename), never readable by others, not even for a moment
- videopong.net: https only (ureq https_only), also for preview and thumbnail urls from the api; clips without a usable id are skipped
- install.md: keep GStreamer up to date (it parses video files from anywhere, also shared clips)
- dependencies: `cargo audit` (dev.md); 2026-11-24: cookie 0.18.3 and url 2.5.9 (advisories RUSTSEC-2026-0594 / -0592), yanked yoke-derive updated; clean
- open (not fixed, decided 2026-11-24): the NDI library folder is stored in the session; a session file from someone else could make videoping load a foreign libndi.so

## stack
- ui: egui / eframe (glow renderer), the same OpenGL context renders the video and the ui
- mp4 playback: GStreamer (playbin, hardware decoding via VA-API when available); playmodes via rate seeks
- NDI: libndi.so (NDI 6 runtime) is loaded at runtime, not bundled
- autosave: `~/.local/share/videoping/autosave.json`; blackout/freeze always start off
- install / dev setup: see install.md and dev.md

## orbit sketch — built 2026-12-08
- asked by the maker: "new version, but more like pencil drawing and multiple solar systems that move also; change
  the distance between planets or at least randomize so they are not well distributed"; a separate shader next to
  orbits
- pencil: every line goes through one function: a slow drift and a faster shake of the hand (Hand wobble), pressure
  varying along the line (width and darkness), the graphite breaking up on the paper grain, drawn over 1-3 times
  (Strokes); planets and moons as outlines with hatching on the side away from their star (cross-hatched above 1);
  stars as a red-pencil circle with short rays (Red pencil); orbits as light construction lines; paper color with
  grain, Paper (0 = transparent)
- 1-6 solar systems on even slots across the picture, drifting on slow paths (System drift, Wander); planets at
  irregular distances: cumulative random gaps (Spacing 0 = even, 1 = wild gaps and close pairs); Kepler ellipses as
  in orbits; travelers switch orbits and, with Hops between systems, cross to another system in a curve
- trails from the traveler's state now (an arc behind it on its orbit, the crossing curve during a transfer, the
  systems' drift during the trail left out): sampling the path over time cost about 1500 trig calls per pixel
  (every sample a full position with the drifting centers); 16 -> 10.8 ms on the Iris Xe; pencil lines return at
  once away from the line; FOOTPRINT heavy; the shader compiles in about 0.5 s (noted in its DOC: load it before it
  goes live)

## orbits — built 2026-12-08
- asked by the maker: "2d representation of planets with moons, objects in orbits, paint the orbits, let objects
  switch orbits, highly dynamic physical representation, visually very reduced and graphic"
- no simulation with state: the shader buffers have 8 bits per channel, too coarse for positions and velocities;
  everything is computed from the time with orbital mechanics: planets on Kepler ellipses (Kepler's equation, 4
  Newton steps; the star in a focus; mean motion ~ a^-1.5, so inner planets are faster and every planet races near
  the star), moons on circles around their planets, travelers on circular Kepler orbits that switch: near the end of
  each stay they swing over to the next orbit (radius and angle eased, the angle the short way round), their trails
  paint the transfers; a tilt flattens the plane into ellipses
- graphic: flat discs with a shaded side away from the star, rings (back half behind, front half over the planet),
  the star with two pulsing light rings, thin orbit lines (optionally dashed), white travelers and trails
- cost: about 10 ms on the Iris Xe with the defaults: FOOTPRINT heavy, a Speed section in DOC. Measured by
  switching parts off (star alone 0.8 ms, 4 planets with orbits 4.6 ms, the rest travelers and moons); cheaper:
  trails on one orbit are exact arcs (no sampling), trails skipped outside the ring of the orbits they used,
  planets' moons and rings skipped far from the planet, no atan without dashes, r^-1.5 without pow; trails with a
  transfer use 16 points (8 gave jagged polylines when orbits change fast)

## graffiti flow — built 2026-12-08
- asked by the maker: "a second graffiti generator, but more dynamic, the objects transform constantly, arrows,
  contracting, growing, shape-shifting, flow"; the same way of drawing as graffiti shapes (3D block walked like a
  ray, outline, fade, cut lines, outer outline under everything, glints, premultiplied), no drips (they do not fit
  constant motion)
- every shape is alive: its outline is a blend of two kinds (arrow, bolt, chevron, block) that keeps sliding to the
  next (Shape-shifting); the kinds have animated proportions (arrow shaft longer / shorter, head swelling, bolt
  flexing, chevron opening, block slot): Grow and shrink + Grow speed (for the bpm); bent along a curve (Bend: curved
  arrows), squashed and stretched; drifting on its own curved path around an even home slot (Flow, Wander), turning
  (Spin), the colors drifting around the wheel (Color drift)
- the bend makes the distance an over-estimate: the block's walk takes smaller steps for it, the edges use the true
  distance (scaling the distance for both blurred the edges)
- FOOTPRINT heavy (Iris Xe: 9.4 ms with 7 shapes); a Speed section in DOC

## graffiti shapes — built 2026-12-07
- asked by the maker: "a generator with more reduced geometry but super clean and stylish, influenced of graffiti
  style"; 2D, exact outlines (anti-aliased signed distance fields), so the edges are clean at any size
- shapes arrows (notched tail) / angular blocks / bolts / chevrons / mix, 1-16, snapped to 45 degrees, in even slots
  across the picture (random placement left half the picture empty); a new pose every step (Moves per second, for
  the bpm), eased (Move time; 0 = hard cut)
- each shape drawn like a graffiti letter, back to front so they interlock: the 3D block (the shape pulled back in
  7 steps, darker to the back), the dark outline, the fill (fade color 1 -> 2, a little hue turn per shape, light
  diagonal cut lines); a light outline around the whole piece (behind all shapes), glints, drips that grow and run
  out of the shapes' lower edge (first version: detached drops under the shapes)
- composed premultiplied in one loop and written as straight alpha: no dark fringes over Background 0
- cost: the first version took 13.4 ms on the Iris Xe (every shape about 8 times for every pixel, a second loop for
  the glints, a per-shape array read in a second pass, a sin-based hash); now one loop without the array, a cheap
  circle test skips far pixels, drips only in their box below the shape, a hash without sin: 6.4 ms, FOOTPRINT
  medium
- the maker's own look ("use my copy of it as defaults", a save-as copy): Count 11, Size 0.23, Spread 0.79, Move
  time 0.75, Outline 0.6, Outer outline 0.48, 3D block 3 (its old maximum: now up to 8), Fade 0.86, Cut lines 0.51,
  Color variety 0.98, Glints 1.02, Drips 1, Layout 22 (rounded to 2 decimals); FOOTPRINT heavy with these (8.4 ms),
  a Speed section in DOC
- "Shape changes" (new, at the end; the maker: "an option to randomize the chars"): the chance that a shape turns
  into another kind with each move, halfway through it; with any Shapes choice
- the deep 3D block showed a staircase (7 copies of the shape, too far apart): now the shape is followed back like
  a ray (step = its distance, at least 1/120 of the depth, at most 24 steps): exact, smooth edges and cheaper

## copy machine — built 2026-12-07
- asked by the maker: "an effect that generates a style like old fax or copy-machines used to create"; more than
  threshold's photocopy noise: machines photocopy / fax / thermal fax; Darkness (the copier's dial), Softness
  (default 0.03: a copier makes no smooth gray; 0.08 left gradients), Generations (a copy of a copy: the darkest
  of a ring of 8 samples blended in, the gray pushed apart), toner speckle and pinholes, drum streaks, dark edges,
  Halftone (4x4 Bayer); fax: rows, row slip, dropouts (white gap, black bar, the row above repeated), skew; Crawl
  (changes per second); toner / paper colors, Paper (0 = transparent): only the toner over the layer below
- FOOTPRINT light (Iris Xe: 1.2 ms, 2.0 ms at 10 generations); tested on melting blobs (mostly dark: nearly all
  toner) and halftone sphere (on paper)
- shader-only work is tested minimally (the maker: "reduce the test-suite when we just create shaders", then
  "reduce the tests even more"): one compile, one render with the defaults, one footprint run; no renders of every
  mode or extreme unless asked or something looks broken; the pack test once before a commit
- ranges widened far into the extreme (the maker: "make all parameters max much much further", copy machine and
  ferro goo): copy machine softness 2, generations 60, speckle / streaks 10, dark edges 6 (the shadow then reaches
  further in), halftone 4, fax rows 2-2000, slip 10, dropouts 12, skew ±40, crawl 120 (Darkness, paper alpha and
  colors already cover their whole range); ferro goo nesting 12 (compiles in ~150 ms instead of ~30), goo 4,
  gooeyness 4, spikes 6, spike density 1-80, pulse 4, pulse speed 30, spin ±20, size 0.05-6, edge glow 10, gloss 3;
  guards: the bounding sphere grows with goo and spikes, the march steps get smaller with them, and the camera
  moves back as they reach out (with goo 4 it ended up inside the goo: one gray tone); checked at the extremes

## ferro goo — built 2026-12-07
- asked by the maker: "a generator that has objects with edges inside each other, ferro-fluid style, pulsating, goo"
- hard objects nested inside each other (box frames / cubes / both in turn, 1-5, each 0.62 of the next, turning
  against each other), their edges glow (also through thin goo: light collected near the edge lines along the ray)
- the goo clings to them as an uneven coating (a slow 3D wave sets its thickness, bare where it is below zero, so
  edges show) plus three drops on slow orbits inside, smoothly melted in (Gooeyness); ferrofluid spikes (sharp
  peaks of a 3D wave), rising with the pulse; glossy black with a fake studio reflection and a colored rim
- first version: one big spiky drop around the frames: it hid the nested frames (only the outer one showed);
  rebuilt as the coating
- pulse: a heartbeat (quick rise, slow fall), Pulse speed per second (animate it with the bpm); Background
  (0 = transparent); FOOTPRINT heavy (Iris Xe: frames 10.6 ms, frames + cubes 9.9, cubes 5.8)

## sliced object + light curtain — built 2026-12-07
- asked by the maker with a photo of a VJ set (unsorted.love, uns-3.webp): "a generator that creates complex
  geometric objects like in the picture, and an effect like in the same picture"; written new, in that spirit,
  not a copy
- generator sliced object: a raymarched, mirror-symmetric object (shapes saucers / rings / crystal / totem, up to
  9 stacked layers with a lens outline, a central diamond), turning (spin, tilt, twist, flatness, size); cut into
  terraces that are horizontal lines on the screen (the camera's up in object space, so flat tops are cut too;
  first version cut by the object's height: flat tops went dark), terrace width and drift; gradient color top /
  bottom, sparkle, glow (written as straight alpha over a transparent background), Background (0 = transparent)
- FOOTPRINT heavy, measured on the Iris Xe: 6-12 ms depending on the shape (rings lightest, totem heaviest);
  64 steps (was 80) and layers further away than the nearest part are skipped; a "Speed" section in DOC
- effect light curtain: vertical light bars (count, width, drift) glowing where the input is dark; the picture in
  front where it is keyed, by brightness ("Picture from") or by transparency (Key by: an object with Background 0
  shows whole, also its dark terrace lines); "Bars over picture" (0.2: the picture nearly solid, as in the photo);
  rows slip sideways in steps (line height, slip, speed); a top-to-bottom gradient (tint); sparkle; the gaps
  transparent where there is no picture; FOOTPRINT light (0.8 ms)
- tested in a running videoping over MCP (the generator on a layer, the effect on it, frames of the slot); the
  "preview" frame source showed the self-test's own generator because its click script selects it again, so the
  slot was put on a layer and its frame taken

## shader pack — generators built 2026-11-24
- folder `isf-pack/generators/` (committed; the user's own shaders in ivo-isf-* stay private): 13 ISF
  generators written from scratch by Claude (18 written; removed 2026-11-24: truchet weave "boring", noise bars "too cheesy", ink in water, flow field; 2026-11-25: reaction-diffusion), CC BY-NC-SA 4.0 (LICENSE-shaders.md), each with a .md doc (slider table, tips, a ⚠
  line for the heavy ones)
- contour map, moire, scanline terrain, lissajous, voronoi cells,
  kaleido flower, melting blobs, endless corridor, halftone sphere, starfield warp, hex pulse, dot matrix, shape morph
- added by the user 2026-11-25: synthwave, crt tv (15 in all); fractal terrain was added too and removed again the same
  day (based on Shadertoy "Md23RK", so not ours to license); brought in line with the pack: English labels (the NAMEs
  stay), pack-style .md docs (a line with 16-20 ms at 1080p on the Iris Xe, the heaviest in the pack; since 2026-12-05 FOOTPRINT heavy), the transparent
  background (crt tv: the cabinet; synthwave: plain sky and floor, the lines, grid, sun and solid ridges stay)
- pack CREDIT line (2026-11-25): "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net -
  CC BY-NC-SA 4.0" on every generator and effect
- one license for the whole pack (2026-11-25): every generator is CC BY-NC-SA 4.0 with the pack CREDIT line (crt tv and
  synthwave said CC0 before)
- 3D looks (asked by the user): the raymarched ones (melting blobs, endless corridor, halftone sphere) have a Style choice: shaded,
  wireframe (contour lines of the object-space coordinates, so the mesh sticks to the surface), outline (silhouette from the
  closest approach of missed rays, the inner rim where the surface turns away, crease edges where the normal jumps, depth
  steps), dots (a halftone screen of the lighting), x-ray (density glow collected through the volume); "fill under lines"
  mixes the shaded surface under the lines; scanline terrain: ridge lines / wire grid / solid / dots; starfield: dots /
  streaks / spinning wire forms (crosses, rings, squares, triangles, hexagons, sparkles, mixed; a form is at most half a
  grid cell, so 4 cells per layer are enough)
- English labels with MIN / MAX / DEFAULT, so all work as sliders and on MIDI; colors as color inputs; no audio
- dark backgrounds are always pure black by default (decided 2026-11-24); a light paper (halftone sphere) stays light
- wide ranges (2026-11-24, after playing): scanline terrain lines up to 24 px; voronoi down to 0.5 cells per screen height;
  starfield forms up to 16x with a star grid that grows with them (fewer, bigger forms; still 4 cells per layer) and density
  down to 0.01; kaleido flower: sharp edges (hard cut + color bands), crisp (finer octaves + edge / fold lines), dirt (grain,
  specks, scratches, faded print; all 0 by default); dot matrix: 14 patterns (+ lines, diagonals, scanner, spiral,
  checker, rain, sparkle, radar, squares); endless corridor: the user added crazy / kaleidoscope / rainbow sliders;
  halftone sphere: dots up to 120 px, lines up to 24 px, a "Paper" slider (0 = transparent): the shader composes paper,
  fill, shadow screen and ink with straight alpha, so only the print covers the layer below (mix type A)
- transparent background for all generators (2026-11-25): a "Background (0 = transparent)" slider (bgAlpha, default 1,
  appended as the last input so the other parameter numbers stay); straight alpha out of the shader; the 3D solids
  (melting blobs, endless corridor) know their shape (hit, lines, edges, fill; fog counts as background); the other
  ones key their light against the background color (alpha = how much brighter than the background, the color
  un-mixed), so glow and lines fade out softly; checked in the output over another generator (mix type A)
- videoping fix found on the way (2026-11-25): the live layers were rendered right after egui painted the ui, with its
  blending still on; a generator with transparent parts blended onto its own last frame (trails), and multi-pass
  shaders that keep data in alpha broke as live layers; now the GL state is reset before the
  live instances render (the prepare renders already came after a reset)
- videoping fix found on the way: several passes with the same TARGET declared the sampler twice (did not compile); now one
  sampler per buffer name (unit test); the ai's shader prompt no longer promises FLOAT / WIDTH / HEIGHT for passes (ignored:
  every buffer has the output size and 8 bits)
- tested: every shader compiled and rendered in a running videoping (self-test + MCP load_file / frame), every 3D style
  looked at; GPU time per frame at 1080p on Intel Iris Xe (whole frame, varies up to 2x with the GPU clock): flat 2D ones 1-4 ms,
  3D / lissajous / starfield up to 10-15 ms (optimized: fewer segments
  outside the figure, adaptive segment count; starfield: 4 cells instead of 9; terrain: stops at the sky; blobs: centers
  once per pixel)
- starfield warp, streaks at high speed (2026-11-27): a streak longer than one grid cell is cut at the cell border
  (each pixel checks only its own cell and 3 neighbors), so at speed 3-8 with long streaks they stay about the same
  length instead of growing towards the edges; the user likes the look: kept as it is

## help button (2026-11-25)
- top bar, far right: "help" opens the online manual (https://videoping.net/manual.html) in the browser, at the
  chapter of the current tab (live: the screen, projection mapping, shader editor, midi mapping, ai tab); the hover
  shows the URL
- opened through egui's open_url (eframe feature "links", webbrowser crate: xdg-open on Linux)

## ◎ focus marker (2026-11-25)
- the hover shows what really follows the effect right now: per connected controller (its profile name) the
  parameter numbers its controls set through /sel/param/N (e.g. "Midi Fighter Twister: parameters 1–12"); no
  connected controller with such bindings: says so and how to map them (the "selected · …" parameters in the midi
  mapping tab); the manual explains ◎ with the effect rows too, not only in the Twister section

## version (2026-11-25)
- 0.0.1 (Cargo.toml is the one place); shown small next to the name in the top bar (hover: early alpha, licenses),
  also in the MCP server info and the videopong user agent

## finding the shader pack (2026-11-25, before the first packages)
- **beta since 0.1.2** (2026-12-29, the maker: "call it beta now everywhere"): "early alpha" becomes "beta" in
  the README, the start page (badge, the box "Beta, made with Claude", the download text, the footer), the
  install page (scripts/pages.py), the version's tooltip in the top bar and the release notes' install text;
  what it means stays said (rough edges, few tested machines, formats may still change)
- an installed videoping is started from the menu, not from the repository: the pack was found only because the
  current folder was a finder folder
- pack_dir(): $VIDEOPING_PACK, <exe>/../share/videoping/isf-pack (deb / rpm: /usr/bin -> /usr/share; Flatpak
  /app; the tarball's bin/ -> share/), the repository when run from target/release or target/debug, ./isf-pack;
  unit-tested with both layouts
- a new session's finder folders: the current folder only when it is not the home folder or / (from the menu
  that would scan the whole home), the Videos folder, the pack (not twice when the current folder contains it);
  existing sessions keep their folders
- the tests and the self-test use pack shaders (color-adjust, hex-pulse), so a clean checkout works

## packages and releases (2026-11-25)
- .deb (cargo-deb, metadata in Cargo.toml) and tar.gz (scripts/release-tar.sh, made from the .deb: one layout)
  for 0.0.1; Flatpak later (sandbox permissions for folders, MIDI, NDI), AppImage not (bundling GStreamer with
  VA-API / NVENC is fragile), rpm when someone asks
- the deb: Depends on the base + good GStreamer plugins (and the libraries it links, found by dpkg-shlibdeps);
  Recommends bad, libav, vaapi (hardware decoding, recording); the DejaVu font is built in since 2026-11-27
- GitHub Actions on a v* tag (or by hand without a release): Ubuntu 22.04 (oldest supported glibc), the tag must
  match Cargo.toml, cargo test, then a DRAFT release with the .deb, the tar.gz and SHA256SUMS; the maker writes
  the notes and publishes; since 2026-12-03 published right away, no draft (the maker: "switch it"): the notes are
  written in CHANGELOG.md before tagging, the checks (tag = Cargo.toml, website download button = version, tests)
  stop the mechanical mistakes, and the website's "download <version>" is right a few minutes after the tag push
- `videoping --version` prints the version and where the shader pack was found (checks an install)
- tested locally: the .deb and the tar.gz unpacked elsewhere find their pack from / and from home
- install.md: install from source also copies the pack to ~/.local/share/videoping/
- 0.0.2 (2026-11-27): undo / redo as a basic feature that was missing, and many fixes since 0.0.1 (the user: "it has
  many fixes, and undo"); released the same way
- release notes from CHANGELOG.md (2026-11-27): a section per version, written before tagging; the workflow takes the
  tag's section and adds how to install and the links (install guide, manual, website) into the release, so
  nothing is copied by hand (Claude has no access to the GitHub account)
- 0.0.1 released 2026-11-26 (tag v0.0.1, GitHub release with .deb, tar.gz, SHA256SUMS); the website's "get it"
  section points to releases/latest (download button, apt install line), the alpha box no longer says "no
  packages", the specs name .deb and tar.gz; install.md: the .deb brings the runtime requirements itself

## isf-effect/ and isf-generator/ out of the repository (2026-11-26)
- the only tracked files there were two test shaders (gameboy-camera, 0-id-display): removed; the tests, control
  tests and the self-test use pack shaders instead (decided by the user): color-adjust (parameter 1 = brightness
  -1..1, default 0: clamp, reset, Twister ring checks) and hex-pulse; the self-test's finder is the pack;
  scripts/mcp-test.sh uses pack shaders (rutt-etra, contour map)
- the user's private shaders in the two folders were byte-identical copies of ../shader/ivo-isf-*: the folders
  and the ivo-isf-* symlinks are gone from the working folder (the shaders stay in ../shader/)
- LICENSE-shaders.md: CC BY-NC-SA for isf-pack/
- checked: cargo test, the full self-test (all expected values), scripts/mcp-test.sh

## midi mapping tab fixes (2026-11-27)
- learn: one big full-width bar at the top of the addresses, always plum (the accent; asked: "learn should have a
  color"), "learn <address>"; without a device or an address it is dimmed plum and says what is missing; while learning it says which device to move a
  control on, click = cancel (asked: "learn should be more prominent")
- crash on deleting a profile: after "really delete?" the frame went on drawing with the deleted profile's index
  (out of range for the last profile); now the panel stops for that frame (GitHub issue #1)

## shader editor ai: faster, understands the shader (2026-11-27)
- the user: "not fast" and "not sure it understands the shader"; found: 3-4 round trips per request (get_shader,
  set_shader with the whole file, look, answer), the whole file rewritten for every change (thousands of output
  tokens), no documentation of the open shader, no slider values, effort "low" shared with the live chat, no
  videoping conventions in the prompt
- every user message now starts with [editor: ...]: file, compile state (errors by line), the slider values in the
  preview (animated ones with their range), what an effect previews on, the shader text when the model has not seen this version (its own edits count as seen)
- edit_shader: exact old -> new replacements (each old exactly once, applied in order, nothing changed on an error),
  compiled at once like set_shader; set_shader only for new shaders / rewrites; undo for both
- own effort for the editor (config ai_effort_shader, default medium), chosen above its message field; the live
  chat keeps its own (low)
- system prompt: understand first, edit_shader for changes, keep inputs (new ones at the end: renaming loses settings
  and MIDI mappings), the conventions (natural defaults / extreme ranges, straight alpha + bgAlpha, black, no audio,
  no bpm uniform, a few ms per frame)
- streaming (text while it is written) not done: later, if it still feels slow
- measured with the user's key (claude-opus-5-5): "make each hexagon slowly turn around its own center, with a
  slider" on hex-pulse: medium 17 s, 1 edit_shader, compiled first try, 1.8k output tokens, it also kept the turned
  hexagons inside their cells; low 4 s, simpler (corners clip, it said so); a code question on starfield-warp
  ("why fewer stars for big forms, why 4 cells"): medium 6 s, no tool call, correct, and it found a real limit
  (long streaks can cross more than one cell)
- self-test VIDEOPING_SELFTEST_AI_PROMPT for real runs (dev.md); the mock self-test still passes

## shader pack — effects built 2026-11-25
- folder `isf-pack/effects/`: 15 ISF effects written by Claude, CC BY-NC-SA 4.0, each with a .md doc (texts in
  a docs script: slider table, tips; strobe has a photosensitivity note): color adjust, invert, posterize,
  threshold, blur, sharpen, edges, mirror, kaleido, transform, pixelate, trails, strobe, rgb split, vignette
- the user's rule: at the defaults every effect looks natural / as expected (color adjust, sharpen at defaults
  change little or nothing), but every slider goes into the extreme (blur 400 px, pixelate 600 px, contrast /
  saturation 8, edges strength 40, rgb split 500 px, kaleido 64 segments, transform zoom 0.02-30, sharpen 20)
- one job per effect, light on the GPU (blur: 4 separable passes, 25 taps each, two rounds so big radii have no
  gaps; premultiplied in the buffers so transparent parts don't bleed dark)
- the effects keep the input's alpha (and move it with the picture in mirror / kaleido / transform / blur)
- luma key: not an effect, the mix types already do it
- chroma key (2026-11-27, after the alpha decision): the 16th basic effect; distance in YCbCr, the color compared
  relative to its brightness (a shadow on the screen keys out with it; near black it fades to the plain difference),
  a little brightness weight ("Brightness counts"); tolerance / softness; spill removal (the key color's chroma
  direction taken off what is kept); edge shrink / grow (min / max of the matte at 8 points); views: keyed / matte /
  only the key color; straight alpha out (matte x input alpha); tested on a green-screen test picture with a
  shadow and a green fringe over the dot matrix: clean matte incl. the shadow, fringe gone with spill or edge -6
- strobe: rate in flashes per second, or 0 = follows the Phase slider: animate Phase with the bpm for a strobe
  on the beat (no beat uniform in ISF); freeze mode holds the picture in a persistent buffer
- trails: decay scaled by TIMEDELTA (same look at any frame rate); at least one 8-bit step down per frame so
  faint echoes don't stay for ever; Clear is an event (map it to a pad)
- 17 more from the user's own collection (2026-11-25), brought in line with the pack: composite video glitch,
  frame difference (was framediff), halftone chaos, lidar scan (was v2), color isolate, duotone, feedback, fold
  colors, gradient map, hue rotate, rgb gain (the mini-* ones without "mini-"), motion history, optical feedback
  (was v2), optical feedback 3 tubes, optical feedback keyer, rutt-etra (was rutt-etra-2d), tracking hud; English
  labels (NAMEs unchanged), descriptions without host notes / "v2" / German slider names, docs in pack form (host
  requirements, Resolume input limits and v1/v2 comparisons taken out; a GPU-time line for halftone chaos, lidar scan,
  composite video glitch, optical feedback keyer, tracking hud), CC BY-NC-SA 4.0 with the pack credit (were CC0);
  the shader code is unchanged; the originals in ivo-isf-effects/ stay as they are; then yolo detect and blob
  detection the same way (about 8 ms); 35 effects in all
- color reduce (from mini-color-reduce, 2026-11-25): rewritten to work like the ColorReduce ffgl plugin (the N most
  common colors of the frame on a 6x6x6 grid, nearest color per pixel, palette rotate); mini-color-reduce only cut
  each channel into fixed levels, and the user's colorreduce.fs port kept counts and ranks in FLOAT buffers, which
  videoping makes 8 bit (ranks clipped at 1, counts rounded); now 8-bit safe: counts as 16 bits in two channels,
  ranks as whole bytes; the count split into 216 x 72 row counts plus a sum pass (one pass over all 9216 samples
  in 216 threads cost ~9 ms, now ~1-2 ms); kept: dithering and pixel size from the mini version
- decided 2026-11-27 (the user, after a test session): **the effect's alpha becomes the layer's alpha.** Before, the
  effect mix (the mixer's MIX_FS) wrote alpha 1 and used the effect's alpha as coverage over the unprocessed input:
  no effect could make anything transparent (transform / pixelate / vignette / strobe "transparent" showed the
  unprocessed picture) and any effect made a transparent generator opaque, even showing the hidden colors of its
  transparent parts (a flat olive surface over contour-map with hue-rotate)
  - FX_MIX_FS (gfx.rs), only for effect chains (instances and output effects); the layer mixer is unchanged: the
    effect's output replaces its input, alpha included, blended premultiplied: A = crossfade by the amount, Lk / iLk
    = by the luma key of the effect's output, add = the effect's light added (alpha = the larger one); channels
    switched off keep the input
  - the six per-pixel color effects from the user's collection (color isolate, duotone, fold colors, gradient map,
    hue rotate, rgb gain) wrote alpha 1: now they keep the input's alpha; effects that redraw the whole frame
    (feedback, rutt-etra, HUDs, lidar, halftone chaos, ...) keep alpha 1
  - the user's optical-feedback-keyer is not affected (its key lives in its feedback buffer; it writes alpha 1)
  - checked with ~/videoping-alpha-test.json (dots in layer 3, each case in layer 2): all cases as intended;
    effects on opaque pictures look as before; tests and self-tests pass

## symbol font built in, screens from the window system (2026-11-27)
- the ui symbols (▶ ◀ ↑ ↓ ≡ ◎ ⚠ ...) come from DejaVu Sans, now built into the binary (assets/fonts/DejaVuSans.ttf,
  unmodified 2.37, Bitstream Vera license in assets/fonts/LICENSE-DejaVu.txt, installed with the docs): before,
  five fixed system paths (Fedora's, for one, was missing) and boxes without the font; +0.7 MB; Noto Symbols 2 from
  the system stays an extra fallback; fonts-dejavu-core is no longer recommended by the .deb
- the output screen list: before, the kernel's DRM connectors (/sys/class/drm, sorted by name) while the fullscreen
  window goes to the window system's N-th monitor (egui: available_monitors().nth(N)); nothing kept the two orders
  the same (docks, USB-C / DisplayLink, NVIDIA + Intel, replugging): "HDMI-A-1" could put the output on another
  screen. Now the list is the window system's (winit via eframe's window), every 3 s: number, name, resolution,
  position, "videoping is here"; Wayland lists the same screen twice here (same name, size, position): shown once,
  the button stores its first index; a chosen screen that is gone says so
- checked: one laptop screen shows as "1 eDP-1 · 3072×1920 · at 0, 0 · videoping is here" (was listed twice before
  the dedupe); a second screen still needs a check with a real projector

## screenshots (2026-11-27)
- all 11 pictures in website/img renewed (they still showed a "sequencer" tab, the old gameboy effect with German
  labels, the old test generator, "effects 2/4"); now: version and help in the top bar, the pack shaders (hex pulse,
  pixelate with its row of choice buttons, color adjust), the learn bar, the editor's effort row
- scripts/screenshots.py makes all of them from self-tests (one per picture, own folder, never the user's data;
  ai pictures with the mocks scripts/ai-mock-live.py / ai-mock-shader.py, no key); crops for a 3000x1818 window;
  the top bar is stitched (tabs + right side, without the empty middle)
- what they show (the user: no color-bar test clip, not the "tunnel" clip; then: not kaleido flower + corridor, "the
  weakest generators of the pack, not graphic enough"; previews of six combinations, the user chose the starfield
  with geometric forms): four kinds of sources: the pack's melting blobs as a wireframe (layer 1, transparent
  background), an NDI source (a second self-test videoping sends the starfield warp, mixed forms at size 6, as
  "starfield"; layer 2, luma key: NDI pictures are opaque, the key lets the recording through), the user's last
  recording (layer 3), the first videopong.net clip of "arrow"
  (selected, pixelate with its choice buttons + rgb split); the finder shows only those two clips; the videopong
  picture shows the "arrow" search
- the session in the pictures outputs 30 fps and the NDI sender 25 fps: at 60 the laptop (two clips decoded, NDI
  received, a 3000x1818 window, a second videoping sending) showed "⚠ 35 / 60 fps" in every picture; the top bar is
  stitched where the right-hand group really starts (it moved with the undo buttons)
- the selected clip's two effects are both unfolded (the user: "the prepare needs to expand the effect"); the
  videopong clip gets a short link name ("Arrows and Circles"): a long name widens the finder column and shifts
  every crop to its right; --only <names> renews just some pictures
- self-test: VIDEOPING_SELFTEST_SESSION=<json> (a session instead of the built-in one, no mouse script),
  VIDEOPING_SELFTEST_SHOT_AT=<seconds> (a later screenshot, e.g. until NDI shows)

## undo (built 2026-11-27; designed 2026-11-24, see the decisions below)
- undo only undoes what you are looking at: one history per tab, never a change in another tab "in the background"
- live tab: one history for the whole session (prepare grid, detail: parameters, ranges, animation settings, effects
  added / removed / reordered / moved, mixer, output effects, master, bpm, output options, finder folders and
  favorites, "new" and "load"), live instances included (the output changes with the undo: it is all on screen)
- projection mapping tab: the preset shown (slices, masks); midi mapping tab: the profile of the selected device
  (bindings, orientation); choosing another preset / profile is no step (undo never writes one preset's state into
  another); creating, renaming, deleting presets / profiles are file operations: not undone
- shader editor: its own text undo (Ctrl+Z in the text field); ai tab: its undo next to each change
- Ctrl+Z, Ctrl+Shift+Z / Ctrl+Y and the buttons ↶ ↷ in the top bar act on the open tab (not while a text field has
  focus: it has its own); hover: what would be undone; the status line: "undo: <what>"; 100 steps per tab, lost on
  restart
- steps: after a finished action only (no mouse button down, no text field in use, no midi control moved in the
  last 0.4 s), checked at most every 0.3 s: a whole slider drag = one step, a knob turned continuously = one step;
  midi changes are steps like mouse changes (in the tab their target belongs to: mostly live)
- not undone: REC (not in the session), the bpm tap (the change it makes is taken without a step), blackout / freeze
  (one-shot output actions, not saved), where you look (page, selected slot / layer stay as they are on undo)
- how (undo.rs): a history keeps copies of the tab's state; a state's comparable form (JSON without page / selection /
  next id, without the value of a running animation, which moves by itself) is hashed; a different hash = a step,
  labeled from the first difference ("slot 9 (testclip) · effect 1 (color-adjust) · Brightness", slider labels from
  the shaders; "slice 1 (left box)"; "binding 57 (/master/freeze)"); undo puts a copy back: the renderer keeps what
  each id has (a clip plays on, effects keep their buffers), what is gone is freed, what comes back is built again
- cost: 0.8 ms per check with the user's real session (865 KB autosave), about 3 times a second while idle; memory:
  a copy of the session per step (some tens of MB for 100 steps of a big session)
- tested: unit tests (steps, undo / redo, limit, running animations and navigation not counted, labels); self-test
  VIDEOPING_SELFTEST_UNDO (a parameter, undo, redo; an effect removed, undo; a mapping slice moved, undo in the
  mapping tab; the clip keeps playing throughout); the midi self-test (a learned binding: undo removes the
  orientation step, then the binding; redo brings it back)

## effect stack: no more creeping scroll (2026-11-27)
- the user: "if i collapse the first effect the second effect is immediately pulled upwards, but the parameters ...
  are scrolled top-down very slow"; cause: the effect stack (a drop area) stretches to the bottom of the visible
  column, and that height was measured from the screen, so it depended on the scroll position: scrolled down, the
  content grew with it (no real bottom: the self-test scrolled to 544,363 px), and after folding an effect the column
  crept back ~7,000 px per frame (not settled after 40 frames)
- now measured from the top of the scrolled content (the column's scroll area tells it): the bottom is the real
  content end (858 px in the same test), and after folding the column is in place the next frame
- the same for the output effects in the mixer column; self-test VIDEOPING_SELFTEST_FOLD

## layer mix animation (2026-12-01)
- the user: the layer mixer's slider like a parameter slider, with all its features (play forward, backward,
  jumpcut ...); effect mix sliders stay percent sliders
- its look (the user: optically different, same function and style): the bar fills from the range start to the value
  in the layer's color (layer 1 blue, 2 green, 3 orange: colors are reserved for the layer color code, and this is the
  layer's amount), the value in percent; handle, [ ] limits and the transport row as on parameters
  (widgets::range_slider_styled; parameter sliders stay neutral)
- column widths by default (2026-12-01, asked by the user): the prepare grid 450 (the master's transport row fits on
  one line), the prepare detail and the mixer / output column share the rest equally; the panel ids got a version
  ("grid_col_v2", "detail_col_v2") so the new widths apply once also to a layout saved before
- the same for every effect's mix (EffectInst.mix_anim, filled in plum: the layer colors stand for layers) and the
  master brightness (Master.brightness_anim, plum, on its own line below BLACKOUT / FREEZE; during a blackout the bar
  shows 0 %, pulling it up ends the blackout, the range limits stay editable) (2026-12-01, asked by the user); the old
  percent sliders are gone
- Layer.mix_anim: an AnimParam (0..1); the renderer ticks it every frame (jumpcut on the bpm like parameters) and
  copies its value into mix.amount, which everything else reads as before (mixer shader, luma key cut, MIDI rings,
  MCP); sessions from before have none: made from the saved amount
- setting the mix (/layer/N/mix: MIDI, MCP, ai; Layer::set_mix) sets the value and the animation together; a running
  animation moves on from there (as parameters do); nothing writes mix.amount directly any more
- undo: mix.amount is left out of the comparison (it follows the animation), the animation's value only counts
  while it is paused
- undo histories now take their starting point at once, even while a controller sends: before, a busy controller
  could delay it past the first change (the midi self-test found that), which then could not be undone
- tested: unit test (old sessions, set, undo key); self-test VIDEOPING_SELFTEST_LAYERMIX (bouncing 0.2..0.8: the
  amount moved 0.21..0.80 over 2 s; /layer/1/mix while bouncing sets the value, the animation goes on); the normal,
  undo and midi self-tests

## test grid: corner names per slice (2026-12-01)
- the user: the test grid should say "top left", "top right" ... in the corners; decided: per slice (not the
  composition's corners, which only slices touching them would show): with the test grid on, every slice shows its
  four corner names (TOP LEFT, TOP RIGHT, BOTTOM RIGHT, BOTTOM LEFT: the names of the corner fields), an arrow (orange since 2026-12-10)
  in each corner (pointing into it: readable also when the slice is turned) and its number from the list in the
  middle; drawn in the slice's own space, so they warp with it; on the projector, NDI and the recording when the
  mapping goes there
- SLICE_FS: a 5x7 pixel font (only 0-9 and B E F G H I L M O P R T), labels on a dark box; sizes from the slice's
  shape on the output (average of opposite edges): a font cell at most 1.1 % of the slice height and small enough
  that BOTTOM RIGHT fits in half the width; the number up to 4 % high
- checked in the mapping self-test (a tilted slice and one with a mask); its pixel checks unchanged
- the slice and mask lists: the whole line up to the × selects (before only the name was clickable)

## test grid: a test pattern without plum (2026-12-10)
- the user: plum marks the slices and handles in the mapping views, so the test grid must not use it; use the
  three layer colors and make the pattern more interesting. Decided: GRID_FS draws only the layer colors (blue
  #1B6898, green #388E3C, orange #C8640A), greys and white; the slice labels too (arrows orange, number white)
- the pattern, each part with a job on the wall: square cells with quarter subdivisions; border with corner
  brackets; orange diagonals corner to corner (keystone); a big blue circle and a green circle in each corner
  (round = no distortion); a white centre target; colour bars (the three layer colors, white: channels) and an
  11-step grey ramp (gamma, black level); 1 px stripe patches left and right (focus); a blue radar sweep in the
  big circle, one turn in 4 s (the picture is live, motion is smooth)

## prepare detail: L1 L2 L3 buttons (2026-12-01)
- the user: going live needed dragging the thumbnail onto a layer (or knowing that double-click loads into the
  selected layer); wanted a shorter way that also picks the layer. Decided: L1 L2 L3 buttons in the prepare detail,
  next to duplicate, in the layer colors: one click loads the selected instance into that layer and selects the
  layer (Session::load_into_layer); the button of the layer it is live in is filled; while it is live in another
  layer the other buttons are greyed out (an instance plays in one layer only, as with drag and double-click)
- no right-click menu on the thumbnails (the user: no)
- clicking the filled button (the layer it plays in) takes it off that layer, like × in the mixer (the user)
- the "live in L2" text next to the name is gone: the filled L button (and the layer-colored frame) show it

## previews show the alpha (2026-12-01)
- found by the user: shape-morph (thin lines, Background 0) under pixelate showed the lines in the preview but not in
  the output. Pixelate samples one point per cell (the cell center), so with 2 px lines almost every cell is
  transparent; the effect mix keeps the input's colors under fully transparent pixels (alpha 0). The previews drew
  the texture's colors without the alpha (egui blends premultiplied; our textures are straight alpha), so they showed
  those invisible lines, and semi-transparent parts at full strength (brighter than in the output)
- now: the prepare preview, the finder preview and the shader editor's preview are drawn full size over a dark
  checkerboard (alpha applied; grey only, colors are for the layers; cell = 1/24 of the height); the instance gets
  that view only while it is shown there (Renderer::view_ids, freed otherwise); the thumbnails in the grid and the
  mixer are the 256x144 thumbnail with alpha over black (what the layer adds to the output; before, live and selected
  cells used the full texture); the MCP / ai "frame" snapshot is over black too (the ai sees what the output gets)
- blit has an alpha mode (gfx::Alpha: Drop as before for sources and the output, OverBlack, Checker)
- measured with the user's session: the bright lines in the prepare preview and the output now 199 / 195 (of 255)

## pixelate: steerable sample point (2026-12-01)
- the user likes pixelate's look over thin lines (one point per cell: only a few cells light up) and wanted it kept,
  but steerable, plus a way to get the lines. New inputs at the end (saved settings and mappings stay):
  "Sample" one point (default, the look as before) / average / brightest; "Sample point x / y" (-0.5..0.5, where the
  one point sits in its cell; animated, the dots light up wherever it crosses something); "Sample scatter" (a random
  offset per cell, the lit dots no longer in rows)
- average / brightest: a 6 x 6 grid of points per cell (average in premultiplied form; brightest = highest
  luminance x alpha); measured over shape-morph at 1080p: one point ~1 ms, average / brightest ~4 ms (noted in the
  doc)

# ideas

Ideas that are not built yet are collected in [ideas.md](ideas.md).

## manual: the shader pack tables grouped (2026-12-11)
- the user: the generators and effects in the manual need a useful order (the generators were in the order they
  were written, the effects' "first 16 = basics" was broken by new ones slotted in); decided: grouped by what
  they do on stage, A–Z within a group, a heading row per group
- generators: patterns & lines, graphic & graffiti, organic, depth & flight, retro screens; effects: basics
  (the 16 natural ones), color, light & glow, analog & print, glitch, feedback, motion & machine vision
- a new pack shader goes into its group (AGENTS.md); the finder stays A–Z
- the group rows stand out (the user: the first ones were "way too invisible"): a band in the panel color,
  uppercase bold title, a plum bar on the left and a plum line below, space above each group

## window capture (2026-12-13)
- the user: explore a suite of Linux tools (TiXL, Hydra, Blender, Pure Data …) with videoping as the final
  mixer; window capture opens videoping to every program with a window, also without NDI
- how: the desktop's ScreenCast portal (xdg-desktop-portal over D-Bus, crate gio) shows its own picker (on
  Wayland the only way to see another program's window): a window or a whole screen (types 1+2), pointer
  hidden, remembered (persist_mode 2: its restore token is saved in the source, the next start skips the picker
  where the desktop allows it; a new token from the portal replaces the saved one); the stream is a PipeWire
  node read with GStreamer's pipewiresrc (always-copy) -> appsink RGBA on its own thread, latest frame wins
  (like the NDI receiver); the window's real pixel size, a new size at any frame (resized window)
- tested by hand on COSMIC (Pop!_OS 24.04) first with a Python test: windows and screens (no virtual
  monitor), the restore token skips the picker, a covered or minimized window keeps playing, a resize
  changes the stream size from frame to frame without a break, a still window still sends ~45 frames/s
- finder: inputs → windows has one entry "▣ a window or screen…": a click (or double-click) = the picker,
  then a new instance "window N" in the first free slot (selected, its page shown); dragged onto a slot = the
  picker, then that slot (replaced, unless live); while the picker is open the entry says so; cancelled or
  failed: the status line says it; a click is enough because there is nothing to preview
- prepare detail: "window capture", pick again (the picker for another window), the state (size @ fps, waiting
  for the picker, nothing picked, the error), size fit / fill (choice row), crop left / top / right / bottom
  (0–45 % each, the parameters' slider look without range brackets: a crop is not animated;
  widgets::value_slider); fit / fill and crop in the blit (gfx::blit_full)
- a capture keeps running while its instance exists (not stopped after 10 s unused like clips and NDI:
  restarting could bring up the picker again)
- no alpha (a window is opaque): layer with luma key; the .deb recommends gstreamer1.0-pipewire; without it the
  detail says to install it; MCP cannot start a capture (the picker needs a person)
- not self-tested (the picker needs a person); the rest of the app's tests unchanged

## cameras and capture devices (2026-12-13)
- the user: cameras next; USB HDMI capture devices are the same thing (UVC: Linux lists them as video devices
  like webcams), also phones as webcams and virtual cameras (v4l2loopback, OBS)
- finder: inputs → cameras lists the V4L2 devices by name (GStreamer device monitor, refreshed every second:
  plugging shows up); a device with only grey modes (a laptop's infrared camera) gets "· grey"; click = preview,
  double-click / drag = into a slot (like NDI); hover: device path and best mode
- modes from the device's caps (fixed sizes, frame rate lists); new instances get the best one: the most pixels
  at >= 25 fps (else the most pixels), then the higher rate, then raw before MJPEG (cheap HDMI dongles: 1080p
  smooth only as MJPEG); v4l2src -> caps -> decodebin -> RGBA appsink
- prepare detail: "camera" + name, size @ fps or the error ("not connected", "in use by another program?"),
  mode (dropdown: best + every mode), fit / fill and crop (shared with window capture: frame_controls)
- a device can be opened by one program at a time: the renderer opens each device once (Renderer::cameras) and
  every instance and the preview share its frames (each keeps its own last seen frame); a mode change sets it on
  every instance of that device; closed 1 s after nothing rendered it (not live, not selected, no preview: the
  user wanted the webcam light off; first 10 s, too long); a failed open is retried every 3 s (plugged in again)
- the device is stored by path (/dev/videoN) and name; a replugged device that gets another path has to be
  added again (not matched by name yet)
- no alpha, HDCP sources black, the device's audio ignored
- self-test VIDEOPING_SELFTEST_CAMERA=<device> (a real camera); tested with the laptop webcam: 1920x1080 MJPEG
  at 30 fps
- on the website / in the manual (2026-12-13): the start page's sources are six cards in 3 columns (clips,
  generators, NDI, cameras ◉, other programs ▣, videopong.net), the hero names cameras and windows, the specs
  have an "inputs" row; the manual's source table and badge list have ◉ camera and ▣ window capture

## midi for the favorite parameters: /fav/N (2026-12-13)
- the user (a Midi Fighter setup): MIDI access to all favorite parameters in one row: first the global (output)
  effects' favorites, always top to bottom, only sliders; then the instance's, then its effects'; "instance" =
  always what plays in the currently selected layer (not the selected prepare slot)
- registry addresses /fav/1, /fav/2 … (and /fav/N/reset): the output effects top-down, then the selected
  layer's generator, then its effects top-down; in each shader its favorites in the ui's order (the input
  order); only sliders: float, and long without labels (no bool, choice, color, point2D); each resolves to the
  absolute address (/out/fx/K/param/P, /layer/N/param/P, /layer/N/fx/K/param/P) for get / set, so LED / encoder
  feedback works as for every address (they are in the list with their own label)
- effects switched off are left out (the user: enabling / disabling an effect rearranges the knobs; first they
  counted); starring or unstarring shifts the numbers after it
  (by position, like /sel/param); selecting another layer moves the knobs to its favorites
- the favorites live in IsfInfo.favorites: from the header at parse, kept current by the app every frame for the
  shaders /fav can reach (Favorites::get: header or config, a file looked at once a second)
- unit test control::favorites_in_a_row
- an effect's mix slider can be starred too (the user, same day): a star left of the slider (on hover, ★ when on,
  as at a parameter); stored in the same favorites list as "@mix" (no input NAME starts with "@"; kept first,
  the mix sits above the parameters; isf-extensions.md); in /fav it comes before that effect's parameters
  (…/fx/K/mix); a starred mix alone does not fold the parameters away
- an effect mix's default is always 100 % (the user): a right click on the mix slider and a reset over MIDI
  (/fav/N/reset, …/fx/K/mix/reset) put it back to 100 %, range open, animation off (EffectInst::reset_mix)
- the built-in Midi Fighter Twister profile uses /fav/1–12 on columns 1–3 (push = /fav/N/reset) since 0.0.7
  (the user: the manual still described /sel/param; decided: the built-in follows the favorites, /sel/param
  stays as an address for "the effect opened last"); the MIDI self-test stars the clip effect's brightness in
  memory only (Favorites::selftest_set) and checks /fav/1 and its ring

## jumpcut independent of the bpm (2026-12-13)
- the user: a way to set how often a jumpcut jumps without the bpm; before, a jumpcut always jumped every N beats
  (Speed.beats), also with bpm off
- decided: with bpm on, every N beats as before; with bpm off, a rate of its own: Speed.jump_hz, jumps per second
  (0.05–30, default 2, saved; older sessions get 2); in jumpcut + free the transport row shows "jumps/s" (a clip
  also keeps its playback rate: it plays between the jumps; a parameter's cycles/s mean nothing in jumpcut and
  are hidden); ½x / 2x change the jump rate then
- timing: Speed::jump_beats(bpm) turns the rate into beats at the current bpm, so the instance's beat clock still
  fires the jump (FrameCtx::jump); the rate in seconds does not change with the bpm

## website: four sections boiled down to two (2026-12-16)
- the user: "made with claude", "show-safe", "one program" and "under the hood" boiled down to what a user of
  the tool needs; decided: two sections
- "built for the stage" (#safe): the four show-safe points (shorter), and "one program" as one line below them
  (mapping, shader editor, 27,000 clips, MIDI learn, recording built in)
- "the facts" (#claude, so old links still land there): specs cut to what decides "does it run for me"
  (platform, inputs, output, control, mixer, written in Rust: one line instead of the "Why Rust" block; gone:
  OpenGL, ISF details), then "Early alpha, made with Claude" as one paragraph and two numbers (0 lines typed by
  hand, 3½ weeks of evenings); gone: the "how it is made" boxes, the line count, the first-line date
- section menu: "on stage" and "facts" instead of "made with Claude"

