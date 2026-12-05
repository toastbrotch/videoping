/*{
  "DESCRIPTION": "Optical feedback through an old three-tube color camera: red, green and blue each have their own misconverged pickup tube, so every generation the channels part a little further and black-and-white zebra bands turn into rainbow fringes and color spirals.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "feedback", "glitch", "analog"],
  "INPUTS": [
    { "NAME": "inputImage",  "TYPE": "image" },
    { "NAME": "genRate",     "LABEL": "Generations/s",          "TYPE": "float", "DEFAULT": 12.0,   "MIN": 1.0,   "MAX": 60.0,
      "DESCRIPTION": "How many feedback generations per second. Lower = slower bands and calmer flicker. Below about 8 you see the individual steps as a stop-motion jerk; the input and VHS noise are held between steps too. 60 = one generation per frame at 60 fps." },
    { "NAME": "fbMix",       "LABEL": "Feedback mix",              "TYPE": "float", "DEFAULT": 0.85,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Crossfade between the live input and the camera picture. 0 = input only; near 1 = almost pure feedback (the input only seeds it)." },
    { "NAME": "fbGain",      "LABEL": "Feedback gain",             "TYPE": "float", "DEFAULT": 1.15,   "MIN": 0.0,   "MAX": 3.0,
      "DESCRIPTION": "Brightness of the camera picture each generation. Above 1 the loop grows and the zebra bands spread; too high and it saturates." },
    { "NAME": "fbZoom",      "LABEL": "Camera zoom",               "TYPE": "float", "DEFAULT": 1.01,   "MIN": 0.97,  "MAX": 1.03,
      "DESCRIPTION": "Zoom per generation. Above 1 = bands flow outward (tunnel), below 1 = inward." },
    { "NAME": "fbRotateDeg", "LABEL": "Camera turn (degrees)",     "TYPE": "float", "DEFAULT": 0.4,    "MIN": -2.0,  "MAX": 2.0,
      "DESCRIPTION": "Rotation per generation, for spiralling bands." },
    { "NAME": "fbShiftX",    "LABEL": "Camera shift X",          "TYPE": "float", "DEFAULT": 0.0,    "MIN": -0.05, "MAX": 0.05,
      "DESCRIPTION": "Sideways shift per generation (fraction of the frame width). Bands stream sideways; positive = to the right." },
    { "NAME": "fbShiftY",    "LABEL": "Camera shift Y",          "TYPE": "float", "DEFAULT": 0.0,    "MIN": -0.05, "MAX": 0.05,
      "DESCRIPTION": "The same vertically; positive = up." },
    { "NAME": "fbFocus",     "LABEL": "Camera focus",           "TYPE": "float", "DEFAULT": 0.8,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Camera focus. Low = soft, wide, glowing bands; 1 = finest stripes." },
    { "NAME": "fbBlack",     "LABEL": "Black level",               "TYPE": "float", "DEFAULT": 0.04,   "MIN": 0.0,   "MAX": 0.3,
      "DESCRIPTION": "Subtracted every generation. Higher = dark areas stay black and the loop calms down." },
    { "NAME": "contrast",    "LABEL": "Camera contrast",           "TYPE": "float", "DEFAULT": 1.8,    "MIN": 0.5,   "MAX": 4.0,
      "DESCRIPTION": "Contrast of the camera around mid-gray. High contrast is what turns soft gradients into hard zebra edges." },
    { "NAME": "invert",      "LABEL": "Invert per generation","TYPE": "float", "DEFAULT": 1.0,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Inverts the camera picture every generation, so bands alternate black/white as they travel. This is the main zebra maker (see Flashing in the documentation). 0 = no inversion." },
    { "NAME": "fold",        "LABEL": "Zebra fold",             "TYPE": "float", "DEFAULT": 0.0,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Folds brightness back like a triangle wave, so a gradient becomes several contour stripes. Higher = more, finer stripes." },
    { "NAME": "zebra",       "LABEL": "Camcorder zebra",           "TYPE": "float", "DEFAULT": 0.0,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Strength of the camcorder zebra pattern (moving diagonal stripes) on areas brighter than Zebra level." },
    { "NAME": "zebraLevel",  "LABEL": "Zebra level",            "TYPE": "float", "DEFAULT": 0.85,   "MIN": 0.4,   "MAX": 1.0,
      "DESCRIPTION": "Brightness above which Camcorder zebra appears. Lower = more of the picture gets striped." },
    { "NAME": "sharpen",     "LABEL": "VHS sharpening",            "TYPE": "float", "DEFAULT": 0.6,    "MIN": 0.0,   "MAX": 3.0,
      "DESCRIPTION": "VHS edge enhancement. Its overshoot halos get fed back and add parallel bands next to every edge. 0 = clean edges." },
    { "NAME": "vhsNoise",    "LABEL": "VHS noise",              "TYPE": "float", "DEFAULT": 0.3,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "VHS damage: line jitter, a tracking band rolling up the picture, the head-switching tear at the bottom, grain, white dropouts, and stronger color smear. Tears also feed back into the loop." },
    { "NAME": "color",       "LABEL": "Input color",            "TYPE": "float", "DEFAULT": 0.0,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Saturation of the input. 0 = the input enters in black and white, so all color comes from the tubes; 1 = the input's full color." },
    { "NAME": "hueDrift",    "LABEL": "Hue drift",             "TYPE": "float", "DEFAULT": 0.0,    "MIN": -0.1,  "MAX": 0.1,
      "DESCRIPTION": "Turns the hue of the fed-back picture a little every generation, for colors that cycle through the bands. 0 = off." },
    { "NAME": "rZoom",       "LABEL": "Red tube zoom",           "TYPE": "float", "DEFAULT": 0.002,  "MIN": -0.01, "MAX": 0.01,
      "DESCRIPTION": "Extra zoom of the red tube. Positive = red rings grow faster than green, so red runs ahead on the outside." },
    { "NAME": "rRotDeg",     "LABEL": "Red tube turn",        "TYPE": "float", "DEFAULT": 0.15,   "MIN": -1.0,  "MAX": 1.0,
      "DESCRIPTION": "Extra rotation of the red tube (degrees per generation): red spirals off the other colors." },
    { "NAME": "rShiftX",     "LABEL": "Red tube shift X",      "TYPE": "float", "DEFAULT": 0.001,  "MIN": -0.01, "MAX": 0.01,
      "DESCRIPTION": "Extra sideways shift of the red tube: red trails stream off to one side." },
    { "NAME": "rShiftY",     "LABEL": "Red tube shift Y",      "TYPE": "float", "DEFAULT": 0.0,    "MIN": -0.01, "MAX": 0.01,
      "DESCRIPTION": "The same vertically." },
    { "NAME": "bZoom",       "LABEL": "Blue tube zoom",          "TYPE": "float", "DEFAULT": -0.002, "MIN": -0.01, "MAX": 0.01,
      "DESCRIPTION": "Extra zoom of the blue tube. The default is opposite to red, so red and blue part in both directions." },
    { "NAME": "bRotDeg",     "LABEL": "Blue tube turn",       "TYPE": "float", "DEFAULT": -0.15,  "MIN": -1.0,  "MAX": 1.0,
      "DESCRIPTION": "Extra rotation of the blue tube." },
    { "NAME": "bShiftX",     "LABEL": "Blue tube shift X",     "TYPE": "float", "DEFAULT": -0.001, "MIN": -0.01, "MAX": 0.01,
      "DESCRIPTION": "Extra sideways shift of the blue tube." },
    { "NAME": "bShiftY",     "LABEL": "Blue tube shift Y",     "TYPE": "float", "DEFAULT": 0.0,    "MIN": -0.01, "MAX": 0.01,
      "DESCRIPTION": "The same vertically." },
    { "NAME": "tubeDrift",   "LABEL": "Tube drift",             "TYPE": "float", "DEFAULT": 0.3,    "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Lets the red and blue errors wander slowly on their own (about ±0.003 zoom, ±0.4°, ±0.003 shift at 1), so the color fringes keep changing. 0 = fixed errors." },
    { "NAME": "tubeLag",     "LABEL": "Tube lag",        "TYPE": "float", "DEFAULT": 0.3,    "MIN": 0.0,   "MAX": 0.95,
      "DESCRIPTION": "Tube lag: each tube keeps part of its last image, so bright areas smear behind. Red lags most, blue least, which gives colored trails. High values give long, ghostly color trails." }
  ],
  "PASSES": [
    { "TARGET": "tubeBuf", "PERSISTENT": true, "FLOAT": true },
    { "TARGET": "loopBuf", "PERSISTENT": true, "FLOAT": true },
    {}
  ],
  "DOC": [
    "It is `optical-feedback.fs` with an old **three-tube color camera** filming the monitor. Red, green and blue each have their own pickup tube, and the tubes are **misconverged**: red and blue have their own small zoom, rotation and shift errors relative to green.",
    "",
    "Every generation the three color channels part a little further, so:",
    "- black-and-white zebra bands become **rainbow fringes and color spirals**, even from a black-and-white input",
    "- the misconvergence can **drift** slowly, like tubes warming up",
    "- **tube lag** smears bright areas behind, longest on red",
    "",
    "Everything from optical feedback stays, including the generation rate, plus a Zebra level slider.",
    "",
    "Like optical feedback, it simulates **optical video feedback**: a camera pointed at the monitor that shows the camera's own picture. Every generation, the picture is filmed again, slightly zoomed, turned and shifted. The camera is contrasty and can invert, so every brightness edge multiplies into **zebra stripes**: black-and-white bands that crawl outward from edges and fill the picture.",
    "",
    "On top come VHS artefacts:",
    "- edge sharpening that overshoots, which the loop turns into even more bands",
    "- color that smears sideways",
    "- line jitter, a rolling tracking band and the head-switching tear at the bottom",
    "- noise and white dropout streaks",
    "",
    "An optional camcorder **zebra pattern**, the diagonal stripes a camcorder viewfinder shows on overexposed areas, also runs inside the loop, so it gets filmed again and again.",
    "",
    "## Flashing",
    "",
    "with Invert per generation at 1, large areas flip between black and white every generation. At the default of 12 generations per second that is a flicker. Lower Generations/s, Invert per generation or Feedback gain if it's too strong for your audience.",
    "",
    "## Three-tube camera",
    "",
    "Green is the reference tube: it uses the camera's own zoom, rotation and shift. Red and blue add their own errors on top. Small values are what you want: even 0.002 zoom difference grows into wide fringes over a few seconds of generations.",
    "",
    "## Tips",
    "",
    "- **Three-tube zebra:** the defaults: black-and-white zebra bands with yellow and blue zones and color fringes.",
    "- **Plain optical feedback (tubes aligned):** all eight tube sliders, Tube drift and Tube lag at 0.",
    "- **Rainbow spirals:** Invert per generation 0, Feedback gain 1.05, Camera contrast 1.4.",
    "- **Strong misconvergence:** Red tube zoom 0.006, Blue tube zoom -0.006, Red tube turn 0.5, Blue tube turn -0.5.",
    "- **Sideways color split:** Red tube shift X 0.006, Blue tube shift X -0.006, the other tube errors 0.",
    "- **Ghost trails:** Tube lag 0.9, Invert per generation 0, Feedback gain 1.",
    "- **Color cycling:** Input color 1, Hue drift 0.03.",
    "",
    "The loop starts from the input and clears whenever the shader is reloaded or the output size changes.",
    "",
    "## Known behavior",
    "",
    "VHS noise disturbs the picture line by line. The loop amplifies these small horizontal disturbances into short horizontal dashes like everything else, and zoom and rotation carry them outward, so after a while a band of dashes can gather along the frame's edge (most visibly on the right with the default rotation). Optical feedback does the same. Lower VHS noise, or set it to 0, if you don't want it."
  ]
}*/

