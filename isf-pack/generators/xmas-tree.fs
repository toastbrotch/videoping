/*{
  "DESCRIPTION": "A cheesy Christmas tree on a snowy night: fairy lights on a garland winding around it, shiny baubles, a golden star, presents and falling snow. The Weird slider gives the tree a wobbly jelly body, googly eyes and a singing mouth; Over the top turns it into a forest of bouncing, flashing, color-cycling trees in a confetti storm.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "seasonal", "christmas", "fun"],
  "INPUTS": [
    { "NAME": "overTheTop", "LABEL": "Over the top", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a cozy tree to a party: more trees, faster blinking, spinning garlands, bouncing on its own beat, a huge star, confetti instead of snow, cycling colors. Adds to the sliders below." },
    { "NAME": "weird", "LABEL": "Weird", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "From a normal tree to a creature: the tree wobbles like jelly, gets googly eyes and a singing mouth, the baubles grow eyes, and at the max the star is an eyeball." },
    { "NAME": "trees", "LABEL": "Trees", "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 30.0,
      "DESCRIPTION": "How many trees: 1 = one big tree, a few = a row, many = a wallpaper of trees." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["classic", "colorful", "silver & blue", "candy", "neon rave"],
      "DESCRIPTION": "Colors of the lights and baubles: classic (warm white lights, red and gold), colorful, silver & blue, candy (pink and mint), neon rave." },
    { "NAME": "lights", "LABEL": "Lights", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How many fairy lights, and how bright: 0 = none." },
    { "NAME": "lightPattern", "LABEL": "Light pattern", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["twinkle", "chase", "flash", "rainbow"],
      "DESCRIPTION": "How the lights blink: twinkle (each on its own), chase (running up the garland), flash (all together), rainbow (cycling colors)." },
    { "NAME": "blink", "LABEL": "Blink speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "Speed of the light pattern: 0 = steady." },
    { "NAME": "baubles", "LABEL": "Baubles", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How many baubles hang on the tree, and how big they are." },
    { "NAME": "snow", "LABEL": "Snow", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Falling snow: 0 = none, 1 = a blizzard." },
    { "NAME": "wind", "LABEL": "Wind", "TYPE": "float", "DEFAULT": 0.3, "MIN": -3.0, "MAX": 3.0,
      "DESCRIPTION": "Blows the snow sideways; negative = from the right." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.2, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "The garland, lights and baubles turn around the tree, as if it stood on a turntable." },
    { "NAME": "shine", "LABEL": "Star shine", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glow and rays of the star on top: 1 = rays across the sky." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): the trees jump and the lights flash. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How hard the trees jump and the lights flash on the beat." },
    { "NAME": "sky", "LABEL": "Night sky", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = pure black, 1 = a deep blue night with twinkling stars." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The sky: 1 = opaque, 0 = transparent, so the trees, snow and lights stand over the layer below (mix type A)." }
  ],
  "DOC": [
    "Cheesy on purpose: a cartoon tree with three tiers, a gold garland winding around it with fairy lights, shiny baubles, a star, presents and a snow mound, under a night sky with falling snow. The garland, lights and baubles sit on a cone, so Spin turns them around the tree.",
    "",
    "## From cozy to over the top",
    "",
    "- **Cozy:** the defaults; Colors classic, Light pattern twinkle.",
    "- **Shop window:** Trees 3, Colors colorful, Light pattern chase, Blink speed 3, Snow 0.8.",
    "- **Wallpaper:** Trees 20, Spin 1, Colors candy.",
    "- **Creature:** Weird 1, Pulse speed on the bpm, Pump 1: the tree sings on the beat.",
    "- **Over the top:** turn the knob up (a MIDI knob); it brings its own beat when Pulse speed is 0.",
    "- Background 0 with mix type A: trees and snow over the layer below.",
    "- Light pattern flash, high Blink speed and Over the top flash.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: every pixel looks at the 9 nearest lights, the 9 nearest baubles and three layers of snow."
  ]
}*/

