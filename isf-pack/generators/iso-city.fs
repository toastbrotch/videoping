/*{
  "DESCRIPTION": "An isometric city and machine world in flat graphic colors, scrolling by: towers of many shapes with lit windows and neon signs, parks, factory halls with chimneys, tanks and silos, pipes from a few bridges to a wild jungle with glowing pulses, and cars with head- and tail lights. From a calm city at dusk to bonkers, one knob for all.",
  "FOOTPRINT": "heavy",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "3d", "graphic", "city"],
  "INPUTS": [
    { "NAME": "bonkers", "LABEL": "Bonkers", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from calm to bonkers: towers pump, windows strobe, traffic races, pipe lights rush, colors flicker. Adds to the sliders below." },
    { "NAME": "mode", "LABEL": "World", "TYPE": "long", "DEFAULT": 2, "VALUES": [0, 1, 2], "LABELS": ["city", "factory", "city + factory"],
      "DESCRIPTION": "What stands on the blocks: city (buildings and towers), factory (halls with chimneys, tanks, silos), or both mixed." },
    { "NAME": "density", "LABEL": "Density", "TYPE": "float", "DEFAULT": 0.46, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How much is built: 0 = only parks, plazas and streets, 1 = every lot built." },
    { "NAME": "variety", "LABEL": "Building variety", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = plain blocks only; more = setback towers, round towers, water tanks and antenna masts on the roofs, window patterns (whole floors, columns, checker)." },
    { "NAME": "parks", "LABEL": "Parks", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How many of the empty lots are parks with trees (the others are plazas and parking lots)." },
    { "NAME": "buildingHeight", "LABEL": "Height", "TYPE": "float", "DEFAULT": 1.4, "MIN": 0.1, "MAX": 10.0,
      "DESCRIPTION": "How tall the buildings get (in street widths): 0.1 = a flat map, 10 = a skyline of needles (heavier)." },
    { "NAME": "blockSize", "LABEL": "Block size", "TYPE": "float", "DEFAULT": 5.0, "MIN": 3.0, "MAX": 16.0,
      "DESCRIPTION": "Distance between the streets: 3 = small blocks, many streets; 16 = big blocks with many lots." },
    { "NAME": "cellSize", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 72.0, "MIN": 8.0, "MAX": 400.0,
      "DESCRIPTION": "Size of a street width in pixels at 1080p: 8 = a whole city from far away, 400 = close up on a few houses." },
    { "NAME": "scroll", "LABEL": "Scroll", "TYPE": "float", "DEFAULT": -0.51, "MIN": -10.0, "MAX": 10.0,
      "DESCRIPTION": "How fast the world slides by; negative = the other way." },
    { "NAME": "scrollDir", "LABEL": "Scroll direction", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2], "LABELS": ["up the screen", "along the streets (right)", "along the streets (left)"],
      "DESCRIPTION": "Which way the world slides: straight up the screen, or along one of the two street directions." },
    { "NAME": "night", "LABEL": "Night", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = bright day, 1 = deep night: the buildings go dark and the lights take over (windows, signs, cars, beacons, pipe lights)." },
    { "NAME": "windowsLit", "LABEL": "Lit windows", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Share of the windows with light on." },
    { "NAME": "blinkRate", "LABEL": "Window blink", "TYPE": "float", "DEFAULT": 2.43, "MIN": 0.0, "MAX": 20.0,
      "DESCRIPTION": "How often windows switch on and off: 0.15 = now and then, 20 = a flickering strobe." },
    { "NAME": "beacons", "LABEL": "Beacons", "TYPE": "float", "DEFAULT": 0.95, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Blinking red lights on top of towers, masts and chimneys: how many have one." },
    { "NAME": "signs", "LABEL": "Neon signs", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glowing signs on the facades, flickering now and then: how many buildings have one. They shine most at night." },
    { "NAME": "traffic", "LABEL": "Traffic", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "How many cars drive on the streets: 0 = empty, 1 = jammed." },
    { "NAME": "trafficSpeed", "LABEL": "Traffic speed", "TYPE": "float", "DEFAULT": 0.92, "MIN": 0.0, "MAX": 12.0,
      "DESCRIPTION": "How fast the cars drive." },
    { "NAME": "pipes", "LABEL": "Pipes", "TYPE": "float", "DEFAULT": 0.29, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "From a few pipe bridges along the streets to a jungle: more pipes per street at different heights, risers at the crossings, and above 0.55 pipes running straight across the blocks, through and over the buildings." },
    { "NAME": "pipeFlow", "LABEL": "Pipe lights", "TYPE": "float", "DEFAULT": 0.01, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Glowing pulses traveling through the pipes: 0 = none, 1 = long streaks." },
    { "NAME": "growth", "LABEL": "Growth", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 3.0,
      "DESCRIPTION": "The buildings rise and sink by themselves: 0 = solid, 3 = a breathing city." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.43, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Pulses per second: towers jump and the lights flash. Animate it with the bpm; 0 = no pulse." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 1.61, "MIN": 0.0, "MAX": 4.0,
      "DESCRIPTION": "How hard the pulse hits: how far the towers jump and how bright the lights flash." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["concrete", "bauhaus", "neon", "blueprint", "sunset", "custom (color A, B)"],
      "DESCRIPTION": "Color scheme: concrete (greys, warm light), bauhaus (cream, red, yellow, blue), neon (purple, cyan, pink light), blueprint (blues and white), sunset (orange, pink, plum), or color A and B." },
    { "NAME": "colorVariety", "LABEL": "Color variety", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = all buildings in the main color, 1 = every building its own color of the scheme." },
    { "NAME": "colorA", "LABEL": "Color A", "TYPE": "color", "DEFAULT": [0.92, 0.9, 0.85, 1.0],
      "DESCRIPTION": "Custom scheme: the buildings." },
    { "NAME": "colorB", "LABEL": "Color B", "TYPE": "color", "DEFAULT": [1.0, 0.35, 0.2, 1.0],
      "DESCRIPTION": "Custom scheme: accents (some buildings, pipes, cars) and the lights." },
    { "NAME": "shading", "LABEL": "Shading", "TYPE": "float", "DEFAULT": 0.74, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Contrast between the faces: 0 = flat, like a map, 1 = light roofs, dark right sides." },
    { "NAME": "outline", "LABEL": "Outline (px)", "TYPE": "float", "DEFAULT": 1.24, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "Lines along the edges, in pixels at 1080p: 0 = none, 1.5 = a fine drawing, 10 = heavy comic lines." },
    { "NAME": "outlineColor", "LABEL": "Outline color", "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0],
      "DESCRIPTION": "Color of the outlines." },
    { "NAME": "smoothing", "LABEL": "Smoothing", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2], "LABELS": ["off", "4x", "9x"],
      "DESCRIPTION": "Anti-aliasing of the edges, only where an edge is: off = hard pixel steps (lightest), 4x = clean, 9x = finest." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The ground (streets, lots, parks): 1 = drawn, 0 = transparent, so only buildings, trees, machines and cars stand over the layer below (mix type A)." }
  ],
  "DOC": [
    "A small isometric world that never ends: street blocks with towers of many shapes, parks, factory halls, chimneys, tanks, silos and pipes, made up anew for every block, with cars driving between them. Everything is flat color, three tones per object; at night the lights take over.",
    "",
    "## From calm to bonkers",
    "",
    "- **Calm city:** World city, Night 0.4, Scroll 0.15, Traffic 0.3, Pipes 0, Neon signs 0.",
    "- **Garden city:** Parks 1, Density 0.5, Night 0, Height 1.",
    "- **Day map:** Night 0, Height 0.6, Zoom 20, Outline 1.",
    "- **Pipe jungle:** World factory, Pipes 1, Pipe lights 0.7, Colors neon, Night 1.",
    "- **Neon downtown:** World city, Neon signs 1, Night 0.9, Height 4, Colors neon.",
    "- **Blueprint:** Colors blueprint, Night 0, Outline 1.5, Outline color white, Shading 0.4.",
    "- **On the beat:** Pulse speed on the bpm, Pump 1: towers jump and lights flash on every beat.",
    "- **Bonkers:** turn the Bonkers knob up, or Growth 2, Window blink 15, Traffic 1, Traffic speed 8, Scroll 3, Pipes 1.",
    "- Background 0 and mix type A put the buildings and cars over another layer without the ground.",
    "",
    "## Speed",
    "",
    "Heavy on a laptop GPU (about 15 ms per frame at 1080p with the defaults): every pixel looks for the first building, tree, machine or car along its ray. Pipes 1 or Bonkers 1 take more than a whole frame there (about 21 ms): fine on a dedicated GPU, on a laptop keep them for short moments. Lower Height, fewer Pipes, a larger Zoom and Smoothing off make it lighter."
  ]
}*/

