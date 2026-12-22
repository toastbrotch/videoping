/*{
  "DESCRIPTION": "New Year's Eve fireworks over a city skyline: rockets rise and burst into peonies, rings, willows, glitter, hearts, stars and pinwheels, the sky flashes, the smoke glows, champagne bubbles rise and confetti falls. Madness turns it into total chaos: rapid fire, strobes, screen shake, cycling colors and a kaleidoscope sky.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "seasonal", "new year", "fireworks", "fun"],
  "INPUTS": [
    { "NAME": "madness", "LABEL": "Madness", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a nice show to total chaos: more and faster fireworks, bigger bursts, strobes, screen shake, cycling colors, kaleidoscope, confetti storm, a beat of its own. Adds to the sliders below." },
    { "NAME": "density", "LABEL": "Fireworks", "TYPE": "float", "DEFAULT": 8.0, "MIN": 1.0, "MAX": 24.0,
      "DESCRIPTION": "How many fireworks are in the air at once." },
    { "NAME": "size", "LABEL": "Size", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.2, "MAX": 3.0,
      "DESCRIPTION": "Size of the bursts: 3 = they fill the screen." },
    { "NAME": "kind", "LABEL": "Kinds", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["mix", "classic", "rings", "willows", "glitter", "hearts & stars"],
      "DESCRIPTION": "Which bursts: mix (all of them), classic (round peonies), rings, willows (long golden drooping trails), glitter (twinkling), hearts & stars (and pinwheels)." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["multicolor", "gold & silver", "rainbow", "neon", "champagne"],
      "DESCRIPTION": "Colors of the bursts: multicolor, gold & silver, rainbow (every burst all colors), neon, champagne (gold, rose, white)." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Speed of the whole show: 0 = frozen in the air." },
    { "NAME": "trails", "LABEL": "Trails", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Length of the sparks' trails: 0 = dots, 1 = long streaks." },
    { "NAME": "gravity", "LABEL": "Gravity", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How much the sparks fall: 0 = they float, 4 = they rain down." },
    { "NAME": "glitter", "LABEL": "Glitter", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Sparks twinkle and crackle as they burn out: 0 = none (also with Madness; the glitter kind always twinkles)." },
    { "NAME": "flash", "LABEL": "Flash", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The sky and the smoke light up at every burst, and Madness adds strobe frames: 0 = none (also with Madness)." },
    { "NAME": "skyline", "LABEL": "Skyline", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "A city skyline with lit windows at the bottom: 0 = none, 1 = full." },
    { "NAME": "bubbles", "LABEL": "Champagne", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Champagne bubbles rising across the screen: 0 = none (also with Madness)." },
    { "NAME": "confetti", "LABEL": "Confetti", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Confetti falling and spinning: 0 = none (also with Madness)." },
    { "NAME": "shake", "LABEL": "Shake", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "The picture shakes at every bang: 0 = still (also with Madness)." },
    { "NAME": "kaleido", "LABEL": "Kaleidoscope", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Mirrors the sky into a turning kaleidoscope: 0 = off (also with Madness), more = more segments." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): the fireworks burst on the beat. Animate it with the bpm; 0 = free timing." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The night sky: 1 = opaque, 0 = transparent, so the fireworks burst over the layer below (mix type A)." }
  ],
  "PASSES": [
    { "TARGET": "slotBuf", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "Fireworks over a city: rockets climb with a spark trail and burst. Each burst is computed in closed form (the sparks fly out, slow down in the air and fall with gravity), so dozens can fly at once without any buffer.",
    "",
    "## From a show to madness",
    "",
    "- **City show:** Madness 0, the rest as is.",
    "- **Midnight:** the defaults.",
    "- **Golden rain:** Kinds willows, Colors gold & silver, Trails 1, Gravity 2.",
    "- **Love:** Kinds hearts & stars, Colors champagne, Champagne 0.6.",
    "- **On the beat:** Pulse speed on the bpm: every beat sets off bursts.",
    "- **Madness:** turn the knob up (a MIDI knob); add Kaleidoscope for a mandala of fireworks. Madness boosts Glitter, Flash, Shake, Kaleidoscope, Champagne and Confetti only where they are above 0, so a 0 keeps that part off.",
    "- Background 0 with mix type A: the fireworks burst over the layer below.",
    "- Flash, Madness and glitter strobe.",
    "",
    "## Speed",
    "",
    "Heavy on a laptop GPU: about 7 ms at 1080p with the defaults, 13 ms at Madness 1 (up to 22 bursts in the air). Madness 0 or fewer Fireworks make it medium; small bursts are cheaper than huge ones (a first pass computes every burst once per frame, a pixel only looks at the sparks that can reach it)."
  ]
}*/