// One tree per grid cell (Trees). In a tree's own coordinates the ground is y = 0 and the star
// sits at y = 1.08. The tree is three triangles; the garland, lights and baubles live on a cone
// around it: a pixel at x on the front of the cone has the angle asin(x / half width), so things
// placed by angle and height can turn around the tree (Spin) and vanish behind it.

const float PI = 3.14159265;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
vec3 hueRotate(vec3 c, float turns) {
    float a = turns * 6.2831853;
    vec3 k = vec3(0.57735);
    float ca = cos(a);
    return c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
}
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }
// five-pointed star (Inigo Quilez)
float sdStar5(vec2 p, float r, float rf) {
    const vec2 k1 = vec2(0.809016994375, -0.587785252292);
    const vec2 k2 = vec2(-k1.x, k1.y);
    p.x = abs(p.x);
    p -= 2.0 * max(dot(k1, p), 0.0) * k1;
    p -= 2.0 * max(dot(k2, p), 0.0) * k2;
    p.x = abs(p.x);
    p.y -= r;
    vec2 ba = rf * vec2(-k1.y, k1.x) - vec2(0, 1);
    float h = clamp(dot(p, ba) / dot(ba, ba), 0.0, r);
    return length(p - ba * h) * sign(p.y * ba.x - p.x * ba.y);
}

// colors: lights (by index) and baubles
vec3 lightColor(float h) {
    if (palette == 0) return vec3(1.0, 0.82, 0.5);
    if (palette == 1) return h < 0.25 ? vec3(1.0, 0.15, 0.1) : h < 0.5 ? vec3(0.1, 1.0, 0.2) : h < 0.75 ? vec3(0.2, 0.4, 1.0) : vec3(1.0, 0.8, 0.1);
    if (palette == 2) return h < 0.5 ? vec3(0.75, 0.88, 1.0) : vec3(0.3, 0.55, 1.0);
    if (palette == 3) return h < 0.5 ? vec3(1.0, 0.45, 0.75) : vec3(0.45, 1.0, 0.8);
    return h < 0.33 ? vec3(1.0, 0.1, 0.8) : h < 0.66 ? vec3(0.1, 1.0, 1.0) : vec3(0.8, 1.0, 0.1);
}
vec3 baubleColor(float h) {
    if (palette == 0) return h < 0.6 ? vec3(0.8, 0.05, 0.06) : vec3(0.95, 0.7, 0.2);
    if (palette == 1) return hue(h);
    if (palette == 2) return h < 0.5 ? vec3(0.8, 0.82, 0.88) : vec3(0.15, 0.3, 0.85);
    if (palette == 3) return h < 0.5 ? vec3(1.0, 0.55, 0.75) : (h < 0.8 ? vec3(0.55, 0.95, 0.8) : vec3(1.0));
    return h < 0.33 ? vec3(1.0, 0.0, 0.7) : h < 0.66 ? vec3(0.0, 0.9, 1.0) : vec3(0.6, 1.0, 0.0);
}

// the effective values, set in main
float gOtt, gWeird, gLights, gBlink, gBaubles, gSpin, gShine, gEnv, gT;

// the cone around the tree: half width at height y
float coneHW(float y) { return 0.43 * clamp(1.0 - (y - 0.14) / 0.94, 0.0, 1.0); }

// googly eye: white ball, black pupil looking at `look`; returns color, a = coverage
vec4 googly(vec2 p, vec2 c, float r, vec2 look, float aa) {
    vec2 d = p - c;
    float wball = 1.0 - smoothstep(-aa, aa, length(d) - r);
    if (wball <= 0.0) return vec4(0.0);
    float rim = smoothstep(r * 0.82 - aa, r * 0.82 + aa, length(d));
    vec2 pc = look * r * 0.45;
    float pupil = 1.0 - smoothstep(-aa, aa, length(d - pc) - r * 0.45);
    float shine = 1.0 - smoothstep(-aa, aa, length(d - pc - vec2(-0.15, 0.18) * r) - r * 0.12);
    vec3 col = mix(vec3(0.97), vec3(0.05), max(rim * 0.85, pupil));
    col = mix(col, vec3(1.0), shine);
    return vec4(col, wball);
}

