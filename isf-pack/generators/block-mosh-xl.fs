/*{
  "DESCRIPTION": "The big sibling of block mosh: dirty digital compression on blocks of every size, from tiny ones to blocks as high as the screen, split like a modern codec's quadtree and re-split with the glitches and on the beat. Color fields, shapes or pure block noise run through a broken codec. Datamosh drags the old picture along the new motion, macroblocks decode as stripe patterns and flat garbage, the bitrate starves, bits flip, slices tear in whole blocks, frames stutter and drop, and it pumps on the beat. Purely digital: no grain, no scanlines, no wobble.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "glitch", "digital", "datamosh"],
  "INPUTS": [
    { "NAME": "mess", "LABEL": "Mess", "TYPE": "float", "DEFAULT": 0.09, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a badly compressed stream to total garbage: more mosh, drag, broken blocks, bit errors, tears, stutter, a worse bitrate. Adds to the sliders below." },
    { "NAME": "source", "LABEL": "Picture", "TYPE": "long", "DEFAULT": 2, "VALUES": [0, 1, 2], "LABELS": ["color fields", "shapes", "pure blocks"],
      "DESCRIPTION": "What gets compressed: smooth flowing color fields, bold moving shapes, or nothing but block noise (no shapes at all)." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 2, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["vivid", "acid", "mono", "cold", "hot"],
      "DESCRIPTION": "The colors of the picture: all hues, acid green and magenta, gray, blue and cyan, red to yellow." },
    { "NAME": "minBlock", "LABEL": "Smallest block", "TYPE": "float", "DEFAULT": 16.0, "MIN": 4.0, "MAX": 256.0,
      "DESCRIPTION": "The smallest block in pixels at 1080p: blocks are never split below it." },
    { "NAME": "maxBlock", "LABEL": "Biggest block", "TYPE": "float", "DEFAULT": 320.0, "MIN": 16.0, "MAX": 1080.0,
      "DESCRIPTION": "The biggest block in pixels at 1080p: up to 1080 = a block as high as the screen." },
    { "NAME": "split", "LABEL": "Split", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How often a block is split into four smaller ones: 0 = only the biggest blocks, 1 = only the smallest, in between a mix of all sizes." },
    { "NAME": "resplit", "LABEL": "Re-split", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "How often the block blockLayout changes, per second (with a beat also on every beat): 0 = a fixed blockLayout." },
    { "NAME": "motion", "LABEL": "Motion", "TYPE": "float", "DEFAULT": 1.4, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Speed of everything the picture does (its turn, zoom, drift, its objects and colors): 0 = a still picture. Its motion is what the mosh drags along." },
    { "NAME": "turn", "LABEL": "Turn", "TYPE": "float", "DEFAULT": 1.0, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "How fast the picture turns; negative = the other way, 0 = no turning." },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 0.0, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "Zooms in (positive) or out (negative) without end; after 8 times it jumps back, like a cut." },
    { "NAME": "drift", "LABEL": "Drift", "TYPE": "float", "DEFAULT": 1.0, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "How fast the picture slides sideways (and swings up and down); 0 = stays in place." },
    { "NAME": "mosh", "LABEL": "Datamosh", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Share of blocks that miss their refresh and only get the changes, dragged by the motion: 0 = a clean picture, 1 = everything melts until the next keyframe." },
    { "NAME": "drag", "LABEL": "Drag", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 5.0,
      "DESCRIPTION": "How far the motion vectors push the moshed blocks (and how wrong they get)." },
    { "NAME": "keyframes", "LABEL": "Keyframe every", "TYPE": "float", "DEFAULT": 17.6, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "A clean keyframe every so many seconds (with a beat: beats) that wipes the mosh: 0 = never." },
    { "NAME": "quality", "LABEL": "Quality", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The bitrate: 1 = nearly clean, 0 = starved (few brightness levels, color in big blocks, block edges)." },
    { "NAME": "corrupt", "LABEL": "Broken blocks", "TYPE": "float", "DEFAULT": 0.68, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Macroblocks decoded wrong: stripe patterns of a wrong coefficient, flat color, swapped color planes, copies of other blocks." },
    { "NAME": "bitErrors", "LABEL": "Bit errors", "TYPE": "float", "DEFAULT": 0.78, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Flipped bits: blocks and pixels jump to harsh wrong colors." },
    { "NAME": "tear", "LABEL": "Tear", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Slices shifted sideways by whole blocks, and lines whose last pixel streaks to the edge." },
    { "NAME": "stutter", "LABEL": "Stutter", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Frames hold and drop: the picture freezes for a few frames and jumps on." },
    { "NAME": "rate", "LABEL": "Glitch rate", "TYPE": "float", "DEFAULT": 11.4, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "How often the faults re-roll, per second." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): keyframes, the pump and the stutter follow the beat. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pulse", "LABEL": "Pulsate", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How hard it pumps on the beat: the blocks grow (fewer splits), the quality drops, bursts of broken blocks." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "1 = opaque; towards 0 the dark parts turn transparent, so only the bright garbage stays over the layer below (mix type A)." }
  ],
  "PASSES": [
    { "TARGET": "moshBuf", "PERSISTENT": true },
    { "TARGET": "outBuf", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "Like block mosh, but the blocks come in all sizes: each region starts as one big block and is split into four again and again (Split decides, per block) down to the smallest size, like the coding tree of a modern codec. The blockLayout re-rolls (Re-split) and every fault lives on it, so a broken block can be a tiny speck or half the screen. A codec gone wrong, with its own picture to ruin. The picture moves by a known turn, zoom and drift, so every macroblock gets its true motion vector; a moshed block takes the last frame moved by that vector (times Drag, plus some wrong ones) and adds only the change of the picture since the last frame, so old content melts and slides along the new motion until a keyframe wipes it. Everything happens on the block and pixel grid, nothing is analog.",
    "",
    "## From a bad stream to garbage",
    "",
    "- **Bad stream:** the defaults.",
    "- **Classic mosh:** Datamosh 1, Drag 2, Keyframe every 8, Broken blocks 0.1, Bit errors 0.",
    "- **Starved:** Quality 0, Smallest block 32, Datamosh 0.3.",
    "- **Huge blocks:** Biggest block 1080, Split 0.3, Broken blocks 0.8.",
    "- **Fine dust and giants:** Smallest block 4, Biggest block 512, Split 0.75.",
    "- **Block noise:** Picture pure blocks, Broken blocks 0.6, Glitch rate 12.",
    "- **On the beat:** Pulse speed on the bpm, Keyframe every 4 (beats), Pulsate 1, Stutter 0.4.",
    "- **Zoom tunnel:** Picture color fields, Turn 0, Drift 0, Zoom 1.5, Datamosh 0.9.",
    "- **Still picture, glitching in place:** Motion 0.",
    "- **Garbage:** Mess 1.",
    "- Background below 1 with mix type A: only the bright garbage over the layer below.",
    "- Stutter, bit errors, keyframes and high glitch rates flash.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: the picture is computed twice per pixel (now and one frame ago, for the change), plus three cheap passes."
  ]
}*/

