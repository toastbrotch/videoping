/*{
  "DESCRIPTION": "Driving through an endless highway tunnel at night: rows of ceiling lamps, tiled walls, a wet road with lane markings, cars ahead with tail lights, signs and lane signals. Then turn it into a party: more lanes, signs everywhere, red lights pumping, mirror-ball walls and disco lamps, up to a completely crazy ride.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "3d", "realistic", "tunnel"],
  "INPUTS": [
    { "NAME": "speed", "LABEL": "Speed (km/h)", "TYPE": "float", "DEFAULT": 85.0, "MIN": 0.0, "MAX": 400.0,
      "DESCRIPTION": "How fast you drive: 0 = standing in a jam, 90 = normal, 400 = the lamps stretch into light streaks." },
    { "NAME": "lanes", "LABEL": "Lanes", "TYPE": "float", "DEFAULT": 2.0, "MIN": 1.0, "MAX": 10.0,
      "DESCRIPTION": "Number of lanes; the tunnel gets wider with them. You drive in the right one." },
    { "NAME": "traffic", "LABEL": "Traffic", "TYPE": "float", "DEFAULT": 0.28, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cars and trucks ahead: 0 = an empty tunnel, 1 = dense traffic." },
    { "NAME": "redLights", "LABEL": "Red lights", "TYPE": "float", "DEFAULT": 0.22, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "More red: cars brake more often, lane signals show red X, the wall lights turn red and flash. At the max everything red pumps and the walls strobe red." },
    { "NAME": "signs", "LABEL": "Signs", "TYPE": "float", "DEFAULT": 0.72, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "More signs: overhead gantries with lane signals and direction signs, emergency exits, SOS, speed limits on the walls. At the max they come every few meters and flicker." },
    { "NAME": "mirrorball", "LABEL": "Mirror ball", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The walls turn into mirror tiles that sparkle in the lamps; from the middle on, spinning light spots run over the tunnel; at the max road and ceiling are mirrors too." },
    { "NAME": "disco", "LABEL": "Disco lamps", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The ceiling lamps get colors, then chase along the tunnel; at the max they strobe." },
    { "NAME": "lampType", "LABEL": "Lamps", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2], "LABELS": ["sodium (orange)", "LED (white)", "fluorescent (cool green)"],
      "DESCRIPTION": "The light of the tunnel: old orange sodium lamps, modern white LEDs, or cool greenish tubes." },
    { "NAME": "lampSpacing", "LABEL": "Lamp spacing (m)", "TYPE": "float", "DEFAULT": 5.0, "MIN": 1.5, "MAX": 40.0,
      "DESCRIPTION": "Distance between the ceiling lamps: 1.5 = an almost continuous light band, 40 = dark gaps between pools of light." },
    { "NAME": "brightness", "LABEL": "Brightness", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.1, "MAX": 4.0,
      "DESCRIPTION": "Exposure of the picture." },
    { "NAME": "haze", "LABEL": "Haze", "TYPE": "float", "DEFAULT": 0.73, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Exhaust haze in the air: the lamps glow, the far end disappears in the murk." },
    { "NAME": "wetRoad", "LABEL": "Wet road", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much the road mirrors the lamps: 0 = dry, 1 = soaking wet." },
    { "NAME": "curve", "LABEL": "Curves", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How much the tunnel bends: 0 = straight, 1 = real highway curves, 4 = a snake." },
    { "NAME": "shake", "LABEL": "Shake", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "The car shakes on the road, more at high speed." }
  ],
  "DOC": [
    "A ray traced highway tunnel (no image, everything computed): the lamps light every surface, the road mirrors them, the haze glows around them, and cars drive ahead of you. Every slider starts realistic and goes over the top at its max.",
    "",
    "## From real to crazy",
    "",
    "- **Night drive:** the defaults; Lamps sodium for an old tunnel.",
    "- **Rush hour:** Lanes 3, Traffic 0.9, Red lights 0.5, Speed 40.",
    "- **Hyperspace:** Speed 400, Lamp spacing 2, Haze 0.6.",
    "- **Tunnel rave:** Disco lamps 0.8, Mirror ball 0.7, Haze 0.6, Red lights 0.4.",
    "- **Crazy:** every party slider at the max (Lanes 10, Signs, Red lights, Mirror ball, Disco lamps), Curves 3, Speed 250.",
    "- Disco and red lights flash and strobe at their max.",
    "",
    "## Speed",
    "",
    "Heavy: about 9.5 ms per frame at 1080p on a laptop GPU (Iris Xe) with the defaults; better as the only heavy layer. Many lanes with a lot of traffic cost more (every car is tested for every pixel)."
  ]
}*/

