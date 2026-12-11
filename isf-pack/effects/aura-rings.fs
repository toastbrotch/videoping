/*{
  "DESCRIPTION": "Glowing rings that ripple outward from the shapes in the picture, like sonar, heat waves or an aura: they follow the exact outline of a dark figure against light (or of bright shapes), in the color of the light at the edge, steadily or launched on the beat. The picture itself stays untouched.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "glow", "edges"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "amount", "LABEL": "Amount", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Brightness of the rings: 0 = off, 3 = blinding." },
    { "NAME": "source", "LABEL": "Rings around", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["dark shapes", "bright shapes"],
      "DESCRIPTION": "dark shapes = around dark figures against light (backlit silhouettes), bright shapes = around light things on a dark background." },
    { "NAME": "level", "LABEL": "Level", "TYPE": "float", "DEFAULT": 0.12, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The brightness that separates the shapes from the rest: raise it when the figure is not quite dark, lower it when too much counts as a shape." },
    { "NAME": "smoothing", "LABEL": "Smooth outline", "TYPE": "float", "DEFAULT": 4.0, "MIN": 0.5, "MAX": 30.0,
      "DESCRIPTION": "Smooths the outline the rings follow, in pixels at 1080p: small = every detail, large = soft, calm rings." },
    { "NAME": "colorMode", "LABEL": "Color from", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["edge light", "color A", "A to B", "rainbow"],
      "DESCRIPTION": "edge light = the color of the light at the outline, carried outward; color A = one color; A to B = from color A at the shape to color B far out; rainbow = the colors run through the rings." },
    { "NAME": "colorA", "LABEL": "Color A", "TYPE": "color", "DEFAULT": [0.1, 0.85, 1.0, 1.0],
      "DESCRIPTION": "The ring color for color A, and the inner color for A to B." },
    { "NAME": "colorB", "LABEL": "Color B", "TYPE": "color", "DEFAULT": [1.0, 0.15, 0.6, 1.0],
      "DESCRIPTION": "The outer color for A to B." },
    { "NAME": "saturation", "LABEL": "Saturation", "TYPE": "float", "DEFAULT": 1.4, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Color strength of the edge light color: 0 = white, 3 = pure color." },
    { "NAME": "spacing", "LABEL": "Spacing", "TYPE": "float", "DEFAULT": 28.0, "MIN": 3.0, "MAX": 300.0,
      "DESCRIPTION": "Distance between the rings, in pixels at 1080p." },
    { "NAME": "thickness", "LABEL": "Thickness", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.5, "MAX": 40.0,
      "DESCRIPTION": "Width of a ring, in pixels at 1080p." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 0.6, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "Rings per second moving outward; negative pulls them in, 0 = still." },
    { "NAME": "reach", "LABEL": "Reach", "TYPE": "float", "DEFAULT": 160.0, "MIN": 10.0, "MAX": 1000.0,
      "DESCRIPTION": "How far out the rings fade, in pixels at 1080p. Larger costs a bit more." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Soft light around every ring." },
    { "NAME": "wobble", "LABEL": "Wobble", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The rings waver like heat haze (only the rings; the picture stays still)." },
    { "NAME": "dim", "LABEL": "Dim picture", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Darkens the picture under the rings: 1 = only the rings and the shapes' black." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the beat rings. Animate it with the bpm; 0 = no beat." },
    { "NAME": "beatRings", "LABEL": "Beat rings", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "With a pulse: 0 = only the steady rings, 1 = only one bright ring launched on every beat, running out to the Reach." }
  ],
  "PASSES": [
    { "TARGET": "bufA" },
    { "TARGET": "bufB" },
    { "TARGET": "j0" },
    { "TARGET": "j1" }, { "TARGET": "j0" }, { "TARGET": "j1" }, { "TARGET": "j0" }, { "TARGET": "j1" },
    { "TARGET": "j0" }, { "TARGET": "j1" }, { "TARGET": "j0" }, { "TARGET": "j1" }, { "TARGET": "j0" },
    {}
  ],
  "DOC": [
    "The rings follow the true distance to the outline of the shapes, so they hug a profile or a raised hand and grow rounder further out, like ripples around a stone. They only light the space around the shapes; the picture stays as it is.",
    "",
    "## Tips",
    "",
    "- **Aura:** the defaults on a backlit figure.",
    "- **Sonar:** Color from color A, Spacing 60, Thickness 1.5, Dim picture 0.7, Glow 1.",
    "- **Heat waves:** Wobble 0.6, Spacing 14, Thickness 4, Glow 0.3, Amount 0.5.",
    "- **Shock waves on the beat:** Pulse speed on the bpm, Beat rings 1, Reach 500, Thickness 6.",
    "- **Contour map of the room:** Spacing 10, Thickness 1, Speed 0, Reach 1000, Color from rainbow.",
    "- If the rings start inside the figure or around the wrong things, adjust Level (or switch Rings around).",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 4 ms at 1080p. The distance field is computed by jump flooding at half resolution (up to ten passes); a larger Reach adds passes."
  ]
}*/