const float TAU = 6.2831853;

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
float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
vec3 rgb2ycc(vec3 c) { float y = luma(c); return vec3(y, (c.b - y) * 0.565, (c.r - y) * 0.713); }
vec3 ycc2rgb(vec3 y) { return vec3(y.x + 1.403 * y.z, y.x - 0.344 * y.y - 0.714 * y.z, y.x + 1.770 * y.y); }

vec3 paint(float h, float v) {
    vec3 c;
    if (palette == 0) c = hue(h);
    else if (palette == 1) c = mix(vec3(0.6, 1.0, 0.05), vec3(1.0, 0.0, 0.75), 0.5 + 0.5 * sin(h * TAU));
    else if (palette == 2) c = vec3(0.5 + 0.5 * sin(h * TAU));
    else if (palette == 3) c = mix(vec3(0.05, 0.15, 0.6), vec3(0.4, 0.95, 1.0), 0.5 + 0.5 * sin(h * TAU));
    else c = mix(vec3(0.8, 0.05, 0.02), vec3(1.0, 0.9, 0.2), 0.5 + 0.5 * sin(h * TAU));
    return c * v;
}

// the picture's motion: w = M(t) (uv - 0.5) + o(t); t is the picture's clock (real time times Motion)
mat2 motM(float t) { return rot(t * 0.12 * turn) * exp(-mod(t * 0.25 * zoom, 2.0794415)); }   // zoom: up to 8 times, then back
vec2 motO(float t) { return vec2(t * 0.05 * drift, 0.2 * sin(t * 0.13 * drift)); }

