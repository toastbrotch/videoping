/*{
  "DESCRIPTION": "Clean, bold shapes in graffiti style: arrows, angular blocks, bolts and chevrons at sharp angles, with thick outlines, a 3D block, a fade fill, cut lines, a white outline around the whole piece, glints and drips. They snap to new positions in short, eased moves.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "geometric", "graphic"],
  "INPUTS": [
    { "NAME": "style", "LABEL": "Shapes", "TYPE": "long", "DEFAULT": 4, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["arrows", "blocks", "bolts", "chevrons", "mix"],
      "DESCRIPTION": "Which shapes: arrows (with a notched tail), angular blocks, lightning bolts, chevrons, or a mix of all." },
    { "NAME": "count", "LABEL": "Count", "TYPE": "float", "DEFAULT": 11.0, "MIN": 1.0, "MAX": 16.0,
      "DESCRIPTION": "How many shapes." },
    { "NAME": "shapeSize", "LABEL": "Size", "TYPE": "float", "DEFAULT": 0.23, "MIN": 0.02, "MAX": 1.5,
      "DESCRIPTION": "Size of the shapes (part of the picture height)." },
    { "NAME": "spread", "LABEL": "Spread", "TYPE": "float", "DEFAULT": 0.79, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How far apart they lie: 0 = all on top of each other in the middle, 1 = over the whole picture, above 1 = partly outside." },
    { "NAME": "stepSpeed", "LABEL": "Moves per second", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 16.0,
      "DESCRIPTION": "How often the shapes jump to a new place and angle. 0 = still. Animate it with the bpm to move on the beat." },
    { "NAME": "moveTime", "LABEL": "Move time", "TYPE": "float", "DEFAULT": 0.75, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much of each step is the move itself: 0 = a hard cut, 1 = gliding all the time." },
    { "NAME": "outline", "LABEL": "Outline", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Thickness of the dark outline around every shape." },
    { "NAME": "outer", "LABEL": "Outer outline", "TYPE": "float", "DEFAULT": 0.48, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "The light outline around the whole piece, as graffiti writers put a background line around everything. 0 = none." },
    { "NAME": "depth", "LABEL": "3D block", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "Depth of the 3D block behind each shape." },
    { "NAME": "depthAngle", "LABEL": "3D direction", "TYPE": "float", "DEFAULT": 315.0, "MIN": 0.0, "MAX": 360.0,
      "DESCRIPTION": "Where the 3D block points, in degrees: 315 = down right, 225 = down left." },
    { "NAME": "fade", "LABEL": "Fade", "TYPE": "float", "DEFAULT": 0.86, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The fill fades from color 1 at the top of each shape to color 2 at the bottom. 0 = color 1 only." },
    { "NAME": "cuts", "LABEL": "Cut lines", "TYPE": "float", "DEFAULT": 0.51, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Light diagonal lines cut through the fill." },
    { "NAME": "variety", "LABEL": "Color variety", "TYPE": "float", "DEFAULT": 0.98, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Turns each shape's colors a little around the color wheel: 0 = all the same, 1 = all different." },
    { "NAME": "shine", "LABEL": "Glints", "TYPE": "float", "DEFAULT": 1.02, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "White sparkle stars on the shapes' corners, twinkling." },
    { "NAME": "drips", "LABEL": "Drips", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Paint running down from the shapes, slowly growing. 0 = none." },
    { "NAME": "seed", "LABEL": "Layout", "TYPE": "float", "DEFAULT": 22.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Another arrangement of the shapes. Whole numbers." },
    { "NAME": "color1", "LABEL": "Color 1", "TYPE": "color", "DEFAULT": [1.0, 0.3, 0.55, 1.0],
      "DESCRIPTION": "Fill color at the top of a shape." },
    { "NAME": "color2", "LABEL": "Color 2", "TYPE": "color", "DEFAULT": [1.0, 0.78, 0.2, 1.0],
      "DESCRIPTION": "Fill color at the bottom of a shape (with Fade)." },
    { "NAME": "lineColor", "LABEL": "Outline color", "TYPE": "color", "DEFAULT": [0.04, 0.04, 0.06, 1.0],
      "DESCRIPTION": "Color of the outline around every shape." },
    { "NAME": "blockColor", "LABEL": "3D color", "TYPE": "color", "DEFAULT": [0.22, 0.1, 0.4, 1.0],
      "DESCRIPTION": "Color of the 3D blocks (darker towards the back)." },
    { "NAME": "outerColor", "LABEL": "Outer outline color", "TYPE": "color", "DEFAULT": [0.95, 0.95, 0.95, 1.0],
      "DESCRIPTION": "Color of the outline around the whole piece." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so the layer below shows around the piece (mix type A)." },
    { "NAME": "shuffle", "LABEL": "Shape changes", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Randomizes the shapes: the chance that a shape turns into another kind (arrow, block, bolt, chevron) with each move, halfway through it. 0 = every shape keeps its kind, 1 = new shapes on every move." }
  ],
  "DOC": [
    "Each shape is drawn like a graffiti letter: the 3D block behind, then the dark outline, then the fill with its fade and cut lines, glints on top; a light outline runs around the whole piece. The shapes lie on top of each other in a fixed order, so they interlock. Everything is drawn from exact outlines, so the edges stay clean at any size.",
    "",
    "## Tips",
    "",
    "- **On the beat:** Moves per second on the bpm, Move time 0.25: a snappy new pose every beat.",
    "- **Always new shapes:** Shape changes 1: every move brings other shapes, like letters being rewritten.",
    "- **One big piece:** Count 3, Size 0.45, Spread 0.3, 3D block 0.8.",
    "- **Clean, no dirt:** Drips 0, Glints 0, Cut lines 0.",
    "- **Pattern:** Count 16, Size 0.08, Spread 1.2, Outer outline 0.",
    "- Background 0 and mix type A put the piece over a clip.",
    "",
    "## Speed",
    "",
    "The defaults (11 shapes with a deep 3D block) take a large part of a frame on a laptop GPU. Fewer shapes, a smaller 3D block and no drips make it much lighter: 5 shapes with a short block are medium."
  ]
}*/

