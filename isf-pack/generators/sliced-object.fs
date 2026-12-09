/*{
  "DESCRIPTION": "A complex, mirror-symmetric geometric object in 3D: stacked lens shapes, rings or a crystal tower around a central diamond, cut into horizontal terraces that drift, turning slowly, with a cyan-to-magenta gradient and sparkle on its surfaces.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "3d", "geometric"],
  "INPUTS": [
    { "NAME": "shape", "LABEL": "Shape", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["saucers", "rings", "crystal", "totem"],
      "DESCRIPTION": "The kind of object: saucers (stacked lens shapes around a diamond), rings (stacked tori), crystal (nested octahedra), totem (discs and spheres on an axis)." },
    { "NAME": "layers", "LABEL": "Layers", "TYPE": "float", "DEFAULT": 5.0, "MIN": 1.0, "MAX": 9.0,
      "DESCRIPTION": "How many parts are stacked: 1 = a single shape, 9 = a tall, busy object." },
    { "NAME": "size", "LABEL": "Size", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.2, "MAX": 2.5,
      "DESCRIPTION": "Size of the object on the screen." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.25, "MIN": -3.0, "MAX": 3.0,
      "DESCRIPTION": "How fast it turns around its vertical axis; negative = the other way, 0 = still." },
    { "NAME": "tilt", "LABEL": "Tilt", "TYPE": "float", "DEFAULT": 0.3, "MIN": -1.5, "MAX": 1.5,
      "DESCRIPTION": "Looks at the object from above (positive) or below (negative); 0 = straight from the side." },
    { "NAME": "twist", "LABEL": "Twist", "TYPE": "float", "DEFAULT": 0.0, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "Twists the object around its axis, more the higher up: 0 = straight, large = a corkscrew." },
    { "NAME": "flatness", "LABEL": "Flatness", "TYPE": "float", "DEFAULT": 0.18, "MIN": 0.03, "MAX": 1.0,
      "DESCRIPTION": "How flat the stacked parts are: low = thin discs and blades, 1 = round." },
    { "NAME": "slices", "LABEL": "Terraces", "TYPE": "float", "DEFAULT": 36.0, "MIN": 0.0, "MAX": 160.0,
      "DESCRIPTION": "Cuts the object into horizontal lines, as seen on the screen (also across flat tops): the number of cuts over its height. 0 = solid." },
    { "NAME": "sliceFill", "LABEL": "Terrace width", "TYPE": "float", "DEFAULT": 0.55, "MIN": 0.05, "MAX": 1.0,
      "DESCRIPTION": "How much of each terrace is lit: low = thin lines, 1 = solid." },
    { "NAME": "sliceDrift", "LABEL": "Terrace drift", "TYPE": "float", "DEFAULT": 0.3, "MIN": -3.0, "MAX": 3.0,
      "DESCRIPTION": "Lets the terraces run up (positive) or down (negative) through the object." },
    { "NAME": "sparkle", "LABEL": "Sparkle", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glittering dots on the surfaces, fresh every frame." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 1.5,
      "DESCRIPTION": "A soft halo around the object." },
    { "NAME": "colorTop", "LABEL": "Color top", "TYPE": "color", "DEFAULT": [0.25, 0.95, 0.9, 1.0],
      "DESCRIPTION": "Color of the upper part of the object." },
    { "NAME": "colorBottom", "LABEL": "Color bottom", "TYPE": "color", "DEFAULT": [0.6, 0.25, 0.95, 1.0],
      "DESCRIPTION": "Color of the lower part of the object." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so the layer below shows around the object (mix type A)." }
  ],
  "DOC": [
    "A raymarched object made of simple shapes, mirrored left and right, so it always looks built rather than random. The terraces cut it like a contour map; with Terrace drift they flow through it.",
    "",
    "## Tips",
    "",
    "- **Behind a curtain of light:** Background 0, then the effect **light curtain** on it with Key by transparency.",
    "- **A slow, heavy object:** Spin 0.1, Tilt 0.15, Flatness 0.12, Terraces 0.",
    "- **Corkscrew tower:** totem, Layers 9, Twist 2.5.",
    "- Animate **Layers** slowly (bounce): the object grows and shrinks part by part.",
    "- Background 0 and mix type A put it over a clip.",
    "",
    "## Speed",
    "",
    "A 3D object, traced for every pixel: on a laptop GPU it takes a large part of a frame. Fewer Layers and a smaller Size make it lighter; rings is the lightest shape, totem the heaviest."
  ]
}*/

