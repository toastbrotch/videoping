/*{
  "DESCRIPTION": "Only parallel lines, but in every way: even or in rhythms (denser to the edges or the middle, waves of density, a barcode, groups), thick and thin in waves or a traveling pulse, scrolling, breathing like an accordion, bending all together, broken into running dashes, torn by glitch slices, flashing across on the beat.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "lines", "pattern", "op art"],
  "INPUTS": [
    { "NAME": "count", "LABEL": "Lines", "TYPE": "float", "DEFAULT": 40.0, "MIN": 0.5, "MAX": 300.0,
      "DESCRIPTION": "How many lines across the screen (with even spacing): 0.5 = a single line now and then, 300 = a fine texture." },
    { "NAME": "angle", "LABEL": "Angle", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Direction of the lines: 0 = horizontal, 0.25 = vertical, 1 = a full turn." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.0, "MIN": -2.0, "MAX": 2.0,
      "DESCRIPTION": "Keeps turning the lines, turns per 10 seconds." },
    { "NAME": "spacing", "LABEL": "Spacing", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["even", "denser to the edges", "denser in the middle", "density waves", "barcode", "groups"],
      "DESCRIPTION": "The rhythm of the gaps: even, getting denser towards the edges or the middle, waves of dense and open, a random barcode (lines missing, odd widths), or groups of lines with gaps." },
    { "NAME": "spacingAmount", "LABEL": "Rhythm", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How strong the spacing rhythm is: 0 = even, 1 = extreme." },
    { "NAME": "thickness", "LABEL": "Thickness", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.5, "MAX": 1000.0,
      "DESCRIPTION": "Width of the widest lines, in pixels at 1080p: up to 1000 = bars wider than the screen is high." },
    { "NAME": "thickPattern", "LABEL": "Width pattern", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["even", "wave", "random", "ramp", "traveling pulse"],
      "DESCRIPTION": "How the widths change from line to line: all the same, a wave of thick and thin moving across, random, thin to thick across the screen, or a thick pulse running across." },
    { "NAME": "thickAmount", "LABEL": "Width variation", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much the width pattern changes the widths: 1 = from nothing to full width." },
    { "NAME": "scroll", "LABEL": "Scroll", "TYPE": "float", "DEFAULT": 0.3, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "The lines move across, in lines per second; negative = the other way." },
    { "NAME": "breathe", "LABEL": "Breathe", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The spacing opens and closes like an accordion." },
    { "NAME": "bend", "LABEL": "Bend", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "All lines bend in the same wave, so they stay parallel to each other." },
    { "NAME": "bendFreq", "LABEL": "Bend frequency", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.2, "MAX": 20.0,
      "DESCRIPTION": "How many bends along the lines." },
    { "NAME": "dashes", "LABEL": "Dashes", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Breaks the lines into dashes that run along them, each line at its own pace: 0 = solid, 1 = short dots." },
    { "NAME": "dashSpeed", "LABEL": "Dash speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "How fast the dashes run; negative = the other way." },
    { "NAME": "glitch", "LABEL": "Glitch", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Slices along the lines jump sideways now and then: the lines break and shift." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["white", "black on white", "two colors", "rainbow", "sunset gradient", "bauhaus"],
      "DESCRIPTION": "White lines on black, black lines on white, two alternating colors (pick them below), a rainbow by line, a sunset gradient across, or red, yellow and blue." },
    { "NAME": "colorA", "LABEL": "Color 1", "TYPE": "color", "DEFAULT": [1.0, 0.2, 0.55, 1.0],
      "DESCRIPTION": "With Colors two colors: every other line." },
    { "NAME": "colorB", "LABEL": "Color 2", "TYPE": "color", "DEFAULT": [0.15, 0.8, 1.0, 1.0],
      "DESCRIPTION": "With Colors two colors: the lines in between." },
    { "NAME": "colorSpeed", "LABEL": "Color speed", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How fast the rainbow and the gradient move." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Light around the lines (not with black on white)." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the beat wave. Animate it with the bpm; 0 = no beat." },
    { "NAME": "beatWave", "LABEL": "Beat wave", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "On every beat a wave of flashing, thickening lines runs across." },
    { "NAME": "chaos", "LABEL": "Chaos", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob for a rave: glitch, breathing, dashes, rhythm jumps on the beat, color strobes; it brings its own beat when Pulse speed is 0." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The background: 1 = opaque, 0 = transparent, so only the lines stay over the layer below (mix type A)." }
  ],
  "DOC": [
    "Only parallel lines. Every line sits at a whole number in a stretched coordinate across the lines; the spacing rhythms are different stretchings, so the lines stay sharp and keep their exact width in pixels however they bunch up. Bend moves all lines by the same amount, so they stay parallel to each other.",
    "",
    "## Ideas",
    "",
    "- **Op art:** Lines 80, Spacing density waves, Rhythm 0.8, Colors black on white.",
    "- **Barcode:** Spacing barcode, Rhythm 1, Thickness 14, Angle 0.25, Scroll 2.",
    "- **Speed lines:** Angle 0.25, Dashes 0.6, Dash speed 6, Lines 120, Thickness 1.5.",
    "- **Breathing tunnel:** Spacing denser to the edges, Rhythm 0.9, Breathe 0.7.",
    "- **Bauhaus:** Width pattern random, Thickness 40, Lines 12, Colors bauhaus, Background 1.",
    "- **On the beat:** Pulse speed on the bpm, Beat wave 1.5, Width pattern traveling pulse.",
    "- **Rave:** Chaos 1.",
    "- Background 0 with mix type A: only the lines over the layer below (with black on white the white paper is the background).",
    "- Chaos near the max strobes.",
    "",
    "## Speed",
    "",
    "Light on a laptop GPU: three line checks per pixel; very fat lines over a dense spacing check more neighbors (up to 41) and cost more."
  ]
}*/