// Ray tracing in closed form: the tunnel is a box section (road y = 0, ceiling y = H, walls at
// x = c(z) +- W) whose center line c(z) bends; the walls are found with a few Newton steps.
// Ceiling lamps sit in two rows along the upper corners. Surfaces are lit by the nearest lamps
// (inverse square), the road mirrors the ceiling, haze glows along the lamp rows (closest distance
// of the view ray to each row), cars are boxes per lane, gantries and their signs are planes
// across the tunnel. Linear light, tone mapped and gamma encoded at the end.

const float PI = 3.14159265;
const float LANE = 3.6;

float gH, gW, gS, gCamZ, gV, gT;      // height, half width, lamp spacing, camera z, speed m/s, time
float gLampLen;
int gLanes;
vec3 gLampBase;

float hash11(float x) { return fract(sin(x * 127.1 + 3.1) * 43758.5453); }
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 2.0 / 3.0, 1.0 / 3.0)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }

// the bending center line and its slope
float cx(float z) { return curve * (16.0 * sin(z * 0.009) + 6.0 * sin(z * 0.023 + 1.3)); }
float dcx(float z) { return curve * (16.0 * 0.009 * cos(z * 0.009) + 6.0 * 0.023 * cos(z * 0.023 + 1.3)); }

// the color and power of lamp k in row r (disco: colors, chase, strobe)
vec3 lampCol(float k, float r) {
    vec3 c = gLampBase;
    if (disco > 0.0) {
        vec3 dc = hue(k * 0.071 + r * 0.5 + gT * 0.15 * (1.0 + 4.0 * disco)) * 1.3;
        c = mix(c, dc, smoothstep(0.0, 0.4, disco));
        float chase = step(0.5, fract(k * 0.125 - gT * (0.5 + 3.0 * disco) + r * 0.25));
        c *= mix(1.0, 0.1 + 1.8 * chase, smoothstep(0.3, 0.7, disco));
        float strobe = step(0.6, fract(gT * 9.0));
        c *= mix(1.0, 0.05 + 2.5 * strobe, smoothstep(0.82, 1.0, disco));
    }
    return c;
}
float rowX(float r) { return (r < 0.5 ? -1.0 : 1.0) * (gW - 0.75); }

// direct light from the nearest lamps on a point with normal n
vec3 lampLight(vec3 p, vec3 n) {
    vec3 sum = vec3(0.0);
    float c = cx(p.z);
    float k0 = floor(p.z / gS + 0.5);
    for (int r = 0; r < 2; r++) {
        float rx = rowX(float(r));
        for (int i = -2; i <= 2; i++) {
            float k = k0 + float(i);
            vec3 lp = vec3(cx(k * gS) + rx, gH - 0.12, k * gS);
            vec3 L = lp - p;
            float d2 = dot(L, L);
            float lam = max(dot(n, L * inversesqrt(d2)), 0.0) * 0.8 + 0.2;
            sum += lampCol(k, float(r)) * lam * 5.0 / (d2 + 1.0);
        }
    }
    return sum;
}

// lamp emission seen on the ceiling at (lx, z); soft = wider edges (for blurry reflections)
vec3 lampEmit(float lx, float z, float soft) {
    vec3 e = vec3(0.0);
    float k = floor(z / gS + 0.5);
    float dz = abs(z - k * gS) - gLampLen * 0.5;
    for (int r = 0; r < 2; r++) {
        float dx = abs(lx - rowX(float(r))) - 0.16;
        float d = max(dx, dz);
        float m = 1.0 - smoothstep(-0.02 - soft, 0.02 + soft, d);
        e += lampCol(k, float(r)) * m * 6.0;
    }
    return e;
}

// wall at side (+1 right, -1 left): solve x(t) - c(z(t)) = side * W
float wallT(vec3 ro, vec3 rd, float side) {
    float c0 = cx(ro.z), s0 = dcx(ro.z);
    float den = rd.x - s0 * rd.z;
    float t = abs(den) > 1e-4 ? (side * gW - (ro.x - c0)) / den : 400.0;
    if (t <= 0.0 || t > 400.0) t = 400.0;
    for (int i = 0; i < 5; i++) {
        float z = ro.z + rd.z * t;
        float g = ro.x + rd.x * t - cx(z) - side * gW;
        float gp = rd.x - dcx(z) * rd.z;
        if (abs(gp) < 1e-5) break;
        t -= g / gp;
    }
    float z = ro.z + rd.z * t;
    float g = ro.x + rd.x * t - cx(z) - side * gW;
    return (t > 0.0 && abs(g) < 0.05) ? t : 1e9;
}