// Raymarched signed distance field. Object space: y is up, the object is centered at the origin,
// about 2 units tall with size 1. Mirrored in x (abs) so every shape is symmetric.

#define MAX_LAYERS 9
#define STEPS 64

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float sdEllipsoid(vec3 p, vec3 r) {
    float k0 = length(p / r);
    float k1 = length(p / (r * r));
    return k0 * (k0 - 1.0) / max(k1, 1e-4);
}
float sdTorus(vec3 p, vec2 t) { vec2 q = vec2(length(p.xz) - t.x, p.y); return length(q) - t.y; }
float sdOcta(vec3 p, float s) { p = abs(p); return (p.x + p.y + p.z - s) * 0.57735027; }
float sdSphere(vec3 p, float r) { return length(p) - r; }
float smin(float a, float b, float k) { float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0); return mix(b, a, h) - k * h * (1.0 - h); }

// the outline of the stack: wide in the middle, narrow at the ends (a lens / diamond silhouette)
float profile(float t) { return 1.0 - 0.75 * t * t; }

float map(vec3 p) {
    p /= size;
    p.xz *= rot(p.y * twist);
    p.x = abs(p.x);
    int n = int(clamp(floor(layers + 0.5), 1.0, float(MAX_LAYERS)));
    float fn = float(n);
    float d = 1e5;
    int sh = int(shape);
    for (int i = 0; i < MAX_LAYERS; i++) {
        if (i >= n) break;
        // -1 .. 1 over the stack
        float t = fn > 1.0 ? float(i) / (fn - 1.0) * 2.0 - 1.0 : 0.0;
        float y = t * 0.62;
        float w = profile(t);
        vec3 q = p - vec3(0.0, y, 0.0);
        // a layer further away (vertically) than the nearest part so far cannot be nearer: skip it
        // (half its height is at most 0.5; totem layers blend, so they are all needed)
        if (sh != 3 && abs(q.y) - 0.5 > d) continue;
        float e;
        if (sh == 0) {
            // saucers: flat lenses, the middle ones widest
            e = sdEllipsoid(q, vec3(w * 1.1, max(flatness * 0.35, 0.02), w * 1.1));
        } else if (sh == 1) {
            // rings: tori, their tube following the flatness
            e = sdTorus(q, vec2(w * 0.9, max(flatness * 0.18, 0.015)));
        } else if (sh == 2) {
            // crystal: octahedra, turned against each other
            q.xz *= rot(float(i) * 0.6);
            q.y /= max(flatness * 1.5 + 0.2, 0.1);
            e = sdOcta(q, w * 0.75) * max(flatness * 1.5 + 0.2, 0.1);
        } else {
            // totem: discs and spheres in turn on an axis
            e = (i % 2 == 0) ? sdEllipsoid(q, vec3(w * 0.9, max(flatness * 0.3, 0.02), w * 0.9))
                             : sdSphere(q, 0.22 * w + 0.05);
        }
        d = (sh == 3) ? smin(d, e, 0.08) : min(d, e);
    }
    // the central diamond
    d = min(d, sdOcta(p - vec3(0.0, 0.0, 0.0), 0.32));
    // the totem's axis, as tall as the stack
    if (sh == 3) d = min(d, max(length(p.xz) - 0.05, abs(p.y) - 0.95));
    return d * size;
}

