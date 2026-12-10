/*{
  "DESCRIPTION": "A digital signal falling apart: datamosh (blocks keep the old picture and get dragged by the new motion), broken macroblocks, compression artifacts, bit errors, block-stepped tears and color splits, streaking lines, decoder dropouts and freezes, and a broken head-up display glitching over it. Purely digital faults, from a slightly bad stream to a total breakdown.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "glitch", "digital", "datamosh"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "breakdown", "LABEL": "Breakdown", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Master for all faults: scales how often and how strongly everything below happens. 0 = a clean signal (except datamosh), 1 = total breakdown." },
    { "NAME": "rate", "LABEL": "Glitch rate", "TYPE": "float", "DEFAULT": 4.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "How often the faults re-roll, per second: low = longer, calmer faults; high = nervous flicker. 0 = frozen faults." },
    { "NAME": "blockSize", "LABEL": "Block size", "TYPE": "float", "DEFAULT": 16.0, "MIN": 4.0, "MAX": 128.0,
      "DESCRIPTION": "Size of the macroblocks in pixels at 1080p (codecs use 8 or 16): every fault works on this grid." },
    { "NAME": "mosh", "LABEL": "Datamosh", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Share of the picture that misses its keyframe: those blocks keep the old picture and only get the changes, dragged by the motion. 1 = everything melts until Keyframe." },
    { "NAME": "drag", "LABEL": "Drag", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How far moshed blocks are pushed by the motion in the picture (and by random motion vectors)." },
    { "NAME": "corrupt", "LABEL": "Broken blocks", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Macroblocks decoded wrong: flat color, stripe patterns, swapped colors (green / magenta) or a block copied from elsewhere." },
    { "NAME": "compression", "LABEL": "Compression", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "A starved bitrate: blocky color, fewer brightness levels, visible block edges." },
    { "NAME": "tear", "LABEL": "Tear", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Horizontal slices shifted sideways by whole blocks." },
    { "NAME": "smear", "LABEL": "Streaks", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Lost data at the end of a line: its last good pixel streaks to the right edge." },
    { "NAME": "bitErrors", "LABEL": "Bit errors", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Flipped bits in the color values: blocks and pixels jump to harsh, wrong colors." },
    { "NAME": "rgbSplit", "LABEL": "Color split", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Red, green and blue slip apart in whole block steps, in some slices or everywhere." },
    { "NAME": "signalLoss", "LABEL": "Signal loss", "TYPE": "float", "DEFAULT": 0.05, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The stream drops: frozen frames, the lower part decoded as green or gray, black frames and digital noise." },
    { "NAME": "hud", "LABEL": "HUD", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "A head-up display over the picture (crosshair, pitch ladder, tapes, numbers, frame), glitching with the Breakdown: 0 = none, 1 = bright." },
    { "NAME": "hudColor", "LABEL": "HUD color", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["green", "cyan", "amber", "red", "white"],
      "DESCRIPTION": "The color of the head-up display." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the bursts. Animate it with the bpm; 0 = no beat." },
    { "NAME": "burst", "LABEL": "Beat burst", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How hard the faults spike on every beat: 1 = a full breakdown on the beat, calm in between." },
    { "NAME": "seed", "LABEL": "Random seed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Another set of random faults." },
    { "NAME": "mixAmt", "LABEL": "Mix", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = the clean input, 1 = the broken signal." },
    { "NAME": "keyframe", "LABEL": "Keyframe", "TYPE": "event",
      "DESCRIPTION": "A clean keyframe: wipes the datamosh. Map it to a pad." }
  ],
  "PASSES": [
    { "TARGET": "moshBuf", "PERSISTENT": true },
    { "TARGET": "lastIn", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "Everything that goes wrong with a digital stream, built on the macroblock grid of a video codec:",
    "",
    "- **Datamosh:** blocks that miss their keyframe keep the old picture and only get the changes of the new one, pushed along by the motion, so pictures melt into each other. With Datamosh 1 everything melts until you hit **Keyframe**.",
    "- **Broken blocks, compression, bit errors:** wrong decoding, starved bitrate, flipped bits.",
    "- **Tear, color split, streaks:** slices, channels and line ends slip, always in whole blocks or pixels.",
    "- **Signal loss:** freezes, half frames in decoder green, black frames and noise.",
    "- **HUD:** a fighter-jet style display that breaks with the signal: jumping rows, ghost copies, garbage numbers, missing parts.",
    "",
    "## Tips",
    "",
    "- **Bad stream:** the defaults.",
    "- **Datamosh classic:** Datamosh 1, Drag 2, Breakdown 0.1, then Keyframe on a pad; best with a cut between two clips.",
    "- **Drone feed lost:** HUD 0.8, Signal loss 0.4, Breakdown 0.6.",
    "- **On the beat:** Pulse speed on the bpm, Breakdown 0.1, Beat burst 1: clean between the beats, broken on them.",
    "- **Total breakdown:** Breakdown 1, Glitch rate 15.",
    "- Signal loss, bit errors and high glitch rates flash.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 3 ms at 1080p with the defaults (three passes, a few samples per pixel); the HUD adds about as much again."
  ]
}*/

