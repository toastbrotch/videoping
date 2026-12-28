//! Self-test script (VIDEOPING_SELFTEST_SCRIPT=<file.json>): a scripted mouse for the manual's movies
//! and pictures. It moves a drawn pointer, clicks, drags and types; it finds widgets by their label
//! (egui's AccessKit tree, read through a plugin), records the window into an mp4 (ffmpeg) and takes
//! still pictures. Only in a self-test, never with the user's data.
//!
//! ```json
//! {"steps": [
//!   {"wait": 1.0},
//!   {"record": "play.mp4", "fps": 25, "crop": [0, 0, 1500, 909], "width": 1500},
//!   {"move": {"label": "bake"}, "secs": 0.7},
//!   {"click": {"label": "L2", "within": [530, 0, 1020, 400]}},
//!   {"drag": {"label": "clockwork"}, "to": {"label": "slot 6"}, "secs": 1.2},
//!   {"text": "arrow"},
//!   {"shot": "detail"}, {"shot": "doc", "crop": {"label": "pixelate", "pad": 4}},
//!   {"dump": "nodes.txt"},
//!   {"pause": true}, {"wait_for": {"contains": "baked into"}, "timeout": 60}, {"resume": true},
//!   {"key": "Enter"}, {"key": "A", "ctrl": true},
//!   {"stop": true},
//!   {"quit": true}
//! ]}
//! ```
//! A target is `{"label": text}` (exact; `"contains": text` instead matches a part), optional `"role"`
//! (AccessKit role name, e.g. "Button"), `"within": [x0, y0, x1, y1]` (points), `"nth": n` (in reading
//! order, default 0; with `"near": target` the closest to that one first), `"at": [fx, fy]` (point in its rect, default the center), `"dx"`, `"dy"` (points);
//! or `{"xy": [x, y]}` in points. A shot writes `<name>_<w>x<h>.rgba`, with a crop also `<name>.json`
//! (`{"crop": [x0, y0, x1, y1]}` in pixels).

use egui::{pos2, vec2, Color32, Pos2, Rect};
use serde_json::Value;
use std::io::Write;
use std::path::{Path, PathBuf};
use std::sync::{mpsc, Arc, Mutex};
use std::time::Instant;

#[derive(Clone, Debug)]
pub struct Node {
    pub role: String,
    pub label: String,
    pub rect: Rect,
}

/// The labelled widgets of the last frame (points).
pub type Nodes = Arc<Mutex<Vec<Node>>>;

struct TargetsPlugin(Nodes);

impl egui::Plugin for TargetsPlugin {
    fn debug_name(&self) -> &'static str {
        "script targets"
    }
    fn output_hook(&mut self, _ctx: &egui::Context, output: &mut egui::FullOutput) {
        let Some(u) = output.platform_output.accesskit_update.as_ref() else { return };
        let mut v = Vec::with_capacity(u.nodes.len());
        for (_, n) in &u.nodes {
            let Some(b) = n.bounds() else { continue };
            let label = n.label().or_else(|| n.value()).unwrap_or_default().to_string();
            if label.is_empty() {
                continue;
            }
            v.push(Node { role: format!("{:?}", n.role()), label, rect: Rect::from_min_max(pos2(b.x0 as f32, b.y0 as f32), pos2(b.x1 as f32, b.y1 as f32)) });
        }
        // reading order: top to bottom, left to right
        v.sort_by(|a, b| (a.rect.min.y, a.rect.min.x).partial_cmp(&(b.rect.min.y, b.rect.min.x)).unwrap_or(std::cmp::Ordering::Equal));
        *self.0.lock().unwrap() = v;
    }
}

enum Act {
    /// pointer from -> to over secs (a drag holds the button)
    Move { from: Pos2, to: Pos2, secs: f32, t0: f32, drag: bool },
    Wait { until: f32 },
}