const float PI = 3.14159265;
const float TAU = 6.2831853;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }
float segDist(vec2 p, vec2 a, vec2 b, out float h) {
    vec2 pa = p - a, ba = b - a;
    h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-8), 0.0, 1.0);
    return length(pa - ba * h);
}

vec3 burstColor(float h) {
    if (palette == 0) {
        float k = floor(h * 7.0);
        return k < 1.0 ? vec3(1.0, 0.15, 0.1) : k < 2.0 ? vec3(0.2, 1.0, 0.3) : k < 3.0 ? vec3(0.25, 0.45, 1.0)
             : k < 4.0 ? vec3(1.0, 0.75, 0.2) : k < 5.0 ? vec3(0.8, 0.3, 1.0) : k < 6.0 ? vec3(0.2, 0.95, 1.0) : vec3(1.0);
    }
    if (palette == 1) return h < 0.55 ? vec3(1.0, 0.72, 0.3) : vec3(0.9, 0.93, 1.0);
    if (palette == 2) return hue(h);
    if (palette == 3) { float k = floor(h * 4.0); return k < 1.0 ? vec3(1.0, 0.1, 0.75) : k < 2.0 ? vec3(0.1, 1.0, 1.0) : k < 3.0 ? vec3(0.7, 1.0, 0.1) : vec3(0.6, 0.2, 1.0); }
    return h < 0.4 ? vec3(1.0, 0.78, 0.45) : h < 0.75 ? vec3(1.0, 0.55, 0.6) : vec3(1.0, 0.97, 0.9);
}

// polar shape of a burst: radius factor at angle a
float shapeR(int type, float a) {
    if (type == 4) {   // heart
        float s = sin(a), c = cos(a);
        return ((s * sqrt(abs(c))) / (s + 1.4) - 2.0 * s + 2.0) / 3.2;
    }
    if (type == 5) return 0.5 + 0.5 * pow(abs(cos(2.5 * (a - PI * 0.5))), 2.0);   // star
    return 1.0;
}

// effective values, set in main
float gM, gTrails, gGrav, gGlitter, gT;

// one spark: index i of a shell with N sparks; returns its light at q
vec3 spark(vec2 q, float i, float N, float shell, vec4 bp, float tau, float L, int type, vec3 c1, vec3 c2, float aa, float sid) {
    float hi = hash21(vec2(i + shell * 101.0, sid));
    float a = (i + (hi - 0.5) * 0.5) / N * TAU;
    if (type == 6) a += tau * 1.8 * (shell > 0.5 ? -1.0 : 1.0);          // pinwheel
    float sp = (shell > 0.5 ? 0.55 : 1.0) * (0.88 + 0.12 * hash21(vec2(i, sid + 7.0))) * shapeR(type, a);
    if (type == 0 && shell > 0.5) sp *= 0.5 + 0.5 * hi;                  // a filled peony
    // drag: fast out, slow down
    float k = type == 3 ? 2.0 : 3.2;
    float R = bp.z;
    float norm = 1.0 / (1.0 - exp(-k * 1.2));
    float tl = (type == 3 ? 0.9 : 0.35) * (0.15 + gTrails * 1.3);
    float t0 = max(tau - tl, 0.0);
    float r1 = R * sp * (1.0 - exp(-k * tau)) * norm;
    float r0 = R * sp * (1.0 - exp(-k * t0)) * norm;
    float g = gGrav * (type == 3 ? 0.09 : 0.05);
    vec2 dir = vec2(cos(a), sin(a));
    if (type == 1) dir.y *= bp.w;                                       // tilted ring
    vec2 p1 = dir * r1;
    vec2 p0 = dir * r0 + vec2(0.0, g * (tau * tau - t0 * t0));          // the trail start fell less
    float h;
    float d = segDist(q, p0, p1, h);
    // fade over the life; glitter crackles at the end
    float life = clamp(tau / L, 0.0, 1.0);
    float b = (1.0 - smoothstep(0.55, 1.0, life)) * (0.6 + 0.8 * exp(-tau * 3.0));
    float gl = (type == 2 ? 1.0 : gGlitter) * smoothstep(0.25, 0.7, life);
    if (gl > 0.0) b *= mix(1.0, step(0.55, hash21(vec2(i + shell * 50.0, floor(gT * 24.0) + sid))) * 2.2, gl);
    float w = 0.0022 + aa;
    float head = exp(-dot(q - p1, q - p1) / (w * w * 2.5));
    float tr = exp(-d * d / (w * w * 0.8)) * h * h * (0.25 + 0.75 * gTrails);
    vec3 col = mix(c1, c2, palette == 2 ? hi : step(0.5, fract(i * 0.5)) * (shell > 0.5 ? 1.0 : 0.0));
    if (palette == 2) col = hue(a / TAU + sid * 0.1);
    col = mix(col, vec3(1.0, 0.9, 0.7), (1.0 - life) * 0.35 * head);       // hot heads
    if (type == 3) col = mix(col, vec3(1.0, 0.65, 0.25), 0.7);               // willows burn gold
    return col * (head * 1.6 + tr) * b;
}

