/*{
  "DESCRIPTION": "The everyday picture tools in one effect: crop (with soft edges and rounded corners, in place or scaled up to fill the frame), flip, turn in 90 degree steps or any angle, zoom, stretch, move, mirror a half, a border around the picture, and what shows outside it (transparent, black, a color, repeated, mirrored or stretched edges).",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "geometry", "utility"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "cropLeft", "LABEL": "Crop left", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cuts away this share of the picture's width from the left." },
    { "NAME": "cropRight", "LABEL": "Crop right", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cuts away this share of the picture's width from the right." },
    { "NAME": "cropTop", "LABEL": "Crop top", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cuts away this share of the picture's height from the top." },
    { "NAME": "cropBottom", "LABEL": "Crop bottom", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "Cuts away this share of the picture's height from the bottom." },
    { "NAME": "cropFit", "LABEL": "Cropped part", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2], "LABELS": ["stays in place", "fills the frame", "fits the frame"],
      "DESCRIPTION": "stays in place = the rest is cut away, the part stays where it was; fills the frame = the part is stretched to the whole frame; fits the frame = the part is scaled up as far as it fits, keeping its shape." },
    { "NAME": "corners", "LABEL": "Round corners", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 540.0,
      "DESCRIPTION": "Radius of rounded corners of the (cropped) picture, in pixels at 1080p: 540 on a square makes a circle." },
    { "NAME": "feather", "LABEL": "Soft edge", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 300.0,
      "DESCRIPTION": "Fades the edges of the (cropped) picture out, in pixels at 1080p: 0 = a clean cut." },
    { "NAME": "flipH", "LABEL": "Flip left-right", "TYPE": "bool", "DEFAULT": false,
      "DESCRIPTION": "Flips the picture horizontally, as in a mirror." },
    { "NAME": "flipV", "LABEL": "Flip upside down", "TYPE": "bool", "DEFAULT": false,
      "DESCRIPTION": "Flips the picture vertically." },
    { "NAME": "turn", "LABEL": "Turn", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3], "LABELS": ["0", "90 left", "180", "90 right"],
      "DESCRIPTION": "Turns the picture in quarter turns." },
    { "NAME": "angle", "LABEL": "Angle", "TYPE": "float", "DEFAULT": 0.0, "MIN": -180.0, "MAX": 180.0,
      "DESCRIPTION": "Turns the picture by any angle, in degrees, on top of Turn; positive turns left." },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.05, "MAX": 10.0,
      "DESCRIPTION": "Size of the picture: 1 = as it is, 0.5 = half, 2 = double." },
    { "NAME": "scaleX", "LABEL": "Width", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.05, "MAX": 5.0,
      "DESCRIPTION": "Stretches the picture's width (after the turn, so it is always the width on screen)." },
    { "NAME": "scaleY", "LABEL": "Height", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.05, "MAX": 5.0,
      "DESCRIPTION": "Stretches the picture's height on screen." },
    { "NAME": "position", "LABEL": "Position", "TYPE": "point2D", "DEFAULT": [0.0, 0.0], "MIN": [-1.0, -1.0], "MAX": [1.0, 1.0],
      "DESCRIPTION": "Moves the picture: -1 / 1 = by half the screen, so the middle of the picture reaches the edge." },
    { "NAME": "mirror", "LABEL": "Mirror", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["off", "left onto right", "right onto left", "top onto bottom", "bottom onto top", "four quarters"],
      "DESCRIPTION": "Folds one half of the screen onto the other, so the result is symmetric; four quarters folds the top left quarter into all four." },
    { "NAME": "border", "LABEL": "Border", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 100.0,
      "DESCRIPTION": "A frame around the (cropped) picture, in pixels at 1080p; it follows the round corners." },
    { "NAME": "borderColor", "LABEL": "Border color", "TYPE": "color", "DEFAULT": [1.0, 1.0, 1.0, 1.0],
      "DESCRIPTION": "Color of the border." },
    { "NAME": "outside", "LABEL": "Outside the picture", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["transparent", "black", "color", "repeat", "repeat mirrored", "stretch edges"],
      "DESCRIPTION": "What shows where the picture is not (after cropping, zooming out or moving): transparent (the layer below shows through), black, the Outside color, the (cropped) picture repeated, repeated and mirrored, or its edge pixels stretched." },
    { "NAME": "outsideColor", "LABEL": "Outside color", "TYPE": "color", "DEFAULT": [0.0, 0.0, 0.0, 1.0],
      "DESCRIPTION": "The color outside the picture, for Outside the picture = color." }
  ],
  "DOC": [
    "The basic tools of a video mixer, in one effect. The order is the natural one: the picture is cropped first (Crop, Round corners, Soft edge, Border belong to the picture), then flipped, turned, zoomed, stretched and moved as a whole; Mirror folds the screen at the end.",
    "",
    "## Tips",
    "",
    "- **Picture in picture:** Zoom 0.35, Position 0.6 / 0.6, Round corners 30, Border 4, Outside transparent.",
    "- **Crop to a detail:** set the four crops, Cropped part fits the frame.",
    "- **Circle mask:** Crop left and right 0.22 (on 16:9), Round corners 540, Soft edge 20.",
    "- **Vertical video on a wide screen:** Turn 90, Outside stretch edges or repeat mirrored.",
    "- **Tiles:** Zoom 0.25, Outside repeat; with Border 2 a grid of frames.",
    "- **Projector hung upside down:** Flip upside down and Flip left-right (or Turn 180).",
    "- For a moving or spinning picture use transform; for a moving mirror line, mirror."
  ]
}*/