// Pass 0 (moshBuf): the datamosh. A block either takes the new frame (keyframe) or keeps the
// old one: last output, moved by a motion vector, plus the change of the input since the last
// frame (the residual). The motion vector is a rough optical flow at the block center (brightness
// change over its gradient) plus random vectors. Freeze events keep the whole last frame.
// Pass 1 (lastIn): the input, for the residual and the flow of the next frame.
// Pass 2: the decoder faults on top of the mosh, then the HUD.

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }

vec3 rgb2ycc(vec3 c) { return vec3(luma(c), (c.b - luma(c)) * 0.565, (c.r - luma(c)) * 0.713); }
vec3 ycc2rgb(vec3 y) { return vec3(y.x + 1.403 * y.z, y.x - 0.344 * y.y - 0.714 * y.z, y.x + 1.770 * y.y); }

// the effective values, set in main
float gB, gEv, gT;

// ---- HUD ----

// a 7-segment digit, q in 0..1 x 0..1.6; distance in the same units
float digitSD(vec2 q, int d) {
    int m = d == 0 ? 0x3F : d == 1 ? 0x06 : d == 2 ? 0x5B : d == 3 ? 0x4F : d == 4 ? 0x66
          : d == 5 ? 0x6D : d == 6 ? 0x7D : d == 7 ? 0x07 : d == 8 ? 0x7F : 0x6F;
    float r = 1e3;
    if ((m & 1) != 0)  r = min(r, sdBox(q - vec2(0.5, 1.6), vec2(0.35, 0.07)));
    if ((m & 2) != 0)  r = min(r, sdBox(q - vec2(1.0, 1.2), vec2(0.07, 0.32)));
    if ((m & 4) != 0)  r = min(r, sdBox(q - vec2(1.0, 0.4), vec2(0.07, 0.32)));
    if ((m & 8) != 0)  r = min(r, sdBox(q - vec2(0.5, 0.0), vec2(0.35, 0.07)));
    if ((m & 16) != 0) r = min(r, sdBox(q - vec2(0.0, 0.4), vec2(0.07, 0.32)));
    if ((m & 32) != 0) r = min(r, sdBox(q - vec2(0.0, 1.2), vec2(0.07, 0.32)));
    if ((m & 64) != 0) r = min(r, sdBox(q - vec2(0.5, 0.8), vec2(0.35, 0.07)));
    return r;
}

