/*{
  "DESCRIPTION": "An aurora borealis that grows out of the shapes in the picture: curtains of green and violet light with fine rays stand on the outline of a figure, inside it, outside it or both, folding and flowing. Its light is datamoshed (dragged by blocks, streaking, colors splitting) and can grow until it floods the whole screen, up to completely over the top.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "glow", "glitch"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "amount", "LABEL": "Amount", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Brightness of the aurora: 0 = off, 3 = blinding." },
    { "NAME": "side", "LABEL": "Where", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["outside", "inside", "both"],
      "DESCRIPTION": "outside = the aurora rises from the outline into the space around the shapes, inside = it fills the shapes like a window into a night sky, both = on both sides of the outline." },
    { "NAME": "source", "LABEL": "Shapes", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["dark", "bright"],
      "DESCRIPTION": "dark = dark figures against light (backlit silhouettes), bright = light things on a dark background." },
    { "NAME": "level", "LABEL": "Level", "TYPE": "float", "DEFAULT": 0.12, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The brightness that separates the shapes from the rest." },
    { "NAME": "smoothing", "LABEL": "Smooth outline", "TYPE": "float", "DEFAULT": 4.0, "MIN": 0.5, "MAX": 30.0,
      "DESCRIPTION": "Smooths the outline, in pixels at 1080p: small = every detail, large = calm shapes." },
    { "NAME": "height", "LABEL": "Height", "TYPE": "float", "DEFAULT": 140.0, "MIN": 10.0, "MAX": 600.0,
      "DESCRIPTION": "How far the curtains reach from the outline, in pixels at 1080p." },
    { "NAME": "rays", "LABEL": "Rays", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Density of the fine rays in the curtains: 0 = soft veils, 1 = dense, sharp rays." },
    { "NAME": "direction", "LABEL": "Rays point", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1], "LABELS": ["away from the outline", "up (sky)"],
      "DESCRIPTION": "away from the outline = the rays stand on the shape like a halo, up = vertical rays like a real aurora in the sky." },
    { "NAME": "flow", "LABEL": "Flow", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 5.0,
      "DESCRIPTION": "Speed of the folding and flowing curtains." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["classic", "magenta storm", "ice", "fire", "glitch rainbow"],
      "DESCRIPTION": "classic = green at the base, violet at the top; magenta storm; ice = cyan and white; fire = red and gold; glitch rainbow = hues running through." },
    { "NAME": "grow", "LABEL": "Grow", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The light leaves trails that drift away from the shapes: 0 = only the curtains, 1 = the aurora grows until it floods the screen." },
    { "NAME": "mosh", "LABEL": "Datamosh", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Blocks of the aurora's light get dragged in random directions, like a broken video stream." },
    { "NAME": "glitch", "LABEL": "Glitch", "TYPE": "float", "DEFAULT": 0.15, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Streaking columns, color channels slipping apart, torn slices in the aurora." },
    { "NAME": "blockSize", "LABEL": "Block size", "TYPE": "float", "DEFAULT": 24.0, "MIN": 4.0, "MAX": 160.0,
      "DESCRIPTION": "Size of the datamosh blocks, in pixels at 1080p." },
    { "NAME": "overTheTop", "LABEL": "Over the top", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from beautiful to over the top: higher curtains, more growth, mosh, glitch, color drift and brightness. Adds to the sliders above." },
    { "NAME": "dim", "LABEL": "Dim picture", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Darkens the picture, so the aurora shines: 1 = only the aurora." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): the aurora flares and the mosh bursts on every beat. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Strength of the flare on the beat." },
    { "NAME": "clear", "LABEL": "Clear", "TYPE": "event",
      "DESCRIPTION": "Wipes the grown and moshed light. Map it to a pad." }
  ],
  "PASSES": [
    { "TARGET": "bufA" },
    { "TARGET": "bufB" },
    { "TARGET": "bufC" },
    { "TARGET": "bufD" },
    { "TARGET": "moshBuf", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "The shapes are found by brightness (Level), like a backlit figure against neon. A wide blur of the shape gives a smooth field around the outline: how far a point is from the edge and which way is outward. The aurora's curtains are drawn in that frame, so their rays stand on the outline. The light then runs through a feedback buffer that keeps, drags and breaks it, so it can grow.",
    "",
    "## From beautiful to over the top",
    "",
    "- **Northern lights:** the defaults; Rays point up for a real sky.",
    "- **Window into the sky:** Where inside, Grow 0, Datamosh 0, Glitch 0, Height 300.",
    "- **Halo:** Where outside, Colors ice, Height 80, Rays 0.8.",
    "- **Broken stream:** Datamosh 0.8, Glitch 0.6, Grow 0.5.",
    "- **Over the top:** turn Over the top up (a MIDI knob); Clear on a pad brings it back.",
    "- **On the beat:** Pulse speed on the bpm, Pump 1.5.",
    "- If the aurora sits around the wrong things, adjust Level (or switch Shapes).",
    "- Glitch and Over the top flash.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 5 to 6 ms at 1080p (six passes: smoothing, the outline field, the curtains with the feedback); the curtains are only computed where they can be."
  ]
}*/