// Pass 0/1: the brightness, blurred (Smooth outline), sqrt-encoded -> bufB.r.
// Pass 2: seeds, on a half-resolution grid kept in the lower left quarter of the buffers:
//   every cell inside a shape stores its own coordinate -> j0.
// Pass 3..12: jump flooding, steps 512 .. 1 cells: each cell keeps the nearest seed among its 9
//   neighbours at the step distance. Coordinates are 16 bits per axis over two 8-bit channels
//   (x in r/g, y in b/a, +1 so 0 = no seed). Steps larger than the reach only copy.
// Pass 13: rings from the distance to the nearest seed (of the 4 nearest cells, in full
//   pixels), added to the picture. Half resolution makes the flooding 4 times cheaper.

float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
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
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

const int NL = 8;
float lumBlur(sampler2D img, vec2 dir, float r, bool fromInput) {
    vec2 uv = isf_FragNormCoord;
    float sigma = max(r, 0.3) * 0.5;
    float st = max(r, 0.3) / float(NL);
    float acc = 0.0, ws = 0.0;
    for (int i = -NL; i <= NL; i++) {
        float x = float(i) * st;
        float w = exp(-0.5 * x * x / (sigma * sigma));
        vec4 c = texture(img, uv + dir * x / RENDERSIZE);
        acc += (fromInput ? sqrt(luma(c.rgb) * c.a) : c.r) * w;
        ws += w;
    }
    return acc / ws;
}

vec4 enc(vec2 p) {
    vec2 q = p + 1.0;
    return vec4(floor(q.x / 256.0), mod(q.x, 256.0), floor(q.y / 256.0), mod(q.y, 256.0)) / 255.0;
}
// returns the seed's pixel coordinate, or x < 0 for none
vec2 dec(vec4 c) {
    vec4 b = floor(c * 255.0 + 0.5);
    return vec2(b.r * 256.0 + b.g, b.b * 256.0 + b.a) - 1.0;
}