// one tree; p in tree coordinates, aa = pixel size there; returns premultiplied color + alpha
vec4 tree(vec2 p, float aa, vec2 id) {
    float t = gT;
    float hid = hash21(id + 0.5);
    vec4 acc = vec4(0.0);

    // weird: jelly wobble
    p.x += sin(p.y * 9.0 - t * 6.0 + hid * 6.0) * 0.045 * gWeird * clamp(p.y, 0.0, 1.0);

    // snow mound
    float mound = length(vec2(p.x / 0.62, (p.y + 0.02) / 0.09)) - 1.0;
    if (mound < 0.0 && p.y < 0.07) {
        float sh = 0.82 + 0.18 * clamp((p.y + 0.02) / 0.09, 0.0, 1.0);
        acc = vec4(vec3(0.82, 0.88, 1.0) * sh, 1.0);
    }

    // trunk
    if (abs(p.x) < 0.055 && p.y > 0.0 && p.y < 0.16) acc = vec4(vec3(0.35, 0.2, 0.1) * (0.8 + 0.4 * step(0.0, -p.x)), 1.0);

    // the three tiers: the highest one containing the pixel wins
    int tier = -1;
    float thw = 0.0;
    for (int i = 0; i < 3; i++) {
        float fi = float(i);
        float yb = 0.14 + fi * 0.26, yt = yb + 0.44, wb = 0.43 - fi * 0.1;
        float hw = wb * (1.0 - (p.y - yb) / (yt - yb));
        float ybx = yb + 0.05 * (p.x / wb) * (p.x / wb);       // the lower edge bends up at the sides
        if (p.y < yt && p.y > ybx && abs(p.x) < hw) { tier = i; thw = hw; }
    }
    float hw = coneHW(p.y);
    float s = clamp(p.x / max(hw, 1e-3), -1.0, 1.0);
    float th = asin(s);
    if (tier >= 0) {
        float fi = float(tier);
        vec3 g = mix(vec3(0.03, 0.26, 0.1), vec3(0.1, 0.5, 0.18), 0.5 - 0.5 * s);
        // needles
        g *= 0.85 + 0.15 * sin((p.x * 1.3 + p.y) * 140.0 + sin(p.x * 60.0) * 2.0);
        // shadow under the tier above
        if (tier < 2) {
            float yb2 = 0.14 + (fi + 1.0) * 0.26 + 0.05 * pow(p.x / (0.33 - fi * 0.1), 2.0);
            g *= 1.0 - 0.45 * smoothstep(yb2 - 0.07, yb2, p.y);
        }
        // weird: the green turns odd
        g = mix(g, vec3(0.8, 0.2, 0.85) * dot(g, vec3(0.9)) * (1.0 + 0.15 * sin(t * 2.0 + p.y * 9.0)), smoothstep(0.7, 1.0, gWeird) * 0.85);
        // edge smoothing
        float edge = clamp((thw - abs(p.x)) / aa, 0.0, 1.0);
        acc = mix(acc, vec4(g, 1.0), edge);

        // garland: a gold spiral on the front of the cone
        float spinA = t * gSpin;
        float gl = fract((th + spinA) / (2.0 * PI) - p.y * 2.2 + hid);
        float gd = abs(gl - 0.5) - 0.5;   // 0 on the garland
        float gw = abs(gd) * 2.0 * PI * hw / max(cos(th), 0.2);
        float tin = 1.0 - smoothstep(0.018 - aa, 0.018 + aa, gw);
        if (tin > 0.0) {
            float sp = hash21(floor(p * 220.0) + floor(t * 6.0));
            vec3 gc = palette == 2 ? vec3(0.85, 0.9, 1.0) : vec3(1.0, 0.78, 0.25);
            acc.rgb = mix(acc.rgb, gc * (0.6 + 0.6 * sp) * (0.6 + 0.4 * cos(th)), tin);
        }
    }

    // presents
    vec2 b1 = p - vec2(-0.27, 0.055);
    vec2 b2 = p - vec2(0.25, 0.045);
    float pb1 = sdBox(b1, vec2(0.075, 0.055)), pb2 = sdBox(b2, vec2(0.06, 0.045));
    if (min(pb1, pb2) < aa) {
        bool first = pb1 < pb2;
        vec2 bq = first ? b1 : b2;
        vec3 pc = baubleColor(fract(hid + (first ? 0.3 : 0.7)));
        vec3 rc = palette == 2 ? vec3(0.9) : vec3(1.0, 0.8, 0.2);
        float rib = step(abs(bq.x), 0.012) + step(abs(bq.y), 0.01);
        vec3 c = mix(pc * (0.8 + 0.3 * step(0.0, -bq.x)), rc, clamp(rib, 0.0, 1.0));
        acc = mix(acc, vec4(c, 1.0), clamp((aa - min(pb1, pb2)) / (2.0 * aa), 0.0, 1.0));
    }

    // baubles: a grid on the cone in angle and height, 9 neighbors
    float spinA = t * gSpin;
    // near the cone only: the light and bauble loops are the cost
    bool nearCone = p.y > 0.1 && p.y < 1.06 && abs(p.x) < coneHW(p.y) + 0.06;
    if (gBaubles > 0.0 && nearCone) {
        float NB = 9.0, MB = 6.0;
        float u = (th + spinA) / (2.0 * PI) * NB;
        float v = (p.y - 0.2) / 0.8 * MB;
        vec2 cb = floor(vec2(u, v));
        float bestZ = -1.0;
        vec4 bc = vec4(0.0);
        for (int k = 0; k < 9; k++) {
            vec2 c = cb + vec2(float(k % 3) - 1.0, float(k / 3) - 1.0);
            if (c.y < 0.0 || c.y >= MB) continue;
            vec2 cid = vec2(mod(c.x, NB), c.y) + id * 13.0;
            float h = hash21(cid + 0.7);
            if (h > gBaubles * 1.2) continue;
            float ang = (c.x + 0.25 + 0.5 * hash21(cid + 1.3)) / NB * 2.0 * PI - spinA;
            float z = cos(ang);
            if (z < 0.15) continue;
            float by = 0.2 + (c.y + 0.3 + 0.4 * hash21(cid + 2.1)) / MB * 0.8;
            float bhw = coneHW(by) * 0.92;
            vec2 bp = vec2(bhw * sin(ang), by - 0.01);
            float r = (0.024 + 0.022 * gBaubles) * (0.8 + 0.4 * hash21(cid + 3.3)) * (0.8 + 0.2 * z);
            // keep the face free
            if (gWeird > 0.25 && length((bp - vec2(0.0, 0.55)) * vec2(1.0, 1.4)) < 0.17) continue;
            vec2 d = p - bp;
            float dd = length(d);
            if (dd < r + aa && z > bestZ) {
                bestZ = z;
                vec3 base = baubleColor(hash21(cid + 4.4));
                float nz = sqrt(max(1.0 - dd * dd / (r * r), 0.0));
                vec3 n = vec3(d / r, nz);
                float dif = 0.35 + 0.65 * max(dot(n, normalize(vec3(-0.5, 0.6, 0.6))), 0.0);
                float spec = pow(max(dot(n, normalize(vec3(-0.35, 0.45, 1.0))), 0.0), 40.0);
                vec3 col = base * dif + vec3(spec);
                // weird: baubles with eyes
                if (gWeird > 0.55 && hash21(cid + 5.5) < (gWeird - 0.55) * 2.5) {
                    vec2 look = normalize(vec2(sin(t * 1.3 + h * 9.0), cos(t * 1.7 + h * 5.0)) + 1e-4);
                    vec4 e = googly(p, bp, r * 0.6, look, aa);
                    col = mix(col, e.rgb, e.a);
                }
                // cap
                if (sdBox(p - bp - vec2(0.0, r * 1.05), vec2(r * 0.3, r * 0.18)) < 0.0) col = vec3(0.9, 0.75, 0.3);
                bc = vec4(col, 1.0 - smoothstep(r - aa, r + aa, dd));
            }
        }
        acc = mix(acc, vec4(bc.rgb, 1.0), bc.a);
    }

    // face (weird): googly eyes and a singing mouth
    if (gWeird > 0.25) {
        float fa = smoothstep(0.25, 0.45, gWeird);
        vec2 look = normalize(vec2(sin(t * 0.8 + hid * 5.0), 0.4 * cos(t * 1.1)) + 1e-4);
        float er = 0.05 + 0.02 * gWeird;
        for (int i = 0; i < 2; i++) {
            vec4 e = googly(p, vec2(i == 0 ? -0.075 : 0.075, 0.6), er * (i == 0 ? 1.0 : 1.15), look, aa);
            acc = mix(acc, vec4(e.rgb, 1.0), e.a * fa);
        }
        float sing = max(0.5 + 0.5 * sin(t * 5.0 + hid * 4.0), gEnv);
        vec2 mp = (p - vec2(0.0, 0.47)) / vec2(0.065, 0.012 + 0.04 * sing);
        float m = length(mp) - 1.0;
        if (m < 0.0) {
            vec3 mc = mp.y < -0.35 && abs(mp.x) < 0.6 ? vec3(0.9, 0.3, 0.35) : vec3(0.25, 0.02, 0.04);
            acc = mix(acc, vec4(mc, 1.0), fa * clamp(-m * 0.02 / aa, 0.0, 1.0));
        }
    }

    // fairy lights: a grid on the cone, 9 neighbors, glowing
    vec3 glow = vec3(0.0);
    if (gLights > 0.0 && nearCone) {
        float NL = 16.0, ML = 10.0;
        float u = (th + spinA) / (2.0 * PI) * NL;
        float v = (p.y - 0.16) / 0.86 * ML;
        vec2 cl = floor(vec2(u, v));
        for (int k = 0; k < 9; k++) {
            vec2 c = cl + vec2(float(k % 3) - 1.0, float(k / 3) - 1.0);
            if (c.y < 0.0 || c.y >= ML) continue;
            vec2 cid = vec2(mod(c.x, NL), c.y) + id * 7.0;
            float h = hash21(cid + 9.1);
            if (h > 0.25 + 0.75 * gLights) continue;
            float ang = (c.x + 0.5 + 0.3 * (hash21(cid + 1.9) - 0.5)) / NL * 2.0 * PI - spinA;
            float z = cos(ang);
            if (z < 0.0) continue;
            float ly = 0.16 + (c.y + 0.5) / ML * 0.86;
            vec2 lp = vec2(coneHW(ly) * 0.97 * sin(ang), ly);
            // blinking
            float idx = c.y * NL + mod(c.x, NL);
            float on;
            vec3 lc = lightColor(hash21(cid + 2.7));
            if (lightPattern == 0) on = 0.25 + 0.75 * smoothstep(0.2, 0.9, 0.5 + 0.5 * sin(t * gBlink * 2.0 + h * 40.0));
            else if (lightPattern == 1) on = 0.2 + 0.8 * step(0.65, fract(idx / 7.0 - t * gBlink * 0.5));
            else if (lightPattern == 2) on = gBlink > 0.0 ? 0.15 + 0.85 * step(0.0, sin(t * gBlink * PI)) : 1.0;
            else { on = 1.0; lc = hue(idx * 0.05 + t * gBlink * 0.2); }
            on = min(on + gEnv, 2.0);
            float dd = length(p - lp);
            float r = 0.011;
            float core = 1.0 - smoothstep(r - aa, r + aa, dd);
            float halo = 0.0004 / (dd * dd + 0.0004) * 0.6;
            glow += lc * (core * 1.5 + halo) * on * (0.5 + 0.5 * z) * (0.4 + 0.8 * gLights);
        }
    }

    // the star
    vec2 sp = p - vec2(0.0, 1.08);
    float sspin = gOtt * t * 2.0;
    sp = rot(sspin) * sp;
    float sd = sdStar5(sp, 0.085, 0.45);
    float shineE = gShine;
    vec3 gold = palette == 2 ? vec3(0.85, 0.92, 1.0) : vec3(1.0, 0.82, 0.25);
    if (gWeird > 0.85) {
        // the eyeball star
        vec4 e = googly(p, vec2(0.0, 1.08), 0.08, normalize(vec2(sin(t * 2.0), cos(t * 1.4)) + 1e-4), aa);
        acc = mix(acc, vec4(e.rgb, 1.0), e.a);
    } else if (sd < aa) {
        float lit = 0.75 + 0.25 * (0.5 - 0.5 * normalize(sp).x);
        acc = mix(acc, vec4(gold * lit * 1.15, 1.0), clamp((aa - sd) / (2.0 * aa), 0.0, 1.0));
    }
    float sdist = length(sp);
    glow += gold * (0.25 + 1.5 * shineE) * 0.004 / (sdist * sdist + 0.003) * (gWeird > 0.85 ? 0.15 : 1.0);
    if (shineE > 0.0) {
        float a = atan(sp.y, sp.x);
        float rays = pow(abs(cos(a * 4.0 + t * 0.5)), 30.0) + 0.6 * pow(abs(cos(a * 7.0 - t * 0.3)), 60.0);
        glow += gold * rays * shineE * 0.08 / (sdist + 0.05) * smoothstep(0.08, 0.12, sdist);
    }

    acc.rgb += glow;
    acc.a = max(acc.a, clamp(max(glow.r, max(glow.g, glow.b)), 0.0, 1.0));
    return acc;
}

