/*{
  "DESCRIPTION": "Graphic particles in flat colors and bold shapes (dots, squares, triangles, crosses, rings, dashes) flowing as a swarm, drifting, whirling in a vortex, rushing through a tunnel, exploding along rays, raining, riding waves on a lattice or circling in orbit rings; connected into a network, leaving trails, pumping on the beat. Crazy breaks it apart at the top: snapping, teleporting, torn slices, RGB split, pixel blocks and datamoshed trails.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "particles", "graphic", "glitch"],
  "INPUTS": [
    { "NAME": "crazy", "LABEL": "Crazy", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from calm to crazy: faster, more turbulence, connections, trails, pumping, glitch, flows switching on the beat, color strobes; it brings its own beat when Pulse speed is 0. Adds to the sliders below." },
    { "NAME": "flow", "LABEL": "Flow", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6, 7], "LABELS": ["swarm", "drift", "vortex", "tunnel", "explosion", "rain", "wave lattice", "orbit rings"],
      "DESCRIPTION": "How the particles move: a swarm flowing in swirls, drifting with the wind, whirling into a vortex, rushing out of a tunnel towards you, flying out along rays, falling as rain, riding waves on a lattice, circling in rings." },
    { "NAME": "spacing", "LABEL": "Spacing", "TYPE": "float", "DEFAULT": 60.0, "MIN": 8.0, "MAX": 200.0,
      "DESCRIPTION": "Distance between the particles in pixels at 1080p: small = many particles." },
    { "NAME": "density", "LABEL": "Density", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.05, "MAX": 1.0,
      "DESCRIPTION": "Share of the places that hold a particle." },
    { "NAME": "size", "LABEL": "Size", "TYPE": "float", "DEFAULT": 18.0, "MIN": 1.0, "MAX": 600.0,
      "DESCRIPTION": "Particle size in pixels at 1080p: up to 600 = huge shapes overlapping each other (bigger than the spacing costs more)." },
    { "NAME": "sizeVar", "LABEL": "Size variety", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = all the same size, 1 = from tiny to full size." },
    { "NAME": "shape", "LABEL": "Shape", "TYPE": "long", "DEFAULT": 6, "VALUES": [0, 1, 2, 3, 4, 5, 6], "LABELS": ["dots", "squares", "triangles", "crosses", "rings", "dashes", "mixed"],
      "DESCRIPTION": "The particle shape; dashes point along the motion; mixed = all kinds." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": -5.0, "MAX": 5.0,
      "DESCRIPTION": "How fast they move; negative = backwards (the tunnel sucks in, the rain rises)." },
    { "NAME": "turbulence", "LABEL": "Turbulence", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much each particle wobbles, and how strongly the swarm swirls and the lattice waves." },
    { "NAME": "spinAmount", "LABEL": "Spin", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How fast the shapes turn around themselves." },
    { "NAME": "connect", "LABEL": "Connect", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Lines between neighboring particles, a network that stretches and snaps: 0 = none, 1 = many and bright." },
    { "NAME": "trails", "LABEL": "Trails", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The particles leave trails: 0 = none, 1 = long streaks (the same at any frame rate)." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["white", "bauhaus", "neon", "pastel", "black on paper", "fire"],
      "DESCRIPTION": "White on black, bauhaus (red, yellow, blue, white on black), neon, pastel, black particles on paper, fire." },
    { "NAME": "glow", "LABEL": "Glow", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "Light around the particles (not with black on paper)." },
    { "NAME": "linkDistance", "LABEL": "Link distance", "TYPE": "float", "DEFAULT": 1.5, "MIN": 0.5, "MAX": 2.0,
      "DESCRIPTION": "How far apart two particles may be and still get a connecting line, in spacings: 0.5 = only very close ones, 2 = a dense web (costs more)." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): the particles pump and burst outwards on the beat. Animate it with the bpm; 0 = no beat." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How hard they grow and burst out on the beat." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The background (black, or the paper): 1 = opaque, 0 = transparent, so only the particles stay over the layer below (mix type A)." }
  ],
  "PASSES": [
    { "TARGET": "frameBuf", "PERSISTENT": true },
    {}
  ],
  "DOC": [
    "Every flow is a map from a grid of particle places to the screen (a vortex turns space around the middle, the tunnel is a grid in the logarithm of the distance, the rain gives every column its own speed). Each pixel maps itself back onto the grid and draws the four particles nearest to it at their exact place on the screen, so the shapes stay crisp in every flow. Trails, slices and RGB split work on the finished frame in a second pass.",
    "",
    "## From calm to crazy",
    "",
    "- **Bauhaus confetti:** the defaults.",
    "- **Plexus:** Flow drift, Connect 0.8, Shape dots, Size 4, Colors white, Spacing 50.",
    "- **Warp speed:** Flow tunnel, Shape dashes, Trails 0.6, Speed 2, Colors white.",
    "- **Galaxy:** Flow vortex, Spacing 18, Size 3, Colors neon, Glow 1, Trails 0.4.",
    "- **Digital rain:** Flow rain, Shape squares, Colors neon, Trails 0.7.",
    "- **Big shapes:** Size 200, Spacing 120, Size variety 0.8, Colors bauhaus.",
    "- **Web:** Connect 1, Link distance 2, Shape dots, Size 3.",
    "- **On the beat:** Pulse speed on the bpm, Pump 1.5, Flow explosion.",
    "- **Crazy:** turn the knob up (a MIDI knob).",
    "- Background 0 with mix type A: only the particles over the layer below.",
    "- Crazy near the max glitches, flashes and strobes.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU: about 4.5 ms at 1080p with the defaults (four particles per pixel, a second pass). Particles bigger than the spacing and long links look at more places (up to 36 per pixel); Trails, Connect and Crazy cost more too, up to heavy with all of them."
  ]
}*/