void main() {
    float px = RENDERSIZE.y / 1080.0;
    vec2 uv = isf_FragNormCoord;

    if (PASSINDEX == 0) { gl_FragColor = vec4(vec3(lumBlur(inputImage, vec2(1.0, 0.0), smoothing * px, true)), 1.0); return; }
    if (PASSINDEX == 1) { gl_FragColor = vec4(vec3(lumBlur(bufA, vec2(0.0, 1.0), smoothing * px, false)), 1.0); return; }

    vec2 hres = ceil(RENDERSIZE * 0.5);
    if (PASSINDEX >= 2 && PASSINDEX < 13 && (gl_FragCoord.x > hres.x || gl_FragCoord.y > hres.y)) {
        gl_FragColor = vec4(0.0);
        return;
    }
    if (PASSINDEX == 2) {
        float l = texture(bufB, (floor(gl_FragCoord.xy) * 2.0 + 1.0) / RENDERSIZE).r;
        l *= l;
        bool inside = source == 0 ? l < level : l > level;
        gl_FragColor = inside ? enc(floor(gl_FragCoord.xy)) : vec4(0.0);
        return;
    }

    if (PASSINDEX < 13) {
        int k = PASSINDEX - 3;                       // 0..9
        float stp = exp2(float(9 - k));              // 512 .. 1
        bool fromJ0 = (k % 2) == 0;
        ivec2 me = ivec2(gl_FragCoord.xy);
        if (stp > reach * px * 0.75 + 2.0) {          // beyond the reach (in cells): only copy
            gl_FragColor = fromJ0 ? texelFetch(j0, me, 0) : texelFetch(j1, me, 0);
            return;
        }
        ivec2 sz = ivec2(hres);
        vec2 mf = vec2(me);
        vec4 best = vec4(0.0);
        float bd = 1e20;
        for (int i = 0; i < 9; i++) {
            ivec2 q = me + ivec2(i % 3 - 1, i / 3 - 1) * int(stp);
            if (q.x < 0 || q.y < 0 || q.x >= sz.x || q.y >= sz.y) continue;
            vec4 c = fromJ0 ? texelFetch(j0, q, 0) : texelFetch(j1, q, 0);
            vec2 s = dec(c);
            if (s.x < 0.0) continue;
            vec2 d = s - mf;
            float dd = dot(d, d);
            if (dd < bd) { bd = dd; best = c; }
        }
        gl_FragColor = best;
        return;
    }

    // ---- rings ----
    vec4 src = IMG_THIS_PIXEL(inputImage);
    vec2 me = gl_FragCoord.xy;
    // the nearest seed of the 4 nearest cells, in full pixels
    vec2 cb = floor(me * 0.5 - 0.5);
    vec2 s = vec2(-1.0);
    float bd = 1e20;
    for (int i = 0; i < 4; i++) {
        vec2 c = clamp(cb + vec2(float(i % 2), float(i / 2)), vec2(0.0), hres - 1.0);
        vec2 h = dec(texelFetch(j0, ivec2(c), 0));
        if (h.x < 0.0) continue;
        vec2 sf = h * 2.0 + 1.0;
        float dd = dot(sf - me, sf - me);
        if (dd < bd) { bd = dd; s = sf; }
    }
    float lme = texture(bufB, uv).r;
    lme *= lme;
    bool insideMe = source == 0 ? lme < level : lme > level;
    vec3 add = vec3(0.0);
    if (s.x >= 0.0 && !insideMe) {
        vec2 dv = me - s;
        float dist = length(dv);
        if (dist > 0.5) {
            float dd = dist / px;                                    // in pixels at 1080p
            if (wobble > 0.0) {
                vec2 a = vec2(RENDERSIZE.x / RENDERSIZE.y, 1.0);
                dd += wobble * spacing * 0.6 * (vnoise(uv * a * 5.0 + vec2(0.0, -TIME * 0.8)) - 0.5) * 2.0;
                dd += wobble * spacing * 0.25 * (vnoise(uv * a * 13.0 + vec2(TIME * 0.5, -TIME * 1.3)) - 0.5) * 2.0;
            }
            float fade = exp(-max(dd, 0.0) / max(reach, 1.0) * 2.0) * smoothstep(0.0, 4.0, dd);
            float th = thickness * 0.5;
            float aa = 0.7 / px;

            // steady rings
            float ph = dd / spacing - TIME * speed;
            float dr = abs(fract(ph + 0.5) - 0.5) * spacing;         // to the nearest ring center
            float ring = (1.0 - smoothstep(th - aa, th + aa, dr)) + glow * 0.5 * exp(-max(dr - th, 0.0) / (3.0 + th));
            float steady = ring * fade;

            // a ring launched on every beat
            float v = steady;
            if (pulseSpeed > 0.0 && beatRings > 0.0) {
                float age = fract(TIME * pulseSpeed);
                float rb = age * reach * 1.6;
                float db = abs(dd - rb);
                float th2 = th * 2.0 + 1.0;
                float br = (1.0 - smoothstep(th2 - aa, th2 + aa, db)) + glow * exp(-max(db - th2, 0.0) / (5.0 + th2));
                br *= 2.0 * (1.0 - age) * smoothstep(0.0, 4.0, dd);
                v = mix(steady, br, beatRings);
            }

            vec3 col;
            if (colorMode == 0) {
                vec2 dir = dv / dist;
                vec3 c = texture(inputImage, (s + dir * (smoothing * px + 6.0 * px)) / RENDERSIZE).rgb;
                c = max(mix(vec3(luma(c)), c, saturation), 0.0);
                col = c / max(max(c.r, max(c.g, c.b)), 0.2);
            } else if (colorMode == 1) {
                col = colorA.rgb;
            } else if (colorMode == 2) {
                col = mix(colorA.rgb, colorB.rgb, clamp(dd / max(reach, 1.0), 0.0, 1.0));
            } else {
                col = hue(dd / (spacing * 6.0) - TIME * speed / 6.0);
            }
            add = col * v * amount;
        }
    }

    vec3 base = src.rgb * src.a * (1.0 - dim);
    float addA = clamp(max(add.r, max(add.g, add.b)), 0.0, 1.0);
    float alpha = max(src.a, addA);
    vec3 rgb = (base + add) / max(alpha, 1e-4);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
