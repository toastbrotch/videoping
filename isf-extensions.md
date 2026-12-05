ISF, a step further
===================

videoping runs [ISF](https://docs.isf.video) shaders as they are, and adds a few keys to the ISF header
so a shader can carry more inside its own file: its documentation, the parameters you play most,
and a look you saved. Other ISF programs still load these shaders: they skip keys they don't know.

This page explains what the keys are, why they look the way they do, and how other programs can use
them. It is a proposal: videoping and its shader pack use it since version 0.0.4, and comments and
other hosts are welcome (issues on [GitHub](https://github.com/toastbrotch/videoping/issues)).

# why

An ISF shader is one file: a JSON header that describes its inputs, then the GLSL code. That is
what makes ISF so easy to share. But some things a VJ needs are not in the format:

- **What does this slider do?** The header has a name, a label, a range and a default per input,
  but nowhere to say what the input does or what happens at its extremes. Shader packs put that in
  a separate text file or on a web page, which gets lost as soon as the shader is passed on.
- **How heavy is it?** Three layers and their effects share one frame. A shader that takes a large
  part of it on a laptop GPU should say so before it is on the projector.
- **How do I use it?** Tips, the background of a look, which settings give what: there is a single
  `DESCRIPTION` line for all of it.
- **Program state:** VJ software keeps things about a shader (the parameters you play most, how
  they were animated when you liked the look). Without a place in the file, this stays locked in one
  program's settings.

videoping's answer: put it into the header, where it travels with the file. Generic information
gets generic keys that any program can read; what only videoping understands goes under one key
named after it, so the generic part stays clean.

# the keys

| key | where | type | what it holds |
|---|---|---|---|
| `DESCRIPTION` | top level | string | **standard ISF**, unchanged: one paragraph, what the shader is. Programs show it in lists and on hover. |
| `FOOTPRINT` | top level | string | **new**: how much of a frame the shader takes: `"light"`, `"medium"` or `"heavy"` (below). |
| `DOC` | top level | list of strings | **new**: the documentation in Markdown, one string per line. How to use it, tips, background. |
| `DESCRIPTION` | in an input | string | **new**: what this input does, in one or two plain sentences ("Size of the pixels: 12 = retro grain, 600 = a few giant blocks."). |
| `VIDEOPING` | top level | object | **videoping only**: favorites and saved looks (below). Other programs ignore it. |

Not repeated anywhere: the title (the file name), ranges and defaults (`MIN`, `MAX`, `DEFAULT`,
`LABELS`) and the license (`CREDIT`). A program builds those from what is already in the header.

## FOOTPRINT

Three steps, on purpose without milliseconds (those depend on the GPU):

| value | means |
|---|---|
| `light` | hardly counts: many can run together |
| `medium` | noticeable: a few at once |
| `heavy` | takes a large part of a frame on a laptop GPU (integrated graphics, 1080p) |

They are the same three steps as videoping's resource meter, which measures what a shader really
takes on the machine it runs on: the footprint says what to expect before it runs, the meter what
it is. Rate a shader by what it takes with its defaults on a laptop GPU; a setting that makes it
much heavier is a tip for `DOC`.

Everything else a VJ might want to know (it flashes, it needs a moving input) is information for
`DOC`: flashing is part of VJing.

## an example

```json
/*{
  "DESCRIPTION": "Turns the picture into big pixels: squares, round dots like an LED wall, or bars.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "size", "LABEL": "Pixel size (px)", "TYPE": "float", "DEFAULT": 12.0, "MIN": 1.0, "MAX": 600.0,
      "DESCRIPTION": "Size of the pixels: 12 = retro grain, 600 = a few giant blocks." },
    { "NAME": "shape", "LABEL": "Shape", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["squares", "round dots"],
      "DESCRIPTION": "squares, or round dots (an LED wall)." }
  ],
  "DOC": [
    "## Tips",
    "",
    "- Round dots + gap 0.2 + size by brightness 1 = a halftone print."
  ],
  "VIDEOPING": {"favorites": ["size"]}
}*/
```

# why it looks like this

- **In the header, not next to it.** A Markdown file next to the shader was videoping's first
  approach; it got lost when shaders were shared, and its slider table had to be kept in step with
  the header by hand.
- **A `DESCRIPTION` inside each input**, not a separate list of parameters: everything about an
  input stays in one place, no names are written twice (a renamed input can't leave its text behind),
  and it is how ISF already works: everything about an input (`LABEL`, `LABELS`, `IDENTITY`, …) sits in
  the input itself.
- **`DOC` as a list of lines:** JSON strings can't contain line breaks, and one long string with
  `\n` is unreadable in the file. One string per line stays readable and gives clean diffs. A single
  string is accepted too.
- **`FOOTPRINT` with three fixed values**, not a text and not milliseconds: a program can show it
  as a mark or compare it, the steps mean the same on every GPU, and they match a live meter. What a
  shader does (flashing, strobing) is information for `DOC`, not a key of its own.
- **Plain text where programs show it small** (`DESCRIPTION`, the inputs' text), Markdown
  only in `DOC`, which is shown as a document.
- **One key for one program's own data**, named after the program (`VIDEOPING`). Others can do the
  same with their name, and nothing collides with future ISF keys.

# how videoping uses them

- the finder shows `DESCRIPTION` on hover, and the `FOOTPRINT` as the resource meter's three bars,
  greyed (expected); once the shader runs, its effect shows the real meter
- a parameter's name shows its `DESCRIPTION` on hover, with range and default
- **?** opens the documentation: the intro of `DOC` (up to its first heading; without `DOC`, the
  `DESCRIPTION`), the footprint, a table of all sliders built from the inputs, then the rest of `DOC`
- any ISF shader with a `DESCRIPTION` gets the hover text and the window, also shaders from
  elsewhere
- the ai of the shader editor keeps the documentation true when it changes a shader, and gives new
  inputs a `DESCRIPTION`

All 51 shaders of videoping's shader pack are documented this way.

## videoping's own key

`VIDEOPING` holds what only videoping understands:

- `"favorites": ["size", "shape"]`: the inputs (by `NAME`) the user starred. videoping shows them
  first and folds the others away. Written when the user clicks a star; only this key changes, the
  rest of the file stays as it is.
- written by **save as** (a copy of a shader with the current values as its `DEFAULT`s, which every
  program uses): `"from"` (the original's file name), `"saved"` (date and time), `"bpm"` (the tempo
  then; shown only), `"anim"` (input `NAME` → how it was animated: range, play mode, loop, speed),
  and for an effect `"mix"` / `"mix_anim"` (mix type, amount, R G B). videoping brings the look back
  when the shader is added again.

# for shader authors

- `DESCRIPTION`: one paragraph, no Markdown.
- `FOOTPRINT`: `light`, `medium` or `heavy`, with the defaults on a laptop GPU (videoping measures
  it with its resource meter: under 15 % of a 60 fps frame is light, under 40 % medium).
- `DOC`: Markdown, short, headings with `##`, one string per line.
- every input a user sees gets a `DESCRIPTION`: what it does, and what its extremes look like when
  that is not obvious.

# for other programs

- read the keys you can use, ignore the rest; nothing is required
- show `FOOTPRINT` before the shader goes live (a mark next to its name is enough)
- put your own data under one key named after your program, not into the generic keys
- please keep the keys when you save a shader

# compatibility

- programs that don't know the keys: tested with videoping's own parser so far; other ISF programs
  are expected to skip unknown keys (the ISF spec calls the format "very loose, open-ended"). Please
  report a program that refuses such a shader.
- shaders documented with a Markdown file next to them (`x.fs` + `x.md`): videoping still reads
  those when the header has none of the new keys;
  [scripts/md-to-header.py](https://github.com/toastbrotch/videoping/blob/main/scripts/md-to-header.py)
  moves such a file into the header.
