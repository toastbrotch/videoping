/*{
  "DESCRIPTION": "The time tools in one effect: delay, echo, freeze, choppy frame rate, holds and stutters on the beat (forward, backward, ping-pong), and time displacement, where every part of the picture lives at its own moment: slit-scan by rows, columns, rings, brightness, blocks or flowing noise. Glitch tools on top: colors from different moments, bands jumping in time, wobbling and flashing back, echoes that add, invert, zoom or turn rainbow. From a subtle echo to the picture torn apart in time.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "time", "utility"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "delay", "LABEL": "Delay", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Shows the past instead of now: 0 = live, 1 = the oldest remembered moment (see History and Record every)." },
    { "NAME": "echo", "LABEL": "Echo", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Ghosts of the recent past over the picture: 0 = none, 1 = four strong echoes." },
    { "NAME": "echoSpacing", "LABEL": "Echo spacing", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.02, "MAX": 0.33,
      "DESCRIPTION": "How far apart the echoes are, as a share of the remembered time." },
    { "NAME": "displaceMode", "LABEL": "Time displacement", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12], "LABELS": ["off", "top to bottom", "bottom to top", "left to right", "from the middle", "by brightness", "by darkness", "blocks", "flowing noise", "spiral", "interlace", "dissolve", "rays"],
      "DESCRIPTION": "Every part of the picture shows a different moment: rows, columns or rings further down / along / out are older (slit-scan), bright or dark parts are older, random blocks or flowing clouds of time; a turning spiral of time, every other row older (interlace), a pixel noise of moments (dissolve), or rays around the middle." },
    { "NAME": "displace", "LABEL": "Displacement", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How far back in time the displacement reaches: 1 = across all of the remembered time." },
    { "NAME": "patternSize", "LABEL": "Pattern size", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Size of the blocks or noise clouds; for the slit-scan modes, how many times the time gradient repeats (0 = once)." },
    { "NAME": "shuffle", "LABEL": "Shuffle", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How often the blocks get new times, or how fast the noise flows, per second." },
    { "NAME": "frameHold", "LABEL": "Choppy", "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 30.0,
      "DESCRIPTION": "Holds every finished frame this many frames: 1 = smooth, 2 = half the frame rate, 30 = a slideshow." },
    { "NAME": "freeze", "LABEL": "Freeze", "TYPE": "bool", "DEFAULT": false,
      "DESCRIPTION": "Holds the current picture while it is on. Map it to a pad." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the beat hold and the stutter. Animate it with the bpm; 0 = no beat." },
    { "NAME": "beatHold", "LABEL": "Hold on beat", "TYPE": "bool", "DEFAULT": false,
      "DESCRIPTION": "The picture only changes on the beat and holds in between: a slideshow in time with the music." },
    { "NAME": "stutter", "LABEL": "Stutter", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Chance per beat that the last moments repeat as a short loop for the whole beat, like a DJ's beat repeat: 1 = every beat." },
    { "NAME": "stutterLength", "LABEL": "Stutter length", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.03, "MAX": 1.0,
      "DESCRIPTION": "Length of the repeated loop, as a share of the remembered time." },
    { "NAME": "stutterDir", "LABEL": "Stutter direction", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["forward", "backward", "ping-pong", "random"],
      "DESCRIPTION": "How the loop plays: forward, backward (time runs in reverse), back and forth, or a different direction every beat." },
    { "NAME": "history", "LABEL": "History", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2], "LABELS": ["8 frames, sharp", "18 frames", "32 frames, soft"],
      "DESCRIPTION": "How many past frames are remembered, and how sharp: more frames are stored smaller (half, a third or a quarter of the resolution). The live picture is always sharp." },
    { "NAME": "recordEvery", "LABEL": "Record every", "TYPE": "float", "DEFAULT": 2.0, "MIN": 1.0, "MAX": 12.0,
      "DESCRIPTION": "Remembers every n-th frame: 1 = every frame (smooth, short), 12 = a long span in jumps (with 32 frames at 60 fps about 6 seconds)." },
    { "NAME": "amount", "LABEL": "Amount", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Mixes the result with the live picture: 0 = live, 1 = only the time effect." },
    { "NAME": "rgbTime", "LABEL": "Color time split", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Red, green and blue come from different moments: still parts stay normal, moving parts tear into color fringes. 1 = red and blue far in the past." },
    { "NAME": "timeGlitch", "LABEL": "Time glitch", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Bands and blocks of the picture jump to random moments and slip sideways: 0 = none, 1 = most of the picture broken in time." },
    { "NAME": "glitchRate", "LABEL": "Glitch rate", "TYPE": "float", "DEFAULT": 6.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "How often the time glitch re-rolls, per second (on the beat: also at every beat)." },
    { "NAME": "wobble", "LABEL": "Time wobble", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Time swings back and forth like a scrubbed tape: 1 = through all of the remembered time." },
    { "NAME": "wobbleSpeed", "LABEL": "Wobble speed", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Swings per second of the time wobble." },
    { "NAME": "flashbacks", "LABEL": "Flashbacks", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The whole picture flashes to a random old moment for a moment, on the beat (with Pulse speed) or on its own: 1 = very often." },
    { "NAME": "echoBlend", "LABEL": "Echo blend", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["soft", "lighten", "add (burns)", "difference", "rainbow"],
      "DESCRIPTION": "How the echoes mix: soft ghosts, only the brighter parts, added up until they burn out, the difference (outlines in inverted colors) or each echo in its own color." },
    { "NAME": "echoZoom", "LABEL": "Echo zoom", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Older echoes are bigger (positive) or smaller (negative): a tunnel of the past." },
    { "NAME": "chaos", "LABEL": "Chaos", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob for weirdness: adds time glitch, color time split, wobble, flashbacks and zooming echoes (with soft echoes: lighten from 0.6, difference above 0.9). Adds to the sliders above." }
  ],
  "PASSES": [
    { "TARGET": "histA", "PERSISTENT": true },
    { "TARGET": "histB", "PERSISTENT": true },
    { "TARGET": "outBuf", "PERSISTENT": true }
  ],
  "DOC": [
    "Remembers the recent past and plays with it. The past is stored as small tiles in two buffers (History: 8 sharp frames up to 32 soft ones); the live frame always stays at full quality. Record every stretches the remembered time from a fraction of a second to several seconds.",
    "",
    "## From subtle to torn apart",
    "",
    "- **Ghosts:** Echo 0.6, Echo spacing 0.1.",
    "- **Delay a second layer:** Delay 0.5 on a copy of the clip, mix it over the original.",
    "- **Slit-scan:** Time displacement top to bottom, Displacement 1, Record every 1: motion bends and smears down the picture.",
    "- **Melting by light:** Time displacement by brightness, Displacement 0.8.",
    "- **Time blocks:** Time displacement blocks, Pattern size 0.4, Shuffle 4, Displacement 1.",
    "- **Beat repeat:** Pulse speed on the bpm, Stutter 0.5, Stutter length 0.15, Stutter direction random.",
    "- **Slideshow on the beat:** Hold on beat; or Choppy 4 for a choppy look without the beat.",
    "- **Freeze** on a pad holds the finished picture, effects and all.",
    "",
    "## Weird and glitchy",
    "",
    "- **Color time split:** Color time split 0.6 on anything that moves: the motion tears into red, green and blue.",
    "- **Broken stream:** Time glitch 0.5, Glitch rate 8; with Pulse speed on the bpm it also re-rolls on every beat.",
    "- **Tape scrub:** Time wobble 0.5, Wobble speed 1, Record every 1.",
    "- **Time tunnel:** Echo 0.8, Echo blend lighten, Echo zoom 0.6, Echo spacing 0.08.",
    "- **Inverted ghosts:** Echo 0.7, Echo blend difference.",
    "- **Interlaced time:** Time displacement interlace, Displacement 0.6, Pattern size 0.1.",
    "- **Chaos:** one knob for all of it (a MIDI knob).",
    "- Holds, stutter, flashbacks, time glitch and blocks with a fast Shuffle flash.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 3.5 ms at 1080p with the defaults (three passes; the history is written once per frame). Echo, color time split and Chaos read more tiles (about 5 to 6.5 ms); a full slit-scan over the whole history can reach 7 ms (heavy)."
  ]
}*/