// 2D signed distance fields in units of the picture height, the center at 0. Every shape is drawn
// in its own order (back to front): its 3D block, the outline, the fill. The outer outline goes
// around the union of all shapes and blocks.

#define MAX_SHAPES 16
#define BLOCK_STEPS 24

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

// a hash without sin (cheaper on laptop GPUs; it runs for every shape and pixel)
float hash11(float n) {
    n = fract(n * 0.1031 + 0.37);
    n *= n + 33.33;
    n *= n + n;
    return fract(n);
}

float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }

// a box from a to b of thickness th, square ends
float sdBar(vec2 p, vec2 a, vec2 b, float th) {
    float l = length(b - a);
    vec2 d = (b - a) / l;
    vec2 q = p - (a + b) * 0.5;
    q = mat2(d.x, -d.y, d.y, d.x) * q;
    q = abs(q) - vec2(l, th) * 0.5;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0);
}

float sdTriangle(vec2 p, vec2 p0, vec2 p1, vec2 p2) {
    vec2 e0 = p1 - p0, e1 = p2 - p1, e2 = p0 - p2;
    vec2 v0 = p - p0, v1 = p - p1, v2 = p - p2;
    vec2 pq0 = v0 - e0 * clamp(dot(v0, e0) / dot(e0, e0), 0.0, 1.0);
    vec2 pq1 = v1 - e1 * clamp(dot(v1, e1) / dot(e1, e1), 0.0, 1.0);
    vec2 pq2 = v2 - e2 * clamp(dot(v2, e2) / dot(e2, e2), 0.0, 1.0);
    float s = sign(e0.x * e2.y - e0.y * e2.x);
    vec2 d = min(min(vec2(dot(pq0, pq0), s * (v0.x * e0.y - v0.y * e0.x)),
                     vec2(dot(pq1, pq1), s * (v1.x * e1.y - v1.y * e1.x))),
                     vec2(dot(pq2, pq2), s * (v2.x * e2.y - v2.y * e2.x)));
    return -sqrt(d.x) * sign(d.y);
}

float sdSegment(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    return length(pa - ba * clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0));
}

// the shapes in local units (about -1..1)
float shapeSdf(int kind, vec2 p) {
    if (kind == 0) {
        // arrow with a notched tail
        float shaft = sdBar(p, vec2(-0.95, 0.0), vec2(0.3, 0.0), 0.34);
        float head = sdTriangle(p, vec2(1.0, 0.0), vec2(0.2, 0.62), vec2(0.2, -0.62));
        float d = min(shaft, head);
        float notch = sdTriangle(p, vec2(-0.7, 0.0), vec2(-1.05, 0.3), vec2(-1.05, -0.3));
        return max(d, -notch);
    } else if (kind == 1) {
        // an angular letter block: a corner cut off, a slot in its side
        float d = sdBox(p, vec2(0.8, 0.6));
        d = max(d, dot(p, normalize(vec2(1.0, 1.0))) - 0.72);
        d = max(d, -dot(p, normalize(vec2(1.0, 1.0))) - 0.85);
        d = max(d, -sdBox(p - vec2(0.55, -0.05), vec2(0.4, 0.13)));
        return d;
    } else if (kind == 2) {
        // lightning bolt
        float d = sdBar(p, vec2(-0.55, 0.85), vec2(0.25, 0.08), 0.26);
        d = min(d, sdBar(p, vec2(0.25, 0.08), vec2(-0.25, -0.08), 0.26));
        d = min(d, sdBar(p, vec2(-0.25, -0.08), vec2(0.55, -0.85), 0.26));
        return d;
    }
    // chevron
    float d = sdBar(p, vec2(-0.55, 0.7), vec2(0.45, 0.0), 0.36);
    return min(d, sdBar(p, vec2(0.45, 0.0), vec2(-0.55, -0.7), 0.36));
}

