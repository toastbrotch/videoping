/*{
  "DESCRIPTION": "Shows what changed: moving parts light up, still areas go black. Exact mode compares with the frame 1 to 3 frames ago; memory mode compares with a slowly updating average, so motion glows and things that leave leave ghosts.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "stylize", "motion"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "uMode",     "LABEL": "Mode (0 exact, 1 memory)", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Below 0.5: compare with a frame a fixed number of frames ago (Delay). From 0.5: compare with the running average (Memory)." },
    { "NAME": "uDelay",    "LABEL": "Delay (frames)",          "TYPE": "float", "DEFAULT": 1.0, "MIN": 1.0, "MAX": 3.0,
      "DESCRIPTION": "Exact mode: how many frames back to compare with. More = thicker, doubled outlines on fast motion." },
    { "NAME": "uMemory",   "LABEL": "Memory",                    "TYPE": "float", "DEFAULT": 0.3, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Memory mode: how long the average remembers, from about a tenth of a second (0) to ten seconds (1). Short = only fast motion lights up; long = slow motion lights up too, and departures leave long-lasting ghosts. Counted in seconds, so the same at any frame rate." },
    { "NAME": "uHardness", "LABEL": "Hardness",                       "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Contrast of the result, as in the plugin. 0 = soft gray, proportional to how much changed; 1 = any change at all goes straight to white." },
    { "NAME": "uColor",    "LABEL": "Color",                          "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "0 = the difference in gray (as in the plugin); 1 = in color, so a red object moving over blue lights up in the colors that changed." },
    { "NAME": "uUnder",    "LABEL": "Original underneath",              "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Mixes the original picture in underneath, so only the motion glows on top of a visible image. 0 = black background, as in the plugin." }
  ],
  "PASSES": [
    { "TARGET": "f3", "PERSISTENT": true, "FLOAT": true },
    { "TARGET": "f2", "PERSISTENT": true, "FLOAT": true },
    { "TARGET": "f1", "PERSISTENT": true, "FLOAT": true },
    { "TARGET": "f0", "PERSISTENT": true, "FLOAT": true },
    {}
  ],
  "DOC": [
    "It shows **what changed**: moving parts of the picture light up, still areas go black, like the FrameDiff FreeFrame plugin.",
    "",
    "It has two ways of deciding what counts as \"changed\":",
    "- **Exact (Mode 0):** compares each frame with the frame 1, 2 or 3 frames ago, as the plugin does. Moving edges light up as sharp outlines, doubled by the delay.",
    "- **Memory (Mode 1):** compares with a slowly updating average of the recent past instead, which remembers anywhere from a tenth of a second to ten seconds. Motion glows. Things that stop moving fade out. Things that leave the picture leave a ghost of where they were, until the memory catches up.",
    "",
    "It delays at most 3 frames; for longer delays, use Memory mode.",
    "",
    "## Tips",
    "",
    "- **The plugin's look:** the defaults (exact, 1 frame).",
    "- **Hard motion outlines:** Delay 2, Hardness 0.9.",
    "- **Motion detector / ghost trails:** Mode 1, Memory 0.8, Color 1.",
    "- **Glowing motion over the picture:** Mode 1, Memory 0.3, Original underneath 0.4.",
    "",
    "- **Heat camera of the motion:** frame-diff → gradient-map (thermal).",
    "- **Motion with spiralling trails:** frame-diff → feedback."
  ]
}*/

// FRAMEDIFF — four persistent buffers hand frames down a chain, oldest first, so each reads its
// neighbour before that one is overwritten: after the four passes f0 = this frame, f1 = 1 frame
// ago, f2 = 2, f3 = 3. (Only four, because the FreeFrame 1 ISF Effect allows four buffers.)
// The memory mode's running average lives in the alpha channels of f0, f1 and f2 - one colour
// channel each - so it fits in the same four buffers. Its time constant is in seconds (via
// TIMEDELTA), so it behaves the same at any frame rate.

vec3 inputRGB(){
    vec4 c = IMG_THIS_NORM_PIXEL(inputImage);
    if (c.a > 0.0) c.rgb /= c.a;          // FFGL hands effects premultiplied input
    return c.rgb;
}

// Running average of one channel: last average (this buffer's own alpha) moved towards `v`.
float average(float last, float v){
    float tau = mix(0.03, 10.0, uMemory*uMemory);               // seconds
    float k = 1.0 - exp(-max(TIMEDELTA, 0.0)/tau);
    return FRAMEINDEX < 2 ? v : mix(last, v, k);
}

void main(){
    vec3 cur = inputRGB();

    if (PASSINDEX == 0){                  // f3 <- f2
        gl_FragColor = vec4(IMG_THIS_NORM_PIXEL(f2).rgb, 0.0);
        return;
    }
    if (PASSINDEX == 1){                  // f2 <- f1, alpha: average of blue
        gl_FragColor = vec4(IMG_THIS_NORM_PIXEL(f1).rgb, average(IMG_THIS_NORM_PIXEL(f2).a, cur.b));
        return;
    }
    if (PASSINDEX == 2){                  // f1 <- f0, alpha: average of green
        gl_FragColor = vec4(IMG_THIS_NORM_PIXEL(f0).rgb, average(IMG_THIS_NORM_PIXEL(f1).a, cur.g));
        return;
    }
    if (PASSINDEX == 3){                  // f0 <- input, alpha: average of red
        gl_FragColor = vec4(cur, average(IMG_THIS_NORM_PIXEL(f0).a, cur.r));
        return;
    }

    // Output: difference against the delayed frame or the running average.
    vec3 past;
    if (uMode >= 0.5){
        past = vec3(IMG_THIS_NORM_PIXEL(f0).a, IMG_THIS_NORM_PIXEL(f1).a, IMG_THIS_NORM_PIXEL(f2).a);
    } else {
        float d = floor(clamp(uDelay, 1.0, 3.0) + 0.5);
        past = d < 1.5 ? IMG_THIS_NORM_PIXEL(f1).rgb : (d < 2.5 ? IMG_THIS_NORM_PIXEL(f2).rgb : IMG_THIS_NORM_PIXEL(f3).rgb);
    }
    if (FRAMEINDEX < 4 && uMode < 0.5) past = cur;   // the chain isn't filled yet

    vec3 diff = abs(cur - past);
    // Same contrast curve as the plugin: scale 1 at hardness 0, 256 at hardness 1.
    float scale = 1.0/(1.0 - uHardness + 1.0/256.0);
    float grey = clamp(dot(diff, vec3(0.299, 0.587, 0.114))*scale, 0.0, 1.0);
    vec3 col = clamp(diff*scale, 0.0, 1.0);
    vec3 v = mix(vec3(grey), col, uColor);
    gl_FragColor = vec4(clamp(cur*uUnder + v, 0.0, 1.0), 1.0);
}