// Isometric ray casting over a ground plane (z = 0), view direction (-1,-1,-1). The ground is cut
// into cells (one street width each); every B-th row and column is a street, the cells between are
// lots, grouped into parcels of up to 2 x 2 cells. A parcel holds a building (block, setback tower,
// round tower, with a roof tank or a mast), a factory (hall with chimneys, tank, silos), a park
// with trees, or a plaza / parking lot. Pipes run along streets (and, at high Pipes, straight across
// everything), cars drive on the streets. The cells are walked front to back; every object is
// tested clipped to the current cell, so the first hit is the visible one.

#define MAX_STEPS 90
const float SQ2 = 1.41421356;
const float SQ6 = 2.44948974;

float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}

// effective values (Bonkers added), set in main
float gB, gGrowth, gBlink, gTrafficSpeed, gFlicker, gEnv, gHmax, gBH, gFlow, gStreetPipeTop;

// materials
#define M_GROUND 0
#define M_ROAD 1
#define M_BUILDING 2
#define M_HALL 3
#define M_TANK 4
#define M_CHIMNEY 5
#define M_PIPE 6
#define M_CAR 7
#define M_ROUND 8
#define M_TREE 9
#define M_ROOFTHING 10

// --- the hit (nearest so far in this cell) ---
float hT;        // ray parameter
vec3 hN;         // normal
int hMat;
vec3 hMin, hMax; // the whole object's bounds (face coordinates, edges)
vec2 hId;        // which object (for colors)
float hAux;      // material extra (top height, car direction, pipe axis, ground kind)
float hAux2;     // second extra (building style)
float hEdge;     // distance to the hit's outline (world units), for smoothing and outlines
float gMiss;     // how close the ray passed an object it missed (world units)

// bmin / bmax: the part inside the current cell (what is tested); fmin / fmax: the whole object
// (for face coordinates and edges, so an object over several cells has no seams)
void testBox(vec3 o, vec3 bmin, vec3 bmax, vec3 fmin, vec3 fmax, int mat, vec2 id, float aux, float aux2) {
    // direction (-1,-1,-1): along axis i the ray is inside [bmin, bmax] for t in [o - bmax, o - bmin]
    vec3 t0 = o - bmax, t1 = o - bmin;
    float tIn = max(max(t0.x, t0.y), t0.z);
    float tOut = min(min(t1.x, t1.y), t1.z);
    if (tIn > tOut + 1e-4) { gMiss = min(gMiss, tIn - tOut); return; }
    if (tIn >= hT) return;
    hT = tIn;
    hN = t0.z >= t0.x && t0.z >= t0.y ? vec3(0, 0, 1) : (t0.x >= t0.y ? vec3(1, 0, 0) : vec3(0, 1, 0));
    hMat = mat; hMin = fmin; hMax = fmax; hId = id; hAux = aux; hAux2 = aux2;
    vec3 P = o - tIn;
    vec3 d = min(P - fmin, fmax - P);
    hEdge = hN.z > 0.5 ? min(d.x, d.y) : (hN.x > 0.5 ? min(d.y, d.z) : min(d.x, d.z));
}

