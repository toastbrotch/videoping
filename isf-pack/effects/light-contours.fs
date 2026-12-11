/*{
  "DESCRIPTION": "Light contours: fine glowing lines of equal brightness drawn over the picture, like a topographic map of the light. They wrap around glows, faces and shadows, crawl slowly through the brightness levels and can take the picture's colors, your colors or a map's rainbow, with thicker index lines and banded tints. The picture itself stays untouched.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "lines", "edges"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "amount", "LABEL": "Amount", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Brightness of the contour lines: 0 = off, 3 = blinding." },
    { "NAME": "levels", "LABEL": "Levels", "TYPE": "float", "DEFAULT": 14.0, "MIN": 2.0, "MAX": 80.0,
      "DESCRIPTION": "How many brightness steps get a line: 4 = a few calm outlines, 80 = dense engraving." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 1.2, "MIN": 0.3, "MAX": 10.0,
      "DESCRIPTION": "Width of the lines, in pixels at 1080p." },
    { "NAME": "smoothing", "LABEL": "Smoothing", "TYPE": "float", "DEFAULT": 4.0, "MIN": 0.5, "MAX": 40.0,
      "DESCRIPTION": "Smooths the picture before the contours are traced, in pixels at 1080p: small = nervous lines around every detail, large = long, flowing curves." },
    { "NAME": "speed", "LABEL": "Crawl", "TYPE": "float", "DEFAULT": 0.15, "MIN": -5.0, "MAX": 5.0,
      "DESCRIPTION": "The lines move through the brightness levels, in levels per second: positive towards the dark, negative towards the light, 0 = still." },
    { "NAME": "colorMode", "LABEL": "Color from", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["picture", "color A", "A to B", "map rainbow"],
      "DESCRIPTION": "picture = the color of the picture under the line, color A = one color, A to B = color A in the shadows to color B in the light, map rainbow = every level its own color, like a height map." },
    { "NAME": "colorA", "LABEL": "Color A", "TYPE": "color", "DEFAULT": [0.1, 0.85, 1.0, 1.0],
      "DESCRIPTION": "The line color for color A, and the shadow color for A to B." },
    { "NAME": "colorB", "LABEL": "Color B", "TYPE": "color", "DEFAULT": [1.0, 0.85, 0.3, 1.0],
      "DESCRIPTION": "The light color for A to B." },
    { "NAME": "saturation", "LABEL": "Saturation", "TYPE": "float", "DEFAULT": 1.3, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Color strength of the picture colors: 0 = white lines, 3 = pure color." },
    { "NAME": "where", "LABEL": "Shadows / lights", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Where the lines show: -1 = only in the shadows, 0 = everywhere, 1 = only in the light." },
    { "NAME": "indexLines", "LABEL": "Index lines", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Every 5th line thicker and brighter, as on a map." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Soft light around the lines." },
    { "NAME": "bands", "LABEL": "Band tint", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Tints every other band between the lines in the line color, like the layers of a height map." },
    { "NAME": "dim", "LABEL": "Dim picture", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Darkens the picture under the lines: 1 = only the contours on black." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): on every beat a bright wave runs from the light into the shadows. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Strength of the beat wave." }
  ],
  "PASSES": [
    { "TARGET": "bufA" },
    {}
  ],
  "DOC": [
    "Traces lines of equal brightness, like the height lines of a map, but for light: they circle a lamp, follow the falloff of a glow and wrap around faces and bodies, so the light in the picture gets a shape. Lines only appear where the brightness changes; flat areas stay clean.",
    "",
    "## Tips",
    "",
    "- **Engraving:** Levels 40, Line width 0.8, Color from picture, Glow 0.",
    "- **Height map of the light:** Color from map rainbow, Band tint 0.3, Index lines 1, Dim picture 0.5.",
    "- **Thermal scan:** Color from A to B, Levels 20, Crawl 1, Dim picture 0.8.",
    "- **Halos around lights:** Shadows / lights 0.8, Smoothing 12, Glow 1.",
    "- **On the beat:** Pulse speed on the bpm, Pump 1.5.",
    "- Pairs with neon rim and aura rings: rims on the figures, contours in the light.",
    "- Square contours in the shadows are the compression blocks of the source: raise Smoothing.",
    "",
    "## Speed",
    "",
    "Light on a laptop GPU: about 1.5 ms at 1080p (two passes); Smoothing does not change the cost."
  ]
}*/

