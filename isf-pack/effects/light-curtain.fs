/*{
  "DESCRIPTION": "The picture on a curtain of thin vertical light bars, like an LED strip wall: where the input is dark the bars glow, where it is bright the picture shows through them. Rows of the picture slip sideways into jagged edges, a gradient tints it from top to bottom, and the bars sparkle.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "glitch"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "bars", "LABEL": "Bars", "TYPE": "float", "DEFAULT": 80.0, "MIN": 4.0, "MAX": 400.0,
      "DESCRIPTION": "How many vertical bars across the picture." },
    { "NAME": "barWidth", "LABEL": "Bar width", "TYPE": "float", "DEFAULT": 0.55, "MIN": 0.05, "MAX": 1.0,
      "DESCRIPTION": "How much of each bar is lit: low = thin lines with wide gaps, 1 = no gaps." },
    { "NAME": "curtain", "LABEL": "Curtain light", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How bright the bars glow where the input is dark. 0 = only the picture, on bars." },
    { "NAME": "keyLevel", "LABEL": "Picture from", "TYPE": "float", "DEFAULT": 0.12, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Brightness from which the picture replaces the curtain light: low = even dim parts show, high = only the brightest." },
    { "NAME": "invertKey", "LABEL": "Dark parts show", "TYPE": "bool", "DEFAULT": false,
      "DESCRIPTION": "Swaps it: the curtain glows where the input is bright, and the dark parts of the picture show." },
    { "NAME": "lineShift", "LABEL": "Line slip", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Rows of the picture slip sideways: jagged, torn edges. 0 = clean." },
    { "NAME": "lineHeight", "LABEL": "Line height (px)", "TYPE": "float", "DEFAULT": 6.0, "MIN": 1.0, "MAX": 80.0,
      "DESCRIPTION": "Height of the rows that slip together." },
    { "NAME": "slipSpeed", "LABEL": "Slip speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "How often the rows jump to a new position. 0 = frozen." },
    { "NAME": "barDrift", "LABEL": "Bar drift", "TYPE": "float", "DEFAULT": 0.0, "MIN": -2.0, "MAX": 2.0,
      "DESCRIPTION": "Moves the bars sideways (and the gaps with them); 0 = still." },
    { "NAME": "tint", "LABEL": "Gradient", "TYPE": "float", "DEFAULT": 0.75, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How strongly the top-to-bottom gradient colors everything. 0 = the input's own colors, white bars." },
    { "NAME": "colorTop", "LABEL": "Color top", "TYPE": "color", "DEFAULT": [0.35, 0.95, 0.95, 1.0],
      "DESCRIPTION": "The gradient's color at the top." },
    { "NAME": "colorBottom", "LABEL": "Color bottom", "TYPE": "color", "DEFAULT": [0.95, 0.35, 0.9, 1.0],
      "DESCRIPTION": "The gradient's color at the bottom." },
    { "NAME": "sparkle", "LABEL": "Sparkle", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glittering LED dots on the bars, fresh every frame." },
    { "NAME": "gapLight", "LABEL": "Gap shows picture", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much of the curtain's gaps show the picture where there is no picture key: 0 = black gaps." },
    { "NAME": "barsOver", "LABEL": "Bars over picture", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much the gaps between the bars cut the picture too: 0 = the picture is solid in front of the curtain, 1 = the picture only on the bars." },
    { "NAME": "keyBy", "LABEL": "Key by", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["brightness", "transparency"],
      "DESCRIPTION": "What decides where the picture replaces the curtain: its brightness, or its transparency (the curtain only where the input is transparent: dark parts of an object stay picture)." }
  ],
  "DOC": [
    "Made for objects on a black background (a generator like **sliced object**, a keyed clip): the background becomes a wall of glowing bars, the object shows through them, cut into lines.",
    "",
    "## Tips",
    "",
    "- **An object in front of the curtain:** a generator with Background 0 (e.g. **sliced object**), Key by transparency: the whole object shows, also its dark lines, the curtain glows around it.",
    "- **Plain LED wall:** Curtain light 0, Line slip 0, Gradient 0: the clip on thin vertical lines.",
    "- **Torn signal:** Line slip 0.8, Line height 2, Slip speed 4.",
    "- Map **Line slip** to a knob and push it on the drops.",
    "- The gaps are transparent where there is no picture: with mix type A the layer below shows between the bars."
  ]
}*/

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

void main() {
    vec2 uv = isf_FragNormCoord;
    vec2 px = gl_FragCoord.xy;
    // rows slip sideways: each row of lineHeight pixels gets its own offset, new every step
    float row = floor(px.y / max(lineHeight, 1.0));
    float slipStep = floor(TIME * slipSpeed * 8.0);
    float r1 = hash12(vec2(row, slipStep)) - 0.5;
    float r2 = hash12(vec2(row * 0.37, floor(slipStep * 0.25))) - 0.5;
    // mostly small jitters, now and then a large tear
    float shift = (r1 * 0.04 + r2 * r2 * r2 * 0.6) * lineShift;
    vec4 src = IMG_NORM_PIXEL(inputImage, vec2(fract(uv.x + shift), uv.y));

    // the bars: a soft-edged lit part per bar, the rest is the gap
    float bx = uv.x * bars + TIME * barDrift;
    float f = fract(bx);
    float edge = 0.5 / max(RENDERSIZE.x / bars, 1.0);
    float onBar = smoothstep(0.0, edge, f) * (1.0 - smoothstep(barWidth - edge, barWidth, f));
    if (barWidth >= 0.999) onBar = 1.0;

    // where the picture replaces the curtain light (its alpha counts: transparent = curtain)
    float lum = dot(src.rgb, vec3(0.299, 0.587, 0.114));
    float k = smoothstep(keyLevel, keyLevel + 0.12, lum) * src.a;
    if (invertKey) k = (1.0 - smoothstep(keyLevel, keyLevel + 0.12, lum)) * src.a;
    if (keyBy == 1) k = invertKey ? 1.0 - src.a : src.a;

    // the gradient, top (uv.y = 1) to bottom
    vec3 grad = mix(colorBottom.rgb, colorTop.rgb, uv.y);
    vec3 light = mix(vec3(1.0), grad, tint * 0.7) * curtain;
    vec3 pic = mix(src.rgb, src.rgb * grad * 1.4, tint * 0.6);
    vec3 onCol = mix(light, pic, k);

    // sparkle on the bars
    float sp = hash12(floor(px) + floor(TIME * 30.0) * 13.0);
    onCol += vec3(step(1.0 - sparkle * 0.06, sp)) * onBar;

    // the gap: the picture where it is keyed (unless the bars cut it), else black or some of it
    float picInGap = k * (1.0 - barsOver);
    vec3 gapCol = mix(pic * gapLight, pic, picInGap);
    float gapA = max(src.a * gapLight, picInGap);
    vec3 col = mix(gapCol, onCol, onBar);
    // alpha: the bars are opaque where they glow or show the picture
    float barA = max(k, curtain > 0.0 ? 1.0 : src.a);
    float a = mix(gapA, barA, onBar);
    // straight alpha: a transparent gap has no color
    gl_FragColor = vec4(clamp(col / max(a, 1e-4) * step(1e-4, a), 0.0, 1.0), a);
}