struct Rec {
    tx: Option<mpsc::SyncSender<(Arc<egui::ColorImage>, u32)>>,
    /// frames not queued (the encoder was behind): the next one is written that many times more
    skipped: Arc<std::sync::atomic::AtomicU32>,
    thread: Option<std::thread::JoinHandle<()>>,
    fps: f32,
    t0: f32,
    frames: u64,
    crop: Rect,
    /// paused since (nothing is recorded; the movie goes on where it stopped)
    paused: Option<f32>,
    /// the last frame, and the gaps of more than 0.3 s (the ui stood still: a stall in the movie)
    last: f32,
    stalls: u32,
}

pub struct Script {
    steps: Vec<Value>,
    next: usize,
    act: Option<Act>,
    start: Instant,
    pointer: Pos2,
    down: bool,
    /// click rings: (where, when)
    rings: Vec<(Pos2, f32)>,
    nodes: Nodes,
    dir: PathBuf,
    rec: Option<Rec>,
    /// waiting for a target since
    seek: Option<f32>,
    pub done: bool,
    quit_sent: bool,
    pub failed: Option<String>,
}

impl Script {
    /// From VIDEOPING_SELFTEST_SCRIPT (in a self-test only); registers the plugin and AccessKit.
    pub fn from_env(ctx: &egui::Context, dir: &Path) -> Option<Script> {
        let file = std::env::var("VIDEOPING_SELFTEST_SCRIPT").ok()?;
        let text = std::fs::read_to_string(&file).map_err(|e| eprintln!("selftest script {file}: {e}")).ok()?;
        let v: Value = serde_json::from_str(&text).map_err(|e| eprintln!("selftest script {file}: {e}")).ok()?;
        let steps = v["steps"].as_array().cloned().unwrap_or_default();
        let nodes: Nodes = Arc::default();
        ctx.add_plugin(TargetsPlugin(nodes.clone()));
        ctx.enable_accesskit();
        Some(Script {
            steps,
            next: 0,
            act: None,
            start: Instant::now(),
            pointer: pos2(600.0, 400.0),
            down: false,
            rings: vec![],
            nodes,
            dir: dir.to_path_buf(),
            rec: None,
            seek: None,
            done: false,
            quit_sent: false,
            failed: None,
        })
    }

    fn now(&self) -> f32 {
        self.start.elapsed().as_secs_f32()
    }

    fn find(&self, t: &Value) -> Option<Pos2> {
        if let Some(xy) = t["xy"].as_array() {
            return Some(pos2(xy.first()?.as_f64()? as f32, xy.get(1)?.as_f64()? as f32));
        }
        let r = self.find_rect(t)?;
        let at = t["at"].as_array();
        let fx = at.and_then(|a| a.first()).and_then(|v| v.as_f64()).unwrap_or(0.5) as f32;
        let fy = at.and_then(|a| a.get(1)).and_then(|v| v.as_f64()).unwrap_or(0.5) as f32;
        let p = r.min + vec2(r.width() * fx, r.height() * fy);
        Some(p + vec2(t["dx"].as_f64().unwrap_or(0.0) as f32, t["dy"].as_f64().unwrap_or(0.0) as f32))
    }

    /// The rect of a target's widget (points).
    fn find_rect(&self, t: &Value) -> Option<Rect> {
        let near = match t.get("near").filter(|v| v.is_object()) {
            Some(n) => Some(self.find(n)?),
            None => None,
        };
        let nodes = self.nodes.lock().unwrap();
        let within = t["within"].as_array().and_then(|a| {
            let f = |i: usize| a.get(i).and_then(|v| v.as_f64()).map(|v| v as f32);
            Some(Rect::from_min_max(pos2(f(0)?, f(1)?), pos2(f(2)?, f(3)?)))
        });
        let mut hits: Vec<&Node> = nodes.iter().filter(|n| {
            let label_ok = match (t["label"].as_str(), t["contains"].as_str()) {
                (Some(l), _) => n.label == l,
                (None, Some(c)) => n.label.contains(c),
                _ => false,
            };
            label_ok && t["role"].as_str().is_none_or(|r| n.role == r) && within.is_none_or(|w| w.contains(n.rect.center()))
        }).collect();
        // "near": the closest first
        if let Some(p) = near {
            // the same row first: up and down count four times
            let d = |n: &Node| (n.rect.center().x - p.x).abs() + 4.0 * (n.rect.center().y - p.y).abs();
            hits.sort_by(|a, b| d(a).total_cmp(&d(b)));
        }
        hits.get(t["nth"].as_u64().unwrap_or(0) as usize).map(|n| n.rect)
    }

