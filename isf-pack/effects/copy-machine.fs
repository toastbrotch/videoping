/*{
  "DESCRIPTION": "The picture as an old photocopy or fax: black toner on paper, a copy of a copy of a copy. Hard contrast, toner speckle, streaks from a dirty drum and dark edges; in fax mode coarse scan rows that slip and drop out, on yellowing thermal paper if you like.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "retro"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "mode", "LABEL": "Machine", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["photocopy", "fax", "thermal fax"],
      "DESCRIPTION": "photocopy (toner on white paper), fax (coarse scan rows, slips and dropouts), thermal fax (the same on yellowing paper with faded, brownish print)." },
    { "NAME": "level", "LABEL": "Darkness", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The copier's darkness dial: low = only the darkest parts print, high = almost everything turns to toner." },
    { "NAME": "softness", "LABEL": "Softness", "TYPE": "float", "DEFAULT": 0.03, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "How soft the edge between toner and paper is: 0 = hard black and white, higher = some gray, 2 = a washed-out gray copy." },
    { "NAME": "generations", "LABEL": "Generations", "TYPE": "float", "DEFAULT": 2.0, "MIN": 1.0, "MAX": 60.0,
      "DESCRIPTION": "A copy of a copy: every generation spreads the toner a little, so thin lines fill in and shapes turn into blobs; far up, the picture breaks into rough black clumps." },
    { "NAME": "speckle", "LABEL": "Toner speckle", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Stray toner dots on the paper and white pinholes in the black." },
    { "NAME": "streaks", "LABEL": "Drum streaks", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Thin dark lines down the page from a scratched drum, some faint, some solid." },
    { "NAME": "edges", "LABEL": "Dark edges", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "Toner shadow along the borders, as from an open copier lid." },
    { "NAME": "dither", "LABEL": "Halftone", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Gray as a pattern of dots (the photo mode of copiers and faxes) instead of a hard cut." },
    { "NAME": "rows", "LABEL": "Fax rows", "TYPE": "float", "DEFAULT": 220.0, "MIN": 2.0, "MAX": 2000.0,
      "DESCRIPTION": "Fax modes: scan rows over the picture height. Low = coarse, blocky rows (a 1980s fax has about 200), 2 = two giant stripes." },
    { "NAME": "slip", "LABEL": "Row slip", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Fax modes: rows shift sideways where the line synchronized badly; far up, every row is torn." },
    { "NAME": "dropouts", "LABEL": "Dropouts", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "Fax modes: rows lost to line noise: white gaps, black bars, or the row above repeated." },
    { "NAME": "skew", "LABEL": "Skew", "TYPE": "float", "DEFAULT": 0.0, "MIN": -40.0, "MAX": 40.0,
      "DESCRIPTION": "The page went in crooked: turns the copy a little; far out, it lies across the glass." },
    { "NAME": "crawl", "LABEL": "Crawl", "TYPE": "float", "DEFAULT": 8.0, "MIN": 0.0, "MAX": 120.0,
      "DESCRIPTION": "How many times per second the speckle, slips and dropouts change. 0 = a still copy." },
    { "NAME": "tonerColor", "LABEL": "Toner color", "TYPE": "color", "DEFAULT": [0.06, 0.06, 0.07, 1.0],
      "DESCRIPTION": "The color of the print (thermal fax fades and browns it)." },
    { "NAME": "paperColor", "LABEL": "Paper color", "TYPE": "color", "DEFAULT": [0.93, 0.92, 0.88, 1.0],
      "DESCRIPTION": "The color of the paper (thermal fax yellows it)." },
    { "NAME": "paperAlpha", "LABEL": "Paper (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "1 = paper, 0 = only the toner, so the layer below shows where the paper would be (mix type A)." }
  ],
  "DOC": [
    "A copier reads brightness and lays black toner where it is dark; every copy of a copy loses a little more: lines fill in, gray turns black or white, dirt adds up. A fax reads the page in coarse rows and sends them down a noisy phone line.",
    "",
    "## Tips",
    "",
    "- **Zine / punk flyer:** photocopy, Generations 6, Darkness 0.6, Speckle 0.6, Streaks 0.5.",
    "- **Office fax:** fax, Fax rows 200, Row slip 0.4, Dropouts 0.3, Halftone 0.6.",
    "- **Faded receipt:** thermal fax, Darkness 0.4, Softness 0.2.",
    "- Faces and type work best: big shapes with clear dark parts.",
    "- Paper 0 and mix type A: only the toner over the layer below, like print on a transparency.",
    "- Map **Generations** to a knob: from a clean copy to black blobs."
  ]
}*/

float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

float lumaAt(vec2 uv) {
    vec4 c = IMG_NORM_PIXEL(inputImage, clamp(uv, 0.0, 1.0));
    // transparent parts read as white paper
    return mix(1.0, dot(c.rgb, vec3(0.299, 0.587, 0.114)), c.a);
}

