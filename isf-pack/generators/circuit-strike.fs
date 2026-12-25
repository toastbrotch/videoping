/*{
  "DESCRIPTION": "Lightning like circuit board traces that strikes all at once: the branching tree is built unseen just before, then appears in one flash and flickers like real lightning, a few return strokes in quick succession, the main channel brightest, the side branches only in the first flash, and the sky lights up with every stroke. On the beat it strikes exactly on it.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "electric", "techno", "pattern"],
  "INPUTS": [
    { "NAME": "overload", "LABEL": "Overload", "TYPE": "float", "DEFAULT": 0.26, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a single strike now and then to a techno storm: more sources, more branches, more and faster strikes, more flicker, cycling colors, shake and strobe. Adds to the sliders below." },
    { "NAME": "cellSize", "LABEL": "Grid size", "TYPE": "float", "DEFAULT": 37.0, "MIN": 4.0, "MAX": 60.0,
      "DESCRIPTION": "The grid the traces run on, in pixels at 1080p: 4 = fine and dense, 60 = a few fat traces." },
    { "NAME": "sources", "LABEL": "Sources", "TYPE": "float", "DEFAULT": 2.55, "MIN": 1.0, "MAX": 12.0,
      "DESCRIPTION": "How many points a strike starts from." },
    { "NAME": "origin", "LABEL": "Origin", "TYPE": "long", "DEFAULT": 3, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["anywhere", "center", "from below", "from above", "edges"],
      "DESCRIPTION": "Where the strikes start: anywhere, in the middle, from the bottom edge, from the top (like real lightning) or from all edges." },
    { "NAME": "branching", "LABEL": "Branching", "TYPE": "float", "DEFAULT": 0.34, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How often side branches split off: 0 = single channels, 1 = a dense tree." },
    { "NAME": "straightness", "LABEL": "Straightness", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "1 = long straight traces like a circuit board, 0 = zigzagging like wild lightning." },
    { "NAME": "reach", "LABEL": "Reach", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How far the channels run before they die out: 0 = short sparks, 1 = across the screen." },
    { "NAME": "strikeEvery", "LABEL": "Strike every (s)", "TYPE": "float", "DEFAULT": 2.5, "MIN": 0.3, "MAX": 10.0,
      "DESCRIPTION": "Without a beat: seconds from one strike to the next." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): with a beat the strikes land on the beat. Animate it with the bpm; 0 = Strike every." },
    { "NAME": "beatsPerStrike", "LABEL": "Beats per strike", "TYPE": "long", "DEFAULT": 2, "VALUES": [0, 1, 2, 3], "LABELS": ["1", "2", "4", "8"],
      "DESCRIPTION": "With a beat: a strike every 1, 2, 4 or 8 beats." },
    { "NAME": "strokes", "LABEL": "Flicker", "TYPE": "float", "DEFAULT": 3.0, "MIN": 1.0, "MAX": 10.0,
      "DESCRIPTION": "How many return strokes a strike has: 1 = a single flash, 3 = the typical flicker of real lightning, 10 = a long stutter." },
    { "NAME": "afterglow", "LABEL": "Afterglow", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How long the channel glows after the last stroke: 0 = gone at once, 1 = it fades slowly." },
    { "NAME": "skyFlash", "LABEL": "Sky flash", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "How much the whole sky lights up with every stroke." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["electric blue", "toxic green", "plasma", "gold", "rainbow"],
      "DESCRIPTION": "Electric blue, toxic green, plasma (magenta), gold, or rainbow along the branches." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 2.6, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Light around the channels." },
    { "NAME": "thickness", "LABEL": "Thickness", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.3, "MAX": 6.0,
      "DESCRIPTION": "How fat the lightning is: 0.3 = hairlines, 1 = circuit traces, 6 = fat bolts." },
    { "NAME": "board", "LABEL": "Circuit board", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "A circuit board under the lightning (copper traces, pads, chips), lit up by the strikes: 0 = black night." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The background: 1 = opaque, 0 = transparent, so only the lightning (and its sky flash as glow) stays over the layer below (mix type A)." }
  ],
  "PASSES": [
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    { "TARGET": "state", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "The sibling of circuit lightning: the same circuit-board lightning, but you never see it grow. Each strike's tree is grown unseen in a fifth of a second before the strike (eight simulation steps per frame), then it appears all at once and flickers like real lightning: a few return strokes in quick succession, the first lights every branch, the later ones mostly the main channel, then an afterglow. With a beat the growing starts a little early, so the flash lands exactly on the beat.",
    "",
    "## From a storm to a rave",
    "",
    "- **Thunderstorm:** the defaults; Straightness 0.2 and Circuit board 0 for natural lightning.",
    "- **Circuit strike:** Origin anywhere, Straightness 1, Circuit board 0.7, Colors toxic green.",
    "- **On the beat:** Pulse speed on the bpm, Beats per strike 1, Flicker 2, Afterglow 0.",
    "- **Stutter:** Flicker 10, Afterglow 0.6.",
    "- **Fat bolts:** Thickness 4, Grid size 50.",
    "- **Overload:** turn the knob up (a MIDI knob).",
    "- Background 0 with mix type A: only the lightning over the layer below.",
    "- It flashes by nature: the strikes and the sky flash are bright and sudden.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU (eight small simulation passes of one pixel per grid cell, then the picture looks at the 3 x 3 cells around each pixel)."
  ]
}*/