// OPTICAL FEEDBACK V3 — the three-tube camera. Like v2, the loop advances genRate times per
// second and holds in between. Per generation:
//   pass 0 (tubeBuf): each colour tube films the monitor (previous loopBuf) with its own
//                     geometry - green = the camera's zoom/rotate/shift, red and blue add their
//                     misconvergence errors - and keeps some of its own last image (tube lag).
//   pass 1 (loopBuf): camera response (black, gain, contrast, inversion, folding, hue drift),
//                     mixed with the VHS'd input, then camcorder zebra and VHS noise - as in v2.
//   pass 2:           output with a last VCR chroma smear.

#define TAU 6.2831853

float hash(vec2 p){
    return fract(sin(dot(p, vec2(127.1, 311.7)))*43758.5453);
}

float luma(vec3 c){ return dot(c, vec3(0.299, 0.587, 0.114)); }

vec3 hueRotate(vec3 c, float h){
    float a = h*TAU;
    vec3 k = vec3(0.57735);
    float ca = cos(a);
    return c*ca + cross(k, c)*sin(a) + k*dot(k, c)*(1.0 - ca);
}

// True on frames where no new generation is due (both buffers just hold).
bool holding(){
    float rate = max(genRate, 0.1);
    return FRAMEINDEX >= 2 && floor(TIME*rate) == floor((TIME - TIMEDELTA)*rate);
}