// History: two atlas buffers, each g x g tiles of a 1/g scaled frame (g = 2, 3 or 4), so
// N = 2 g^2 frames. Every Record every-th frame the next slot (ring) gets the input, scaled down
// with a small box filter; all other pixels copy themselves (pass targets are written whole).
// Age 0 is the live input at full resolution, age k >= 1 the k-th newest slot; ages in between
// are blended. outBuf keeps the last output: freeze, choppy and the beat hold copy it instead of
// computing a new one.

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
float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

int gGrid;        // tiles per side
int gN;           // slots in all
int gNewest;      // slot of the newest recorded frame

// one remembered frame: slot k (0 .. gN-1) at uv
vec4 slotAt(int k, vec2 uv) {
    int per = gGrid * gGrid;
    int t = k % per;
    vec2 tile = vec2(float(t % gGrid), float(t / gGrid));
    vec2 tpx = RENDERSIZE / float(gGrid);
    vec2 m = 0.5 / tpx;
    vec2 a = (tile + clamp(uv, m, 1.0 - m)) / float(gGrid);
    return k < per ? texture(histA, a) : texture(histB, a);
}

// the picture at an age in frames-ago slots (0 = live), blended between slots
vec4 atAge(vec2 uv, float age) {
    age = clamp(age, 0.0, float(gN));
    float i = floor(age), f = age - i;
    vec4 a, b;
    int k0 = int(i), k1 = k0 + 1;
    a = k0 == 0 ? texture(inputImage, uv) : slotAt((gNewest - k0 + 1 + 4 * gN) % gN, uv);
    b = slotAt((gNewest - k1 + 1 + 4 * gN) % gN, uv);
    return f > 0.001 ? mix(a, b, f) : a;
}

