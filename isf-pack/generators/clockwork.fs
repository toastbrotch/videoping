/*{
  "DESCRIPTION": "A clockwork of gears that really mesh: every gear hangs on another with its teeth in the other's gaps and turns at the right speed for its tooth count, chains run between distant gears, a second machine turns behind. Brass, steel, flat graphic, blueprint or neon; smooth, ticking like a clock or ticking on the beat. Freak out makes the machine go berserk: racing, slipping teeth, wobbling gears, bursting apart on the beat and rebuilding itself, strobing.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "mechanical", "geometric", "graphic"],
  "INPUTS": [
    { "NAME": "freakOut", "LABEL": "Freak out", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a calm clockwork to a machine going berserk: racing, slipping teeth, wobbling and bursting apart on the beat, new machines every few beats, color strobes, shaking. It brings its own beat when Pulse speed is 0." },
    { "NAME": "gearCount", "LABEL": "Gears", "TYPE": "float", "DEFAULT": 22.0, "MIN": 2.0, "MAX": 48.0,
      "DESCRIPTION": "How many gears the machine has (front and back together)." },
    { "NAME": "module", "LABEL": "Tooth size", "TYPE": "float", "DEFAULT": 14.0, "MIN": 3.0, "MAX": 60.0,
      "DESCRIPTION": "Size of a tooth in pixels at 1080p; the gears grow with it (a gear's size is its tooth count times the tooth size)." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 0.5, "MIN": -5.0, "MAX": 5.0,
      "DESCRIPTION": "How fast the driving gear turns, in turns per 10 seconds; negative = backwards. The others follow by their tooth counts." },
    { "NAME": "motion", "LABEL": "Motion", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["smooth", "tick", "tick on the beat", "back and forth"],
      "DESCRIPTION": "Turning smoothly, ticking in steps like a clock (Tick rate), ticking on every beat, or swinging back and forth." },
    { "NAME": "tickRate", "LABEL": "Tick rate", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.25, "MAX": 12.0,
      "DESCRIPTION": "With tick: ticks per second." },
    { "NAME": "style", "LABEL": "Look", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["brass", "steel", "flat graphic", "blueprint", "neon"],
      "DESCRIPTION": "Polished brass, brushed steel, flat colors with black outlines, white lines on blueprint blue, or glowing neon lines." },
    { "NAME": "spokes", "LABEL": "Cutouts", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How many gears have spoked cutouts (you see the machine behind through them)." },
    { "NAME": "backLayer", "LABEL": "Back machine", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "A second, darker machine turning behind: 0 = none, 1 = as many gears as in front." },
    { "NAME": "rebuild", "LABEL": "New machine every (s)", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 60.0,
      "DESCRIPTION": "Builds a new machine every so many seconds: 0 = always the same one (see Machine)." },
    { "NAME": "seed", "LABEL": "Machine", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Which machine: every number builds another arrangement of gears." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for tick on the beat and the pump. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "How hard the gears jump on the beat." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The background (dark, or blueprint blue): 1 = opaque, 0 = transparent, so only the gears stay over the layer below (mix type A)." },
    { "NAME": "chains", "LABEL": "Chains", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Share of gears linked by a chain to a gear further away (one turning the same way); the links run at the speed of the teeth." }
  ],
  "PASSES": [
    { "TARGET": "gearBuf", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "The machine is built like a real gear train: a driving gear first, then every new gear hangs on an earlier one at exactly the sum of their pitch radii (tooth count times tooth size, halved), wherever it does not hit another gear. A meshing gear turns the other way at the ratio of the tooth counts, and its phase is chosen so its teeth sit in the gaps. A first pass builds the machine once per frame (one pixel per gear, positions with 16-bit precision); the picture then only draws the gears near each pixel. A chain runs on the pitch circles of two gears that turn the same way, along their outer tangents, one link per tooth, at the speed of the teeth.",
    "",
    "## From a clock to a freak-out",
    "",
    "- **Clockwork:** the defaults; Motion tick for a clock.",
    "- **Steampunk:** Look brass, Tooth size 10, Gears 40, Chains 0.5.",
    "- **Blueprint:** Look blueprint, Back machine 0, Speed 0.2.",
    "- **On the beat:** Pulse speed on the bpm, Motion tick on the beat, Pump 1, Look flat graphic.",
    "- **Neon machine:** Look neon, Gears 30, Speed 1.",
    "- **Engine:** Chains 1, Motion tick on the beat, Pulse speed on the bpm, Look steel.",
    "- **Freak out:** turn the knob up (a MIDI knob).",
    "- Background 0 with mix type A: only the gears over the layer below (cutouts let it through).",
    "- Freak out near the max flashes and strobes.",
    "",
    "## Speed",
    "",
    "Heavy on a laptop GPU, about 6 to 9 ms at 1080p with the defaults: every pixel looks at every gear's place and size (and draws only the ones near it); fewer gears and no back machine make it medium, many small gears cost more. The chains cost little."
  ]
}*/