// VHS line damage for screen row y (pixels): horizontal jitter (px), plus a tracking band that
// rolls up the frame and a head-switching tear at the bottom.
float vhsLineShift(float y){
    float v = clamp(vhsNoise, 0.0, 1.0);
    if (v <= 0.0) return 0.0;
    float H = RENDERSIZE.y;
    float frame = float(FRAMEINDEX);
    float jitter = (hash(vec2(floor(y), frame)) - 0.5)*v*3.0;
    float bandY = fract(TIME*0.07)*H*1.4 - H*0.2;
    float band = exp(-pow((y - bandY)/(H*0.03), 2.0));
    float track = band*(hash(vec2(floor(y*0.5), frame + 3.0)) - 0.3)*v*60.0;
    float head = (y < H*0.03) ? (1.0 - y/(H*0.03))*v*40.0 : 0.0;
    return jitter + track + head;
}

// Input with VHS treatment: line damage, chroma smeared sideways, saturation set by Eingangs-Farbe.
vec3 vhsInput(vec2 px){
    px.x += vhsLineShift(px.y);
    vec2 uv = px/RENDERSIZE;
    vec3 c = IMG_NORM_PIXEL(inputImage, uv).rgb;
    float bleed = (2.0 + vhsNoise*6.0)/RENDERSIZE.x;
    vec3 chroma = vec3(0.0);
    for (int i = 0; i < 5; i++)
        chroma += IMG_NORM_PIXEL(inputImage, uv + vec2((float(i) - 1.0)*bleed, 0.0)).rgb;
    chroma /= 5.0;
    return vec3(luma(c)) + (chroma - vec3(luma(chroma)))*color;
}