// The state buffer holds one texel per grid cell (lower left corner):
//   r = energy (1 at a source; the channel loses some per step, a branch starts with about half)
//   g = direction from the parent cell + 1 (0..8) / 9; 0 = not lit
//   b = the step it lit up at (mod 256) / 255;  a = depth from the source (mod 256) / 255
// Passes 0..7 are simulation steps (8 per frame): while a strike is being built (BUILD seconds before
// it shows) every young tip picks one continuation (straight on or a 45 degree turn) and maybe a
// right-angle branch; a cell lights up when a neighbor picked it and no other lit cell touches it.
// Pass 8 draws: hidden while building, then the flicker of the return strokes.

const vec2 DIRS[8] = vec2[8](vec2(1, 0), vec2(1, 1), vec2(0, 1), vec2(-1, 1), vec2(-1, 0), vec2(-1, -1), vec2(0, -1), vec2(1, -1));
const float BUILD = 0.2;
const int SIMPASSES = 8;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-6), 0.0, 1.0);
    return length(pa - ba * h);
}

float gCols, gRows;
vec4 cellState(vec2 c) {
    if (c.x < 0.0 || c.y < 0.0 || c.x >= gCols || c.y >= gRows) return vec4(0.0);
    return IMG_NORM_PIXEL(state, (c + 0.5) / RENDERSIZE);
}
int cellDir(vec4 s) { return int(floor(s.g * 9.0 + 0.5)) - 1; }      // -1 = not lit

