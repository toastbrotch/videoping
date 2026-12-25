/*{
  "DESCRIPTION": "All sorts of animated lines in one generator: waving stripes, turning rays, pulsing rings, spirals, zigzags, flowing strands, a warping grid, stacked waves, string art, club lasers, a square tunnel and interference patterns. Wave, twist, spin, mirror and color them, let the modes change by themselves, pump them on the beat, or turn up Chaos.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "lines", "pattern", "geometric"],
  "INPUTS": [
    { "NAME": "mode", "LABEL": "Lines", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11], "LABELS": ["stripes", "rays", "rings", "spiral", "zigzag", "flow", "grid", "stacked waves", "string art", "lasers", "square tunnel", "interference"],
      "DESCRIPTION": "Which lines: parallel stripes, rays from the middle, rings, a spiral, zigzags, flowing strands, a warping grid, stacked waves (like an oscilloscope stack), string art (lines between points on a circle), club lasers from the floor, a tunnel of squares, interference of two moving sources." },
    { "NAME": "autoChange", "LABEL": "Change every (s)", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Switches to the next kind of lines every so many seconds, with a dissolve: 0 = stays on the chosen one, also with Chaos." },
    { "NAME": "count", "LABEL": "Count", "TYPE": "float", "DEFAULT": 24.0, "MIN": 1.0, "MAX": 200.0,
      "DESCRIPTION": "How many lines (for rays and spirals: arms; for lasers about one beam per 6)." },
    { "NAME": "thickness", "LABEL": "Thickness", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.5, "MAX": 400.0,
      "DESCRIPTION": "Line width in pixels at 1080p: up to 400 = fat bands that merge into shapes." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 0.5, "MIN": -5.0, "MAX": 5.0,
      "DESCRIPTION": "How fast the lines move; negative = the other way." },
    { "NAME": "wave", "LABEL": "Wave", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much the lines bend and swing." },
    { "NAME": "waveFreq", "LABEL": "Wave frequency", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.5, "MAX": 20.0,
      "DESCRIPTION": "How many bends along a line." },
    { "NAME": "twist", "LABEL": "Twist", "TYPE": "float", "DEFAULT": 0.0, "MIN": -5.0, "MAX": 5.0,
      "DESCRIPTION": "Twists the lines: rays and tunnels into whirls, stripes into curves, waves out of phase." },
    { "NAME": "angle", "LABEL": "Angle", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Turns the whole picture (1 = a full turn)." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.0, "MIN": -2.0, "MAX": 2.0,
      "DESCRIPTION": "Keeps turning the picture, turns per 10 seconds." },
    { "NAME": "mirror", "LABEL": "Mirror", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "Mirrors the picture into this many kaleidoscope segments: 0 = off." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["white", "rainbow", "two colors", "neon", "oscilloscope", "fire"],
      "DESCRIPTION": "White lines, a rainbow by line, two alternating colors (magenta and cyan), a neon gradient, oscilloscope green, fire." },
    { "NAME": "colorSpeed", "LABEL": "Color speed", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How fast the rainbow and neon colors move." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Light around the lines." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): the lines pump on the beat. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How much thicker and brighter the lines get on the beat." },
    { "NAME": "chaos", "LABEL": "Chaos", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob for a rave: more wave and twist, mirror segments, shaking, color strobes, and (when Change every is above 0) the kind of lines changes on the beat; it brings its own beat when Pulse speed is 0." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so only the lines glow over the layer below (mix type A)." }
  ],
  "DOC": [
    "Twelve kinds of lines with the same controls. Most are drawn as the level lines of one value (stripes: the height, rings: the distance, spirals: angle and distance together, flow: a drifting noise), so every line keeps its width in any shape; string art and lasers are drawn as real segments.",
    "",
    "## Ideas",
    "",
    "- **Op art:** stripes, Count 60, Wave 0.6, Wave frequency 2, Colors white.",
    "- **Hypnosis:** spiral, Count 30, Twist 2, Speed 1.",
    "- **Club lasers:** lasers, Count 60, Thickness 4, Glow 2, Colors two colors, Pulse speed on the bpm.",
    "- **Times table:** string art, Count 160, Speed 0.3, Colors rainbow: the pattern morphs through cardioids and roses.",
    "- **Oscilloscope stack:** stacked waves, Colors oscilloscope, Count 40.",
    "- **Mandala:** rays, Mirror 8, Twist 3, Colors neon.",
    "- **Show reel:** Change every 6: it walks through all of them.",
    "- **Rave:** Chaos 1; with Change every above 0 the kinds also change on the beat.",
    "- Background 0 with mix type A: only the lines over the layer below.",
    "- Chaos near the max strobes.",
    "",
    "## Speed",
    "",
    "Light on a laptop GPU for most kinds (about 1 ms at 1080p); lasers and Chaos are medium (3.5 to 4 ms); string art draws a segment per line, so a high Count makes it heavy."
  ]
}*/