// 4x4 Bayer matrix, 0..1
float bayer(vec2 p) {
    vec2 q = mod(floor(p), 4.0);
    int i = int(q.x) + int(q.y) * 4;
    int m[16] = int[16](0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5);
    return (float(m[i]) + 0.5) / 16.0;
}

void main() {
    vec2 uv = isf_FragNormCoord;
    vec2 px = 1.0 / RENDERSIZE;
    float tick = floor(TIME * crawl);
    bool fax = mode >= 1;
    bool thermal = mode == 2;

    // skew: the page turned a little around the center
    float a = skew * 0.035;
    vec2 c = uv - 0.5;
    c.x *= RENDERSIZE.x / RENDERSIZE.y;
    c = mat2(cos(a), -sin(a), sin(a), cos(a)) * c;
    c.x /= RENDERSIZE.x / RENDERSIZE.y;
    vec2 suv = c + 0.5;

    // fax: coarse rows, each read at its middle; some slip sideways, some drop out
    float rowKind = 0.0; // 0 = fine, 1 = white gap, 2 = black bar, 3 = repeat of the row above
    if (fax) {
        float row = floor(suv.y * rows);
        float r = hash12(vec2(row, tick));
        if (r < dropouts * 0.08) rowKind = 1.0 + floor(hash12(vec2(row * 1.7, tick + 3.0)) * 3.0);
        if (rowKind > 2.5) row += 1.0;
        suv.y = (row + 0.5) / rows;
        float s = hash12(vec2(row * 0.31, tick + 7.0));
        suv.x += (s < slip * 0.3 ? (s / max(slip * 0.3, 1e-4) - 0.5) * 0.06 * slip : 0.0);
    }

    // generations: each one spreads the toner a little (the darkest of a small neighborhood,
    // blended in), so lines fill in and blobs grow
    float g = generations - 1.0;
    float l = lumaAt(suv);
    if (g > 0.0) {
        float r = 0.6 + g * 0.7;
        float mn = l;
        float avg = l;
        for (int i = 0; i < 8; i++) {
            float an = float(i) * 0.7853982;
            float v = lumaAt(suv + vec2(cos(an), sin(an)) * px * r);
            mn = min(mn, v);
            avg += v;
        }
        avg /= 9.0;
        // more generations: more of the spread, and the gray pushed apart
        l = mix(avg, mn, clamp(g / 9.0, 0.0, 1.0) * 0.8);
        l = clamp((l - 0.5) * (1.0 + g * 0.35) + 0.5, 0.0, 1.0);
    }

    // the cut: toner where it is darker than the dial; halftone turns gray into dots
    float cut = 1.0 - level;
    float d = dither * (bayer(gl_FragCoord.xy / (fax ? 2.0 : 1.0)) - 0.5) * 0.6;
    float toner = 1.0 - smoothstep(cut - softness - 0.002, cut + softness + 0.002, l + d);

    // dirt: dark edges, drum streaks, speckle, pinholes
    vec2 e = min(uv, 1.0 - uv);
    // the shadow reaches further in with more "Dark edges" (up to the whole page)
    float edge = 1.0 - smoothstep(0.0, 0.06 * max(edges, 1.0), min(e.x, e.y * RENDERSIZE.y / RENDERSIZE.x * 1.6));
    toner = max(toner, edge * edges * (0.6 + 0.4 * hash12(floor(gl_FragCoord.xy * 0.5) + tick)));
    float col = floor(gl_FragCoord.x / 2.0);
    float sk = hash12(vec2(col, 11.0));
    if (sk < streaks * 0.03) toner = max(toner, 0.35 + 0.65 * hash12(vec2(col, 19.0)));
    float n = hash12(gl_FragCoord.xy + tick * 17.0);
    if (n < speckle * 0.012) toner = 1.0;
    if (n > 1.0 - speckle * 0.02 && toner > 0.5) toner = 0.0;
    if (rowKind > 0.5 && rowKind < 1.5) toner = 0.0;
    if (rowKind > 1.5 && rowKind < 2.5) toner = 1.0;
    toner = clamp(toner, 0.0, 1.0);

    // colors; thermal fax: yellow paper, faded brown print
    vec3 ink = tonerColor.rgb;
    vec3 paper = paperColor.rgb;
    if (thermal) {
        paper = paper * vec3(1.0, 0.97, 0.82);
        ink = mix(ink, vec3(0.32, 0.25, 0.2), 0.55);
        toner *= 0.85;
    }
    vec3 outc = mix(paper, ink, toner);
    float alpha = mix(paperAlpha, 1.0, toner);
    // straight alpha: the color of the toner over transparent paper stays the toner's
    if (alpha > 0.0 && paperAlpha < 1.0) outc = mix(paper * paperAlpha, ink, toner) / alpha;
    gl_FragColor = vec4(clamp(outc, 0.0, 1.0), alpha);
}