// vertical cylinder (center cc, radius r, from z0 to z1), clipped to the cell [cmin, cmin+1]
void testCyl(vec3 o, vec2 cc, float r, float z0, float z1, vec2 cmin, int mat, vec2 id, float aux2) {
    vec2 q = o.xy - cc;
    // |q - t(1,1)|^2 = r^2  ->  2t^2 - 2t(q.x+q.y) + |q|^2 - r^2 = 0
    float bq = q.x + q.y;
    float disc = bq * bq - 2.0 * (dot(q, q) - r * r);
    if (disc < 0.0) { gMiss = min(gMiss, -disc / (4.0 * r + 1e-3)); return; }
    float sd = sqrt(disc);
    // the top cap (in front of the side where the ray comes down onto it)
    float tc = o.z - z1;
    vec2 pc = o.xy - tc;
    if (length(pc - cc) <= r && tc < hT && all(greaterThanEqual(pc, cmin)) && all(lessThanEqual(pc, cmin + 1.0))) {
        hT = tc; hN = vec3(0, 0, 1); hMat = mat; hId = id; hAux = z1; hAux2 = aux2;
        hMin = vec3(cc - r, z0); hMax = vec3(cc + r, z1);
        hEdge = r - length(pc - cc);
        return;
    }
    float ts = (bq - sd) * 0.5;                         // the front side
    vec3 P = o - ts;
    if (ts < hT && P.z >= z0 && P.z <= z1 && all(greaterThanEqual(P.xy, cmin)) && all(lessThanEqual(P.xy, cmin + 1.0))) {
        hT = ts; hN = vec3((P.xy - cc) / r, 0.0); hMat = mat; hId = id; hAux = z1; hAux2 = aux2;
        hMin = vec3(cc - r, z0); hMax = vec3(cc + r, z1);
        hEdge = min(sd * 0.7, z1 - P.z);
    }
}

// horizontal pipe along x (axis at across = c0, height cz) or along y, clipped to the cell
void testPipe(vec3 o, bool alongX, float c0, float cz, float r, vec2 cmin, vec2 id) {
    vec2 q = vec2((alongX ? o.y : o.x) - c0, o.z - cz);
    float bq = q.x + q.y;
    float disc = bq * bq - 2.0 * (dot(q, q) - r * r);
    if (disc < 0.0) { gMiss = min(gMiss, -disc / (4.0 * r + 1e-3)); return; }
    float sd = sqrt(disc);
    float t = (bq - sd) * 0.5;
    vec3 P = o - t;
    float along = alongX ? P.x : P.y;
    float lo = alongX ? cmin.x : cmin.y;
    if (t < hT && along >= lo && along <= lo + 1.0) {
        hT = t;
        vec2 n = vec2((alongX ? P.y : P.x) - c0, P.z - cz) / r;
        hN = alongX ? vec3(0.0, n.x, n.y) : vec3(n.x, 0.0, n.y);
        hMat = M_PIPE; hId = id; hAux = alongX ? 0.0 : 1.0; hAux2 = 0.0;
        hEdge = sd * 0.5;
    }
}

// a sphere (tree crown), clipped to the cell
void testSphere(vec3 o, vec3 cc, float r, vec2 cmin, vec2 id) {
    vec3 q = o - cc;
    float S = q.x + q.y + q.z;
    float disc = S * S - 3.0 * (dot(q, q) - r * r);
    if (disc < 0.0) { gMiss = min(gMiss, -disc / (6.0 * r + 1e-3)); return; }
    float t = (S - sqrt(disc)) / 3.0;
    vec3 P = o - t;
    if (t < hT && all(greaterThanEqual(P.xy, cmin)) && all(lessThanEqual(P.xy, cmin + 1.0))) {
        hT = t; hN = (P - cc) / r; hMat = M_TREE; hId = id; hAux = 0.0; hAux2 = 0.0;
        hEdge = sqrt(disc) * 0.4;
    }
}

// height of the building on a parcel (with growth and the pulse)
float buildingH(vec2 pid) {
    float h = (0.35 + 1.15 * pow(hash21(pid + 0.7), 2.0)) * gBH;
    if (gGrowth > 0.0) h *= 1.0 + 0.45 * gGrowth * sin(TIME * (0.25 + gB) + hash21(pid + 4.0) * 6.28);
    if (gEnv > 0.0) h += pump * gEnv * 0.5 * gBH * hash21(pid + 9.0);
    return max(h, 0.05);
}

// the pipes along a street (up to 3, more with higher Pipes)
void streetPipes(vec3 o, vec2 c, bool alongX, float zExit) {
    float row = alongX ? c.y : c.x;
    for (int k = 0; k < 3; k++) {
        vec2 pid = vec2(row * 3.0 + float(k), alongX ? 11.0 : 23.0);
        if (hash21(pid) >= pipes * 1.35 - float(k) * 0.4) continue;
        float cz = 0.22 + (0.1 + 0.9 * hash21(pid + 1.0)) * min(gBH, 2.5) * 0.6 + float(k) * 0.22;
        float r = 0.045 + 0.06 * hash21(pid + 2.0);
        if (zExit < cz + r) testPipe(o, alongX, row + 0.18 + 0.64 * hash21(pid + 3.0), cz, r, c, pid);
    }
}