vec3 loopAt(vec2 uv){
    if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) return vec3(0.0);  // off the monitor
    return IMG_NORM_PIXEL(loopBuf, uv).rgb;
}

// One tube filming the monitor: zoom/rotate about the centre, then shift; soft focus; VHS-style
// sharpening along the line. Returns all three channels; the caller keeps the tube's own one.
vec3 tubeView(vec2 px, float zoom, float rotDeg, vec2 shift){
    vec2 c = RENDERSIZE*0.5;
    vec2 q = px - c;
    float a = radians(rotDeg);
    q = vec2(cos(a)*q.x - sin(a)*q.y, sin(a)*q.x + cos(a)*q.y)/zoom;
    vec2 uv = (q + c)/RENDERSIZE - shift;

    vec2 asp = vec2(RENDERSIZE.y/RENDERSIZE.x, 1.0);
    float r = (1.0 - clamp(fbFocus, 0.0, 1.0))*0.01;
    vec3 v = loopAt(uv)*0.4 + 0.15*(loopAt(uv + vec2(r, 0.0)*asp) + loopAt(uv - vec2(r, 0.0)*asp)
                                   + loopAt(uv + vec2(0.0, r)) + loopAt(uv - vec2(0.0, r)));
    if (sharpen > 0.0){
        vec2 sx = vec2(2.0/RENDERSIZE.x, 0.0);
        vec3 side = 0.5*(loopAt(uv + sx) + loopAt(uv - sx));
        v += sharpen*(v - side);
    }
    return v;
}

// Slow wandering of a tube's misconvergence (warm-up drift): incommensurate sines, -1..1.
float wander(float seed){
    return 0.6*sin(TIME*0.13 + seed*7.1) + 0.4*sin(TIME*0.31 + seed*3.7);
}

