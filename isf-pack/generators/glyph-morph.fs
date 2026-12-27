/*{
  "DESCRIPTION": "One big letter, digit or sign that morphs into the next: A to Z, 0 to 9, arrows, stars, hearts, peace, a lightning bolt and more, or the letters of a word. The morph melts, grows, slides, spins, explodes or cuts in a glitch, quick as a snap or slow; filled, outlined, in contour lines, extruded in 3D or in neon; on the beat it lands exactly on it.",
  "FOOTPRINT": "medium",
  "CREDIT": "videoping shader pack, written by Claude, guided by VJ mr.shintla of videopong.net - CC BY-NC-SA 4.0",
  "ISFVSN": "2",
  "CATEGORIES": ["generator", "typography", "geometric", "graphic"],
  "INPUTS": [
    { "NAME": "crazy", "LABEL": "Crazy", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "One knob from a calm sequence to chaos: faster morphs, a different style every time, jitter, color strobes, the look switching; it brings its own beat when Pulse speed is 0." },
    { "NAME": "glyphSet", "LABEL": "Signs", "TYPE": "long", "DEFAULT": 4, "VALUES": [0, 1, 2, 3, 4, 5, 6, 7, 8, 9], "LABELS": ["letters A-Z", "digits 0-9", "signs", "letters and digits", "everything", "word: LOVE", "word: TECHNO", "word: RAVE", "word: VIDEOPING", "word: PEACE"],
      "DESCRIPTION": "What it morphs through: letters, digits, signs (arrows, star, heart, bolt, peace, smiley, infinity …), letters and digits, everything, or the letters of a word." },
    { "NAME": "order", "LABEL": "Order", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1], "LABELS": ["in order", "random"],
      "DESCRIPTION": "One after the other, or at random (never the same one twice in a row)." },
    { "NAME": "hold", "LABEL": "Hold (s)", "TYPE": "float", "DEFAULT": 0.8, "MIN": 0.0, "MAX": 10.0,
      "DESCRIPTION": "How long each sign stands still before it morphs on (without a beat)." },
    { "NAME": "morphTime", "LABEL": "Morph time (s)", "TYPE": "float", "DEFAULT": 0.35, "MIN": 0.02, "MAX": 5.0,
      "DESCRIPTION": "How long a morph takes: 0.02 = a snap, 5 = slow melting." },
    { "NAME": "style", "LABEL": "Morph style", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4, 5, 6], "LABELS": ["melt", "grow", "slide", "spin", "explode", "glitch cut", "random"],
      "DESCRIPTION": "How one sign becomes the next: melting into each other, one shrinking while the next grows, sliding through, spinning around, exploding in pieces, cut in glitching bands, or a random one each time." },
    { "NAME": "look", "LABEL": "Look", "TYPE": "long", "DEFAULT": 0, "VALUES": [0, 1, 2, 3, 4], "LABELS": ["filled", "outline", "contours", "extruded", "neon"],
      "DESCRIPTION": "Filled, as an outline, wrapped in contour lines, extruded into 3D, or as a glowing neon tube." },
    { "NAME": "size", "LABEL": "Size", "TYPE": "float", "DEFAULT": 0.75, "MIN": 0.1, "MAX": 2.0,
      "DESCRIPTION": "Height of the sign as a share of the screen height: 2 = bigger than the screen." },
    { "NAME": "thickness", "LABEL": "Thickness", "TYPE": "float", "DEFAULT": 0.55, "MIN": 0.05, "MAX": 2.0,
      "DESCRIPTION": "Stroke weight: 0.05 = hairline, 0.55 = bold, 2 = so fat the shapes melt into blobs." },
    { "NAME": "lineWidth", "LABEL": "Line width", "TYPE": "float", "DEFAULT": 6.0, "MIN": 1.0, "MAX": 40.0,
      "DESCRIPTION": "For outline, contours and neon: the width of the lines in pixels at 1080p." },
    { "NAME": "palette", "LABEL": "Colors", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3, 4, 5], "LABELS": ["white", "bauhaus", "neon", "rainbow", "fire", "black on paper"],
      "DESCRIPTION": "White, bauhaus (a new red, yellow or blue for every sign), neon, rainbow, fire, black on paper." },
    { "NAME": "wobble", "LABEL": "Wobble", "TYPE": "float", "DEFAULT": 0.1, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "The sign sways and turns a little." },
    { "NAME": "pulseSpeed", "LABEL": "Pulse speed", "TYPE": "float", "DEFAULT": 0.0, "MIN": 0.0, "MAX": 30.0,
      "DESCRIPTION": "Beats per second (2 = 120 bpm): with a beat the morphs land on the beat. Animate it with the bpm; 0 = Hold and Morph time." },
    { "NAME": "beatsPerSign", "LABEL": "Beats per sign", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1, 2, 3], "LABELS": ["1", "2", "4", "8"],
      "DESCRIPTION": "With a beat: a new sign every 1, 2, 4 or 8 beats." },
    { "NAME": "pump", "LABEL": "Pump", "TYPE": "float", "DEFAULT": 0.4, "MIN": 0.0, "MAX": 2.0,
      "DESCRIPTION": "How much the sign jumps bigger on the beat." },
    { "NAME": "bgAlpha", "LABEL": "Background (0 = transparent)", "TYPE": "float", "DEFAULT": 1.0, "MIN": 0.0, "MAX": 1.0,
      "DESCRIPTION": "The background (black, or the paper): 1 = opaque, 0 = transparent, so only the sign stays over the layer below (mix type A)." }
  ],
  "DOC": [
    "The signs are drawn with a small geometric stroke font (straight strokes on a 4 x 6 grid, curves as octagonal bevels), so every sign is a distance to its strokes; a morph blends the distances of two signs, so it stays crisp at any size and even a heart can melt into an A.",
    "",
    "## Ideas",
    "",
    "- **Poster:** the defaults.",
    "- **On the beat:** Pulse speed on the bpm, Beats per sign 1, Morph time 0.1, Morph style glitch cut, Pump 1.",
    "- **Slow melting:** Hold 0, Morph time 3, Morph style melt, Look contours.",
    "- **Neon sign:** Look neon, Colors neon, Signs word: RAVE, Order in order.",
    "- **3D letters:** Look extruded, Signs letters A-Z, Morph style spin.",
    "- **Blobs:** Thickness 2, Morph style melt, Colors rainbow.",
    "- **Crazy:** turn the knob up (a MIDI knob).",
    "- Background 0 with mix type A: only the sign over the layer below.",
    "- Snap morphs on the beat and Crazy flash.",
    "",
    "## Speed",
    "",
    "Medium on a laptop GPU at most (the strokes of two signs, only near the sign); extruded draws the sign nine times and costs the most."
  ]
}*/

