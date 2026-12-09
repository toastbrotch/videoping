/*{
  "DESCRIPTION": "Ferrofluid goo around hard objects nested inside each other: glossy black liquid with spikes that rise and fall with a pulse, wrapping turning box frames whose glowing edges cut through it.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "3d", "organic", "geometric"],
  "INPUTS": [
    { "NAME": "shape", "LABEL": "Objects", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["frames", "cubes", "frames + cubes"],
      "DESCRIPTION": "The hard objects inside the goo: box frames (only edges), solid cubes, or frames around cubes in turn." },
    { "NAME": "nesting", "LABEL": "Nesting", "TYPE": "float", "DEFAULT": 3.0, "MIN": 1.0, "MAX": 12.0,
      "DESCRIPTION": "How many objects sit inside each other, each smaller and turned against the next (12 = down to tiny ones in the middle; heavier)." },
    { "NAME": "goo", "LABEL": "Goo", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How much liquid: 0 = only the objects; more = a thicker coating that covers more of the edges, and bigger drops inside." },
    { "NAME": "viscosity", "LABEL": "Gooeyness", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How softly the goo flows into the objects: 0 = hard seams, 1 = thick, melting bridges, 4 = everything melts into one blob." },
    { "NAME": "spikes", "LABEL": "Spikes", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "Height of the ferrofluid spikes on the goo: high = long thorns that reach far out." },
    { "NAME": "spikeCount", "LABEL": "Spike density", "TYPE": "float", "DEFAULT": 9.0, "MIN": 1.0, "MAX": 80.0,
      "DESCRIPTION": "How many spikes: low = a few big horns, high = a fine, bristly fur." },
    { "NAME": "pulse", "LABEL": "Pulse", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How strongly it breathes: the goo swells, the spikes rise and fall; above 1 it heaves." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Pulses per second. Animate it with the bpm for a heartbeat on the beat." },
    { "NAME": "spin", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.3, "MIN": -20.0, "MAX": 20.0,
      "DESCRIPTION": "How fast the objects turn; each nested one turns its own way." },
    { "NAME": "size", "LABEL": "Size", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.05, "MAX": 6.0,
      "DESCRIPTION": "Size on the screen." },
    { "NAME": "edgeGlow", "LABEL": "Edge glow", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Light along the edges of the objects, also where they are under the goo." },
    { "NAME": "gloss", "LABEL": "Gloss", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How mirror-like the goo is: 0 = matte black, 1 = wet, with sharp highlights, above 1 overbright." },
    { "NAME": "colorRim", "LABEL": "Goo rim color", "TYPE": "color", "DEFAULT": [0.55, 0.25, 0.95, 1.0],
      "DESCRIPTION": "Color of the light along the goo's outline." },
    { "NAME": "colorEdge", "LABEL": "Edge color", "TYPE": "color", "DEFAULT": [0.2, 0.95, 0.85, 1.0],
      "DESCRIPTION": "Color of the objects and their glowing edges." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so the layer below shows around the goo (mix type A)." }
  ],
  "DOC": [
    "Box frames and cubes sit inside each other and turn; ferrofluid clings to them as an uneven black coating, bare in places so the edges glow, and a few drops drift inside, melting into it. Everything swells and the spikes rise with the pulse.",
    "",
    "## Tips",
    "",
    "- **Heartbeat:** Pulse 1, Pulse speed on the bpm (one pulse per beat), Spikes 0.7.",
    "- **Only the frames:** Goo 0, Edge glow 1.2: glowing edges inside each other, no liquid.",
    "- **Drowned:** Goo 1, Gooeyness 0.8, Spikes 0.3: thick black goo, the glow only here and there.",
    "- **Fur:** Spike density 24, Spikes 0.35.",
    "- Background 0 and mix type A put it over a clip.",
    "",
    "## Speed",
    "",
    "A 3D object traced for every pixel, with reflections: on a laptop GPU it takes a large part of a frame. Less Nesting and a smaller Size make it lighter."
  ]
}*/

// Signed distance field, raymarched. Two materials: the goo (glossy black, spikes) and the hard
// objects (colored, with glowing edges). The goo is a pulsing drop, smoothly united with the objects.

#define STEPS 72
#define MAX_NEST 12

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

