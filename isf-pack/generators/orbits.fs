/*{
  "DESCRIPTION": "A planetary system in a reduced, graphic style: flatK planets on Kepler ellipses around a star (fast close in, slow far out), moons circling them, travelers that keep switching orbits with swinging transfers, their trails and all orbits painted as thin lines.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "geometric", "graphic"],
  "INPUTS": [
    { "NAME": "planets", "LABEL": "Planets", "TYPE": "float", "DEFAULT": 4.0, "MIN": 0.0, "MAX": 8.0,
      "DESCRIPTION": "How many planets circle the star." },
    { "NAME": "moons", "LABEL": "Moons", "TYPE": "float", "DEFAULT": 2.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Moons per planet (the inner planets get fewer)." },
    { "NAME": "travelers", "LABEL": "Travelers", "TYPE": "float", "DEFAULT": 5.0, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "Small objects that keep changing orbits, leaving trails." },
    { "NAME": "speed", "LABEL": "Speed", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "How fast the whole system runs. Inner orbits are always faster than outer ones." },
    { "NAME": "switchRate", "LABEL": "Orbit changes", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 5.0,
      "DESCRIPTION": "How often a traveler leaves its orbit for another one (per second). 0 = they stay." },
    { "NAME": "transfer", "LABEL": "Transfer time", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.05, "MAX": 1.0,
      "DESCRIPTION": "How much of its time a traveler spends swinging over to the new orbit: low = quick jumps, 1 = always on the move." },
    { "NAME": "eccentricity", "LABEL": "Eccentricity", "TYPE": "float", "DEFAULT": 0.25, "MIN": 0.0, "MAX": 0.95,
      "DESCRIPTION": "How elongated the planets' orbits are: 0 = circles, high = long ellipses where the planet races past the star." },
    { "NAME": "tilt", "LABEL": "Tilt", "TYPE": "float", "DEFAULT": 0.45, "MIN": 0.0, "MAX": 0.95,
      "DESCRIPTION": "Looks at the system from the side: 0 = from straight above (circles), high = flatK ellipses." },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.1, "MAX": 6.0,
      "DESCRIPTION": "Size of the whole system." },
    { "NAME": "bodySize", "LABEL": "Body size", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.1, "MAX": 5.0,
      "DESCRIPTION": "Size of the star, planets and moons." },
    { "NAME": "lines", "LABEL": "Orbit lines", "TYPE": "float", "DEFAULT": 0.55, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How bright the orbits are painted. 0 = no orbits." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.2, "MAX": 8.0,
      "DESCRIPTION": "Thickness of the orbit lines and trails." },
    { "NAME": "dashes", "LABEL": "Dashes", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Dashed orbit lines: 0 = solid, 1 = short dashes." },
    { "NAME": "trail", "LABEL": "Trails", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "Length of the travelers' trails (seconds of their path)." },
    { "NAME": "shade", "LABEL": "Shading", "TYPE": "float", "DEFAULT": 0.6, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The dark side of the planets and moons, away from the star. 0 = flatK discs." },
    { "NAME": "rings", "LABEL": "Rings", "TYPE": "float", "DEFAULT": 0.5, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The chance that a planet has rings." },
    { "NAME": "seed", "LABEL": "System", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "Another planetary system: orbits, sizes, colors. Whole numbers." },
    { "NAME": "starColor", "LABEL": "Star color", "TYPE": "color", "DEFAULT": [1.0, 0.55, 0.15, 1.0],
      "DESCRIPTION": "Color of the star." },
    { "NAME": "colorA", "LABEL": "Planet color 1", "TYPE": "color", "DEFAULT": [0.2, 0.55, 1.0, 1.0],
      "DESCRIPTION": "Planets get colors between color 1 and color 2." },
    { "NAME": "colorB", "LABEL": "Planet color 2", "TYPE": "color", "DEFAULT": [1.0, 0.3, 0.42, 1.0],
      "DESCRIPTION": "Planets get colors between color 1 and color 2." },
    { "NAME": "lineColor", "LABEL": "Line color", "TYPE": "color", "DEFAULT": [0.9, 0.9, 0.92, 1.0],
      "DESCRIPTION": "Color of the orbits, the trails and the travelers." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The black background: 1 = opaque, 0 = transparent, so the layer below shows around the system (mix type A)." }
  ],
  "DOC": [
    "The planets move by Kepler's laws: each on an ellipse with the star in one focus, faster the closer they are, and the inner ones circle faster than the outer ones. The travelers sit on circular orbits and from time to time swing over to another one; their trails paint the transfer. Everything is computed from the time, so it runs the same at any frame rate.",
    "",
    "## Tips",
    "",
    "- **Busy space:** Travelers 12, Orbit changes 1, Transfer time 0.8, Trails 2.",
    "- **Diagram:** Tilt 0, Shading 0, Dashes 0.6, Body size 0.6: a flatK, technical drawing.",
    "- **Comets:** Eccentricity 0.9: the planets race past the star and crawl far out.",
    "- **On the beat:** map Speed to a knob, or animate it with the bpm.",
    "- Background 0 and mix type A put it over a clip.",
    "",
    "## Speed",
    "",
    "The defaults take a large part of a frame on a laptop GPU, most of it in the travelers' trails and the planets. Fewer travelers, shorter trails and fewer moons make it lighter; the star and the orbits alone are light."
  ]
}*/

