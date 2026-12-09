/*{
  "DESCRIPTION": "Planetary systems drawn in pencil on paper: several solar systems drifting through the picture, planets at irregular distances on Kepler ellipses, moons, hatched shading, sketchy wobbling orbit lines, and travelers that switch orbits and hop between the systems, their trails drawn as they go.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "graphic", "drawing"],
  "INPUTS": [
    { "NAME": "systems", "LABEL": "Solar systems", "TYPE": "float", "DEFAULT": 3.0, "MIN": 1.0, "MAX": 6.0,
      "DESCRIPTION": "How many solar systems, each with its own star, drifting through the picture." },
    { "NAME": "planets", "LABEL": "Planets", "TYPE": "float", "DEFAULT": 3.0, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "Planets per system." },
    { "NAME": "moons", "LABEL": "Moons", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Moons per planet (the inner planets get fewer)." },
    { "NAME": "travelers", "LABEL": "Travelers", "TYPE": "float", "DEFAULT": 5.0, "MIN": 0.0, "MAX": 16.0,
      "DESCRIPTION": "Small objects that keep switching orbits and hopping between the systems, drawing their trails." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "How fast the planets, moons and travelers go. Inner orbits are always faster." },
    { "NAME": "drift", "LABEL": "System drift", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "How fast the solar systems themselves move through the picture. 0 = they stay." },
    { "NAME": "wander", "LABEL": "Wander", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "How far the systems drift from their places." },
    { "NAME": "spacing", "LABEL": "Spacing", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How irregular the distances between the planets are: 0 = evenly spaced, 1 = wild gaps and close pairs." },
    { "NAME": "eccentricity", "LABEL": "Eccentricity", "TYPE": "float", "DEFAULT": 0.2, "MIN": 0.0, "MAX": 0.95,
      "DESCRIPTION": "How elongated the planets' orbits are: 0 = circles, high = long ellipses." },
    { "NAME": "tilt", "LABEL": "Tilt", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.0, "MAX": 0.95,
      "DESCRIPTION": "Looks at the systems from the side: 0 = from straight above, high = flat ellipses." },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.1, "MAX": 6.0,
      "DESCRIPTION": "Size of everything." },
    { "NAME": "systemSize", "LABEL": "System size", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.05, "MAX": 1.5,
      "DESCRIPTION": "Radius of a solar system (part of the picture height)." },
    { "NAME": "switchRate", "LABEL": "Orbit changes", "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 5.0,
      "DESCRIPTION": "How often a traveler leaves its orbit (per second). 0 = they stay." },
    { "NAME": "hop", "LABEL": "Hops between systems", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The chance that a traveler's next orbit lies in another solar system: it crosses over in a curve." },
    { "NAME": "transfer", "LABEL": "Transfer time", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.05, "MAX": 1.0,
      "DESCRIPTION": "How much of its time a traveler spends on the way to the new orbit." },
    { "NAME": "trail", "LABEL": "Trails", "TYPE": "float", "DEFAULT": 0.7, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Length of the travelers' trails (seconds of their path)." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.2, "MAX": 8.0,
      "DESCRIPTION": "Width of the pencil lines." },
    { "NAME": "wobble", "LABEL": "Hand wobble", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 6.0,
      "DESCRIPTION": "How unsteady the hand is: 0 = ruler-straight, high = loose, shaky lines." },
    { "NAME": "pressure", "LABEL": "Pressure", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.1, "MAX": 2.0,
      "DESCRIPTION": "How hard the pencil presses: darker, fuller lines." },
    { "NAME": "strokes", "LABEL": "Strokes", "TYPE": "float", "DEFAULT": 2.0, "MIN": 1.0, "MAX": 3.0,
      "DESCRIPTION": "How many times every line is drawn over, each a little off: 1 = clean, 3 = sketchy." },
    { "NAME": "hatching", "LABEL": "Hatching", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "Hatched shading on the side of planets and moons away from their star; above 1 cross-hatched and denser." },
    { "NAME": "orbitLines", "LABEL": "Orbit lines", "TYPE": "float", "DEFAULT": 0.55, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How strongly the orbits are drawn (light construction lines). 0 = no orbits." },
    { "NAME": "grain", "LABEL": "Paper grain", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The paper's texture: the graphite breaks up on it, and the paper itself is slightly uneven." },
    { "NAME": "accent", "LABEL": "Red pencil", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The stars drawn with a colored pencil (the accent color). 0 = all graphite." },
    { "NAME": "seed", "LABEL": "Universe", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Other systems, orbits and paths. Whole numbers." },
    { "NAME": "pencilColor", "LABEL": "Pencil color", "TYPE": "color", "DEFAULT": [0.15, 0.15, 0.17, 1.0],
      "DESCRIPTION": "The graphite." },
    { "NAME": "accentColor", "LABEL": "Accent color", "TYPE": "color", "DEFAULT": [0.8, 0.25, 0.18, 1.0],
      "DESCRIPTION": "The colored pencil for the stars." },
    { "NAME": "paperColor", "LABEL": "Paper color", "TYPE": "color", "DEFAULT": [0.94, 0.92, 0.87, 1.0],
      "DESCRIPTION": "The paper." },
    { "NAME": "paperAlpha", "LABEL": "Paper (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "1 = paper, 0 = only the pencil lines over the layer below (mix type A)." }
  ],
  "DOC": [
    "The sibling of orbits, drawn by hand: every line wobbles a little, presses harder and softer, breaks up on the paper grain and is drawn over a few times. Several solar systems drift through the picture; the planets keep irregular distances; the travelers switch orbits and now and then cross over to another system.",
    "",
    "## Tips",
    "",
    "- **Clean technical drawing:** Strokes 1, Hand wobble 0.2, Paper grain 0.2, Hatching 0.5.",
    "- **Busy notebook page:** Solar systems 5, Travelers 14, Hops 0.8, Trails 2.",
    "- **Pencil over a clip:** Paper 0 and mix type A: only the graphite lies on the layer below.",
    "- **Blueprint:** Paper color dark blue, Pencil color white, Red pencil 0.",
    "",
    "## Speed",
    "",
    "Every system, orbit and trail is drawn with several pencil strokes: on a laptop GPU the defaults take a large part of a frame. Fewer systems, travelers and strokes make it lighter. Loading it takes about half a second the first time (the shader is big), so load it before it goes live."
  ]
}*/