// the picture at uv and time t (asp = aspect)
vec3 picture(vec2 uv, float t, float asp, float bsUv) {
    vec2 c = (uv - 0.5) * vec2(asp, 1.0);
    vec2 w = motM(t) * c + motO(t);
    vec3 col;
    if (source == 0) {
        float h = vnoise(w * 2.0 + 3.1) * 0.8 + vnoise(w * 5.0 - 1.7) * 0.25 + t * 0.02;
        float v = 0.35 + 0.65 * smoothstep(0.2, 0.8, vnoise(w * 3.0 + 9.0));
        col = paint(h, v);
    } else if (source == 1) {
        col = mix(paint(0.6, 0.35), paint(0.1, 0.6), clamp(w.y * 0.8 + 0.5, 0.0, 1.0));
        // bars in the moving frame
        float bar = step(0.5, fract(w.x * 3.0)) * step(abs(fract(w.y * 0.7) - 0.5), 0.12);
        col = mix(col, paint(0.33, 1.0), bar);
    } else {
        // pure blocks: flat colors and a few patterns, in the moving frame
        vec2 b = floor(w / max(bsUv * 2.0, 0.01));
        float h = hash21(b + floor(t * 0.5) * 0.13);
        col = paint(h, 0.3 + 0.7 * hash21(b + 4.4));
    }
    // objects with their own motion (the mosh drags them wrong); pure blocks has none
    for (int k = 0; k < 4; k++) {
        if (source == 2) break;
        float fk = float(k);
        vec2 op = vec2(0.6 * sin(t * (0.3 + fk * 0.11) + fk * 1.7), 0.35 * cos(t * (0.27 + fk * 0.07) + fk * 2.3));
        float rr = 0.08 + 0.04 * fk;
        float d = source == 1 ? max(abs(c.x - op.x), abs(c.y - op.y)) - rr : length(c - op) - rr;
        if (d < 0.0) col = paint(fk * 0.23 + 0.05, 1.0);
    }
    return col;
}

// the block of a pixel: start with the biggest block, split into four while the hash says so
// (at most down to the smallest); returns its origin and size in pixels
vec3 quadBlock(vec2 fc, float maxB, float minB, float sp, float seed) {
    float s = maxB;
    vec2 o = floor(fc / s) * s;
    for (int l = 0; l < 9; l++) {
        if (s * 0.5 < minB) break;
        if (hash21(o / s + vec2(s * 0.013, seed)) >= sp) break;
        s *= 0.5;
        o = floor(fc / s) * s;
    }
    return vec3(o, s);
}

