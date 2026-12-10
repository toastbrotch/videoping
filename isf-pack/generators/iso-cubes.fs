/*{
  "DESCRIPTION": "Isometric cubes in flat graphic colors: the classic cube tiling as a real 3D field of stacked columns that rise and fall in waves, ripples, random pops or endless stairs. From a calm, slowly breathing pattern to bonkers: chaos, cubes turning inside out, holes, flickering colors, one knob for all.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "geometric", "3d", "graphic"],
  "INPUTS": [
    { "NAME": "bonkers", "LABEL": "Bonkers", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from calm to bonkers: faster, higher, more chaos, cubes flipping inside out, holes, flickering colors. Adds to the sliders below." },
    { "NAME": "motion", "LABEL": "Motion", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["breathe", "waves", "ripples", "pop", "stairs"],
      "DESCRIPTION": "How the columns move: breathe (one slow swell), waves (crossing waves), ripples (rings from the middle), pop (each column jumps on its own), stairs (endless staircases)." },
    { "NAME": "height", "LABEL": "Height", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "How far the columns rise and fall, in cubes: 0 = the flat cube pattern, 12 = towers and pits." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Speed of the motion: 0 = frozen." },
    { "NAME": "waveSize", "LABEL": "Wave size", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.02, "MAX": 3.0,
      "DESCRIPTION": "How close the waves are: small = long, gentle swells over many cubes, large = every cube on its own." },
    { "NAME": "snap", "LABEL": "Whole cubes", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = the columns slide smoothly, 1 = they move in whole cube steps (crisp stairs, no half cubes)." },
    { "NAME": "cubeSize", "LABEL": "Cube size", "TYPE": "float", "DEFAULT": 70.0, "MIN": 6.0, "MAX": 600.0,
      "DESCRIPTION": "Size of a cube edge in pixels at 1080p: 6 = a fine texture, 600 = a few giant cubes." },
    { "NAME": "gap", "LABEL": "Gap", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 0.9,
      "DESCRIPTION": "Space between the columns: 0 = a closed surface, more = separate pillars with deep shafts between them." },
    { "NAME": "chaos", "LABEL": "Chaos", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "Random columns jump up and down on top of the motion, in cubes." },
    { "NAME": "flip", "LABEL": "Flip", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cubes that turn inside out: their light comes from below, so they read as hollow corners (the Necker cube illusion). 1 = all of them." },
    { "NAME": "holes", "LABEL": "Holes", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Columns that vanish and come back, leaving pits into the dark." },
    { "NAME": "colorFlicker", "LABEL": "Color flicker", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cubes change their color in steps: 1 = everything flickers." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Pulses per second: a wave of jumping cubes runs over the field. Animate it with the bpm; 0 = no pulse." },
    { "NAME": "jump", "LABEL": "Jump", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "How high the cubes jump on the pulse, in cubes." },
    { "NAME": "drift", "LABEL": "Drift", "TYPE": "float", "DEFAULT": 0.1, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "The field slides across the screen; negative = the other way." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.0, "MIN": -5.0, "MAX": 5.0,
      "DESCRIPTION": "The picture turns." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["paper", "bauhaus", "pastel", "night", "sunset", "custom (color A, B)"],
      "DESCRIPTION": "Color scheme: paper (white and greys), bauhaus (red, yellow, blue, cream), pastel, night (deep blues and purple), sunset (orange, pink, plum), or color A and B." },
    { "NAME": "colorVariety", "LABEL": "Color variety", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = all cubes in the first color of the scheme, 1 = every cube a random color of it." },
    { "NAME": "colorA", "LABEL": "Color A", "TYPE": "color", "DEFAULT": [0.95, 0.93, 0.88, 1.0],
      "DESCRIPTION": "First color of the custom scheme (most cubes)." },
    { "NAME": "colorB", "LABEL": "Color B", "TYPE": "color", "DEFAULT": [0.9, 0.2, 0.15, 1.0],
      "DESCRIPTION": "Second color of the custom scheme (the varied cubes)." },
    { "NAME": "shading", "LABEL": "Shading", "TYPE": "float", "DEFAULT": 0.75, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Contrast between the three faces of a cube: 0 = all faces alike (only the outlines show the cubes), 1 = light top, dark right side." },
    { "NAME": "depthFade", "LABEL": "Depth fade", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Cubes below the surface get darker the deeper they are: 0 = no fade, 3 = pits go black at once." },
    { "NAME": "outline", "LABEL": "Outline (px)", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "Lines along all cube edges, in pixels at 1080p: 0 = none, 1.5 = a fine drawing, 12 = heavy comic lines." },
    { "NAME": "outlineColor", "LABEL": "Outline color", "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0],
      "DESCRIPTION": "Color of the outlines." },
    { "NAME": "smoothing", "LABEL": "Smoothing", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2], "LABELS": ["off", "4x", "9x"],
      "DESCRIPTION": "Anti-aliasing of the cube edges, only where an edge is: off = hard pixel steps (lightest), 4x = clean, 9x = finest. Small cubes have more edges, so smoothing costs more there." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black in holes and deep shafts: 1 = opaque, 0 = transparent, so the layer below shows through them (mix type A)." }
  ],
  "DOC": [
    "Columns of stacked cubes stand on a slope that faces you, so seen straight on they form the classic cube tiling (the tumbling blocks). Every column moves up and down; the picture is a real 3D scene, so cubes hide each other, and the gaps and holes open shafts into the depth.",
    "",
    "## From calm to bonkers",
    "",
    "- **Silent:** Motion breathe, Height 0.6, Speed 0.1, Colors paper, Color variety 0, Drift 0.05.",
    "- **Graphic:** waves, Whole cubes 1, Outline 2, Colors bauhaus.",
    "- **Escher:** stairs, Whole cubes 1, Height 3, Colors paper, Color variety 0, Flip 0.15.",
    "- **City at night:** pop, Height 5, Gap 0.25, Colors night, Depth fade 1.",
    "- **Bonkers:** turn the Bonkers knob up (a MIDI knob) or set Chaos 3, Flip 0.5, Holes 0.3, Color flicker 0.6, Speed 3.",
    "- **On the beat:** Pulse speed on the bpm, Jump 1.5: a wave of jumping cubes on every beat.",
    "- Background 0 and mix type A let the layer below show through holes and shafts.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU with the defaults. Heavier: Bonkers and large Height or Chaos (the rays pass more columns), small cubes with smoothing; Smoothing off makes it lighter."
  ]
}*/