// a box hit (slab method), returns t and the normal
float boxT(vec3 ro, vec3 rd, vec3 bmin, vec3 bmax, out vec3 n) {
    vec3 inv = 1.0 / rd;
    vec3 t0 = (bmin - ro) * inv, t1 = (bmax - ro) * inv;
    vec3 tn = min(t0, t1), tf = max(t0, t1);
    float tIn = max(max(tn.x, tn.y), tn.z), tOut = min(min(tf.x, tf.y), tf.z);
    if (tIn > tOut || tOut < 0.0) return 1e9;
    n = tn.x >= tn.y && tn.x >= tn.z ? vec3(-sign(rd.x), 0, 0) : (tn.y >= tn.z ? vec3(0, -sign(rd.y), 0) : vec3(0, 0, -sign(rd.z)));
    return tIn;
}

// mirror-ball spots: moving dots of light on the tunnel (u around, z along)
vec3 discoSpots(float u, float z) {
    float m = smoothstep(0.35, 0.9, mirrorball);
    if (m <= 0.0) return vec3(0.0);
    vec2 g = vec2(u * 1.3 + gT * (0.6 + 2.0 * mirrorball), z * 0.9 - gT * 0.4);
    vec2 id = floor(g);
    vec2 f = fract(g) - 0.5;
    float on = step(0.45, hash21(id));
    float d = length(f);
    return hue(hash21(id + 3.0) + gT * 0.1) * on * (1.0 - smoothstep(0.08, 0.14, d)) * m * 3.0;
}

// sparkle of a mirror tile (size s) at a surface point, seen along rd
vec3 mirrorTiles(vec3 p, vec3 n, vec3 rd, vec2 uv, float s, out float tileMask) {
    vec2 id = floor(uv / s);
    vec2 f = fract(uv / s);
    tileMask = smoothstep(0.0, 0.08, min(min(f.x, 1.0 - f.x), min(f.y, 1.0 - f.y)));
    // every tile is tilted a little and turns slowly (a mirror ball)
    float sp = gT * (0.3 + 3.0 * mirrorball);
    vec3 tilt = (vec3(hash21(id), hash21(id + 1.7), hash21(id + 4.1)) - 0.5) * 0.6;
    tilt += 0.25 * vec3(sin(sp + hash21(id + 2.0) * 6.28), cos(sp * 1.3 + hash21(id + 5.0) * 6.28), 0.0);
    vec3 tn = normalize(n + tilt);
    vec3 rr = reflect(rd, tn);
    // the nearest lamp as the light to sparkle
    float k = floor(p.z / gS + 0.5) + 1.0;
    float r = p.x - cx(p.z) < 0.0 ? 0.0 : 1.0;
    vec3 lp = vec3(cx(k * gS) + rowX(r), gH - 0.12, k * gS);
    float spark = pow(max(dot(rr, normalize(lp - p)), 0.0), 60.0);
    float flick = step(0.985 - 0.2 * smoothstep(0.6, 1.0, mirrorball), hash21(id + floor(gT * (2.0 + 10.0 * mirrorball)) * 0.37));
    vec3 silver = vec3(0.04 + 0.35 * pow(hash21(id + floor(sp * 0.5) * 0.13), 2.0));
    vec3 c = silver + lampCol(k, r) * spark * 8.0 + hue(hash21(id + 9.0)) * flick * 2.5;
    return c;
}

// LED pictograms of the lane signals: 0 = green arrow down, 1 = red X; q in -1..1
float signalShape(vec2 q, float red) {
    float s;
    if (red > 0.5) {
        s = step(abs(abs(q.x) - abs(q.y)), 0.16) * step(max(abs(q.x), abs(q.y)), 0.7);
    } else {
        float shaft = step(abs(q.x), 0.13) * step(0.0, q.y) * step(q.y, 0.65);
        float head = step(q.y, 0.0) * step(-0.7, q.y) * step(abs(q.x), (q.y + 0.7) * 0.8);
        s = max(shaft, head);
    }
    vec2 dots = abs(fract(q * 7.0) - 0.5);
    return s * (1.0 - smoothstep(0.25, 0.4, max(dots.x, dots.y)));
}

// fake text: rows of white bars of random lengths
float textBars(vec2 q, float seed) {
    float row = floor(q.y * 4.0);
    float fy = fract(q.y * 4.0);
    float len = 0.35 + 0.55 * hash21(vec2(row, seed));
    float wbar = step(0.3, fract(q.x * 9.0 + hash21(vec2(row, seed + 1.0)) * 3.0) + 0.0);
    return step(0.3, fy) * step(fy, 0.75) * step(q.x, len) * step(0.06, q.x) * mix(1.0, wbar, 0.3);
}

