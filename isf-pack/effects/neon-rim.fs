/*{
  "DESCRIPTION": "Neon rim light: finds the outlines in the picture, above all of dark shapes against light (silhouettes against a backlight), and draws a crisp glowing neon line exactly on them, in the color of the light behind, in your colors or two-sided like film rim lighting, with a soft bloom, light scans along the edges and neon flicker. The picture itself stays untouched.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "glow", "edges"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "amount", "LABEL": "Amount", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Brightness of the neon lines and their glow: 0 = off, 3 = blinding." },
    { "NAME": "colorMode", "LABEL": "Color from", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["backlight", "color A", "two-sided", "rainbow"],
      "DESCRIPTION": "backlight = the color of the light behind the edge, color A = one color, two-sided = color A on edges lit from the left, color B from the right (film rim lighting), rainbow = the color turns with the edge direction." },
    { "NAME": "colorA", "LABEL": "Color A", "TYPE": "color", "DEFAULT": [0.1, 0.85, 1.0, 1.0],
      "DESCRIPTION": "The line color for color A and the left side of two-sided." },
    { "NAME": "colorB", "LABEL": "Color B", "TYPE": "color", "DEFAULT": [1.0, 0.15, 0.6, 1.0],
      "DESCRIPTION": "The right side of two-sided." },
    { "NAME": "saturation", "LABEL": "Saturation", "TYPE": "float", "DEFAULT": 1.4, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Color strength of the backlight color: 0 = white neon, 1 = as in the picture, 3 = pure color." },
    { "NAME": "threshold", "LABEL": "Threshold", "TYPE": "float", "DEFAULT": 0.12, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How strong an edge must be to light up: low = every edge, high = only hard contrasts." },
    { "NAME": "detail", "LABEL": "Edge scale", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.5, "MAX": 30.0,
      "DESCRIPTION": "Size of the details that count, in pixels at 1080p: 1 = every hair and texture, 10 = only the big outlines, smooth and calm." },
    { "NAME": "silhouette", "LABEL": "Silhouettes only", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Keep only edges where one side is dark: 0 = all edges, 1 = only the outlines of dark shapes." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.5, "MAX": 12.0,
      "DESCRIPTION": "Width of the neon line, in pixels at 1080p." },
    { "NAME": "whiteCore", "LABEL": "White core", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The middle of the line burns white, as in a real neon tube." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Strength of the bloom around the lines." },
    { "NAME": "glowSize", "LABEL": "Glow size", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How far the bloom spreads: 0 = tight, 1 = a wide haze." },
    { "NAME": "dim", "LABEL": "Dim picture", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Darkens the picture under the lines: 1 = only the neon lines on black." },
    { "NAME": "scan", "LABEL": "Scan", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Bands of light sweep over the picture and light up the edges they pass: 0 = steady, 1 = only the bands." },
    { "NAME": "scanDir", "LABEL": "Scan direction", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["down", "up", "sideways", "from the middle"],
      "DESCRIPTION": "Where the scan bands run." },
    { "NAME": "scanSpeed", "LABEL": "Scan speed", "TYPE": "float", "DEFAULT": 0.5, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "Bands per second; negative reverses them. Put it on the bpm to sweep on the beat." },
    { "NAME": "flicker", "LABEL": "Flicker", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Neon tubes that flicker and drop out, area by area." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm) for the pump. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "The lines flash brighter on every beat." },
    { "NAME": "inset", "LABEL": "Inset", "TYPE": "float", "DEFAULT": 2.0, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "Moves the line off the edge, in pixels at 1080p: positive = into the dark side (rim light on the figure, visible against a bright background), 0 = on the edge, negative = into the light." }
  ],
  "PASSES": [
    { "TARGET": "bufA" },
    { "TARGET": "bufB" },
    { "TARGET": "lineBuf" },
    { "TARGET": "bufA" },
    { "TARGET": "bufB" },
    {}
  ],
  "DOC": [
    "Made for backlit scenes: a dark figure against light gets a glowing outline in the color of that light, as if a neon tube traced it. The lines sit exactly on the edges (found at sub-pixel precision on a smoothed picture), so nothing in the picture moves or warps; the effect only adds light.",
    "",
    "## Tips",
    "",
    "- **Backlit silhouette:** the defaults; raise Edge scale for calmer, smoother outlines.",
    "- **Film rim light:** Color from two-sided, Saturation 1, Glow 0.6.",
    "- **Neon drawing:** Dim picture 0.9, Silhouettes only 0, White core 0.8, Glow 1.5.",
    "- **Scanner:** Scan 0.8, Scan direction down, Scan speed on the bpm.",
    "- **Broken sign:** Color A, Flicker 0.6.",
    "- **Inset** moves the line into the dark side, so it shows on the figure even where the backlight is as bright as the line; 0 puts it exactly on the edge.",
    "- On a picture without dark shapes, set Silhouettes only to 0.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 3.7 ms at 1080p (six passes: smoothing, edges, bloom); Glow size does not change the cost."
  ]
}*/