float sdBox(vec3 p, vec3 b) {
    vec3 q = abs(p) - b;
    return length(max(q, 0.0)) + min(max(q.x, max(q.y, q.z)), 0.0);
}
// a box made only of its 12 edges (bars of thickness e)
float sdBoxFrame(vec3 p, vec3 b, float e) {
    p = abs(p) - b;
    vec3 q = abs(p + e) - e;
    return min(min(
        length(max(vec3(p.x, q.y, q.z), 0.0)) + min(max(p.x, max(q.y, q.z)), 0.0),
        length(max(vec3(q.x, p.y, q.z), 0.0)) + min(max(q.x, max(p.y, q.z)), 0.0)),
        length(max(vec3(q.x, q.y, p.z), 0.0)) + min(max(q.x, max(q.y, p.z)), 0.0));
}
float smin(float a, float b, float k) {
    k = max(k, 1e-4);
    float h = clamp(0.5 + 0.5 * (b - a) / k, 0.0, 1.0);
    return mix(b, a, h) - k * h * (1.0 - h);
}

// the pulse 0..1 (a soft heartbeat: quick rise, slow fall)
float beat() {
    float ph = fract(TIME * pulseSpeed);
    return pow(1.0 - ph, 3.0) * (ph < 0.08 ? ph / 0.08 : 1.0);
}

// the hard objects, nested; also returns the distance to their nearest edge line (for the glow)
float objects(vec3 p, out float edgeD) {
    int n = int(clamp(floor(nesting + 0.5), 1.0, float(MAX_NEST)));
    float d = 1e5;
    edgeD = 1e5;
    float s = 0.62;
    for (int i = 0; i < MAX_NEST; i++) {
        if (i >= n) break;
        vec3 q = p;
        float a = TIME * spin * (i % 2 == 0 ? 1.0 : -1.3) + float(i) * 0.7;
        q.xz *= rot(a);
        q.xy *= rot(a * 0.7 + float(i));
        bool frame = shape == 0 || (shape == 2 && i % 2 == 0);
        float e;
        if (frame) {
            e = sdBoxFrame(q, vec3(s), 0.035 * s + 0.01);
        } else {
            e = sdBox(q, vec3(s * 0.8)) - 0.02;
        }
        d = min(d, e);
        // distance to the box's edge lines: the edges lie where two coordinates are at the size
        vec3 w = abs(abs(q) - vec3(frame ? s : s * 0.8));
        float ed = min(min(max(w.x, w.y), max(w.y, w.z)), max(w.x, w.z));
        edgeD = min(edgeD, ed);
        s *= 0.62;
    }
    return d;
}

// the goo clings to the objects as an uneven coating (bare in places, so edges show), plus a few
// drops drifting inside; ferrofluid spikes on top, rising with the pulse
float gooField(vec3 p, float o, float b) {
    // coating thickness: a slow 3D wave, cut below zero (there the edges are bare)
    float w = sin(p.x * 3.1 + TIME * 0.5) * sin(p.y * 2.7 - TIME * 0.37) * sin(p.z * 2.9 + 1.0);
    float th = goo * 0.16 * max(w + 0.35 * goo, 0.0) * (1.0 + 0.6 * pulse * b);
    float d = o - th;
    // drops: three blobs on slow orbits inside, swelling with the pulse
    for (int i = 0; i < 3; i++) {
        float fi = float(i);
        vec3 c = 0.45 * vec3(sin(TIME * 0.31 + fi * 2.1), cos(TIME * 0.23 + fi * 1.7), sin(TIME * 0.27 + fi * 3.3));
        float r = (0.08 + 0.18 * goo) * (1.0 + 0.35 * pulse * b);
        d = smin(d, length(p - c) - r, 0.1 + viscosity * 0.3);
    }
    // spikes: sharp peaks of a 3D wave pattern
    vec3 sp = p * spikeCount * 1.6;
    float s3 = 0.5 + 0.5 * sin(sp.x) * sin(sp.y + 1.3) * sin(sp.z + 2.1);
    float h = spikes * (0.35 + 0.65 * mix(1.0, b, pulse)) * 0.16;
    return d - h * pow(s3, 6.0) * step(0.001, goo);
}

// scene: distance and material (0 = goo, 1 = object), the edge distance for the glow
float map(vec3 p, float b, out float mat, out float edgeD) {
    p /= size;
    float o = objects(p, edgeD);
    float dg = goo > 0.001 ? gooField(p, o, b) : 1e5;
    float d = smin(dg, o, viscosity * 0.12);
    mat = o <= dg + 0.002 ? 1.0 : 0.0;
    return d * size * 0.7;
}

