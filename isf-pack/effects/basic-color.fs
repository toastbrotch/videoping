/*{
  "DESCRIPTION": "The color tools of a grading app in one effect: looks with one click (film, teal & orange, bleach bypass, cross process, night vision, faded Polaroid, cold blue, golden hour), levels, white balance, shadows / mids / highlights with their own tint, vibrance, S-curve and fade, split toning, black & white with color filters and toning, and channel swaps. Natural at the defaults; the picture's alpha stays.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "color", "utility"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "look", "LABEL": "Look", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6, 7, 8], "LABELS": ["none", "film", "teal & orange", "bleach bypass", "cross process", "night vision", "faded Polaroid", "cold blue", "golden hour"],
      "DESCRIPTION": "A finished grade with one click, applied after the sliders below." },
    { "NAME": "lookAmount", "LABEL": "Look strength", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much of the look: 0 = none, 1 = full." },
    { "NAME": "blackIn", "LABEL": "Black point", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 0.9,
      "DESCRIPTION": "Levels: everything this dark or darker becomes black (crushes the shadows)." },
    { "NAME": "whiteIn", "LABEL": "White point", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.1, "MAX": 1.0,
      "DESCRIPTION": "Levels: everything this bright or brighter becomes white." },
    { "NAME": "blackOut", "LABEL": "Black level", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Levels: how bright black becomes; above 0 gives matte, faded blacks." },
    { "NAME": "whiteOut", "LABEL": "White level", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Levels: how bright white becomes; below 1 caps the highlights." },
    { "NAME": "temperature", "LABEL": "Temperature", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "White balance: negative = cooler (blue), positive = warmer (orange)." },
    { "NAME": "tint", "LABEL": "Tint", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "White balance: negative = greener, positive = more magenta." },
    { "NAME": "shadows", "LABEL": "Shadows", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Brightness of the dark parts (lift): positive opens the shadows, negative deepens them." },
    { "NAME": "shadowsColor", "LABEL": "Shadows color", "TYPE": "color", "DEFAULT": [1.0, 1.0, 1.0, 1.0],
      "DESCRIPTION": "Tints the dark parts towards this color; white or gray = no tint, the stronger the color the stronger the tint." },
    { "NAME": "mids", "LABEL": "Midtones", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Brightness of the middle tones (gamma), keeping black and white." },
    { "NAME": "midsColor", "LABEL": "Midtones color", "TYPE": "color", "DEFAULT": [1.0, 1.0, 1.0, 1.0],
      "DESCRIPTION": "Tints the middle tones; white or gray = no tint." },
    { "NAME": "highlights", "LABEL": "Highlights", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Brightness of the light parts (gain): negative brings back burnt-out highlights, positive makes them glow." },
    { "NAME": "highlightsColor", "LABEL": "Highlights color", "TYPE": "color", "DEFAULT": [1.0, 1.0, 1.0, 1.0],
      "DESCRIPTION": "Tints the light parts; white or gray = no tint." },
    { "NAME": "vibrance", "LABEL": "Vibrance", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Saturates the dull colors and leaves the strong ones (and skin) mostly alone; gentler than saturation. Negative mutes." },
    { "NAME": "curve", "LABEL": "S-curve", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Contrast as a film curve: positive = punchy, with soft ends instead of hard clipping; negative = flat." },
    { "NAME": "fade", "LABEL": "Fade", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Lifts the blacks and lowers the whites like an old, faded print." },
    { "NAME": "splitAmount", "LABEL": "Split toning", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One color in the shadows, another in the light: 0 = off." },
    { "NAME": "splitShadows", "LABEL": "Split: shadows", "TYPE": "color", "DEFAULT": [0.0, 0.55, 0.65, 1.0],
      "DESCRIPTION": "The color of the shadows for split toning." },
    { "NAME": "splitHighlights", "LABEL": "Split: light", "TYPE": "color", "DEFAULT": [1.0, 0.6, 0.25, 1.0],
      "DESCRIPTION": "The color of the light parts for split toning." },
    { "NAME": "splitBalance", "LABEL": "Split balance", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Where the split between the two colors lies: negative = more of the light color, positive = more of the shadow color." },
    { "NAME": "bw", "LABEL": "Black & white", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Takes the color out: 1 = black and white, through the filter below." },
    { "NAME": "bwFilter", "LABEL": "B&W filter", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["none", "red", "orange", "yellow", "green", "blue"],
      "DESCRIPTION": "Like a color filter on a black-and-white camera: red = dark skies and bright skin, green = bright leaves, blue = dark reds and a moody look." },
    { "NAME": "toneAmount", "LABEL": "Toning", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Colors the picture in one color, keeping its brightness (sepia by default): 0 = off." },
    { "NAME": "toneColor", "LABEL": "Toning color", "TYPE": "color", "DEFAULT": [0.94, 0.78, 0.55, 1.0],
      "DESCRIPTION": "The color for toning." },
    { "NAME": "channels", "LABEL": "Channels", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6, 7, 8], "LABELS": ["normal", "swap red / blue", "swap red / green", "swap green / blue", "rotate R>G>B", "rotate R>B>G", "only red", "only green", "only blue"],
      "DESCRIPTION": "Swaps or rotates the red, green and blue channels (alien colors), or shows one channel alone in gray." },
    { "NAME": "amount", "LABEL": "Amount", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Mixes the whole grade with the original picture: 0 = original, 1 = graded." }
  ],
  "DOC": [
    "The everyday color tools in one place. Brightness, contrast, saturation, hue and exposure are in **color adjust**; this effect has the rest, in the order a colorist works: levels, white balance, shadows / mids / highlights, vibrance, curve and fade, split toning, black & white and toning, channels, then the look.",
    "",
    "## Tips",
    "",
    "- **A quick grade:** pick a Look and set its strength; fine-tune with the sliders.",
    "- **Fix a cold or warm camera:** Temperature and Tint.",
    "- **Matte film blacks:** Black level 0.06, S-curve 0.4, Fade 0.2.",
    "- **Blockbuster:** Split toning 0.6 (teal and orange are the defaults), S-curve 0.3, Vibrance 0.3.",
    "- **Classic black and white:** Black & white 1, B&W filter red, S-curve 0.3; for old photos add Toning 0.6.",
    "- **Alien colors:** Channels swap red / blue.",
    "- **Washed-out projector at a venue:** Black point 0.05, S-curve 0.3, Vibrance 0.3.",
    "- Amount on a fader crossfades between the plain and the graded picture."
  ]
}*/