// Isometric ray casting: the view direction is (-1,-1,-1). Column (i, j) stands on the cell
// [i, i+1] x [j, j+1] and reaches up to z = e(i, j) - (i + j): with e = 0 everywhere its top cubes
// form the plane x + y + z = 0 that faces the viewer, which shows as the cube tiling. The cells are
// walked front to back (a 2D DDA, both x and y decrease along the ray); the first column box the
// ray meets is the visible one. Its face (top, +x = right, +y = left) gets one flat color.

#define MAX_STEPS 72
const float SQ2 = 1.41421356;
const float SQ6 = 2.44948974;

// hash without sine (cheaper on most GPUs)
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

// the effective values (Bonkers added), set in main
float gT, gHeight, gChaos, gFlip, gHoles, gFlicker, gEmax;

// how far column c sticks out of the base plane, in cubes; < -500 = no column (a hole)
float elevation(vec2 c) {
    float X = c.x - c.y, Y = c.x + c.y;    // across / up the screen
    float ws = waveSize;
    float e;
    if (motion == 0) {
        e = 0.5 * sin(gT * 0.7 + X * ws * 0.3 + Y * ws * 0.1);
    } else if (motion == 1) {
        e = 0.25 * (sin(c.x * ws + gT) + sin(c.y * ws * 0.83 - gT * 0.71));
    } else if (motion == 2) {
        float r = length(vec2(X * 0.866, Y * 0.5));
        e = 0.5 * sin(r * ws * 1.6 - gT * 2.0);
    } else if (motion == 3) {
        float ph = gT * 0.6 + hash21(c) * 7.0;
        float n = floor(ph);
        float a = hash21(c + n * 0.173), b = hash21(c + (n + 1.0) * 0.173);
        e = mix(a, b, smoothstep(0.75, 1.0, fract(ph))) - 0.5;
    } else {
        e = fract(c.x * ws * 0.4 - gT * 0.15) - 0.5;
    }
    e *= gHeight * 2.0;
    if (gChaos > 0.0) {
        float st = floor(gT * 1.3 + hash21(c + 3.3) * 5.0);
        float h = hash21(c + st * 0.31);
        if (h < 0.35) e += (hash21(c + st * 0.71) - 0.5) * 2.0 * gChaos;
    }
    if (pulseSpeed > 0.0) {
        float env = pow(1.0 - fract(TIME * pulseSpeed - Y * 0.02 - abs(X) * 0.01), 5.0);
        e += jump * env;
    }
    e = mix(e, floor(e + 0.5), snap);
    if (gHoles > 0.0) {
        float st = floor(gT * 0.9 + hash21(c + 8.8) * 3.0);
        if (hash21(c + st * 0.57 + 1.9) < gHoles * 0.6) e = -1000.0;
    }
    return e;
}

