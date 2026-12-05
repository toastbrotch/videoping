/*{
  "DESCRIPTION": "Keyed optical feedback after Dan Sandin's Image Processor: a camera-at-the-monitor feedback loop that only runs where a keyer lets it. The key comes from the input's brightness, from the loop itself or from motion; outside the key the live input shows (or black).",
  "WARNING": "About 10 ms per frame at 1080p on an Intel Iris Xe (fine on a dedicated GPU).",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "feedback", "keying", "analog"],
  "INPUTS": [
    { "NAME": "inputImage",   "TYPE": "image" },
    { "NAME": "genRate",      "LABEL": "Generations/s",          "TYPE": "float", "DEFAULT": 15.0,  "MIN": 1.0,   "MAX": 60.0,
      "DESCRIPTION": "How many feedback generations per second (as in optical feedback). Lower = slower; below about 8 it steps visibly." },
    { "NAME": "fbMix",        "LABEL": "Feedback mix (in the key)",     "TYPE": "float", "DEFAULT": 1.0,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Inside the key: how much of the fed-back camera picture versus the live input." },
    { "NAME": "fbGain",       "LABEL": "Feedback gain",             "TYPE": "float", "DEFAULT": 1.3,   "MIN": 0.0,   "MAX": 3.0,
      "DESCRIPTION": "Brightness of the camera picture each generation. Around 1 = stable echoes; above 1 the keyed areas grow and saturate to flat color, below 1 they fade." },
    { "NAME": "fbZoom",       "LABEL": "Camera zoom",               "TYPE": "float", "DEFAULT": 1.028, "MIN": 0.97,  "MAX": 1.03,
      "DESCRIPTION": "Zoom per generation. Above 1 = echoes flow outward." },
    { "NAME": "fbRotateDeg",  "LABEL": "Camera turn (degrees)",     "TYPE": "float", "DEFAULT": 0.52,   "MIN": -2.0,  "MAX": 2.0,
      "DESCRIPTION": "Rotation per generation, for spirals." },
    { "NAME": "fbShiftX",     "LABEL": "Camera shift X",          "TYPE": "float", "DEFAULT": 0.002,   "MIN": -0.05, "MAX": 0.05,
      "DESCRIPTION": "Sideways shift per generation; positive = right." },
    { "NAME": "fbShiftY",     "LABEL": "Camera shift Y",          "TYPE": "float", "DEFAULT": 0.0,   "MIN": -0.05, "MAX": 0.05,
      "DESCRIPTION": "Vertical shift per generation; positive = up." },
    { "NAME": "fbFocus",      "LABEL": "Camera focus",           "TYPE": "float", "DEFAULT": 0.85,  "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Camera focus. Low = soft glowing echoes, 1 = sharp." },
    { "NAME": "fbBlack",      "LABEL": "Black level",               "TYPE": "float", "DEFAULT": 0.0,  "MIN": 0.0,   "MAX": 0.3,
      "DESCRIPTION": "Subtracted every generation; higher = echoes die out faster." },
    { "NAME": "contrast",     "LABEL": "Camera contrast",           "TYPE": "float", "DEFAULT": 4.0,   "MIN": 0.5,   "MAX": 4.0,
      "DESCRIPTION": "Contrast of the camera. Higher = hard zebra edges." },
    { "NAME": "invert",       "LABEL": "Invert per generation","TYPE": "float", "DEFAULT": 0.14,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Inverts the camera picture every generation, for zebra bands inside the key. Flickers at 1." },
    { "NAME": "keySource",    "LABEL": "Key source (input / loop / motion)", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "Which signal cuts the key. 0 = brightness of the input: feedback where the input is bright (with the default levels). 1 = brightness of the fed-back picture itself: the loop keys itself, so keyed areas can grow or eat themselves away. 2 = difference between input and feedback: feedback where the picture changes (motion). In-between values blend." },
    { "NAME": "keyLow",       "LABEL": "Key low",                 "TYPE": "float", "DEFAULT": 0.37,  "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Lower level of the key window: the key is on where the signal is above this." },
    { "NAME": "keyHigh",      "LABEL": "Key high",                  "TYPE": "float", "DEFAULT": 1.1,   "MIN": 0.0,   "MAX": 1.1,
      "DESCRIPTION": "Upper level: the key is off again above this. 1.1 = no upper limit. Lower it to key only a band of brightness." },
    { "NAME": "keySoft",      "LABEL": "Key softness",             "TYPE": "float", "DEFAULT": 0.04,  "MIN": 0.0,   "MAX": 0.3,
      "DESCRIPTION": "Softness of the key edges. 0 = hard cut, higher = soft blend between inside and outside." },
    { "NAME": "keyInvert",    "LABEL": "Invert key",           "TYPE": "float", "DEFAULT": 0.0,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Swaps inside and outside: feedback in the dark areas instead of the bright ones." },
    { "NAME": "keyMemory",    "LABEL": "Key memory",           "TYPE": "float", "DEFAULT": 0.059,   "MIN": 0.0,   "MAX": 0.99,
      "DESCRIPTION": "Keyed areas stay open after the signal has left them and fade at this rate per generation. 0.9+ = long-lasting holes that motion (Key source 2) paints into the picture." },
    { "NAME": "outsideBlack", "LABEL": "Black outside",            "TYPE": "float", "DEFAULT": 0.02,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Outside the key: 0 = live input, 1 = black (only the feedback is visible)." },
    { "NAME": "keyEdge",      "LABEL": "Key edges",                "TYPE": "float", "DEFAULT": 0.4,   "MIN": 0.0,   "MAX": 2.0,
      "DESCRIPTION": "Glowing outline along the key's edge. It's fed back too, so outlines echo outward." },
    { "NAME": "keyEdgeHue",   "LABEL": "Key edge hue",        "TYPE": "float", "DEFAULT": 0.55,  "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Color of that outline (around the color wheel; 0.55 = cyan)." },
    { "NAME": "colorize",     "LABEL": "Colorizer",                 "TYPE": "float", "DEFAULT": 0.0,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Sandin-style colorizer on the output: brightness is cut into bands, and each band gets its own color. 0 = off (the plain picture)." },
    { "NAME": "colorBands",   "LABEL": "Colorizer steps",          "TYPE": "float", "DEFAULT": 4.6,   "MIN": 2.0,   "MAX": 16.0,
      "DESCRIPTION": "How many brightness bands, so how many colors." },
    { "NAME": "colorHue",     "LABEL": "Colorizer hue",         "TYPE": "float", "DEFAULT": 0.0,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Shifts all band colors around the color wheel." },
    { "NAME": "colorSpeed",   "LABEL": "Colorizer speed",           "TYPE": "float", "DEFAULT": 0.05,  "MIN": -1.0,  "MAX": 1.0,
      "DESCRIPTION": "Lets the band colors cycle over time (turns per second). 0 = fixed colors." },
    { "NAME": "inputColor",   "LABEL": "Input color",            "TYPE": "float", "DEFAULT": 0.0,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Saturation of the input. 0 = black and white in, so color only comes from the tubes, the key edges and the colorizer." },
    { "NAME": "tubeSpread",   "LABEL": "Tube errors",            "TYPE": "float", "DEFAULT": 0.2,   "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Three-tube misconvergence: red zooms and turns slightly more than green, blue slightly less, so color fringes part over generations (as in optical-feedback-3tubes, in one slider)." },
    { "NAME": "sharpen",      "LABEL": "Sharpening",                "TYPE": "float", "DEFAULT": 0.5,   "MIN": 0.0,   "MAX": 3.0,
      "DESCRIPTION": "Edge sharpening in the camera; its overshoot adds parallel echo lines." },
    { "NAME": "noise",        "LABEL": "Noise",                  "TYPE": "float", "DEFAULT": 0.05,  "MIN": 0.0,   "MAX": 1.0,
      "DESCRIPTION": "Grain, fresh every generation. It gives the loop something to grow from in flat areas." }
  ],
  "PASSES": [
    { "TARGET": "loopBuf", "PERSISTENT": true, "FLOAT": true },
    {}
  ],
  "DOC": [
    "**Keyed optical feedback**, after the Sandin Image Processor, a modular analog video synthesizer Dan Sandin built in Chicago in 1971–73. Its keyers decided *where* in the picture an effect happens.",
    "",
    "Here the effect is a camera-at-the-monitor feedback loop, as in `optical-feedback`, with zoom, rotation, shift, contrast and per-generation inversion. A **window keyer** decides where that feedback runs:",
    "- **Inside the key:** the picture grows, spirals and echoes.",
    "- **Outside the key:** the live input stays calm, or turns black.",
    "",
    "This gives controlled compositions instead of full-frame chaos. Glowing **key edges** are fed back as well, a light **three-tube misconvergence** adds color fringes, and a **colorizer**, Sandin's trademark, turns brightness bands into colors on the way out.",
    "",
    "## Tips",
    "",
    "- **Keyed zebra spirals:** the defaults: very high contrast and gain above 1 turn the bright parts of the clip into hard, spiralling feedback bands that zoom outward, while the dark parts stay live, in black and white with light tube fringes and cyan key edges. Turn Colorizer up for color.",
    "- **Feedback only in a brightness band:** Key low 0.3, Key high 0.6, Key edges 1.2.",
    "- **Self-keying loop:** Key source 1, Key low 0.5. The feedback decides where it continues.",
    "- **Motion painting:** Key source 2, Key low 0.1, Key memory 0.9. Movement opens holes that keep spiralling.",
    "- **Zebra in the shadows:** Invert key 1, Black outside 1, Invert per generation 1, Camera contrast 1.8.",
    "- **Black-and-white tube fringes:** Colorizer 0, Tube errors 0.6.",
    "- **Long-lived self-keyed shapes:** Key memory 0.97, Key source 1, Key low 0.6, Colorizer steps 12.",
    "",
    "The defaults run the loop hot (gain 1.3, contrast 4). That's what makes the hard bands; together with Key source 1 or a high Key memory it lets the keyed area take over the whole frame and saturate into flat areas. Lower the gain or raise Black level to bring structure back."
  ]
}*/