    fn button(&mut self, raw: &mut egui::RawInput, pressed: bool) {
        self.down = pressed;
        raw.events.push(egui::Event::PointerButton { pos: self.pointer, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() });
        if pressed {
            let t = self.now();
            self.rings.push((self.pointer, t));
        }
    }

    /// Before each frame: the pointer's events for this frame.
    pub fn input(&mut self, raw: &mut egui::RawInput) {
        if self.done {
            return;
        }
        let now = self.now();
        match self.act.take() {
            Some(Act::Wait { until }) => {
                if now < until {
                    self.act = Some(Act::Wait { until });
                }
                return;
            }
            Some(Act::Move { from, to, secs, t0, drag }) => {
                let k = ((now - t0) / secs.max(0.01)).clamp(0.0, 1.0);
                // ease in and out, a slight arc like a hand
                let e = k * k * (3.0 - 2.0 * k);
                let d = to - from;
                let arc = vec2(-d.y, d.x) * 0.08 * (std::f32::consts::PI * e).sin();
                self.pointer = from + d * e + arc;
                raw.events.push(egui::Event::PointerMoved(self.pointer));
                if k < 1.0 {
                    self.act = Some(Act::Move { from, to, secs, t0, drag });
                } else if drag {
                    // let the drop target see the hover a moment before the release
                    self.act = Some(Act::Wait { until: now + 0.15 });
                    self.steps.insert(self.next, serde_json::json!({"release": true}));
                }
                return;
            }
            None => {}
        }
        let Some(step) = self.steps.get(self.next).cloned() else {
            self.done = true;
            return;
        };
        // a step with a target waits up to 10 s for it to appear
        let target = ["move", "click", "drag", "wait_for"].iter().find_map(|k| step.get(*k).filter(|v| v.is_object()).cloned());
        let mut to = None;
        if let Some(t) = &target {
            match self.find(t).zip(step.get("to").map_or(Some(None), |t2| self.find(t2).map(Some))) {
                Some((p, p2)) => {
                    self.seek = None;
                    to = Some((p, p2));
                }
                None => {
                    let since = *self.seek.get_or_insert(now);
                    if now - since > step["timeout"].as_f64().unwrap_or(10.0) as f32 {
                        // what there is instead (for fixing the script)
                        let s: String = self.nodes.lock().unwrap().iter().map(|n| format!("{} {:?} {:?}\n", n.role, n.rect, n.label)).collect();
                        let _ = std::fs::write(self.dir.join("script-fail-nodes.txt"), s);
                        self.failed = Some(format!("step {}: no target {step} (the widgets: script-fail-nodes.txt)", self.next));
                        self.done = true;
                    }
                    return;
                }
            }
        }
        // what each step did, for fixing scripts: script.log in the self-test folder
        if let Ok(mut f) = std::fs::OpenOptions::new().create(true).append(true).open(self.dir.join("script.log")) {
            let _ = writeln!(f, "{now:7.2} {step} -> {to:?}");
        }
        self.next += 1;
        let secs = step["secs"].as_f64().map(|v| v as f32);
        if let Some(w) = step["wait"].as_f64() {
            self.act = Some(Act::Wait { until: now + w as f32 });
        } else if step.get("move").is_some() {
            let (p, _) = to.unwrap();
            self.act = Some(Act::Move { from: self.pointer, to: p, secs: secs.unwrap_or(0.6), t0: now, drag: false });
        } else if step.get("click").is_some() {
            let (p, _) = to.unwrap();
            // move there, then press and release (as two inserted steps)
            self.act = Some(Act::Move { from: self.pointer, to: p, secs: secs.unwrap_or(0.6), t0: now, drag: false });
            let n = step["double"].as_bool().unwrap_or(false) as usize + 1;
            for i in 0..n {
                self.steps.insert(self.next + i * 4, serde_json::json!({"press": true}));
                self.steps.insert(self.next + i * 4 + 1, serde_json::json!({"wait": 0.08}));
                self.steps.insert(self.next + i * 4 + 2, serde_json::json!({"release": true}));
                self.steps.insert(self.next + i * 4 + 3, serde_json::json!({"wait": if i + 1 < n { 0.08 } else { 0.25 }}));
            }
        } else if step.get("drag").is_some() {
            let (p, p2) = to.unwrap();
            let Some(p2) = p2 else {
                self.failed = Some(format!("step {}: a drag needs \"to\"", self.next - 1));
                self.done = true;
                return;
            };
            // to the source, press, a short hold, then the drag
            self.act = Some(Act::Move { from: self.pointer, to: p, secs: 0.6, t0: now, drag: false });
            self.steps.insert(self.next, serde_json::json!({"press": true}));
            self.steps.insert(self.next + 1, serde_json::json!({"wait": 0.2}));
            self.steps.insert(self.next + 2, serde_json::json!({"dragto": [p2.x, p2.y], "secs": secs.unwrap_or(1.0)}));
        } else if let Some(a) = step["dragto"].as_array() {
            let p2 = pos2(a[0].as_f64().unwrap_or(0.0) as f32, a[1].as_f64().unwrap_or(0.0) as f32);
            self.act = Some(Act::Move { from: self.pointer, to: p2, secs: secs.unwrap_or(1.0), t0: now, drag: true });
        } else if step.get("wait_for").is_some() {
            // it is there: go on
        } else if step.get("pause").is_some() {
            if let Some(r) = self.rec.as_mut() {
                r.paused.get_or_insert(now);
            }
        } else if step.get("resume").is_some() {
            if let Some(r) = self.rec.as_mut() {
                if let Some(p) = r.paused.take() {
                    r.t0 += now - p;
                    r.last = now;
                }
            }
        } else if step.get("press").is_some() {
            self.button(raw, true);
        } else if step.get("release").is_some() {
            self.button(raw, false);
        } else if let Some(t) = step["text"].as_str() {
            raw.events.push(egui::Event::Text(t.to_string()));
        } else if let Some(k) = step["key"].as_str() {
            if let Some(key) = egui::Key::from_name(k) {
                let modifiers = if step["ctrl"].as_bool().unwrap_or(false) { egui::Modifiers::COMMAND } else { Default::default() };
                for pressed in [true, false] {
                    raw.events.push(egui::Event::Key { key, physical_key: None, pressed, repeat: false, modifiers });
                }
            }
        } else if step.get("record").is_some() || step.get("shot").is_some() || step.get("stop").is_some() || step.get("quit").is_some() {
            // done in frame() (needs the context): put it back for there
            self.next -= 1;
            self.act = None;
        } else {
            eprintln!("selftest script: unknown step {step}");
        }
    }

