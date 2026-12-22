/*{
  "DESCRIPTION": "Not part of the shader pack: the test picture scripts/render-shaders.py puts effects on (the effect pictures of the website). A test scene to try effects on: a character with skin tones and a striped shirt in front of a green screen, a sunset sky with a sun, a scrolling checker floor, bouncing balls in saturated colors and color bars with a gray ramp. Colors, gradients, fine detail, hard edges, motion and a key color: everything an effect can show off on.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "test", "utility"],
  "INPUTS": [
    { "NAME": "motion", "LABEL": "Motion", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Speed of everything that moves (the floor, the balls, the character): 0 = a still picture." },
    { "NAME": "greenScreen", "LABEL": "Green screen", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The green panel behind the character, for chroma key: 0 = sky instead." },
    { "NAME": "colorBars", "LABEL": "Color bars", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The color bars and gray ramp in the corner: 0 = hidden." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Sky and floor: 1 = opaque, 0 = transparent, so only the character, the balls, the panel and the bars stay (to try effects on transparency)." }
  ],
  "DOC": [
    "The default --base of scripts/render-shaders.py, so the effect pictures on videoping's website are made on it; it lives in scripts/, not in the shader pack. It has a bit of everything effects react to:",
    "",
    "- **Color:** skin tones, saturated balls (red, cyan, magenta, yellow), color bars (white, yellow, cyan, green, magenta, red, blue) and a gray ramp from black to white.",
    "- **Gradients:** the sunset sky and the shaded sphere of the head.",
    "- **Detail and edges:** the checker floor running into the distance, the shirt stripes, the bars.",
    "- **Motion:** the floor scrolls, the balls bounce, the character bobs and looks around, blinks now and then (for trails, frame difference, datamosh, tracking).",
    "- **A key color:** the green screen, half behind the character (for chroma key).",
    "- **Transparency:** Background 0 leaves only the objects."
  ]
}*/

float hash11(float p) { p = fract(p * 0.1031); p *= p + 33.33; p *= p + p; return fract(p); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }

// draw a filled shape with a soft (1 pixel) edge
void layerOver(inout vec3 col, inout float a, vec3 c, float d, float aa) {
    float k = 1.0 - smoothstep(-aa, aa, d);
    col = mix(col, c, k);
    a = mix(a, 1.0, k);
}

