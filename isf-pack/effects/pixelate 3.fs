/*{
  "DESCRIPTION": "Turns the picture into big pixels: squares, round dots like an LED wall, or bars. From a slight retro grain to a few giant blocks. Saved look of pixelate 2.fs.",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "retro", "geometry"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "size", "LABEL": "Pixel size (px)", "TYPE": "float", "DEFAULT": 34.3936, "MIN": 1.0, "MAX": 600.0,
      "DESCRIPTION": "Size of the pixels: 12 = retro grain, 600 = a few giant blocks." },
    { "NAME": "shape", "LABEL": "Shape", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["squares", "round dots", "diamonds", "horizontal bars", "vertical bars"],
      "DESCRIPTION": "squares, round dots (an LED wall), diamonds, horizontal bars, vertical bars." },
    { "NAME": "gap", "LABEL": "Gap", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 0.95,
      "DESCRIPTION": "Space between the pixels." },
    { "NAME": "sizeByBrightness", "LABEL": "Size by brightness", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Dark pixels get smaller: a halftone look." },
    { "NAME": "gapColor", "LABEL": "Gap color", "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0],
      "DESCRIPTION": "Color between the pixels." },
    { "NAME": "gapAlpha", "LABEL": "Gap (0 = transparent)", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much of the gap color shows. 0 = transparent gaps." },
    { "NAME": "sampleMode", "LABEL": "Sample", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["one point", "average", "brightest"],
      "DESCRIPTION": "Where a pixel takes its color from: one point of the cell (the classic look: thin lines mostly fall between the points, so only a few pixels light up), the average of the cell (thin lines become faint pixels), or its brightest point (every pixel a line touches lights up fully). Average and brightest look at 36 points per cell: about 3 ms more GPU time at 1080p." },
    { "NAME": "sampleX", "LABEL": "Sample point x", "TYPE": "float", "DEFAULT": 0.0, "MIN": -0.5, "MAX": 0.5,
      "DESCRIPTION": "With one point: where in the cell it sits, left .. right (0 = the center). Animate it and the pixels light up wherever the point crosses something." },
    { "NAME": "sampleY", "LABEL": "Sample point y", "TYPE": "float", "DEFAULT": 0.0, "MIN": -0.5, "MAX": 0.5,
      "DESCRIPTION": "The same, top .. bottom." },
    { "NAME": "scatter", "LABEL": "Sample scatter", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "With one point: every cell gets its own random offset, so the lit pixels are no longer in rows." }
  ],
  "DOC": [
    "## Tips",
    "",
    "- Round dots + gap 0.2 + size by brightness 1 = a halftone print.",
    "- Over a line generator (shape-morph, wireframes): **one point** with an animated sample point gives sparkling dots",
    "  along the lines; **brightest** draws the lines as solid chains of dots."
  ],
  "VIDEOPING": {"bpm":150.0,"from":"pixelate 2.fs","mix":{"amount":1.0,"mix_type":"Add","rgb":[true,true,true]},"mix_anim":{"dir":1.0,"hi":1.0,"lo":0.0,"loop_mode":"Loop","mode":"Pause","phase":1.0,"speed":{"beats":4.0,"bpm_mode":false,"free":0.25},"value":1.0},"saved":"2026-12-05 22:49"}
}*/

float hash(vec2 p) {
    return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

// the color of one cell (straight alpha)
vec4 cellColor(vec2 cell, vec2 cs) {
    vec2 mid = RENDERSIZE * 0.5;
    if (sampleMode == 0) {
        // one point: the center, moved by "Sample point" and a random offset per cell ("Sample scatter")
        vec2 off = vec2(sampleX, sampleY) + scatter * (vec2(hash(cell), hash(cell + 17.3)) - 0.5);
        off = clamp(off, -0.5, 0.5);
        vec2 p = (cell + 0.5 + off) * cs + mid;
        return texture(inputImage, clamp(p / RENDERSIZE, 0.0, 1.0));
    }
    // average / brightest: a 6 x 6 grid of points inside the cell
    vec3 sum = vec3(0.0);
    float suma = 0.0;
    vec4 best = vec4(0.0);
    float bestv = -1.0;
    for (int j = 0; j < 6; j++) {
        for (int i = 0; i < 6; i++) {
            vec2 p = (cell + (vec2(float(i), float(j)) + 0.5) / 6.0) * cs + mid;
            vec4 c = texture(inputImage, clamp(p / RENDERSIZE, 0.0, 1.0));
            sum += c.rgb * c.a;
            suma += c.a;
            float v = dot(c.rgb, vec3(0.2126, 0.7152, 0.0722)) * c.a;
            if (v > bestv) { bestv = v; best = c; }
        }
    }
    if (sampleMode == 2) return best;
    return vec4(suma > 1e-4 ? sum / suma : vec3(0.0), suma / 36.0);
}

void main() {
    vec2 frag = gl_FragCoord.xy;
    vec2 cs = vec2(size);
    if (shape == 3) cs = vec2(RENDERSIZE.x, size);
    if (shape == 4) cs = vec2(size, RENDERSIZE.y);
    // cells are laid out from the center of the picture, so zooming the size stays centered
    vec2 rel = frag - RENDERSIZE * 0.5;
    vec2 cell = floor(rel / cs);
    vec4 c = cellColor(cell, cs);
    vec2 f = (rel - cell * cs) / cs - 0.5;      // -0.5 .. 0.5 inside the cell
    float l = dot(c.rgb, vec3(0.2126, 0.7152, 0.0722));
    float k = (1.0 - gap) * mix(1.0, sqrt(l), sizeByBrightness);
    float d;
    if (shape == 1) d = length(f) * 2.0;
    else if (shape == 2) d = abs(f.x) + abs(f.y);
    else if (shape == 3) d = abs(f.y) * 2.0;
    else if (shape == 4) d = abs(f.x) * 2.0;
    else d = max(abs(f.x), abs(f.y)) * 2.0;
    float aa = 1.5 / min(cs.x, cs.y);
    float inside = 1.0 - smoothstep(k - aa, k + aa, d);
    if (size < 1.5) inside = 1.0;
    // straight alpha: the cell over the gap
    vec4 g = vec4(gapColor.rgb, gapAlpha * c.a);
    float a = inside * c.a + g.a * (1.0 - inside * c.a);
    vec3 col = (c.rgb * inside * c.a + g.rgb * g.a * (1.0 - inside * c.a)) / max(a, 1e-4);
    gl_FragColor = vec4(col, a);
}
