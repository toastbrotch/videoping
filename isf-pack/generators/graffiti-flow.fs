/*{
  "DESCRIPTION": "Graffiti shapes that never stand still: arrows stretch and shrink, heads swell, bolts flex, every shape keeps morphing into the next (arrow, bolt, chevron, block) while they bend, squash and stretch and flow along curved paths, with outlines, a 3D block, fade fill, cut lines, an outer outline and glints.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "geometric", "graphic"],
  "INPUTS": [
    { "NAME": "count", "LABEL": "Count", "TYPE": "float", "DEFAULT": 7.0, "MIN": 1.0, "MAX": 16.0,
      "DESCRIPTION": "How many shapes." },
    { "NAME": "shapeSize", "LABEL": "Size", "TYPE": "float", "DEFAULT": 0.22, "MIN": 0.02, "MAX": 1.5,
      "DESCRIPTION": "Size of the shapes (part of the picture height)." },
    { "NAME": "spread", "LABEL": "Spread", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How far apart they lie: 0 = all in the middle, 1 = over the whole picture." },
    { "NAME": "morphSpeed", "LABEL": "Shape-shifting", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "How fast each shape morphs into the next kind (arrow, bolt, chevron, block). 0 = every shape keeps its kind." },
    { "NAME": "grow", "LABEL": "Grow and shrink", "TYPE": "float", "DEFAULT": 0.45, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How much the shapes contract and grow: arrows get longer and shorter, heads swell, bolts flex, the whole shape breathes." },
    { "NAME": "growSpeed", "LABEL": "Grow speed", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "How fast they grow and shrink (cycles per second; animate it with the bpm to pump on the beat)." },
    { "NAME": "bend", "LABEL": "Bend", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Curves the shapes: straight arrows become swinging, curved graffiti arrows." },
    { "NAME": "stretch", "LABEL": "Squash and stretch", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "The shapes squash and stretch like rubber as they move." },
    { "NAME": "flow", "LABEL": "Flow", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "How fast the shapes drift along their curved paths. 0 = they stay in place (still shape-shifting)." },
    { "NAME": "wander", "LABEL": "Wander", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How far they drift from their place." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.25, "MIN": -6.0, "MAX": 6.0,
      "DESCRIPTION": "How fast they turn; each its own way." },
    { "NAME": "outline", "LABEL": "Outline", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "Thickness of the dark outline around every shape." },
    { "NAME": "outer", "LABEL": "Outer outline", "TYPE": "float", "DEFAULT": 0.45, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "The light outline around the whole piece. 0 = none." },
    { "NAME": "depth", "LABEL": "3D block", "TYPE": "float", "DEFAULT": 1.5, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "Depth of the 3D block behind each shape." },
    { "NAME": "depthAngle", "LABEL": "3D direction", "TYPE": "float", "DEFAULT": 315.0, "MIN": 0.0, "MAX": 360.0,
      "DESCRIPTION": "Where the 3D block points, in degrees: 315 = down right, 225 = down left." },
    { "NAME": "fade", "LABEL": "Fade", "TYPE": "float", "DEFAULT": 0.85, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The fill fades from color 1 at the top of each shape to color 2 at the bottom." },
    { "NAME": "cuts", "LABEL": "Cut lines", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Light diagonal lines cut through the fill." },
    { "NAME": "variety", "LABEL": "Color variety", "TYPE": "float", "DEFAULT": 0.9, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Turns each shape's colors around the color wheel: 0 = all the same, 1 = all different." },
    { "NAME": "colorDrift", "LABEL": "Color drift", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "The colors slowly travel around the color wheel. 0 = fixed colors." },
    { "NAME": "shine", "LABEL": "Glints", "TYPE": "float", "DEFAULT": 0.9, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "White sparkle stars on the shapes, twinkling." },
    { "NAME": "seed", "LABEL": "Layout", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Another set of paths, rhythms and colors. Whole numbers." },
    { "NAME": "color1", "LABEL": "Color 1", "TYPE": "color", "DEFAULT": [1.0, 0.3, 0.55, 1.0],
      "DESCRIPTION": "Fill color at the top of a shape." },
    { "NAME": "color2", "LABEL": "Color 2", "TYPE": "color", "DEFAULT": [1.0, 0.78, 0.2, 1.0],
      "DESCRIPTION": "Fill color at the bottom of a shape (with Fade)." },
    { "NAME": "lineColor", "LABEL": "Outline color", "TYPE": "color", "DEFAULT": [0.04, 0.04, 0.06, 1.0],
      "DESCRIPTION": "Color of the outline around every shape." },
    { "NAME": "blockColor", "LABEL": "3D color", "TYPE": "color", "DEFAULT": [0.22, 0.1, 0.4, 1.0],
      "DESCRIPTION": "Color of the 3D blocks." },
    { "NAME": "outerColor", "LABEL": "Outer outline color", "TYPE": "color", "DEFAULT": [0.95, 0.95, 0.95, 1.0],
      "DESCRIPTION": "Color of the outline around the whole piece." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so the layer below shows around the piece (mix type A)." }
  ],
  "DOC": [
    "The moving sibling of graffiti shapes: the same way of drawing (3D block, outline, fade, cut lines, outer outline), but every shape is alive. Its outline is a blend of two kinds that keeps sliding on, its proportions pump, it bends and squashes, and it drifts along its own curved path.",
    "",
    "## Tips",
    "",
    "- **Pumping on the beat:** Grow speed on the bpm (one cycle per beat), Grow and shrink 1.",
    "- **Liquid letters:** Shape-shifting 2, Bend 1.5, Squash and stretch 1.",
    "- **A calm piece that breathes:** Flow 0, Spin 0, Shape-shifting 0.1, Grow and shrink 0.3.",
    "- **Arrow storm:** Count 16, Size 0.1, Flow 2, Wander 1.5, 3D block 0.5.",
    "- Background 0 and mix type A put the piece over a clip.",
    "",
    "## Speed",
    "",
    "Every shape is two shapes blended, and the 3D block is traced for each: on a laptop GPU the defaults take a large part of a frame. Fewer shapes and a smaller 3D block make it lighter."
  ]
}*/

