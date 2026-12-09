/*{
  "DESCRIPTION": "An endless fractal machine of fine glowing circuits, crystals or filaments that fills the screen, morphs, spins and kicks on the beat; flat or as a tunnel you fly into. Shred section: tearing, RGB split, glitch blocks, bit crush, shake and static, up to complete destruction.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "fractal", "techno", "glitch"],
  "INPUTS": [
    { "NAME": "fractal", "LABEL": "Fractal", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["circuits", "crystal", "filaments"],
      "DESCRIPTION": "circuits: fine lines like a chip under a microscope; crystal: sharp, folded ornaments; filaments: glowing threads and nebulae." },
    { "NAME": "space", "LABEL": "Space", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["flat", "tunnel"],
      "DESCRIPTION": "flat: the fractal fills the screen and drifts; tunnel: it is wrapped around you and you fly into the middle." },
    { "NAME": "shapeMorph", "LABEL": "Shape", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Which shape of the fractal: every value is a different machine. Small steps change it slowly, so it is a good slider to turn by hand." },
    { "NAME": "morphSpeed", "LABEL": "Morph speed", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How fast the shape changes by itself: 0 = still, 10 = it boils." },
    { "NAME": "detail", "LABEL": "Detail", "TYPE": "float", "DEFAULT": 12.0, "MIN": 2.0, "MAX": 40.0,
      "DESCRIPTION": "How many times the fractal folds: 2 = a few big lines, 40 = endless fine detail (heavier)." },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.05, "MAX": 20.0,
      "DESCRIPTION": "Zoom into the fractal: small = everything at once, large = close up. In the tunnel: how wide the rings are." },
    { "NAME": "travel", "LABEL": "Travel", "TYPE": "float", "DEFAULT": 0.4, "MIN": -20.0, "MAX": 20.0,
      "DESCRIPTION": "Flight speed: flat, it drifts across the fractal; in the tunnel, you fly in (negative = out of it)." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.05, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "How fast it turns." },
    { "NAME": "symmetry", "LABEL": "Symmetry", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 24.0,
      "DESCRIPTION": "Kaleidoscope: 0 = off, 3..24 = that many mirrored slices around the middle. In the tunnel: how often the pattern repeats around you." },
    { "NAME": "warp", "LABEL": "Warp", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Bends the space with slow waves: 0 = rigid, 4 = molten." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 0.05, "MIN": 0.002, "MAX": 1.0,
      "DESCRIPTION": "Thickness of the glowing lines: 0.002 = hairlines, 1 = everything glows." },
    { "NAME": "glow", "LABEL": "Brightness", "TYPE": "float", "DEFAULT": 1.2, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How bright the lines are; high values burn out to white." },
    { "NAME": "fill", "LABEL": "Fill", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Colored light in the areas between the lines: 0 = only lines on black, high = solid surfaces." },
    { "NAME": "whiteCore", "LABEL": "White core", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "White-hot centers in the brightest lines, like real neon or lasers." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6], "LABELS": ["plasma", "acid", "ice", "infrared", "rainbow", "mono", "custom (color A, B)"],
      "DESCRIPTION": "Color scheme: plasma (magenta / cyan), acid (lime / teal), ice (blue / white), infrared (red / orange), rainbow, mono (white), or the two colors below." },
    { "NAME": "colorA", "LABEL": "Color A", "TYPE": "color", "DEFAULT": [1.0, 0.1, 0.55, 1.0],
      "DESCRIPTION": "First color of the custom scheme." },
    { "NAME": "colorB", "LABEL": "Color B", "TYPE": "color", "DEFAULT": [0.1, 0.6, 1.0, 1.0],
      "DESCRIPTION": "Second color of the custom scheme." },
    { "NAME": "colorSpread", "LABEL": "Color spread", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How much the colors change from fold to fold: 0 = one color, 10 = every line its own." },
    { "NAME": "colorCycle", "LABEL": "Color cycle", "TYPE": "float", "DEFAULT": 0.1, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "How fast the colors run through the scheme." },
    { "NAME": "pulse", "LABEL": "Kick", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How hard it zooms in on every pulse: a punch on the kick drum." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Pulses per second (2 = 120 bpm). Animate it with the bpm to lock it to the music; 0 = no pulse." },
    { "NAME": "flash", "LABEL": "Flash", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How much brighter it gets on every pulse; above 2 a stroboscopic white flash." },
    { "NAME": "tear", "LABEL": "Shred: tear", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Tears the picture into horizontal strips that jump sideways: 0.3 = a few cuts, 4 = shredded." },
    { "NAME": "rgbSplit", "LABEL": "Shred: RGB split", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Pulls red, green and blue apart, more on the pulse and on torn strips. Above 0 the fractal is drawn three times (heavier)." },
    { "NAME": "blocks", "LABEL": "Shred: blocks", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glitch blocks: pieces of the picture jump to other places, inverted or with swapped colors. 1 = everything." },
    { "NAME": "crush", "LABEL": "Shred: bit crush", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Fewer pixels and fewer colors: 0.3 = 8-bit console, 1 = big blocks in a few hard colors." },
    { "NAME": "shake", "LABEL": "Shred: shake", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "The whole picture jumps around, hardest on the pulse." },
    { "NAME": "staticNoise", "LABEL": "Shred: static", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Noise and dropped lines like a broken signal: 1 = mostly snow." },
    { "NAME": "glitchRate", "LABEL": "Shred: rate", "TYPE": "float", "DEFAULT": 8.0, "MIN": 0.0, "MAX": 60.0,
      "DESCRIPTION": "How many times per second the glitches change: 0 = frozen, 60 = every frame." },
    { "NAME": "smoothing", "LABEL": "Smoothing", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["off", "4x", "9x"],
      "DESCRIPTION": "Extra anti-aliasing: the lines are already drawn smooth, so off is clean for most looks; 4x or 9x only for hairlines (Line width near 0) and the finest Detail. 4x costs about 2.5 times the GPU time, 9x about 3 times." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so the layer below shows between the lines (mix type A)." }
  ],
  "DOC": [
    "A fold fractal (a formula applied to the space again and again) drawn as glowing lines: every fold adds finer detail, so it never runs out. It morphs by itself, punches in on the pulse, and the shred section takes it apart, from a few cuts to a broken signal.",
    "",
    "## Tips",
    "",
    "- **Lock to the music:** Pulse speed on the bpm (one pulse per beat), Kick 0.5, Flash 0.6.",
    "- **Hyperspace:** Space tunnel, Travel 3, Symmetry 6, Colors ice.",
    "- **Chip macro:** circuits, Zoom 4, Line width 0.01, Fill 0, Colors mono, Travel 0.2.",
    "- **Shredded:** Shred tear 2, RGB split 0.5, blocks 0.4, shake 1, rate 15: then pull them down on the break and back up on the drop.",
    "- **Hard techno strobe:** Flash 3, Pulse speed on the bpm, Colors mono, Fill 0.",
    "- Turn **Shape** slowly by hand (a MIDI knob): every position is a different machine.",
    "- Background 0 and mix type A put the lines over a clip.",
    "",
    "## Speed",
    "",
    "With the defaults it is medium on a laptop GPU. Smoothing 4x / 9x and RGB split (the fractal three times) make it heavy; Detail costs little, because folds finer than a few pixels are skipped."
  ]
}*/