    /// After the ui: the drawn pointer, the recording, stills; true = quit now.
    pub fn frame(&mut self, ctx: &egui::Context) -> bool {
        let now = self.now();
        // record / shot / stop / quit
        if self.act.is_none() && !self.done {
            if let Some(step) = self.steps.get(self.next).cloned() {
                if let Some(file) = step["record"].as_str() {
                    if self.rec.is_some() {
                        return false;
                    }
                    self.next += 1;
                    self.start_rec(ctx, &self.dir.join(file), &step, now);
                } else if let Some(name) = step["shot"].as_str() {
                    self.next += 1;
                    let (dir, name) = (self.dir.clone(), name.to_string());
                    let crop = match step.get("crop") {
                        Some(Value::Array(a)) => {
                            let f = |i: usize| a.get(i).and_then(|v| v.as_f64()).unwrap_or(0.0) as f32;
                            Some(Rect::from_min_max(pos2(f(0), f(1)), pos2(f(2), f(3))))
                        }
                        Some(t @ Value::Object(_)) => self.find_rect(t).map(|r| r.expand(t["pad"].as_f64().unwrap_or(0.0) as f32)),
                        _ => None,
                    };
                    if let Some(c) = crop {
                        let ppp = ctx.pixels_per_point();
                        let px = [c.min.x * ppp, c.min.y * ppp, c.max.x * ppp, c.max.y * ppp].map(|v| v.round() as i64);
                        let _ = std::fs::write(self.dir.join(format!("{name}.json")), serde_json::json!({"crop": px}).to_string());
                    }
                    ctx.request_screenshot(move |img| {
                        let bytes: Vec<u8> = img.pixels.iter().flat_map(|c| c.to_array()).collect();
                        let _ = std::fs::write(dir.join(format!("{name}_{}x{}.rgba", img.size[0], img.size[1])), bytes);
                    });
                } else if let Some(name) = step["dump"].as_str() {
                    // every labelled widget (for writing scripts): role, label, rect
                    self.next += 1;
                    let s: String = self.nodes.lock().unwrap().iter().map(|n| format!("{:>9} {:>6.0} {:>6.0} {:>6.0} {:>6.0}  {:?}\n", n.role, n.rect.min.x, n.rect.min.y, n.rect.max.x, n.rect.max.y, n.label)).collect();
                    let _ = std::fs::write(self.dir.join(name), s);
                } else if step.get("stop").is_some() {
                    self.next += 1;
                    self.stop_rec();
                } else if step.get("quit").is_some() {
                    self.next += 1;
                    self.done = true;
                }
            }
        }
        // the pointer: an arrow, white with a dark edge; a plum ring on a press
        let p = ctx.layer_painter(egui::LayerId::new(egui::Order::Debug, egui::Id::unique("script pointer")));
        self.rings.retain(|(_, t)| now - t < 0.45);
        for (at, t) in &self.rings {
            let k = (now - t) / 0.45;
            p.circle_stroke(*at, 6.0 + 16.0 * k, egui::Stroke::new(3.0 * (1.0 - k) + 0.5, crate::widgets::ACCENT.gamma_multiply(1.0 - k)));
        }
        let a = self.pointer;
        let s = if self.down { 0.9 } else { 1.0 };
        let pts: Vec<Pos2> = [(0.0, 0.0), (0.0, 17.0), (4.2, 13.2), (7.2, 19.6), (10.0, 18.4), (7.1, 12.2), (12.4, 12.2)].iter().map(|(x, y)| a + vec2(*x, *y) * s).collect();
        p.add(egui::Shape::convex_polygon(pts.clone(), Color32::WHITE, egui::Stroke::new(1.2, Color32::BLACK)));
        // the recording: one frame per tick (repeated when the ui was slower)
        if let Some(r) = self.rec.as_mut().filter(|r| r.tx.is_some() && r.paused.is_none()) {
            if now - r.last > 0.3 {
                r.stalls += 1;
                eprintln!("selftest script: stall of {:.2} s at {now:.2} s", now - r.last);
            }
            r.last = now;
            let due = ((now - r.t0) * r.fps) as u64 + 1;
            if due > r.frames {
                let n = (due - r.frames) as u32;
                r.frames = due;
                if let Some(tx) = r.tx.clone() {
                    let skipped = r.skipped.clone();
                    ctx.request_screenshot(move |img| {
                        use std::sync::atomic::Ordering;
                        let n = n + skipped.swap(0, Ordering::Relaxed);
                        // a full queue: this frame is left out, the next one stands in for it
                        if let Err(mpsc::TrySendError::Full(_)) = tx.try_send((img, n)) {
                            skipped.fetch_add(n, Ordering::Relaxed);
                        }
                    });
                }
            }
        }
        if self.done && self.rec.as_ref().is_some_and(|r| r.tx.is_some()) {
            self.stop_rec();
        }
        // a stopped recording ends when the screenshots on their way have arrived (they hold the channel)
        if self.rec.as_ref().is_some_and(|r| r.tx.is_none() && r.thread.as_ref().is_none_or(|t| t.is_finished())) {
            let r = self.rec.take().unwrap();
            eprintln!("selftest script: recording written, {} frames ({:?}), {} stalls", r.frames, r.crop, r.stalls);
        }
        let quit = self.done && self.rec.is_none() && !self.quit_sent;
        self.quit_sent |= quit;
        quit
    }