const float TAU = 6.2831853;
const float PI = 3.14159265;
const int NMODES = 12;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
float vnoise(vec2 p) {
    vec2 i = floor(p), f = fract(p);
    f = f * f * (3.0 - 2.0 * f);
    return mix(mix(hash21(i), hash21(i + vec2(1.0, 0.0)), f.x),
               mix(hash21(i + vec2(0.0, 1.0)), hash21(i + vec2(1.0, 1.0)), f.x), f.y);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-8), 0.0, 1.0);
    return length(pa - ba * h);
}

// the distance (in pixels) to the nearest level line of v, whose gradient is g per pixel
float levelDist(float v, float g) { return abs(fract(v + 0.5) - 0.5) / max(g, 1e-5); }

// effective values, set in main
float gCount, gWave, gFreq, gTwist, gPx;

// one kind of lines at p (height units, centered); returns the distance in pixels, idx = which line
float lines(int m, vec2 p, float t, out float idx) {
    float n = gCount, wv = gWave, wf = gFreq, tw = gTwist, px = gPx;
    idx = 0.0;
    float r = max(length(p), 1e-4);
    float a = atan(p.y, p.x);
    float v, g;
    if (m == 0) {                                   // stripes
        float ph = p.x * wf * PI + t * 2.0;
        float y = p.y + wv * 0.15 * sin(ph) + tw * 0.15 * p.x * p.x;
        v = y * n;
        float dx = wv * 0.15 * wf * PI * cos(ph) + tw * 0.3 * p.x;
        g = n * sqrt(1.0 + dx * dx) * px;
    } else if (m == 1) {                            // rays (a whole number, so no seam)
        float k = floor(n + 0.5);
        float wob = wv * 0.3 * sin(r * wf * 4.0 - t * 2.0);
        v = (a + tw * r + wob) / TAU * k + t * 0.2;
        float dr = tw + wv * 0.3 * wf * 4.0 * cos(r * wf * 4.0 - t * 2.0);
        g = k / TAU * sqrt(1.0 / (r * r) + dr * dr) * px;
    } else if (m == 2) {                            // rings
        float lobes = floor(wf + 0.5);
        float rr = r + wv * 0.05 * sin(a * lobes + t + tw * r * 4.0);
        v = rr * n * 0.5 - t;
        float da = wv * 0.05 * lobes * cos(a * lobes + t + tw * r * 4.0) / max(r, 0.08);   // capped at the center
        g = n * 0.5 * sqrt(1.0 + da * da) * px;
    } else if (m == 3) {                            // spiral
        float arms = max(1.0, floor(n / 8.0 + 0.5));
        float rr = r + wv * 0.03 * sin(a * floor(wf + 0.5) - t);
        v = a / TAU * arms + rr * n * 0.5 * (1.0 + tw * 0.2) - t;
        float k = n * 0.5 * (1.0 + tw * 0.2);
        g = sqrt(k * k + pow(arms / (TAU * r), 2.0)) * px;
    } else if (m == 4) {                            // zigzag
        float tri = abs(fract(p.x * wf * 0.5 + t * 0.3) - 0.5) * 2.0 - 0.5;
        float y = p.y + wv * 0.25 * tri + tw * 0.1 * sin(p.x * 3.0 + t);
        v = y * n;
        float slope = wv * 0.25 * wf;
        g = n * sqrt(1.0 + slope * slope) * px;
    } else if (m == 5) {                            // flow: level lines of a drifting, warped noise
        vec2 q = p * (1.0 + wf * 0.15);
        q += 0.6 * wv * vec2(vnoise(q * 1.7 + t * 0.2), vnoise(q * 1.7 - t * 0.17 + 3.1)) + tw * 0.2 * vec2(-q.y, q.x);
        float f = vnoise(q * 1.3 + vec2(t * 0.15, 0.0)) * 0.65 + vnoise(q * 2.7 - vec2(0.0, t * 0.1)) * 0.35;
        v = f * n * 0.35;
        g = length(vec2(dFdx(v), dFdy(v)));
    } else if (m == 6) {                            // warping grid
        vec2 q = p * (1.0 + wv * 0.6 * sin(length(p) * wf * 2.0 - t * 2.0));
        q = rot(tw * 0.3 * length(p)) * q;
        float vx = q.x * n * 0.5, vy = q.y * n * 0.5 + t * 0.5;
        float dx = levelDist(vx, length(vec2(dFdx(vx), dFdy(vx))));
        float dy = levelDist(vy, length(vec2(dFdx(vy), dFdy(vy))));
        idx = dx < dy ? floor(vx + 0.5) : floor(vy + 0.5) + 50.0;
        return min(dx, dy);
    } else if (m == 7) {                            // stacked waves
        float sp = 0.9 / max(n, 2.0);
        float best = 1e5;
        float i0 = floor((p.y + 0.45) / sp + 0.5);
        for (int j = -1; j <= 1; j++) {
            float i = i0 + float(j);
            if (i < 0.0 || i > n) continue;
            float amp = wv * sp * 4.0 * (0.3 + 0.7 * vnoise(vec2(i * 0.3, t * 0.3)));
            float env = exp(-pow(p.x * 2.2, 2.0));                 // the waves swell in the middle
            float ph = p.x * wf * 6.0 + t * 2.0 + i * tw * 0.4;
            float y = -0.45 + i * sp + amp * env * sin(ph);
            float slope = amp * env * wf * 6.0 * cos(ph);
            float d = abs(p.y - y) / sqrt(1.0 + slope * slope) / px;
            if (d < best) { best = d; idx = i; }
        }
        return best;
    } else if (m == 8) {                            // string art: point i to point i * k on a circle
        float N = clamp(floor(n), 8.0, 160.0);
        float k = 2.0 + t * 0.1;
        float R = 0.43;
        float best = 1e5;
        // outside the circle no line can be near: skip the loop (most of the screen)
        if (r > R + 0.03) return (r - R) / px;
        for (int i = 0; i < 160; i++) {
            float fi = float(i);
            if (fi >= N) break;
            float a1 = fi / N * TAU + tw * 0.1 * t, a2 = mod(fi * k, N) / N * TAU + tw * 0.1 * t;
            vec2 A = R * vec2(cos(a1), sin(a1)), B = R * vec2(cos(a2), sin(a2));
            float d = segDist(p, A, B);
            if (d < best) { best = d; idx = fi; }
        }
        return best / px;
    } else if (m == 9) {                            // lasers from the floor
        float M = clamp(floor(n / 6.0), 2.0, 24.0);
        float best = 1e5;
        for (int i = 0; i < 24; i++) {
            float fi = float(i);
            if (fi >= M) break;
            vec2 e = vec2((fi + 0.5) / M - 0.5, -0.5) * vec2(1.6, 1.0);
            float ang = PI * 0.5 + sin(t * (0.6 + 0.2 * fi / M) + fi * 1.3 + tw * fi * 0.3) * (0.35 + 0.9 * wv);
            vec2 dir = vec2(cos(ang), sin(ang));
            vec2 q = p - e;
            float along = max(dot(q, dir), 0.0);
            float d = length(q - dir * along);
            if (d < best) { best = d; idx = fi; }
        }
        return best / px;
    } else if (m == 10) {                           // square tunnel
        vec2 q = rot(tw * 0.6 * log(r + 0.05) + t * 0.2) * p;
        q *= 1.0 + wv * 0.15 * sin(a * floor(wf + 0.5) * 2.0 + t);
        v = max(abs(q.x), abs(q.y)) * n * 0.5 - t;
        g = length(vec2(dFdx(v), dFdy(v)));
    } else {                                        // interference of two moving sources
        vec2 s1 = vec2(0.35 * sin(t * 0.37), 0.2 * cos(t * 0.29));
        vec2 s2 = vec2(-0.35 * cos(t * 0.31), 0.2 * sin(t * 0.41)) * (1.0 + wv);
        float r1 = length(p - s1), r2 = length(p - s2);
        // hyperbolas (difference) and, with Wave, ellipses (sum): their mix is the interference
        v = (r1 - r2) * n * 0.5 * (1.0 - 0.5 * wv) + (r1 + r2) * n * 0.25 * wv + (r1 + r2) * tw * 2.0 + t * 0.5;
        g = length(vec2(dFdx(v), dFdy(v)));
    }
    idx = floor(v + 0.5);
    return levelDist(v, g);
}