// the display; p in pixels at 1080p from the center, w2 = half width; returns line coverage
float hudShape(vec2 p, float w2) {
    float t = gT;
    float lw = 1.4;
    float d = 1e3;

    // crosshair: a broken circle and a gapped cross
    float r = length(p);
    d = min(d, abs(r - 42.0) + (abs(p.x) < 14.0 || abs(p.y) < 14.0 ? 1e3 : 0.0));
    vec2 ap = abs(p);
    d = min(d, sdBox(vec2(max(ap.x, ap.y) - 34.0, min(ap.x, ap.y)), vec2(18.0, 0.0)));

    // pitch ladder, turning with the roll
    float roll = 0.25 * sin(t * 0.37) + 0.1 * sin(t * 1.1);
    vec2 lp = rot(roll) * p;
    float pitch = t * 18.0 + 40.0 * sin(t * 0.2);
    float ly = lp.y + pitch;
    float k = floor(ly / 140.0 + 0.5);
    float yy = ly - k * 140.0;
    if (abs(lp.x) < 260.0 && abs(lp.x) > 90.0 && abs(p.y) < 330.0) {
        float dash = k < 0.0 ? step(0.5, fract(lp.x / 24.0)) : 1.0;   // below the horizon: dashed
        d = min(d, abs(yy) + (dash > 0.5 ? 0.0 : 1e3));
        // end ticks
        d = min(d, sdBox(vec2(abs(lp.x) - 90.0, yy + 10.0 * sign(k + 0.5)), vec2(0.0, 10.0)));
    }

    // side tapes with scrolling ticks
    float tx = w2 - 220.0;
    if (abs(p.y) < 280.0) {
        float scroll = p.x < 0.0 ? t * 60.0 + 30.0 * sin(t * 0.7) : -t * 25.0;
        float ty = p.y + scroll;
        float tick = abs(ty - floor(ty / 20.0 + 0.5) * 20.0);
        float big = abs(fract(ty / 100.0 + 0.5) - 0.5) * 100.0 < 10.0 ? 22.0 : 11.0;
        float x0 = abs(p.x) - tx;
        if (x0 > 0.0 && x0 < big) d = min(d, tick);
        d = min(d, abs(x0));
    }
    // heading tape at the top
    if (abs(p.x) < 300.0) {
        float hx = p.x + t * 40.0;
        float tick = abs(hx - floor(hx / 30.0 + 0.5) * 30.0);
        float big = abs(fract(hx / 90.0 + 0.5) - 0.5) * 90.0 < 15.0 ? 20.0 : 10.0;
        float y0 = p.y - 400.0;
        if (y0 > 0.0 && y0 < big) d = min(d, tick);
        d = min(d, abs(y0) + (abs(p.x) < 300.0 ? 0.0 : 1e3));
    }
    d = min(d, sdBox(p - vec2(0.0, 370.0), vec2(0.0, 18.0)));   // heading marker

    // frame corners
    vec2 fc = vec2(w2 - 70.0, 470.0);
    vec2 cq = abs(p) - fc;
    if (cq.x > -60.0 && cq.y > -60.0) d = min(d, min(abs(cq.x) + max(cq.y, 0.0) * 1e3, abs(cq.y) + max(cq.x, 0.0) * 1e3));

    // signal bars, bottom left
    vec2 bp = p - vec2(-w2 + 120.0, -440.0);
    float bi = floor(bp.x / 14.0);
    if (bi >= 0.0 && bi < 6.0) {
        float bh = 8.0 + bi * 7.0;
        bool on = bi < 6.0 - 5.0 * gB * hash21(vec2(bi, gEv));
        float bd = sdBox(vec2(bp.x - bi * 14.0 - 5.0, bp.y - bh), vec2(4.0, bh));
        d = min(d, on ? max(bd, 0.0) : abs(bd));
    }

    // numbers: speed left, altitude right, heading top, time bottom right
    vec2 np = vec2(0.0); float val = 0.0; float nd = 0.0;
    if (abs(p.y) < 30.0 && p.x > -tx + 20.0 && p.x < -tx + 110.0) { np = p - vec2(-tx + 20.0, -12.0); val = 420.0 + 40.0 * sin(t * 0.3); nd = 3.0; }
    else if (abs(p.y) < 30.0 && p.x > tx - 150.0 && p.x < tx - 20.0) { np = p - vec2(tx - 150.0, -12.0); val = 12000.0 + 800.0 * sin(t * 0.13) + t * 3.0; nd = 5.0; }
    else if (abs(p.y - 450.0) < 25.0 && abs(p.x) < 45.0) { np = p - vec2(-40.0, 438.0); val = mod(t * 40.0 / 30.0 * 10.0, 360.0); nd = 3.0; }
    else if (abs(p.y + 440.0) < 25.0 && p.x > w2 - 260.0 && p.x < w2 - 100.0) { np = p - vec2(w2 - 260.0, -452.0); val = mod(floor(t * 25.0), 100000.0); nd = 6.0; }
    if (nd > 0.0) {
        float cw = 26.0;
        float ci = floor(np.x / cw);
        if (ci >= 0.0 && ci < nd && np.y > -2.0 && np.y < 28.0) {
            // garbage digits when broken
            if (hash21(vec2(ci + nd * 7.0, gEv)) < gB * 0.5) val = hash21(vec2(gEv, nd)) * 99999.0;
            int dg = int(mod(floor(val / pow(10.0, nd - 1.0 - ci)), 10.0));
            vec2 dq = vec2(np.x - ci * cw - 4.0, np.y + 0.0) / 15.0;
            d = min(d, digitSD(dq, dg) * 15.0 - 0.6);
        }
    }

    return 1.0 - smoothstep(lw - 0.8, lw + 0.8, d);
}