vec3 schemeColor(int k) {
    if (palette == 0) {
        if (k == 0) return vec3(0.95);
        if (k == 1) return vec3(0.78);
        if (k == 2) return vec3(0.6);
        return vec3(1.0);
    }
    if (palette == 1) {
        if (k == 0) return vec3(0.94, 0.91, 0.84);
        if (k == 1) return vec3(0.88, 0.16, 0.12);
        if (k == 2) return vec3(1.0, 0.78, 0.1);
        return vec3(0.12, 0.28, 0.75);
    }
    if (palette == 2) {
        if (k == 0) return vec3(1.0, 0.8, 0.82);
        if (k == 1) return vec3(0.72, 0.86, 1.0);
        if (k == 2) return vec3(0.78, 0.97, 0.82);
        return vec3(1.0, 0.94, 0.7);
    }
    if (palette == 3) {
        if (k == 0) return vec3(0.2, 0.26, 0.62);
        if (k == 1) return vec3(0.45, 0.22, 0.68);
        if (k == 2) return vec3(0.1, 0.5, 0.58);
        return vec3(0.9, 0.85, 0.5);
    }
    if (palette == 4) {
        if (k == 0) return vec3(1.0, 0.5, 0.22);
        if (k == 1) return vec3(0.95, 0.22, 0.42);
        if (k == 2) return vec3(0.52, 0.16, 0.5);
        return vec3(1.0, 0.8, 0.35);
    }
    return k == 0 ? colorA.rgb : colorB.rgb;
}