// ---- pass 0: the data of every burst, once per frame, into a few pixels of slotBuf ----
// pixel (k, 0): position x, y, radius, tilt (as hashes)   (k, 1): color 1, type
// pixel (k, 2): color 2, spark count hash                  (k, 3): time (16 bits), seed, active
// pixel (32, 0): sky flash / 4                              (33, 0): bang shake
const float MAXSLOTS = 32.0;

float gSpd, gSlots, gPulse;

// timing of slot k: time since its burst (negative while the rocket climbs) and its cycle
void slotTime(float fk, out float tau, out float cyc) {
    if (gPulse > 0.0) {
        float Pb = 4.0;
        float tb = TIME * gPulse - mod(fk, Pb) + 0.5;
        cyc = floor(tb / Pb);
        tau = (mod(tb, Pb) - 0.5) / gPulse;
    } else {
        float P = 3.2;
        float lt = TIME * gSpd + hash21(vec2(fk, 1.7)) * P;
        cyc = floor(lt / P);
        tau = mod(lt, P) - 0.9;
    }
}
int slotType(float ht) {
    if (kind == 0) return int(ht * 7.0);
    if (kind == 1) return 0;
    if (kind == 2) return 1;
    if (kind == 3) return 3;
    if (kind == 4) return 2;
    return ht < 0.4 ? 4 : (ht < 0.75 ? 5 : 6);
}
vec4 slotFetch(float k, float row) { return IMG_NORM_PIXEL(slotBuf, (vec2(k, row) + 0.5) / RENDERSIZE); }