// Units: the picture height. The orbital plane is seen tilted: a point (x, y) of the plane is drawn
// at (x, y * flatK). Bodies are drawn as circles on the screen; lines are measured in the plane.

#define MAX_PLANETS 8
#define MAX_MOONS 4
#define MAX_TRAVELERS 12
#define TRAIL_STEPS 16
#define TAU 6.2831853

float hash11(float n) {
    n = fract(n * 0.1031 + 0.37);
    n *= n + 33.33;
    n *= n + n;
    return fract(n);
}

mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }

void over(inout vec3 pm, inout float a, vec3 c, float m) {
    pm = c * m + pm * (1.0 - m);
    a = m + a * (1.0 - m);
}

// distance to an ellipse with half axes ab (approximation, good near the line)
float sdEllipseApprox(vec2 p, vec2 ab) {
    float k0 = length(p / ab);
    float k1 = length(p / (ab * ab));
    return k0 * (k0 - 1.0) / max(k1, 1e-5);
}

// a line at distance d (anti-aliased, width lw), dashed along the angle ang (72 dashes a turn)
float lineMask(float d, float ang, float lw, float px) {
    float m = 1.0 - smoothstep(lw, lw + px * 1.5, abs(d));
    if (dashes > 0.0) m *= step(dashes * 0.8, fract(ang * 72.0 / TAU));
    return m;
}

float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    return length(pa - ba * clamp(dot(pa, ba) / max(dot(ba, ba), 1e-8), 0.0, 1.0));
}

// Kepler: mean motion for half axis a
// r^-1.5 without pow
float kepler(float r) { r = max(r, 0.02); return 1.0 / (r * sqrt(r)); }
float meanMotion(float a) { return 0.22 * speed * kepler(a); }

// planet k: half axis, eccentricity, perihelion angle, phase
void planetOrbit(int k, float n, float rMax, out float a, out float e, out float w, out float ph) {
    float fk = float(k) + seed * 7.0;
    a = rMax * (0.25 + 0.75 * (float(k) + 0.5 + 0.35 * (hash11(fk * 3.3) - 0.5)) / max(n, 1.0));
    e = eccentricity * (0.4 + 0.6 * hash11(fk * 5.1));
    w = hash11(fk * 2.9) * TAU;
    ph = hash11(fk * 7.7) * TAU;
}

