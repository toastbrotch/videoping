/*{
  "DESCRIPTION": "Electric lightning that grows like circuit board traces: from its sources it propagates and branches in straight lines and 45 degree turns, white-hot at the tips, with energy pulses running out along the branches, and flashes at every strike over a dark circuit board. On the beat it strikes in time; Overload makes it a techno storm.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "electric", "techno", "pattern"],
  "INPUTS": [
    { "NAME": "overload", "LABEL": "Overload", "TYPE": "float", "DEFAULT": 0.26, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a single slow discharge to a techno storm: more sources, faster growth, more branches, strikes more often, brighter flashes, energy pulses, cycling colors, shake and strobe. Adds to the sliders below." },
    { "NAME": "cellSize", "LABEL": "Grid size", "TYPE": "float", "DEFAULT": 37.0, "MIN": 4.0, "MAX": 60.0,
      "DESCRIPTION": "The grid the traces run on, in pixels at 1080p: 4 = fine and dense, 60 = a few fat traces." },
    { "NAME": "sources", "LABEL": "Sources", "TYPE": "float", "DEFAULT": 2.55, "MIN": 1.0, "MAX": 12.0,
      "DESCRIPTION": "How many points a strike starts from." },
    { "NAME": "origin", "LABEL": "Origin", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["anywhere", "center", "from below", "from above", "edges"],
      "DESCRIPTION": "Where the strikes start: anywhere, in the middle, from the bottom edge, from the top (like real lightning) or from all edges." },
    { "NAME": "growth", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 63.0, "MIN": 1.0, "MAX": 120.0,
      "DESCRIPTION": "How fast the lightning grows, in grid steps per second (at most one step per frame)." },
    { "NAME": "branching", "LABEL": "Branching", "TYPE": "float", "DEFAULT": 0.34, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How often side branches split off: 0 = single traces, 1 = a dense tree." },
    { "NAME": "straightness", "LABEL": "Straightness", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "1 = long straight traces like a circuit board, 0 = zigzagging like wild lightning." },
    { "NAME": "strikeEvery", "LABEL": "Strike every (s)", "TYPE": "float", "DEFAULT": 2.5, "MIN": 0.2, "MAX": 10.0,
      "DESCRIPTION": "Without a beat: seconds from one strike to the next (the old lightning goes, a new one starts)." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): with a beat the strikes come on the beat. Animate it with the bpm; 0 = Strike every." },
    { "NAME": "beatsPerStrike", "LABEL": "Beats per strike", "TYPE": "long", "DEFAULT": 2, "VALUES": [0, 1, 2, 3], "LABELS": ["1", "2", "4", "8"],
      "DESCRIPTION": "With a beat: a new strike every 1, 2, 4 or 8 beats." },
    { "NAME": "flash", "LABEL": "Flash", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How bright the whole lightning flashes at the strike." },
    { "NAME": "pulses", "LABEL": "Energy pulses", "TYPE": "float", "DEFAULT": 0.16, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Bright packets of energy running out along the branches." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["electric blue", "toxic green", "plasma", "gold", "rainbow"],
      "DESCRIPTION": "Electric blue, toxic green, plasma (magenta with cyan tips), gold, or rainbow along the branches." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 2.6, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Light around the traces." },
    { "NAME": "board", "LABEL": "Circuit board", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The board under the lightning (copper traces, pads, chips): 0 = black, 1 = clearly visible." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The board: 1 = opaque, 0 = transparent, so only the lightning glows over the layer below (mix type A)." },
    { "NAME": "thickness", "LABEL": "Thickness", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.3, "MAX": 6.0,
      "DESCRIPTION": "How fat the lightning is: 0.3 = hairlines, 1 = circuit traces, 6 = fat glowing bolts (glow and tips grow with it)." }
  ],
  "PASSES": [
    { "TARGET": "state", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "The lightning is really grown, step by step: a small simulation on the grid (one pixel of the buffer per grid cell) lets every tip grow into a free neighbor cell, straight on or with a 45 degree turn; from younger parts side branches split off at right angles. A cell only lights up if it touches no other branch, so the traces stay apart like on a circuit board. At every strike the old lightning goes and new sources start.",
    "",
    "## From a spark to a storm",
    "",
    "- **Circuit board:** Overload 0, Straightness 1, Branching 0.25, Circuit board 0.8, Colors toxic green.",
    "- **Real lightning:** Origin from above, Straightness 0.2, Branching 0.5, Colors electric blue, Circuit board 0.",
    "- **Techno:** Pulse speed on the bpm, Beats per strike 1, Overload 0.6, Flash 2.",
    "- **Neural net:** Origin center, Sources 1, Branching 0.8, Colors rainbow, Speed 20.",
    "- **Fat bolts:** Thickness 4, Grid size 24, Glow 1.5.",
    "- **Storm:** Overload 1.",
    "- Background 0 with mix type A: only the lightning over the layer below.",
    "- The strike flashes; Overload near the max strobes.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 3 to 4.5 ms at 1080p (two passes: the simulation is one pixel per grid cell; the picture looks at the 3 x 3 cells around each pixel). A fine grid costs a little more."
  ]
}*/