// the kind of shape i in a step: its own kind (the Shapes choice; with mix a random one), or with
// the chance "Shape changes" a random other kind for this step
int shapeKind(int i, float stepN) {
    int base = style == 4 ? int(floor(hash11(float(i) * 9.1 + seed) * 4.0)) : int(style);
    if (shuffle > 0.0 && hash11(float(i) * 5.3 + stepN * 3.7 + seed * 1.3 + 0.5) < shuffle) {
        return int(floor(hash11(float(i) * 8.9 + stepN * 6.1 + seed + 2.0) * 4.0));
    }
    return base;
}

// placement of shape i in a step: center, angle (snapped to 45 degrees), kind
void pose(int i, float stepN, out vec2 c, out float ang) {
    float fi = float(i) + seed * 13.0;
    float h1 = hash11(fi * 3.1 + stepN * 17.3);
    float h2 = hash11(fi * 5.7 + stepN * 11.9 + 4.0);
    float h3 = hash11(fi * 2.3 + stepN * 7.7 + 9.0);
    float aspect = RENDERSIZE.x / RENDERSIZE.y;
    // even slots across the picture (balanced, nothing empty), jittered within the slot
    float nn = clamp(floor(count + 0.5), 1.0, float(MAX_SHAPES));
    float slot = (float(i) + 0.15 + 0.7 * h1) / nn;
    c = vec2((slot - 0.5) * aspect * 0.9, (h2 - 0.5) * 0.75) * spread;
    ang = floor(h3 * 8.0) * 0.7853982;
}

vec3 hueTurn(vec3 c, float a) {
    // around the gray axis
    const vec3 k = vec3(0.57735);
    float ca = cos(a);
    return c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
}

// paint color c with coverage m over (pm, a), premultiplied
void over(inout vec3 pm, inout float a, vec3 c, float m) {
    pm = c * m + pm * (1.0 - m);
    a = m + a * (1.0 - m);
}

// a 4-point sparkle, 0..1
float glint(vec2 q, float r) {
    q = abs(q);
    float cross1 = smoothstep(r * 0.08, 0.0, min(q.x, q.y)) * smoothstep(r, 0.0, max(q.x, q.y));
    float core = smoothstep(r * 0.3, 0.0, length(q));
    return clamp(cross1 + core, 0.0, 1.0);
}