const float TAU = 6.2831853;
const float PI = 3.14159265;
const int MAXG = 48;

float hash11(float p) { p = fract(p * 0.1031); p *= p + 33.33; p *= p + p; return fract(p); }
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

// 16 bits in two 8-bit channels
vec2 enc16(float v) { v = clamp(v, 0.0, 0.99998) * 255.0; return vec2(floor(v) / 255.0, fract(v)); }
float dec16(vec2 c) { return (floor(c.x * 255.0 + 0.5) + c.y) / 255.0; }

vec4 gearTex(int i, int row) { return IMG_NORM_PIXEL(gearBuf, (vec2(float(i), float(row)) + 0.5) / RENDERSIZE); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }
float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-10), 0.0, 1.0);
    return length(pa - ba * h);
}

// the chain around two circles (their outer tangents and arcs): distance to it, s = the place along it
float chainPath(vec2 p, vec2 c1, float ra, vec2 c2, float rb, out float s) {
    vec2 e = c2 - c1;
    float d = length(e);
    e /= d;
    vec2 nr = vec2(-e.y, e.x);
    float sb = clamp((ra - rb) / d, -0.99, 0.99);
    float beta = asin(sb);
    vec2 nt = nr * cos(beta) + e * sb, nb = -nr * cos(beta) + e * sb;
    vec2 T1 = c1 + ra * nt, T2 = c2 + rb * nt, B1 = c1 + ra * nb, B2 = c2 + rb * nb;
    float Ls = length(T2 - T1);
    float aT = 0.5 * PI - beta;
    float arcB = rb * (PI - 2.0 * beta);
    // over the top, from the first gear to the second
    vec2 ba = T2 - T1;
    float h = clamp(dot(p - T1, ba) / dot(ba, ba), 0.0, 1.0);
    float best = length(p - T1 - ba * h);
    s = h * Ls;
    // around the second gear
    vec2 vb = p - c2;
    float angB = atan(dot(vb, nr), dot(vb, e));
    if (abs(angB) <= aT) { float dd = abs(length(vb) - rb); if (dd < best) { best = dd; s = Ls + (aT - angB) * rb; } }
    // back along the bottom
    ba = B1 - B2;
    h = clamp(dot(p - B2, ba) / dot(ba, ba), 0.0, 1.0);
    float dd2 = length(p - B2 - ba * h);
    if (dd2 < best) { best = dd2; s = Ls + arcB + h * Ls; }
    // around the first gear
    vec2 va = p - c1;
    float angA = atan(dot(va, nr), dot(va, e));
    if (abs(angA) >= aT) { float dd = abs(length(va) - ra); if (dd < best) { best = dd; s = 2.0 * Ls + arcB + mod(-aT - angA, TAU) * ra; } }
    return best;
}

// the freak-out moves and wobbles every gear the same way, wherever it is drawn
void freakGear(inout vec2 c, inout float r, float hg, float fo, float env) {
    if (fo > 0.0) {
        vec2 out_ = normalize(c + vec2(1e-3, 0.0));
        c += out_ * fo * fo * (0.15 * env + 0.08 * (0.5 + 0.5 * sin(TIME * 0.7 + hg * 6.3)));
        r *= 1.0 + 0.18 * fo * sin(TIME * (3.0 + hg * 5.0) + hg * 9.0);
    }
}

