/*{
  "DESCRIPTION": "An ugly Christmas sweater, knitted stitch by stitch: bands of reindeer, snowflakes, trees, HO HO HO and zigzags in wool. Over the top makes it a light-up party sweater: bands sliding against each other, dancing reindeer with glowing noses, blinking LED stitches, cycling colors, the knit waving and melting.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "seasonal", "christmas", "pattern", "fun"],
  "INPUTS": [
    { "NAME": "overTheTop", "LABEL": "Over the top", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from grandma's sweater to a rave: sliding bands, dancing reindeer, LEDs, cycling colors, waving and melting knit, a beat of its own. Adds to the sliders below." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["red", "green", "nordic blue", "rave", "rainbow"],
      "DESCRIPTION": "The wool: red (white and green motifs), green (white and red), nordic blue (white and light blue), rave (pink and cyan on black), rainbow." },
    { "NAME": "stitchSize", "LABEL": "Stitch size", "TYPE": "float", "DEFAULT": 16.0, "MIN": 4.0, "MAX": 80.0,
      "DESCRIPTION": "Width of a stitch in pixels at 1080p: 4 = a fine pattern, 80 = giant wool." },
    { "NAME": "scroll", "LABEL": "Scroll", "TYPE": "float", "DEFAULT": 0.5, "MIN": -20.0, "MAX": 20.0,
      "DESCRIPTION": "The sweater moves up, in stitch rows per second; negative = down." },
    { "NAME": "slide", "LABEL": "Slide", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "The bands slide sideways, in turns left and right, in stitches per second." },
    { "NAME": "dance", "LABEL": "Dance", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Reindeer hop, trees sway, letters bounce and snowflakes flip." },
    { "NAME": "leds", "LABEL": "LEDs", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Light-up stitches in the motifs, like a battery sweater: 0 = none, 1 = a lot." },
    { "NAME": "blink", "LABEL": "Blink speed", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "How fast the LEDs blink: 0 = steady." },
    { "NAME": "noses", "LABEL": "Red noses", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glow of the reindeer noses." },
    { "NAME": "warp", "LABEL": "Warp", "TYPE": "float", "DEFAULT": 0.05, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The knit stretches and waves, as if someone wore it: 1 = a wobbly mess." },
    { "NAME": "melt", "LABEL": "Melt", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The stitch columns slip down by different amounts, so the pattern drips." },
    { "NAME": "knit", "LABEL": "Knit texture", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = flat pixel art, 1 = deep knitted V stitches with fuzzy yarn." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): the LEDs and noses flash, the reindeer jump. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How hard everything flashes and jumps on the beat." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The base wool: 1 = opaque, 0 = transparent, so only the knitted motifs stay over the layer below (mix type A)." }
  ],
  "DOC": [
    "A knitted Christmas sweater in bands, bottom to top: zigzag diamonds, reindeer (in turns facing left and right, with red noses), a dotted band, snowflakes, HO HO HO, trees with a star, and zigzags again. Every stitch is a knitted V of two yarn loops; the motifs are pixel art on the stitch grid.",
    "",
    "## From grandma to rave",
    "",
    "- **Grandma's sweater:** the defaults; Colors green or nordic blue.",
    "- **Pixel art:** Knit texture 0, Stitch size 10.",
    "- **Party sweater:** LEDs 0.6, Blink speed 6, Dance 1, Slide 2.",
    "- **On the beat:** Pulse speed on the bpm, Pump 1.5, Dance 1.",
    "- **Over the top:** turn the knob up (a MIDI knob); it brings its own beat when Pulse speed is 0.",
    "- Background 0 with mix type A: only the motifs stay, knitted over the layer below.",
    "- Fast LEDs and Over the top flash.",
    "",
    "## Speed",
    "",
    "Light on a laptop GPU: one stitch and one motif lookup per pixel."
  ]
}*/