const float TAU = 6.2831853;
const float PI = 3.14159265;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
// four random numbers at once (Dave Hoskins)
vec4 hash42(vec2 p) {
    vec4 p4 = fract(vec4(p.xyxy) * vec4(0.1031, 0.1030, 0.0973, 0.1099));
    p4 += dot(p4, p4.wzxy + 33.33);
    return fract((p4.xxyz + p4.yzzw) * p4.zywx);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }
float sdTri(vec2 p) {
    const float k = 1.7320508;
    p.x = abs(p.x) - 1.0;
    p.y = p.y + 1.0 / k;
    if (p.x + k * p.y > 0.0) p = vec2(p.x - k * p.y, -k * p.x - p.y) / 2.0;
    p.x -= clamp(p.x, -2.0, 0.0);
    return -length(p) * sign(p.y);
}
float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-8), 0.0, 1.0);
    return length(pa - ba * h);
}

vec3 palCol(float h) {
    if (palette == 0) return vec3(0.95);
    if (palette == 1) return h < 0.3 ? vec3(0.9, 0.15, 0.12) : h < 0.55 ? vec3(0.98, 0.76, 0.1) : h < 0.8 ? vec3(0.12, 0.32, 0.85) : vec3(0.95);
    if (palette == 2) return h < 0.33 ? vec3(1.0, 0.1, 0.7) : h < 0.66 ? vec3(0.1, 0.95, 1.0) : vec3(0.7, 1.0, 0.1);
    if (palette == 3) return h < 0.25 ? vec3(1.0, 0.7, 0.75) : h < 0.5 ? vec3(0.65, 0.9, 0.8) : h < 0.75 ? vec3(0.75, 0.7, 1.0) : vec3(1.0, 0.92, 0.65);
    if (palette == 4) return vec3(0.06);
    return mix(vec3(1.0, 0.15, 0.03), vec3(1.0, 0.85, 0.25), h);
}

// effective values, set in main
float gT, gTurb, gCs, gK;
int gFlow;

// the swirl of the swarm (a smooth, divergence-free looking trig flow)
vec2 swirl(vec2 q, float t) {
    return gTurb * 0.18 * vec2(sin(q.y * 3.0 + t + sin(q.x * 2.3 - t * 0.7)),
                               cos(q.x * 2.7 - t * 0.8 + sin(q.y * 1.7 + t * 0.5)));
}
float vortexAngle(float r, float t) { return t * 0.6 / (r + 0.15); }
// lanes (columns of the rain, rays of the explosion, rings of the orbits) move at their own speed
float laneSpeed(float lane) { return 0.5 + hash21(vec2(lane, 9.7)); }