void main() {
    vec2 R = RENDERSIZE;
    float px = 1.0 / R.y;
    gPx = px;
    float ch = chaos;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * ch;     // Chaos brings a beat of its own
    float bt = TIME * pulse;
    float bn = floor(bt);
    float env = pulse > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;
    float pumpE = pump + 1.2 * ch;

    gCount = count;
    gWave = clamp(wave + 0.5 * ch * (0.5 + 0.5 * sin(TIME * 0.7)), 0.0, 1.5);
    gFreq = waveFreq;
    gTwist = twist + ch * 2.5 * sin(TIME * 0.23 + bn * 0.7);
    float t = TIME * speed * (1.0 + 2.0 * ch);

    vec2 p = (gl_FragCoord.xy - 0.5 * R) * px;
    // chaos: shake on the beat
    if (ch > 0.4) p += (vec2(hash21(vec2(bn, 1.0)), hash21(vec2(bn, 2.0))) - 0.5) * env * (ch - 0.4) * 0.05;
    p = rot(-angle * TAU - TIME * spin * TAU * 0.1) * p;
    // mirror into segments
    float segs = floor(mirror + (ch > 0.5 ? floor(hash21(vec2(bn, 3.0)) * 8.0 * (ch - 0.5) * 2.0) : 0.0) + 0.5);
    if (segs >= 1.0) {
        float sa = TAU / (2.0 * segs);
        float a = atan(p.y, p.x);
        a = abs(mod(a + sa, 2.0 * sa) - sa);
        p = length(p) * vec2(cos(a), sin(a));
    }

    // which kind: the chosen one, every few seconds the next, with Chaos on the beat; dissolve between
    int m = mode;
    // 0 = never changes (also with Chaos); Chaos only makes the changes faster and puts them on the beat
    if (autoChange > 0.0) {
        float ct = ch > 0.3 ? bt / max(1.0, floor(4.0 - 3.0 * ch)) : TIME / autoChange;
        float c = floor(ct);
        float f = fract(ct);
        int cur = (mode + int(c)) % NMODES, nxt = (mode + int(c) + 1) % NMODES;
        if (ch > 0.3) { cur = int(hash21(vec2(c, 5.0)) * float(NMODES)); nxt = int(hash21(vec2(c + 1.0, 5.0)) * float(NMODES)); }
        // the last part of each period dissolves into the next one
        float dw = ch > 0.3 ? 0.15 : min(1.0 / autoChange, 0.5);
        float prog = smoothstep(1.0 - dw, 1.0, f);
        float nz = vnoise(gl_FragCoord.xy * px * 6.0) * 0.8 + 0.2 * hash21(gl_FragCoord.xy);
        m = nz < prog ? nxt : cur;
    }

    float idx;
    float d = lines(m, p, t, idx);

    float w = thickness * R.y / 1080.0 * 0.5 * (1.0 + 0.8 * pumpE * env);
    float core = 1.0 - smoothstep(w - 0.75, w + 0.75, d);
    float halo = glow * exp(-d / (w * 3.0 + 4.0)) * 0.55;
    vec3 c;
    if (palette == 0) c = vec3(0.95);
    else if (palette == 1) c = hue(idx * 0.07 + TIME * colorSpeed);
    else if (palette == 2) c = mod(idx, 2.0) < 0.5 ? vec3(1.0, 0.15, 0.75) : vec3(0.1, 0.85, 1.0);
    else if (palette == 3) c = mix(vec3(1.0, 0.1, 0.6), vec3(0.15, 0.55, 1.0), 0.5 + 0.5 * sin(p.x * 3.0 + p.y * 2.0 + TIME * colorSpeed * 3.0));
    else if (palette == 4) c = vec3(0.3, 1.0, 0.45);
    else c = mix(vec3(1.0, 0.15, 0.05), vec3(1.0, 0.85, 0.2), fract(idx * 0.137));
    if (ch > 0.6) c = hue(dot(c, vec3(0.2, 0.3, 0.5)) + bn * 0.13);
    float bright = 1.0 + pumpE * env;
    vec3 light = c * (core + halo) * bright;

    vec3 col = light;
    float alpha = max(bgAlpha, clamp(max(light.r, max(light.g, light.b)), 0.0, 1.0));
    // chaos near the max: inverted strobe frames on the beat
    if (ch > 0.85 && env > 0.7 && mod(bn, 2.0) > 0.5) { col = vec3(1.0) - col; alpha = 1.0; }
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