void main() {
    vec2 R = RENDERSIZE;
    float asp = R.x / R.y;
    float fo = freakOut;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * fo;
    float bt = TIME * pulse;
    float bn = floor(bt);
    float env = pulse > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;

    // which machine: fixed, a new one every few seconds, with Freak out every 4 beats
    float mseed = seed;
    if (rebuild > 0.0) mseed += floor(TIME / rebuild) * 7.31;
    if (fo > 0.7) mseed += floor(bt / 4.0) * 3.17;

    float m = module / 1080.0;                         // tooth size in height units
    float th = m * 1.1;                                 // tooth height
    int nAll = int(clamp(gearCount, 2.0, float(MAXG)));
    int nFront = int(max(2.0, floor(float(nAll) / (1.0 + backLayer))));
    if (backLayer <= 0.0) nFront = nAll;

    // ---- pass 0: build the machine (pixel (i, row) holds gear i) ----
    // row 0: x, y (16 bit each, -2..2); row 1: radius (16 bit), teeth, flags; row 2: phase (16 bit), color, parent
    if (PASSINDEX == 0) {
        vec2 ip = floor(gl_FragCoord.xy);
        int gi = int(ip.x);
        if (ip.y > 2.0 || gi >= MAXG) { gl_FragColor = vec4(0.0); return; }
        vec3 G[MAXG];             // x, y, radius
        float GN[MAXG];           // teeth (0 = not placed)
        float GP[MAXG];           // phase at t = 0
        float GS[MAXG];           // turning sign
        float GPar[MAXG];
        for (int g = 0; g < MAXG; g++) {
            if (g > gi) break;
            GN[g] = 0.0; GPar[g] = -1.0;
            if (g >= nAll) continue;
            bool back = g >= nFront;
            int first = back ? nFront : 0;
            float hs = mseed * 13.7 + float(g) * 1.618;
            if (g == first) {
                // a driving gear near the middle (the back one somewhere else)
                float N = floor(20.0 + hash11(hs) * 28.0);
                G[g] = vec3((hash11(hs + 1.0) - 0.5) * (back ? asp * 0.8 : 0.4), (hash11(hs + 2.0) - 0.5) * (back ? 0.7 : 0.3), m * N * 0.5);
                GN[g] = N; GP[g] = hash11(hs + 3.0) * TAU; GS[g] = 1.0;
                continue;
            }
            for (int tr = 0; tr < 8; tr++) {
                float h = hash11(hs + float(tr) * 3.3);
                // hang on a recent gear (sometimes an older one)
                int span = g - first;
                int p = g - 1 - int(h * h * float(min(span, 8)));
                if (p < first || GN[p] <= 0.0) p = first;
                float N = floor(8.0 + pow(hash11(hs + float(tr) * 5.1 + 0.7), 1.5) * 44.0);
                float r = m * N * 0.5;
                float a = hash11(hs + float(tr) * 7.7 + 0.3) * TAU;
                vec2 c = G[p].xy + (G[p].z + r) * vec2(cos(a), sin(a));
                // stay roughly on the screen
                if (abs(c.x) > asp * 0.5 + r * 0.6 || abs(c.y) > 0.5 + r * 0.6) continue;
                bool ok = true;
                for (int j = 0; j < MAXG; j++) {
                    if (j >= g) break;
                    if (j == p || GN[j] <= 0.0) continue;
                    if ((j >= nFront) != back) continue;
                    if (length(c - G[j].xy) < r + G[j].z + th * 1.6) { ok = false; break; }
                }
                if (!ok) continue;
                G[g] = vec3(c, r);
                GN[g] = N;
                float ratio = GN[p] / N;
                // the phase that puts its teeth into the gaps of the parent
                GP[g] = -ratio * GP[p] + a * (1.0 + ratio) + PI + PI / N;
                GS[g] = -GS[p];
                GPar[g] = float(p);
                break;
            }
        }
        if (gi >= nAll || GN[gi] <= 0.0) { gl_FragColor = vec4(0.0); return; }
        vec3 me = G[gi];
        if (ip.y == 0.0) gl_FragColor = vec4(enc16(me.x * 0.25 + 0.5), enc16(me.y * 0.25 + 0.5));
        else if (ip.y == 1.0) gl_FragColor = vec4(enc16(me.z), GN[gi] / 255.0, (GS[gi] > 0.0 ? 0.5 : 0.25) + (gi >= nFront ? 0.125 : 0.0));
        else {
            float ph = fract(GP[gi] / TAU);
            gl_FragColor = vec4(enc16(ph), hash11(float(gi) * 2.3 + mseed), (GPar[gi] + 1.0) / 64.0);
        }
        return;
    }

    // ---- pass 1: the picture ----
    float spd = speed * (1.0 + 14.0 * fo * fo);
    // the driving gear's angle over time
    float drive;
    if (motion == 1 || (motion == 2 && pulse <= 0.0)) {
        float tk = TIME * tickRate;
        float st = TAU * spd * 0.1 / tickRate;
        drive = (floor(tk) + smoothstep(0.0, 0.25, fract(tk))) * st;
    } else if (motion == 2) {
        float st = TAU * spd * 0.1 / pulse;
        drive = (bn + smoothstep(0.0, 0.2, fract(bt))) * st;
    } else if (motion == 3) {
        drive = sin(TIME * 0.6) * TAU * spd * 0.3;
    } else {
        drive = TIME * spd * TAU * 0.1;
    }

    vec2 p = (gl_FragCoord.xy - 0.5 * R) / R.y;
    // freak out: shaking
    if (fo > 0.4) p += (vec2(hash21(vec2(floor(TIME * 24.0), 1.0)), hash21(vec2(floor(TIME * 24.0), 2.0))) - 0.5) * 0.02 * (fo - 0.4) * (0.4 + env);
    float px = 1.0 / R.y;

    vec3 bg = style == 3 ? vec3(0.05, 0.2, 0.45) : (style == 4 ? vec3(0.0) : vec3(0.025, 0.022, 0.02));
    if (style == 3) {   // a blueprint grid
        vec2 gq = abs(fract(p * 20.0) - 0.5);
        bg += vec3(0.08, 0.12, 0.18) * (1.0 - smoothstep(0.0, 0.04, min(gq.x, gq.y)));
    }
    vec3 col = bg;
    float alpha = bgAlpha;
    vec3 light = vec3(0.0);
    float bestLayer = 2.0;          // 0 = front, 1 = back, 2 = none
    vec3 ovC = vec3(0.0);           // the chains, over the gears
    float ovA = 0.0;
    float ovL = 0.0;                // the same as lines (blueprint, neon)
    float N0 = 0.0;

    for (int i = 0; i < MAXG; i++) {
        if (i >= nAll) break;
        vec4 t1 = gearTex(i, 1);
        float N = floor(t1.z * 255.0 + 0.5);
        if (N <= 0.0) continue;
        if (i == 0) N0 = N;
        vec4 t0 = gearTex(i, 0);
        vec2 c = (vec2(dec16(t0.xy), dec16(t0.zw)) - 0.5) * 4.0;
        float r = dec16(t1.xy);
        float fl = t1.w;
        float f8 = floor(fl * 8.0 + 0.5);          // 4 / 2 = turning sign + or -, + 1 for the back machine
        float layer = mod(f8, 2.0);
        float sgn = f8 >= 4.0 ? 1.0 : -1.0;
        float hg = hash11(float(i) * 3.7 + mseed);
        // freak out: bursting apart on the beat, wobbling sizes
        freakGear(c, r, hg, fo, env);
        c *= 1.0 + 0.04 * pump * env;

        float reach = r + th + (style == 4 ? 0.03 : 0.004);
        vec2 v = p - c;
        float rr = length(v);
        if (rr > reach) continue;
        if (style < 3 && layer >= bestLayer) continue;   // a solid gear in front already covers it

        vec4 t2 = gearTex(i, 2);
        float ph0 = dec16(t2.xy) * TAU;
        // the drive turns every gear at speed K / teeth, the sign alternating along the train: so they mesh
        float K = layer > 0.5 ? 18.0 : max(N0, 1.0);
        float ang = ph0 + sgn * drive * K / N;
        // freak out: slipping teeth
        if (fo > 0.0) ang += fo * fo * 1.5 * sin(TIME * (2.0 + hg * 6.0) + hg * 4.0);
        float a = atan(v.y, v.x) - ang;
        // the tooth profile: a trapezoid wave around the pitch circle
        float tw = abs(fract(a * N / TAU) - 0.5) * 2.0;
        float prof = smoothstep(0.32, 0.62, tw);
        float Rt = r - th * 0.55 + th * 1.1 * prof;
        float d = rr - Rt;                               // < 0 inside the gear
        float aa = px * 1.2;
        float cov = 1.0 - smoothstep(-aa, aa, d);
        // cutouts between the spokes
        float hub = max(r * 0.2, th * 1.2);
        float rimIn = r - th * 2.2;
        bool cut = false;
        float S = 3.0 + floor(hash11(float(i) * 5.3 + mseed) * 4.0);
        float edgeIn = 1e3;
        if (N >= 14.0 && hash11(float(i) * 7.1 + mseed) < spokes && rimIn > hub + th * 2.0) {
            float sa = abs(fract(a * S / TAU) - 0.5) * 2.0 * PI / S * rr;   // distance to the spoke middle, along the circle
            float sw = max(r * 0.07, th * 0.8);
            float hole = max(max(hub + th * 0.6 - rr, rr - rimIn), sw - sa);   // < 0 inside the hole
            cut = hole < 0.0;
            edgeIn = abs(hole);
            cov *= smoothstep(-aa, aa, hole);
        }
        if (cov <= 0.001) continue;
        float edge = min(abs(d), edgeIn);
        float pin = rr - max(hub * 0.45, th * 0.7);

        vec3 c0;
        vec3 gc;
        float lit = 0.75 + 0.3 * dot(v / max(rr, 1e-4), normalize(vec2(-0.6, 0.8))) * smoothstep(0.0, r, rr);
        if (style == 0) {
            c0 = mix(vec3(0.72, 0.5, 0.18), vec3(0.95, 0.78, 0.38), hg);
            gc = c0 * lit * (0.92 + 0.08 * sin(rr / th * 6.0));
            gc = mix(gc, vec3(0.2, 0.13, 0.05), 1.0 - smoothstep(0.0, 2.5 * px, edge));
            if (pin < 0.0) gc = vec3(0.35, 0.25, 0.1) * lit;
        } else if (style == 1) {
            c0 = vec3(0.55 + 0.25 * hg);
            gc = c0 * lit * (0.9 + 0.1 * sin(a * 40.0 + rr * 300.0));
            gc = mix(gc, vec3(0.12), 1.0 - smoothstep(0.0, 2.5 * px, edge));
            if (pin < 0.0) gc = vec3(0.25);
        } else if (style == 2) {
            c0 = hg < 0.3 ? vec3(0.9, 0.15, 0.12) : hg < 0.55 ? vec3(0.98, 0.76, 0.1) : hg < 0.8 ? vec3(0.12, 0.32, 0.85) : vec3(0.95);
            gc = c0;
            gc = mix(gc, vec3(0.03), 1.0 - smoothstep(2.0 * px, 3.5 * px, edge));
            if (pin < 0.0) gc = vec3(0.03);
        } else {
            // lines only: blueprint white, neon colored
            vec3 lc = style == 3 ? vec3(0.9, 0.95, 1.0) : hue(hg * 0.3 + 0.5 + (fo > 0.6 ? bn * 0.17 : 0.0));
            float ln = 1.0 - smoothstep(1.0 * px, 2.2 * px, edge);
            float pinL = 1.0 - smoothstep(1.0 * px, 2.2 * px, abs(pin));
            float circle = 1.0 - smoothstep(0.6 * px, 1.6 * px, abs(rr - r));           // the pitch circle, thin
            float k = max(max(ln, pinL), circle * (style == 3 ? 0.5 : 0.25));
            if (style == 4) {
                float halo = exp(-max(edge, 0.0) / (6.0 * px)) * 0.6;
                light += lc * (k + halo * cov) * (layer > 0.5 ? 0.4 : 1.0);
            } else {
                col = mix(col, lc * (layer > 0.5 ? 0.55 : 1.0), k * cov);
            }
            alpha = max(alpha, k * cov);
            continue;                                    // lines do not hide what is behind
        }
        if (fo > 0.6) gc = mix(gc, hue(hg + bn * 0.21) * lit, (fo - 0.6) * 2.0);
        if (layer > 0.5) gc *= 0.42;
        col = mix(col, gc, cov);
        alpha = max(alpha, cov);
        if (cov > 0.5) bestLayer = layer;
    }

    // ---- the chains of the front machine, in their own loop (keeps the gear loop small) ----
    if (chains > 0.0) {
        float K0 = max(N0, 1.0);
        float aa2 = px * 1.2;
        vec3 metal = style == 0 ? vec3(0.62, 0.6, 0.55) : style == 1 ? vec3(0.7) : style == 2 ? vec3(0.95) : vec3(1.0);
        vec3 dark = style == 2 ? vec3(0.03) : vec3(0.12, 0.11, 0.1);
        for (int i = 0; i < MAXG; i++) {
            if (i >= nFront) break;
            if (hash11(float(i) * 4.3 + mseed + 1.0) >= chains) continue;
            vec4 t1 = gearTex(i, 1);
            float N = floor(t1.z * 255.0 + 0.5);
            if (N <= 0.0) continue;
            float f8 = floor(t1.w * 8.0 + 0.5);
            float sgn = f8 >= 4.0 ? 1.0 : -1.0;
            vec4 t0 = gearTex(i, 0);
            vec2 c = (vec2(dec16(t0.xy), dec16(t0.zw)) - 0.5) * 4.0;
            float r = dec16(t1.xy);
            freakGear(c, r, hash11(float(i) * 3.7 + mseed), fo, env);
            c *= 1.0 + 0.04 * pump * env;
            // a chain to a gear a few places later that turns the same way
            if (chains > 0.0 && hash11(float(i) * 4.3 + mseed + 1.0) < chains) {
                int j = i + 2 + int(hash11(float(i) * 6.6 + mseed) * 3.0);
                if (j < nFront) {
                    vec4 u1 = gearTex(j, 1);
                    float Nj = floor(u1.z * 255.0 + 0.5);
                    float f8j = floor(u1.w * 8.0 + 0.5);
                    float sgnj = f8j >= 4.0 ? 1.0 : -1.0;
                    if (Nj > 0.0 && sgnj == sgn) {
                        vec4 u0 = gearTex(j, 0);
                        vec2 cj = (vec2(dec16(u0.xy), dec16(u0.zw)) - 0.5) * 4.0;
                        float rj = dec16(u1.xy);
                        freakGear(cj, rj, hash11(float(j) * 3.7 + mseed), fo, env);
                        cj *= 1.0 + 0.04 * pump * env;
                        float dcj = length(cj - c);
                        if (dcj > r + rj + th * 3.0 && segDist(p, c, cj) < max(r, rj) + th * 2.0) {
                            float sp;
                            vec2 pw = p + (fo > 0.0 ? vec2(sin(p.y * 60.0 + TIME * 30.0), cos(p.x * 50.0 - TIME * 27.0)) * 0.004 * fo * fo : vec2(0.0));
                            float dch = chainPath(pw, c, r, cj, rj, sp);
                            float wch = th * 0.5;
                            if (dch < wch + 2.0 * px) {
                                float link = PI * m;                    // one link per tooth
                                float q = (sp + sgn * drive * K0 * m * 0.5 * (1.0 + 2.0 * fo * fo)) / link;
                                float fq = fract(q);
                                float joint = length(vec2(min(fq, 1.0 - fq) * link, dch));
                                if (style < 3) {
                                    float k = 1.0 - smoothstep(wch - aa2, wch + aa2, dch);
                                    vec3 lc = mod(floor(q), 2.0) < 0.5 ? metal * 0.9 : metal * 0.6;
                                    lc = mix(lc, dark, 1.0 - smoothstep(wch * 0.35, wch * 0.55, joint));    // the pins
                                    ovC = mix(ovC, lc, k); ovA = max(ovA, k);
                                } else {
                                    float k = max(1.0 - smoothstep(px, 2.2 * px, abs(dch - wch)), (1.0 - smoothstep(px, 2.2 * px, abs(joint - wch * 0.45))) * step(dch, wch));
                                    ovL = max(ovL, k);
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    // chains over the gears
    col = mix(col, ovC, ovA);
    alpha = max(alpha, ovA);
    if (ovL > 0.0) {
        vec3 lc = style == 3 ? vec3(0.9, 0.95, 1.0) : vec3(1.0, 0.4, 0.8);
        if (style == 4) light += lc * ovL; else col = mix(col, lc, ovL);
        alpha = max(alpha, ovL);
    }
    col += light;
    alpha = max(alpha, clamp(max(light.r, max(light.g, light.b)), 0.0, 1.0));
    // freak out near the max: strobe frames on the beat
    if (fo > 0.85 && env > 0.7 && mod(bn, 2.0) > 0.5) { col = vec3(1.0) - col; alpha = 1.0; }
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