// Pass 0: brightness (sqrt, more room for the shadows), blurred horizontally -> bufA.
// Pass 1: the vertical blur is done right here, so the 8-bit steps of bufA average out and the
//   contours stay smooth. Line = where the scaled brightness crosses a whole number; its width in
//   pixels comes from the screen-space derivative, so lines are even and anti-aliased.

const int NB = 8;

float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

float blurAlong(sampler2D img, vec2 dir, float r, bool fromInput) {
    vec2 uv = isf_FragNormCoord;
    float sigma = max(r, 0.3) * 0.5;
    float st = max(r, 0.3) / float(NB);
    float acc = 0.0, ws = 0.0;
    for (int i = -NB; i <= NB; i++) {
        float x = float(i) * st;
        float w = exp(-0.5 * x * x / (sigma * sigma));
        vec4 c = texture(img, uv + dir * x / RENDERSIZE);
        acc += (fromInput ? sqrt(luma(c.rgb) * c.a) : c.r) * w;
        ws += w;
    }
    return acc / ws;
}

void main() {
    float px = RENDERSIZE.y / 1080.0;
    float r = smoothing * px;
    if (PASSINDEX == 0) { gl_FragColor = vec4(vec3(blurAlong(inputImage, vec2(1.0, 0.0), r, true)), 1.0); return; }

    vec4 src = IMG_THIS_PIXEL(inputImage);
    float L = blurAlong(bufA, vec2(0.0, 1.0), r, false);      // sqrt brightness, smooth
    float v = L * levels + TIME * speed;
    vec2 dv = vec2(dFdx(v), dFdy(v));
    float g = length(dv);                                      // levels per pixel

    float k = floor(v + 0.5);                                  // the nearest level
    bool idx = mod(k, 5.0) < 0.5;
    float lw = lineWidth * px * (idx ? 1.0 + 1.2 * indexLines : 1.0) * 0.5;
    float dpx = abs(v - k) / max(g, 1e-5);                     // distance to the line, pixels
    float line = 1.0 - smoothstep(lw - 0.6, lw + 0.6, dpx);
    line += glow * 0.5 * exp(-max(dpx - lw, 0.0) / (2.0 + 3.0 * px));
    // no lines where the brightness is flat (they would smear over whole areas)
    line *= smoothstep(0.0, 0.004, g) * smoothstep(0.0, 1.0, 1.0 / max(g, 1e-5) - 0.5);
    line *= idx ? 1.0 + 0.6 * indexLines : 1.0;

    float Llin = L * L;
    float wgt = where < 0.0 ? mix(1.0, 1.0 - smoothstep(0.05, 0.5, Llin), -where)
                            : mix(1.0, smoothstep(0.05, 0.6, Llin), where);

    float mul = amount * wgt;
    if (pulseSpeed > 0.0) {
        // a wave running from the light into the shadows on every beat
        float age = fract(TIME * pulseSpeed);
        float front = 1.0 - age;                               // brightness of the wave front
        mul *= 1.0 + pump * 2.0 * exp(-abs(L - front) * 12.0) * (1.0 - age);
    }

    vec3 col;
    if (colorMode == 0) {
        vec3 c = max(mix(vec3(luma(src.rgb)), src.rgb, saturation), 0.0);
        col = c / max(max(c.r, max(c.g, c.b)), 0.25);
    } else if (colorMode == 1) {
        col = colorA.rgb;
    } else if (colorMode == 2) {
        col = mix(colorA.rgb, colorB.rgb, smoothstep(0.1, 0.9, L));
    } else {
        col = hue(0.7 - k / max(levels, 1.0) * 0.8);
    }

    vec3 add = col * line * mul;
    if (bands > 0.0 && mod(floor(v), 2.0) < 0.5) add += col * bands * 0.25 * wgt * smoothstep(0.0, 0.004, g);

    vec3 base = src.rgb * src.a * (1.0 - dim);
    float addA = clamp(max(add.r, max(add.g, add.b)), 0.0, 1.0);
    float alpha = max(src.a, addA);
    vec3 rgb = (base + add) / max(alpha, 1e-4);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
