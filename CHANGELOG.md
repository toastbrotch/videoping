# Changelog

What changed in each release. The release workflow puts the section of a version into its GitHub
release (`.github/workflows/release.yml`); write it before tagging.

## 0.1.2

*This is the end … of 2026, possibly. Resolume's DXV plays, the manual learned to move, and one last generator
before the fireworks.*

- **DXV clips play** (Resolume's codec, .mov): DXV3 normal quality and the older DXV, with or without
  transparency. Like HAP, the frames go to the graphics card still compressed, so your Resolume library plays
  as it is: forward, backward, scrubbing, all at full speed. A 1080p60 DXV clip costs about a quarter of one
  CPU core. Checked frame by frame against ffmpeg on six clips from 540p to 4K. DXV3 high quality does not
  play yet (the slot says so). videoping plays DXV, it does not write it: REC and bake write mp4 or HAP.
- **The manual moves:** four short movies show playing a set, effects, animating a parameter and baking, plus a
  picture of a shader's documentation window. They play while they are on screen; a click opens them big.
- **Fix:** a very short clip (a single frame) with its in point moved made videoping crash.
- **1 new generator in the pack** (now 40): neon mandala.
- **videoping is a beta now** (no longer "early alpha"): the main features are in place; it is still young
  and tested on few machines, so expect rough edges and please report what breaks.

## 0.1.1

*The ai learns your controller, and five new generators.*

- **Mapping a MIDI controller with the ai** (midi mapping tab → right column → ai): the ai asks you to press
  or move one control at a time and listens; nothing fires while it listens. From three corners of a pad grid
  it works out the whole grid, writes the bindings (button mode and LEDs follow the address), and tries LED
  colors with you. It asks before every change, and every step can be undone. Not with local Claude Code.
- **Live tab:** the mixer / output column has the same margins as the side columns, so its preview and
  effect area line up with the prepare detail.
- **Midi mapping tab:** the address field of a new binding keeps its width.
- **5 new generators in the pack** (now 39): block mosh, block mosh XL, clockwork, glyph morph, particle swarm.

## 0.1.0

*HAP. The codec VJs actually use: straight onto the graphics card, in and out.*

- **HAP clips play:** HAP, HAP Alpha, HAP Q, HAP Q Alpha and HAP Alpha Only, in .mov. The frames go to the
  graphics card still compressed and the card unpacks them itself, so a HAP clip costs almost no CPU:
  three 1080p60 HAP layers take under half a CPU core on a laptop, the same clips as H.264 almost two.
  Backward and scrubbing are as smooth as forward. Checked against ffmpeg's own HAP test files and a
  Resolume clip. HAP R does not play yet (the slot says so).
- **Clips keep their transparency:** a HAP Alpha clip shows the layers below it (mix type A).
- **Recording and bake in HAP** (config tab → recording → format: mp4 or HAP): REC writes HAP and needs no
  hardware encoder any more; a bake writes HAP Alpha and keeps the slot's transparency. Standard HAP .mov
  files, crash-safe like the mp4 recordings, about 5–10 times bigger than H.264.
- **Fix:** clips with a sound track had a broken transport (the position jumped to the end, so forward,
  backward and bounce did not work). The sound is now left out entirely; videoping plays no sound.
- **4 new generators in the pack** (now 34): circuit lightning, circuit strike, line machine, parallel lines.

## 0.0.9

*videoping bakes now — just in time for Christmas. With a tree, an ugly sweater and fireworks.*

- **Bake:** a prepare slot into a clip. Set the length (1–600 s, default 10) in the prepare detail and
  press **bake**: videoping renders a copy of the slot with its effects frame by frame, without dropped
  frames, at the output size and frame rate, using only what the live output leaves over. The clip goes
  into the recording folder and into the next free slot after the original; × cancels. Clips, NDI and
  cameras bake in real time; transparency becomes black.
- **Effect order with ↑ ↓:** every effect row has the arrows, like the mixer layers (dragging still works).
- **4 new shaders in the pack** (now 46 effects, 30 generators): **basic time** (delay, echo, freeze,
  choppy frame rate, stutter on the beat, time displacement, glitch and weirdness), **xmas tree**,
  **xmas ugly sweater** and **new year's fireworks**.
- **Generators & effects page** on the website: every shader of the pack with a picture, footprint,
  parameters and documentation, and a download as plain ISF.
- **Manual:** the live tab with its parts boxed and numbered, for a first look; pictures open big on a
  click.

## 0.0.8

*videoping hears the beat now. And it brought a friend: your own Claude Code.*

- **Audio input** (config tab → audio): videoping listens to any input — a microphone, line in, an audio
  interface, or what another program on the same computer plays (no cable). Device, channel, gain and a
  level meter; it only listens, nothing is played. It takes under 1 % of one CPU core, shown by its own
  meter.
- **Auto bpm:** the tempo from the music, the bass is the beat. Switch on **auto** next to TAP: the beat
  dots follow the music, also through tempo changes. A click on the first dot sets beat 1; ½x / 2x pick
  the multiple; an offset (±300 ms) moves the beats earlier or later. Tapping or moving the slider turns
  auto off. MIDI: `/bpm/auto`, `/bpm/one`.
- **Local Claude Code in the ai tab:** the chat runs in your own Claude Code, with its login and plan
  (no API key). The MCP servers you added to it come along, so other programs join the same chat: e.g.
  a motion graphics program like effectcraft renders a clip for the show into a finder folder. It gets
  no shell or file tools; another program's tools always wait for apply / skip.
- **The config tab:** all settings in one place, all in view, nothing folds: output (resolution, screen,
  fullscreen, NDI, GPU), videoping (display, recording, audio, MCP), the finder folders and the ai
  connection (provider, key, url). The live tab ends at record; the ai tab keeps model, effort and
  "ask before changes" for the show.
- **Tabs by use:** live · shader editor · ai for the show, then projection mapping · midi mapping ·
  config for the setup.
- **Contrast:** the darkest text is brighter everywhere (hints, notes, counts: now 4.7 : 1), and a new
  option **contrast: high** (config tab → display) for bright rooms and tired eyes: brighter text and
  lines, darker panels, lighter buttons. The layer colors and plum stay as they are.
- **2 new effects in the pack** (now 45): **basic picture** (crop, flip, rotate, zoom, mirror, border) and
  **basic color** (levels, white balance, curves, toning and eight looks).

## 0.0.7

*My name is Ping, videoping. Licensed to mix — with a window, a camera and a knob for every
favorite. Groovy, baby.*

- **Window capture:** a window or a whole screen of another program as a live input: TiXL, Hydra in
  the browser, Blender, Pure Data … In the finder under **inputs → windows**: a click (or a drag onto
  a slot) opens the desktop's own picker. The window keeps playing when it is covered or minimized,
  and the session remembers the pick. Needs `gstreamer1.0-pipewire`.
- **Cameras and capture devices:** webcams, USB / HDMI capture devices and virtual cameras under
  **inputs → cameras**, found by themselves when plugged in. The best mode is picked automatically
  and can be changed. A camera is shared by every slot that uses it and closes (its light goes off)
  a second after nothing shows it.
- **Fit, fill and crop** for windows and cameras: fit all of it in, fill the output, cut away bars
  and borders at each edge.
- **The finder's "NDI sources" is now "inputs"**, with the groups windows, cameras and NDI.
- **Favorites on MIDI knobs:** `/fav/1`, `/fav/2` … reach your favorite sliders in one row: the
  output effects' first, then those of what plays in the selected layer (its generator, then its
  effects). Switched-off effects are left out. Put them on a Midi Fighter Twister and the knobs
  follow the layer you select. **The built-in Twister profile now does exactly that** on its 12
  parameter encoders (before: the effect opened last, still available as `/sel/param/N`).