void main() {
    vec2 R = RENDERSIZE;
    float asp = R.x / R.y;
    float px = R.y / 1080.0;
    vec2 uv = isf_FragNormCoord;
    vec2 fc = gl_FragCoord.xy;
    float m = mess;
    float pt = TIME * motion;                  // the picture's clock: Motion 0 stands still

    // the beat
    float bt = TIME * pulseSpeed;
    float bn = floor(bt);
    float env = pulseSpeed > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;
    float pumpE = pulse * env;
    float ev = floor(TIME * rate) + (pulseSpeed > 0.0 ? bn * 17.0 : 0.0);

    float minB = max(minBlock * px, 2.0);
    float maxB = max(maxBlock * px * (1.0 + 1.0 * pumpE), minB);
    float splitE = clamp(split - 0.5 * pumpE, 0.0, 1.0);
    float blockLayout = floor(TIME * resplit) + (pulseSpeed > 0.0 ? bn * 7.0 : 0.0);
    float moshE = clamp(mosh + 0.35 * m, 0.0, 1.0);
    float dragE = drag * (1.0 + 1.5 * m);
    float qual = clamp(quality - 0.5 * m - 0.6 * pumpE, 0.0, 1.0);
    float corE = clamp(corrupt + 0.5 * m + 0.5 * pumpE, 0.0, 1.0);
    float bitE = clamp(bitErrors + 0.4 * m, 0.0, 1.0);
    float tearE = clamp(tear + 0.5 * m, 0.0, 1.0);
    float stutE = clamp(stutter + 0.5 * m, 0.0, 1.0);

    // keyframes: every few seconds, or every few beats
    bool key = FRAMEINDEX < 2;
    if (keyframes > 0.0) {
        float kt = pulseSpeed > 0.0 ? bt / max(floor(keyframes + 0.5), 1.0) : TIME / keyframes;
        float ktPrev = pulseSpeed > 0.0 ? (TIME - TIMEDELTA) * pulseSpeed / max(floor(keyframes + 0.5), 1.0) : (TIME - TIMEDELTA) / keyframes;
        key = key || floor(kt) != floor(ktPrev);
    }

    vec3 qb = quadBlock(fc, maxB, minB, splitE, blockLayout);
    float bs = qb.z;                               // this pixel's block size
    vec2 blk = qb.xy / bs + vec2(bs * 0.071);      // a block id, unique for every size
    vec2 bq = (fc - qb.xy) / bs;
    float t = TIME;

    // ---- pass 0: the mosh ----
    if (PASSINDEX == 0) {
        float bsUv = minB * 2.0 / R.y;            // the picture's own block grid (pure blocks)
        // quantized picture now (chroma in blocks when the quality is low)
        vec3 now = picture(uv, pt, asp, bsUv);
        vec3 ycc = rgb2ycc(now);
        float cb = mix(bs, 2.0 * px, qual);
        vec2 cuv = (floor(fc / cb) + 0.5) * cb / R;
        ycc.yz = rgb2ycc(picture(cuv, pt, asp, bsUv)).yz;
        float lv = mix(5.0, 64.0, qual * qual);
        ycc.x = floor(ycc.x * lv + 0.5) / lv;
        vec3 fresh = ycc2rgb(ycc);
        if (key) { gl_FragColor = vec4(clamp(fresh, 0.0, 1.0), 1.0); return; }

        float h = hash21(blk + ev * 0.711);
        float h2 = hash21(blk + floor(t * 1.3) * 0.37 + 2.0);
        // a block refreshes now and then; the moshed ones keep the past
        bool moshed = h2 < moshE;
        if (!moshed) { gl_FragColor = vec4(clamp(fresh, 0.0, 1.0), 1.0); return; }

        // the true motion vector of the block (where its content was one frame ago), times Drag
        vec2 bc = (qb.xy + 0.5 * bs) / R;
        float dt = clamp(TIMEDELTA, 1.0 / 240.0, 0.1) * motion;
        vec2 c = (bc - 0.5) * vec2(asp, 1.0);
        vec2 wNow = motM(pt) * c + motO(pt);
        vec2 cPrev = inverse(motM(pt - dt)) * (wNow - motO(pt - dt));
        vec2 mv = (c - cPrev) / vec2(asp, 1.0);
        // some vectors are wrong (only while the picture moves)
        if (hash21(blk + floor(t * 2.0) + 5.0) < 0.2 + 0.4 * m) mv += (vec2(hash21(blk + 6.0), hash21(blk + 7.0)) - 0.5) * bs / R * (1.0 + 2.0 * m) * min(motion, 1.0);
        mv = floor(mv * R * dragE + 0.5) / R;          // whole pixels
        vec4 prev = IMG_NORM_PIXEL(moshBuf, uv - mv);
        // the residual: the change of the picture since the last frame
        vec3 res = now - picture(uv, pt - dt, asp, bsUv);
        vec3 col = prev.rgb + res * (0.6 + 0.4 * qual);

        // broken blocks
        if (h < corE * 0.12) {
            float kind = hash21(blk + ev * 0.37 + 9.0);
            if (kind < 0.3) {                       // a wrong coefficient: a stripe pattern
                vec2 f = floor(vec2(hash21(blk + 3.1), hash21(blk + 4.2)) * 6.0);
                col = vec3(luma(col)) + 0.45 * cos(3.14159 * f.x * bq.x) * cos(3.14159 * f.y * bq.y) * (hash21(blk + 6.1) < 0.5 ? vec3(1.0) : vec3(1.0, -0.6, 0.7));
            } else if (kind < 0.55) {               // only the DC: flat
                col = IMG_NORM_PIXEL(moshBuf, bc).rgb;
            } else if (kind < 0.8) {                // color planes swapped
                vec3 y = rgb2ycc(col);
                y.yz = hash21(blk + 9.9) < 0.5 ? -y.yz - 0.12 : y.zy * 2.2;
                col = ycc2rgb(y);
            } else {                                // a copy of another block
                vec2 o = (floor(vec2(hash21(blk + 7.7), hash21(blk + 8.8)) * 9.0) - 4.0) * bs / R;
                col = IMG_NORM_PIXEL(moshBuf, uv + o).rgb;
            }
        }
        gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
        return;
    }

    // ---- pass 1: the decoded frame (kept for the holds) ----
    if (PASSINDEX == 1) {
        if (FRAMEINDEX < 2) { gl_FragColor = IMG_THIS_PIXEL(moshBuf); return; }
        // stutter: hold the last frame for a few frames now and then (on the beat: from the beat on)
        float hl = 2.0 + floor(hash21(vec2(floor(float(FRAMEINDEX) / 7.0), 3.3)) * 7.0);
        float grp = floor(float(FRAMEINDEX) / hl);
        bool hold = hash21(vec2(grp, hl)) < stutE * 0.5 && mod(float(FRAMEINDEX), hl) != 0.0;
        if (pulseSpeed > 0.0 && stutE > 0.0 && hash21(vec2(bn, 8.1)) < stutE && fract(bt) > 0.25) hold = hold || mod(float(FRAMEINDEX), 4.0) != 0.0;
        if (hold) { gl_FragColor = IMG_THIS_PIXEL(outBuf); return; }

        vec2 q = fc;
        // tear: slices shifted by whole blocks
        float tb = minB * 2.0;
        float sliceH = tb * (1.0 + floor(hash21(vec2(floor(fc.y / (tb * 4.0)), ev + 0.3)) * 4.0));
        float sl = floor(fc.y / sliceH);
        if (hash21(vec2(sl, ev + 1.1)) < tearE * 0.35) q.x += (floor(hash21(vec2(sl, ev + 2.2)) * 9.0) - 4.0) * tb;
        // streaks: a line's last pixel repeats to the edge
        float line = floor(fc.y / max(px, 1.0));
        float lh = hash21(vec2(floor(line / (1.0 + floor(hash21(vec2(ev, 9.1)) * 5.0))), ev + 4.4));
        if (lh < tearE * 0.08) q.x = min(q.x, R.x * fract(lh * 37.0));
        vec2 quv = vec2(fract(q.x / R.x), q.y / R.y);
        vec4 c = IMG_NORM_PIXEL(moshBuf, quv);
        vec3 col = c.rgb;

        // starved bitrate: block edges show
        vec3 qb2 = quadBlock(q, maxB, minB, splitE, blockLayout);
        vec2 b2 = qb2.xy / qb2.z + vec2(qb2.z * 0.071);
        vec2 f2 = (q - qb2.xy) / qb2.z;
        float edge = step(f2.x, 1.0 / qb2.z) + step(f2.y, 1.0 / qb2.z);
        col *= 1.0 - edge * (1.0 - qual) * 0.12;

        // bit errors: a flipped high bit in a channel, per block or per pixel
        float bh = hash21(b2 * 1.37 + ev * 0.53 + 11.0);
        float ph = hash21(floor(fc / max(px * 2.0, 1.0)) + ev * 0.17);
        if (bh < bitE * 0.06 || ph < bitE * bitE * 0.004) {
            float bit = exp2(floor(4.0 + hash21(b2 + ev) * 4.0));
            int ch = int(hash21(b2 + ev + 0.5) * 3.0);
            float v = floor(col[ch] * 255.0 + 0.5);
            v = mod(floor(v / bit), 2.0) > 0.5 ? v - bit : v + bit;
            col[ch] = v / 255.0;
        }
        // the beat: a burst inverts some blocks
        if (pumpE > 0.5 && hash21(b2 + bn * 3.1) < (pumpE - 0.5) * 0.4) col = vec3(1.0) - col;
        gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
        return;
    }

    // ---- pass 2: out ----
    vec4 o = IMG_THIS_PIXEL(outBuf);
    float a = mix(clamp(luma(o.rgb) * 2.5, 0.0, 1.0), 1.0, bgAlpha);
    gl_FragColor = vec4(o.rgb, a);
}