// Per-pixel color math, in the order a colorist works; the alpha stays as it is.

float luma(vec3 c) { return dot(c, vec3(0.299, 0.587, 0.114)); }
vec3 chroma(vec3 c) { return c - luma(c); }                      // a color's tint direction
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
vec3 sCurve(vec3 c, float k) {                                   // k > 0 punchy, k < 0 flat
    vec3 s = c * c * (3.0 - 2.0 * c);
    return k >= 0.0 ? mix(c, s, k) : mix(c, 0.5 + (c - 0.5) * 0.55, -k);
}
vec3 satMix(vec3 c, float s) { return mix(vec3(luma(c)), c, s); }

vec3 applyLook(vec3 c, int lk) {
    float L = luma(c);
    float ws = 1.0 - smoothstep(0.0, 0.6, L), wh = smoothstep(0.4, 1.0, L);
    if (lk == 1) {        // film: soft S, lifted blacks, teal-green shadows, warm light
        c = sCurve(c, 0.45);
        c += vec3(-0.03, 0.02, 0.03) * ws + vec3(0.05, 0.02, -0.04) * wh;
        c = 0.03 + c * 0.95;
        c = satMix(c, 0.9);
    } else if (lk == 2) { // teal & orange
        c += vec3(-0.1, 0.03, 0.1) * ws + vec3(0.12, 0.03, -0.1) * wh;
        c = sCurve(c, 0.35);
        c = satMix(c, 1.15);
    } else if (lk == 3) { // bleach bypass: silver retained, low saturation, high contrast
        vec3 g = vec3(L);
        vec3 ov = mix(2.0 * c * g, 1.0 - 2.0 * (1.0 - c) * (1.0 - g), step(0.5, g));
        c = mix(c, ov, 0.75);
        c = satMix(c, 0.45);
    } else if (lk == 4) { // cross process: per-channel curves, yellow-green light, blue shadows
        c.r = smoothstep(0.05, 0.95, c.r);
        c.g = mix(c.g, c.g * c.g * (3.0 - 2.0 * c.g), 0.7) * 1.05;
        c.b = 0.1 + c.b * 0.75;
        c = satMix(c, 1.2);
    } else if (lk == 5) { // night vision: green phosphor, grain
        float g = pow(clamp(L * 1.1, 0.0, 1.0), 0.9);
        vec2 q = gl_FragCoord.xy / RENDERSIZE - 0.5;
        g *= 1.0 - smoothstep(0.35, 0.75, length(q * vec2(RENDERSIZE.x / RENDERSIZE.y, 1.0)));   // the scope's dark edge
        g += (hash21(gl_FragCoord.xy + fract(TIME * 7.0) * 100.0) - 0.5) * 0.12;
        c = vec3(0.15, 1.0, 0.25) * g + vec3(0.0, 0.03, 0.0);
    } else if (lk == 6) { // faded Polaroid: low contrast, matte, warm-magenta shadows, cyan light
        c = sCurve(c, -0.35);
        c = 0.08 + c * 0.85;
        c += vec3(0.04, -0.01, 0.03) * ws + vec3(-0.02, 0.01, 0.03) * wh;
        c = satMix(c, 0.75);
    } else if (lk == 7) { // cold blue
        c *= vec3(0.85, 0.97, 1.15);
        c += vec3(-0.02, 0.0, 0.05) * ws;
        c = satMix(c, 0.7);
        c = sCurve(c, 0.2);
    } else if (lk == 8) { // golden hour: warm, glowing light, soft contrast
        c *= vec3(1.12, 1.0, 0.8);
        c += vec3(0.08, 0.04, -0.02) * wh;
        c = sCurve(c, 0.15);
        c = satMix(c, 1.15);
    }
    return c;
}

