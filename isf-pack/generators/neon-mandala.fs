/*{
  "DESCRIPTION": "A mirrored neon circuit mandala: bundles of parallel traces with 45 degree bends grow out of the center and fold into crosses and stars, glowing polygons zoom out from the middle, a thin web of rings and rays, hatched blocks and light pulses running along the traces. Every few seconds a new layout grows in; at the top of Chaos it spins, warps and strobes.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "lines", "pattern", "hud", "kaleidoscope"],
  "INPUTS": [
    { "NAME": "symmetry", "LABEL": "Symmetry", "TYPE": "long", "DEFAULT": 4, "VALUES": [2, 3, 4, 6, 8], "LABELS": ["2 (mirror)", "3", "4 (cross)", "6 (snowflake)", "8 (star)"],
      "DESCRIPTION": "How many times the picture repeats around the center, each copy mirrored: 4 gives crosses and diamonds, 6 hexagons, 8 stars." },
    { "NAME": "traces", "LABEL": "Trace bundles", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "How many bundles of parallel traces per mirrored slice." },
    { "NAME": "strands", "LABEL": "Strands", "TYPE": "float", "DEFAULT": 3.0, "MIN": 1.0, "MAX": 12.0,
      "DESCRIPTION": "Traces on each side of a bundle's middle line: 1 = a single trace, 12 = a wide ribbon." },
    { "NAME": "spacing", "LABEL": "Strand spacing", "TYPE": "float", "DEFAULT": 12.0, "MIN": 3.0, "MAX": 80.0,
      "DESCRIPTION": "Distance between the traces of a bundle, in pixels at 1080p." },
    { "NAME": "thickness", "LABEL": "Trace thickness", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.5, "MAX": 30.0,
      "DESCRIPTION": "Width of a trace, in pixels at 1080p." },
    { "NAME": "polygons", "LABEL": "Zooming polygons", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "How many glowing polygons (diamonds with symmetry 4) zoom out from the center at once." },
    { "NAME": "polySpeed", "LABEL": "Zoom speed", "TYPE": "float", "DEFAULT": 0.35, "MIN": -3.0, "MAX": 3.0,
      "DESCRIPTION": "How fast the polygons zoom out; negative = they fall into the center." },
    { "NAME": "polyWidth", "LABEL": "Polygon thickness", "TYPE": "float", "DEFAULT": 8.0, "MIN": 1.0, "MAX": 60.0,
      "DESCRIPTION": "Width of the polygons at the edge of the screen, in pixels at 1080p (they get thinner towards the center)." },
    { "NAME": "web", "LABEL": "Web", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Brightness of the thin web around the center: rings with the double number of corners and spokes between them." },
    { "NAME": "rays", "LABEL": "Rays", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "Thin straight lines per slice that shoot from the web out to the edge." },
    { "NAME": "hatch", "LABEL": "Hatched blocks", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Chance that a piece of a bundle is filled with dense stripes, like a warning sign." },
    { "NAME": "pulses", "LABEL": "Pulses", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Bright pulses running out along the traces." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 5.0,
      "DESCRIPTION": "Speed of the pulses and of the traces growing in." },
    { "NAME": "changeEvery", "LABEL": "Change every (s)", "TYPE": "float", "DEFAULT": 6.0, "MIN": 0.0, "MAX": 60.0,
      "DESCRIPTION": "Seconds until a new layout grows in from the center; 0 = keep one layout." },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.2, "MAX": 5.0,
      "DESCRIPTION": "Size of the whole picture: big values come close into the center." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.0, "MIN": -2.0, "MAX": 2.0,
      "DESCRIPTION": "Turns the whole mandala, turns per 10 seconds." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "The soft light around the lines." },
    { "NAME": "colorA", "LABEL": "Trace color", "TYPE": "color", "DEFAULT": [0.0, 0.85, 0.95, 1.0],
      "DESCRIPTION": "Color of the trace bundles." },
    { "NAME": "colorB", "LABEL": "Accent color", "TYPE": "color", "DEFAULT": [1.0, 0.78, 0.0, 1.0],
      "DESCRIPTION": "Color of the polygons, the web, the rays and the hatched blocks." },
    { "NAME": "chaos", "LABEL": "Chaos", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Up to 0.5 the traces wobble and the symmetry turns; above it the space warps, the slices tear apart, colors swap and the picture strobes." },
    { "NAME": "seed", "LABEL": "Seed", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Another number gives other layouts." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Opacity of the black background: 0 = only the lines are visible, for layering over other clips." }
  ],
  "DOC": [
    "Symmetry 4 with a few bundles gives the classic neon cross; 8 makes stars, 6 snowflakes.",
    "Strands 1 with thick traces looks clean and graphic; many strands with a small spacing look like a circuit board.",
    "With the background at 0 it sits on top of a video like a HUD.",
    "Change every at 0 keeps one layout, so only the polygons and pulses move: good for a calm loop."
  ]
}*/

