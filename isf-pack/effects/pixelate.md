# Pixelate

`pixelate.fs` is an ISF effect from the videoping shader pack. Turns the picture into big pixels: squares, round dots like an LED wall, or bars. From a slight retro grain to a few giant blocks.

## Sliders

| Slider | Range | Default | What it does |
|---|---|---|---|
| **Pixel size (px)** | 1 – 600 | 12 | Size of the pixels: 12 = retro grain, 600 = a few giant blocks. |
| **Shape** | choice | squares | **squares**, **round dots** (an LED wall), **diamonds**, **horizontal bars**, **vertical bars**. |
| **Gap** | 0 – 0.95 | 0 | Space between the pixels. |
| **Size by brightness** | 0 – 1 | 0 | Dark pixels get smaller: a halftone look. |
| **Gap color** | color | #000000 | Color between the pixels. |
| **Gap (0 = transparent)** | 0 – 1 | 1 | How much of the gap color shows. 0 = transparent gaps. |
| **Sample** | choice | one point | Where a pixel takes its color from: **one point** of the cell (the classic look: thin lines mostly fall between the points, so only a few pixels light up), the **average** of the cell (thin lines become faint pixels), or its **brightest** point (every pixel a line touches lights up fully). Average and brightest look at 36 points per cell: about 3 ms more GPU time at 1080p. |
| **Sample point x** | -0.5 – 0.5 | 0 | With one point: where in the cell it sits, left .. right (0 = the center). Animate it and the pixels light up wherever the point crosses something. |
| **Sample point y** | -0.5 – 0.5 | 0 | The same, top .. bottom. |
| **Sample scatter** | 0 – 1 | 0 | With one point: every cell gets its own random offset, so the lit pixels are no longer in rows. |

## Tips

- Round dots + gap 0.2 + size by brightness 1 = a halftone print.
- Over a line generator (shape-morph, wireframes): **one point** with an animated sample point gives sparkling dots
  along the lines; **brightest** draws the lines as solid chains of dots.

License: CC BY-NC-SA 4.0 (see LICENSE-shaders.md in the videoping repository).