// Every output pixel asks where it comes from: mirror fold, then move, turn, scale and flip
// undone, which gives a point in the frame of the (cropped) picture; that frame is mapped onto
// the crop rectangle (in place, filling or fitting), wrapped by the outside mode, and masked by
// the crop rectangle with its round corners, soft edge and border (a rounded box distance, in
// pixels of the picture).

float sdRoundBox(vec2 p, vec2 b, float r) {
    vec2 q = abs(p) - b + r;
    return length(max(q, 0.0)) + min(max(q.x, q.y), 0.0) - r;
}

void main() {
    vec2 R = RENDERSIZE;
    float px = R.y / 1080.0;
    vec2 p = gl_FragCoord.xy - 0.5 * R;                      // pixels from the middle

    // mirror: fold the screen
    if (mirror == 1 && p.x > 0.0) p.x = -p.x;
    if (mirror == 2 && p.x < 0.0) p.x = -p.x;
    if (mirror == 3 && p.y < 0.0) p.y = -p.y;
    if (mirror == 4 && p.y > 0.0) p.y = -p.y;
    if (mirror == 5) p = vec2(-abs(p.x), abs(p.y));

    // move, then undo turn, scale and flip
    p -= position * 0.5 * R;
    float a = -(float(turn) * 90.0 + angle) * 0.0174533;
    p /= vec2(scaleX, scaleY);
    p = mat2(cos(a), sin(a), -sin(a), cos(a)) * p;
    p /= zoom;
    if (flipH) p.x = -p.x;
    if (flipV) p.y = -p.y;

    // the crop rectangle, in pixels of the picture (y up: bottom is at the low end)
    vec2 cMin = vec2(cropLeft, cropBottom) * R;
    vec2 cMax = vec2(1.0 - cropRight, 1.0 - cropTop) * R;
    vec2 cSize = max(cMax - cMin, vec2(1.0));
    vec2 cMid = 0.5 * (cMin + cMax);

    // the point in the picture, in its pixels
    vec2 sp;
    if (cropFit == 1)      sp = cMid + p * cSize / R;
    else if (cropFit == 2) sp = cMid + p / min(R.x / cSize.x, R.y / cSize.y);
    else                   sp = p + 0.5 * R;

    // outside modes that continue the picture: wrap inside the crop rectangle
    vec2 rel = (sp - cMin) / cSize;
    if (outside == 3) rel = fract(rel);
    else if (outside == 4) rel = 1.0 - abs(1.0 - mod(rel, 2.0));
    else if (outside == 5) rel = clamp(rel, 0.0, 1.0);
    bool wraps = outside >= 3;
    if (wraps) sp = cMin + rel * cSize;

    // the mask: rounded crop rectangle with soft edge and border
    float fit = cropFit == 1 ? sqrt(R.x / cSize.x * R.y / cSize.y) : (cropFit == 2 ? min(R.x / cSize.x, R.y / cSize.y) : 1.0);
    float pxPerSrc = max(zoom * sqrt(scaleX * scaleY) * fit, 1e-4);   // screen pixels per picture pixel
    float rad = min(corners * px / pxPerSrc, 0.5 * min(cSize.x, cSize.y));
    float d = sdRoundBox(sp - cMid, 0.5 * cSize, rad) * pxPerSrc;      // in screen pixels
    float fe = feather * px;
    float inside = fe > 0.0 ? 1.0 - smoothstep(-fe, 0.0, d) : 1.0 - smoothstep(-0.5, 0.5, d);
    float bw = border * px;
    float inBorder = bw > 0.0 ? (1.0 - smoothstep(bw - 0.5, bw + 0.5, d)) * smoothstep(-0.5, 0.5, d) : 0.0;
    if (bw > 0.0 && fe > 0.0) inside = 1.0 - smoothstep(-fe, 0.0, d);

    vec4 c = texture(inputImage, clamp(sp / R, 0.0, 1.0));
    // straight alpha: the picture keeps its own alpha inside, the mask cuts it
    vec4 pic = vec4(c.rgb, c.a * inside);
    vec4 bcol = vec4(borderColor.rgb, inBorder);
    // the border over the picture's cut edge
    vec4 o;
    o.a = bcol.a + pic.a * (1.0 - bcol.a);
    o.rgb = o.a > 1e-4 ? (bcol.rgb * bcol.a + pic.rgb * pic.a * (1.0 - bcol.a)) / o.a : vec3(0.0);

    // what fills the rest: the picture over black (also the gaps of round tiles) or the color
    if (outside == 1 || outside == 2 || wraps) {
        vec4 back = outside == 2 ? outsideColor : vec4(0.0, 0.0, 0.0, 1.0);
        float A = o.a + back.a * (1.0 - o.a);
        o.rgb = A > 1e-4 ? (o.rgb * o.a + back.rgb * back.a * (1.0 - o.a)) / A : vec3(0.0);
        o.a = A;
    }
    gl_FragColor = vec4(clamp(o.rgb, 0.0, 1.0), clamp(o.a, 0.0, 1.0));
}