// everything in one cell; returns true if the ray hit something there
bool cellHit(vec3 o, vec2 c, float tCellEnd) {
    float B = floor(blockSize);
    vec2 blk = floor(c / B);
    vec2 bc = c - blk * B;                    // 0 = street row / column
    bool roadX = bc.y == 0.0, roadY = bc.x == 0.0;
    hT = 1e9;
    float zExit = o.z - tCellEnd;            // the ray's lowest point in this cell
    float groundKind = 0.0;                   // lots: 0 plaza, 3 park, 4 parking
    if (!roadX && !roadY) {
        // the parcel: up to 2 x 2 cells of the block's interior
        vec2 pi = floor((bc - 1.0) * 0.5);
        vec2 p0 = blk * B + 1.0 + pi * 2.0;
        vec2 p1 = min(p0 + 2.0, blk * B + B);
        vec2 pid = p0;
        float kind = hash21(pid + 1.3);
        float built = hash21(pid + 2.1);
        float sty = hash21(pid + 12.7);
        int type = 0;                           // 0 empty, 1 building, 2 hall, 3 tank, 4 silos
        if (built < density) {
            if (mode == 0) type = 1;
            else if (mode == 1) type = kind < 0.5 ? 2 : (kind < 0.78 ? 3 : 4);
            else type = kind < 0.55 ? 1 : (kind < 0.8 ? 2 : (kind < 0.9 ? 3 : 4));
        } else {
            groundKind = hash21(pid + 3.9) < parks ? 3.0 : (hash21(pid + 4.9) < 0.5 ? 4.0 : 0.0);
        }
        float m = 0.14;
        vec3 bmin = vec3(max(p0 + m, c), 0.0);
        vec3 bmax = vec3(min(p1 - m, c + 1.0), 0.0);
        vec3 fmin = vec3(p0 + m, 0.0), fmax = vec3(p1 - m, 0.0);
        if (type == 1) {
            // building styles: 0 block, 1 setback tower, 2 round tower, 3 roof tank, 4 mast
            float style = sty < variety ? 1.0 + floor(hash21(pid + 13.3) * 4.0) : 0.0;
            float h = buildingH(pid);
            float extra = style == 4.0 ? 0.35 + 0.5 * gBH * hash21(pid + 14.1) : (style == 3.0 ? 0.25 : 0.0);
            if (zExit < h + extra) {
                vec2 rc = (fmin.xy + fmax.xy) * 0.5;
                if (style == 2.0) {
                    float r = min(fmax.x - fmin.x, fmax.y - fmin.y) * 0.5;
                    testCyl(o, rc, r, 0.0, h, c, M_ROUND, pid, style);
                } else if (style == 1.0) {
                    float h1 = h * (0.4 + 0.25 * hash21(pid + 15.0));
                    bmax.z = h1; fmax.z = h1;
                    if (zExit < h1) testBox(o, bmin, bmax, fmin, fmax, M_BUILDING, pid, h1, 0.0);
                    vec3 umin = vec3(fmin.xy + 0.22, 0.0), umax = vec3(fmax.xy - 0.22, h);
                    vec3 cmn = vec3(max(umin.xy, c), 0.0), cmx = vec3(min(umax.xy, c + 1.0), h);
                    if (all(lessThan(cmn.xy, cmx.xy))) testBox(o, cmn, cmx, umin, umax, M_BUILDING, pid, h, 1.0);
                } else {
                    bmax.z = h; fmax.z = h;
                    if (zExit < h) testBox(o, bmin, bmax, fmin, fmax, M_BUILDING, pid, h, style);
                    if (style == 3.0) {
                        vec2 tc = fmin.xy + 0.22;
                        testCyl(o, tc, 0.11, h, h + 0.22, c, M_ROOFTHING, pid, 3.0);
                    } else if (style == 4.0) {
                        vec3 mmin = vec3(rc - 0.035, h), mmax = vec3(rc + 0.035, h + extra);
                        vec3 cmn = vec3(max(mmin.xy, c), h), cmx = vec3(min(mmax.xy, c + 1.0), h + extra);
                        if (all(lessThan(cmn.xy, cmx.xy))) testBox(o, cmn, cmx, mmin, mmax, M_ROOFTHING, pid, h + extra, 4.0);
                    }
                }
            }
        } else if (type == 2) {
            float h = (0.25 + 0.3 * hash21(pid + 3.3)) * min(gBH, 2.5) + 0.1;
            if (gEnv > 0.0) h += pump * gEnv * 0.15;
            float ch = h + (0.45 + 0.75 * hash21(pid + 5.5)) * gBH;
            if (zExit < ch) {
                bmax.z = h; fmax.z = h;
                if (zExit < h) testBox(o, bmin, bmax, fmin, fmax, M_HALL, pid, h, 0.0);
                testCyl(o, p0 + m + 0.28, 0.13, 0.0, ch, c, M_CHIMNEY, pid, 0.0);
                // a second, shorter chimney on wide halls
                if (p1.x - p0.x > 1.5 && hash21(pid + 16.0) < 0.6)
                    testCyl(o, vec2(p1.x - m - 0.3, p0.y + m + 0.28), 0.1, 0.0, h + (ch - h) * 0.6, c, M_CHIMNEY, pid + 0.5, 0.0);
            }
        } else if (type == 3) {
            vec2 cc = (p0 + p1) * 0.5;
            float r = min(p1.x - p0.x, p1.y - p0.y) * 0.5 - m;
            float h = (0.3 + 0.45 * hash21(pid + 6.6)) * min(gBH, 3.0) + 0.15;
            if (zExit < h) testCyl(o, cc, r, 0.0, h, c, M_TANK, pid, 0.0);
        } else if (type == 4) {
            // silos: one tall, thin tank per cell of the parcel
            float h = (0.6 + 0.5 * hash21(pid + 7.7)) * min(gBH, 3.0) + 0.2;
            if (zExit < h) testCyl(o, c + 0.5, 0.3, 0.0, h, c, M_TANK, pid + 0.25, 1.0);
        }
        if (groundKind == 3.0 && zExit < 0.75) {
            // a tree in the cell: crown and trunk
            vec2 tp = c + 0.5 + (vec2(hash21(c + 1.1), hash21(c + 2.2)) - 0.5) * 0.3;
            float r = 0.2 + 0.12 * hash21(c + 3.3);
            testSphere(o, vec3(tp, 0.12 + r), r, c, c);
            if (zExit < 0.14) testCyl(o, tp, 0.04, 0.0, 0.14, c, M_TREE, c, 1.0);
        }
    } else {
        // street: cars in two lanes each way, pipes along it, risers at the crossings
        if (zExit < 0.14) {
            for (int axis = 0; axis < 2; axis++) {
                bool alongX = axis == 0;
                if (alongX ? (!roadX || roadY) : (!roadY || roadX)) continue;
                float row = alongX ? c.y : c.x;
                float cpos = alongX ? c.x : c.y;
                for (int lane = 0; lane < 2; lane++) {
                    float dir = lane == 0 ? 1.0 : -1.0;
                    float sp = 1.6;
                    float s = TIME * gTrafficSpeed * dir * (0.8 + 0.4 * hash21(vec2(row, float(lane))));
                    float n0 = floor((cpos - 0.5 - s) / sp);
                    for (int k = 0; k < 2; k++) {
                        float n = n0 + float(k);
                        vec2 cid = vec2(row * 7.0 + float(lane), n);
                        if (hash21(cid) >= traffic) continue;
                        float cx = (n + 0.5) * sp + s;
                        float lanePos = row + (lane == 0 ? 0.3 : 0.7);
                        vec3 lo, hi;
                        if (alongX) { lo = vec3(cx - 0.17, lanePos - 0.08, 0.0); hi = vec3(cx + 0.17, lanePos + 0.08, 0.12); }
                        else        { lo = vec3(lanePos - 0.08, cx - 0.17, 0.0); hi = vec3(lanePos + 0.08, cx + 0.17, 0.12); }
                        vec3 clo = vec3(max(lo.xy, c), lo.z), chi = vec3(min(hi.xy, c + 1.0), hi.z);
                        if (all(lessThan(clo.xy, chi.xy))) testBox(o, clo, chi, lo, hi, M_CAR, cid, dir * (alongX ? 1.0 : 2.0), 0.0);
                    }
                }
            }
        }
        if (pipes > 0.0) {
            if (roadX) streetPipes(o, c, true, zExit);
            if (roadY) streetPipes(o, c, false, zExit);
            if (roadX && roadY && pipes > 0.2 && hash21(c + 31.0) < pipes * 1.2 - 0.2 && zExit < gStreetPipeTop)
                testCyl(o, c + 0.5, 0.075, 0.0, gStreetPipeTop - 0.05, c, M_PIPE, c + 0.3, 2.0);
        }
    }
    // the pipe jungle: at high Pipes, pipes run straight across everything, at all heights
    if (pipes > 0.55) {
        float share = (pipes - 0.55) * 1.3;
        for (int axis = 0; axis < 2; axis++) {
            bool alongX = axis == 0;
            float row = alongX ? c.y : c.x;
            vec2 pid = vec2(row, alongX ? 51.0 : 57.0);
            if (hash21(pid) >= share) continue;
            float cz = (0.25 + 1.5 * hash21(pid + 1.0)) * gBH * 0.85 + 0.35;
            float r = 0.06 + 0.09 * hash21(pid + 2.0);
            if (zExit < cz + r) testPipe(o, alongX, row + 0.3 + 0.4 * hash21(pid + 3.0), cz, r, c, pid);
        }
    }
    // the ground, where the ray reaches z = 0 inside this cell
    float tg = o.z;
    vec2 g = o.xy - tg;
    if (tg < hT && all(greaterThanEqual(g, c)) && all(lessThanEqual(g, c + 1.0))) {
        hT = tg; hN = vec3(0, 0, 1); hMat = (roadX || roadY) ? M_ROAD : M_GROUND; hId = c;
        hAux = (roadX || roadY) ? ((roadX && roadY) ? 2.0 : (roadX ? 0.0 : 1.0)) : groundKind;
        hEdge = 1.0;
        return true;
    }
    return hT < 1e8;
}