const float TAU = 6.2831853;

float hash11(float p) { p = fract(p * 0.1031); p *= p + 33.33; p *= p + p; return fract(p); }
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

// effective values, set in main
float gT, gBt, gEnv, gRhythm, gBreathe, gDash, gGlitch, gEv, gChaos;
int gSpacing;

// the width factor (0..1) of line i; X = its place across the screen (-1 .. 1)
float widthOf(float i, float X) {
    float a = thickAmount;
    float f = 1.0;
    if (thickPattern == 1) f = 0.5 + 0.5 * sin(i * 0.45 - gT * 2.0);
    else if (thickPattern == 2) f = hash11(i * 1.37 + 0.5);
    else if (thickPattern == 3) f = clamp(0.5 + 0.5 * X, 0.0, 1.0);
    else if (thickPattern == 4) { float c = mod(gT * 6.0, count * 1.6) - count * 0.8; f = exp(-pow((i - c) / max(count * 0.06, 1.0), 2.0)); }
    float w = mix(1.0, f, a);
    if (gSpacing == 4) w *= 0.25 + 0.75 * hash11(i * 2.1 + 7.0);            // barcode: odd widths
    return w;
}

// one layer of parallel lines; returns the coverage, c = the color
float lineLayer(vec2 p, float pxPerUnit, float layer, out vec3 c) {
    float n = count;
    float u = p.y, s = p.x;                          // across and along the lines (height units)
    // all lines bend by the same amount: they stay parallel
    float bw = bend * 0.08 * sin(s * bendFreq * 3.14159 + gT * 1.5);
    float dbw = bend * 0.08 * bendFreq * 3.14159 * cos(s * bendFreq * 3.14159 + gT * 1.5);
    u += bw;
    // glitch: slices along the lines jump sideways
    if (gGlitch > 0.0) {
        float sl = floor(s * mix(3.0, 24.0, hash21(vec2(gEv, 1.3))) + layer * 7.0);
        if (hash21(vec2(sl, gEv)) < gGlitch * 0.5) u += (hash21(vec2(sl, gEv + 2.0)) - 0.5) * 0.25 * gGlitch;
    }
    // into line units, scrolling and breathing
    float breath = 1.0 + 0.45 * gBreathe * sin(gT * 1.3);
    float x = u * n / breath;
    float dx = n / breath;                            // d x / d u
    // the spacing rhythm: a stretching w(x) with lines at whole numbers of w
    float a = gRhythm;
    float halfN = n * 0.5;
    float X = x / halfN;                               // about -1 .. 1 on screen
    float w, dw;
    if (gSpacing == 1 || gSpacing == 2) {
        float k = gSpacing == 1 ? 1.0 + 2.0 * a : 1.0 / (1.0 + 2.0 * a);
        float ax = max(abs(X), 1e-4);
        w = sign(X) * pow(ax, k) * halfN;
        dw = k * pow(ax, k - 1.0);
    } else if (gSpacing == 3) {
        float ph = X * TAU * 1.5 + gT * 0.4;
        w = x + a * halfN * 0.12 * sin(ph);
        dw = 1.0 + a * 0.12 * TAU * 1.5 * cos(ph);
    } else {
        w = x; dw = 1.0;
    }
    w += gT * scroll;
    // pixels per unit of w (across the lines)
    float pxw = pxPerUnit / max(abs(dw * dx), 1e-4) / sqrt(1.0 + dbw * dbw);
    float i0 = floor(w + 0.5);
    float cov = 0.0;
    float best = 1e5, bi = i0;
    // a fat line reaches over several neighbors: check as many as it can cover (at most 20 each side)
    float hwMax = 0.5 * thickness * RENDERSIZE.y / 1080.0 * (1.0 + beatWave * 1.5);
    int reachN = int(min(ceil(hwMax / max(pxw, 1e-3)) + 1.0, 20.0));
    for (int jj = 0; jj < 41; jj++) {
        int j = jj - reachN;
        if (j > reachN) break;
        float i = i0 + float(j);
        // which lines exist
        if (gSpacing == 4 && hash11(i * 0.71 + 3.0) < 0.35 * a + 0.05) continue;
        if (gSpacing == 5) { float gs = 2.0 + floor(a * 4.0); if (mod(i, gs + 2.0) >= gs) continue; }
        float off = gSpacing == 4 ? (hash11(i * 1.9) - 0.5) * 0.5 * a : 0.0;
        float d = abs(w - i - off) * pxw;            // in pixels
        float hw = 0.5 * thickness * RENDERSIZE.y / 1080.0 * widthOf(i, X);
        // the beat wave: lines thicken and flash as it passes
        float pass = gEnv > 0.0 ? exp(-pow((fract(gBt) * 2.4 - 0.2 - (X * 0.5 + 0.5)) * 6.0, 2.0)) * gEnv : 0.0;
        hw *= 1.0 + beatWave * pass * 1.5;
        // dashes running along, each line at its own pace
        if (gDash > 0.0) {
            float h = hash11(i * 3.3 + layer);
            float on = fract(s * (0.7 + 3.0 * h) + gT * dashSpeed * (0.5 + h));
            if (on > 1.0 - gDash * 0.85) continue;
        }
        float k = 1.0 - smoothstep(hw - 0.7, hw + 0.7, d);
        if (k > cov) cov = k;
        if (d - hw < best) { best = d - hw; bi = i; }
    }
    // color of the nearest line
    float t = TIME * colorSpeed;
    if (palette == 0) c = vec3(0.95);
    else if (palette == 1) c = vec3(0.05);
    else if (palette == 2) c = mod(bi, 2.0) < 0.5 ? colorA.rgb : colorB.rgb;
    else if (palette == 3) c = hue(bi * 0.045 + t);
    else if (palette == 4) c = mix(vec3(1.0, 0.25, 0.3), vec3(1.0, 0.8, 0.25), 0.5 + 0.5 * sin(X * 2.0 + t * 3.0));
    else { float h = hash11(bi * 0.93 + 1.0); c = h < 0.33 ? vec3(0.88, 0.15, 0.12) : h < 0.66 ? vec3(0.98, 0.75, 0.1) : vec3(0.1, 0.28, 0.7); }
    if (gChaos > 0.6) c = palette == 1 ? c : hue(bi * 0.03 + floor(gBt) * 0.21);
    // glow (as negative coverage beyond the line, returned through the color's brightness)
    float gl = glow * exp(-max(best, 0.0) / 6.0) * 0.4;
    return clamp(cov + gl * (palette == 1 ? 0.0 : 1.0), 0.0, 1.5);
}