#define TAU 6.28318530718

float hash11(float x) { return fract(sin(x * 127.1 + 311.7) * 43758.5453); }
vec4 hash41(float x) {
    return fract(sin(vec4(x * 127.1, x * 269.5, x * 419.2, x * 371.9) + vec4(1.3, 7.1, 3.7, 9.2)) * 43758.5453);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, s, -s, c); }

// distance to segment a-b, plus the position along it (0..1)
float segDist(vec2 p, vec2 a, vec2 b, out float h) {
    vec2 pa = p - a, ba = b - a;
    h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
    return length(pa - ba * h);
}

// fold into one mirrored slice of n: angle 0..PI/n
vec2 fold(vec2 p, float n) {
    float seg = TAU / n;
    float a = atan(p.y, p.x);
    a = mod(a, seg);
    a = min(a, seg - a);
    return length(p) * vec2(cos(a), sin(a));
}

void main() {
    vec2 R = RENDERSIZE;
    float px = 1.0 / R.y;                       // one pixel in picture units (height = 1)
    vec2 p = (gl_FragCoord.xy - 0.5 * R) / R.y / zoom;
    float ch = chaos;
    float t = TIME;

    // the layout: scene number and the time inside it
    float scene = 0.0, tau = 1e4, sceneLen = 1e9;
    if (changeEvery > 0.0) {
        scene = floor(t / changeEvery);
        tau = t - scene * changeEvery;
        sceneLen = changeEvery;
    }
    float sid = scene * 13.37 + seed * 7.13;
    // grow in over ~1.5 s (scaled with speed), fade out in the last 0.4 s
    float grow = tau * max(speed, 0.05) * 0.9;
    float fadeOut = changeEvery > 0.0 ? smoothstep(sceneLen, sceneLen - min(0.4, sceneLen * 0.3), tau) : 1.0;

    // chaos: turning, warp, tearing
    float ang = t * spin * TAU * 0.1 + ch * ch * sin(t * 0.7) * 1.5;
    p = rot(ang) * p;
    if (ch > 0.5) {
        float c2 = (ch - 0.5) * 2.0;
        p += c2 * 0.08 * vec2(sin(p.y * 9.0 + t * 3.0), cos(p.x * 7.0 - t * 2.3));
        float slice = floor(p.y * 14.0 + floor(t * 8.0));
        if (hash11(slice + floor(t * 8.0)) < c2 * 0.3) p.x += (hash11(slice * 1.7) - 0.5) * 0.3 * c2;
        p *= 1.0 + c2 * 0.25 * pow(fract(t * 2.0), 6.0);
    }

    float n = float(symmetry);
    float half_ = 3.14159265 / n;            // slice width
    vec2 q = fold(p, n);
    float r = length(p);

    float tw = thickness * px;
    float sp = spacing * px;
    float gw = glow * 0.012;

    vec3 col = vec3(0.0);
    vec3 cA = colorA.rgb, cB = colorB.rgb;
    if (ch > 0.75 && hash11(floor(t * 6.0) + 3.0) < (ch - 0.75) * 2.0) { vec3 tmp = cA; cA = cB; cB = tmp; }

    // ---- trace bundles ----
    float nb = floor(traces + 0.999);
    float ns = floor(strands + 0.5);
    for (int b = 0; b < 8; b++) {
        float fb = float(b);
        if (fb >= nb) break;
        float bw = fb < floor(traces) ? 1.0 : fract(traces);   // the last one fades in with the slider
        vec4 h = hash41(sid + fb * 3.1);
        vec4 h2 = hash41(sid + fb * 5.7 + 40.0);
        // runs along the slice axis or along the slice edge
        float dirA = (b == 0 || h.x < 0.6) ? 0.0 : half_;
        vec2 lq = rot(-dirA) * q;
        // the path: start at x0, height y0, jog 45 degrees at x1 by dy, then straight out
        float x0 = b == 0 ? 0.04 + h.y * 0.1 : 0.05 + h.y * 0.35;
        float y0 = b == 0 ? 0.0 : (h.z - 0.5) * 0.5;
        float x1 = x0 + 0.05 + h2.x * 0.4;
        float dy = b == 0 ? h2.y * 0.3 : (h2.y - 0.5) * 0.6;
        vec2 A = vec2(x0, y0), B = vec2(x1, y0), C = vec2(x1 + abs(dy), y0 + dy);
        // chaos: the path wobbles
        lq.y += ch * 0.04 * sin(lq.x * 12.0 + t * 2.0 + fb);
        // mitered path (sharp 45 degree corners, as on a circuit board): which piece is nearest
        // is decided by the corner bisectors, the distance is the signed offset from that piece
        vec2 d1 = vec2(1.0, 0.0), d2 = normalize(C - B);
        vec2 m1 = normalize(d1 + d2);
        float lAB = x1 - x0, lBC = length(C - B);
        float d, s;
        if (dot(lq - B, m1) < 0.0) { s = lq.x - x0; d = lq.y - y0; }
        else if (dot(lq - C, m1) < 0.0) { s = lAB + dot(lq - B, d2); d = (lq - B).x * d2.y - (lq - B).y * d2.x; d = -d; }
        else { s = lAB + lBC + lq.x - C.x; d = lq.y - C.y; }
        d = abs(d);
        if (s < -gw * 4.0) continue;
        float bundleHalf = (ns - 0.5) * sp + tw;
        if (d > bundleHalf + gw * 4.0) continue;
        // which strand
        float k = floor(d / sp + 0.5);
        float ld = abs(d - k * sp);
        if (k > ns - 1.0) ld = d - (ns - 1.0) * sp;
        // grows in from the start of the path; outer strands a bit later
        float front = grow - s - k * 0.04;
        float shown = smoothstep(0.0, 0.02, front) * step(0.0, s) * bw;
        // the glow fades softly around the start and the growing front instead of being cut
        float capFade = exp(-(max(-s, 0.0) + max(-front, 0.0)) / max(gw, 1e-4)) * bw;
        if (capFade <= 0.001) continue;
        // hatched block: a stretch of the bundle filled with stripes across it
        bool inHatch = false;
        float hatchA = 0.0;
        if (hatch > 0.0 && h2.z < hatch) {
            float sa = 0.1 + h2.w * 0.5, sb = sa + 0.08 + h.w * 0.15;
            float wide = (ns - 1.0) * sp + tw;
            if (s > sa && s < sb && d < wide) {
                inHatch = true;
                float st = smoothstep(0.25, 0.1, abs(fract(s / max(sp * 0.9, 2.0 * px)) - 0.5));
                float e = smoothstep(0.0, 2.0 * px, s - sa) * smoothstep(0.0, 2.0 * px, sb - s) * smoothstep(0.0, 2.0 * px, wide - d);
                hatchA = st * e * smoothstep(0.0, 0.03, grow - s);
            }
        }
        // a round pad where each trace starts
        float pr = max(tw * 2.0, 3.0 * px);
        float pad = smoothstep(tw * 0.7, tw * 0.2, abs(length(vec2(s - pr, ld)) - pr));
        float core = s < pr * 2.0 ? pad : smoothstep(tw, tw * 0.3, ld);
        if (inHatch) core = 0.0;
        float halo = exp(-ld / max(gw, 1e-4)) * 0.35 * glow * capFade;
        float bright = 0.75;
        // bright tip while growing
        bright += 1.5 * exp(-front * 30.0) * step(0.0, front);
        // pulses running out along the strands
        if (pulses > 0.0) {
            float ph = fract((s * 1.5 - t * speed * 0.6) + hash11(fb * 7.0 + k));
            bright += pulses * 2.0 * smoothstep(0.9, 0.97, ph) * smoothstep(1.0, 0.97, ph);
        }
        col += cA * (core * shown * bright + halo * 0.75);
        col += cB * hatchA * 0.9 * bw;
    }

    // ---- web: a ring with twice the corners, and spokes ----
    if (web > 0.0) {
        vec2 q2 = fold(p, n * 2.0);
        float hw = half_ * 0.5;
        vec2 nrm = vec2(cos(hw), sin(hw));
        float wr = 0.1 + hash11(sid + 50.0) * 0.08;
        float wd = 1e3;
        // two rings
        wd = min(wd, abs(dot(q2, nrm) - wr));
        wd = min(wd, abs(dot(q2, nrm) - wr * 2.1));
        // spokes from the corners of the inner ring to the outer one
        float hs;
        vec2 c1 = vec2(wr / cos(hw), 0.0);
        vec2 c2 = vec2(wr * 2.1 / cos(hw), 0.0);
        wd = min(wd, segDist(q2, c1, rot(hw * 2.0) * c2, hs));
        float wgrow = smoothstep(0.0, 0.5, grow - r * 2.0);
        float lw = 1.2 * px;
        col += cB * web * (smoothstep(lw, 0.0, wd) + exp(-wd / max(gw * 0.5, 1e-4)) * 0.2 * glow) * wgrow;
    }

    // ---- rays: thin lines from the web out to the edge ----
    float nr = floor(rays + 0.5);
    for (int i = 0; i < 8; i++) {
        float fi = float(i);
        if (fi >= nr) break;
        vec4 h = hash41(sid + fi * 9.3 + 100.0);
        float a0 = h.x * half_;
        vec2 start = 0.1 * (1.0 + h.y) * vec2(cos(a0), sin(a0));
        float dirA = a0 + (h.z - 0.5) * 1.2;
        vec2 dir = vec2(cos(dirA), sin(dirA));
        vec2 rel = q - start;
        float along = dot(rel, dir);
        if (along < 0.0) continue;
        float ld = abs(rel.x * dir.y - rel.y * dir.x);
        float rgrow = smoothstep(0.0, 0.05, grow * 1.5 - along);
        col += cB * 0.8 * (smoothstep(1.3 * px, 0.0, ld) + exp(-ld / max(gw * 0.4, 1e-4)) * 0.15 * glow) * rgrow;
    }

    // ---- zooming polygons ----
    float np = floor(polygons + 0.999);
    if (np > 0.0) {
        vec2 nrm = vec2(cos(half_), sin(half_));
        float pd = dot(q, nrm);                  // polygon "radius" of this point
        if (symmetry == 2) pd = abs(p.x);
        for (int i = 0; i < 12; i++) {
            float fi = float(i);
            if (fi >= np) break;
            float pw = fi < floor(polygons) ? 1.0 : fract(polygons);
            float ph = fract(t * polySpeed * 0.25 + fi / np);
            float pr = exp(mix(log(0.03), log(1.4), ph));
            float width = polyWidth * px * pr / 1.0;
            float ld = abs(pd - pr);
            float fade = smoothstep(0.0, 0.15, ph) * smoothstep(1.0, 0.8, ph) * pw;
            float core = smoothstep(width * 0.5, width * 0.3, ld);
            float halo = exp(-ld / max(gw * (0.5 + pr), 1e-4)) * 0.6 * glow;
            col += cB * (core * 1.3 + halo) * fade;
        }
    }

    col *= fadeOut;
    // chaos strobe
    if (ch > 0.85 && fract(t * 7.0) < 0.15 && hash11(floor(t * 7.0)) < (ch - 0.85) * 5.0) col = col.gbr * 1.6 + 0.1;

    // straight alpha over a black (or transparent) background
    float a = clamp(max(col.r, max(col.g, col.b)), 0.0, 1.0);
    float alpha = max(a, bgAlpha);
    vec3 rgb = alpha > 0.0 ? clamp(col, 0.0, 1.0) / alpha : vec3(0.0);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