// position of planet k in the plane at time t (the star at the origin, in a focus)
vec2 planetPos(float a, float e, float w, float ph, float t) {
    float M = ph + meanMotion(a) * t;
    float E = M;
    for (int i = 0; i < 4; i++) E = E - (E - e * sin(E) - M) / (1.0 - e * cos(E));
    vec2 q = a * vec2(cos(E) - e, sqrt(1.0 - e * e) * sin(E));
    return rot(w) * q;
}

// traveler j: circular orbit radius of its segment n
float travelerRadius(int j, float seg, float rMin, float rMax) {
    return mix(rMin, rMax, hash11(float(j) * 4.7 + seg * 9.1 + seed * 3.0));
}
float travelerAngle(int j, float seg, float r, float t) {
    return hash11(float(j) * 2.1 + seg * 5.3 + seed) * TAU + 0.22 * speed * kepler(r) * t;
}
// position of traveler j at time t: on the orbit of its current segment, swinging over to the next
// one near the segment's end (radius and angle eased; the angle the short way round)
vec2 travelerPos(int j, float t, float rMin, float rMax) {
    float rate = max(switchRate, 1e-3) * (0.6 + 0.8 * hash11(float(j) * 6.1 + seed));
    float u = t * rate + hash11(float(j) * 1.9) * 3.0;
    float seg = floor(u);
    if (switchRate <= 0.0) seg = 0.0;
    float f = fract(u);
    float r0 = travelerRadius(j, seg, rMin, rMax);
    float a0 = travelerAngle(j, seg, r0, t);
    float tr = clamp(transfer, 0.05, 1.0);
    float e = switchRate > 0.0 ? smoothstep(1.0 - tr, 1.0, f) : 0.0;
    if (e <= 0.0) return r0 * vec2(cos(a0), sin(a0));
    float r1 = travelerRadius(j, seg + 1.0, rMin, rMax);
    float a1 = travelerAngle(j, seg + 1.0, r1, t);
    float da = mod(a1 - a0 + 3.14159265, TAU) - 3.14159265;
    float r = mix(r0, r1, e);
    float an = a0 + da * e;
    return r * vec2(cos(an), sin(an));
}