vec3 normalAt(vec3 p) {
    const vec2 k = vec2(1.0, -1.0);
    const float h = 0.0015;
    return normalize(k.xyy * map(p + k.xyy * h) + k.yyx * map(p + k.yyx * h) +
                     k.yxy * map(p + k.yxy * h) + k.xxx * map(p + k.xxx * h));
}

void main() {
    vec2 uv = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
    float spinA = TIME * spin;
    // camera on a circle, tilted
    vec3 ro = vec3(0.0, 0.0, 3.4);
    ro.yz *= rot(-tilt);
    vec3 fw = normalize(-ro);
    vec3 rt = normalize(cross(vec3(0.0, 1.0, 0.0), fw));
    vec3 up = cross(fw, rt);
    vec3 rd = normalize(fw * 1.6 + uv.x * rt + uv.y * up);

    // the object turns, not the camera: rotate the ray into object space
    mat2 sr = rot(spinA);
    vec3 o = ro; o.xz *= sr;
    vec3 r = rd; r.xz *= sr;
    // the screen's up in object space: the terraces are horizontal lines on the screen
    vec3 upObj = up; upObj.xz *= sr;

    // bounding sphere: rays that miss it cost nothing
    float R = 1.75 * size;
    float b = dot(o, r);
    float c = dot(o, o) - R * R;
    float disc = b * b - c;
    float glowAcc = 0.0;
    float tHit = -1.0;
    if (disc > 0.0) {
        float sq = sqrt(disc);
        float t = max(-b - sq, 0.0);
        float tEnd = -b + sq;
        for (int i = 0; i < STEPS; i++) {
            vec3 p = o + r * t;
            float d = map(p);
            glowAcc += exp(-d * 14.0 / max(size, 0.2)) * 0.02;
            if (d < 0.0015 * t) { tHit = t; break; }
            t += d * 0.9;
            if (t > tEnd) break;
        }
    }

    vec3 col = vec3(0.0);
    float alpha = bgAlpha;
    if (tHit > 0.0) {
        vec3 p = o + r * tHit;
        vec3 n = normalAt(p);
        // height 0 (bottom) .. 1 (top) in object space, for the gradient and the terraces
        float h = clamp(p.y / (size * 1.8) + 0.5, 0.0, 1.0);
        vec3 base = mix(colorBottom.rgb, colorTop.rgb, smoothstep(0.1, 0.9, h));
        vec3 l = normalize(vec3(0.5, 0.8, 0.6));
        l.xz *= sr;
        float diff = max(dot(n, l), 0.0);
        float fres = pow(1.0 - max(dot(n, -r), 0.0), 3.0);
        col = base * (0.18 + 0.82 * diff) + fres * mix(base, vec3(1.0), 0.5) * 0.8;
        // terraces: horizontal bands in object space; the gaps go almost dark
        if (slices > 0.5) {
            float band = fract(dot(p, upObj) / size * slices * 0.5 - TIME * sliceDrift * 0.5);
            float lit = 1.0 - smoothstep(sliceFill - 0.04, sliceFill, band);
            if (sliceFill >= 0.999) lit = 1.0;
            col *= mix(0.06, 1.0, lit);
        }
        // sparkle: single bright pixels, fresh every frame
        float sp = hash12(gl_FragCoord.xy + floor(TIME * 30.0) * 17.0 + uInstanceSeed * 100.0);
        col += vec3(step(1.0 - sparkle * 0.08, sp)) * 0.9;
        alpha = 1.0;
    }
    // the halo: color from the middle of the gradient
    vec3 gcol = mix(colorBottom.rgb, colorTop.rgb, 0.5);
    float g = clamp(glowAcc * glow, 0.0, 1.0);
    if (tHit > 0.0) {
        col += gcol * g * 0.3;
    } else {
        // over the background (black, alpha bgAlpha): the halo as light of coverage g, written as
        // straight alpha (color not multiplied by alpha)
        alpha = 1.0 - (1.0 - bgAlpha) * (1.0 - g);
        col = gcol * g / max(alpha, 1e-4);
    }
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), alpha);
}