- **Star an effect's mix:** the mix slider has a favorite star too and joins the row. A right click
  (or a knob's push) puts an effect's mix back to 100 %.
- **Jumpcut without the bpm:** with bpm off, a jumpcut now jumps at its own rate, **jumps per
  second** (½x / 2x change it); before, it always followed the beats. With bpm on it still jumps every
  N beats.
- **The manual's shader tables** are grouped by what the shaders do, A–Z within a group.

## 0.0.6

- **19 new shaders in the pack** (now 27 generators and 43 effects):
  - generators: bauhaus grid, ferro goo, fractal machine, graffiti flow, graffiti shapes, highway
    tunnel, iso city, iso cubes, orbit sketch, orbits, sliced object, truchet flow;
  - effects: aura rings, aurora mosh, copy machine, digital breakdown, light contours, light curtain,
    neon rim.
- **The finder remembers itself:** the open category and the folders you opened stay as you left
  them after a restart (before, "clips" was always open).
- **Into the grid stops the preview:** a file that goes into the prepare grid (double-click or drag)
  stops the finder preview.
- **Effects only onto filled slots:** dragging an effect, only the slots with a clip or generator
  light up; an empty slot has nothing to put it on.
- **New mapping test pattern:** drawn in the three layer colors instead of plum (which marks the
  selected slice): diagonals and circles for keystone and distortion, color bars and a grey ramp,
  fine stripes for focus and a turning sweep that shows the picture is live.

## 0.0.5

- **Prepare grid size:** columns × rows in general config, 1–8 each (default 4 × 8; 8 × 8 fits a
  Launchpad or an APC mini). Clips keep their slot number and just move to other pages.
- **Footprint instead of warnings:** every shader says how much of a frame it takes: light, medium
  or heavy, the same three steps as the resource meter. The finder shows them as the meter's bars,
  greyed, before a shader runs. Flashing is described in the documentation, not flagged.
- **Documentation only inside the shader:** a Markdown file next to a shader is no longer read.
- **"ISF, a step further":** a new page on the website explains videoping's additions to the ISF
  format and why (videoping.net/isf-extensions.html).
- Fix: two test copies of pixelate ("pixelate 2", "pixelate 3") that slipped into the 0.0.4 shader
  pack are gone.

## 0.0.4

- **Favorite parameters:** hover over a parameter name and click its ☆: favorites come first, the
  others fold away under "other parameters". The stars are saved in the shader file itself (other ISF
  programs ignore them); a shader that cannot be changed keeps them in the config.
- **save as…** on every effect and generator: a copy of the shader with the current values as its
  defaults, plus how its parameters are animated and an effect's mix. The effect or generator then
  uses the copy (nothing visibly changes, MIDI keeps working); added again later, it brings back the
  same look. The name counts on: "pixelate 2" → "pixelate 3".
- **Shader documentation inside the shader:** the pack's .md files moved into the ISF headers
  (a description per parameter, a warning for heavy shaders, tips), so a shared shader brings its
  documentation along. Any ISF shader with a description now shows it on hover and in "?". The
  keys are written down as a proposal for other hosts (`isf-extensions.md`); an .md next to a
  shader still works.
- **Dialogs stand out:** a plum frame and a deep shadow; quit, new and save as dim the rest of the
  ui more.
- More space around choices, checkboxes and colors in the parameters.
- Robustness: a broken video or NDI frame is skipped instead of risking a crash.

## 0.0.3

- **Onto a layer in one click:** L1 L2 L3 buttons in the prepare detail put the selected clip or
  generator on a layer; the filled button shows where it is live, clicking it again takes it off.
- **Mix and brightness animate like parameters:** layer mix, effect mix and master brightness are
  parameter sliders now, with loop / once / bounce and bpm, and they are undone like other changes.
- **Previews show transparency:** the big previews draw transparent parts over a checkerboard,
  thumbnails over black; before, a preview could show what the output did not.
- **Projection mapping:** the test grid writes the corner names, arrows and the number into every
  slice, so you see on the wall which corner is which; the whole row in the slice and mask lists
  selects.
- **Pixelate** gets a sample setting (one point / average / brightest), a movable sample point and
  scatter; the default looks as before.
- The prepare column is wide enough for its transport row; prepare detail and output are the same
  width.

## 0.0.2

- **Undo / redo** (Ctrl+Z, Ctrl+Shift+Z, ↶ ↷ in the top bar): one history per tab; changes from a
  MIDI controller are undone like mouse changes; clips keep playing.
- **Effects make transparency:** an effect's alpha becomes the layer's alpha, so "transparent" in
  transform / mirror / kaleido, transparent vignette edges and pixelate gaps and the strobe's
  transparent flash now work; transparent generators stay transparent under effects.
- **New effect: chroma key**, plus 20 more effects in the pack (36 in all) and two new generators
  (synthwave, CRT TV).
- **Shader editor ai** understands the shader better and answers faster: it gets the shader, its
  documentation and your slider values, and changes only the parts that need changing.
- The ui symbol font is built in; the output screen list shows exactly where fullscreen goes; the
  choices of generators and effects are buttons; a big learn button in the midi mapping.
- Fixes: deleting a MIDI profile no longer crashes (#1); folding an effect no longer makes the
  column creep.

## 0.0.1

- First public alpha: 3 layers with a prepare lane, ISF generators and effects (15 generators in the
  shader pack), clips, NDI and videopong.net, MIDI controllers, projection mapping, recording, NDI
  output, an ai in the booth (ai tab, MCP), the shader editor.