// colors of the scheme: 0 main, 1..3 accents, 4 ground, 5 street, 6 light
vec3 scheme(int k) {
    if (palette == 0) {
        vec3 cs[7] = vec3[7](vec3(0.78, 0.76, 0.72), vec3(0.62, 0.62, 0.64), vec3(0.85, 0.7, 0.45), vec3(0.45, 0.5, 0.55),
                              vec3(0.55, 0.58, 0.5), vec3(0.3, 0.3, 0.32), vec3(1.0, 0.8, 0.45));
        return cs[k];
    }
    if (palette == 1) {
        vec3 cs[7] = vec3[7](vec3(0.94, 0.91, 0.84), vec3(0.88, 0.18, 0.13), vec3(1.0, 0.78, 0.12), vec3(0.14, 0.3, 0.76),
                              vec3(0.72, 0.74, 0.66), vec3(0.28, 0.28, 0.3), vec3(1.0, 0.85, 0.4));
        return cs[k];
    }
    if (palette == 2) {
        vec3 cs[7] = vec3[7](vec3(0.5, 0.32, 0.8), vec3(0.15, 0.7, 0.8), vec3(0.95, 0.25, 0.75), vec3(0.3, 0.38, 0.9),
                              vec3(0.2, 0.16, 0.32), vec3(0.1, 0.08, 0.16), vec3(0.3, 1.0, 0.95));
        return cs[k];
    }
    if (palette == 3) {
        vec3 cs[7] = vec3[7](vec3(0.25, 0.45, 0.85), vec3(0.4, 0.62, 0.95), vec3(0.85, 0.92, 1.0), vec3(0.15, 0.3, 0.7),
                              vec3(0.1, 0.25, 0.6), vec3(0.06, 0.16, 0.45), vec3(0.85, 0.95, 1.0));
        return cs[k];
    }
    if (palette == 4) {
        vec3 cs[7] = vec3[7](vec3(1.0, 0.62, 0.35), vec3(0.95, 0.3, 0.45), vec3(0.55, 0.2, 0.5), vec3(1.0, 0.82, 0.4),
                              vec3(0.45, 0.2, 0.35), vec3(0.25, 0.1, 0.22), vec3(1.0, 0.9, 0.55));
        return cs[k];
    }
    if (k == 0) return colorA.rgb;
    if (k == 4) return colorA.rgb * 0.55;
    if (k == 5) return colorA.rgb * 0.3;
    if (k == 6) return mix(colorB.rgb, vec3(1.0), 0.4);
    return colorB.rgb;
}
// bright sign colors: the scheme's light and accents, pushed to full saturation
vec3 neonColor(float h) {
    int k = h < 0.34 ? 6 : (h < 0.67 ? 2 : 1);
    vec3 c = scheme(k);
    return clamp(c / max(max(c.r, max(c.g, c.b)), 1e-3), 0.0, 1.0);
}

