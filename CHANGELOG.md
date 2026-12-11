# Changelog

What changed in each release. The release workflow puts the section of a version into its GitHub
release (`.github/workflows/release.yml`); write it before tagging.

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