void main(){
    vec2 px = gl_FragCoord.xy;

    if (PASSINDEX == 0){
        if (holding() || FRAMEINDEX < 2){
            gl_FragColor = vec4(IMG_THIS_NORM_PIXEL(tubeBuf).rgb, 1.0);
            return;
        }

        // The tubes read the monitor through the VHS line damage, so tears feed back.
        vec2 p = px + vec2(vhsLineShift(px.y)*0.5, 0.0);
        float d = clamp(tubeDrift, 0.0, 1.0);
        vec2 shift = vec2(fbShiftX, fbShiftY);

        float red = tubeView(p, fbZoom + rZoom + d*0.003*wander(1.0), fbRotateDeg + rRotDeg + d*0.4*wander(2.0),
                             shift + vec2(rShiftX, rShiftY) + d*0.003*vec2(wander(3.0), wander(4.0))).r;
        float grn = tubeView(p, fbZoom, fbRotateDeg, shift).g;
        float blu = tubeView(p, fbZoom + bZoom + d*0.003*wander(5.0), fbRotateDeg + bRotDeg + d*0.4*wander(6.0),
                             shift + vec2(bShiftX, bShiftY) + d*0.003*vec2(wander(7.0), wander(8.0))).b;
        vec3 now = vec3(red, grn, blu);

        // Tube lag: each tube keeps part of its last image - red longest, blue shortest.
        vec3 lag = clamp(tubeLag, 0.0, 0.95)*vec3(1.0, 0.75, 0.5);
        vec3 prev = IMG_THIS_NORM_PIXEL(tubeBuf).rgb;
        gl_FragColor = vec4(mix(now, prev, lag), 1.0);
        return;
    }

    if (PASSINDEX == 1){
        if (holding()){
            gl_FragColor = vec4(IMG_THIS_NORM_PIXEL(loopBuf).rgb, 1.0);
            return;
        }

        vec3 src = vhsInput(px);
        if (FRAMEINDEX < 2){
            gl_FragColor = vec4(src, 1.0);
            return;
        }

        vec3 cam = IMG_THIS_NORM_PIXEL(tubeBuf).rgb;

        // Camera response: black level, gain, S-curve contrast around mid-grey, soft ceiling.
        cam = max(cam - fbBlack, 0.0)/max(1.0 - fbBlack, 0.05)*fbGain;
        cam = 0.5 + (cam - 0.5)*contrast;
        cam = 0.5 + 0.55*tanh((cam - 0.5)/0.55);

        // Inversion every generation: edges alternate black/white as they travel = zebra bands.
        cam = mix(cam, 1.0 - cam, clamp(invert, 0.0, 1.0));

        // Brightness folding: levels fold back like a triangle wave, adding contour stripes.
        if (fold > 0.0){
            float k = 1.0 + fold*7.0;
            vec3 tri = 1.0 - abs(fract(cam*k*0.5)*2.0 - 1.0);
            cam = mix(cam, tri, smoothstep(0.0, 0.3, fold));
        }

        if (hueDrift != 0.0)
            cam = clamp(hueRotate(cam, hueDrift), 0.0, 1.5);

        vec3 v = mix(src, cam, clamp(fbMix, 0.0, 1.0));

        // Camcorder zebra on overexposed areas - inside the loop, so it gets filmed again.
        if (zebra > 0.0){
            float over = smoothstep(zebraLevel - 0.03, zebraLevel + 0.03, luma(v));
            float stripes = step(0.5, fract((px.x + px.y)/(RENDERSIZE.y*0.02) - TIME*1.5));
            v = mix(v, v*stripes, over*zebra);
        }

        // VHS noise: grain plus occasional white dropout streaks.
        if (vhsNoise > 0.0){
            float frame = float(FRAMEINDEX);
            v += (hash(px + frame) - 0.5)*vhsNoise*0.12;
            float dropRow = floor(px.y/2.0);
            if (hash(vec2(dropRow, frame)) < vhsNoise*0.004){
                float x0 = hash(vec2(dropRow + 5.0, frame))*RENDERSIZE.x;
                float len = hash(vec2(dropRow + 9.0, frame))*RENDERSIZE.x*0.2;
                if (px.x > x0 && px.x < x0 + len) v = vec3(1.0);
            }
        }

        gl_FragColor = vec4(clamp(v, 0.0, 1.5), 1.0);
        return;
    }

    // Output: one last horizontal chroma smear, like playback on a VCR.
    vec2 uv = isf_FragNormCoord;
    vec3 c = IMG_NORM_PIXEL(loopBuf, uv).rgb;
    vec2 b = vec2(3.0/RENDERSIZE.x, 0.0);
    vec3 cs = (IMG_NORM_PIXEL(loopBuf, uv - b).rgb + c + IMG_NORM_PIXEL(loopBuf, uv + b).rgb)/3.0;
    vec3 outc = vec3(luma(c)) + (cs - vec3(luma(cs)));
    gl_FragColor = vec4(clamp(outc, 0.0, 1.0), 1.0);
}
