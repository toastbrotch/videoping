/*{
  "DESCRIPTION": "A flat graphic poster in the Bauhaus spirit: a grid of tiles with circles, half and quarter circles, bars, triangles and crosses in a few strong colors, recomposing itself tile by tile with clean wipes. From a quiet poster that changes now and then to a wild one: tiles splitting, spinning, sliding and flipping colors on every beat.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "geometric", "graphic", "abstract"],
  "INPUTS": [
    { "NAME": "wild", "LABEL": "Wild", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from calm to wild: more changes, smaller tiles, spinning and sliding, color flips and a beat of its own. Adds to the sliders below." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["bauhaus", "swiss", "pastel", "primary on black", "neon", "black & white"],
      "DESCRIPTION": "The color set: bauhaus (red, yellow, blue, black on cream), swiss (red and black on white), pastel, primary on black, neon (on black), black & white." },
    { "NAME": "cells", "LABEL": "Tiles across", "TYPE": "float", "DEFAULT": 5.0, "MIN": 1.0, "MAX": 40.0,
      "DESCRIPTION": "How many tiles fit across the screen: 1 = one big shape, 40 = a fine pattern." },
    { "NAME": "split", "LABEL": "Split", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Share of tiles split into four smaller ones (and some of those again): 0 = an even grid, 1 = a busy mix of sizes." },
    { "NAME": "changeRate", "LABEL": "Changes", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How often each tile gets a new shape and colors, per second: 0 = a still poster, 10 = restless." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "The shapes turn inside their tiles, each at its own speed and direction." },
    { "NAME": "slide", "LABEL": "Slide", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "The rows slide sideways like conveyor belts, each at its own speed." },
    { "NAME": "lines", "LABEL": "Lines", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Lines between the tiles, in pixels at 1080p: 0 = none, 6 = a De Stijl grid." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the beat changes, pump and flash. Animate it with the bpm; 0 = no beat." },
    { "NAME": "beatChange", "LABEL": "Change on beat", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Tiles that recompose on the beat: 0.25 = each tile every 4th beat (staggered), 1 = every tile on every beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Shapes jump bigger on every beat." },
    { "NAME": "flash", "LABEL": "Color flip", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Share of tiles that swap shape and background color on the beat; 1 = all of them flash." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The tile backgrounds: 1 = opaque, 0 = transparent, so only the shapes (and lines) stay over the layer below (mix type A)." }
  ],
  "DOC": [
    "A grid of flat tiles, each with one shape from the Bauhaus kit (circle, half circle, quarter circle, diagonal half, three bars, ring, square, leaf, cross, two arcs or plain color) in two colors of the set, sometimes with an accent dot. A tile changes with a wipe from one side or from its middle.",
    "",
    "## From calm to wild",
    "",
    "- **Poster on the wall:** the defaults, or Changes 0.05 for nearly still.",
    "- **De Stijl:** Colors swiss or bauhaus, Lines 8, Split 0.5.",
    "- **Pattern:** Tiles across 24, Split 0, Changes 1, Colors black & white.",
    "- **On the beat:** Pulse speed on the bpm, Change on beat 0.5, Pump 1, Color flip 0.3.",
    "- **Wild:** turn the Wild knob up (a MIDI knob); it brings its own beat when Pulse speed is 0.",
    "- Background 0 with mix type A: only the shapes float over the layer below.",
    "- Color flip and Wild near the max flash.",
    "",
    "## Speed",
    "",
    "Light on a laptop GPU at every setting: one shape per pixel, no loops."
  ]
}*/

// Each tile is a small composition picked by a hash of its id and its state number. The state
// counts up with time (Changes) and with the beat (Change on beat); on a change the new
// composition wipes over the old one from a side or from the middle. Everything is computed
// once per pixel (no loops), so it stays light.

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }

// 6 sets of 5: paper, three colors, ink
const vec3 PAL[30] = vec3[30](
    vec3(0.93, 0.89, 0.80), vec3(0.86, 0.17, 0.12), vec3(0.97, 0.74, 0.10), vec3(0.10, 0.26, 0.62), vec3(0.08, 0.08, 0.08),
    vec3(0.96, 0.96, 0.94), vec3(0.89, 0.10, 0.10), vec3(0.08, 0.08, 0.08), vec3(0.78, 0.78, 0.76), vec3(0.08, 0.08, 0.08),
    vec3(0.97, 0.94, 0.89), vec3(0.96, 0.66, 0.70), vec3(0.58, 0.84, 0.74), vec3(0.70, 0.66, 0.92), vec3(0.22, 0.24, 0.42),
    vec3(0.00, 0.00, 0.00), vec3(0.90, 0.15, 0.12), vec3(1.00, 0.78, 0.10), vec3(0.12, 0.35, 0.85), vec3(0.95, 0.95, 0.92),
    vec3(0.00, 0.00, 0.00), vec3(1.00, 0.10, 0.70), vec3(0.10, 0.90, 1.00), vec3(0.70, 1.00, 0.10), vec3(1.00, 1.00, 1.00),
    vec3(0.96, 0.96, 0.96), vec3(0.06, 0.06, 0.06), vec3(0.06, 0.06, 0.06), vec3(0.55, 0.55, 0.55), vec3(0.06, 0.06, 0.06)
);

// p: tile coordinates, -0.5 .. 0.5
float shapeSD(int s, vec2 p) {
    if (s == 0) return length(p) - 0.4;                                   // circle
    if (s == 1) return length(p - vec2(0.0, -0.5)) - 0.5;                 // half circle on an edge
    if (s == 2) return length(p + 0.5) - 1.0;                             // quarter circle from a corner
    if (s == 3) return (p.x + p.y) * 0.7071;                              // diagonal half
    if (s == 4) return (abs(fract(p.x * 3.0 + 0.5) - 0.5) - 0.25) / 3.0;  // three bars
    if (s == 5) return abs(length(p) - 0.3) - 0.1;                        // ring
    if (s == 6) return sdBox(p, vec2(0.28));                              // square
    if (s == 7) return max(length(p + 0.5), length(p - 0.5)) - 0.9;       // leaf
    if (s == 8) return min(sdBox(p, vec2(0.5, 0.11)), sdBox(p, vec2(0.11, 0.5))); // cross
    if (s == 9) return min(length(p + 0.5), length(p - 0.5)) - 0.5;       // two arcs
    return 1.0;                                                           // plain color
}