void main() {
    vec2 R = RENDERSIZE;
    float ch = chaos;
    gChaos = ch;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * ch;
    gBt = TIME * pulse;
    gEnv = pulse > 0.0 ? 1.0 + ch : 0.0;
    gT = TIME;
    float bn = floor(gBt);
    gSpacing = spacing;
    gRhythm = spacingAmount;
    // chaos: the rhythm jumps on the beat, breathing, dashes, glitch
    if (ch > 0.5) { gSpacing = int(hash21(vec2(bn, 4.0)) * 6.0); gRhythm = 0.3 + 0.7 * hash21(vec2(bn, 5.0)); }
    gBreathe = clamp(breathe + 0.6 * ch, 0.0, 1.0);
    gDash = clamp(dashes + (ch > 0.3 ? 0.5 * ch * step(0.5, hash21(vec2(bn, 6.0))) : 0.0), 0.0, 1.0);
    gGlitch = clamp(glitch + 0.6 * ch, 0.0, 1.0);
    gEv = floor(TIME * (4.0 + 10.0 * ch)) + bn * 7.0;

    vec2 p = (gl_FragCoord.xy - 0.5 * R) / R.y;
    float ang = angle * TAU + TIME * spin * TAU * 0.1 + (ch > 0.7 ? floor(hash21(vec2(bn, 9.0)) * 4.0) * TAU * 0.125 : 0.0);
    vec3 paper = palette == 1 ? vec3(0.96, 0.95, 0.92) : vec3(0.0);
    vec3 col = paper;
    float alpha = bgAlpha;
    vec2 q = rot(-ang) * p;
    vec3 c;
    float k = lineLayer(q, R.y, 0.0, c);
    if (palette == 1) col = mix(col, c, clamp(k, 0.0, 1.0));
    else col += c * k;
    alpha = max(alpha, clamp(k, 0.0, 1.0));
    // chaos near the max: inverted frames on the beat
    if (ch > 0.85 && fract(gBt) < 0.12 && mod(bn, 2.0) > 0.5) { col = vec3(1.0) - col; alpha = 1.0; }
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