// Units: the picture height. A system's plane is seen tilted: (x, y) of the plane is drawn at
// (x, y * flatK). Lines are measured in the plane, bodies drawn as circles on the screen. Every line
// goes through pencil(): wobble, pressure, grain, a few strokes.

#define MAX_SYS 6
#define MAX_PLANETS 8
#define MAX_MOONS 3
#define MAX_TRAVELERS 16
#define TAU 6.2831853

float hash11(float n) {
    n = fract(n * 0.1031 + 0.37);
    n *= n + 33.33;
    n *= n + n;
    return fract(n);
}
float hash12(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
// smooth 1D noise, -0.5..0.5
float noise1(float x) {
    float i = floor(x), f = fract(x);
    float u = f * f * (3.0 - 2.0 * f);
    return mix(hash11(i), hash11(i + 1.0), u) - 0.5;
}

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
float kepler(float r) { r = max(r, 0.01); return 1.0 / (r * sqrt(r)); }

float sdEllipseApprox(vec2 p, vec2 ab) {
    float k0 = length(p / ab);
    float k1 = length(p / (ab * ab));
    return k0 * (k0 - 1.0) / max(k1, 1e-5);
}
float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    return length(pa - ba * clamp(dot(pa, ba) / max(dot(ba, ba), 1e-8), 0.0, 1.0));
}

// globals for the drawing
float gPx, gLw, gGrain, gFlat;
vec2 gFrag;