void main() {
    float ov = overload;
    float px = RENDERSIZE.y / 1080.0;
    float cs = max(cellSize * px, 2.0);
    gCols = ceil(RENDERSIZE.x / cs);
    gRows = ceil(RENDERSIZE.y / cs);

    // strikes: on the beat, or every few seconds (a little random); the cycle starts BUILD early
    float bps = beatsPerStrike == 0 ? 1.0 : beatsPerStrike == 1 ? 2.0 : beatsPerStrike == 2 ? 4.0 : 8.0;
    float often = 1.0 + 2.0 * ov * ov;
    float cycT, cycPrev, since;
    if (pulseSpeed > 0.0) {
        float per = max(1.0, floor(bps / often + 0.5));
        cycT = (TIME + BUILD) * pulseSpeed / per;
        cycPrev = (TIME - TIMEDELTA + BUILD) * pulseSpeed / per;
        since = fract(cycT) * per / pulseSpeed - BUILD;
    } else {
        float per = max(strikeEvery / often, BUILD + 0.1);
        cycT = (TIME + BUILD) / per;
        cycPrev = (TIME - TIMEDELTA + BUILD) / per;
        since = fract(cycT) * per - BUILD;
    }
    float cyc = floor(cycT);
    bool strike = FRAMEINDEX < 2 || cyc != floor(cycPrev);

    // ---- passes 0..7: build the tree ----
    if (PASSINDEX < SIMPASSES) {
        vec2 cell = floor(gl_FragCoord.xy);
        if (cell.x >= gCols || cell.y >= gRows) { gl_FragColor = vec4(0.0); return; }
        float stepN = float(FRAMEINDEX) * float(SIMPASSES) + float(PASSINDEX);
        float step8 = mod(stepN, 256.0);
        if (strike && PASSINDEX == 0) {
            float nSrc = floor(sources + 6.0 * ov);
            vec4 o = vec4(0.0);
            for (int k = 0; k < 20; k++) {
                float fk = float(k);
                if (fk >= nSrc) break;
                vec2 h = vec2(hash21(vec2(cyc, fk * 3.1)), hash21(vec2(fk * 1.7, cyc + 0.5)));
                vec2 sp;
                if (origin == 1) sp = floor(vec2(gCols, gRows) * (0.5 + (h - 0.5) * 0.12));
                else if (origin == 2) sp = vec2(floor(h.x * gCols), 0.0);
                else if (origin == 3) sp = vec2(floor(h.x * gCols), gRows - 1.0);
                else if (origin == 4) {
                    float e = floor(h.y * 4.0);
                    sp = e < 1.0 ? vec2(floor(h.x * gCols), 0.0) : e < 2.0 ? vec2(floor(h.x * gCols), gRows - 1.0)
                       : e < 3.0 ? vec2(0.0, floor(h.x * gRows)) : vec2(gCols - 1.0, floor(h.x * gRows));
                } else sp = floor(h * vec2(gCols, gRows));
                if (cell == sp) {
                    int d = 2 * int(hash21(vec2(fk, cyc + 7.0)) * 4.0);
                    if (origin == 2) d = 2; else if (origin == 3) d = 6;
                    o = vec4(1.0, (float(d) + 1.0) / 9.0, step8 / 255.0, 0.0);
                }
            }
            gl_FragColor = o;
            return;
        }
        vec4 me = cellState(cell);
        // grow only while building: the tree stands still once it is seen
        // (the first frames after loading build too: the first cycle starts without a build phase)
        bool building = since < 0.0 || FRAMEINDEX < 12;
        if (!building || cellDir(me) >= 0) { gl_FragColor = me; return; }

        float br = clamp(branching + 0.4 * ov, 0.0, 1.0);
        float pStraight = mix(0.45, 0.94, straightness);
        float pBranch = br * 0.4;
        float decay = mix(0.03, 0.004, reach) * mix(1.4, 1.0, straightness);
        bool litN[8];
        float depthN[8];
        int cand = -1, candPd = 0;
        float candDepth = 0.0, candE = 0.0;
        int start = int(hash21(cell + stepN * 0.13) * 8.0);
        for (int k = 0; k < 8; k++) {
            int idx = (k + start) % 8;
            vec2 nc = cell + DIRS[idx];
            vec4 sn = cellState(nc);
            int pd = cellDir(sn);
            litN[idx] = pd >= 0;
            depthN[idx] = sn.a * 255.0;
            if (pd < 0 || cand >= 0) continue;
            int d = (idx + 4) % 8;
            float age = mod(stepN - floor(sn.b * 255.0 + 0.5), 256.0);
            float hc = hash21(nc + vec2(stepN * 0.37, 1.1) + cyc);
            int cont;
            if (pd % 2 == 1) cont = hc < 0.45 ? pd : (hc < 0.725 ? (pd + 1) % 8 : (pd + 7) % 8);
            else cont = hc < pStraight ? pd : (hc < 0.5 + 0.5 * pStraight ? (pd + 1) % 8 : (pd + 7) % 8);
            bool alive = sn.r > 0.06;
            bool grows = alive && age <= 1.5 && d == cont;
            int bdir = hash21(nc + vec2(stepN * 0.53, 3.3) + cyc) < 0.5 ? (pd + 2) % 8 : (pd + 6) % 8;
            bool branch = alive && sn.r > 0.15 && age >= 1.0 && age <= 2.5 && d == bdir && hash21(nc + 4.4 + cyc) < pBranch;
            if (grows || branch) {
                cand = idx; candPd = pd; candDepth = sn.a * 255.0;
                candE = grows ? sn.r - decay * (0.6 + 0.8 * hash21(nc + 5.5)) : sn.r * (0.45 + 0.2 * hash21(nc + 6.6));
            }
        }
        if (cand < 0) { gl_FragColor = me; return; }
        vec2 gp = DIRS[cand] - DIRS[candPd];
        int crowd = 0;
        for (int k = 0; k < 8; k++) {
            if (!litN[k] || k == cand) continue;
            if (DIRS[k] == gp) continue;
            if (abs(depthN[k] - (candDepth + 1.0)) <= 2.0) continue;
            crowd++;
        }
        if (crowd > 0) { gl_FragColor = me; return; }
        gl_FragColor = vec4(max(candE, 0.0), (float((cand + 4) % 8) + 1.0) / 9.0, step8 / 255.0, mod(candDepth + 1.0, 256.0) / 255.0);
        return;
    }

    // ---- the picture ----
    // the flicker: return strokes at short random gaps; the first lights everything, the later ones
    // mostly the main channel; then the afterglow
    float nStr = floor(strokes + 4.0 * ov);
    float envAll = 0.0, envMain = 0.0, tLast = 0.0;
    if (since >= 0.0) {
        float t = 0.0;
        for (int k = 0; k < 14; k++) {
            float fk = float(k);
            if (fk >= nStr) break;
            if (k > 0) t += mix(0.035, 0.13, hash21(vec2(cyc, fk * 1.3))) / (1.0 + ov);
            if (since < t) break;
            tLast = t;
            float I = k == 0 ? 1.0 : 0.55 + 0.45 * hash21(vec2(cyc, fk * 2.7));
            float e = I * exp(-(since - t) * 28.0);
            envMain += e;
            envAll += e * (k == 0 ? 1.0 : 0.22);
        }
        // a little flicker inside the strokes
        float fl = 0.75 + 0.25 * hash21(vec2(floor(TIME * 70.0), cyc));
        envMain *= fl; envAll *= fl;
        float tail = exp(-(since - tLast) * mix(14.0, 1.6, afterglow));
        envMain += 0.35 * tail * step(0.001, afterglow + 0.001);
        envAll += 0.12 * tail;
    }
    float flashNow = min(envMain, 2.0);

    // shake at the strike when overloaded
    vec2 fc = gl_FragCoord.xy;
    if (ov > 0.5) fc += (vec2(hash21(vec2(cyc, 1.0)), hash21(vec2(cyc, 2.0))) - 0.5) * flashNow * (ov - 0.5) * 24.0 * px;
    vec2 cell = floor(fc / cs);
    vec2 lf = fc / cs - cell;

    vec3 base = palette == 0 ? vec3(0.35, 0.55, 1.0) : palette == 1 ? vec3(0.35, 1.0, 0.3)
              : palette == 2 ? vec3(1.0, 0.2, 0.85) : palette == 3 ? vec3(1.0, 0.65, 0.2) : vec3(1.0);
    vec3 skyCol = palette == 4 ? vec3(0.6, 0.6, 0.9) : base;

    // background: night, the sky flash, the board
    vec3 col = vec3(0.0);
    float alpha = bgAlpha;
    float skyE = skyFlash * flashNow;
    col += skyCol * skyE * (0.05 + 0.08 * (fc.y / RENDERSIZE.y));
    if (board > 0.0) {
        vec3 pcb = vec3(0.0, 0.045, 0.03);
        float h = hash21(cell + 0.7);
        vec2 q = lf - 0.5;
        float tr = 1e3;
        if (h < 0.3) tr = abs(q.y);
        else if (h < 0.45) tr = abs(q.x);
        else if (h < 0.5) tr = abs(q.x - q.y) * 0.7071;
        float copper = 1.0 - smoothstep(0.06, 0.06 + 1.5 / cs, tr);
        float pad = hash21(cell + 3.3) < 0.04 ? 1.0 - smoothstep(0.22, 0.22 + 1.5 / cs, abs(length(q) - 0.18)) : 0.0;
        vec2 blk = floor(cell / vec2(8.0, 4.0));
        vec2 bq = (cell + lf) / vec2(8.0, 4.0) - blk;
        float chip = 0.0, pins = 0.0;
        if (hash21(blk + 9.1) < 0.12) {
            vec2 cq = abs(bq - 0.5);
            chip = step(cq.x, 0.38) * step(cq.y, 0.3);
            pins = step(cq.x, 0.36) * step(0.3, cq.y) * step(cq.y, 0.42) * step(0.5, fract(cell.x + lf.x));
        }
        vec3 b = mix(pcb, vec3(0.32, 0.24, 0.08) * 0.8, max(copper, pad) * 0.7);
        b = mix(b, vec3(0.6, 0.6, 0.55), pins * 0.6);
        b = mix(b, vec3(0.015), chip);
        col += b * board * (0.6 + 1.5 * flashNow);
    }
    // the sky flash lights the background up: it counts as light over a transparent background
    float bgLight = clamp(max(col.r, max(col.g, col.b)), 0.0, 1.0);

    vec3 light = vec3(0.0);
    if (since >= 0.0 && envMain > 0.003) {
        float glowE = glow * (1.0 + 0.5 * ov);
        vec2 p = fc;
        for (int k = 0; k < 9; k++) {
            vec2 n = cell + vec2(float(k % 3) - 1.0, float(k / 3) - 1.0);
            vec4 sn = cellState(n);
            int d = cellDir(sn);
            if (d < 0) continue;
            vec2 a = (n + 0.5) * cs;
            vec2 b = a - DIRS[d] * cs;
            float dist = segDist(p, a, b);
            float e = sn.r;
            float depth = sn.a * 255.0;
            // the main channel (high energy) flickers with every stroke, the branches mostly with the first
            float m = smoothstep(0.35, 0.8, e);
            float bright = mix(envAll, envMain, m) * (0.25 + 1.0 * e);
            vec3 c = palette == 4 ? hue(depth * 0.015 + cyc * 0.17) : base;
            if (ov > 0.5) c = hue(dot(c, vec3(0.1, 0.3, 0.6)) + cyc * 0.23 * (ov - 0.5) * 2.0 + depth * 0.004 * (ov - 0.5));
            float w = max(1.1 * px, cs * 0.05 * (0.6 + 1.2 * e) * thickness);
            float core = 1.0 - smoothstep(w - 0.8, w + 0.8, dist);
            float halo = glowE * exp(-dist / (cs * 0.32 * min(sqrt(thickness), 1.8))) * 0.45;
            // max, not sum: neighboring segments overlap at their round ends
            light = max(light, mix(c, vec3(1.0, 0.98, 0.95), 0.6) * core * bright * 1.6 + c * halo * bright);
        }
    }

    col += light;
    float la = clamp(max(light.r, max(light.g, light.b)), 0.0, 1.0);
    alpha = max(alpha, max(la, bgLight));
    // overload: strobe at the first stroke
    if (ov > 0.85 && since >= 0.0 && since < 0.04) { col = vec3(1.0) - col * 0.5; alpha = 1.0; }
    col = col / (1.0 + max(col - 1.0, 0.0) * 0.5);
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