// OPTICAL FEEDBACK KEYER — Sandin-style keyed feedback. Per generation (genRate per second, held
// in between as in optical-feedback-v2), pass 0 writes loopBuf:
//   rgb = mix(outside, inside, key) + key-edge glow
//         inside  = mix(input, camera(previous loopBuf), fbMix)
//         outside = input, faded to black by outsideBlack
//   a   = the key, remembered: max(key now, key before * keyMemory)
// Pass 1 shows loopBuf through the colorizer (brightness bands -> colours, output only).

#define TAU 6.2831853

float hash(vec2 p){
    return fract(sin(dot(p, vec2(127.1, 311.7)))*43758.5453);
}

float luma(vec3 c){ return dot(c, vec3(0.299, 0.587, 0.114)); }

vec3 hsv(float h, float s, float v){
    vec3 c = clamp(abs(mod(h*6.0 + vec3(0.0, 4.0, 2.0), 6.0) - 3.0) - 1.0, 0.0, 1.0);
    return v*mix(vec3(1.0), c, s);
}

bool holding(){
    float rate = max(genRate, 0.1);
    return FRAMEINDEX >= 2 && floor(TIME*rate) == floor((TIME - TIMEDELTA)*rate);
}

vec3 inputAt(vec2 px){
    vec3 c = IMG_NORM_PIXEL(inputImage, px/RENDERSIZE).rgb;
    return mix(vec3(luma(c)), c, inputColor);
}