// a pencil line: d = distance to the ideal line, u = position along it (for wobble and pressure),
// strength 0..1; returns the coverage of graphite
float pencil(float d, float u, float strength, float id) {
    // clearly away from the line (wobble included): no graphite, and no work
    if (abs(d) > gLw * (3.0 + 4.0 * wobble) + gPx * 3.0) return 0.0;
    int ns = int(clamp(floor(strokes + 0.5), 1.0, 3.0));
    float cov = 0.0;
    for (int k = 0; k < 3; k++) {
        if (k >= ns) break;
        float fk = float(k) + id * 7.3;
        // the hand: a slow drift and a faster shake, each stroke a little off the others
        float off = (noise1(u * 3.0 + fk * 11.1) * 1.6 + noise1(u * 17.0 + fk * 5.3) * 0.5) * wobble * gLw * 1.6
                  + (float(k) - 0.5 * float(ns - 1)) * gLw * 0.9 * wobble;
        // pressure: thicker and darker in places
        float pr = clamp(pressure * (0.75 + 0.6 * noise1(u * 2.3 + fk * 3.7)), 0.05, 2.0);
        float w = gLw * (0.55 + 0.45 * pr);
        float c = 1.0 - smoothstep(w, w + gPx * 1.3, abs(d + off));
        cov = max(cov, c * min(pr, 1.0) * (k == 0 ? 1.0 : 0.65));
    }
    // graphite breaks up on the paper grain
    float g = hash12(floor(gFrag * 0.9));
    cov *= mix(1.0, smoothstep(0.1, 0.65, g), gGrain * 0.8);
    return cov * strength;
}

// hatching inside a disc (screen q relative to its center, radius r) on the side away from the star
float hatch(vec2 q, float r, vec2 toStar, float id) {
    if (hatching <= 0.0) return 0.0;
    float shadeSide = smoothstep(-0.1 * r, 0.25 * r, -dot(q, toStar) - 0.15 * r);
    if (shadeSide <= 0.0) return 0.0;
    float spacing = gLw * mix(6.0, 3.0, clamp(hatching - 1.0, 0.0, 1.0)) + gPx * 2.0;
    float h1 = abs(fract((q.x + q.y) / spacing + id) - 0.5) * spacing;
    float cov = 1.0 - smoothstep(gLw * 0.35, gLw * 0.35 + gPx, h1);
    if (hatching > 1.0) {
        float h2 = abs(fract((q.x - q.y) / spacing + id * 1.7) - 0.5) * spacing;
        cov = max(cov, (1.0 - smoothstep(gLw * 0.35, gLw * 0.35 + gPx, h2)) * clamp(hatching - 1.0, 0.0, 1.0));
    }
    return cov * shadeSide * min(hatching, 1.0) * 0.8;
}

// a solar system: center (it drifts), radius
vec2 sysCenter(int s, float t) {
    float fs = float(s) + seed * 3.0;
    float aspect = RENDERSIZE.x / RENDERSIZE.y;
    float n = clamp(floor(systems + 0.5), 1.0, float(MAX_SYS));
    // even slots across the picture, jittered; a slow drift around them
    vec2 home = vec2(((float(s) + 0.2 + 0.6 * hash11(fs * 3.7)) / n - 0.5) * aspect * 0.85, (hash11(fs * 5.3) - 0.5) * 0.7);
    float td = t * drift;
    vec2 path = vec2(sin(td * (0.5 + 0.4 * hash11(fs * 1.9)) + fs * 2.0) + 0.5 * sin(td * 1.3 + fs),
                     cos(td * (0.4 + 0.5 * hash11(fs * 2.3)) + fs * 1.3) + 0.5 * cos(td * 0.9 + fs * 0.7));
    return home + path * 0.13 * wander;
}

// planet k of system s: half axis, eccentricity, perihelion, phase; irregular spacing
void planetOrbit(int s, int k, int n, out float a, out float e, out float w, out float ph) {
    float fs = float(s) * 17.0 + seed * 7.0;
    float R = systemSize;
    // cumulative gaps: even (spacing 0) .. wild (spacing 1)
    float total = 0.0, upto = 0.0;
    for (int i = 0; i < MAX_PLANETS; i++) {
        if (i >= n) break;
        float h = hash11(fs + float(i) * 3.3);
        float g = mix(1.0, 0.15 + 2.6 * h * h, spacing);
        total += g;
        if (i <= k) upto = total;
    }
    a = R * (0.18 + 0.82 * upto / max(total, 1e-4));
    e = eccentricity * (0.3 + 0.7 * hash11(fs + float(k) * 5.1));
    w = hash11(fs + float(k) * 2.9) * TAU;
    ph = hash11(fs + float(k) * 7.7) * TAU;
}