void main() {
    vec2 uv = isf_FragNormCoord;
    float px = RENDERSIZE.y / 1080.0;
    float bpx = max(blockSize * px, 2.0);
    vec2 blk = floor(gl_FragCoord.xy / bpx);

    // beat bursts
    float env = pulseSpeed > 0.0 ? pow(1.0 - fract(TIME * pulseSpeed), 3.0) : 0.0;
    float B = clamp(breakdown + burst * env * 1.2, 0.0, 1.0);
    gB = B;
    float ev = floor(TIME * rate + seed * 13.7) + (pulseSpeed > 0.0 ? floor(TIME * pulseSpeed) * 17.0 : 0.0);
    gEv = ev;
    gT = TIME;

    // ---- pass 1: remember the input ----
    if (PASSINDEX == 1) { gl_FragColor = IMG_THIS_PIXEL(inputImage); return; }

    // ---- pass 0: datamosh ----
    if (PASSINDEX == 0) {
        vec4 cur = IMG_THIS_PIXEL(inputImage);
        if (FRAMEINDEX < 2 || keyframe) { gl_FragColor = cur; return; }
        // freeze: the whole frame keeps the last one
        float lossE = signalLoss * (0.3 + 1.2 * B);
        if (hash21(vec2(ev, 3.7)) < lossE * 0.25) { gl_FragColor = IMG_THIS_PIXEL(moshBuf); return; }
        float m = clamp(mosh + 0.3 * B * B, 0.0, 1.0);
        vec2 grp = floor(blk / 4.0);
        float slow = floor(TIME * min(rate, 4.0) * 0.25 + seed * 3.1);   // mosh regions change slowly
        bool moshed = hash21(grp + slow * 0.73 + 0.4) < m || m >= 0.999;
        if (!moshed) { gl_FragColor = cur; return; }
        // motion vector: rough flow at the block center
        vec2 c = (blk + 0.5) * bpx / RENDERSIZE;
        vec2 s = vec2(bpx) / RENDERSIZE;
        float lx = luma(IMG_NORM_PIXEL(inputImage, c + vec2(s.x, 0.0)).rgb) - luma(IMG_NORM_PIXEL(inputImage, c - vec2(s.x, 0.0)).rgb);
        float ly = luma(IMG_NORM_PIXEL(inputImage, c + vec2(0.0, s.y)).rgb) - luma(IMG_NORM_PIXEL(inputImage, c - vec2(0.0, s.y)).rgb);
        float lt = luma(IMG_NORM_PIXEL(inputImage, c).rgb) - luma(IMG_NORM_PIXEL(lastIn, c).rgb);
        vec2 gr = vec2(lx, ly) * 0.5;
        vec2 mv = -lt * gr / (dot(gr, gr) + 0.004);
        mv = clamp(mv, -2.0, 2.0) * s * drag;
        // random vectors, per block, re-rolled now and then
        float hr = hash21(blk + floor(TIME * 2.0 + seed) * 0.37);
        if (hr < 0.3 + 0.5 * B) mv += (vec2(hash21(blk + 1.7), hash21(blk + 2.9)) - 0.5) * s * drag * (0.4 + 1.5 * B);
        vec4 prev = IMG_NORM_PIXEL(moshBuf, uv - mv);
        vec4 res = cur - IMG_THIS_PIXEL(lastIn);
        gl_FragColor = clamp(prev + res, 0.0, 1.0);
        return;
    }

    // ---- pass 2: decoder faults ----
    vec2 R = RENDERSIZE;
    vec2 fc = gl_FragCoord.xy;

    // tear: slices shifted by whole blocks
    float tearE = tear * (0.3 + 1.4 * B);
    float sliceH = bpx * (1.0 + floor(hash21(vec2(floor(fc.y / (bpx * 4.0)), ev + 0.3)) * 4.0));
    float slice = floor(fc.y / sliceH);
    if (hash21(vec2(slice, ev + 1.1)) < tearE * 0.4)
        fc.x += (floor(hash21(vec2(slice, ev + 2.2)) * 9.0) - 4.0) * bpx * (1.0 + 3.0 * B);

    // streaks: the line's last good pixel repeats to the edge
    float smE = smear * (0.3 + 1.4 * B);
    float line = floor(fc.y / max(px, 1.0));
    float lh = hash21(vec2(floor(line / (1.0 + floor(hash21(vec2(ev, 9.1)) * 6.0))), ev + 4.4));
    if (lh < smE * 0.15) fc.x = min(fc.x, R.x * fract(lh * 37.0));

    vec2 b2 = floor(fc / bpx);
    float corE = corrupt * (0.3 + 1.4 * B);
    float hb = hash21(b2 + ev * 0.711 + seed);
    int ctype = -1;
    if (hb < corE * 0.1) ctype = int(hash21(b2 + ev * 0.37 + 5.5) * 4.0);

    // a copied block: read from another place
    if (ctype == 3) fc += (floor(vec2(hash21(b2 + 7.7), hash21(b2 + 8.8)) * 9.0) - 4.0) * bpx;

    vec2 q = fc / R;
    q.x = fract(q.x);
    // color split in whole block steps
    float spE = rgbSplit * (0.3 + 1.4 * B);
    vec4 col;
    if (spE > 0.0 && hash21(vec2(floor(fc.y / (bpx * 3.0)), ev + 6.6)) < spE * 0.6 + (spE > 0.8 ? 1.0 : 0.0)) {
        float o = (floor(hash21(vec2(ev, 7.3)) * 3.0) + 1.0) * bpx * spE / R.x;
        col = IMG_NORM_PIXEL(moshBuf, q);
        col.r = IMG_NORM_PIXEL(moshBuf, vec2(fract(q.x + o), q.y)).r;
        col.b = IMG_NORM_PIXEL(moshBuf, vec2(fract(q.x - o), q.y)).b;
    } else {
        col = IMG_NORM_PIXEL(moshBuf, q);
    }

    // compression: blocky color, fewer levels, block edges
    float cmpE = compression * (0.4 + 1.2 * B);
    vec2 bq = fract(fc / bpx);
    if (cmpE > 0.0) {
        vec3 y = rgb2ycc(col.rgb);
        vec3 bc = rgb2ycc(IMG_NORM_PIXEL(moshBuf, vec2(fract((b2.x + 0.5) * bpx / R.x), (b2.y + 0.5) * bpx / R.y)).rgb);
        y.yz = mix(y.yz, bc.yz, clamp(cmpE * 1.5, 0.0, 1.0));
        float lv = mix(64.0, 6.0, clamp(cmpE, 0.0, 1.0));
        y.x = mix(y.x, floor(y.x * lv + 0.5) / lv, clamp(cmpE * 2.0, 0.0, 1.0));
        y.x = mix(y.x, bc.x, cmpE * cmpE * 0.6);
        float edge = step(bq.x, 1.0 / bpx) + step(bq.y, 1.0 / bpx);
        y.x -= edge * cmpE * 0.04;
        col.rgb = ycc2rgb(y);
    }

    // broken blocks
    if (ctype == 0) {                     // flat: only the block's average
        col.rgb = IMG_NORM_PIXEL(moshBuf, vec2(fract((b2.x + 0.5) * bpx / R.x), (b2.y + 0.5) * bpx / R.y)).rgb;
    } else if (ctype == 1) {              // a wrong pattern coefficient: stripes
        vec2 f = floor(vec2(hash21(b2 + 3.1), hash21(b2 + 4.2)) * 4.0);
        col.rgb += 0.35 * cos(3.14159 * f.x * bq.x) * cos(3.14159 * f.y * bq.y) * (hash21(b2 + 6.1) < 0.5 ? vec3(1.0) : vec3(1.0, -0.6, 0.6));
    } else if (ctype == 2) {              // color planes swapped: green / magenta
        vec3 y = rgb2ycc(col.rgb);
        y.yz = hash21(b2 + 9.9) < 0.5 ? -y.yz - 0.15 : y.zy * 2.0;
        col.rgb = ycc2rgb(y);
    }

    // bit errors: a flipped bit in a channel, for a block or a single pixel
    float beE = bitErrors * (0.3 + 1.4 * B);
    float bh2 = hash21(b2 * 1.37 + ev * 0.53 + 11.0);
    float ph = hash21(floor(fc / max(px * 2.0, 1.0)) + ev * 0.17);
    if (bh2 < beE * 0.05 || ph < beE * beE * 0.004) {
        float bit = exp2(floor(4.0 + hash21(b2 + ev) * 4.0));   // one of the high bits
        int ch = int(hash21(b2 + ev + 0.5) * 3.0);
        float v = floor(col[ch] * 255.0 + 0.5);
        v = mod(floor(v / bit), 2.0) > 0.5 ? v - bit : v + bit;
        col[ch] = v / 255.0;
        col.a = max(col.a, 1.0);
    }

    // signal loss: decoder green or gray below a line, black frames, noise
    float lossE = signalLoss * (0.3 + 1.2 * B);
    float lev = hash21(vec2(ev, 21.0));
    if (lev < lossE * 0.5) {
        float kind = hash21(vec2(ev, 22.0));
        float cut = floor(hash21(vec2(ev, 23.0)) * R.y / bpx) * bpx;
        if (kind < 0.45) {
            if (fc.y < cut) col = vec4(kind < 0.25 ? vec3(0.0, 0.53, 0.0) : vec3(0.5), 1.0);
        } else if (kind < 0.7) {
            col = vec4(0.0, 0.0, 0.0, 1.0);
        } else {
            float n = hash21(floor(fc / max(px * 3.0, 1.0)) + fract(TIME * 7.0) * 100.0);
            col = mix(col, vec4(vec3(n), 1.0), 0.5 + 0.5 * step(0.85, kind));
        }
    }
    col = clamp(col, 0.0, 1.0);

    // ---- HUD ----
    if (hud > 0.0) {
        vec2 p = (gl_FragCoord.xy - 0.5 * R) / px;
        float w2 = 0.5 * R.x / px;
        // broken display: row jitter, jumps, waves
        float hrow = floor(p.y / 10.0);
        if (hash21(vec2(hrow, ev + 31.0)) < B * 0.35) p.x += (hash21(vec2(hrow, ev + 32.0)) - 0.5) * 80.0 * B;
        if (hash21(vec2(ev, 33.0)) < B * 0.3) p.y += (hash21(vec2(ev, 34.0)) - 0.5) * 300.0 * B;
        if (hash21(vec2(ev, 35.0)) < B * 0.25) p.x += sin(p.y * 0.06 + TIME * 30.0) * 12.0 * B;
        vec3 hc = hudColor == 0 ? vec3(0.25, 1.0, 0.35) : hudColor == 1 ? vec3(0.2, 0.9, 1.0)
                : hudColor == 2 ? vec3(1.0, 0.7, 0.15) : hudColor == 3 ? vec3(1.0, 0.2, 0.15) : vec3(1.0);
        vec3 hsum = vec3(0.0);
        // the display, and a ghost copy in a shifted color when broken
        for (int i = 0; i < 2; i++) {
            if (i == 1 && B < 0.15) break;
            vec2 gp = i == 0 ? p : p + vec2(10.0 + 30.0 * B, 4.0) * (hash21(vec2(ev, 36.0)) < 0.5 ? 1.0 : -1.0);
            float a = hudShape(gp, w2);
            hsum += a * (i == 0 ? hc : hc.gbr * 0.7 * B);
        }
        // missing blocks of the display
        if (hash21(floor(p / 48.0) + ev * 0.29 + 40.0) < B * 0.4) hsum *= 0.0;
        // flicker
        hsum *= 1.0 - 0.6 * step(hash21(vec2(ev, 37.0)), B * 0.3);
        hsum *= hud * 1.3;
        float ha = clamp(max(hsum.r, max(hsum.g, hsum.b)), 0.0, 1.0);
        col.rgb = col.rgb + hsum;
        col.a = max(col.a, ha);
    }

    vec4 clean = IMG_THIS_PIXEL(inputImage);
    gl_FragColor = clamp(mix(clean, col, mixAmt), 0.0, 1.0);
}