void main() {
    float ott = overTheTop;
    gOtt = ott;
    gT = TIME;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * ott;   // over the top brings a beat of its own
    float bt = TIME * pulse;
    float env = pulse > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;
    float pumpE = pump + 1.5 * ott;
    gEnv = env * pumpE;
    gWeird = clamp(weird + 0.4 * ott, 0.0, 1.0);
    gLights = clamp(lights + ott, 0.0, 1.0);
    gBlink = blink + 10.0 * ott;
    gBaubles = clamp(baubles + 0.5 * ott, 0.0, 1.0);
    gSpin = spin + 3.0 * ott * (spin >= 0.0 ? 1.0 : -1.0);
    gShine = clamp(shine + ott, 0.0, 1.0);
    float snowE = clamp(snow + 0.5 * ott, 0.0, 1.0);

    vec2 R = RENDERSIZE;
    vec2 uv = (gl_FragCoord.xy - 0.5 * R) / R.y;     // height 1
    float asp = R.x / R.y;

    // sky
    vec3 col = mix(vec3(0.0), mix(vec3(0.01, 0.03, 0.12), vec3(0.0, 0.0, 0.03), uv.y + 0.5), sky);
    if (sky > 0.0) {
        vec2 sc = floor(gl_FragCoord.xy / (R.y / 90.0));
        float hs = hash21(sc + 0.3);
        if (hs < 0.03) {
            vec2 so = (fract(gl_FragCoord.xy / (R.y / 90.0)) - 0.5);
            float tw = 0.5 + 0.5 * sin(TIME * (1.0 + hs * 60.0) + hs * 300.0);
            col += vec3(0.8, 0.85, 1.0) * sky * tw * (1.0 - smoothstep(0.05, 0.2, length(so)));
        }
    }
    // over the top: disco rays in the sky
    if (ott > 0.3) {
        float a = atan(uv.y - 0.3, uv.x);
        col += hue(floor(a * 3.0 + TIME * 0.7) * 0.13 + TIME * 0.1) * (ott - 0.3) * 0.35 * step(0.5, fract(a * 3.0 / PI * 4.0 + TIME * 0.5)) * (0.5 + 0.5 * env);
    }
    float alpha = bgAlpha;

    // ground in the one-row layouts
    // trees: a grid that fits the count
    float n = floor(trees + 11.0 * ott * ott + 0.5);
    float cols = ceil(sqrt(n * asp * 0.8));
    float rows = ceil(n / cols);
    if (rows == 1.0) cols = n;
    vec2 cell = vec2(asp / cols, 1.0 / rows);
    vec2 g = uv + vec2(0.5 * asp, 0.5);
    vec2 cid = floor(g / cell);
    vec2 lq = g - (cid + vec2(0.5, 0.0)) * cell;            // x from the cell center, y from its bottom
    float scale = min(cell.x * 1.35, cell.y) * (rows == 1.0 ? 0.74 : 0.86);
    float base = rows == 1.0 ? 0.05 : 0.03 * cell.y;
    // cells off the grid (the last row) stay empty
    bool hasTree = cid.y * cols + cid.x < n && cid.x < cols;

    // ground under a single row
    if (rows == 1.0 && g.y < base + 0.015 * sin(g.x * 9.0) + 0.02) {
        float sh = 0.75 + 0.25 * smoothstep(-0.1, 0.06, g.y);
        col = vec3(0.78, 0.85, 1.0) * sh;
        alpha = 1.0;
    }

    if (hasTree) {
        float hid = hash21(cid + 3.1);
        vec2 p = (lq - vec2(0.0, base)) / scale;
        // jumping on the beat, staggered; swaying when over the top
        float jump = gEnv * 0.12 * (0.6 + 0.4 * sin(hid * 6.0));
        p.y -= jump;
        p.y /= 1.0 - 0.1 * gEnv * (1.0 - jump * 4.0);
        p = rot(sin(TIME * 2.0 + hid * 6.0) * 0.12 * ott) * (p - vec2(0.0, 0.1)) + vec2(0.0, 0.1);
        vec4 tr = tree(p, 1.0 / (R.y * scale), cid);
        if (ott > 0.5) tr.rgb = hueRotate(tr.rgb, (ott - 0.5) * 2.0 * (TIME * 0.15 + hid));
        col = mix(col, tr.rgb, clamp(tr.a, 0.0, 1.0));
        // light on top of the background stays additive
        alpha = max(alpha, tr.a);
    }

    // snow (confetti when over the top), three layers
    if (snowE > 0.0) {
        for (int i = 0; i < 3; i++) {
            float fi = float(i);
            float sz = 14.0 + fi * 10.0;                 // flakes per screen height
            vec2 sp = uv * sz;
            sp.y += TIME * (1.6 - fi * 0.35) * (1.0 + 2.0 * ott);
            sp.x -= TIME * wind * (1.2 - fi * 0.3) + sin(sp.y * 0.7 + fi) * 0.3;
            vec2 sc = floor(sp);
            vec2 so = fract(sp) - 0.5;
            float h = hash21(sc + fi * 17.0);
            if (h < snowE * 0.85) {
                vec2 o = vec2(hash21(sc + 1.1 + fi), hash21(sc + 2.2 + fi)) - 0.5;
                vec2 d = so - o * 0.6;
                float r = (0.06 + 0.05 * hash21(sc + 3.3)) * (1.0 - fi * 0.2);
                vec3 fc = vec3(1.0);
                float conf = step(hash21(sc + 4.4), ott * 1.2 - 0.3);
                if (conf > 0.5) {
                    d = rot(TIME * 5.0 + h * 20.0) * d;
                    r = 0.0;
                    fc = hue(hash21(sc + 5.5));
                }
                float f = conf > 0.5 ? 1.0 - smoothstep(0.0, 0.02, sdBox(d, vec2(0.12, 0.05)))
                                     : 1.0 - smoothstep(r * 0.5, r, length(d));
                f *= 0.85 - fi * 0.15;
                col = mix(col, fc, f);
                alpha = max(alpha, f);
            }
        }
    }

    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