// glyphs: A B C D E F G H I J K L M N O P Q R S T U V W X Y Z 0 1 2 3 4 5 6 7 8 9 + - x = ? ! # > ^ % / bolt tri sq diamond star heart circle peace smile spiral arrows infinity
const int NGLYPH = 59;
const int NSEG = 356;
const int GSTART[59] = int[59](0, 3, 13, 20, 26, 30, 33, 42, 45, 48, 52, 55, 57, 61, 64, 72, 78, 87, 94, 105, 107, 112, 114, 118, 120, 123, 126, 135, 138, 144, 155, 158, 165, 174, 176, 191, 200, 202, 203, 205, 207, 214, 216, 220, 223, 226, 235, 236, 239, 242, 246, 250, 260, 276, 288, 303, 321, 335, 340);
const int GCOUNT[59] = int[59](3, 10, 7, 6, 4, 3, 9, 3, 3, 4, 3, 2, 4, 3, 8, 6, 9, 7, 11, 2, 5, 2, 4, 2, 3, 3, 9, 3, 6, 11, 3, 7, 9, 2, 15, 9, 2, 1, 2, 2, 7, 2, 4, 3, 3, 9, 1, 3, 3, 4, 4, 10, 16, 12, 15, 18, 14, 5, 16);
const vec4 SEG[356] = vec4[356](
    vec4(0, 0, 2, 6), vec4(2, 6, 4, 0), vec4(1, 2, 3, 2), vec4(0, 0, 0, 6),
    vec4(0, 6, 3, 6), vec4(3, 6, 4, 5), vec4(4, 5, 4, 4), vec4(4, 4, 3, 3),
    vec4(3, 3, 0, 3), vec4(3, 3, 4, 2), vec4(4, 2, 4, 1), vec4(4, 1, 3, 0),
    vec4(3, 0, 0, 0), vec4(4, 5, 3, 6), vec4(3, 6, 1, 6), vec4(1, 6, 0, 5),
    vec4(0, 5, 0, 1), vec4(0, 1, 1, 0), vec4(1, 0, 3, 0), vec4(3, 0, 4, 1),
    vec4(0, 0, 0, 6), vec4(0, 6, 2, 6), vec4(2, 6, 4, 4), vec4(4, 4, 4, 2),
    vec4(4, 2, 2, 0), vec4(2, 0, 0, 0), vec4(4, 6, 0, 6), vec4(0, 6, 0, 0),
    vec4(0, 0, 4, 0), vec4(0, 3, 3, 3), vec4(4, 6, 0, 6), vec4(0, 6, 0, 0),
    vec4(0, 3, 3, 3), vec4(4, 5, 3, 6), vec4(3, 6, 1, 6), vec4(1, 6, 0, 5),
    vec4(0, 5, 0, 1), vec4(0, 1, 1, 0), vec4(1, 0, 3, 0), vec4(3, 0, 4, 1),
    vec4(4, 1, 4, 3), vec4(4, 3, 2, 3), vec4(0, 0, 0, 6), vec4(4, 0, 4, 6),
    vec4(0, 3, 4, 3), vec4(2, 0, 2, 6), vec4(1, 6, 3, 6), vec4(1, 0, 3, 0),
    vec4(4, 6, 4, 1), vec4(4, 1, 3, 0), vec4(3, 0, 1, 0), vec4(1, 0, 0, 1),
    vec4(0, 0, 0, 6), vec4(4, 6, 0, 2), vec4(1.3, 3.3, 4, 0), vec4(0, 6, 0, 0),
    vec4(0, 0, 4, 0), vec4(0, 0, 0, 6), vec4(0, 6, 2, 3), vec4(2, 3, 4, 6),
    vec4(4, 6, 4, 0), vec4(0, 0, 0, 6), vec4(0, 6, 4, 0), vec4(4, 0, 4, 6),
    vec4(1, 0, 3, 0), vec4(3, 0, 4, 1), vec4(4, 1, 4, 5), vec4(4, 5, 3, 6),
    vec4(3, 6, 1, 6), vec4(1, 6, 0, 5), vec4(0, 5, 0, 1), vec4(0, 1, 1, 0),
    vec4(0, 0, 0, 6), vec4(0, 6, 3, 6), vec4(3, 6, 4, 5), vec4(4, 5, 4, 4),
    vec4(4, 4, 3, 3), vec4(3, 3, 0, 3), vec4(1, 0, 3, 0), vec4(3, 0, 4, 1),
    vec4(4, 1, 4, 5), vec4(4, 5, 3, 6), vec4(3, 6, 1, 6), vec4(1, 6, 0, 5),
    vec4(0, 5, 0, 1), vec4(0, 1, 1, 0), vec4(2.5, 1.5, 4, 0), vec4(0, 0, 0, 6),
    vec4(0, 6, 3, 6), vec4(3, 6, 4, 5), vec4(4, 5, 4, 4), vec4(4, 4, 3, 3),
    vec4(3, 3, 0, 3), vec4(2, 3, 4, 0), vec4(4, 5, 3, 6), vec4(3, 6, 1, 6),
    vec4(1, 6, 0, 5), vec4(0, 5, 0, 4), vec4(0, 4, 1, 3), vec4(1, 3, 3, 3),
    vec4(3, 3, 4, 2), vec4(4, 2, 4, 1), vec4(4, 1, 3, 0), vec4(3, 0, 1, 0),
    vec4(1, 0, 0, 1), vec4(0, 6, 4, 6), vec4(2, 6, 2, 0), vec4(0, 6, 0, 1),
    vec4(0, 1, 1, 0), vec4(1, 0, 3, 0), vec4(3, 0, 4, 1), vec4(4, 1, 4, 6),
    vec4(0, 6, 2, 0), vec4(2, 0, 4, 6), vec4(0, 6, 1, 0), vec4(1, 0, 2, 4),
    vec4(2, 4, 3, 0), vec4(3, 0, 4, 6), vec4(0, 0, 4, 6), vec4(0, 6, 4, 0),
    vec4(0, 6, 2, 3), vec4(4, 6, 2, 3), vec4(2, 3, 2, 0), vec4(0, 6, 4, 6),
    vec4(4, 6, 0, 0), vec4(0, 0, 4, 0), vec4(1, 0, 3, 0), vec4(3, 0, 4, 1),
    vec4(4, 1, 4, 5), vec4(4, 5, 3, 6), vec4(3, 6, 1, 6), vec4(1, 6, 0, 5),
    vec4(0, 5, 0, 1), vec4(0, 1, 1, 0), vec4(0.6, 1.2, 3.4, 4.8), vec4(1, 5, 2, 6),
    vec4(2, 6, 2, 0), vec4(1, 0, 3, 0), vec4(0, 5, 1, 6), vec4(1, 6, 3, 6),
    vec4(3, 6, 4, 5), vec4(4, 5, 4, 4), vec4(4, 4, 0, 0), vec4(0, 0, 4, 0),
    vec4(0, 5, 1, 6), vec4(1, 6, 3, 6), vec4(3, 6, 4, 5), vec4(4, 5, 4, 4),
    vec4(4, 4, 3, 3), vec4(3, 3, 1, 3), vec4(3, 3, 4, 2), vec4(4, 2, 4, 1),
    vec4(4, 1, 3, 0), vec4(3, 0, 1, 0), vec4(1, 0, 0, 1), vec4(3, 0, 3, 6),
    vec4(3, 6, 0, 2), vec4(0, 2, 4, 2), vec4(4, 6, 0, 6), vec4(0, 6, 0, 3),
    vec4(0, 3, 3, 3), vec4(3, 3, 4, 2), vec4(4, 2, 4, 1), vec4(4, 1, 3, 0),
    vec4(3, 0, 0, 0), vec4(3, 6, 1, 6), vec4(1, 6, 0, 5), vec4(0, 5, 0, 1),
    vec4(0, 1, 1, 0), vec4(1, 0, 3, 0), vec4(3, 0, 4, 1), vec4(4, 1, 4, 2),
    vec4(4, 2, 3, 3), vec4(3, 3, 0, 3), vec4(0, 6, 4, 6), vec4(4, 6, 1, 0),
    vec4(1, 3, 0, 4), vec4(0, 4, 0, 5), vec4(0, 5, 1, 6), vec4(1, 6, 3, 6),
    vec4(3, 6, 4, 5), vec4(4, 5, 4, 4), vec4(4, 4, 3, 3), vec4(3, 3, 1, 3),
    vec4(1, 3, 0, 2), vec4(0, 2, 0, 1), vec4(0, 1, 1, 0), vec4(1, 0, 3, 0),
    vec4(3, 0, 4, 1), vec4(4, 1, 4, 2), vec4(4, 2, 3, 3), vec4(1, 0, 3, 0),
    vec4(3, 0, 4, 1), vec4(4, 1, 4, 5), vec4(4, 5, 3, 6), vec4(3, 6, 1, 6),
    vec4(1, 6, 0, 5), vec4(0, 5, 0, 4), vec4(0, 4, 1, 3), vec4(1, 3, 4, 3),
    vec4(2, 1, 2, 5), vec4(0, 3, 4, 3), vec4(0, 3, 4, 3), vec4(0.5, 1.5, 3.5, 4.5),
    vec4(0.5, 4.5, 3.5, 1.5), vec4(0, 2, 4, 2), vec4(0, 4, 4, 4), vec4(0, 5, 1, 6),
    vec4(1, 6, 3, 6), vec4(3, 6, 4, 5), vec4(4, 5, 4, 4), vec4(4, 4, 2, 2.6),
    vec4(2, 2.6, 2, 1.7), vec4(2, 0.15, 2, 0.25), vec4(2, 6, 2, 1.8), vec4(2, 0.15, 2, 0.25),
    vec4(1, 0, 1.6, 6), vec4(2.4, 0, 3, 6), vec4(0, 2, 4, 2), vec4(0, 4, 4, 4),
    vec4(0, 3, 4, 3), vec4(4, 3, 2.4, 4.6), vec4(4, 3, 2.4, 1.4), vec4(2, 0, 2, 6),
    vec4(2, 6, 0.4, 4.4), vec4(2, 6, 3.6, 4.4), vec4(0, 6, 1.2, 6), vec4(1.2, 6, 1.2, 4.8),
    vec4(1.2, 4.8, 0, 4.8), vec4(0, 4.8, 0, 6), vec4(2.8, 1.2, 4, 1.2), vec4(4, 1.2, 4, 0),
    vec4(4, 0, 2.8, 0), vec4(2.8, 0, 2.8, 1.2), vec4(0, 0, 4, 6), vec4(0.5, 0, 3.5, 6),
    vec4(3, 6, 0.8, 2.8), vec4(0.8, 2.8, 2.6, 2.8), vec4(2.6, 2.8, 1, 0), vec4(0, 0.5, 4, 0.5),
    vec4(4, 0.5, 2, 5.8), vec4(2, 5.8, 0, 0.5), vec4(0, 1, 4, 1), vec4(4, 1, 4, 5),
    vec4(4, 5, 0, 5), vec4(0, 5, 0, 1), vec4(2, 0, 4, 3), vec4(4, 3, 2, 6),
    vec4(2, 6, 0, 3), vec4(0, 3, 2, 0), vec4(2, 5.7, 1.383, 3.949), vec4(1.383, 3.949, -0.473, 3.903),
    vec4(-0.473, 3.903, 1.001, 2.776), vec4(1.001, 2.776, 0.472, 0.997), vec4(0.472, 0.997, 2, 2.05), vec4(2, 2.05, 3.528, 0.997),
    vec4(3.528, 0.997, 2.999, 2.776), vec4(2.999, 2.776, 4.473, 3.903), vec4(4.473, 3.903, 2.617, 3.949), vec4(2.617, 3.949, 2, 5.7),
    vec4(2, 4.15, 2.112, 4.556), vec4(2.112, 4.556, 2.707, 5.141), vec4(2.707, 5.141, 3.577, 4.954), vec4(3.577, 4.954, 4, 4),
    vec4(4, 4, 3.577, 2.907), vec4(3.577, 2.907, 2.707, 1.959), vec4(2.707, 1.959, 2.112, 1.183), vec4(2.112, 1.183, 2, 0.85),
    vec4(2, 0.85, 1.888, 1.183), vec4(1.888, 1.183, 1.293, 1.959), vec4(1.293, 1.959, 0.423, 2.907), vec4(0.423, 2.907, 0, 4),
    vec4(0, 4, 0.423, 4.954), vec4(0.423, 4.954, 1.293, 5.141), vec4(1.293, 5.141, 1.888, 4.556), vec4(1.888, 4.556, 2, 4.15),
    vec4(4, 3, 3.732, 4), vec4(3.732, 4, 3, 4.732), vec4(3, 4.732, 2, 5), vec4(2, 5, 1, 4.732),
    vec4(1, 4.732, 0.268, 4), vec4(0.268, 4, 0, 3), vec4(0, 3, 0.268, 2), vec4(0.268, 2, 1, 1.268),
    vec4(1, 1.268, 2, 1), vec4(2, 1, 3, 1.268), vec4(3, 1.268, 3.732, 2), vec4(3.732, 2, 4, 3),
    vec4(4, 3, 3.732, 4), vec4(3.732, 4, 3, 4.732), vec4(3, 4.732, 2, 5), vec4(2, 5, 1, 4.732),
    vec4(1, 4.732, 0.268, 4), vec4(0.268, 4, 0, 3), vec4(0, 3, 0.268, 2), vec4(0.268, 2, 1, 1.268),
    vec4(1, 1.268, 2, 1), vec4(2, 1, 3, 1.268), vec4(3, 1.268, 3.732, 2), vec4(3.732, 2, 4, 3),
    vec4(2, 1, 2, 5), vec4(2, 3, 0.6, 1.6), vec4(2, 3, 3.4, 1.6), vec4(4, 3, 3.732, 4),
    vec4(3.732, 4, 3, 4.732), vec4(3, 4.732, 2, 5), vec4(2, 5, 1, 4.732), vec4(1, 4.732, 0.268, 4),
    vec4(0.268, 4, 0, 3), vec4(0, 3, 0.268, 2), vec4(0.268, 2, 1, 1.268), vec4(1, 1.268, 2, 1),
    vec4(2, 1, 3, 1.268), vec4(3, 1.268, 3.732, 2), vec4(3.732, 2, 4, 3), vec4(1.3, 3.7, 1.3, 4.1),
    vec4(2.7, 3.7, 2.7, 4.1), vec4(0.9, 2.6, 1.4, 1.95), vec4(1.4, 1.95, 2, 1.75), vec4(2, 1.75, 2.6, 1.95),
    vec4(2.6, 1.95, 3.1, 2.6), vec4(2.25, 3, 2.24, 3.302), vec4(2.24, 3.302, 1.882, 3.508), vec4(1.882, 3.508, 1.406, 3.281),
    vec4(1.406, 3.281, 1.289, 2.649), vec4(1.289, 2.649, 1.804, 2.092), vec4(1.804, 2.092, 2.675, 2.178), vec4(2.675, 2.178, 3.2, 3.02),
    vec4(3.2, 3.02, 2.813, 4.06), vec4(2.813, 4.06, 1.642, 4.427), vec4(1.642, 4.427, 0.536, 3.662), vec4(0.536, 3.662, 0.45, 2.203),
    vec4(0.45, 2.203, 1.635, 1.157), vec4(1.635, 1.157, 3.304, 1.465), vec4(3.304, 1.465, 4.149, 3.072), vec4(0, 3, 4, 3),
    vec4(0, 3, 1.3, 4.3), vec4(0, 3, 1.3, 1.7), vec4(4, 3, 2.7, 4.3), vec4(4, 3, 2.7, 1.7),
    vec4(3.9, 3, 3.531, 3.586), vec4(3.531, 3.586, 2.896, 3.633), vec4(2.896, 3.633, 2.392, 3.362), vec4(2.392, 3.362, 2, 3),
    vec4(2, 3, 1.608, 2.638), vec4(1.608, 2.638, 1.104, 2.367), vec4(1.104, 2.367, 0.469, 2.414), vec4(0.469, 2.414, 0.1, 3),
    vec4(0.1, 3, 0.469, 3.586), vec4(0.469, 3.586, 1.104, 3.633), vec4(1.104, 3.633, 1.608, 3.362), vec4(1.608, 3.362, 2, 3),
    vec4(2, 3, 2.392, 2.638), vec4(2.392, 2.638, 2.896, 2.367), vec4(2.896, 2.367, 3.531, 2.414), vec4(3.531, 2.414, 3.9, 3)
);