// Pass 0 (state): one texel per grid cell, in the lower left corner of the buffer.
//   r = energy (1 at a source; the channel loses a little per step, a branch starts with half)
//   g = direction from the parent cell + 1 (0..8) / 9; 0 = not lit
//   b = the step it lit up at (mod 256) / 255;  a = depth from the source (mod 256) / 255
// Each step every young tip picks one continuation (straight on, or a 45 degree turn) and maybe a
// side branch at 90 degrees; an unlit cell lights up when a neighbor picked it, and only if no other
// lit cell touches it (besides its parent, the parent's parent and siblings of the same depth).
// Pass 1: every pixel draws the traces of the 3 x 3 cells around it (cell to parent), the board below.

const vec2 DIRS[8] = vec2[8](vec2(1, 0), vec2(1, 1), vec2(0, 1), vec2(-1, 1), vec2(-1, 0), vec2(-1, -1), vec2(0, -1), vec2(1, -1));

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

    // strikes: on the beat or every few seconds; Overload strikes more often
    float bps = beatsPerStrike == 0 ? 1.0 : beatsPerStrike == 1 ? 2.0 : beatsPerStrike == 2 ? 4.0 : 8.0;
    float often = 1.0 + 2.0 * ov * ov;
    float cycT, cycPrev, sinceStrike;
    if (pulseSpeed > 0.0) {
        float per = max(1.0, floor(bps / often + 0.5));
        cycT = TIME * pulseSpeed / per;
        cycPrev = (TIME - TIMEDELTA) * pulseSpeed / per;
        sinceStrike = fract(cycT) * per / pulseSpeed;
    } else {
        float per = strikeEvery / often;
        cycT = TIME / per;
        cycPrev = (TIME - TIMEDELTA) / per;
        sinceStrike = fract(cycT) * per;
    }
    float cyc = floor(cycT);
    bool strike = FRAMEINDEX < 2 || cyc != floor(cycPrev);

    float rate = growth + 80.0 * ov;
    float stepN = floor(TIME * rate);
    bool stepNow = stepN != floor((TIME - TIMEDELTA) * rate);
    float step8 = mod(stepN, 256.0);

    // ---- pass 0: the simulation ----
    if (PASSINDEX == 0) {
        vec2 cell = floor(gl_FragCoord.xy);
        if (cell.x >= gCols || cell.y >= gRows) { gl_FragColor = vec4(0.0); return; }
        if (strike) {
            // new sources
            float nSrc = floor(sources + 8.0 * ov);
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
                    // the first direction: inwards for the edge origins
                    int d = 2 * int(hash21(vec2(fk, cyc + 7.0)) * 4.0);   // along an axis
                    if (origin == 2) d = 2; else if (origin == 3) d = 6;
                    o = vec4(1.0, (float(d) + 1.0) / 9.0, step8 / 255.0, 0.0);
                }
            }
            gl_FragColor = o;
            return;
        }
        vec4 me = cellState(cell);
        if (!stepNow || cellDir(me) >= 0) { gl_FragColor = me; return; }

        float br = clamp(branching + 0.4 * ov, 0.0, 1.0);
        float pStraight = mix(0.45, 0.94, straightness);
        float pBranch = br * 0.4;
        float decay = mix(0.012, 0.004, straightness);            // the main channel's energy per step
        // a tip is young for as many steps as one frame can skip
        float tipAge = ceil(max(rate * TIMEDELTA, 1.0)) + 0.5;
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
            int d = (idx + 4) % 8;                                 // the direction from the neighbor to here
            float age = mod(stepN - floor(sn.b * 255.0 + 0.5), 256.0);
            // the neighbor's own choice this step: one continuation (straight or a 45 degree turn) ...
            float hc = hash21(nc + vec2(stepN * 0.37, 1.1));
            int cont;
            if (pd % 2 == 1) {
                // on a 45 degree bevel: back to an axis soon, like a circuit board trace
                cont = hc < 0.45 ? pd : (hc < 0.725 ? (pd + 1) % 8 : (pd + 7) % 8);
            } else {
                cont = hc < pStraight ? pd : (hc < 0.5 + 0.5 * pStraight ? (pd + 1) % 8 : (pd + 7) % 8);
            }
            bool alive = sn.r > 0.06;
            bool grows = alive && age <= tipAge && d == cont;
            // ... and maybe one side branch at a right angle, from a young part
            int bdir = hash21(nc + vec2(stepN * 0.53, 3.3)) < 0.5 ? (pd + 2) % 8 : (pd + 6) % 8;
            // one chance per cell, right after it lit up
            bool branch = alive && sn.r > 0.15 && age >= 1.0 && age <= tipAge + 1.0 && d == bdir && hash21(nc + 4.4) < pBranch;
            if (grows || branch) {
                cand = idx; candPd = pd; candDepth = sn.a * 255.0;
                // a branch starts with about half the energy, the channel loses a little per step
                candE = grows ? sn.r - decay * (0.6 + 0.8 * hash21(nc + 5.5)) : sn.r * (0.45 + 0.2 * hash21(nc + 6.6));
            }
        }
        if (cand < 0) { gl_FragColor = me; return; }
        // keep the traces apart: no other lit neighbor than the parent, its parent and siblings (same depth)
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

    // ---- pass 1: the picture ----
    float env = exp(-sinceStrike * 5.0) * (flash + 1.2 * ov);
    // shake at the strike when overloaded
    vec2 fc = gl_FragCoord.xy;
    if (ov > 0.5) fc += (vec2(hash21(vec2(cyc, 1.0)), hash21(vec2(cyc, 2.0))) - 0.5) * env * (ov - 0.5) * 30.0 * px;
    vec2 cell = floor(fc / cs);
    vec2 lf = fc / cs - cell;

    // the circuit board
    float bd = board;
    vec3 col = vec3(0.0);
    float alpha = bgAlpha;
    if (bd > 0.0) {
        vec3 pcb = vec3(0.0, 0.045, 0.03);
        float h = hash21(cell + 0.7);
        vec2 q = lf - 0.5;
        float tr = 1e3;
        if (h < 0.3) tr = abs(q.y);                                   // a horizontal copper trace
        else if (h < 0.45) tr = abs(q.x);                             // vertical
        else if (h < 0.5) tr = abs(q.x - q.y) * 0.7071;               // diagonal
        float copper = 1.0 - smoothstep(0.06, 0.06 + 1.5 / cs, tr);
        float pad = hash21(cell + 3.3) < 0.04 ? 1.0 - smoothstep(0.22, 0.22 + 1.5 / cs, abs(length(q) - 0.18)) : 0.0;
        // chips: blocks of 8 x 4 cells
        vec2 blk = floor(cell / vec2(8.0, 4.0));
        vec2 bq = (cell + lf) / vec2(8.0, 4.0) - blk;
        float chip = 0.0, pins = 0.0;
        if (hash21(blk + 9.1) < 0.12) {
            vec2 cq = abs(bq - 0.5);
            chip = step(cq.x, 0.38) * step(cq.y, 0.3);
            pins = step(cq.x, 0.36) * step(0.3, cq.y) * step(cq.y, 0.42) * step(0.5, fract((cell.x + lf.x) * 1.0));
        }
        vec3 cu = vec3(0.32, 0.24, 0.08);
        col = pcb;
        col = mix(col, cu * 0.8, max(copper, pad) * 0.7);
        col = mix(col, vec3(0.6, 0.6, 0.55), pins * 0.6);
        col = mix(col, vec3(0.015), chip);
        col *= bd * (1.0 + 0.6 * env);                                 // the strike lights up the board
    }

    // the lightning: traces of the 3 x 3 cells around
    vec3 base = palette == 0 ? vec3(0.3, 0.55, 1.0) : palette == 1 ? vec3(0.35, 1.0, 0.3)
              : palette == 2 ? vec3(1.0, 0.2, 0.85) : palette == 3 ? vec3(1.0, 0.65, 0.2) : vec3(1.0);
    vec3 tipCol = palette == 2 ? vec3(0.3, 1.0, 1.0) : vec3(1.0, 0.97, 0.9);
    float pulsesE = clamp(pulses + 0.6 * ov, 0.0, 1.0);
    float glowE = glow * (1.0 + 0.5 * ov);
    vec3 light = vec3(0.0);
    vec2 p = fc;
    for (int k = 0; k < 9; k++) {
        vec2 n = cell + vec2(float(k % 3) - 1.0, float(k / 3) - 1.0);
        vec4 sn = cellState(n);
        int d = cellDir(sn);
        if (d < 0) continue;
        vec2 a = (n + 0.5) * cs;
        vec2 b = a - DIRS[d] * cs;
        float dist = segDist(p, a, b);
        float age = mod(step8 - floor(sn.b * 255.0 + 0.5), 256.0);
        float depth = sn.a * 255.0;
        float tip = exp(-age * 0.35);
        float tipAge = ceil(max(rate * TIMEDELTA, 1.0)) + 0.5;
        float wave = pulsesE > 0.0 ? pow(0.5 + 0.5 * sin(depth * 0.45 - TIME * 14.0), 10.0) * pulsesE * 1.5 : 0.0;
        float e = sn.r;
        float bright = (0.2 + env + wave) * (0.25 + 0.95 * e);
        vec3 c = palette == 4 ? hue(depth * 0.015 - TIME * 0.15) : base;
        if (ov > 0.5) c = hue(dot(c, vec3(0.1, 0.3, 0.6)) + TIME * (ov - 0.5) * 0.6 + depth * 0.004 * (ov - 0.5));
        float w = max(1.1 * px, cs * 0.05 * (0.6 + 1.2 * e) * thickness);
        float core = 1.0 - smoothstep(w - 0.8, w + 0.8, dist);
        float halo = glowE * exp(-dist / (cs * 0.32 * min(sqrt(thickness), 1.8))) * 0.45;
        // max, not sum: neighboring segments overlap at their round ends (no bright beads at the joints)
        light = max(light, mix(c, tipCol, 0.55) * core * (bright + tip * 2.5) + c * halo * (bright + tip * 1.5));
        // a bright pad at the growing tip
        if (age < tipAge) {
            float tr = cs * 0.13 * max(1.0, sqrt(thickness));
            float tipDot = 1.0 - smoothstep(tr, tr + 1.0, length(p - a));
            light = max(light, tipCol * tipDot * 2.0 * e);
        }
    }

    col += light;
    float la = clamp(max(light.r, max(light.g, light.b)), 0.0, 1.0);
    alpha = max(alpha, la);
    // overload: strobe at the strike
    if (ov > 0.85 && sinceStrike < 0.06) { col = vec3(1.0) - col * 0.5; alpha = 1.0; }
    col = col / (1.0 + max(col - 1.0, 0.0) * 0.5);
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
