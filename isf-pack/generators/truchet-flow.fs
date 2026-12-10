/*{
  "DESCRIPTION": "Endless glowing lines woven from Truchet tiles: every tile holds two arcs, and together they form loops and winding paths that never end, with light pulses running along them. From thin, calm neon lines to a wild tangle: tiles rewiring on the beat, thick tubes, several layers on top of each other, colors flowing.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "geometric", "graphic", "abstract"],
  "INPUTS": [
    { "NAME": "wild", "LABEL": "Wild", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from calm to wild: faster pulses, rewiring, more layers, flowing colors, jittering widths and a beat of its own. Adds to the sliders below." },
    { "NAME": "style", "LABEL": "Line shape", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["round", "diagonal", "square", "mixed"],
      "DESCRIPTION": "How the lines turn inside a tile: round arcs, diagonal cuts, square corners, or a mix of all three." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["neon", "fire", "ice", "rainbow", "white", "bauhaus"],
      "DESCRIPTION": "The colors: neon (cyan to magenta), fire, ice, rainbow, white, bauhaus (red, yellow, blue)." },
    { "NAME": "tileSize", "LABEL": "Tile size", "TYPE": "float", "DEFAULT": 90.0, "MIN": 8.0, "MAX": 800.0,
      "DESCRIPTION": "Size of a tile in pixels at 1080p: 8 = a fine texture, 800 = a few giant curves." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 0.08, "MIN": 0.005, "MAX": 0.5,
      "DESCRIPTION": "Thickness of the lines, as a share of the tile: 0.01 = hairlines, 0.25 = fat tubes, 0.5 = the tubes merge into a surface." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Light around the lines: 0 = crisp, 3 = a haze of light." },
    { "NAME": "flow", "LABEL": "Flow", "TYPE": "float", "DEFAULT": 0.6, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "Speed of the light pulses along the lines, in tiles per second; negative runs them backward." },
    { "NAME": "pulses", "LABEL": "Pulses", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Light pulses running along the lines: 0 = evenly lit lines, 0.3 = short comets, 1 = long bright trails." },
    { "NAME": "rewire", "LABEL": "Rewire", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How often a tile turns by 90 degrees, which reconnects the paths, per second." },
    { "NAME": "layers", "LABEL": "Layers", "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 3.0,
      "DESCRIPTION": "More grids on top of each other, at other sizes and angles: 1 = one, 3 = a dense weave (fades in between)." },
    { "NAME": "colorFlow", "LABEL": "Color flow", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How much the colors change across the screen and over time: 0 = one color per layer." },
    { "NAME": "drift", "LABEL": "Drift", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "The grid drifts slowly across the screen, in tiles per second." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the pump and the beat rewiring. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Lines flash brighter and thicker on every beat." },
    { "NAME": "beatRewire", "LABEL": "Rewire on beat", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Tiles that turn on the beat: 0.25 = each tile every 4th beat (staggered), 1 = every tile on every beat." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so only the lines glow over the layer below (mix type A)." }
  ],
  "DOC": [
    "Truchet tiles: each square holds two quarter arcs that join the middles of its sides, turned one of two ways at random. Side by side they form closed loops and endless winding paths. The light pulses always run the same way along a path (the direction alternates around the tile corners like a checkerboard), so they flow through the whole pattern without breaking.",
    "",
    "## From calm to wild",
    "",
    "- **Calm neon:** the defaults; Rewire 0 for a still pattern with only the pulses moving.",
    "- **Circuit board:** Line shape square, Colors white, Pulses 0.2, Flow 2, Glow 0.3.",
    "- **Tubes:** Line width 0.25, Glow 0.2, Colors bauhaus, Pulses 0.",
    "- **Weave:** Layers 3, Line width 0.03, Color flow 1.",
    "- **On the beat:** Pulse speed on the bpm, Rewire on beat 0.25, Pump 1.",
    "- **Wild:** turn the Wild knob up (a MIDI knob); it brings its own beat when Pulse speed is 0.",
    "- Background 0 with mix type A: only the lines glow over the layer below.",
    "",
    "## Speed",
    "",
    "Light on a laptop GPU with the defaults; every extra layer adds a grid, so Layers 3 or Wild at the max make it medium."
  ]
}*/

// One Truchet grid per layer (up to 3, one loop, one call site). In a tile the pixel belongs to
// the arc around the nearer of the two corners its orientation uses; the distance to that arc
// gives the line, the angle around the corner the position along it (0 .. 1 across the tile).
// The direction is counterclockwise around even corners, clockwise around odd ones: with that
// the pulses run continuously from tile to tile.

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