void main() {
    float w = wild;
    float px = RENDERSIZE.y / 1080.0;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * w;   // Wild brings a beat of its own
    float bt = TIME * pulse;
    float bn = floor(bt);
    float env = pulse > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;
    float rate = changeRate + 3.0 * w * w;
    float sp = clamp(split + 0.6 * w, 0.0, 1.0);
    float spinE = spin + 1.5 * w;
    float slideE = slide + 1.5 * w;
    float pumpE = pump + 1.2 * w;
    float flashE = clamp(flash + 0.7 * w * w, 0.0, 1.0);
    float bcE = clamp(beatChange + 0.75 * w, 0.0, 1.0);

    // tiles fill the width; centered vertically
    float tilePx = RENDERSIZE.x / max(cells, 1.0);
    vec2 g = vec2(gl_FragCoord.x / tilePx, (gl_FragCoord.y - 0.5 * RENDERSIZE.y) / tilePx + 0.5);

    // conveyor rows
    float rh = hash21(vec2(floor(g.y), 7.7));
    g.x += slideE * TIME * 0.25 * (rh < 0.5 ? -1.0 : 1.0) * (0.5 + rh);

    // split into 4, and some of those again
    vec2 cell = floor(g);
    vec2 q = fract(g);
    float size = 1.0;
    float ep = floor(TIME * (0.03 + rate * 0.15) + hash21(cell + 0.3) * 4.0);
    if (hash21(cell * 1.31 + ep * 0.71 + 0.5) < sp) {
        vec2 hh = step(0.5, q); cell = cell * 2.0 + hh; q = fract(q * 2.0); size = 0.5;
        if (hash21(cell * 1.73 + ep * 0.37 + 2.1) < sp * 0.55) {
            hh = step(0.5, q); cell = cell * 2.0 + hh; q = fract(q * 2.0); size = 0.25;
        }
    }
    vec2 id = cell + vec2(size * 93.7, size * 17.3);

    // state: changes with time and with the beat; e = progress of the latest wipe
    float h0 = hash21(id + 0.17);
    float ph = TIME * rate + h0 * 10.0;
    float s1 = floor(ph);
    float e1 = rate > 0.0 ? smoothstep(0.0, min(0.3, rate * 1.2), fract(ph)) : 1.0;   // a wipe takes 1.2 s at most
    float s2 = 0.0, e2 = 1.0;
    if (pulse > 0.0 && bcE > 0.0) {
        float K = max(1.0, floor(1.0 / bcE));
        float u = (bt + floor(hash21(id + 0.9) * K)) / K;
        s2 = floor(u);
        e2 = smoothstep(0.0, 0.3, fract(u) * K);
    }
    float e = min(e1, e2);
    float sNew = s1 * 7.13 + s2 * 3.71;
    float sOld = e1 < e2 ? sNew - 7.13 : sNew - 3.71;
    float hw = hash21(id + sNew * 0.193 + 4.4);
    float wc = hw < 0.2 ? q.x : hw < 0.4 ? 1.0 - q.x : hw < 0.6 ? q.y : hw < 0.8 ? 1.0 - q.y : length(q - 0.5) * 1.4142;
    float sd = (e < 1.0 && wc > e) ? sOld : sNew;

    // the composition of this tile
    float a1 = hash21(id + sd * 0.731 + 0.1);
    float a2 = hash21(id + sd * 0.519 + 1.3);
    float a3 = hash21(id + sd * 0.877 + 2.9);
    float a4 = hash21(id + sd * 0.313 + 5.1);
    int shape = int(a1 * 11.0);
    int bgI = a3 < 0.45 ? 0 : 1 + int(fract(a3 * 7.0) * 4.0);
    int fgI = bgI == 0 ? 1 + int(a2 * 4.0) : ((bgI + int(fract(a2 * 5.0) * 3.0)) % 4) + 1;
    int dI = (fgI % 4) + 1;
    if (dI == bgI) dI = (dI % 4) + 1;
    int pb = palette * 5;
    vec3 bg = PAL[pb + bgI], fg = PAL[pb + fgI], dc = PAL[pb + dI];
    if (env > 0.35 && hash21(id + bn * 1.37) < flashE) { vec3 t = bg; bg = fg; fg = t; }

    vec2 p = q - 0.5;
    float dir = a4 < 0.5 ? -1.0 : 1.0;
    float ang = floor(a2 * 4.0) * 1.5708 + spinE * TIME * 0.6 * dir * (0.4 + fract(a4 * 3.0));
    float sc = 1.0 + pumpE * env * 0.25 * step(0.4, fract(a4 * 5.0));
    p = rot(ang) * p / sc;
    float aa = sc / (tilePx * size);
    float cov = 1.0 - smoothstep(-aa, aa, shapeSD(shape, p));
    vec3 col = mix(bg, fg, cov);
    float alpha = mix(bgAlpha, 1.0, cov);

    // accent dot
    if (fract(a1 * 17.0) < 0.3) {
        vec2 dp = fract(a1 * 29.0) < 0.5 ? vec2(0.0) : vec2(0.25);
        float dc2 = 1.0 - smoothstep(-aa, aa, length(p - dp) - 0.09);
        col = mix(col, dc, dc2);
        alpha = mix(alpha, 1.0, dc2);
    }

    // lines between the tiles
    if (lines > 0.0) {
        vec2 eq = min(q, 1.0 - q) * tilePx * size;
        float lc = 1.0 - smoothstep(lines * px * 0.5 - 0.5, lines * px * 0.5 + 0.5, min(eq.x, eq.y));
        col = mix(col, PAL[pb + 4], lc);
        alpha = mix(alpha, 1.0, lc);
    }

    // wild: the whole poster inverts on every other beat
    if (w > 0.85 && env > 0.6 && mod(bn, 2.0) > 0.5) col = 1.0 - col;

    gl_FragColor = vec4(clamp(col, 0.0, 1.0), alpha);
}