const int WORDS[33] = int[33](11, 14, 21, 4,  19, 4, 2, 7, 13, 14,  17, 0, 21, 4,  21, 8, 3, 4, 14, 15, 8, 13, 6,  15, 4, 0, 2, 4,  0, 0, 0, 0, 0);
const int WSTART[5] = int[5](0, 4, 10, 14, 23);
const int WLEN[5] = int[5](4, 6, 4, 9, 5);
const float PI = 3.14159265;

float hash11(float p) { p = fract(p * 0.1031); p *= p + 33.33; p *= p + p; return fract(p); }
float hash21(vec2 p) {
    vec3 p3 = fract(vec3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return fract((p3.x + p3.y) * p3.z);
}
mat2 rot(float a) { float c = cos(a), s = sin(a); return mat2(c, -s, s, c); }
vec3 hue(float h) { return clamp(abs(fract(h + vec3(0.0, 0.667, 0.333)) * 6.0 - 3.0) - 1.0, 0.0, 1.0); }
float sdBox(vec2 p, vec2 b) { vec2 d = abs(p) - b; return length(max(d, 0.0)) + min(max(d.x, d.y), 0.0); }
float segDist(vec2 p, vec2 a, vec2 b) {
    vec2 pa = p - a, ba = b - a;
    float h = clamp(dot(pa, ba) / max(dot(ba, ba), 1e-8), 0.0, 1.0);
    return length(pa - ba * h);
}

// the glyph of step n of the sequence
int glyphOf(float n) {
    if (glyphSet >= 5) {
        int w = glyphSet - 5;
        int len = WLEN[w];
        int i = int(mod(n, float(len)));
        if (order == 1) i = int(hash11(n * 0.37 + 1.0) * float(len));
        return WORDS[WSTART[w] + i];
    }
    int a = glyphSet == 1 ? 26 : (glyphSet == 2 ? 36 : 0);
    int cnt = glyphSet == 0 ? 26 : glyphSet == 1 ? 10 : glyphSet == 2 ? NGLYPH - 36 : glyphSet == 3 ? 36 : NGLYPH;
    if (order == 0) return a + int(mod(n, float(cnt)));
    // random, but never the same twice in a row
    int g = int(hash11(n * 0.731 + 0.3) * float(cnt));
    int gp = int(hash11((n - 1.0) * 0.731 + 0.3) * float(cnt));
    if (g == gp) g = (g + 1 + int(hash11(n + 5.0) * float(cnt - 1))) % cnt;
    return a + g;
}

// effective values, set in main
int gA, gB, gStyle;
bool gCull;
float gF, gR, gSeed;

// the morph of the two glyphs at q (glyph grid units, the glyph box is 0..4 x 0..6): signed distance
float morphSD(vec2 q) {
    float f = gF;
    vec2 qA = q, qB = q;
    float scA = 1.0, scB = 1.0;
    if (gStyle == 2) {                       // slide through, left to right
        qA.x += f * 7.0; qB.x -= (1.0 - f) * 7.0;
    } else if (gStyle == 3) {                // spin around the vertical axis
        float c = cos(f * PI);
        scA = max(c, 0.02); scB = max(-c, 0.02);
        qA.x = (q.x - 2.0) / scA + 2.0; qB.x = (q.x - 2.0) / scB + 2.0;
    } else if (gStyle == 4) {                // explode in pieces
        vec2 cell = floor(q * 1.3);
        vec2 dir = (vec2(hash21(cell + gSeed), hash21(cell + gSeed + 3.1)) - 0.5) * 9.0;
        qA += dir * f * f; qB += dir * (1.0 - f) * (1.0 - f);
    }
    // far from both glyph boxes: the box distance is close enough (and saves all the strokes);
    // not for contours and neon, where it would show as a seam
    float bA = sdBox(qA - vec2(2.0, 3.0), vec2(2.1, 3.1)) * min(scA, 1.0);
    float bB = sdBox(qB - vec2(2.0, 3.0), vec2(2.1, 3.1)) * min(scB, 1.0);
    if (gCull && min(bA, bB) > gR + 1.5) {
        if (gStyle == 1) return min(bA - gR * (1.0 - f), bB - gR * f);
        if (gStyle == 2) return min(bA, bB) - gR;
        if (gStyle == 3) return (f < 0.5 ? bA : bB) - gR;
        return mix(bA, bB, f) - gR;
    }
    int nA = GCOUNT[gA], nB = GCOUNT[gB];
    int sA = GSTART[gA], sB = GSTART[gB];
    float dA = 1e3, dB = 1e3;
    // one flat loop over the strokes of both glyphs
    for (int i = 0; i < 36; i++) {
        if (i >= nA + nB) break;
        bool first = i < nA;
        vec4 s = SEG[first ? sA + i : sB + i - nA];
        if (first) dA = min(dA, segDist(qA, s.xy, s.zw));
        else dB = min(dB, segDist(qB, s.xy, s.zw));
    }
    dA = dA * min(scA, 1.0) - gR; dB = dB * min(scB, 1.0) - gR;
    if (gStyle == 1) return min(dA + gR * f * 1.05, dB + gR * (1.0 - f) * 1.05);      // A thins out, B grows
    if (gStyle == 2 || gStyle == 3) return f < 0.5 && gStyle == 3 ? dA : (gStyle == 3 ? dB : min(dA, dB));
    if (gStyle == 5) {                       // glitch cut: bands switch over at random moments
        float band = floor(q.y * 2.2 + gSeed);
        return hash21(vec2(band, gSeed)) < f ? dB : dA;
    }
    return mix(dA, dB, f);                   // melt (and explode)
}

void main() {
    vec2 R = RENDERSIZE;
    float px = 1.0 / R.y;
    float cz = crazy;
    float pulse = pulseSpeed > 0.0 ? pulseSpeed : 2.2 * cz;
    float bt = TIME * pulse;
    float env = pulse > 0.0 ? pow(1.0 - fract(bt), 3.0) : 0.0;

    // the sequence: step n morphs into step n + 1 at the end of its period
    float per, local, n, mt;
    if (pulse > 0.0) {
        float bpsN = beatsPerSign == 0 ? 1.0 : beatsPerSign == 1 ? 2.0 : beatsPerSign == 2 ? 4.0 : 8.0;
        if (cz > 0.5) bpsN = 1.0;
        per = bpsN / pulse;
        float tt = TIME / per;
        n = floor(tt); local = fract(tt) * per;
    } else {
        mt = morphTime;
        per = hold + mt;
        float tt = TIME / max(per, 0.02);
        n = floor(tt); local = fract(tt) * per;
    }
    mt = min(morphTime * (1.0 - 0.8 * cz), per);
    float f = clamp((local - (per - mt)) / max(mt, 1e-4), 0.0, 1.0);
    // the morph ends exactly at the end of the period (on the beat)
    gF = f * f * (3.0 - 2.0 * f);
    gA = glyphOf(n);
    gB = glyphOf(n + 1.0);
    gSeed = hash11(n * 1.7 + 0.5) * 100.0;
    gStyle = style == 6 || cz > 0.6 ? int(hash11(n * 3.3 + 2.0) * 6.0) : style;
    int lk = cz > 0.8 ? int(hash11(n * 4.4 + 1.0) * 5.0) : look;
    gCull = lk == 0 || lk == 1 || lk == 3;       // contours and neon need the true distance far out

    // the glyph grid: the sign is 6 units high, size * screen height
    float sc = 6.0 / (size * (1.0 + pump * env * 0.15));
    vec2 p = (gl_FragCoord.xy - 0.5 * R) * px;
    p = rot(sin(TIME * 0.7) * 0.12 * wobble) * p + vec2(sin(TIME * 0.5), cos(TIME * 0.37)) * 0.02 * wobble;
    if (cz > 0.3) p += (vec2(hash21(vec2(floor(TIME * 20.0), 1.0)), hash21(vec2(floor(TIME * 20.0), 2.0))) - 0.5) * 0.03 * (cz - 0.3) * (0.3 + env);
    vec2 q = p * sc + vec2(2.0, 3.0);
    gR = thickness * 0.5;
    float pxG = px * sc;                         // one pixel in grid units

    // colors of the two signs
    vec3 cA, cB;
    for (int i = 0; i < 2; i++) {
        float h = hash11((n + float(i)) * 0.91 + 0.2);
        vec3 c = palette == 0 ? vec3(0.95) : palette == 1 ? (h < 0.33 ? vec3(0.9, 0.15, 0.12) : h < 0.66 ? vec3(0.98, 0.76, 0.1) : vec3(0.12, 0.32, 0.85))
               : palette == 2 ? (h < 0.33 ? vec3(1.0, 0.1, 0.7) : h < 0.66 ? vec3(0.1, 0.95, 1.0) : vec3(0.7, 1.0, 0.1))
               : palette == 3 ? hue(h) : palette == 4 ? mix(vec3(1.0, 0.2, 0.05), vec3(1.0, 0.85, 0.2), h) : vec3(0.06);
        if (cz > 0.5) c = hue(h + TIME * 0.3);
        if (i == 0) cA = c; else cB = c;
    }
    vec3 fg = mix(cA, cB, gF);
    vec3 bg = palette == 5 ? vec3(0.95, 0.94, 0.9) : vec3(0.0);
    vec3 col = bg;
    float alpha = bgAlpha;
    float lw = lineWidth * R.y / 1080.0 * pxG;  // line width in grid units

    // extruded: the sign stacked nine times along a diagonal; everything else: once
    int layers = lk == 3 ? 9 : 1;
    vec2 edir = normalize(vec2(1.0, -0.8)) * 0.11;
    for (int L = layers - 1; L >= 0; L--) {
        float d = morphSD(q + edir * float(L));
        float cov;
        vec3 c = fg;
        if (lk == 0 || lk == 3) {
            cov = 1.0 - smoothstep(-pxG, pxG, d);
            if (lk == 3 && L > 0) c = fg * (0.25 + 0.35 * (1.0 - float(L) / 9.0));        // the sides, darker further back
            else if (lk == 3) c = fg * (1.0 + 0.25 * clamp(-d / max(gR, 0.05), 0.0, 1.0));   // the face, a little bevel
        } else if (lk == 1) {
            cov = 1.0 - smoothstep(lw * 0.5 - pxG, lw * 0.5 + pxG, abs(d));
        } else if (lk == 2) {
            float spacing = max(lw * 2.6, 0.12);
            float band = abs(fract(d / spacing + 0.5) - 0.5) * spacing;
            cov = (1.0 - smoothstep(lw * 0.5 - pxG, lw * 0.5 + pxG, band)) * exp(-max(d, 0.0) * 0.35);
            if (d < 0.0) cov = max(cov, 0.0);
        } else {
            float core = 1.0 - smoothstep(lw * 0.3 - pxG, lw * 0.3 + pxG, abs(d));
            float halo = exp(-abs(d) / (lw * 2.0 + 0.3)) * 0.8;
            cov = clamp(core + halo, 0.0, 1.0);
            c = mix(fg, vec3(1.0), core * 0.7) * (core + halo * 0.9) / max(cov, 1e-3);
        }
        col = mix(col, c, cov);
        alpha = max(alpha, cov);
    }
    // the beat brightens a little
    col *= 1.0 + 0.3 * pump * env * step(float(palette), 4.5);
    gl_FragColor = vec4(clamp(col, 0.0, 1.0), clamp(alpha, 0.0, 1.0));
}