// three tones from the normal (top 1, left 0.62, right 0.32), banded on round things
float tone(vec3 n, bool band) {
    float l = clamp(n.z * 1.0 + n.y * 0.62 + n.x * 0.32, 0.0, 1.0);
    if (band) {
        if (n.z > 0.6) l = 1.0;
        else if (n.y > n.x) l = n.y > 0.7 ? 0.62 : 0.5;
        else l = n.x > 0.7 ? 0.32 : 0.42;
    }
    return mix(1.0, l, shading);
}

// windows on a facade: u along the face, z up; returns the color (base when no window)
vec3 facade(vec3 base, vec3 n, float u, float z, float top, vec2 id, float pattern, float flash, float dark, float fh, bool band, inout float edgeW) {
    vec3 col = base * tone(n, false) * dark;
    vec2 g = vec2(u / 0.19, z / fh);
    vec2 cell = floor(g), fr = fract(g);
    bool inWin = fr.x > 0.25 && fr.x < 0.75 && fr.y > 0.3 && fr.y < 0.75 && z < top - 0.08 && z > 0.05;
    if (band) inWin = inWin && cell.y == floor((top - 0.1) / fh) - 1.0;
    if (!inWin) return col;
    vec2 wid = cell + id * 13.0 + (n.x > 0.5 ? 0.5 : 0.0);
    float st = floor(TIME * gBlink * (0.5 + hash21(wid + 1.0)) + hash21(wid) * 13.0);
    float pick;
    if (pattern < 0.5) pick = hash21(wid + st * 0.137);                                   // random
    else if (pattern < 1.5) pick = hash21(vec2(cell.y, id.x * 3.1 + st * 0.21) + id.y);    // whole floors
    else if (pattern < 2.5) pick = hash21(vec2(cell.x, id.y * 2.7 + st * 0.23) + id.x);    // columns
    else pick = mod(cell.x + cell.y, 2.0) < 0.5 ? hash21(wid + st * 0.11) * 0.5 : 1.0;   // checker
    bool lit = pick < windowsLit;
    vec3 glass = base * 0.45 * tone(n, false) * dark;
    vec3 light = scheme(6) * (0.75 + 0.25 * hash21(wid + 3.0)) * flash;
    return lit ? mix(glass, light, 0.35 + 0.65 * night) : glass;
}