vec3 loopAt(vec2 uv){
    if (uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0) return vec3(0.0);  // off the monitor
    return IMG_NORM_PIXEL(loopBuf, uv).rgb;
}

// The camera filming the monitor with the given geometry: soft focus and light sharpening.
vec3 view(vec2 px, float zoom, float rotDeg){
    vec2 c = RENDERSIZE*0.5;
    vec2 q = px - c;
    float a = radians(rotDeg);
    q = vec2(cos(a)*q.x - sin(a)*q.y, sin(a)*q.x + cos(a)*q.y)/zoom;
    vec2 uv = (q + c)/RENDERSIZE - vec2(fbShiftX, fbShiftY);

    vec2 asp = vec2(RENDERSIZE.y/RENDERSIZE.x, 1.0);
    float r = (1.0 - clamp(fbFocus, 0.0, 1.0))*0.01;
    vec3 v = loopAt(uv)*0.4 + 0.15*(loopAt(uv + vec2(r, 0.0)*asp) + loopAt(uv - vec2(r, 0.0)*asp)
                                   + loopAt(uv + vec2(0.0, r)) + loopAt(uv - vec2(0.0, r)));
    if (sharpen > 0.0){
        vec2 sx = vec2(2.0/RENDERSIZE.x, 0.0);
        v += sharpen*(v - 0.5*(loopAt(uv + sx) + loopAt(uv - sx)));
    }
    return v;
}