void main() {
    vec2 sp = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
    float flatK = 1.0 - tilt * 0.85;
    // screen -> plane
    vec2 p = vec2(sp.x, sp.y / flatK) / zoom;
    float px = 1.2 / RENDERSIZE.y / zoom;
    float lw = lineWidth * px * 0.9;
    float t = TIME;
    float aspect = RENDERSIZE.x / RENDERSIZE.y;
    float rMax = 0.46 * max(aspect, 1.0);
    float bs = bodySize / zoom;

    vec3 pm = vec3(0.0);
    float al = 0.0;

    int np = int(clamp(floor(planets + 0.5), 0.0, float(MAX_PLANETS)));
    int nm = int(clamp(floor(moons + 0.5), 0.0, float(MAX_MOONS)));
    int nt = int(clamp(floor(travelers + 0.5), 0.0, float(MAX_TRAVELERS)));
    float rMin = 0.12, rTrav = rMax * 1.05;

    // planet orbits
    if (lines > 0.0) {
        for (int k = 0; k < MAX_PLANETS; k++) {
            if (k >= np) break;
            float a, e, w, ph;
            planetOrbit(k, float(np), rMax, a, e, w, ph);
            vec2 q = rot(-w) * p + vec2(a * e, 0.0);
            float d = sdEllipseApprox(q, vec2(a, a * sqrt(1.0 - e * e)));
            over(pm, al, lineColor.rgb, lineMask(d, dashes > 0.0 ? atan(q.y, q.x) : 0.0, lw, px) * lines * 0.7);
        }
    }

    // traveler trails: their path over the last seconds, fading
    if (trail > 0.0) {
        for (int j = 0; j < MAX_TRAVELERS; j++) {
            if (j >= nt) break;
            // the trail lies between the radii of the orbits the traveler used in the trail's time
            // (usually one, two during a transfer): pixels outside that ring skip the whole trail
            float rate = max(switchRate, 1e-3) * (0.6 + 0.8 * hash11(float(j) * 6.1 + seed));
            float off = hash11(float(j) * 1.9) * 3.0;
            float s1 = switchRate > 0.0 ? floor(t * rate + off) : 0.0;
            float s0 = switchRate > 0.0 ? floor((t - trail) * rate + off) : 0.0;
            float rLo = 1e5, rHi = 0.0;
            for (int k = 0; k < 8; k++) {
                float sg = s0 + float(k);
                if (sg > s1 + 1.0) break;
                float rr = travelerRadius(j, sg, rMin, rTrav);
                rLo = min(rLo, rr);
                rHi = max(rHi, rr);
            }
            float pr = length(p);
            if (s1 - s0 < 7.0 && (pr < rLo - lw - px * 2.0 || pr > rHi + lw + px * 2.0)) continue;
            // the whole trail on one orbit (no transfer in it): an arc of a circle, exact and cheap
            float tr = clamp(transfer, 0.05, 1.0);
            bool steady = switchRate <= 0.0 || (s0 == s1 && fract(t * rate + off) < 1.0 - tr);
            if (steady) {
                float r0 = travelerRadius(j, s1, rMin, rTrav);
                float w0 = 0.22 * speed * kepler(r0);
                float aEnd = travelerAngle(j, s1, r0, t);
                float span = w0 * trail;
                // the pixel's angle behind the traveler, 0 .. span
                float pa = atan(p.y, p.x);
                float behind = mod(aEnd - pa, TAU);
                float d;
                float fadeK;
                if (span >= TAU || behind <= span) {
                    d = abs(pr - r0);
                    fadeK = 1.0 - behind / max(span, 1e-4);
                } else {
                    vec2 e0 = r0 * vec2(cos(aEnd), sin(aEnd));
                    vec2 e1 = r0 * vec2(cos(aEnd - span), sin(aEnd - span));
                    d = min(length(p - e0), length(p - e1));
                    fadeK = 0.0;
                }
                over(pm, al, lineColor.rgb, (1.0 - smoothstep(lw * 0.8, lw * 0.8 + px * 1.5, d)) * clamp(fadeK, 0.0, 1.0) * 0.85);
                continue;
            }
            vec2 prev = travelerPos(j, t, rMin, rTrav);
            float dt = trail / float(TRAIL_STEPS);
            for (int k = 1; k <= TRAIL_STEPS; k++) {
                vec2 cur = travelerPos(j, t - dt * float(k), rMin, rTrav);
                float d = segDist(p, prev, cur);
                float fadeK = 1.0 - (float(k) - 0.5) / float(TRAIL_STEPS);
                over(pm, al, lineColor.rgb, (1.0 - smoothstep(lw * 0.8, lw * 0.8 + px * 1.5, d)) * fadeK * 0.85);
                prev = cur;
            }
        }
    }

    // the star: a disc with rings of light around it
    {
        float rs = 0.045 * bs;
        vec2 q = vec2(sp.x, sp.y) / zoom;
        float d = length(q) - rs;
        float pulse = 0.5 + 0.5 * sin(t * 2.0 * max(speed, 0.2));
        for (int i = 1; i <= 2; i++) {
            float rr = rs * (1.4 + 0.5 * float(i) + 0.25 * pulse);
            over(pm, al, starColor.rgb, (1.0 - smoothstep(lw, lw + px * 1.5, abs(length(q) - rr))) * 0.5);
        }
        over(pm, al, starColor.rgb, 1.0 - smoothstep(-px, px, d));
    }

    // planets with their moons
    for (int k = 0; k < MAX_PLANETS; k++) {
        if (k >= np) break;
        float a, e, w, ph;
        planetOrbit(k, float(np), rMax, a, e, w, ph);
        vec2 P = planetPos(a, e, w, ph, t);
        float fk = float(k) + seed * 7.0;
        float rp = (0.018 + 0.022 * hash11(fk * 8.3)) * bs;
        vec3 pc = mix(colorA.rgb, colorB.rgb, hash11(fk * 1.3));
        // on the screen: the planet's center
        vec2 S = vec2(P.x, P.y * flatK);
        vec2 q = vec2(sp.x, sp.y) / zoom - S;
        // far from this planet and its moons: nothing of it to draw here
        if (length(q) > rp * 7.5 + lw * 2.0 + px * 3.0) continue;
        // the moons' orbits (circles in the plane around the planet)
        int km = min(nm, k + 1);
        for (int m = 0; m < MAX_MOONS; m++) {
            if (m >= km) break;
            float rm = rp * (2.0 + 1.1 * float(m) + hash11(fk * 3.1 + float(m)));
            if (lines > 0.0) {
                vec2 mp = p - P;
                float d = length(mp) - rm;
                over(pm, al, lineColor.rgb, lineMask(d, dashes > 0.0 ? atan(mp.y, mp.x) : 0.0, lw, px) * lines * 0.45);
            }
        }
        // rings (behind and in front would need two halves; one flatK ellipse reads well)
        bool ringed = hash11(fk * 9.7) < rings;
        if (ringed) {
            vec2 rq = rot(0.35) * q;
            float d = sdEllipseApprox(rq, vec2(rp * 2.1, rp * 2.1 * flatK * 0.45));
            over(pm, al, pc, (1.0 - smoothstep(lw * 1.5, lw * 1.5 + px * 1.5, abs(d))));
        }
        // the planet: a disc, its side away from the star in shade
        float d = length(q) - rp;
        float m = 1.0 - smoothstep(-px, px, d);
        if (m > 0.0) {
            vec2 toStar = normalize(-S + 1e-5);
            float lit = smoothstep(-0.15 * rp, 0.15 * rp, dot(q, toStar) + rp * 0.2);
            over(pm, al, pc * mix(1.0 - shade * 0.85, 1.0, lit), m);
        }
        if (ringed) {
            // the front half of the ring over the planet
            vec2 rq = rot(0.35) * q;
            float d2 = sdEllipseApprox(rq, vec2(rp * 2.1, rp * 2.1 * flatK * 0.45));
            if (rq.y < 0.0) over(pm, al, pc, (1.0 - smoothstep(lw * 1.5, lw * 1.5 + px * 1.5, abs(d2))));
        }
        // moons
        for (int mI = 0; mI < MAX_MOONS; mI++) {
            if (mI >= km) break;
            float hm = hash11(fk * 3.1 + float(mI));
            float rm = rp * (2.0 + 1.1 * float(mI) + hm);
            float an = hm * TAU + t * speed * (2.6 - 0.4 * float(mI));
            vec2 M = P + rm * vec2(cos(an), sin(an));
            vec2 mq = vec2(sp.x, sp.y) / zoom - vec2(M.x, M.y * flatK);
            float rmm = rp * (0.22 + 0.18 * hash11(hm * 17.0));
            float md = length(mq) - rmm;
            float mm = 1.0 - smoothstep(-px, px, md);
            if (mm > 0.0) {
                vec2 toStar = normalize(-vec2(M.x, M.y * flatK) + 1e-5);
                float lit = smoothstep(-0.2 * rmm, 0.2 * rmm, dot(mq, toStar));
                over(pm, al, vec3(0.85) * mix(1.0 - shade * 0.85, 1.0, lit), mm);
            }
        }
    }

    // travelers: small bright dots
    for (int j = 0; j < MAX_TRAVELERS; j++) {
        if (j >= nt) break;
        vec2 T = travelerPos(j, t, rMin, rTrav);
        vec2 q = vec2(sp.x, sp.y) / zoom - vec2(T.x, T.y * flatK);
        float d = length(q) - 0.006 * bs - lw;
        over(pm, al, lineColor.rgb, 1.0 - smoothstep(-px, px, d));
    }

    al += bgAlpha * (1.0 - al);
    gl_FragColor = vec4(clamp(pm / max(al, 1e-4), 0.0, 1.0), al);
}
