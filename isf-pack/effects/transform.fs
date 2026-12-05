/*{
  "DESCRIPTION": "Zoom, turn, stretch and move the picture, with a continuous spin and drift; outside the picture it stretches the border, tiles, mirrors or turns transparent.",
  "FOOTPRINT": "light",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["effect", "geometry"],
  "INPUTS": [
    { "NAME": "inputImage", "TYPE": "image" },
    { "NAME": "zoom", "LABEL": "Zoom", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.02, "MAX": 30.0,
      "DESCRIPTION": "1 = unchanged, 0.02 = tiny (with repeat: a wall of tiles), 30 = a close-up." },
    { "NAME": "stretch", "LABEL": "Stretch (wide .. tall)", "TYPE": "float", "DEFAULT": 0.0, "MIN": -1.0, "MAX": 1.0,
      "DESCRIPTION": "Squeezes the picture wide (negative) or tall (positive)." },
    { "NAME": "angle", "LABEL": "Angle", "TYPE": "float", "DEFAULT": 0.0, "MIN": -0.5, "MAX": 0.5,
      "DESCRIPTION": "Turns the picture (0.25 = a quarter turn)." },
    { "NAME": "spin", "LABEL": "Spin (turns/s)", "TYPE": "float", "DEFAULT": 0.0, "MIN": -4.0, "MAX": 4.0,
      "DESCRIPTION": "Keeps it turning, in turns per second." },
    { "NAME": "position", "LABEL": "Position", "TYPE": "point2D", "DEFAULT": [0.0, 0.0], "MIN": [-1.0, -1.0], "MAX": [1.0, 1.0],
      "DESCRIPTION": "Moves the picture." },
    { "NAME": "drift", "LABEL": "Drift (screens/s)", "TYPE": "point2D", "DEFAULT": [0.0, 0.0], "MIN": [-2.0, -2.0], "MAX": [2.0, 2.0],
      "DESCRIPTION": "Keeps it moving, in screens per second (endless with repeat or mirror)." },
    { "NAME": "edge", "LABEL": "Outside the picture", "TYPE": "long", "DEFAULT": 3, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["stretch", "repeat", "mirror", "black", "transparent"],
      "DESCRIPTION": "What shows where the picture runs out: stretch (the border pixels), repeat (tiles), mirror (mirrored tiles, no seams), black, transparent." }
  ],
  "DOC": [
    "## Tips",
    "",
    "- Zoom 0.25 + repeat + spin = a turning tile wall."
  ]
}*/

// outside the picture: 0 clamp (stretch the border), 1 repeat, 2 mirror, 3 black, 4 transparent
vec4 sampleEdge(vec2 uv, int mode) {
    bool out_ = uv.x < 0.0 || uv.y < 0.0 || uv.x > 1.0 || uv.y > 1.0;
    if (mode == 1) uv = fract(uv);
    else if (mode == 2) uv = 1.0 - abs(1.0 - mod(uv, 2.0));
    else if (mode == 3 && out_) return vec4(0.0, 0.0, 0.0, 1.0);
    else if (mode == 4 && out_) return vec4(0.0);
    return texture(inputImage, clamp(uv, 0.0, 1.0));
}

void main() {
    vec2 asp = vec2(RENDERSIZE.x / RENDERSIZE.y, 1.0);
    vec2 p = (isf_FragNormCoord - 0.5 - position * 0.5) * asp;
    float a = -(angle + TIME * spin) * 6.2831853;
    p = mat2(cos(a), sin(a), -sin(a), cos(a)) * p;
    p /= zoom * vec2(exp2(-stretch * 2.0), exp2(stretch * 2.0));
    vec2 uv = p / asp + 0.5 - drift * TIME;
    gl_FragColor = sampleEdge(uv, edge);
}