// Camera with a symmetric three-tube misconvergence: red zooms/turns a little more than green,
// blue a little less, so the channels part over generations.
vec3 camera(vec2 px){
    float s = clamp(tubeSpread, 0.0, 1.0);
    if (s <= 0.0) return view(px, fbZoom, fbRotateDeg);
    float r = view(px, fbZoom + 0.004*s, fbRotateDeg + 0.3*s).r;
    float g = view(px, fbZoom, fbRotateDeg).g;
    float b = view(px, fbZoom - 0.004*s, fbRotateDeg - 0.3*s).b;
    return vec3(r, g, b);
}

void main(){
    vec2 px = gl_FragCoord.xy;

    if (PASSINDEX == 0){
        if (holding()){
            gl_FragColor = IMG_THIS_NORM_PIXEL(loopBuf);
            return;
        }

        vec3 src = inputAt(px);
        if (FRAMEINDEX < 2){
            gl_FragColor = vec4(src, 0.0);
            return;
        }

        // Camera response: black level, gain, contrast around mid-grey, soft ceiling, inversion.
        vec3 cam = camera(px);
        cam = max(cam - fbBlack, 0.0)/max(1.0 - fbBlack, 0.05)*fbGain;
        cam = 0.5 + (cam - 0.5)*contrast;
        cam = 0.5 + 0.55*tanh((cam - 0.5)/0.55);
        cam = mix(cam, 1.0 - cam, clamp(invert, 0.0, 1.0));

        // Key signal: input brightness -> fed-back brightness -> |input - feedback| (motion).
        vec4 prev = IMG_THIS_NORM_PIXEL(loopBuf);
        float ks = clamp(keySource, 0.0, 2.0);
        float sigIn = luma(src);
        float sigLoop = luma(cam);
        float sigDiff = clamp(abs(sigIn - luma(prev.rgb))*2.0, 0.0, 1.0);
        float sig = mix(sigIn, sigLoop, clamp(ks, 0.0, 1.0));
        sig = mix(sig, sigDiff, clamp(ks - 1.0, 0.0, 1.0));

        // Window key between keyLow and keyHigh, softened, optionally inverted, remembered.
        float s = max(keySoft, 0.002);
        float key = smoothstep(keyLow - s, keyLow + s, sig)*(1.0 - smoothstep(keyHigh - s, keyHigh + s, sig));
        key = mix(key, 1.0 - key, clamp(keyInvert, 0.0, 1.0));
        key = max(key, prev.a*keyMemory);

        vec3 inside = mix(src, cam, clamp(fbMix, 0.0, 1.0));
        vec3 outside = src*(1.0 - clamp(outsideBlack, 0.0, 1.0));
        vec3 v = mix(outside, inside, key);

        // Glowing key edges (where the key is half on) - fed back, so they echo outward.
        float edge = 1.0 - abs(2.0*key - 1.0);
        v += keyEdge*edge*edge*hsv(keyEdgeHue, 0.8, 1.0);

        if (noise > 0.0)
            v += (hash(px + float(FRAMEINDEX)) - 0.5)*noise*0.15;

        gl_FragColor = vec4(clamp(v, 0.0, 1.5), key);
        return;
    }

    // Colorizer: brightness is cut into colorBands bands, each its own hue (cycling over time),
    // keeping the band's brightness - Sandin's colourizer look. Mixed over the plain picture.
    vec3 c = clamp(IMG_THIS_NORM_PIXEL(loopBuf).rgb, 0.0, 1.0);
    if (colorize > 0.0){
        float n = floor(clamp(colorBands, 2.0, 16.0));
        float l = luma(c);
        float band = min(floor(l*n), n - 1.0);
        vec3 col = hsv(fract(colorHue + band/n + TIME*colorSpeed), 0.85, 0.25 + 0.75*(band + 1.0)/n);
        c = mix(c, col, clamp(colorize, 0.0, 1.0));
    }
    gl_FragColor = vec4(c, 1.0);
}