// Pass 0/1: brightness, blurred (Smooth outline), sqrt-encoded -> bufB.r.
// Pass 2/3: the shape mask, blurred wide (Height) -> bufD.r = F: 1 deep inside, 0.5 on the
//   outline, 0 far outside. Its value gives the distance from the outline, its gradient the
//   direction across it.
// Pass 4 (moshBuf, persistent): the curtains in the outline's frame (along / across), added to
//   the last frame's light, which is dragged (outward drift, datamosh blocks, streaks), split and
//   faded.
// Pass 5: picture + light.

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
vec3 hueRotate(vec3 c, float turns) {
    float a = turns * 6.2831853;
    vec3 k = vec3(0.57735);
    float ca = cos(a);
    return c * ca + cross(k, c) * sin(a) + k * dot(k, c) * (1.0 - ca);
}
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

// color by height in the curtain (0 = base, 1 = top)
vec3 auroraColor(float h, float t) {
    if (palette == 0) return mix(mix(vec3(0.15, 1.0, 0.45), vec3(0.1, 0.8, 0.7), smoothstep(0.0, 0.4, h)), vec3(0.6, 0.2, 1.0), smoothstep(0.35, 0.9, h));
    if (palette == 1) return mix(vec3(1.0, 0.15, 0.6), vec3(0.4, 0.1, 1.0), smoothstep(0.1, 0.8, h));
    if (palette == 2) return mix(vec3(0.7, 0.95, 1.0), vec3(0.1, 0.5, 1.0), smoothstep(0.0, 0.8, h));
    if (palette == 3) return mix(vec3(1.0, 0.8, 0.25), vec3(1.0, 0.1, 0.05), smoothstep(0.0, 0.7, h));
    return hue(h * 0.8 - t * 0.1);
}

const int NB = 8;
float blurAlong(sampler2D img, vec2 dir, float r, int mode) {
    vec2 uv = isf_FragNormCoord;
    float sigma = max(r, 0.3) * 0.5;
    float st = max(r, 0.3) / float(NB);
    float acc = 0.0, ws = 0.0;
    for (int i = -NB; i <= NB; i++) {
        float x = float(i) * st;
        float w = exp(-0.5 * x * x / (sigma * sigma));
        vec4 c = texture(img, uv + dir * x / RENDERSIZE);
        float v;
        if (mode == 0) v = sqrt(luma(c.rgb) * c.a);          // brightness from the input
        else if (mode == 2) {                                 // the shape mask from bufB
            float l = c.r * c.r;
            float m = 1.0 - smoothstep(level - 0.03, level + 0.03, l);
            v = source == 0 ? m : 1.0 - m;
        } else v = c.r;
        acc += v * w;
        ws += w;
    }
    return acc / ws;
}