// 2D signed distance fields in units of the picture height. Every shape is a blend of two kinds
// whose proportions are animated; it is bent, squashed and moved along a path. Drawn back to front:
// 3D block, outline, fill; the outer outline under everything; glints on top.

#define MAX_SHAPES 16
#define BLOCK_STEPS 24

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

// a hash without sin (cheaper on laptop GPUs)
float hash11(float n) {
    n = fract(n * 0.1031 + 0.37);
    n *= n + 33.33;
    n *= n + n;
    return fract(n);
}

float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }

float sdBar(vec2 p, vec2 a, vec2 b, float th) {
    float l = max(length(b - a), 1e-4);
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

// the kinds, with animated proportions g (-1..1: contracted .. grown)
float kindSdf(int kind, vec2 p, float g) {
    if (kind == 0) {
        // arrow: the shaft gets longer and shorter, the head swells
        float len = 0.95 + 0.35 * g;
        float hw = 0.62 * (1.0 + 0.3 * g);
        float shaft = sdBar(p, vec2(-len, 0.0), vec2(0.3, 0.0), 0.34 * (1.0 - 0.2 * g));
        float head = sdTriangle(p, vec2(1.0 + 0.15 * g, 0.0), vec2(0.2, hw), vec2(0.2, -hw));
        float notch = sdTriangle(p, vec2(-len + 0.25, 0.0), vec2(-len - 0.1, 0.3), vec2(-len - 0.1, -0.3));
        return max(min(shaft, head), -notch);
    } else if (kind == 1) {
        // bolt: the zigzag flexes
        float z = 0.25 + 0.2 * g;
        float d = sdBar(p, vec2(-0.55, 0.85), vec2(z, 0.08), 0.26);
        d = min(d, sdBar(p, vec2(z, 0.08), vec2(-z, -0.08), 0.26));
        return min(d, sdBar(p, vec2(-z, -0.08), vec2(0.55, -0.85), 0.26));
    } else if (kind == 2) {
        // chevron: opens and closes
        float o = 0.7 * (1.0 + 0.4 * g);
        float d = sdBar(p, vec2(-0.55, o), vec2(0.45, 0.0), 0.36);
        return min(d, sdBar(p, vec2(0.45, 0.0), vec2(-0.55, -o), 0.36));
    }
    // block: the slot opens and closes, the cut corner moves
    float d = sdBox(p, vec2(0.8, 0.6));
    d = max(d, dot(p, normalize(vec2(1.0, 1.0))) - (0.72 + 0.12 * g));
    return max(d, -sdBox(p - vec2(0.55, -0.05), vec2(0.4, 0.08 + 0.1 * (g * 0.5 + 0.5))));
}

// everything about shape i at this time
struct Shape { vec2 c; float ang; float sx; float sy; float bendK; int k0; int k1; float w; float g; };

Shape shapeAt(int i) {
    Shape sh;
    float fi = float(i) + seed * 13.0;
    float h1 = hash11(fi * 3.1), h2 = hash11(fi * 5.7 + 4.0), h3 = hash11(fi * 2.3 + 9.0);
    float h4 = hash11(fi * 7.9 + 1.0), h5 = hash11(fi * 1.7 + 6.0);
    float aspect = RENDERSIZE.x / RENDERSIZE.y;
    float nn = clamp(floor(count + 0.5), 1.0, float(MAX_SHAPES));
    // a home spot (even slots across the picture), and a curved path around it
    float slot = (float(i) + 0.15 + 0.7 * h1) / nn;
    vec2 home = vec2((slot - 0.5) * aspect * 0.9, (h2 - 0.5) * 0.7) * spread;
    float tf = TIME * flow;
    vec2 path = vec2(sin(tf * (0.7 + 0.6 * h3) + h4 * 6.28) + 0.4 * sin(tf * 1.9 + h5 * 6.28),
                     cos(tf * (0.5 + 0.7 * h4) + h1 * 6.28) + 0.4 * cos(tf * 1.3 + h2 * 6.28));
    sh.c = home + path * 0.12 * wander;
    // facing: a base angle, turning, and leaning into the motion
    sh.ang = h3 * 6.2832 + TIME * spin * (h4 < 0.5 ? 1.0 : -1.0) * (0.6 + 0.8 * h5) + 0.4 * sin(tf * 0.8 + h1 * 6.28);
    // grow and shrink, squash and stretch
    float gp = TIME * growSpeed * 6.2832 * (0.8 + 0.4 * h2) + h5 * 6.28;
    sh.g = clamp(sin(gp) * grow, -1.5, 1.5);
    float st = sin(gp * 0.5 + h3 * 6.28) * stretch * 0.35;
    sh.sx = 1.0 + st;
    sh.sy = 1.0 / (1.0 + st);
    sh.bendK = bend * 0.45 * sin(tf * 0.9 + h2 * 6.28 + TIME * 0.3);
    // shape-shifting: from one kind to the next
    float mt = TIME * morphSpeed * (0.7 + 0.6 * h4) + h1 * 4.0;
    float kf = floor(mt);
    sh.k0 = int(mod(kf + floor(h5 * 4.0), 4.0));
    sh.k1 = int(mod(kf + 1.0 + floor(h5 * 4.0), 4.0));
    float f = fract(mt);
    sh.w = morphSpeed > 0.0 ? smoothstep(0.35, 0.95, f) : 0.0;
    return sh;
}

// the distance to shape sh at point q (q relative to its center, in picture units)
float shapeDist(Shape sh, vec2 q, float s) {
    vec2 lp = rot(-sh.ang) * q / s;
    lp = vec2(lp.x / sh.sx, lp.y / sh.sy);
    // bend: the shape follows a curve
    lp.y -= sh.bendK * lp.x * lp.x;
    float d0 = kindSdf(sh.k0, lp, sh.g);
    float d = sh.w > 0.0 ? mix(d0, kindSdf(sh.k1, lp, sh.g), sh.w) : d0;
    // in picture units (the squash scales it; the bend stretches it a little, which only the block's
    // steps need to care about)
    return d * s * min(sh.sx, sh.sy);
}

vec3 hueTurn(vec3 c, float a) {
    const vec3 k = vec3(0.57735);
    float ca = cos(a);
    return c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
}

void over(inout vec3 pm, inout float a, vec3 c, float m) {
    pm = c * m + pm * (1.0 - m);
    a = m + a * (1.0 - m);
}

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
    float ol = outer * 0.06 * s;

    vec3 pm = vec3(0.0);
    float a = 0.0;
    float dAll = 1e5;
    float gl = 0.0;
    for (int i = 0; i < MAX_SHAPES; i++) {
        if (i >= n) break;
        Shape sh = shapeAt(i);
        vec2 q = p - sh.c;
        // glints, twinkling, near the top left of the shape
        if (shine > 0.0) {
            vec2 gp = q - vec2(-0.45, 0.35) * s;
            float gr = 0.45 * s * min(shine, 1.5);
            if (dot(gp, gp) < gr * gr) {
                float tw = 0.5 + 0.5 * sin(TIME * 3.0 + float(i) * 2.1);
                gl = max(gl, glint(gp, gr * tw) * min(shine, 1.0));
            }
        }
        // far from this shape: only a lower bound for the outer outline
        float big = 1.4 * s * max(sh.sx, sh.sy) * (1.0 + 0.4 * max(grow, 0.0)) * (1.0 + abs(sh.bendK));
        float circ = length(q) - big;
        float reach = dlen + ow + ol + px * 2.0;
        if (circ > reach) {
            dAll = min(dAll, circ);
            continue;
        }
        float d = shapeDist(sh, q, s);
        // the 3D block: the shape swept back along the block direction, walked like a ray
        float b = 1e5;
        if (dlen > 0.0) {
            float t = 0.0;
            for (int k = 0; k < BLOCK_STEPS; k++) {
                float bd = shapeDist(sh, q - ddir * t, s);
                b = min(b, bd);
                if (bd < 0.0 || t >= dlen) break;
                // the bend makes the distance an over-estimate: smaller steps then
                t = min(t + max(bd / (1.0 + abs(sh.bendK) * 1.5), dlen / 120.0), dlen);
            }
        }
        dAll = min(dAll, min(d, b));
        over(pm, a, lineColor.rgb, 1.0 - smoothstep(-px, px, b - ow));
        over(pm, a, blockColor.rgb * 0.8, 1.0 - smoothstep(-px, px, b));
        over(pm, a, lineColor.rgb, 1.0 - smoothstep(-px, px, d - ow));
        float mf = 1.0 - smoothstep(-px, px, d);
        if (mf > 0.0) {
            vec2 lp = rot(-sh.ang) * q / s;
            float hueA = (hash11(float(i) * 6.7 + seed) - 0.5) * 6.2832 * variety + TIME * colorDrift;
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
    over(pm, a, vec3(1.0), gl);
    if (outer > 0.0) {
        float m = 1.0 - smoothstep(-px, px, dAll - ol - ow);
        pm += outerColor.rgb * m * (1.0 - a);
        a += m * (1.0 - a);
    }
    a += bgAlpha * (1.0 - a);
    gl_FragColor = vec4(clamp(pm / max(a, 1e-4), 0.0, 1.0), a);
}