vec3 shadeHit(vec3 o, out float edgeW) {
    vec3 P = o - hT;
    float dark = mix(1.0, 0.3, night);
    float flash = 1.0 + pump * gEnv * 1.5;
    vec3 col;
    edgeW = hEdge;
    float fl = gFlicker > 0.0 ? floor(TIME * (2.0 + 8.0 * gB) + hash21(hId + 4.2) * 9.0) : 0.0;
    float pick = hash21(hId + 0.5 + (hash21(hId + 6.6) < gFlicker ? fl * 0.37 : 0.0));
    int ci = pick < colorVariety ? 1 + int(floor(hash21(hId + 2.7 + fl * 0.11) * 3.0)) : 0;
    float pattern = hash21(hId + 21.0) < variety ? 1.0 + floor(hash21(hId + 22.0) * 3.0) : 0.0;
    if (hMat == M_GROUND || hMat == M_ROAD) {
        vec2 f = P.xy - hId;
        if (hMat == M_GROUND) {
            if (hAux == 3.0) {
                col = mix(scheme(4), vec3(0.3, 0.62, 0.3), 0.55) * mix(1.0, 0.3, night);
            } else {
                col = scheme(4) * mix(1.0, 0.25, night);
                if (hAux == 4.0) {
                    // parking lot: darker, with white bays
                    col = mix(col, scheme(5), 0.6);
                    float bay = (1.0 - smoothstep(0.02, 0.035, abs(fract(P.x * 4.0) - 0.5))) * step(0.2, f.y) * step(f.y, 0.8);
                    col = mix(col, vec3(0.85) * mix(1.0, 0.45, night), bay * 0.8);
                } else {
                    // plaza tiles
                    vec2 tl = abs(fract(P.xy * 3.0) - 0.5);
                    col *= 1.0 - 0.06 * step(0.46, max(tl.x, tl.y));
                }
            }
        } else {
            col = scheme(5) * mix(1.0, 0.5, night);
            if (hAux < 1.5) {
                float across = hAux < 0.5 ? f.y : f.x;
                float along = hAux < 0.5 ? P.x : P.y;
                float line = (1.0 - smoothstep(0.015, 0.03, abs(across - 0.5))) * step(0.5, fract(along * 2.0));
                col = mix(col, scheme(2) * mix(1.0, 0.6, night), line * 0.8);
                edgeW = min(edgeW, abs(abs(across - 0.5) - 0.022));
            } else {
                // crossing: zebra stripes at the edges
                vec2 e = min(f, 1.0 - f);
                float zebra = step(0.5, fract((e.x < e.y ? P.y : P.x) * 8.0)) * step(min(e.x, e.y), 0.12);
                col = mix(col, vec3(0.85) * mix(1.0, 0.5, night), zebra * 0.7);
            }
        }
    } else if (hMat == M_CAR) {
        vec3 body = scheme(1 + int(floor(hash21(hId + 1.0) * 3.0)));
        col = body * tone(hN, false) * mix(1.0, 0.35, night);
        float along = abs(hAux) > 1.5 ? (P.y - hMin.y) / (hMax.y - hMin.y) : (P.x - hMin.x) / (hMax.x - hMin.x);
        if (hAux < 0.0) along = 1.0 - along;
        if (night > 0.0 && hN.z < 0.5) {
            if (along > 0.82) col = mix(col, vec3(1.0, 0.97, 0.85) * flash, night);
            else if (along < 0.15) col = mix(col, vec3(1.0, 0.08, 0.05) * flash, night);
        }
    } else if (hMat == M_PIPE) {
        // pipes: an accent color each, flanges, and glowing pulses running through
        vec3 base = scheme(1 + int(floor(hash21(hId + 5.0) * 3.0)));
        col = base * tone(hN, true) * dark;
        float along = hAux < 0.5 ? P.x : (hAux < 1.5 ? P.y : P.z);
        float fseed = hash21(hId + 6.0);
        if (fract(along * 1.6 + fseed) < 0.07) col *= 0.6;
        if (gFlow > 0.0) {
            float dir = fseed < 0.5 ? 1.0 : -1.0;
            float f = fract(along * 0.4 - TIME * (0.5 + 0.6 * fseed) * (1.0 + 4.0 * gB) * dir + fseed * 7.0);
            if (f < 0.04 + 0.4 * gFlow) col = mix(col, neonColor(hash21(hId + 7.0)) * flash, 0.5 + 0.5 * night);
        }
    } else if (hMat == M_CHIMNEY) {
        float ring = step(0.5, fract(P.z * 2.2));
        col = mix(scheme(0), scheme(1), ring * 0.85) * tone(hN, true) * dark;
        if (hN.z > 0.5) col = vec3(0.05);
        float bl = hash21(hId + 7.0) < beacons ? step(0.5, fract(TIME * 0.8 + hash21(hId + 8.0))) : 0.0;
        if (P.z > hAux - 0.08) col = mix(col, vec3(1.0, 0.1, 0.06) * flash, bl);
    } else if (hMat == M_TANK) {
        col = scheme(ci == 0 ? 3 : ci) * tone(hN, true) * dark;
        if (hN.z > 0.5) {
            float rr = length(P.xy - (hMin.xy + hMax.xy) * 0.5) / ((hMax.x - hMin.x) * 0.5);
            col *= 0.85 + 0.15 * step(0.7, rr);
        } else if (hAux2 > 0.5) {
            // silos: rings
            if (fract(P.z * 3.0) < 0.08) col *= 0.7;
        }
    } else if (hMat == M_TREE) {
        vec3 green = palette == 3 ? vec3(0.5, 0.7, 0.95) : (palette == 2 ? vec3(0.15, 0.6, 0.45) : vec3(0.28, 0.6, 0.25));
        col = (hAux2 > 0.5 ? vec3(0.35, 0.22, 0.12) : green * (0.85 + 0.3 * hash21(hId + 1.0))) * tone(hN, true) * mix(1.0, 0.3, night);
    } else if (hMat == M_ROOFTHING) {
        col = mix(scheme(5), scheme(0), 0.4) * tone(hN, true) * dark;
        if (hAux2 == 4.0) {
            float bl = hash21(hId + 7.0) < beacons ? step(0.5, fract(TIME * 0.9 + hash21(hId + 8.0))) : 0.0;
            if (P.z > hAux - 0.07) col = mix(col, vec3(1.0, 0.1, 0.06) * flash, bl);
        }
    } else if (hMat == M_ROUND) {
        vec3 base = scheme(ci);
        vec2 rc = (hMin.xy + hMax.xy) * 0.5;
        float r = (hMax.x - hMin.x) * 0.5;
        if (hN.z < 0.5) {
            float u = atan(P.y - rc.y, P.x - rc.x) * r;
            col = facade(base, hN, u, P.z, hAux, hId, pattern, flash, dark, 0.2, false, edgeW);
            col *= tone(hN, true) / tone(hN, false);
        } else {
            col = base * dark * (length(P.xy - rc) > r - 0.06 ? 0.88 : 1.0);
        }
    } else {
        // building (2) or hall (3)
        vec3 base = scheme(ci);
        if (hMat == M_HALL) base = mix(base, scheme(3), 0.45);
        if (hN.z < 0.5) {
            float u = hN.x > 0.5 ? P.y : P.x;
            col = facade(base, hN, u, P.z, hAux, hId, pattern, flash, dark, hMat == M_BUILDING ? 0.2 : 0.14, hMat == M_HALL, edgeW);
            // a neon sign: a tall glowing panel near the front corner, letters as bars
            if (hMat == M_BUILDING && hash21(hId + 30.0) < signs && hAux > 0.7) {
                bool onX = hash21(hId + 31.0) < 0.5;
                if (onX == (hN.x > 0.5)) {
                    float w = (onX ? hMax.y : hMax.x) - u;
                    if (w > 0.07 && w < 0.19 && P.z > hAux * 0.35 && P.z < hAux * 0.85) {
                        float letters = step(0.35, fract(P.z * 9.0));
                        float on = step(0.08 + 0.5 * gB, hash21(vec2(floor(TIME * 9.0), hId.x + hId.y)));
                        vec3 nc = neonColor(hash21(hId + 32.0)) * flash;
                        col = mix(col * 0.3, nc * (0.55 + 0.45 * letters), (0.45 + 0.55 * night) * mix(0.25, 1.0, on));
                        float e1 = min(min(w - 0.07, 0.19 - w), min(P.z - hAux * 0.35, hAux * 0.85 - P.z));
                        edgeW = min(edgeW, e1);
                    }
                }
            }
        } else {
            col = base * dark;
            if (hMat == M_BUILDING) {
                // roof: a border; beacon in the middle of tall ones (masts have it on top)
                vec2 rc = (hMin.xy + hMax.xy) * 0.5;
                vec2 d = abs(P.xy - rc) - ((hMax.xy - hMin.xy) * 0.5 - 0.06);
                if (max(d.x, d.y) < 0.0) col *= 0.88;
                float bl = (hAux2 != 4.0 && hash21(hId + 7.0) < beacons && hAux > 0.9 * gBH) ? step(0.55, fract(TIME * 0.7 + hash21(hId + 8.0))) : 0.0;
                if (length(P.xy - rc) < 0.05) col = mix(col, vec3(1.0, 0.1, 0.06) * flash, bl);
            }
        }
    }
    return col;
}