void main() {
    vec2 R = RENDERSIZE;
    vec2 p = (gl_FragCoord.xy - 0.5 * R) / R.y;      // height 1, x about -0.89 .. 0.89
    float aa = 1.0 / R.y;
    float t = TIME * motion;
    float hz = -0.08;                                 // the horizon

    vec3 col;
    float alpha = bgAlpha;

    // ---- sky and sun ----
    if (p.y >= hz) {
        float h = pow(clamp((p.y - hz) / (0.5 - hz), 0.0, 1.0), 0.6);
        col = mix(vec3(0.98, 0.58, 0.28), vec3(0.08, 0.16, 0.5), h);
        vec2 sp = p - vec2(-0.55, 0.12);
        float sd = length(sp);
        col += vec3(1.0, 0.75, 0.4) * 0.05 / (sd * sd * 40.0 + 0.1);
        col = mix(col, vec3(1.0, 0.96, 0.82), 1.0 - smoothstep(0.07 - aa, 0.07 + aa, sd));
    } else {
        // ---- the checker floor, scrolling towards you ----
        float z = 0.35 / (hz - p.y);
        vec2 w = vec2(p.x * z, z + t * 0.8);
        vec2 fw = fwidth(w);
        vec2 cq = fract(w * 2.0) - 0.5;
        // filtered checker: fades to gray where the squares get smaller than a pixel
        float chk = 0.5 + 2.0 * (abs(cq.x) < 0.25 ? 1.0 : -1.0) * (abs(cq.y) < 0.25 ? 1.0 : -1.0) * 0.25;
        float blur = clamp(max(fw.x, fw.y) * 2.0, 0.0, 1.0);
        chk = mix(chk, 0.5, blur);
        col = mix(vec3(0.1, 0.09, 0.1), vec3(0.88, 0.86, 0.82), chk);
        col *= 0.55 + 0.45 * smoothstep(0.0, 0.25, hz - p.y);     // darker far away
        col = mix(col, vec3(0.75, 0.55, 0.4), 0.35 * (1.0 - smoothstep(0.0, 0.12, hz - p.y)));  // haze at the horizon
    }

    // ---- green screen ----
    if (greenScreen > 0.0) {
        float gd = sdBox(p - vec2(0.51, 0.16), vec2(0.31, 0.27));
        float k = (1.0 - smoothstep(-aa, aa, gd)) * greenScreen;
        col = mix(col, vec3(0.0, 0.69, 0.25), k);
        alpha = mix(alpha, 1.0, k);
    }

    // ---- color bars and gray ramp ----
    if (colorBars > 0.0) {
        vec2 bp = p - vec2(-0.86, 0.3);
        vec2 bs = vec2(0.44, 0.17);
        if (bp.x > -0.004 && bp.y > -0.004 && bp.x < bs.x + 0.004 && bp.y < bs.y + 0.004) {
            vec3 bc = vec3(0.0);
            if (bp.x >= 0.0 && bp.y >= 0.0 && bp.x < bs.x && bp.y < bs.y) {
                if (bp.y > bs.y * 0.3) {
                    int i = int(bp.x / bs.x * 7.0);
                    bc = i == 0 ? vec3(1.0) : i == 1 ? vec3(1.0, 1.0, 0.0) : i == 2 ? vec3(0.0, 1.0, 1.0) : i == 3 ? vec3(0.0, 1.0, 0.0)
                       : i == 4 ? vec3(1.0, 0.0, 1.0) : i == 5 ? vec3(1.0, 0.0, 0.0) : vec3(0.0, 0.0, 1.0);
                } else if (bp.y > bs.y * 0.15) {
                    bc = vec3(bp.x / bs.x);                              // smooth ramp
                } else {
                    bc = vec3(floor(bp.x / bs.x * 8.0) / 7.0);           // 8 steps
                }
            }
            col = mix(col, bc, colorBars);
            alpha = mix(alpha, 1.0, colorBars);
        }
    }

    // ---- the character: striped shirt, head ----
    vec2 hc = vec2(0.22 + 0.03 * sin(t * 0.7), 0.07 + 0.015 * sin(t * 1.3));
    float r = 0.17;
    // shirt (shoulders), red and white stripes
    vec2 sq = p - vec2(hc.x, hc.y - r * 1.75);
    float shirt = length(sq / vec2(1.35, 0.85)) - r;
    shirt = max(shirt, -(p.y - (hz - 0.2)));
    if (shirt < aa) {
        float stripe = step(0.5, fract((p.y - hc.y) * 38.0));
        vec3 sc = mix(vec3(0.85, 0.12, 0.15), vec3(0.96, 0.95, 0.92), stripe);
        sc *= 0.7 + 0.3 * clamp(1.0 - length(sq) / (r * 1.4), 0.0, 1.0) - 0.15 * clamp(sq.x / r, -1.0, 1.0);
        layerOver(col, alpha, sc, shirt, aa);
    }
    // neck
    layerOver(col, alpha, vec3(0.8, 0.56, 0.42), sdBox(p - vec2(hc.x, hc.y - r * 0.95), vec2(r * 0.28, r * 0.35)), aa);
    // head
    vec2 d = p - hc;
    float hd = length(d) - r;
    if (hd < aa) {
        vec2 u = d / r;
        vec3 n = vec3(u, sqrt(max(1.0 - dot(u, u), 0.0)));
        float dif = max(dot(n, normalize(vec3(-0.5, 0.6, 0.7))), 0.0);
        float spec = pow(max(dot(n, normalize(vec3(-0.3, 0.4, 1.0))), 0.0), 30.0);
        vec3 skin = vec3(0.93, 0.68, 0.53) * (0.35 + 0.75 * dif) + vec3(spec * 0.18);
        // cheeks
        skin = mix(skin, vec3(0.95, 0.5, 0.5), 0.35 * (1.0 - smoothstep(0.0, 0.14, length(vec2(abs(u.x) - 0.5, u.y + 0.2)))));
        // hair
        float hl = 0.32 + 0.12 * sin(u.x * 5.0 + 1.0);
        if (u.y > hl) skin = vec3(0.2, 0.11, 0.06) * (0.6 + 0.6 * dif) + vec3(0.25 * pow(max(dot(n, normalize(vec3(-0.4, 0.8, 0.5))), 0.0), 20.0));
        // eyes, looking around, blinking now and then
        vec2 look = vec2(sin(t * 0.9), 0.4 * sin(t * 0.6 + 1.0)) * 0.05;
        float blink = step(0.96, fract(t * 0.23 + 0.3));
        for (int i = 0; i < 2; i++) {
            vec2 ep = u - vec2(i == 0 ? -0.35 : 0.35, 0.05);
            ep.y /= blink > 0.5 ? 0.12 : 1.0;
            float we = length(ep) - 0.17;
            if (we < 0.0) {
                vec3 ec = vec3(0.97);
                float ir = length(ep - look) - 0.1;
                if (ir < 0.0) ec = mix(vec3(0.1, 0.35, 0.75), vec3(0.3, 0.6, 0.95), clamp(-ir * 12.0, 0.0, 1.0));
                if (length(ep - look) < 0.05) ec = vec3(0.02);
                if (length(ep - look - vec2(-0.03, 0.035)) < 0.02) ec = vec3(1.0);
                if (blink > 0.5) ec = vec3(0.55, 0.35, 0.28);
                skin = ec;
            }
        }
        // a smile
        vec2 mp = u - vec2(0.0, 0.0);
        float md = abs(length(mp) - 0.48) - 0.035;
        if (md < 0.0 && mp.y < -0.25 && abs(mp.x) < 0.38) skin = vec3(0.7, 0.15, 0.2);
        layerOver(col, alpha, skin, hd, aa);
    }

    // ---- bouncing balls in front ----
    for (int i = 0; i < 4; i++) {
        float fi = float(i);
        vec3 bc = i == 0 ? vec3(0.92, 0.1, 0.1) : i == 1 ? vec3(0.1, 0.8, 0.95) : i == 2 ? vec3(0.9, 0.15, 0.75) : vec3(1.0, 0.85, 0.1);
        float br = 0.045 + 0.01 * fi;
        float fy = -0.42 + 0.05 * hash11(fi + 3.0);
        float bx = -0.72 + fi * 0.42 + 0.06 * sin(t * 0.5 + fi);
        float by = fy + br + abs(sin(t * (1.6 + 0.3 * fi) + fi * 1.7)) * (0.12 + 0.05 * fi);
        // shadow on the floor
        float sh = length((p - vec2(bx, fy)) / vec2(1.0, 0.25)) - br;
        float shk = (1.0 - smoothstep(-0.01, 0.02, sh)) * 0.5 * (1.0 - clamp((by - fy - br) * 3.0, 0.0, 0.7));
        col *= 1.0 - shk;
        alpha = max(alpha, shk);
        vec2 bd = p - vec2(bx, by);
        float dd = length(bd) - br;
        if (dd < aa) {
            vec2 u = bd / br;
            vec3 n = vec3(u, sqrt(max(1.0 - dot(u, u), 0.0)));
            float dif = max(dot(n, normalize(vec3(-0.5, 0.6, 0.7))), 0.0);
            float spec = pow(max(dot(n, normalize(vec3(-0.3, 0.45, 1.0))), 0.0), 60.0);
            layerOver(col, alpha, bc * (0.25 + 0.85 * dif) + vec3(spec), dd, aa);
        }
    }

    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