// Pass 0/1: the brightness, blurred (Edge scale) -> bufB.r.
// Pass 2: the edges. The gradient of the blurred brightness, normalized to the edge contrast;
//   the line sits on the ridge of its magnitude across the edge, found by a parabola through
//   three samples (sub-pixel, any width). The color comes from the bright side. -> lineBuf
//   (premultiplied: rgb = color * coverage, a = coverage).
// Pass 3/4: the bloom, a wide blur of the lines, stored as sqrt for more precision in the faint
//   tail of the 8-bit buffers -> bufB.
// Pass 5: picture + lines + bloom.

const int NL = 8;    // taps per side, brightness blur
const int NG = 12;   // taps per side, bloom

float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float lumBlur(sampler2D img, vec2 dir, float r, bool fromInput) {
    vec2 uv = isf_FragNormCoord;
    float sigma = max(r, 0.3) * 0.5;
    float st = max(r, 0.3) / float(NL);
    float acc = 0.0, ws = 0.0;
    for (int i = -NL; i <= NL; i++) {
        float x = float(i) * st;
        float w = exp(-0.5 * x * x / (sigma * sigma));
        vec4 c = texture(img, uv + dir * x / RENDERSIZE);
        acc += (fromInput ? sqrt(luma(c.rgb) * c.a) : c.r) * w;   // sqrt: more room for the dark side
        ws += w;
    }
    return acc / ws;
}

vec3 glowBlur(sampler2D img, vec2 dir, float r, bool fromLines) {
    vec2 uv = isf_FragNormCoord;
    float sigma = r * 0.5;
    float st = r / float(NG);
    vec3 acc = vec3(0.0); float ws = 0.0;
    for (int i = -NG; i <= NG; i++) {
        float x = float(i) * st;
        float w = exp(-0.5 * x * x / (sigma * sigma));
        vec3 c = texture(img, uv + dir * x / RENDERSIZE).rgb;
        acc += (fromLines ? c : c * c) * w;
        ws += w;
    }
    return acc / ws;
}

float L(vec2 uv) { return texture(bufB, uv).r; }
vec2 gradAt(vec2 uv) {
    vec2 e = 1.0 / RENDERSIZE;
    return vec2(L(uv + vec2(e.x, 0.0)) - L(uv - vec2(e.x, 0.0)), L(uv + vec2(0.0, e.y)) - L(uv - vec2(0.0, e.y))) * 0.5;
}

vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