void main() {
    float m = madness;
    gM = m;
    gT = TIME;
    gSpd = speed * (1.0 + 1.2 * m);
    gPulse = pulseSpeed;
    gSlots = clamp(floor(density + 14.0 * m * m), 1.0, MAXSLOTS);
    vec2 R = RENDERSIZE;

    if (PASSINDEX == 0) {
        vec2 ip = floor(gl_FragCoord.xy);
        if (ip.y > 3.0 || ip.x > 33.0) { gl_FragColor = vec4(0.0); return; }
        if (ip.x >= 32.0) {
            if (ip.y > 0.0) { gl_FragColor = vec4(0.0); return; }
            vec2 sh = vec2(0.0);
            vec3 fl = vec3(0.0);
            for (int k = 0; k < 32; k++) {
                float fk = float(k);
                if (fk >= gSlots) break;
                float tau, cyc;
                slotTime(fk, tau, cyc);
                if (tau < 0.0) continue;
                float sid = floor(hash21(vec2(fk, cyc) + 0.31) * 255.0) / 255.0 * 100.0;
                float bang = exp(-tau * 9.0);
                sh += (vec2(hash21(vec2(sid, 2.0)), hash21(vec2(sid, 3.0))) - 0.5) * bang;
                fl += burstColor(hash21(vec2(sid, 4.0))) * exp(-tau * 6.0);
            }
            gl_FragColor = ip.x == 32.0 ? vec4(clamp(fl / 4.0, 0.0, 1.0), 1.0) : vec4(clamp(sh * 0.5 + 0.5, 0.0, 1.0), 0.0, 1.0);
            return;
        }
        float fk = ip.x;
        float tau, cyc;
        slotTime(fk, tau, cyc);
        float sid = floor(hash21(vec2(fk, cyc) + 0.31) * 255.0) / 255.0 * 100.0;
        if (ip.y == 0.0) gl_FragColor = vec4(hash21(vec2(sid, 5.0)), hash21(vec2(sid, 6.0)), hash21(vec2(sid, 7.0)), hash21(vec2(sid, 8.0)));
        else if (ip.y == 1.0) { int ty = slotType(hash21(vec2(sid, 9.0))); gl_FragColor = vec4(burstColor(hash21(vec2(sid, 4.0))), (float(ty) + 0.5) / 8.0); }
        else if (ip.y == 2.0) gl_FragColor = vec4(burstColor(hash21(vec2(sid, 10.0))), hash21(vec2(sid, 12.0)));
        else {
            float v = clamp((tau + 1.0) / 5.0, 0.0, 1.0) * 255.0;
            bool isOn = fk < gSlots && tau > -1.0 && tau < 3.0;
            gl_FragColor = vec4(floor(v) / 255.0, fract(v), sid / 100.0, isOn ? 1.0 : 0.0);
        }
        return;
    }

    // ---- pass 1: the picture ----
    float px = R.y / 1080.0;
    float aa = 1.0 / R.y;
    vec2 uv0 = (gl_FragCoord.xy - 0.5 * R) / R.y;
    float asp = R.x / R.y;
    gTrails = clamp(trails + 0.3 * m, 0.0, 1.0);
    gGrav = gravity;
    gGlitter = glitter > 0.0 ? clamp(glitter + 0.5 * m, 0.0, 1.0) : 0.0;   // a slider at 0 stays off, even with Madness
    float flashE = flash > 0.0 ? clamp(flash + 0.6 * m, 0.0, 1.0) : 0.0;
    float sizeE = size * (1.0 + 0.6 * m);
    float beatEnv = pulseSpeed > 0.0 ? pow(1.0 - fract(TIME * pulseSpeed), 3.0)
                  : pow(1.0 - fract(TIME * 2.2 * m), 3.0) * step(0.01, m);

    vec3 skyFlash = slotFetch(32.0, 0.0).rgb * 4.0;
    vec2 shakeV = slotFetch(33.0, 0.0).rg * 2.0 - 1.0;
    float shakeE = shake > 0.0 ? shake + 1.2 * m : 0.0;
    vec2 jolt = shakeV * shakeE * 0.03;
    if (m > 0.6 && shake > 0.0) jolt += (vec2(hash21(vec2(floor(TIME * 30.0), 1.0)), hash21(vec2(floor(TIME * 30.0), 2.0))) - 0.5) * beatEnv * (m - 0.6) * 0.05;
    vec2 uv = uv0 + jolt;

    // kaleidoscope sky
    float kal = kaleido > 0.0 ? clamp(kaleido + (m > 0.75 ? (m - 0.75) * 3.0 : 0.0), 0.0, 1.0) : 0.0;
    if (kal > 0.0) {
        float segs = 2.0 + floor(kal * 8.0 + 0.5);
        vec2 c = vec2(0.0, 0.1);
        vec2 d = rot(TIME * 0.2 * kal) * (uv - c);
        float a = atan(d.y, d.x);
        float sa = TAU / segs;
        a = abs(mod(a, sa) - 0.5 * sa);
        uv = c + length(d) * vec2(cos(a + PI * 0.5 - 0.25 * sa), sin(a + PI * 0.5 - 0.25 * sa));
    }

    // night sky
    vec3 col = mix(vec3(0.0), vec3(0.015, 0.02, 0.07), clamp(0.5 - uv.y, 0.0, 1.0));
    col += min(skyFlash, vec3(1.2)) * flashE * 0.09 * (0.6 + 0.4 * clamp(0.6 - uv.y, 0.0, 1.0));
    float alpha = bgAlpha;
    vec3 light = vec3(0.0);

    // fireworks
    for (int k = 0; k < 32; k++) {
        float fk = float(k);
        if (fk >= gSlots) break;
        vec4 s3 = slotFetch(fk, 3.0);
        if (s3.w < 0.5) continue;
        float tau = (s3.x + s3.y / 255.0) * 5.0 - 1.0;
        float sid = s3.z * 100.0;
        vec4 s0 = slotFetch(fk, 0.0);
        vec2 bpos = vec2((s0.x - 0.5) * asp * 0.85, -0.05 + 0.42 * s0.y);

        if (tau < 0.0) {
            // the rocket climbing
            float rise = gPulse > 0.0 ? 0.5 / gPulse : 0.9;
            float u = clamp(1.0 + tau / rise, 0.0, 1.0);
            vec2 start = vec2(bpos.x + (hash21(vec2(sid, 11.0)) - 0.5) * 0.1, -0.55);
            vec2 rp = mix(start, bpos, 1.0 - (1.0 - u) * (1.0 - u));
            if (u < 0.02 || abs(uv.x - rp.x) > 0.03 || uv.y > rp.y + 0.03 || uv.y < rp.y - 0.12) continue;
            float h;
            float d = segDist(uv, rp - vec2(0.0, 0.07), rp, h);
            float fl = 0.6 + 0.4 * hash21(vec2(floor(TIME * 30.0), fk));
            light += vec3(1.0, 0.75, 0.4) * (exp(-d * d / 0.000008) * h * 0.8 + exp(-dot(uv - rp, uv - rp) / 0.00002) * 1.5) * fl;
            continue;
        }
        vec4 s1 = slotFetch(fk, 1.0);
        int type = int(s1.w * 8.0);
        float L = type == 3 ? 3.0 : 2.0;
        if (tau > L) continue;
        // the whole burst falls with gravity
        float g = gGrav * (type == 3 ? 0.09 : 0.05);
        vec2 q = uv - bpos + vec2(0.0, g * tau * tau);
        float dq = length(q);
        vec3 c1 = s1.rgb;
        // smoke glow around the burst
        light += c1 * flashE * 0.012 / (dq * dq + 0.02) * exp(-tau * 1.5);
        float bR = (0.14 + 0.16 * s0.z) * sizeE;
        // the sparks only reach as far as the burst has grown
        float kd = type == 3 ? 2.0 : 3.2;
        float grow = (1.0 - exp(-kd * tau)) / (1.0 - exp(-kd * 1.2));
        float reach = bR * 1.35 * min(grow, 1.3) + 0.035;
        if (dq > reach) continue;
        // and the round ones leave a hollow inside the trails
        bool round = type <= 3;
        float tl = (type == 3 ? 0.9 : 0.35) * (0.15 + gTrails * 1.3);
        float t0 = max(tau - tl, 0.0);
        float rin = bR * (1.0 - exp(-kd * t0)) / (1.0 - exp(-kd * 1.2)) * (type == 1 ? 0.88 * (0.35 + 0.65 * s0.w) : 0.88) - 0.03;
        float inner = type == 0 ? 0.24 : (type == 2 ? 0.48 : 1.0);   // the inner shell's slowest sparks
        bool hasShell2 = type == 0 || type == 2 || type >= 4;
        bool hit1 = !round || dq > rin;
        bool hit2 = hasShell2 && (!round || dq > rin * inner);
        if (!hit1 && !hit2) continue;
        vec4 s2 = slotFetch(fk, 2.0);
        vec3 c2 = s2.rgb;
        if (m > 0.5) { c1 = hue(hash21(vec2(sid, 4.0)) + TIME * (m - 0.5)); c2 = hue(hash21(vec2(sid, 10.0)) - TIME * (m - 0.5)); }
        float tilt = 0.35 + 0.65 * s0.w;
        float N = 26.0 + floor(s2.w * 22.0) + 12.0 * m;
        vec2 qa = q;
        if (type == 1) qa.y /= tilt;
        float a0 = atan(qa.y, qa.x);
        vec4 bp = vec4(bpos, bR, tilt);
        // the nearest spark of each shell by angle
        if (hit1) {
            float a = type == 6 ? a0 - tau * 1.8 : a0;
            light += spark(q, mod(floor(a / TAU * N + 0.5), N), N, 0.0, bp, tau, L, type, c1, c2, aa, sid);
        }
        if (hit2) {
            float a = type == 6 ? a0 + tau * 1.8 : a0;
            light += spark(q, mod(floor(a / TAU * N + 0.5), N), N, 1.0, bp, tau, L, type, c2, c1, aa, sid);
        }
    }

    // skyline (not mirrored by the kaleidoscope)
    float sky = skyline;
    if (sky > 0.0) {
        vec2 sp = uv0 + jolt;
        float bw = 0.06;
        float bi = floor(sp.x / bw);
        float hb = hash21(vec2(bi, 3.3));
        float top = -0.5 + (0.06 + 0.2 * hb * hb + 0.08 * hash21(vec2(floor(sp.x / (bw * 3.0)), 4.4))) * sky;
        if (hb > 0.93) top += 0.12 * sky;   // a tower
        if (sp.y < top) {
            vec3 bc = vec3(0.012, 0.012, 0.025) + skyFlash * flashE * 0.03;
            vec2 wq = vec2(sp.x / 0.012, sp.y / 0.016);
            vec2 wc = floor(wq);
            vec2 wf = fract(wq);
            float lit = step(hash21(wc + bi * 7.0 + floor(TIME * (0.05 + m * 4.0)) * step(0.5, hash21(wc + 1.0))), 0.35);
            if (wf.x > 0.25 && wf.x < 0.75 && wf.y > 0.25 && wf.y < 0.8 && sp.y < top - 0.012) {
                vec3 wcol = m > 0.6 ? hue(hash21(wc + 2.0) + TIME * 0.5) : vec3(1.0, 0.8, 0.45);
                bc += wcol * lit * 0.55 * sky;
            }
            col = mix(col, bc, sky);
            light *= 1.0 - sky;
            alpha = mix(alpha, 1.0, sky);
        }
    }

    // champagne bubbles
    float bub = bubbles > 0.0 ? clamp(bubbles + 0.3 * m, 0.0, 1.0) : 0.0;   // 0 stays off, even with Madness
    if (bub > 0.0) {
        for (int i = 0; i < 2; i++) {
            float fi = float(i);
            float sz = 9.0 + fi * 7.0;
            vec2 bpp = uv0 * sz;
            bpp.y -= TIME * (0.8 + fi * 0.5) * (1.0 + m);
            bpp.x += sin(bpp.y * 1.3 + fi * 3.0) * 0.15;
            vec2 bc = floor(bpp);
            if (hash21(bc + fi * 31.0) < bub * 0.6) {
                vec2 o = vec2(hash21(bc + 1.3 + fi), hash21(bc + 2.6 + fi)) - 0.5;
                float r = 0.08 + 0.12 * hash21(bc + 3.9);
                float dd = length(fract(bpp) - 0.5 - o * 0.5);
                float ring = exp(-pow((dd - r) / 0.02, 2.0)) * 0.6 + exp(-pow(length(fract(bpp) - 0.5 - o * 0.5 + vec2(r * 0.4, -r * 0.4)) / 0.025, 2.0));
                light += vec3(1.0, 0.92, 0.7) * ring * 0.5;
            }
        }
    }

    // confetti
    float conf = confetti > 0.0 ? clamp(confetti + 0.5 * m, 0.0, 1.0) : 0.0;
    if (conf > 0.0) {
        for (int i = 0; i < 2; i++) {
            float fi = float(i);
            float sz = 12.0 + fi * 9.0;
            vec2 cp = uv0 * sz;
            cp.y += TIME * (1.0 + fi * 0.4) * (1.0 + 1.5 * m);
            cp.x += sin(cp.y * 0.8 + fi) * 0.4;
            vec2 cc = floor(cp);
            if (hash21(cc + fi * 17.0) < conf * 0.5) {
                vec2 d = fract(cp) - 0.5 - (vec2(hash21(cc + 1.1), hash21(cc + 2.2)) - 0.5) * 0.5;
                d = rot(TIME * (3.0 + 6.0 * hash21(cc + 3.3)) + fi) * d;
                d.y *= 1.0 / max(abs(sin(TIME * 4.0 + hash21(cc) * 9.0)), 0.15);   // flipping
                float f = 1.0 - smoothstep(0.0, 0.03, sdBox(d, vec2(0.12, 0.05)));
                vec3 fc = hue(hash21(cc + 5.5));
                col = mix(col, fc * 0.9, f);
                alpha = max(alpha, f);
            }
        }
    }

    // madness: strobe frames on the beat
    if (m > 0.8 && flash > 0.0 && beatEnv > 0.7 && hash21(vec2(floor(TIME * 2.2 * m + 0.5), 9.0)) < (m - 0.8) * 4.0) light += vec3(0.6) * (m - 0.8) * 5.0;

    col += light;
    float la = clamp(max(light.r, max(light.g, light.b)), 0.0, 1.0);
    alpha = max(alpha, la);
    // soft tone map so overlapping bursts don't clip hard
    col = col / (1.0 + max(col - 1.0, 0.0));
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