void main() {
    float px = RENDERSIZE.y / 1080.0;
    vec2 uv = isf_FragNormCoord;
    float ot = overTheTop;
    float heightE = height * (1.0 + 2.0 * ot);

    if (PASSINDEX == 0) { gl_FragColor = vec4(vec3(blurAlong(inputImage, vec2(1.0, 0.0), smoothing * px, 0)), 1.0); return; }
    if (PASSINDEX == 1) { gl_FragColor = vec4(vec3(blurAlong(bufA, vec2(0.0, 1.0), smoothing * px, 1)), 1.0); return; }
    if (PASSINDEX == 2) { gl_FragColor = vec4(vec3(blurAlong(bufB, vec2(1.0, 0.0), heightE * px, 2)), 1.0); return; }
    if (PASSINDEX == 3) { gl_FragColor = vec4(vec3(blurAlong(bufC, vec2(0.0, 1.0), heightE * px, 1)), 1.0); return; }

    float env = pulseSpeed > 0.0 ? pow(1.0 - fract(TIME * pulseSpeed), 3.0) : 0.0;
    float growE = clamp(grow + 0.7 * ot, 0.0, 1.0);
    float moshE = clamp(mosh + 0.7 * ot + 0.4 * env * pump * 0.5, 0.0, 1.0);
    float glitchE = clamp(glitch + 0.8 * ot, 0.0, 1.0);

    if (PASSINDEX == 4) {
        if (FRAMEINDEX < 2 || clear) { gl_FragColor = vec4(0.0); return; }
        float t = TIME * flow;
        vec2 fc = gl_FragCoord.xy;
        vec2 e = 2.0 / RENDERSIZE;
        float F = texture(bufD, uv).r;
        vec2 gF = vec2(texture(bufD, uv + vec2(e.x, 0.0)).r - texture(bufD, uv - vec2(e.x, 0.0)).r,
                       texture(bufD, uv + vec2(0.0, e.y)).r - texture(bufD, uv - vec2(0.0, e.y)).r);
        vec2 nIn = length(gF) > 1e-6 ? normalize(gF) : vec2(0.0, 1.0);     // towards the inside
        float Ms = 1.0 - smoothstep(level - 0.03, level + 0.03, texture(bufB, uv).r * texture(bufB, uv).r);
        float M = source == 0 ? Ms : 1.0 - Ms;                              // 1 = in a shape

        // distance from the outline (0 .. 1 of the height) and where the aurora may be
        // F falls off like a gaussian across the outline: turn its tail back into a distance,
        // in units of the blur's sigma, then into 0 .. 1 of the height
        float tail = side == 0 ? F : (side == 1 ? 1.0 - F : min(F, 1.0 - F));
        float xs = sqrt(max(-2.0 * log(clamp(2.0 * tail, 1e-4, 1.0)), 0.0));
        float d = clamp(xs / 3.2, 0.0, 1.0);
        float allowed;
        vec2 nOut;
        if (side == 0)      { allowed = 1.0 - M; nOut = -nIn; }
        else if (side == 1) { allowed = M;       nOut = nIn; }
        else                { allowed = 1.0;     nOut = F < 0.5 ? -nIn : nIn; }

        // the rays: every pixel takes its ray from the outline point it rises from (stepping back
        // across the edge by its distance), so a ray stays the same along its length; in the sky
        // mode the rays are vertical and come from the point below
        vec2 p = (fc - 0.5 * RENDERSIZE) / (1080.0 * px);
        // the curtains, only where they can be (saves the noise on most of the screen)
        float envl = pow(1.0 - d, 1.3) * smoothstep(0.0, 0.03, d) * allowed;
        vec3 aur = vec3(0.0);
        if (envl > 0.002) {
            float distU = d * heightE / 1080.0;
            vec2 foot = direction == 0 ? p - nOut * distU : vec2(p.x, 0.0);
            foot += 0.08 * (vec2(vnoise(foot * 2.0 + t * 0.15), vnoise(foot * 2.0 + 5.0 - t * 0.12)) - 0.5);   // folds
            float k = mix(8.0, 70.0, rays);
            float ray = vnoise(foot * k + vec2(t * 0.6, -t * 0.4));
            ray = mix(ray, vnoise(foot * k * 2.3 + vec2(7.0 - t * 0.9, t * 0.5)), 0.4);
            float curtain = 0.25 + 1.6 * pow(ray, mix(1.0, 4.0, rays));
            float ribbon = smoothstep(0.25, 0.75, vnoise(foot * 2.5 + vec2(-t * 0.25, t * 0.2 + 3.0)));
            curtain *= 0.35 + 0.65 * ribbon;
            float flare = 1.0 + pump * env;
            aur = auroraColor(d + 0.15 * (ray - 0.5), TIME) * curtain * envl * flare * (1.6 + ot);
        }

        // the last frame's light, dragged: outward drift, datamosh blocks, streaking columns
        float fs = clamp(TIMEDELTA * 60.0, 0.1, 4.0);
        float bpx = blockSize * px;
        vec2 blk = floor(fc / bpx);
        float ev = floor(TIME * (3.0 + 12.0 * moshE));
        vec2 push = nOut * growE * 2.5 * px;
        if (hash21(blk + ev * 0.37) < moshE * 0.5)
            push += (vec2(hash21(blk + ev + 1.7), hash21(blk + ev + 2.9)) - 0.5) * 14.0 * px * moshE;
        float col = floor(fc.x / (3.0 * px));
        if (hash21(vec2(col, floor(TIME * 4.0))) < glitchE * 0.15) push.y += 6.0 * px * glitchE;
        float slice = floor(fc.y / (bpx * 2.0));
        if (hash21(vec2(slice, ev + 5.0)) < glitchE * 0.12) push.x += (hash21(vec2(slice, ev)) - 0.5) * 40.0 * px;
        vec2 q = uv - push * fs / RENDERSIZE;
        vec4 prev = texture(moshBuf, q);
        if (glitchE > 0.0) {
            float o = glitchE * 3.0 * px / RENDERSIZE.x;
            prev.r = texture(moshBuf, q + vec2(o, 0.0)).r;
            prev.b = texture(moshBuf, q - vec2(o, 0.0)).b;
        }
        if (ot > 0.0) prev.rgb = clamp(hueRotate(prev.rgb, ot * 0.01 * fs), 0.0, 1.0);
        float keep = pow(mix(0.6, 0.985, growE), fs);
        prev.rgb = max(prev.rgb * keep - 1.0 / 255.0, 0.0);
        prev.rgb *= mix(allowed, 1.0, growE);                  // grown light may spill over
        gl_FragColor = vec4(clamp(max(prev.rgb, aur * 0.85) + aur * 0.15, 0.0, 1.0), 1.0);
        return;
    }

    // ---- composite ----
    vec4 src = IMG_THIS_PIXEL(inputImage);
    vec3 light = IMG_THIS_PIXEL(moshBuf).rgb * amount;
    vec3 base = src.rgb * src.a * (1.0 - dim);
    float addA = clamp(max(light.r, max(light.g, light.b)), 0.0, 1.0);
    float alpha = max(src.a, addA);
    vec3 rgb = (base + light) / max(alpha, 1e-4);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