void main() {
    float px = RENDERSIZE.y / 1080.0;
    float r = detail * px;
    float gr = (8.0 + glowSize * 140.0) * px;
    vec2 uv = isf_FragNormCoord;

    if (PASSINDEX == 0) { gl_FragColor = vec4(vec3(lumBlur(inputImage, vec2(1.0, 0.0), r, true)), 1.0); return; }
    if (PASSINDEX == 1) { gl_FragColor = vec4(vec3(lumBlur(bufA, vec2(0.0, 1.0), r, false)), 1.0); return; }

    if (PASSINDEX == 2) {
        float sigma = max(r, 0.3) * 0.5;
        float norm = 2.5 * max(sigma, 0.7);             // gradient per pixel -> edge contrast
        float lw = lineWidth * px;
        float ins = inset * px;
        // the direction to the edge, from a difference wide enough to reach it from the inset
        float wd = abs(ins) + 1.0;
        vec2 e = wd / RENDERSIZE;
        vec2 gw = vec2(L(uv + vec2(e.x, 0.0)) - L(uv - vec2(e.x, 0.0)), L(uv + vec2(0.0, e.y)) - L(uv - vec2(0.0, e.y)));
        if (length(gw) < 1e-5) { gl_FragColor = vec4(0.0); return; }
        vec2 n = normalize(gw);                         // towards the bright side
        // where the edge should be if this pixel is on the line: the inset towards the light
        uv += n * ins / RENDERSIZE;
        vec2 g = gradAt(uv);
        float m0 = length(g);
        if (m0 * norm < threshold * 0.5 || m0 < 1e-5) { gl_FragColor = vec4(0.0); return; }
        if (dot(g, n) <= 0.0) { gl_FragColor = vec4(0.0); return; }
        n = g / m0;
        float s = max(1.0, lw * 0.5 + 0.5);             // sample spacing across the edge, px
        vec2 ns = n * s / RENDERSIZE;
        float mp = length(gradAt(uv + ns));
        float mm = length(gradAt(uv - ns));
        float den = mm - 2.0 * m0 + mp;
        if (den >= 0.0) { gl_FragColor = vec4(0.0); return; }   // not near a ridge
        float o = 0.5 * (mm - mp) / den;                // ridge offset, in units of s
        if (abs(o) > 1.5) { gl_FragColor = vec4(0.0); return; }
        float dist = abs(o) * s;
        float peak = (m0 - 0.25 * (mm - mp) * o) * norm;
        float strength = smoothstep(threshold, threshold + 0.08, peak);

        // silhouettes: the dark side must be dark (bufB holds sqrt of the brightness)
        float off = 2.0 * sigma + lw + 3.0 * px;
        float darkSide = L(uv - n * off / RENDERSIZE);
        darkSide *= darkSide;
        strength *= mix(1.0, 1.0 - smoothstep(0.03, 0.25, darkSide), silhouette);

        float cov = (1.0 - smoothstep(lw * 0.5 - 0.5, lw * 0.5 + 0.5, dist)) * strength;
        if (cov <= 0.0) { gl_FragColor = vec4(0.0); return; }

        vec3 col;
        if (colorMode == 0) {
            vec3 c = texture(inputImage, uv + n * (off + 2.0 * px) / RENDERSIZE).rgb;
            c = max(mix(vec3(luma(c)), c, saturation), 0.0);
            col = c / max(max(c.r, max(c.g, c.b)), 0.2);
        } else if (colorMode == 1) {
            col = colorA.rgb;
        } else if (colorMode == 2) {
            col = mix(colorA.rgb, colorB.rgb, smoothstep(-0.4, 0.4, -n.x));
        } else {
            col = hue(atan(n.y, n.x) / 6.28318 + TIME * 0.05);
        }
        float core = (1.0 - smoothstep(0.0, max(lw * 0.3, 0.6), dist)) * whiteCore;
        col = mix(col, vec3(1.0), core);
        gl_FragColor = vec4(col * cov, cov);
        return;
    }

    if (PASSINDEX == 3) { gl_FragColor = vec4(sqrt(glowBlur(lineBuf, vec2(1.0, 0.0), gr, true)), 1.0); return; }
    if (PASSINDEX == 4) { gl_FragColor = vec4(sqrt(glowBlur(bufA, vec2(0.0, 1.0), gr, false)), 1.0); return; }

    // ---- composite ----
    vec4 src = IMG_THIS_PIXEL(inputImage);
    vec4 line = IMG_THIS_PIXEL(lineBuf);
    vec3 bloom = IMG_THIS_PIXEL(bufB).rgb;
    bloom *= bloom;

    float mul = amount;
    if (pulseSpeed > 0.0) mul *= 1.0 + pump * pow(1.0 - fract(TIME * pulseSpeed), 3.0);
    if (scan > 0.0) {
        vec2 a = vec2(RENDERSIZE.x / RENDERSIZE.y, 1.0);
        float c = scanDir == 0 ? 1.0 - uv.y : scanDir == 1 ? uv.y : scanDir == 2 ? uv.x : length((uv - 0.5) * a) * 1.2;
        float b = pow(0.5 + 0.5 * cos(6.28318 * (c * 1.5 - TIME * scanSpeed)), 10.0);
        mul *= mix(1.0, 0.1 + 2.5 * b, scan);
    }
    if (flicker > 0.0) {
        float f = hash21(floor(uv * vec2(4.0, 3.0)) + floor(TIME * 18.0) * 0.37);
        float f2 = hash21(floor(uv * vec2(4.0, 3.0)) + floor(TIME * 1.3) * 0.71);
        if (f2 < flicker * 0.4) mul *= f < 0.5 ? 0.05 : 0.6 + 0.4 * f;   // a failing tube
    }

    vec3 add = (line.rgb + bloom * glow * 1.6) * mul;
    vec3 base = src.rgb * src.a * (1.0 - dim);
    float addA = clamp(max(line.a * mul, max(add.r, max(add.g, add.b))), 0.0, 1.0);
    float alpha = max(src.a, addA);
    vec3 rgb = (base + add) / max(alpha, 1e-4);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