vec2 planetPos(float a, float e, float w, float ph, float t) {
    float M = ph + 0.18 * speed * kepler(a / max(systemSize, 0.05) * 0.5) * t;
    float E = M;
    for (int i = 0; i < 4; i++) E = E - (E - e * sin(E) - M) / (1.0 - e * cos(E));
    return rot(w) * (a * vec2(cos(E) - e, sqrt(1.0 - e * e) * sin(E)));
}

// travelers: in segment `seg` they circle system sysOf() at radius radOf()
int sysOf(int j, float seg, int nsys) {
    float h = hash11(float(j) * 3.9 + seg * 6.7 + seed * 2.0);
    int home = int(floor(hash11(float(j) * 8.1 + seed) * float(nsys)));
    if (h < hop) return int(floor(hash11(float(j) * 2.7 + seg * 4.1 + seed) * float(nsys)));
    return home;
}
float radOf(int j, float seg) { return systemSize * mix(0.25, 1.05, hash11(float(j) * 4.7 + seg * 9.1 + seed * 3.0)); }
vec2 onOrbit(int j, float seg, float t, int nsys) {
    int s = sysOf(j, seg, nsys);
    float r = radOf(j, seg);
    float an = hash11(float(j) * 2.1 + seg * 5.3 + seed) * TAU + 0.18 * speed * kepler(r / max(systemSize, 0.05) * 0.5) * t;
    vec2 c = sysCenter(s, t);
    return c + r * vec2(cos(an), sin(an));
}
// position in the plane (systems' planes all share the tilt): on the orbit, or crossing to the next
vec2 travelerPos(int j, float t, int nsys) {
    float rate = max(switchRate, 1e-3) * (0.6 + 0.8 * hash11(float(j) * 6.1 + seed));
    float u = t * rate + hash11(float(j) * 1.9) * 3.0;
    float seg = switchRate > 0.0 ? floor(u) : 0.0;
    float f = fract(u);
    vec2 p0 = onOrbit(j, seg, t, nsys);
    float tr = clamp(transfer, 0.05, 1.0);
    float e = switchRate > 0.0 ? smoothstep(1.0 - tr, 1.0, f) : 0.0;
    if (e <= 0.0) return p0;
    vec2 p1 = onOrbit(j, seg + 1.0, t, nsys);
    // a curved crossing: straight blend plus a bulge to the side
    vec2 dv = p1 - p0;
    vec2 nrm = vec2(-dv.y, dv.x);
    return mix(p0, p1, e) + nrm * sin(e * 3.14159265) * 0.35;
}

void over(inout vec3 pm, inout float a, vec3 c, float m) {
    pm = c * m + pm * (1.0 - m);
    a = m + a * (1.0 - m);
}