void main() {
    vec4 src = IMG_THIS_PIXEL(inputImage);
    vec3 c = src.rgb;

    // levels
    c = clamp((c - blackIn) / max(whiteIn - blackIn, 0.01), 0.0, 1.0);
    c = blackOut + c * (whiteOut - blackOut);

    // white balance
    c *= vec3(1.0 + 0.3 * temperature, 1.0 - 0.25 * tint, 1.0 - 0.3 * temperature);
    c.rb *= 1.0 + 0.1 * tint;

    // shadows / mids / highlights: brightness and tint
    float L = clamp(luma(c), 0.0, 1.0);
    float ws = (1.0 - L) * (1.0 - L), wh = L * L, wm = 1.0 - ws - wh;
    c += shadows * 0.35 * ws;
    c = pow(max(c, 0.0), vec3(exp2(-mids * 1.2)));
    c += highlights * 0.4 * wh;
    c += chroma(shadowsColor.rgb) * ws * 0.5 + chroma(midsColor.rgb) * wm * 0.5 + chroma(highlightsColor.rgb) * wh * 0.5;
    c = max(c, 0.0);

    // vibrance: more for dull colors
    float sat = max(c.r, max(c.g, c.b)) - min(c.r, min(c.g, c.b));
    c = satMix(c, 1.0 + vibrance * (vibrance > 0.0 ? 1.5 * (1.0 - sat) : 1.0));

    // curve and fade
    c = sCurve(clamp(c, 0.0, 1.0), curve);
    c = fade * 0.2 + c * (1.0 - fade * 0.35);

    // split toning
    if (splitAmount > 0.0) {
        float l2 = luma(c) - splitBalance * 0.3;
        float s2 = 1.0 - smoothstep(0.1, 0.7, l2), h2 = smoothstep(0.3, 0.9, l2);
        c += (chroma(splitShadows.rgb) * s2 + chroma(splitHighlights.rgb) * h2) * splitAmount * 0.6;
    }

    // black & white through a filter, toning
    if (bw > 0.0) {
        vec3 fw = bwFilter == 1 ? vec3(0.8, 0.2, 0.0) : bwFilter == 2 ? vec3(0.6, 0.35, 0.05)
                : bwFilter == 3 ? vec3(0.45, 0.5, 0.05) : bwFilter == 4 ? vec3(0.2, 0.7, 0.1)
                : bwFilter == 5 ? vec3(0.1, 0.2, 0.7) : vec3(0.299, 0.587, 0.114);
        c = mix(c, vec3(dot(max(c, 0.0), fw)), bw);
    }
    if (toneAmount > 0.0) {
        vec3 tc = toneColor.rgb / max(luma(toneColor.rgb), 0.05);
        c = mix(c, luma(c) * tc, toneAmount);
    }

    // channels
    if (channels == 1) c = c.bgr;
    else if (channels == 2) c = c.grb;
    else if (channels == 3) c = c.rbg;
    else if (channels == 4) c = c.brg;
    else if (channels == 5) c = c.gbr;
    else if (channels == 6) c = vec3(c.r);
    else if (channels == 7) c = vec3(c.g);
    else if (channels == 8) c = vec3(c.b);

    // the look
    if (look > 0 && lookAmount > 0.0) c = mix(c, applyLook(clamp(c, 0.0, 1.0), look), lookAmount);

    c = mix(src.rgb, clamp(c, 0.0, 1.0), amount);
    gl_FragColor = vec4(c, src.a);
}