// one screen point (pixels) -> color + coverage; edgePx = how close to an edge, in pixels
vec4 render(vec2 px, out float edgePx) {
    float unit = cellSize * RENDERSIZE.y / 1080.0;
    vec2 s = (px - 0.5 * RENDERSIZE) / (unit / 0.81650);
    vec3 o = s.x * vec3(1.0, -1.0, 0.0) / SQ2 + s.y * vec3(-1.0, -1.0, 2.0) / SQ6;
    vec2 sd = scrollDir == 0 ? vec2(-1.0, -1.0) * 0.7071 : (scrollDir == 1 ? vec2(1.0, 0.0) : vec2(0.0, 1.0));
    o.xy += sd * TIME * scroll * (1.0 + 4.0 * gB) + vec2(0.31, 0.57);
    // start where the ray is at the highest possible top, end at the ground
    float t = o.z - (gHmax + 0.05);
    vec2 c = floor(o.xy - t);
    gMiss = 1e5;
    edgePx = 1e5;
    for (int k = 0; k < MAX_STEPS; k++) {
        float nx = o.x - c.x, ny = o.y - c.y;     // where the ray leaves this cell
        float tNext = min(nx, ny);
        if (cellHit(o, c, tNext)) {
            float ew;
            vec3 col = shadeHit(o, ew);
            edgePx = min(ew, gMiss) * unit;
            if (outline > 0.0 && hMat >= M_BUILDING) {
                float ow = outline * RENDERSIZE.y / 1080.0;
                float dpx = min(hEdge, gMiss) * unit;
                col = mix(col, outlineColor.rgb, 1.0 - smoothstep(ow * 0.5 - 0.5, ow * 0.5 + 0.5, dpx));
            }
            float a = hMat <= M_ROAD ? bgAlpha : 1.0;
            return vec4(col, a);
        }
        if (t > o.z + 1e-3) break;               // below the ground
        if (abs(nx - ny) < 1e-5) c -= 1.0;
        else if (nx < ny) c.x -= 1.0;
        else c.y -= 1.0;
        t = tNext;
    }
    edgePx = gMiss * unit;
    return vec4(0.0);
}

void main() {
    gB = bonkers;
    gGrowth = growth + 2.0 * gB;
    gBlink = blinkRate + 14.0 * gB * gB;
    gTrafficSpeed = trafficSpeed * (1.0 + 6.0 * gB);
    gFlicker = clamp(gB * 1.2 - 0.2, 0.0, 1.0);
    gFlow = clamp(pipeFlow + 0.5 * gB, 0.0, 1.0);
    gEnv = pulseSpeed > 0.0 ? pow(1.0 - fract(TIME * pulseSpeed), 4.0) : 0.0;
    gBH = buildingHeight;
    gStreetPipeTop = 0.22 + min(gBH, 2.5) * 0.6 + 0.44 + 0.11;
    // the highest thing there can be: a tower with a mast, a chimney on a hall, a jungle pipe
    float env = pulseSpeed > 0.0 ? 1.0 : 0.0;
    float tower = 1.5 * gBH * (1.0 + 0.45 * gGrowth) + env * pump * 0.5 * gBH + 0.35 + 0.5 * gBH;
    float chimney = 0.55 * min(gBH, 2.5) + 0.1 + env * pump * 0.15 + 1.2 * gBH;
    float jungle = pipes > 0.55 ? 1.75 * gBH * 0.85 + 0.35 + 0.15 : 0.0;
    gHmax = max(max(tower, chimney), max(jungle, gStreetPipeTop)) + 0.05;

    // smoothing only where needed (see iso-cubes): sample 0 = the center, near an edge it is
    // replaced by n x n samples; one loop, one call of render
    int n = smoothing == 2 ? 3 : 2;
    int nn = n * n;
    int count = 1;
    vec4 center = vec4(0.0), sum = vec4(0.0);
    for (int k = 0; k < 10; k++) {
        if (k >= count) break;
        vec2 off = vec2(0.0);
        if (k > 0) {
            int g = k - 1;
            off = (vec2(float(g % n), float(g / n)) + 0.5) / float(n) - 0.5;
        }
        float edgePx;
        vec4 r = render(gl_FragCoord.xy + off, edgePx);
        vec4 pm = vec4(r.rgb * r.a, r.a);
        if (k == 0) {
            center = pm;
            if (smoothing > 0 && edgePx < 0.8) count = 1 + nn;
        } else {
            sum += pm;
        }
    }
    sum = count > 1 ? sum / float(nn) : center;
    float alpha = sum.a;
    vec3 rgb = alpha > 1e-4 ? sum.rgb / alpha : vec3(0.0);
    gl_FragColor = vec4(clamp(rgb, 0.0, 1.0), alpha);
}