void main() {
    gFrag = gl_FragCoord.xy;
    vec2 sp = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y / zoom;
    gFlat = 1.0 - tilt * 0.85;
    vec2 p = vec2(sp.x, sp.y / gFlat);
    gPx = 1.2 / RENDERSIZE.y / zoom;
    gLw = lineWidth * gPx * 0.8;
    gGrain = grain;
    float t = TIME;
    int nsys = int(clamp(floor(systems + 0.5), 1.0, float(MAX_SYS)));
    int np = int(clamp(floor(planets + 0.5), 0.0, float(MAX_PLANETS)));
    int nm = int(clamp(floor(moons + 0.5), 0.0, float(MAX_MOONS)));
    int nt = int(clamp(floor(travelers + 0.5), 0.0, float(MAX_TRAVELERS)));

    // the paper: its color, slightly uneven with the grain
    float pg = hash12(floor(gl_FragCoord.xy * 0.5)) * 0.5 + hash12(floor(gl_FragCoord.xy * 0.08)) * 0.5;
    vec3 paper = paperColor.rgb * (1.0 - grain * 0.06 * pg);
    // graphite coverage, the accent's coverage
    float gr = 0.0;
    float ac = 0.0;

    for (int s = 0; s < MAX_SYS; s++) {
        if (s >= nsys) break;
        vec2 C = sysCenter(s, t);
        vec2 q = p - C;
        // far from this system: skip it
        if (length(q) > systemSize * 1.25 + gLw * 8.0) continue;
        float fs = float(s) * 17.0 + seed * 7.0;
        // the star: a sketched circle and short rays
        vec2 sq = vec2(sp.x - C.x, sp.y - C.y * gFlat);
        float rs = systemSize * 0.09;
        float ang = atan(sq.y, sq.x);
        float ring = pencil(length(sq) - rs, ang * 2.0 + fs, 1.0, fs);
        float rays = 0.0;
        float ra = fract(ang / TAU * 12.0 + fs) - 0.5;
        float rr = length(sq);
        if (rr > rs * 1.35 && rr < rs * 1.9) rays = pencil(abs(ra) * rr * TAU / 12.0, rr * 40.0, 0.8, fs + 3.0);
        ac = max(ac, max(ring, rays) * accent);
        gr = max(gr, max(ring, rays) * (1.0 - accent));
        // planets
        for (int k = 0; k < MAX_PLANETS; k++) {
            if (k >= np) break;
            float a, e, w, ph;
            planetOrbit(s, k, np, a, e, w, ph);
            // the orbit: a light construction line
            if (orbitLines > 0.0) {
                vec2 oq = rot(-w) * q + vec2(a * e, 0.0);
                float od = sdEllipseApprox(oq, vec2(a, a * sqrt(1.0 - e * e)));
                if (abs(od) < gLw * 8.0)
                    gr = max(gr, pencil(od, atan(oq.y, oq.x) * 3.0 + float(k), orbitLines * 0.6, fs + float(k)));
            }
            vec2 P = C + planetPos(a, e, w, ph, t);
            vec2 S = vec2(P.x, P.y * gFlat);
            vec2 pq = sp - S;
            float rp = systemSize * (0.035 + 0.035 * hash11(fs + float(k) * 8.3));
            if (length(pq) > rp * 6.0 + gLw * 8.0) continue;
            vec2 toStar = normalize(vec2(C.x, C.y * gFlat) - S + 1e-5);
            // outline and hatching
            float pa = atan(pq.y, pq.x);
            gr = max(gr, pencil(length(pq) - rp, pa * 2.0 + float(k), 1.0, fs + float(k) * 2.0));
            if (length(pq) < rp) gr = max(gr, hatch(pq, rp, toStar, float(k) * 0.37));
            // a ring now and then
            if (hash11(fs + float(k) * 9.7) < 0.35) {
                vec2 rq = rot(0.3) * pq;
                float d = sdEllipseApprox(rq, vec2(rp * 2.0, rp * 2.0 * gFlat * 0.45));
                if (!(length(pq) < rp && rq.y > 0.0)) gr = max(gr, pencil(d, atan(rq.y, rq.x) * 2.0, 0.85, fs + float(k) * 5.0));
            }
            // moons
            int km = min(nm, k);
            for (int m = 0; m < MAX_MOONS; m++) {
                if (m >= km) break;
                float hm = hash11(fs + float(k) * 3.1 + float(m));
                float rm = rp * (2.2 + 1.2 * float(m) + hm);
                float an = hm * TAU + t * speed * (2.2 - 0.4 * float(m));
                vec2 M = P + rm * vec2(cos(an), sin(an));
                vec2 mq = sp - vec2(M.x, M.y * gFlat);
                float rmm = rp * 0.35;
                gr = max(gr, pencil(length(mq) - rmm, atan(mq.y, mq.x) + hm * 9.0, 0.9, fs + hm * 30.0));
                if (length(mq) < rmm) gr = max(gr, hatch(mq, rmm, toStar, hm));
            }
        }
    }

    // travelers and their trails. The trail is drawn from the traveler's state now (cheap): an arc
    // behind it on its orbit, and during a crossing the crossing curve from where it left, plus the
    // arc it came along before (the systems' slow drift during the trail is left out)
    for (int j = 0; j < MAX_TRAVELERS; j++) {
        if (j >= nt) break;
        float rate = max(switchRate, 1e-3) * (0.6 + 0.8 * hash11(float(j) * 6.1 + seed));
        float uu = t * rate + hash11(float(j) * 1.9) * 3.0;
        float seg = switchRate > 0.0 ? floor(uu) : 0.0;
        float f = fract(uu);
        float tr = clamp(transfer, 0.05, 1.0);
        float e = switchRate > 0.0 ? smoothstep(1.0 - tr, 1.0, f) : 0.0;
        // the orbit it is on (or leaving)
        int s0 = sysOf(j, seg, nsys);
        float r0 = radOf(j, seg);
        float w0 = 0.18 * speed * kepler(r0 / max(systemSize, 0.05) * 0.5);
        float an0 = hash11(float(j) * 2.1 + seg * 5.3 + seed) * TAU + w0 * t;
        vec2 c0 = sysCenter(s0, t);
        vec2 p0 = c0 + r0 * vec2(cos(an0), sin(an0));
        vec2 T = p0;
        vec2 p1 = p0;
        if (e > 0.0) {
            p1 = onOrbit(j, seg + 1.0, t, nsys);
            vec2 dv = p1 - p0;
            T = mix(p0, p1, e) + vec2(-dv.y, dv.x) * sin(e * 3.14159265) * 0.35;
        }
        // the dot
        vec2 Ts = vec2(T.x, T.y * gFlat);
        float dd = length(sp - Ts) - gLw * 3.5 - systemSize * 0.008;
        gr = max(gr, 1.0 - smoothstep(-gPx, gPx, dd));
        if (trail <= 0.0) continue;
        // seconds since the crossing began (0 when on the orbit)
        float since = e > 0.0 ? (f - (1.0 - tr)) / rate : 0.0;
        float arcTime = max(trail - since, 0.0);
        // the arc behind p0 on its orbit
        if (arcTime > 0.0) {
            vec2 q = p - c0;
            float pr = length(q);
            float span = w0 * arcTime;
            float behind = mod(an0 - atan(q.y, q.x), TAU);
            float d = (span >= TAU || behind <= span) ? pr - r0 : 1e5;
            float fadeK = 1.0 - (since + behind / max(w0, 1e-4)) / trail;
            if (d < 1e4) gr = max(gr, pencil(d, behind * 2.0 + float(j) * 3.0, clamp(fadeK, 0.0, 1.0), float(j) + 40.0));
        }
        // the crossing so far
        if (e > 0.0 && since > 0.0) {
            vec2 dv = p1 - p0;
            vec2 nrm = vec2(-dv.y, dv.x);
            vec2 prev = p0;
            for (int k = 1; k <= 8; k++) {
                float ek = e * float(k) / 8.0;
                vec2 cur = mix(p0, p1, ek) + nrm * sin(ek * 3.14159265) * 0.35;
                float d = segDist(p, prev, cur);
                // fade: the older part (near p0) is fainter
                float fadeK = 1.0 - since * (1.0 - float(k) / 8.0) / trail;
                gr = max(gr, pencil(d, float(k) * 0.9 + float(j) * 3.0, clamp(fadeK, 0.0, 1.0), float(j) + 60.0));
                prev = cur;
            }
        }
    }

    // composition: graphite and the colored pencil on the paper
    vec3 pm = paper * paperAlpha;
    float al = paperAlpha;
    over(pm, al, accentColor.rgb, clamp(ac, 0.0, 1.0));
    over(pm, al, pencilColor.rgb, clamp(gr, 0.0, 1.0));
    gl_FragColor = vec4(clamp(pm / max(al, 1e-4), 0.0, 1.0), al);
}