// The screen is a grid of stitches; each stitch takes one color from the pattern (bands of
// pixel motifs, repeating every 71 rows) and is drawn as a knitted V. The reindeer are a 14 x 13
// bitmap, the letters 5 x 7, snowflakes, trees and zigzags are computed.

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
vec3 hueRotate(vec3 c, float turns) {
    float a = turns * 6.2831853;
    vec3 k = vec3(0.57735);
    float ca = cos(a);
    return c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
}

// reindeer, rows top to bottom, bit c = column c (head on the left)
const int DEER[13] = int[13](20, 28, 8, 12, 30, 24, 16368, 16368, 16368, 8176, 10400, 10400, 10400);
const int LH[7] = int[7](17, 17, 17, 31, 17, 17, 17);
const int LO[7] = int[7](14, 17, 17, 17, 17, 17, 14);

const float PER = 71.0;   // rows per pattern repeat

float gDance, gSlide, gT, gHopBeat;

// band of a row inside the repeat: returns the band index, start in `st`, height in `ht`
int bandOf(float r, out float st) {
    if (r >= 2.0 && r < 7.0)   { st = 2.0;  return 0; }   // zigzag
    if (r >= 9.0 && r < 24.0)  { st = 9.0;  return 1; }   // reindeer
    if (r >= 26.0 && r < 29.0) { st = 26.0; return 2; }   // dots
    if (r >= 31.0 && r < 40.0) { st = 31.0; return 3; }   // snowflakes
    if (r >= 42.0 && r < 49.0) { st = 42.0; return 4; }   // HO HO HO
    if (r >= 51.0 && r < 62.0) { st = 51.0; return 5; }   // trees
    if (r >= 64.0 && r < 69.0) { st = 64.0; return 6; }   // zigzag
    st = 0.0;
    return -1;
}

float bandShift(int b) {
    float dir = (b % 2 == 0) ? 1.0 : -1.0;
    return floor(gT * gSlide * (1.0 + 0.37 * float(b))) * dir;
}

// the reindeer's hop (in rows) for an instance
float deerHop(float inst) {
    return floor(gDance * 2.99 * max(0.0, sin(gT * 5.0 + inst * 1.7)) + gHopBeat);
}

// the color index of stitch (ix, iy): 0 base, 1 motif, 2 accent, 3 nose, 4 gold
int pattern(float ix, float iy) {
    float r = mod(iy, PER);
    float st;
    int b = bandOf(r, st);
    if (b < 0) return 0;
    float rr = r - st;
    float x = ix + bandShift(b);

    if (b == 0 || b == 6) {
        float dzz = abs(rr - 2.0) + abs(mod(x, 6.0) - 3.0);
        return dzz == 2.0 ? 1 : (dzz == 0.0 ? 2 : 0);
    }
    if (b == 1) {
        float inst = floor(x / 22.0);
        float lx = mod(x, 22.0) - 4.0;
        if (mod(inst, 2.0) > 0.5) lx = 13.0 - lx;
        float sy = 12.0 - (rr - deerHop(inst));
        if (lx < 0.0 || lx > 13.0 || sy < 0.0 || sy > 12.0) return 0;
        int bits = DEER[int(sy)];
        if (((bits >> int(lx)) & 1) == 0) return 0;
        return (lx == 1.0 && sy == 4.0) ? 3 : 1;
    }
    if (b == 2) {
        if (rr == 1.0) return mod(x, 4.0) == 0.0 ? 4 : 0;
        return mod(x + rr, 2.0) == 0.0 ? 2 : 0;
    }
    if (b == 3) {
        float inst = floor(x / 14.0);
        float fx = mod(x, 14.0) - 6.0, fy = rr - 4.0;
        if (abs(fx) > 4.0) return 0;
        bool flip = gDance > 0.0 && mod(floor(gT * 2.0 * gDance + inst * 0.5), 2.0) > 0.5;
        bool straight = fx == 0.0 || fy == 0.0;
        bool diag = abs(fx) == abs(fy) && abs(fx) <= 3.0;
        bool tips = (abs(fx) == 1.0 && abs(fy) == 3.0) || (abs(fy) == 1.0 && abs(fx) == 3.0);
        if (flip) { bool tmp = straight; straight = diag; diag = tmp; }
        if (fx == 0.0 && fy == 0.0) return 4;
        if (straight && abs(fx) + abs(fy) <= 4.0) return 1;
        if (diag || tips) return 2;
        return 0;
    }
    if (b == 4) {
        float inst = floor(x / 16.0);
        float lx = mod(x, 16.0);
        float bounce = floor(gDance * 1.99 * max(0.0, sin(gT * 6.0 + floor(lx / 6.0) * 1.6 + inst)));
        float sy = 6.0 - (rr - bounce);
        if (sy < 0.0 || sy > 6.0) return 0;
        if (lx < 5.0) return ((LH[int(sy)] >> int(lx)) & 1) == 1 ? 1 : 0;
        if (lx >= 6.0 && lx < 11.0) return ((LO[int(sy)] >> int(lx - 6.0)) & 1) == 1 ? 1 : 0;
        return 0;
    }
    // trees with a star
    float inst = floor(x / 12.0);
    float lx = mod(x, 12.0) - 5.0;
    float sy = rr;
    lx -= floor(gDance * sin(gT * 3.0 + inst * 1.3) * sy / 10.0 * 2.0 + 0.5);
    if (sy <= 1.0) return lx == 0.0 ? 1 : 0;
    if (sy == 10.0) return lx == 0.0 ? 4 : 0;
    float hw = floor((10.0 - sy) / 2.0);
    return abs(lx) <= hw ? 2 : 0;
}