vec3 palCol(float t) {
    t = fract(t);
    float c = 0.5 + 0.5 * cos(6.28318 * t);
    if (palette == 0) return mix(vec3(0.1, 0.9, 1.0), vec3(1.0, 0.15, 0.8), c);
    if (palette == 1) return mix(vec3(1.0, 0.12, 0.02), vec3(1.0, 0.75, 0.15), c);
    if (palette == 2) return mix(vec3(0.15, 0.35, 1.0), vec3(0.75, 0.95, 1.0), c);
    if (palette == 3) return clamp(abs(fract(t + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0);
    if (palette == 4) return vec3(1.0);
    float k = floor(t * 3.0);
    return k < 1.0 ? vec3(0.9, 0.15, 0.1) : (k < 2.0 ? vec3(1.0, 0.78, 0.1) : vec3(0.15, 0.35, 0.95));
}

// the effective values (Wild added), set in main
float gW, gRewire, gBc, gBt, gEnv, gLw, gGlow, gFlow, gPulses, gColorFlow;

vec3 truchetLayer(vec2 g, float aa, float ls) {
    vec2 cell = floor(g);
    vec2 q = fract(g);
    vec2 id = cell + ls * 17.31;
    float h = hash21(id);

    // orientation: changes with time and with the beat; a change turns the tile by 90 degrees
    float ph = TIME * gRewire * 0.3 + h * 7.0;
    float s1 = floor(ph);
    float e1 = gRewire > 0.0 ? smoothstep(0.0, min(0.35, gRewire * 0.18), fract(ph)) : 1.0;   // a turn takes about 0.6 s
    float s2 = 0.0, e2 = 1.0;
    if (gBc > 0.0) {
        float K = max(1.0, floor(1.0 / gBc));
        float u = (gBt + floor(hash21(id + 0.9) * K)) / K;
        s2 = floor(u);
        e2 = smoothstep(0.0, 0.35, fract(u) * K);
    }
    float sNew = s1 * 7.13 + s2 * 3.71;
    float sOld = e1 < e2 ? sNew - 7.13 : sNew - 3.71;
    float e = min(e1, e2);
    float o = step(0.5, hash21(id + sNew * 0.713));
    if (e < 1.0 && o != step(0.5, hash21(id + sOld * 0.713)))
        q = rot((1.0 - e) * 1.5708 * (h < 0.5 ? 1.0 : -1.0)) * (q - 0.5) + 0.5;

    vec2 c0 = o < 0.5 ? vec2(0.0) : vec2(1.0, 0.0);
    vec2 c1 = 1.0 - c0;
    vec2 c = dot(q - c0, q - c0) < dot(q - c1, q - c1) ? c0 : c1;
    vec2 v = q - c;
    vec2 av = abs(v);

    int st = style == 3 ? int(hash21(id + 3.3) * 3.0) : style;
    float d = st == 0 ? abs(length(v) - 0.5)
            : st == 1 ? abs(av.x + av.y - 0.5) * 0.7071
            : abs(max(av.x, av.y) - 0.5);

    // position along the path, in the direction of the flow
    vec2 gc = cell + c;
    float a0 = c.x < 0.5 ? (c.y < 0.5 ? 0.0 : -1.5708) : (c.y < 0.5 ? 1.5708 : 3.14159);
    float t = fract((atan(v.y, v.x) - a0) / 1.5708);
    if (mod(gc.x + gc.y, 2.0) > 0.5) t = 1.0 - t;

    float lw = gLw * (1.0 + gW * (hash21(id + 8.1) - 0.5) * 1.2);
    float core = 1.0 - smoothstep(lw - aa, lw + aa, d);
    float x = clamp(d / lw, 0.0, 1.0);
    float shade = 0.55 + 0.45 * sqrt(1.0 - x * x);
    float halo = gGlow * 0.35 * exp(-max(d - lw, 0.0) / (0.04 + lw * 0.5));

    float u = fract(t - TIME * gFlow);
    float bright = 0.45 + 1.6 * gPulses * pow(u, 1.0 + 24.0 * (1.0 - gPulses));
    bright *= 1.0 + 1.5 * gEnv;
    float hot = gPulses > 0.0 ? smoothstep(0.93, 1.0, u) * core * gPulses : 0.0;

    vec3 col = palCol(ls * 0.37 + gColorFlow * (dot(gc, vec2(0.11, 0.07)) + TIME * 0.05));
    return col * (core * shade + halo) * bright + vec3(hot);
}

void main() {
    float w = wild;
    gW = w;
    float px = RENDERSIZE.y / 1080.0;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * w;   // Wild brings a beat of its own
    gBt = TIME * pulse;
    float env = pulse > 0.0 ? pow(1.0 - fract(gBt), 3.0) : 0.0;
    float pumpE = pump + 1.2 * w;
    gEnv = env * pumpE;
    gRewire = rewire + 4.0 * w * w;
    gBc = pulse > 0.0 ? clamp(beatRewire + 0.5 * w, 0.0, 1.0) : 0.0;
    gLw = lineWidth * 0.5 * (1.0 + 0.5 * gEnv);
    gGlow = glow + w;
    gFlow = flow * (1.0 + 3.0 * w) + (flow >= 0.0 ? 1.0 : -1.0) * 2.0 * w;
    gPulses = clamp(pulses + 0.5 * w, 0.0, 1.0);
    gColorFlow = colorFlow + 1.5 * w;
    float nLayers = clamp(layers + 2.0 * w, 1.0, 3.0);
    float driftE = drift + w;

    float tpx = tileSize * px * (1.0 + 0.25 * w * env);
    vec2 base = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / tpx;
    base = rot(TIME * driftE * 0.02) * base + TIME * driftE * vec2(0.3, 0.2);

    vec3 sum = vec3(0.0);
    for (int i = 0; i < 3; i++) {
        float fi = float(i);
        if (fi >= nLayers) break;
        // layer 2: half size, turned 45 degrees; layer 3: double size, turned the other way
        float sc = i == 0 ? 1.0 : (i == 1 ? 0.5 : 2.0);
        vec2 g = (i == 0 ? base : rot(fi == 1.0 ? 0.785 : -0.4) * base) / sc + fi * vec2(3.7, 1.9);
        float amt = clamp(nLayers - fi, 0.0, 1.0) * (i == 0 ? 1.0 : 0.75);
        sum += truchetLayer(g, 1.0 / (tpx * sc), fi) * amt;
    }

    // straight alpha: the lines' light is their coverage over a transparent background
    float alpha = max(bgAlpha, clamp(max(sum.r, max(sum.g, sum.b)), 0.0, 1.0));
    vec3 rgb = sum / max(alpha, 1e-4);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