void main() {
    vec2 uv = isf_FragNormCoord;
    gGrid = history == 0 ? 2 : (history == 1 ? 3 : 4);
    int per = gGrid * gGrid;
    gN = 2 * per;
    int every = int(max(recordEvery, 1.0) + 0.5);
    int rec = FRAMEINDEX / every;                    // recordings so far
    bool recNow = FRAMEINDEX % every == 0;
    gNewest = rec % gN;

    // ---- passes 0 / 1: write the newest frame into its tile, keep the rest ----
    if (PASSINDEX < 2) {
        vec2 tpx = RENDERSIZE / float(gGrid);
        vec2 tile = floor(gl_FragCoord.xy / tpx);
        int t = int(tile.x) + int(tile.y) * gGrid;
        int slot = t + PASSINDEX * per;
        bool inGrid = tile.x < float(gGrid) && tile.y < float(gGrid);
        if (inGrid && recNow && slot == gNewest) {
            vec2 local = (gl_FragCoord.xy - tile * tpx) / tpx;   // 0..1 in the tile
            vec2 o = float(gGrid) * 0.25 / RENDERSIZE;            // box filter over the g x g pixels
            gl_FragColor = 0.25 * (texture(inputImage, local + vec2(o.x, o.y)) + texture(inputImage, local + vec2(-o.x, o.y))
                                 + texture(inputImage, local + vec2(o.x, -o.y)) + texture(inputImage, local - o));
        } else {
            gl_FragColor = PASSINDEX == 0 ? IMG_THIS_PIXEL(histA) : IMG_THIS_PIXEL(histB);
        }
        return;
    }

    // ---- pass 2: the output (kept in outBuf for the holds) ----
    vec4 live = IMG_THIS_PIXEL(inputImage);
    if (FRAMEINDEX < 2) { gl_FragColor = live; return; }

    // holds: freeze, choppy frame rate, beat hold -> keep the last output
    float bt = TIME * pulseSpeed;
    bool newBeat = pulseSpeed > 0.0 && floor(bt) != floor((TIME - TIMEDELTA) * pulseSpeed);
    int hold = int(frameHold + 0.5);
    bool keep = freeze || (hold > 1 && FRAMEINDEX % hold != 0) || (beatHold && pulseSpeed > 0.0 && !newBeat);
    if (keep) { gl_FragColor = IMG_THIS_PIXEL(outBuf); return; }

    float N = float(gN);
    float filled = min(float(rec + 1), N);           // slots that hold something yet
    float maxAge = filled;

    // the base age: delay plus displacement
    float age = delay * maxAge;
    if (displaceMode > 0 && displace > 0.0) {
        vec2 a = vec2(RENDERSIZE.x / RENDERSIZE.y, 1.0);
        float rep = 1.0 + floor(patternSize * 8.0);
        float v = 0.0;
        if (displaceMode == 1) v = 1.0 - uv.y;
        else if (displaceMode == 2) v = uv.y;
        else if (displaceMode == 3) v = uv.x;
        else if (displaceMode == 4) v = length((uv - 0.5) * a) * 1.4;
        else if (displaceMode == 5) v = luma(live.rgb);
        else if (displaceMode == 6) v = 1.0 - luma(live.rgb);
        else if (displaceMode == 7) {
            float bs = mix(0.02, 0.35, patternSize);
            vec2 b = floor(uv * a / bs);
            v = hash21(b + floor(TIME * shuffle + hash21(b) * 3.0) * 0.37);
            rep = 1.0;
        } else if (displaceMode == 9) {             // spiral, turning
            vec2 d = (uv - 0.5) * a;
            v = fract(atan(d.y, d.x) / 6.2831853 + length(d) * rep * 1.5 - TIME * shuffle * 0.1);
            rep = 1.0;
        } else if (displaceMode == 10) {            // interlace: every other band of rows older
            float rows = max(1.0, floor(patternSize * 24.0) + 1.0);
            v = mod(floor(gl_FragCoord.y / rows), 2.0);
            rep = 1.0;
        } else if (displaceMode == 11) {            // dissolve: a noise of moments per pixel
            float px = 1.0 + floor(patternSize * 12.0);
            v = hash21(floor(gl_FragCoord.xy / px) + floor(TIME * shuffle) * 0.13);
            rep = 1.0;
        } else if (displaceMode == 12) {            // rays around the middle
            vec2 d = (uv - 0.5) * a;
            v = fract(atan(d.y, d.x) / 6.2831853 * rep * 3.0 + TIME * shuffle * 0.05);
            v = 1.0 - abs(v * 2.0 - 1.0);
            rep = 1.0;
        } else {
            float sc = mix(8.0, 0.8, patternSize);
            v = vnoise(uv * a * sc + vec2(TIME * shuffle * 0.3, -TIME * shuffle * 0.2));
            v = smoothstep(0.2, 0.8, v);
            rep = 1.0;
        }
        if (displaceMode <= 4 && rep > 1.0) v = 1.0 - abs(fract(v * rep * 0.5) * 2.0 - 1.0);   // repeat as triangle waves
        age += v * displace * (maxAge - 1.0);
    }

    // stutter: on some beats the last moments loop for the whole beat
    if (stutter > 0.0 && pulseSpeed > 0.0) {
        float bn = floor(bt);
        if (hash21(vec2(bn, 4.2)) < stutter) {
            float len = max(stutterLength * maxAge, 1.0);
            float inBeat = fract(bt) / pulseSpeed;               // seconds into the beat
            float slotsPerSec = 1.0 / (clamp(TIMEDELTA, 1.0 / 240.0, 0.2) * float(every));
            float ph = mod(inBeat * slotsPerSec, len);
            int dir = stutterDir == 3 ? int(hash21(vec2(bn, 7.7)) * 3.0) : stutterDir;
            float pos;                                           // 0 = oldest of the loop, len = newest
            if (dir == 0) pos = ph;
            else if (dir == 1) pos = len - ph;
            else pos = len - abs(mod(inBeat * slotsPerSec, 2.0 * len) - len);
            // the loop is the len slots before the beat started; ages grow while the beat runs
            float ageAtStart = inBeat * slotsPerSec;
            age += ageAtStart + (len - pos);
        }
    }

    // ---- weird and glitch ----
    float ch = chaos;
    float glE = clamp(timeGlitch + 0.6 * ch, 0.0, 1.0);
    float rgbE = clamp(rgbTime + 0.5 * ch, 0.0, 1.0);
    float wobE = clamp(wobble + 0.35 * ch, 0.0, 1.0);
    float fbE = clamp(flashbacks + 0.3 * ch, 0.0, 1.0);
    float echoE = clamp(echo + 0.5 * ch, 0.0, 1.0);
    int blend = echoBlend == 0 && ch > 0.6 ? (ch > 0.9 ? 3 : 1) : echoBlend;   // Chaos: bright tunnel echoes, at the very top inverted
    float zoomE = echoZoom + (echoZoom >= 0.0 ? 0.6 : -0.6) * ch;
    vec2 su = uv;
    // time glitch: bands (or blocks) of the picture at random moments, slipping sideways
    if (glE > 0.0) {
        float ev = floor(TIME * glitchRate) + (pulseSpeed > 0.0 ? floor(bt) * 13.0 : 0.0);
        bool blocks = hash21(vec2(ev, 9.3)) < 0.35;
        vec2 cellN = blocks ? vec2(mix(4.0, 18.0, hash21(vec2(ev, 2.1))), mix(3.0, 12.0, hash21(vec2(ev, 2.7))))
                            : vec2(1.0, mix(5.0, 70.0, hash21(vec2(ev, 1.3))));
        vec2 c = floor(uv * cellN);
        if (hash21(c + ev * 0.71) < glE * 0.55) {
            age = hash21(c + ev * 0.37 + 3.1) * maxAge;
            su.x = fract(su.x + (hash21(c + ev * 0.53 + 5.7) - 0.5) * 0.12 * glE);
        }
    }
    // time wobble: the age swings back and forth
    if (wobE > 0.0) age += (0.5 - 0.5 * cos(TIME * wobbleSpeed * 6.2831853)) * wobE * (maxAge - 1.0);
    // flashbacks: the whole picture jumps to an old moment for a short time
    if (fbE > 0.0) {
        float per = pulseSpeed > 0.0 ? bt : TIME * 2.0;
        float pn = floor(per);
        if (hash21(vec2(pn, 11.1)) < fbE * 0.6 && fract(per) < 0.35 + 0.4 * fbE)
            age = (0.3 + 0.7 * hash21(vec2(pn, 12.2))) * maxAge;
    }

    // all samples in one loop (one call site keeps the shader small): red, green, blue, then 4 echoes
    vec4 col = vec4(0.0);
    vec3 eacc = vec3(0.0);
    float ews = 1.0;
    for (int i = 0; i < 7; i++) {
        if (i >= 3 && echoE <= 0.0) break;
        if (i != 1 && i < 3 && rgbE <= 0.0) continue;
        float a = age;
        vec2 u = su;
        float k = float(i - 2);
        if (i == 0) a += rgbE * 0.3 * maxAge;                 // red from the past
        else if (i == 2) a += rgbE * 0.6 * maxAge;            // blue from further back
        else if (i >= 3) {
            a += k * echoSpacing * maxAge;
            u = (su - 0.5) / (1.0 + zoomE * 0.18 * k) + 0.5;
        }
        vec4 c = atAge(u, a);
        if (i < 3) {
            if (i == 1) { col.ga = c.ga; if (rgbE <= 0.0) col.rb = c.rb; }
            else if (i == 0) col.r = c.r;
            else col.b = c.b;
            continue;
        }
        float w = echoE * pow(0.7, k);
        vec3 ec = c.rgb;
        if (blend == 4) ec *= hue(k * 0.22 + TIME * 0.1) * 1.4;
        if (blend == 0 || blend == 4) { eacc += ec * w; ews += w; }
        else if (blend == 1) col.rgb = max(col.rgb, ec * min(w * 1.6, 1.0));
        else if (blend == 2) col.rgb += ec * w * 0.8;
        else col.rgb = abs(col.rgb - ec * min(w * 1.6, 1.0));
    }
    if (echoE > 0.0 && (blend == 0 || blend == 4)) {
        vec3 avg = (col.rgb + eacc) / ews;
        col.rgb = mix(avg, max(col.rgb, avg), 0.5);
    }
    if (echoE > 0.0 && blend == 3) col.rgb = 1.0 - exp(-col.rgb * 3.0);   // difference: let the outlines glow
    col = clamp(col, 0.0, 1.0);

    gl_FragColor = mix(live, col, amount);
}