vec3 normalAt(vec3 p, float b) {
    float m, e;
    const vec2 k = vec2(1.0, -1.0);
    const float h = 0.0015;
    return normalize(k.xyy * map(p + k.xyy * h, b, m, e) + k.yyx * map(p + k.yyx * h, b, m, e) +
                     k.yxy * map(p + k.yxy * h, b, m, e) + k.xxx * map(p + k.xxx * h, b, m, e));
}

// a fake studio around the goo: a bright softbox above, a dim floor, two light strips at the side
vec3 env(vec3 r) {
    float top = smoothstep(0.55, 0.95, r.y);
    float strip = smoothstep(0.96, 0.995, abs(r.x)) * smoothstep(-0.3, 0.3, r.y);
    return vec3(0.9) * top + vec3(0.6) * strip + vec3(0.02);
}

void main() {
    vec2 uv = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
    float b = beat();
    // the camera moves back as the goo and the spikes reach further out, so it never ends up inside
    float reach = max(0.45 * goo + 0.12 * spikes - 0.35, 0.0);
    vec3 ro = vec3(0.0, 0.25, 3.2 + 1.6 * reach * size);
    vec3 fw = normalize(-ro);
    vec3 rt = normalize(cross(vec3(0.0, 1.0, 0.0), fw));
    vec3 up = cross(fw, rt);
    vec3 rd = normalize(fw * 1.7 + uv.x * rt + uv.y * up);

    // bounding sphere
    // the bounding sphere grows with the goo (coating, drops and spikes reach further out)
    float R = (1.35 + 0.45 * goo + 0.12 * spikes) * size;
    float bb = dot(ro, rd);
    float c = dot(ro, ro) - R * R;
    float disc = bb * bb - c;
    float tHit = -1.0;
    float mat = 0.0;
    float glowAcc = 0.0;
    if (disc > 0.0) {
        float sq = sqrt(disc);
        float t = max(-bb - sq, 0.0);
        float tEnd = -bb + sq;
        for (int i = 0; i < STEPS; i++) {
            vec3 p = ro + rd * t;
            float m, ed;
            float d = map(p, b, m, ed);
            // the edges glow also through thin goo: light collected near the edge lines
            glowAcc += exp(-ed / size * 60.0) * 0.012 * exp(-max(d, 0.0) * 8.0);
            if (d < 0.0012 * t) { tHit = t; mat = m; break; }
            // tall spikes and thick goo bend the distance field: smaller steps then
            t += d / (1.0 + 0.35 * spikes + 0.15 * goo);
            if (t > tEnd) break;
        }
    }

    vec3 col = vec3(0.0);
    float alpha = bgAlpha;
    if (tHit > 0.0) {
        vec3 p = ro + rd * tHit;
        vec3 n = normalAt(p, b);
        float fres = pow(1.0 - max(dot(n, -rd), 0.0), 4.0);
        vec3 l = normalize(vec3(-0.4, 0.9, 0.5));
        if (mat < 0.5) {
            // goo: black, mirror-like, a colored rim
            vec3 refl = env(reflect(rd, n));
            col = refl * mix(0.03, 0.9, gloss) * (0.25 + 0.75 * fres) + colorRim.rgb * fres * 0.9;
            col += vec3(pow(max(dot(reflect(-l, n), -rd), 0.0), mix(8.0, 120.0, gloss))) * gloss;
        } else {
            // objects: colored, lit, bright at the edges
            float m, ed;
            map(p, b, m, ed);
            float diff = max(dot(n, l), 0.0);
            col = colorEdge.rgb * (0.15 + 0.6 * diff) + colorEdge.rgb * fres * 0.5;
            col += colorEdge.rgb * exp(-ed / size * 40.0) * edgeGlow;
        }
        alpha = 1.0;
    }
    float g = clamp(glowAcc * edgeGlow, 0.0, 1.0);
    if (tHit > 0.0) {
        col += colorEdge.rgb * g;
    } else {
        // over the background (black, alpha bgAlpha): the glow as light of coverage g, straight alpha
        alpha = 1.0 - (1.0 - bgAlpha) * (1.0 - g);
        col = colorEdge.rgb * g / max(alpha, 1e-4);
    }
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), alpha);
}
