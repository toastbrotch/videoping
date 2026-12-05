ISF extensions: documentation in the header
==========================================

A proposal by videoping for documenting an ISF shader inside its own file, so the documentation
travels with the shader. It adds three keys to the JSON header of
[ISF 2](https://github.com/mrRay/ISF_Spec). They are generic: any host can read them, and a host
that does not know them loads the shader as before (ISF hosts read the header as JSON and skip
keys they do not know).

Status: used by videoping and its shader pack (since 0.0.4). Comments and other hosts welcome.

## The keys

| key | where | type | meaning |
|---|---|---|---|
| `DESCRIPTION` | top level | string | **standard ISF**, unchanged: one paragraph, what the shader is. Hosts show it in lists and on hover. |
| `WARNING` | top level | string | **new**: something the user should know before using it, e.g. "About 15 ms per frame at 1080p on an Intel Iris Xe" or "Flashes hard". Plain text. Absent when there is nothing to warn about. |
| `DOC` | top level | list of strings | **new**: the documentation, in Markdown, one string per line (JSON strings have no line breaks; a single string with `\n` is accepted too). How to use the shader, tips, background. Does not repeat `DESCRIPTION`, the slider descriptions, ranges or defaults: a host builds those from the header. |
| `DESCRIPTION` | in an input | string | **new**: what this input does, in one or two plain sentences ("Size of the pixels: 12 = retro grain, 600 = a few giant blocks."). Plain text, no Markdown. |

Everything a host can build itself stays out: the title (the file name), range and default (MIN, MAX,
DEFAULT, LABELS), the license (CREDIT).

## Example

```json
/*{
  "DESCRIPTION": "Turns the picture into big pixels: squares, round dots like an LED wall, or bars.",
  "WARNING": "Average and brightest sampling cost about 3 ms more GPU time at 1080p.",
  "CREDIT": "videoping shader pack - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "pixelSize", "LABEL": "Pixel size (px)", "TYPE": "float", "DEFAULT": 12.0, "MIN": 1.0, "MAX": 600.0,
      "DESCRIPTION": "Size of the pixels: 12 = retro grain, 600 = a few giant blocks." },
    { "NAME": "shape", "LABEL": "Shape", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["squares", "round dots"],
      "DESCRIPTION": "squares, or round dots (an LED wall)." }
  ],
  "DOC": [
    "## Tips",
    "",
    "- Round dots + gap 0.2 + size by brightness 1 = a halftone print."
  ]
}*/
```

## What a host can do with it

How videoping shows it (a suggestion, not part of the proposal):

- the shader list: `DESCRIPTION` on hover, a ⚠ next to the name when there is a `WARNING`
- a parameter: its `DESCRIPTION` on hover, with range and default
- a documentation window: the intro of `DOC` (up to its first heading; without `DOC`: the
  `DESCRIPTION`), the `WARNING`, a slider table built from the inputs (label, range, default,
  description), then the rest of `DOC`

## Rules for writing them

- `DESCRIPTION`: one paragraph, no Markdown (many hosts show it as plain text).
- `WARNING`: only when needed (heavy on the GPU, hard flashing); with a measured number where it is
  about speed.
- `DOC`: Markdown, short; headings with `##`; one string per line.
- input `DESCRIPTION`: for every input a user sees; plain text; say what the slider does at its
  extremes when that is not obvious.

## Host-specific data

Data only one host understands goes under one key named after the host, so the generic keys stay
clean. videoping reserves `VIDEOPING` for its own things:

- `"VIDEOPING": { "favorites": ["pixelSize", "shape"] }`: the inputs (by NAME) the user starred; videoping
  shows them first and folds the others away. Written by videoping when the user clicks a star (only this
  key changes; the rest of the file stays as it is).
- written by "save as" (a copy of a shader with the current values as its DEFAULTs, which other hosts
  use): `"from"` (the original's file name), `"saved"` (date and time), `"bpm"` (the tempo then; shown
  only, never set), `"anim"` (input NAME -> how it was animated: range, play mode, loop, speed; only the
  animated ones), and for an effect `"mix"` / `"mix_anim"` (mix type, amount, R G B). videoping restores
  them when the shader is added.

## Compatibility

- Hosts that do not know the keys: tested with videoping's own parser; other hosts are expected to
  skip unknown keys (the ISF spec calls the format "very loose, open-ended"). Please report a host
  that refuses such a shader.
- Shaders documented with a Markdown file next to them (`x.fs` + `x.md`): videoping still reads
  those when the header has none of the new keys. `scripts/md-to-header.py` moves such a file into
  the header.