void main() {
    gT = TIME;
    gV = speed / 3.6;
    gLanes = int(clamp(floor(lanes), 1.0, 10.0));
    gW = float(gLanes) * LANE * 0.5 + 1.1;
    gH = 5.0 + 0.15 * float(gLanes);
    gS = lampSpacing;
    gCamZ = TIME * gV + 30.0;
    gLampLen = min(1.3 + gV * 0.015 + pow(gV / 45.0, 2.0), gS * 0.98);
    gLampBase = lampType == 0 ? vec3(1.0, 0.55, 0.15) : (lampType == 1 ? vec3(0.95, 0.97, 1.0) : vec3(0.75, 1.0, 0.85));
    float redMax = smoothstep(0.8, 1.0, redLights);

    // camera: right lane, looking along the bend, a little shake
    vec2 uv = (gl_FragCoord.xy - 0.5 * RENDERSIZE) / RENDERSIZE.y;
    float camLx = gW - 1.1 - LANE * 0.5;
    float sh = shake * (0.3 + gV / 40.0);
    vec3 ro = vec3(cx(gCamZ) + camLx + sh * 0.02 * sin(gT * 7.1), 1.35 + sh * 0.012 * (sin(gT * 23.0) + sin(gT * 31.7)), gCamZ);
    float look = 18.0;
    vec3 fw = normalize(vec3(cx(gCamZ + look) + camLx - ro.x, -0.35 + sh * 0.01 * sin(gT * 13.0), look));
    vec3 rt = normalize(cross(vec3(0.0, 1.0, 0.0), fw));
    vec3 up = cross(fw, rt);
    vec3 rd = normalize(fw * 1.15 + rt * uv.x + up * uv.y);

    // --- the tunnel surfaces ---
    float tF = rd.y < 0.0 ? -ro.y / rd.y : (rd.y > 0.0 ? (gH - ro.y) / rd.y : 1e9);
    float tWr = wallT(ro, rd, 1.0), tWl = wallT(ro, rd, -1.0);
    float tw = min(tWr, tWl);
    float t = min(tF, tw);
    int kind = t == tF ? (rd.y < 0.0 ? 0 : 1) : (tWl < tWr ? 2 : 3);   // 0 road, 1 ceiling, 2 left, 3 right
    t = min(t, 500.0);

    // --- objects in front: cars, gantries, jet fans ---
    vec3 glow = vec3(0.0);
    int obj = 0;                       // 0 none, 1 car, 2 gantry, 3 fan
    vec3 on = vec3(0.0);
    float oSeed = 0.0, oAux = 0.0;
    vec3 oMin = vec3(0.0), oMax = vec3(0.0);
    float density = traffic;
    if (density > 0.0) {
        float sp = mix(150.0, 16.0, density);
        for (int l = 0; l < 10; l++) {
            if (l >= gLanes) break;
            float lx = -gW + 1.1 + LANE * (float(l) + 0.5);
            float vl = gV * (0.75 + 0.2 * hash11(float(l) * 3.7)) + (l == gLanes - 1 ? 0.0 : 2.0);
            float base = vl * TIME;
            float k0 = floor((gCamZ + 6.0 - base) / sp);
            for (int j = 0; j < 6; j++) {
                float k = k0 + float(j);
                vec2 cid = vec2(float(l), k);
                if (hash21(cid) > density * 0.85 + 0.15) continue;
                float zc = k * sp + hash21(cid + 1.0) * sp * 0.5 + base;
                if (zc < gCamZ + 6.0 || zc > gCamZ + 320.0) continue;
                bool truck = hash21(cid + 2.0) < 0.22;
                vec3 hs = truck ? vec3(1.25, 1.9, 5.5) : vec3(0.9, 0.72, 2.2);
                vec3 cc = vec3(cx(zc) + lx + (hash21(cid + 3.0) - 0.5) * 0.4, hs.y, zc + hs.z);
                // tail lights (glow in the haze, seen through everything)
                float brake = step(hash21(cid + floor(gT * 0.7 + hash21(cid) * 5.0) * 0.31), 0.1 + 0.7 * redLights);
                brake = max(brake, redMax * step(0.5, fract(gT * 4.0 + hash21(cid))));
                float ly = truck ? 0.5 : 0.6;
                for (int s = 0; s < 2; s++) {
                    vec3 lp = vec3(cc.x + (s == 0 ? -1.0 : 1.0) * (hs.x - 0.22), ly, zc - 0.05);
                    vec3 w = lp - ro;
                    float tp = dot(w, rd);
                    if (tp > 0.0) {
                        float d = length(w - rd * tp);
                        float ang = d / tp;
                        glow += vec3(1.0, 0.06, 0.03) * (0.25 + 1.6 * brake) * (0.004 / (ang * ang * 300.0 + 0.02)) * (0.4 + haze);
                    }
                }
                // body (lower half for cars) and, for cars, the cabin
                vec3 bh = truck ? hs : vec3(hs.x, hs.y * 0.55, hs.z);
                vec3 bc = vec3(cc.x, bh.y, cc.z);
                vec3 n;
                float tb = boxT(ro, rd, bc - bh, bc + bh, n);
                if (tb < t) {
                    t = tb; obj = 1; on = n; oSeed = hash21(cid + 4.0); oAux = brake + (truck ? 2.0 : 0.0);
                    oMin = bc - bh; oMax = bc + bh;
                }
                if (!truck) {
                    vec3 ch = vec3(hs.x - 0.1, hs.y * 0.45, hs.z * 0.5);
                    vec3 c2 = vec3(cc.x, bh.y * 2.0 + ch.y, cc.z + 0.2);
                    float tc2 = boxT(ro, rd, c2 - ch, c2 + ch, n);
                    if (tc2 < t) {
                        t = tc2; obj = 1; on = n; oSeed = hash21(cid + 4.0); oAux = brake + 4.0;
                        oMin = c2 - ch; oMax = c2 + ch;
                    }
                }
            }
        }
    }
    // gantries across the tunnel (planes facing you)
    float G = mix(260.0, 22.0, pow(signs, 0.7));
    float g0 = floor((gCamZ + 3.0) / G) + 1.0;
    for (int j = 0; j < 3; j++) {
        float gi = g0 + float(j);
        float zg = gi * G;
        if (rd.z <= 0.0) break;
        float tg = (zg - ro.z) / rd.z;
        if (tg >= t || tg <= 0.0) continue;
        vec3 p = ro + rd * tg;
        float lx = p.x - cx(zg);
        float y = gH - p.y;            // depth below the ceiling
        if (abs(lx) > gW) continue;
        float gtype = hash11(gi * 1.7);
        bool hitG = false;
        vec3 ga = vec3(0.0), ge = vec3(0.0);
        if (y > 0.25 && y < 0.42) { hitG = true; ga = vec3(0.12); }
        // per lane: a lane signal (green arrow / red X) or, on sign gantries, a blue direction sign
        float li = floor((lx + gW - 1.1) / LANE);
        if (li >= 0.0 && li < float(gLanes)) {
            float lc = -gW + 1.1 + LANE * (li + 0.5);
            if (gtype < 0.5) {
                vec2 q = vec2(lx - lc, gH - 1.0 - p.y) / 0.36;
                if (abs(q.x) < 1.0 && abs(q.y) < 1.0) {
                    hitG = true;
                    float red = step(hash21(vec2(gi, li) + floor(gT * 0.25) * 0.1), 0.08 + 0.8 * redLights);
                    float fl = signs > 0.85 ? step(0.3, fract(gT * 6.0 + li * 0.3)) : 1.0;
                    vec3 led = red > 0.5 ? vec3(1.0, 0.05, 0.03) : vec3(0.1, 1.0, 0.3);
                    ga = vec3(0.01); ge = led * signalShape(q * vec2(1.0, -1.0), red) * 4.0 * fl * (1.0 + 2.0 * redMax * red * step(0.5, fract(gT * 5.0)));
                }
            } else {
                vec2 q = vec2(lx - (lc - LANE * 0.45), gH - 0.5 - p.y);
                if (q.x > 0.0 && q.x < LANE * 0.9 && q.y > 0.0 && q.y < 1.1) {
                    hitG = true;
                    vec2 qq = q / vec2(LANE * 0.9, 1.1);
                    float border = step(min(min(qq.x, 1.0 - qq.x) * LANE * 0.9, min(qq.y, 1.0 - qq.y) * 1.1), 0.05);
                    float txt = textBars(vec2(qq.x, 1.0 - qq.y), gi * 3.0 + li);
                    vec3 sc = mix(vec3(0.02, 0.12, 0.45), vec3(0.9), max(border, txt));
                    float fl = signs > 0.85 ? mix(1.0, step(0.25, hash21(vec2(floor(gT * 12.0), gi + li))), smoothstep(0.85, 1.0, signs)) : 1.0;
                    ga = sc * 0.25 * fl; ge = sc * 0.15 * fl;
                }
            }
        }
        if (hitG) { t = tg; obj = 2; on = vec3(0, 0, -1); oAux = 0.0; oMin = ga; oMax = ge; break; }   // (albedo, emission)
    }
    // jet fans: pairs of big cylinders under the ceiling
    {
        float FS = 120.0;
        float f0 = floor(gCamZ / FS) + 1.0;
        for (int j = 0; j < 2; j++) {
            float zf = (f0 + float(j)) * FS;
            for (int s = 0; s < 2; s++) {
                vec2 cc2 = vec2(cx(zf) + (s == 0 ? -1.6 : 1.6), gH - 0.85);
                vec2 q = ro.xy - cc2;
                float a = dot(rd.xy, rd.xy);
                float b = dot(q, rd.xy);
                float c = dot(q, q) - 0.36;
                float disc = b * b - a * c;
                if (disc < 0.0) continue;
                float tc = (-b - sqrt(disc)) / a;
                float z = ro.z + rd.z * tc;
                if (tc > 0.0 && tc < t && z > zf && z < zf + 4.0) {
                    t = tc; obj = 3; vec3 p = ro + rd * tc; on = vec3((p.xy - cc2) / 0.6, 0.0); oAux = z - zf;
                }
            }
        }
    }

    // --- shading ---
    // every branch only sets the material; the light, the lamp reflection and the mirror tiles are
    // computed once below (each of them is a loop; called from every branch, the compiled shader
    // gets huge and slow)
    vec3 p = ro + rd * t;
    float lx = p.x - cx(p.z);
    vec3 alb = vec3(0.0);      // diffuse color, lit by the lamps
    vec3 n = vec3(0.0, 1.0, 0.0);
    vec3 emit = vec3(0.0);     // own light
    vec3 eq = vec3(0.0);       // lamp emission lookup: (lx, z, softness) ...
    float ew = 0.0;            // ... and its weight
    vec2 muv = vec2(0.0);      // mirror tiles: coordinates, tile size, amount
    float msize = 0.5, mamt = 0.0;
    vec3 spots = vec3(0.0);
    if (obj == 1) {
        // car: body, cabin (windows all around), tail lights on the back
        bool cabin = oAux >= 4.0;
        bool truck = !cabin && oAux >= 2.0;
        float brake = oAux - (cabin ? 4.0 : (truck ? 2.0 : 0.0));
        vec3 paint = truck ? vec3(0.55, 0.55, 0.58) : mix(vec3(0.05), hue(oSeed) * 0.5, step(0.5, oSeed) * 0.8) + 0.03;
        n = on;
        alb = paint * 0.35;
        if (cabin) {
            if (on.y < 0.5) { alb = vec3(0.0); emit = vec3(0.015); eq = vec3(lx, p.z + 3.0 * on.x, 0.5); ew = 0.04; }
        } else if (on.y > 0.5) {
            eq = vec3(lx, p.z, 0.3); ew = 0.05;
        } else if (on.z < -0.5) {
            float hw = (oMax.x - oMin.x) * 0.5;
            float ccx = (oMax.x + oMin.x) * 0.5;
            float ly = truck ? 0.5 : 0.6;
            vec2 q = vec2(abs(p.x - ccx) - (hw - 0.22), p.y - ly);
            if (abs(q.x) < 0.17 && abs(q.y) < 0.08) { alb = vec3(0.0); emit = vec3(1.0, 0.05, 0.02) * (0.6 + 3.0 * brake); }
            if (truck) alb *= 0.7 + 0.3 * step(0.5, fract(p.y * 2.0));
        }
    } else if (obj == 2) {
        // gantry: albedo and emission were decided where it was hit
        n = vec3(0, 0, -1);
        alb = oMin;
        emit = oMax;
    } else if (obj == 3) {
        n = on;
        alb = vec3(0.35) * 0.4 * ((oAux < 0.15 || oAux > 3.85) ? 0.4 : 1.0);
    } else if (kind == 0) {
        // road: asphalt with grain, lane markings, wet reflection of the ceiling
        float grain = hash21(floor(p.xz * 40.0)) * 0.5 + 0.75;
        vec3 asphalt = vec3(0.09, 0.09, 0.095) * grain;
        float mark = 0.0;
        for (int i = 0; i <= 10; i++) {
            if (i > gLanes) break;
            float mx = -gW + 1.1 + LANE * float(i);
            float edge = (i == 0 || i == gLanes) ? 1.0 : step(fract(p.z / 18.0), 0.33);
            mark = max(mark, edge * (1.0 - smoothstep(0.07, 0.09, abs(lx - mx))));
        }
        alb = mix(asphalt, vec3(0.75, 0.75, 0.7), mark);
        n = vec3(0, 1, 0);
        float wet = wetRoad * (0.6 + 0.4 * hash21(floor(p.xz * vec2(3.0, 0.7))));
        vec3 rr = reflect(rd, n);
        float tr = (gH - p.y) / max(rr.y, 1e-3);
        vec3 pr = p + rr * tr;
        float fres = 0.08 + 0.9 * pow(1.0 - max(-rd.y, 0.0), 5.0);
        eq = vec3(pr.x - cx(pr.z), pr.z, 0.1 + 0.4 * (1.0 - wetRoad)); ew = wet * fres * (1.0 - mark * 0.6) * 0.8;
        muv = p.xz; msize = 0.5; mamt = smoothstep(0.85, 1.0, mirrorball);
        spots = discoSpots(lx * 0.3, p.z) * 0.6;
    } else if (kind == 1) {
        // ceiling: dark concrete, the lamps
        n = vec3(0, -1, 0);
        alb = vec3(0.12) * 0.6;
        eq = vec3(lx, p.z, 0.0); ew = 1.0;
        muv = p.xz; msize = 0.5; mamt = smoothstep(0.85, 1.0, mirrorball);
        spots = discoSpots(lx * 0.3 + 7.0, p.z) * 0.6;
    } else {
        // walls: white tiles up to 3.8 m with grime at the bottom, concrete above;
        // emergency lights, wall signs; mirror tiles with Mirror ball
        float side = kind == 3 ? 1.0 : -1.0;
        n = vec3(-side, 0.0, 0.0);
        if (p.y < 3.8) {
            vec2 tg = vec2(p.z / 0.6, p.y / 0.3);
            vec2 tf = abs(fract(tg) - 0.5);
            float joint = smoothstep(0.44, 0.48, max(tf.x, tf.y));
            float grime = smoothstep(1.4, 0.0, p.y) * (0.5 + 0.5 * hash21(floor(vec2(p.z * 0.5, 0.0))));
            alb = mix(vec3(0.72, 0.72, 0.68), vec3(0.45, 0.45, 0.42), joint);
            alb *= 1.0 - 0.55 * grime;
            alb *= 0.93 + 0.07 * hash21(floor(tg));
        } else {
            alb = vec3(0.32, 0.32, 0.31);
        }
        if (p.y < 0.25) alb = vec3(0.35) * (0.8 + 0.2 * step(0.5, fract(p.z * 0.5)));  // curb
        muv = vec2(p.z, p.y); msize = 0.35 - 0.15 * mirrorball; mamt = smoothstep(0.0, 0.5, mirrorball);
        spots = discoSpots(p.y * 0.6 + side * 11.0, p.z);
        // emergency lights at 0.9 m every 25 m (red and flashing with Red lights)
        {
            float ez = p.z - floor(p.z / 25.0 + 0.5) * 25.0;
            float d = length(vec2(ez, p.y - 0.9));
            float red = step(hash11(floor(p.z / 25.0 + 0.5) + side), redLights * 1.1);
            float fl = red > 0.5 ? step(0.5, fract(gT * (1.5 + 6.0 * redLights) + hash11(floor(p.z / 25.0)))) : 1.0;
            vec3 ec = red > 0.5 ? vec3(1.0, 0.05, 0.02) * 4.0 * fl : vec3(0.3, 1.0, 0.5) * 1.5;
            float m = 1.0 - smoothstep(0.06, 0.1, d);
            alb *= 1.0 - m; emit += ec * m;
        }
        // red strobes along the walls at the max of Red lights
        if (redMax > 0.0) {
            float band = step(fract(p.z / 6.0 - gT * 3.0), 0.12) * step(abs(p.y - 2.6), 0.9);
            emit += vec3(1.0, 0.03, 0.02) * band * redMax * 3.0 * step(0.5, fract(gT * 8.0));
        }
        // wall signs (decals): emergency exit, SOS, speed limit, distance
        if (signs > 0.0) {
            float D = mix(220.0, 9.0, pow(signs, 0.8));
            float si = floor(p.z / D + 0.5);
            bool onSide = (hash11(si * 2.3) < 0.5) == (side > 0.0);
            float zz = p.z - si * D;
            float typ = floor(hash11(si * 5.1) * 4.0);
            float flick = signs > 0.85 ? step(0.2, hash21(vec2(floor(gT * 10.0), si))) : 1.0;
            if (onSide) {
                vec2 c0 = typ == 0.0 ? vec2(2.4, 0.0) : (typ == 1.0 ? vec2(1.5, 1.0) : (typ == 2.0 ? vec2(2.6, 2.0) : vec2(3.1, 3.0)));
                vec2 sz = typ == 0.0 ? vec2(0.8, 0.35) : (typ == 1.0 ? vec2(0.6, 0.75) : (typ == 2.0 ? vec2(0.5, 0.5) : vec2(1.1, 0.3)));
                vec2 q = vec2(zz, p.y - c0.x) / sz;
                bool inside = typ == 2.0 ? length(q) < 1.0 : max(abs(q.x), abs(q.y)) < 1.0;
                if (inside) {
                    vec2 qq = q * 0.5 + 0.5;
                    if (typ == 0.0) {
                        float fig = textBars(qq, si);
                        alb = vec3(0.0); emit = mix(vec3(0.0, 0.6, 0.25), vec3(1.0), fig) * 1.6 * flick;   // backlit exit sign
                    } else if (typ == 1.0) {
                        float txt = textBars(qq, si + 9.0) * step(0.4, q.y);
                        vec3 sc = mix(vec3(1.0, 0.45, 0.05), vec3(1.0), txt) * flick;
                        alb = sc * 0.35; emit = sc * 0.4;
                    } else if (typ == 2.0) {
                        vec2 dq = q / 0.6;
                        float fx = fract(dq.x * 1.4 + 0.5);
                        float digits = step(abs(dq.y), 0.6) * step(abs(dq.x), 0.75) * step(0.35, fx) * (1.0 - step(abs(dq.y), 0.25) * step(fx, 0.75) * step(0.45, fx));
                        vec3 sc = (length(q) > 0.8 ? vec3(0.85, 0.05, 0.05) : mix(vec3(0.95), vec3(0.05), digits)) * flick;
                        alb = sc * 0.35; emit = sc * 0.3;
                    } else {
                        float txt = textBars(qq, si + 4.0);
                        vec3 sc = mix(vec3(0.05, 0.25, 0.7), vec3(1.0), txt) * flick;
                        alb = sc * 0.35; emit = sc * 0.3;
                    }
                    mamt = 0.0;
                }
            }
        }
    }
    // the light, once
    vec3 col = alb * lampLight(p, n) + emit;
    if (ew > 0.0) col += lampEmit(eq.x, eq.y, eq.z) * ew;
    if (mamt > 0.0) {
        float tm;
        vec3 mt = mirrorTiles(p, n, rd, muv, msize, tm);
        col = mix(col, (col * 0.2 + mt) * tm + emit, mamt);
    }
    col += spots;

    // haze: the far end fades into murk, and the lamp rows glow along the view ray
    float fogK = 0.002 + 0.012 * haze;
    vec3 fogc = gLampBase * 0.06 * (0.3 + haze);
    if (disco > 0.0) fogc = mix(fogc, hue(gT * 0.1) * 0.08, disco);
    col = mix(fogc, col, exp(-t * fogK));
    for (int r = 0; r < 2; r++) {
        float rx = rowX(float(r));
        vec3 A = vec3(cx(gCamZ + 20.0) + rx, gH - 0.12, gCamZ + 20.0);
        vec3 u = normalize(vec3(dcx(gCamZ + 20.0), 0.0, 1.0));
        vec3 w0 = ro - A;
        float b = dot(rd, u), d = dot(rd, w0), e = dot(u, w0);
        float den = max(1.0 - b * b, 1e-4);
        float tt = clamp((b * e - d) / den, 0.0, t);
        float ss = dot(ro + rd * tt - A, u);
        float dist = length(ro + rd * tt - (A + u * ss));
        float zl = A.z + ss * u.z;
        float kk = floor(zl / gS + 0.5);
        float lampOn = 1.0 - smoothstep(gLampLen * 0.5, gLampLen * 0.5 + 1.5, abs(zl - kk * gS));
        vec3 lc = lampCol(kk, float(r));
        glow += lc * (0.3 + 0.7 * lampOn) * (0.05 + 0.35 * haze) * exp(-dist * 2.2) * exp(-tt * fogK * 0.5);
    }
    col += glow;

    // exposure, tone mapping, gamma, a soft vignette
    col *= brightness;
    col = 1.0 - exp(-col * 1.2);
    col = pow(col, vec3(1.0 / 2.2));
    col *= 1.0 - 0.35 * dot(uv * 0.9, uv * 0.9);
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), 1.0);
}