void main() {
    vec2 R = RENDERSIZE;
    float px = 1.0 / R.y;
    float cz = crazy;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * cz;
    float bt = TIME * pulse;
    float bn = floor(bt);
    float env = pulse > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;
    float glE = clamp(0.8 * cz * cz, 0.0, 1.0);          // the glitch comes with Crazy
    float ev = floor(TIME * (5.0 + 15.0 * glE));                 // glitch events

    // ---- pass 1: the finished frame, with the glitches on it ----
    if (PASSINDEX == 1) {
        vec2 uv = isf_FragNormCoord;
        // slices tear sideways
        if (glE > 0.0) {
            float sl = floor(uv.y * mix(8.0, 40.0, hash21(vec2(ev, 1.0))));
            if (hash21(vec2(sl, ev)) < glE * 0.35) uv.x = fract(uv.x + (hash21(vec2(sl, ev + 3.0)) - 0.5) * 0.2 * glE);
            // pixel blocks
            vec2 bs = vec2(mix(8.0, 64.0, hash21(vec2(ev, 2.0)))) / R;
            vec2 bc = floor(uv / bs);
            if (hash21(bc + ev * 0.37) < glE * 0.15) uv = (bc + 0.5) * bs;
        }
        vec4 f = IMG_NORM_PIXEL(frameBuf, uv);
        if (glE > 0.2) {
            float o = (glE - 0.2) * 0.012 * (1.0 + 3.0 * env);
            f.r = IMG_NORM_PIXEL(frameBuf, uv + vec2(o, 0.0)).r;
            f.b = IMG_NORM_PIXEL(frameBuf, uv - vec2(o, 0.0)).b;
            f.a = max(f.a, max(IMG_NORM_PIXEL(frameBuf, uv + vec2(o, 0.0)).a, IMG_NORM_PIXEL(frameBuf, uv - vec2(o, 0.0)).a));
        }
        // composite the particles (premultiplied) over the background
        vec3 bg = palette == 4 ? vec3(0.95, 0.94, 0.9) : vec3(0.0);
        float A = f.a + bgAlpha * (1.0 - f.a);
        vec3 c = (f.rgb + bg * bgAlpha * (1.0 - f.a)) / max(A, 1e-4);
        // crazy near the max: inverted frames on the beat
        if (cz > 0.85 && env > 0.7 && mod(bn, 2.0) > 0.5) { c = vec3(1.0) - c; A = 1.0; }
        gl_FragColor = vec4(clamp(c, 0.0, 1.0), clamp(A, 0.0, 1.0));
        return;
    }

    // ---- pass 0: the particles (premultiplied color + coverage), over the trails ----
    gT = TIME * speed * (1.0 + 1.5 * cz);
    float t = gT;
    gTurb = clamp(turbulence + 0.5 * cz, 0.0, 1.5);
    gFlow = flow;
    if (cz > 0.7) gFlow = int(hash21(vec2(floor(bt / 4.0), 3.0)) * 8.0);      // the flow switches every 4 beats
    float connE = clamp(connect + (cz > 0.5 ? cz - 0.5 : 0.0), 0.0, 1.0);
    float trailE = clamp(trails + 0.6 * cz, 0.0, 1.0);
    float pumpE = pump + 1.2 * cz;

    float cs = spacing * px * R.y / 1080.0;      // spacing in height units
    gCs = cs;
    vec2 p = (gl_FragCoord.xy - 0.5 * R) * px;
    float r = max(length(p), 1e-4);
    float a = atan(p.y, p.x);
    float K = max(6.0, floor(TAU * 0.35 / cs));     // places around the circle (tunnel, explosion)

    // the pixel in particle space (lane, along), the lane for lane flows
    vec2 qPix;
    float laneP = 0.0;
    vec2 scroll = vec2(t * 0.12, t * 0.04);
    if (gFlow == 0) qPix = (p - swirl(p - swirl(p, t), t)) / cs;                 // swarm (approximate inverse)
    else if (gFlow == 1) qPix = (p + scroll) / cs;
    else if (gFlow == 2) qPix = rot(-vortexAngle(r, t)) * p / cs;
    else if (gFlow == 3) qPix = vec2(log(r) * K / TAU - t * 0.6, a * K / TAU);
    else if (gFlow == 4) { laneP = floor(a * K / TAU); qPix = vec2(r / cs, laneP); }
    else if (gFlow == 5) { laneP = floor(p.x / cs); qPix = vec2(laneP, p.y / cs); }
    else if (gFlow == 6) qPix = p / cs;
    else { laneP = floor(r / cs); qPix = vec2(laneP, a); }

    // only the 2 x 2 places nearest to the pixel: which quarter of its cell is it in
    vec2 fr;
    if (gFlow == 4) fr = vec2(0.0, fract(r / cs - t * laneSpeed(mod(laneP, K)) * 1.8));
    else if (gFlow == 5) fr = vec2(fract(p.x / cs), fract(p.y / cs + t * laneSpeed(laneP) * 2.0));
    else if (gFlow == 7) { float n = max(1.0, floor(TAU * (laneP + 0.5))); float w = (laneSpeed(laneP) - 1.0) * 0.4 + 0.15; fr = vec2(fract(r / cs), fract((a / TAU - t * w) * n)); }
    else fr = fract(qPix);
    vec2 off = vec2(fr.x < 0.5 ? -1.0 : 0.0, fr.y < 0.5 ? -1.0 : 0.0);
    // how many places to look at: 2 x 2 for small particles, more when they are big or the links long
    float radMaxC = size / spacing * (1.0 + (pump + 1.2 * cz) * 0.8) * (cz > 0.5 ? 2.5 : 1.0) * 0.5 * (gFlow == 3 ? 4.0 : (gFlow == 4 ? 2.0 : 1.0));
    float connRange = connE > 0.0 ? linkDistance : 0.0;
    int W = int(clamp(ceil(2.0 * max(radMaxC, connRange * 0.5)) + 1.0, 2.0, 6.0));
    off -= float((W - 2) / 2);
    if (gFlow == 4) off.x = 0.0;      // rays sit at whole lanes: the two around are floor and floor + 1
    vec4 acc = vec4(0.0);           // premultiplied
    vec2 pts[9];
    vec3 pcs[9];
    float pok[9];
    for (int k = 0; k < 9; k++) pok[k] = 0.0;
    float halo = 0.0;
    vec3 haloC = vec3(0.0);
    for (int k = 0; k < 36; k++) {
        if (k >= W * W) break;
        int kx = k / W, ky = k - (k / W) * W;
        float o1 = float(kx) + off.x, o2 = float(ky) + off.y;
        // the inner 3 x 3 (or the 2 x 2) also go into the network
        int cx = W <= 3 ? kx : kx - (W - 3) / 2, cy = W <= 3 ? ky : ky - (W - 3) / 2;
        int slot = (cx >= 0 && cx < 3 && cy >= 0 && cy < 3) ? cx * 3 + cy : -1;
        // the candidate's cell id and its place on the screen
        vec2 cell;
        vec2 pi;
        float sizeMul = 1.0;
        vec2 dir = vec2(1.0, 0.0);
        if (gFlow == 4) {                       // explosion: rays (lanes) with own speeds
            float lane = laneP + o1;
            float v = laneSpeed(mod(lane, K)) * 0.6;   // 3 v = 1.8 laneSpeed
            float along = floor(r / cs - t * v * 3.0) + o2;
            cell = vec2(along, mod(lane, K));
            vec2 j = hash42(cell + 1.3).xy - 0.5;
            float rr = (along + 0.5 + j.x * 0.6 + t * v * 3.0) * cs;
            float ang = (lane + j.y * 0.4) * TAU / K;
            dir = vec2(cos(ang), sin(ang));
            pi = rr * dir;
            sizeMul = 0.5 + 1.5 * clamp(rr * 1.4, 0.0, 1.0);
            if (rr < 0.0) continue;
        } else if (gFlow == 5) {                // rain: columns with own speeds
            float lane = laneP + o1;
            float v = laneSpeed(lane);
            float along = floor(p.y / cs + t * v * 2.0) + o2;
            cell = vec2(lane, along);
            vec2 j = hash42(cell + 1.3).xy - 0.5;
            pi = vec2((lane + 0.5 + j.x * 0.4) * cs, (along + 0.5 + j.y * 0.6 - t * v * 2.0) * cs);
            dir = vec2(0.0, -1.0);
        } else if (gFlow == 7) {                // orbit rings: every ring its own count and speed
            float ring = laneP + o1;
            if (ring < 0.0) continue;
            float n = max(1.0, floor(TAU * (ring + 0.5)));
            float w = (laneSpeed(ring) - 1.0) * 0.4 + 0.15;
            float along = floor((a / TAU - t * w) * n) + o2;
            cell = vec2(ring, mod(along, n));
            vec2 j = hash42(cell + 1.3).xy - 0.5;
            float ang = ((along + 0.5 + j.y * 0.3) / n + t * w) * TAU;
            float rr = (ring + 0.5 + j.x * 0.4) * cs;
            dir = vec2(-sin(ang), cos(ang)) * sign(w);
            pi = rr * vec2(cos(ang), sin(ang));
        } else {
            cell = floor(qPix) + vec2(o1, o2);
            vec2 j = hash42(cell + 1.3).xy - 0.5;
            // the particle's own wobble
            vec4 hw = hash42(cell + 4.1);
            vec2 wob = gTurb * 0.2 * vec2(sin(t * (1.0 + hw.x) + hw.y * 6.3), cos(t * (1.2 + hw.z) + hw.w * 6.3));
            vec2 qc = cell + 0.5 + clamp(j * 0.5 + wob, -0.45, 0.45);
            if (gFlow == 0) { vec2 q = qc * cs; pi = q + swirl(q, t); dir = normalize(swirl(q, t + 0.1) - swirl(q, t - 0.1) + vec2(1e-4)); }
            else if (gFlow == 1) { pi = qc * cs - scroll; dir = normalize(vec2(3.0, 1.0)); }
            else if (gFlow == 2) { vec2 q = qc * cs; float rq = length(q); pi = rot(vortexAngle(rq, t)) * q; dir = normalize(vec2(-pi.y, pi.x)); }
            else if (gFlow == 3) {
                float rr = exp((qc.x + t * 0.6) * TAU / K);
                float ang = qc.y * TAU / K;
                dir = vec2(cos(ang), sin(ang));
                pi = rr * dir;
                sizeMul = clamp(rr * 2.5, 0.05, 4.0);           // closer = bigger
            } else {                              // wave lattice
                float ph = dot(cell, vec2(0.45, 0.3)) - t * 3.0;
                vec2 off = gTurb * 0.45 * vec2(sin(ph), cos(ph * 0.7)) ;
                pi = (cell + 0.5 + j * 0.15 + off) * cs;
                dir = normalize(vec2(cos(ph), -0.7 * sin(ph * 0.7)) + vec2(1e-4));
            }
        }
        vec4 hA = hash42(cell + 0.17);       // exists, size, color, shape
        vec4 hB = hash42(cell + 8.8);        // spin direction, spin phase, flicker, teleport
        if (hA.x > density) continue;
        // glitch: positions snap to steps, some teleport
        if (glE > 0.0) {
            float st = cs * glE * 0.5;
            if (st > px) pi = floor(pi / st + 0.5) * st;
            if (hash21(cell + ev * 0.73) < glE * 0.08) pi += (vec2(hash21(cell + ev), hash21(cell - ev)) - 0.5) * cs * 3.0 * glE;
        }
        // the beat: they burst outwards
        pi *= 1.0 + 0.06 * pumpE * env;

        float hs = hA.y;
        float rad = size * px * R.y / 1080.0 * 0.5 * (1.0 - sizeVar * hs) * sizeMul * (1.0 + pumpE * env * 0.8);
        rad = min(rad, cs * sizeMul * (float(W) - 1.0) * 0.5);
        if (connE > 0.0 && slot >= 0) { pts[slot] = pi; pcs[slot] = palCol(hA.z); pok[slot] = 1.0; }
        // far away: this particle cannot touch the pixel (the costly part below is skipped)
        float reachR = rad * (cz > 0.5 ? 2.5 : 1.0) * 1.9 + 2.0 * px + (glow > 0.0 ? 6.0 * px + rad * glow * 3.0 : 0.0);
        if (length(p - pi) > reachR) continue;
        if (cz > 0.5 && hash21(cell + floor(TIME * 12.0)) < (cz - 0.5) * 0.3) rad *= 2.5;     // flicker
        int sh = shape == 6 ? int(hA.w * 6.0) : shape;
        float spin = spinAmount * TIME * (hB.x - 0.5) * 4.0 + hB.y * 6.3;
        vec2 d = p - pi;
        if (sh == 5) d = vec2(dot(d, dir), dot(d, vec2(-dir.y, dir.x)));      // dashes along the motion
        else d = rot(spin) * d;
        d /= max(rad, 1e-5);
        float sd;
        if (sh == 0) sd = length(d) - 1.0;
        else if (sh == 1) sd = sdBox(d, vec2(0.8));
        else if (sh == 2) sd = sdTri(d * 1.1);
        else if (sh == 3) sd = min(sdBox(d, vec2(1.0, 0.28)), sdBox(d, vec2(0.28, 1.0)));
        else if (sh == 4) sd = abs(length(d) - 0.78) - 0.22;
        else sd = sdBox(d, vec2(1.8, 0.32));
        float aa = px / max(rad, 1e-5);
        float cov = 1.0 - smoothstep(-aa, aa, sd);
        vec3 c = palCol(hA.z);
        if (cz > 0.6) c = hue(hA.z + bn * 0.17);
        acc = acc + vec4(c, 1.0) * cov * (1.0 - acc.a);
        if (glow > 0.0 && palette != 4) { float gl = glow * exp(-max(sd, 0.0) * rad / (rad + 4.0 * px) * 1.5) * 0.5; if (gl > halo) { halo = gl; haloC = c; } }
    }

    // connections: lines between neighbors that are close enough
    if (connE > 0.0) {
        float maxD = cs * linkDistance;
        float lw = max(0.7, 1.0 + connE) * px;
        for (int i = 0; i < 9; i++) {
            if (pok[i] < 0.5) continue;
            for (int j = i + 1; j < 9; j++) {
                if (pok[j] < 0.5) continue;
                float L = length(pts[i] - pts[j]);
                if (L > maxD) continue;
                float dd = segDist(p, pts[i], pts[j]);
                float k = (1.0 - smoothstep(lw - px, lw + px, dd)) * (1.0 - L / maxD) * connE;
                vec3 c = mix(pcs[i], pcs[j], 0.5);
                acc = acc + vec4(c, 1.0) * k * (1.0 - acc.a);
            }
        }
    }
    acc.rgb += haloC * halo * (1.0 - acc.a);
    acc.a = max(acc.a, clamp(halo, 0.0, 1.0) * 0.8);

    // trails: the last frame, fading (frame rate independent), smeared in blocks by the glitch
    if (trailE > 0.0 && FRAMEINDEX > 1) {
        vec2 uv = isf_FragNormCoord;
        if (glE > 0.3) {
            vec2 bc = floor(uv * vec2(16.0, 9.0));
            if (hash21(bc + ev * 0.29) < (glE - 0.3) * 0.5) uv += (vec2(hash21(bc + ev), hash21(bc - ev)) - 0.5) * 0.01;
        }
        vec4 prev = IMG_NORM_PIXEL(frameBuf, uv);
        float keep = pow(mix(0.6, 0.985, trailE), clamp(TIMEDELTA * 60.0, 0.1, 4.0));
        prev = max(prev * keep - 1.0 / 255.0, 0.0);
        acc = acc + prev * (1.0 - acc.a);
    }
    gl_FragColor = clamp(acc, 0.0, 1.0);
}