    fn start_rec(&mut self, ctx: &egui::Context, file: &Path, step: &Value, now: f32) {
        let fps = step["fps"].as_f64().unwrap_or(25.0) as f32;
        let screen = ctx.content_rect();
        let crop = step["crop"].as_array().and_then(|a| {
            let f = |i: usize| a.get(i).and_then(|v| v.as_f64()).map(|v| v as f32);
            Some(Rect::from_min_max(pos2(f(0)?, f(1)?), pos2(f(2)?, f(3)?)))
        }).unwrap_or(screen);
        let width = step["width"].as_u64().unwrap_or(crop.width() as u64) / 2 * 2;
        let ppp = ctx.pixels_per_point();
        // the crop in pixels, even sizes (yuv420)
        let (x0, y0) = ((crop.min.x * ppp) as usize, (crop.min.y * ppp) as usize);
        let (w, h) = (((crop.width() * ppp) as usize) / 2 * 2, ((crop.height() * ppp) as usize) / 2 * 2);
        let args: Vec<String> = [
            "-hide_banner", "-loglevel", "error", "-y", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", &format!("{w}x{h}"), "-framerate", &fps.to_string(), "-i", "-",
            "-vf", &format!("scale={width}:-2:flags=lanczos,format=yuv420p"), "-c:v", "libx264", "-preset", "medium", "-crf", &step["crf"].as_u64().unwrap_or(26).to_string(),
            "-tune", "animation", "-movflags", "+faststart", "-an",
        ].iter().map(|s| s.to_string()).chain([file.display().to_string()]).collect();
        let mut child = match std::process::Command::new("ffmpeg").args(&args).stdin(std::process::Stdio::piped()).spawn() {
            Ok(c) => c,
            Err(e) => {
                self.failed = Some(format!("ffmpeg: {e}"));
                self.done = true;
                return;
            }
        };
        let mut stdin = child.stdin.take().unwrap();
        // a few frames of 3000 x 1818 at most (21 MB each): unbounded, a slow encoder filled the memory
        let (tx, rx) = mpsc::sync_channel::<(Arc<egui::ColorImage>, u32)>(3);
        let thread = std::thread::spawn(move || {
            let mut buf = vec![0u8; w * h * 4];
            let mut got = 0;
            for (img, n) in rx {
                got += 1;
                let [iw, ih] = img.size;
                for y in 0..h {
                    let sy = (y0 + y).min(ih - 1);
                    for x in 0..w {
                        let c = img.pixels[sy * iw + (x0 + x).min(iw - 1)].to_array();
                        buf[(y * w + x) * 4..(y * w + x) * 4 + 4].copy_from_slice(&c);
                    }
                }
                for _ in 0..n {
                    if stdin.write_all(&buf).is_err() {
                        return;
                    }
                }
            }
            drop(stdin);
            let _ = child.wait();
            eprintln!("selftest script: {got} different frames recorded");
        });
        eprintln!("selftest script: recording {} ({w}x{h} px -> {width} wide, {fps} fps)", file.display());
        self.rec = Some(Rec { tx: Some(tx), skipped: Arc::default(), thread: Some(thread), fps, t0: now, frames: 0, crop, paused: None, last: now, stalls: 0 });
    }

    fn stop_rec(&mut self) {
        if let Some(r) = self.rec.as_mut() {
            r.tx = None;
        }
    }
}