void main() {
    float ott = overTheTop;
    gT = TIME;
    float px = RENDERSIZE.y / 1080.0;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * ott;   // over the top brings a beat of its own
    float env = pulse > 0.0 ? pow(1.0 - fract(TIME * pulse), 3.0) : 0.0;
    float pumpE = pump + 1.5 * ott;
    float flashB = env * pumpE;
    gDance = clamp(dance + ott, 0.0, 1.0);
    gSlide = slide + 4.0 * ott;
    gHopBeat = floor(min(flashB, 1.5) * 1.4);
    float ledsE = clamp(leds + 0.6 * ott, 0.0, 1.0);
    float blinkE = blink + 10.0 * ott;
    float warpE = warp + 0.6 * ott;
    float meltE = melt + 0.6 * ott * ott;
    float scrollE = scroll * (1.0 + 3.0 * ott);

    float w = max(stitchSize * px * (1.0 + 0.12 * flashB * ott), 2.0);
    float h = w * 0.82;
    vec2 P = gl_FragCoord.xy;
    vec2 R = RENDERSIZE;
    // warp: the sweater stretches and waves
    P += warpE * w * 3.0 * vec2(sin(P.y / R.y * 7.0 + TIME * 1.3), 0.6 * sin(P.x / R.x * 6.0 + TIME));
    P.y += TIME * scrollE * h;
    // melt: columns slip down by different amounts
    float colI = floor(P.x / w);
    P.y += meltE * h * 12.0 * pow(hash21(vec2(colI, 5.0)), 2.0) * (0.6 + 0.4 * sin(TIME * 0.7 + colI));

    vec2 s = vec2(P.x / w, P.y / h);
    vec2 cell = floor(s);
    vec2 uv = fract(s);
    int ci = pattern(cell.x, cell.y);

    // colors
    vec3 base, mot, acc;
    if (palette == 0)      { base = vec3(0.62, 0.06, 0.08); mot = vec3(0.95, 0.92, 0.85); acc = vec3(0.08, 0.42, 0.18); }
    else if (palette == 1) { base = vec3(0.06, 0.32, 0.14); mot = vec3(0.95, 0.93, 0.88); acc = vec3(0.72, 0.07, 0.09); }
    else if (palette == 2) { base = vec3(0.07, 0.11, 0.32); mot = vec3(0.95, 0.95, 0.95); acc = vec3(0.55, 0.75, 0.95); }
    else if (palette == 3) { base = vec3(0.0);              mot = vec3(1.0, 0.2, 0.75);   acc = vec3(0.1, 0.95, 1.0); }
    else { base = vec3(0.95, 0.94, 0.9); mot = hue(cell.x * 0.02 + cell.y * 0.01); acc = hue(cell.x * 0.02 + 0.5); }
    float st;
    int band = bandOf(mod(cell.y, PER), st);
    if (ott > 0.4) {
        float turn = (ott - 0.4) * (TIME * 0.2 + float(band) * 0.17 + floor(cell.y / PER) * 0.3);
        mot = clamp(hueRotate(mot, turn), 0.0, 1.0);
        acc = clamp(hueRotate(acc, turn * 1.3), 0.0, 1.0);
    }
    vec3 gold = vec3(1.0, 0.8, 0.25);
    vec3 nose = vec3(1.0, 0.1, 0.06);
    vec3 yarn = ci == 0 ? base : ci == 1 ? mot : ci == 2 ? acc : ci == 3 ? nose : gold;
    float alpha = ci == 0 ? bgAlpha : 1.0;

    // the knitted V: two leaning loops
    float lu = uv.x < 0.5 ? uv.x : 1.0 - uv.x;
    vec2 d = vec2(lu, uv.y) - vec2(0.27, 0.5);
    vec2 dir = normalize(vec2(-0.4, 1.0));
    float along = dot(d, dir), across = dot(d, vec2(dir.y, -dir.x));
    float e = length(vec2(across / 0.21, along / 0.56));
    float loop = 1.0 - smoothstep(0.85, 1.05, e);
    float sh = 0.55 + 0.45 * sqrt(max(1.0 - e * e, 0.0));
    float fib = 0.88 + 0.12 * sin(along * 46.0 + across * 30.0 + (uv.x < 0.5 ? 0.0 : 1.7));
    float fz = 0.9 + 0.2 * hash21(floor(gl_FragCoord.xy / max(px * 1.5, 1.0)));
    float k = mix(sh * fib * fz, 0.3, 1.0 - loop);
    vec3 col = yarn * mix(1.0, k * 1.1, knit);
    // between the loops: the dark gap, its alpha follows the base wool
    if (ci != 0) alpha = mix(alpha, bgAlpha, (1.0 - loop) * knit);

    // LED stitches
    if (ci != 0 && ledsE > 0.0 && hash21(cell + 0.37) < ledsE * 0.35) {
        float hb = hash21(cell + 1.9);
        float on = blinkE > 0.0 ? step(0.0, sin(TIME * blinkE * (2.0 + 2.0 * hb) + hb * 40.0)) : 1.0;
        on = min(on + flashB, 2.0);
        vec3 lc = hb < 0.25 ? vec3(1.0, 0.15, 0.1) : hb < 0.5 ? vec3(0.1, 1.0, 0.3) : hb < 0.75 ? vec3(0.2, 0.5, 1.0) : vec3(1.0, 0.85, 0.2);
        float rl = length((uv - 0.5) * vec2(1.0, 0.82));
        col = mix(col, lc * (0.25 + 0.9 * on), 1.0 - smoothstep(0.22, 0.3, rl));
        col += lc * on * 0.5 * exp(-rl * 6.0);
        alpha = max(alpha, 1.0 - smoothstep(0.3, 0.5, rl));
    }

    // glowing noses (they leak into the stitches around)
    if (band == 1 && noses > 0.0) {
        float x = cell.x + bandShift(1);
        float inst = floor(x / 22.0);
        float lxN = mod(inst, 2.0) > 0.5 ? 12.0 : 1.0;
        float nx = inst * 22.0 + 4.0 + lxN - bandShift(1) + 0.5;
        float ny = floor(cell.y / PER) * PER + 9.0 + 8.0 + deerHop(inst) + 0.5;
        vec2 dn = (s - vec2(nx, ny)) * vec2(1.0, 0.82);
        float pulseN = 0.75 + 0.25 * sin(TIME * 3.0 + inst) + flashB;
        float gl = noses * pulseN * 0.6 / (dot(dn, dn) * 1.5 + 0.35);
        col += nose * gl;
        alpha = max(alpha, clamp(gl, 0.0, 1.0));
    }

    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