// The fractal: a point is folded again and again (abs, inversion or scaling); "orbit traps" record
// how close it came to the axes (the lines) and to the origin (the fill), and at which fold (the
// color). The screen is mapped into the fractal (flat or log-polar tunnel), glitched before (tear,
// blocks, shake, crush move the pixel) and after (split, invert, static, color crush).

#define MAX_IT 40
const float PI = 3.14159265359;

// set in main
vec2 gC;          // the fractal's constant (its shape)
mat2 gRot;        // crystal: rotation per fold
int gIt;          // folds
float gEnv;       // the pulse 0..1
float gStep;      // glitch time step

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float hash11(float x) { return fract(sin(x * 127.1 + 4.7) * 43758.5453); }
float hash21(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
// mirrored repeat: 0..1..0.. (seamless, endless)
float tri(float x) { return abs(fract(x * 0.5) * 2.0 - 1.0); }

vec3 scheme(float t) {
    float w = 0.5 + 0.5 * sin(6.28318 * t);
    if (palette == 0) return mix(vec3(1.0, 0.08, 0.75), vec3(0.05, 0.85, 1.0), w);
    if (palette == 1) return mix(vec3(0.6, 1.0, 0.0), vec3(0.0, 0.75, 0.55), w);
    if (palette == 2) return mix(vec3(0.1, 0.35, 1.0), vec3(0.75, 0.92, 1.0), w);
    if (palette == 3) return mix(vec3(1.0, 0.03, 0.02), vec3(1.0, 0.55, 0.0), w);
    if (palette == 4) return 0.5 + 0.5 * cos(6.28318 * (t + vec3(0.0, 0.33, 0.67)));
    if (palette == 5) return mix(vec3(1.0), vec3(0.55), w);
    return mix(colorA.rgb, colorB.rgb, w);
}

// one point of the fractal -> linear color (not clamped). pxIn = size of a screen pixel in
// fractal units. Each fold's trap distance is divided by how much the folds have stretched space
// so far (dr), so lines stay lines on the screen; folds whose structure gets finer than a few
// pixels fade out (no sparkling dust).
vec3 shade(vec2 p, float pxIn) {
    float dr = 1.0;
    float best = 0.0, halo = 0.0, idx = 0.0, fl = 0.0;
    float w = pxIn * (0.7 + lineWidth * 0.02 * RENDERSIZE.y);
    for (int i = 0; i < MAX_IT; i++) {
        if (i >= gIt) break;
        if (fractal == 1) {
            p = abs(p) - gC;
            p = gRot * p;
            p *= 1.45;
            dr *= 1.45;
        } else {
            float r2 = clamp(dot(p, p), 0.03, 1e4);
            p = abs(p) / r2 - gC;
            dr /= r2;
        }
        // the trap: the axes (circuits, crystal) or a ring (filaments)
        float l = fractal == 2 ? abs(length(p) - 0.45) : min(abs(p.x), abs(p.y));
        float d = l / dr;
        float spacing = 1.0 / (dr * pxIn);           // size of this fold's structure in pixels
        float fade = smoothstep(8.0, 40.0, spacing) * pow(0.9, float(i));
        float wi = w * (0.6 + min(spacing / 120.0, 2.5));  // big structures get bold lines
        float v = exp(-d / wi) * fade;
        if (v > best) { best = v; idx = float(i); }
        halo += exp(-d / (wi * 6.0)) * fade * 0.06;
        fl = max(fl, exp(-length(p) * (fractal == 1 ? 1.2 : 2.5)) * fade);
    }
    float line = best + min(halo, 1.0) * 0.6;
    float t = idx / float(gIt) * colorSpread + TIME * colorCycle * 0.1 + shapeMorph;
    vec3 c = scheme(t);
    vec3 c2 = scheme(t + 0.5);
    vec3 col = c * line * glow * 1.8 + c2 * fl * fill * 0.3;
    col += vec3(pow(best, 3.0)) * whiteCore * glow * 0.5;
    return col;
}

// screen point (centered, height = 1) -> fractal point; fade = darkening (tunnel middle);
// pxIn = size of one screen pixel there
vec2 toFractal(vec2 q, out float fade, out float pxIn) {
    fade = 1.0;
    float kick = 1.0 + 0.35 * pulse * gEnv;
    q *= rot(TIME * spin * 0.3);
    int n = int(floor(symmetry));
    vec2 p;
    if (space == 1) {
        float r = max(length(q), 1e-4);
        float a = atan(q.y, q.x);
        fade = smoothstep(0.0, 0.25, r);
        float segs = float(max(n, 1));
        float u = log(r) * 0.6 * zoom / kick - TIME * travel * 0.25;
        float v = a / PI * segs;
        p = vec2(tri(u), tri(v)) * 2.4 - 1.2;
        pxIn = 2.4 * max(0.6 * zoom / kick, segs / PI) / (r * RENDERSIZE.y);
    } else {
        if (n >= 2) {
            float seg = 2.0 * PI / float(n);
            float a = atan(q.y, q.x);
            a = abs(mod(a + seg * 0.5, seg) - seg * 0.5);
            q = length(q) * vec2(cos(a), sin(a));
        }
        float sc = 1.1 / (zoom * kick);
        p = q * sc;
        float d = TIME * travel * 0.05;
        p += vec2(d, d * 0.61);
        p = vec2(tri(p.x + 1.0), tri(p.y + 1.0)) * 2.4 - 1.2;
        pxIn = sc * 2.4 / RENDERSIZE.y;
    }
    if (warp > 0.0) {
        float w = TIME * 0.4;
        p += warp * 0.12 * vec2(sin(p.y * 3.1 + w), sin(p.x * 2.7 - w * 1.3));
    }
    return p;
}

// one screen pixel: smoothing (n x n samples) and RGB split (red / blue from shifted points) in
// one flat loop with a single call of the fractal (nested loops blow up some GPU compilers)
vec3 scene(vec2 px, vec2 splitOff) {
    int n = smoothing == 2 ? 3 : (smoothing == 1 ? 2 : 1);
    int nn = n * n;
    int chans = splitOff.x != 0.0 ? 3 : 1;
    vec3 sum = vec3(0.0);
    for (int k = 0; k < 27; k++) {
        if (k >= nn * chans) break;
        int si = k % nn;
        int ch = k / nn;
        vec2 o = (vec2(float(si % n), float(si / n)) + 0.5) / float(n) - 0.5;
        vec2 sp = px + o + (chans == 1 ? vec2(0.0) : (ch == 0 ? splitOff : (ch == 2 ? -splitOff : vec2(0.0))));
        vec2 q = (sp - 0.5 * RENDERSIZE) / RENDERSIZE.y;
        float fade, pxIn;
        vec2 p = toFractal(q, fade, pxIn);
        vec3 c = shade(p, pxIn) * fade;
        sum += chans == 1 ? c : (ch == 0 ? vec3(c.r, 0.0, 0.0) : (ch == 1 ? vec3(0.0, c.g, 0.0) : vec3(0.0, 0.0, c.b)));
    }
    return sum / float(nn);
}

void main() {
    // the fractal's shape: a path through good constants, drifting by itself
    float m = shapeMorph + 0.04 * sin(TIME * morphSpeed * 0.31);
    float mt = TIME * morphSpeed * 0.2;
    if (fractal == 1) {
        gC = vec2(0.55 + 0.5 * m, 0.25 + 0.4 * m) + 0.08 * vec2(sin(mt), cos(mt * 0.77));
        gRot = rot(0.35 + 1.2 * m + 0.15 * sin(mt * 0.6));
    } else {
        gC = vec2(0.42 + 0.45 * m, 0.3 + 0.55 * (1.0 - m)) + 0.06 * vec2(sin(mt), cos(mt * 0.77));
        gRot = mat2(1.0);
    }
    gIt = int(clamp(floor(detail), 2.0, float(MAX_IT)));
    gEnv = pulseSpeed > 0.0 ? pow(1.0 - fract(TIME * pulseSpeed), 4.0) : 0.0;
    gStep = floor(TIME * glitchRate);

    vec2 px = gl_FragCoord.xy;
    float H = RENDERSIZE.y;
    float torn = 0.0;
    float hit = 0.0;      // inside a glitch block
    float hitKind = 0.0;

    // shake: the whole picture jumps
    if (shake > 0.0) {
        vec2 j = vec2(hash11(gStep), hash11(gStep + 7.3)) - 0.5;
        px += j * shake * H * 0.06 * (0.3 + 0.7 * gEnv);
    }
    // tear: strips (coarse and fine) jump sideways
    if (tear > 0.0) {
        for (int k = 0; k < 2; k++) {
            float rows = k == 0 ? 6.0 + floor(hash11(gStep + 1.1) * 18.0) : 40.0 + floor(hash11(gStep + 2.2) * 120.0);
            float row = floor(px.y / H * rows);
            float h = hash21(vec2(row, gStep + float(k) * 13.0));
            float prob = clamp(tear * (k == 0 ? 0.25 : 0.12), 0.0, 0.95);
            if (h < prob) {
                float off = (hash21(vec2(row + 3.1, gStep)) - 0.5) * tear * (k == 0 ? 0.35 : 0.12);
                px.x += off * RENDERSIZE.x;
                torn = max(torn, abs(off) * 4.0 + 0.3);
            }
        }
    }
    // blocks: pieces of the picture taken from elsewhere
    if (blocks > 0.0) {
        float cols = 6.0 + floor(hash11(gStep + 5.5) * 18.0);
        vec2 cell = floor(px / H * cols);
        float h = hash21(cell + gStep * 1.37);
        if (h < blocks * 0.6) {
            vec2 jump = vec2(hash21(cell + 9.1 + gStep), hash21(cell + 2.3 + gStep)) - 0.5;
            px += floor(jump * 8.0) / cols * H;
            hit = 1.0;
            hitKind = hash21(cell + 4.4 + gStep);
        }
    }
    // bit crush: big pixels
    float cr = crush * crush;
    if (crush > 0.0) {
        float bs = mix(1.0, H / 14.0, cr);
        px = (floor(px / bs) + 0.5) * bs;
    }

    vec2 splitOff = rgbSplit > 0.0 ? vec2(rgbSplit * H * 0.04 * (0.4 + gEnv + torn), 0.0) : vec2(0.0);
    vec3 col = scene(px, splitOff);

    // flash on the pulse
    col *= 1.0 + flash * gEnv;
    col = mix(col, vec3(1.0), clamp((flash - 2.0) * 0.5, 0.0, 1.0) * gEnv);

    // gentle tone mapping: bright lines saturate to white instead of clipping hard
    col = 1.0 - exp(-col * 1.4);

    if (hit > 0.0) {
        if (hitKind < 0.35) col = 1.0 - col;
        else if (hitKind < 0.7) col = col.brg;
        else col = col.gbr * 1.4;
    }
    if (staticNoise > 0.0) {
        float g = hash21(floor(gl_FragCoord.xy) + fract(TIME * 13.7) * 91.0);
        col = mix(col, vec3(g), staticNoise * 0.7 * g);
        float line = hash21(vec2(floor(gl_FragCoord.y / 3.0), gStep));
        if (line < staticNoise * 0.25) col = line < staticNoise * 0.08 ? vec3(g) : col * 0.1;
    }
    if (crush > 0.0) {
        float lv = mix(32.0, 2.0, cr);
        col = floor(col * lv + 0.5) / lv;
    }
    col = clamp(col, 0.0, 1.0);

    float a = max(col.r, max(col.g, col.b));
    float alpha = mix(a, 1.0, bgAlpha);
    vec3 rgb = bgAlpha >= 0.999 ? col : clamp(col / max(alpha, 1e-4), 0.0, 1.0);
    gl_FragColor = vec4(rgb, alpha);
}