void main() {
    vec2 p = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
    float px = 1.5 / RENDERSIZE.y;
    int n = int(clamp(floor(count + 0.5), 1.0, float(MAX_SHAPES)));
    float s = shapeSize;
    float ow = outline * 0.1 * s;
    vec2 ddir = vec2(cos(radians(depthAngle)), sin(radians(depthAngle)));
    float dlen = depth * 0.25 * s;

    // the step and the eased move between two poses
    float tt = TIME * stepSpeed;
    float stepN = floor(tt);
    float f = fract(tt);
    float mt = max(moveTime, 1e-3);
    float e = clamp((f - (1.0 - mt)) / mt, 0.0, 1.0);
    e = e * e * (3.0 - 2.0 * e);
    if (stepSpeed <= 0.0) { stepN = 0.0; e = 0.0; }

    // the shapes are composed premultiplied (pm, a) in one loop, back to front; the outer outline
    // (behind all shapes) and the background are put under them at the end; written as straight
    // alpha (no dark fringes over a transparent background)
    vec3 pm = vec3(0.0);
    float a = 0.0;
    float dAll = 1e5;
    float gl = 0.0;
    float ol = outer * 0.06 * s;
    for (int i = 0; i < MAX_SHAPES; i++) {
        if (i >= n) break;
        vec2 c0, c1;
        float a0, a1;
        pose(i, stepN, c0, a0);
        pose(i, stepN + 1.0, c1, a1);
        vec2 c = mix(c0, c1, e);
        float ang = mix(a0, a1, e);
        // glints on the top left of each shape, twinkling (drawn on top of everything at the end)
        if (shine > 0.0) {
            vec2 gp = p - c - vec2(-0.45, 0.35) * s;
            float gr = 0.45 * s * min(shine, 1.5);
            if (dot(gp, gp) < gr * gr) {
                float tw = 0.5 + 0.5 * sin(TIME * 3.0 + float(i) * 2.1);
                gl = max(gl, glint(gp, gr * tw) * min(shine, 1.0));
            }
        }
        // far from this shape (its circle, the block, the outlines): only a lower bound, for the
        // outer outline; the exact work is skipped for most pixels
        float reach = dlen + ow + ol + px * 2.0;
        float circ = length(p - c) - 1.2 * s;
        // drips hang below the shape: their own box
        vec2 dq = p - c;
        bool inDrips = drips > 0.0 && dq.y < 0.0 && dq.y > -s * (0.55 + drips * 0.6) - ow - ol && abs(dq.x) < 0.6 * s;
        if (circ > reach && !inDrips) {
            dAll = min(dAll, circ);
            continue;
        }
        int kind = shapeKind(i, e < 0.5 ? stepN : stepN + 1.0);
        mat2 r = rot(-ang);
        vec2 lp = r * (p - c) / s;
        float d = circ > reach ? circ : shapeSdf(kind, lp) * s;
        // drips: paint running down from under the shape (straight down on the screen)
        if (inDrips) {
            for (int k = 0; k < 2; k++) {
                float h = hash11(float(i) * 4.3 + float(k) * 1.7 + seed);
                // from inside the shape (hidden under its fill) down out of its lower edge
                vec2 top = c + vec2((h - 0.5) * 0.9 * s, 0.0);
                float grow = fract(TIME * 0.12 + h);
                float len = s * (0.45 + drips * 0.6 * (0.25 + 0.75 * grow));
                float rr = (0.035 + 0.03 * h) * s;
                float dd = sdSegment(p, top, top - vec2(0.0, len)) - rr * (1.0 + 0.4 * smoothstep(len * 0.7, len, distance(p, top)));
                d = min(d, max(dd, p.y - top.y));
            }
        }
        // the 3D block: the shape swept back along the block direction. Walked like a ray: the step
        // is the distance to the shape (never past it), so the edges are exact (no staircase) and
        // far pixels need few steps
        float b = 1e5;
        if (dlen > 0.0 && circ <= reach) {
            float t = 0.0;
            for (int k = 0; k < BLOCK_STEPS; k++) {
                float bd = shapeSdf(kind, r * (p - ddir * t - c) / s) * s;
                b = min(b, bd);
                if (bd < 0.0 || t >= dlen) break;
                t = min(t + max(bd, dlen / 120.0), dlen);
            }
        }
        dAll = min(dAll, min(d, b));
        // block (darker towards the back) with its outline, the outline, the fill
        float mb = 1.0 - smoothstep(-px, px, b - ow);
        vec3 bc = blockColor.rgb * (0.6 + 0.4 * clamp(-b / max(dlen, 1e-3), 0.0, 1.0));
        over(pm, a, lineColor.rgb, mb);
        over(pm, a, bc, 1.0 - smoothstep(-px, px, b));
        over(pm, a, lineColor.rgb, 1.0 - smoothstep(-px, px, d - ow));
        float mf = 1.0 - smoothstep(-px, px, d);
        if (mf > 0.0) {
            float hueA = (hash11(float(i) * 6.7 + seed) - 0.5) * 6.2832 * variety;
            vec3 fc = mix(color1.rgb, mix(color1.rgb, color2.rgb, clamp(0.5 - lp.y * 0.6, 0.0, 1.0)), fade);
            fc = clamp(hueTurn(fc, hueA), 0.0, 1.0);
            if (cuts > 0.0) {
                float u = dot(p, normalize(vec2(1.0, -1.0))) / s * 1.4;
                float line = 1.0 - smoothstep(0.0, px / s * 1.4 + 0.02, abs(fract(u + float(i) * 0.37) - 0.5) - 0.44);
                fc = mix(fc, vec3(1.0), line * cuts * 0.6);
            }
            over(pm, a, fc, mf);
        }
    }
    // the glints on top
    over(pm, a, vec3(1.0), gl);
    // under the shapes: the outer outline around the whole piece, then the black background
    if (outer > 0.0) {
        float m = 1.0 - smoothstep(-px, px, dAll - ol - ow);
        pm += outerColor.rgb * m * (1.0 - a);
        a += m * (1.0 - a);
    }
    a += bgAlpha * (1.0 - a);
    gl_FragColor = vec4(clamp(pm / max(a, 1e-4), 0.0, 1.0), a);
}