// one screen point (pixels) -> color and coverage (0 = background); edgePx = how close (in pixels)
// it is to a visible edge: its own face's border, or a column the ray just missed (an occluding edge)
vec4 render(vec2 px, out float edgePx) {
    edgePx = 1e5;
    float miss = 1e5;
    float unit = cubeSize * RENDERSIZE.y / 1080.0;            // pixels per cube edge
    vec2 s = (px - 0.5 * RENDERSIZE) * rot(TIME * spin * 0.2) / (unit / 0.81650);
    // the screen plane in the world: right = (1,-1,0)/sqrt2, up = (-1,-1,2)/sqrt6
    vec3 o = s.x * vec3(1.0, -1.0, 0.0) / SQ2 + s.y * vec3(-1.0, -1.0, 2.0) / SQ6;
    o.xy += TIME * drift * vec2(0.3, -0.3) + vec2(0.37, 0.61);
    // along the ray (direction (-1,-1,-1)) w = x + y + z falls by 3 per unit of t; columns can
    // only be hit while w is within the range of the elevations
    float w0 = o.x + o.y + o.z;
    float t = (w0 - (gEmax + 2.05)) / 3.0;
    float tEnd = (w0 + gEmax + 4.0) / 3.0;
    vec2 c = floor(o.xy - t);
    float a = gap * 0.5, b = 1.0 - gap * 0.5;
    for (int k = 0; k < MAX_STEPS; k++) {
        if (t > tEnd) break;
        float e = elevation(c);
        if (e > -500.0) {
            float h = e - (c.x + c.y);                       // top of the column (world z)
            float tx = o.x - (c.x + b), ty = o.y - (c.y + b), tz = o.z - h;
            float tIn = max(max(tx, ty), tz);
            float tOut = min(o.x - (c.x + a), o.y - (c.y + a));
            if (tIn > tOut + 1e-4) {   // (a little tolerance: no seams between touching columns)
                miss = min(miss, tIn - tOut);
            } else {
                vec3 P = o - tIn;
                int face = tz >= tx && tz >= ty ? 0 : (tx >= ty ? 1 : 2);   // 0 top, 1 right (+x), 2 left (+y)
                float sz = b - a;
                // edge distance (world units) for the outlines: face border and stacked cube seams
                float ed;
                if (face == 0) {
                    vec2 uv = (P.xy - c - a) / sz;
                    ed = min(min(uv.x, 1.0 - uv.x), min(uv.y, 1.0 - uv.y)) * sz;
                } else {
                    float u = ((face == 1 ? P.y - c.y : P.x - c.x) - a) / sz;
                    float v = h - P.z;
                    float fv = fract(v);
                    ed = min(min(u, 1.0 - u) * sz, min(fv, 1.0 - fv));
                    if (v < 1.0) ed = min(ed, v);
                }
                // the cube's color (per stacked cube: the column index and the level)
                float level = face == 0 ? 0.0 : floor(h - P.z);
                vec2 id = c + vec2(level * 7.13, level * 3.71);
                float fl = gFlicker > 0.0 ? floor(gT * 2.0 + hash21(id + 4.2) * 9.0) : 0.0;
                float hv = hash21(id + 0.5 + (hash21(id + 6.6) < gFlicker ? fl * 0.37 : 0.0));
                int ci = 0;
                if (hv < colorVariety) ci = 1 + int(floor(hash21(id + 2.7 + fl * 0.11 * gFlicker) * (palette == 5 ? 1.0 : 3.0)));
                vec3 base = schemeColor(ci);
                // three tones; flipped cubes get their light from below
                float lit = face == 0 ? 1.0 : (face == 2 ? 0.62 : 0.32);
                float fst = floor(gT * 0.8 + hash21(id + 5.1) * 4.0);
                if (gFlip > 0.0 && hash21(id + fst * 0.29) < gFlip) lit = face == 0 ? 0.32 : (face == 2 ? 0.62 : 1.0);
                vec3 col = base * mix(1.0, lit, shading);
                // depth: cubes below the base surface get darker (one tone per cube: flat)
                float depth = max(0.0, level - e - 0.5);
                col *= exp(-depth * depthFade * 0.6);
                if (outline > 0.0) {
                    float ow = outline * RENDERSIZE.y / 1080.0;
                    float dpx = ed * unit;
                    col = mix(col, outlineColor.rgb, 1.0 - smoothstep(ow * 0.5 - 0.5, ow * 0.5 + 0.5, dpx));
                }
                edgePx = min(ed, miss) * unit;
                return vec4(col, 1.0);
            }
        }
        // next cell: whichever of x / y reaches its lower cell border first
        float nx = o.x - c.x, ny = o.y - c.y;
        if (abs(nx - ny) < 1e-5) { c -= 1.0; t = nx; }
        else if (nx < ny) { c.x -= 1.0; t = nx; }
        else { c.y -= 1.0; t = ny; }
    }
    edgePx = miss * unit;
    return vec4(0.0);
}

void main() {
    float bk = bonkers;
    gT = TIME * speed * (1.0 + 6.0 * bk);
    gHeight = height + 3.0 * bk;
    gChaos = chaos + 3.0 * bk;
    gFlip = clamp(flip + 0.5 * bk, 0.0, 1.0);
    gHoles = clamp(holes + 0.4 * bk * bk, 0.0, 1.0);
    gFlicker = clamp(colorFlicker + bk, 0.0, 1.0);
    gEmax = gHeight + gChaos + (pulseSpeed > 0.0 ? jump : 0.0) + 1.0;

    // smoothing only where needed: sample 0 is the pixel's center; when it lies near an edge, the
    // n x n samples (1..nn) replace it. One loop, one call of render (keeps the compiled code small).
    int n = smoothing == 2 ? 3 : 2;
    int nn = n * n;
    int count = 1;
    vec4 center = vec4(0.0), sum = vec4(0.0);
    for (int k = 0; k < 10; k++) {
        if (k >= count) break;
        vec2 off = vec2(0.0);
        if (k > 0) {
            int g = k - 1;
            off = (vec2(float(g % n), float(g / n)) + 0.5) / float(n) - 0.5;
        }
        float edgePx;
        vec4 r = render(gl_FragCoord.xy + off, edgePx);
        vec4 pm = vec4(r.rgb * r.a, r.a);
        if (k == 0) {
            center = pm;
            if (smoothing > 0 && edgePx < 0.8) count = 1 + nn;
        } else {
            sum += pm;
        }
    }
    sum = count > 1 ? sum / float(nn) : center;
    // straight alpha: the black background shows with bgAlpha
    float alpha = mix(sum.a, 1.0, bgAlpha);
    vec3 rgb = alpha > 1e-4 ? sum.rgb / alpha : vec3(0.0);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
