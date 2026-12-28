//! The "live" tab: 5 columns (finder | prepare grid + master + bpm + record + settings | prepare detail | mixer + output) + top bar.

use crate::isf::{self, FileKind, InputKind, IsfInfo};
use crate::meter::{self, Key};
use crate::render::{FrameCtx, Renderer, PREVIEW_ID};
use crate::state::*;
use crate::widgets::{self, layer_color, paint_tex, ACCENT};
use egui::{vec2, Color32, Rect, Sense, Ui};
use std::collections::HashMap;
use std::path::{Path, PathBuf};
use std::time::Instant;

/// Drag & drop payloads.
#[derive(Clone, Debug)]
enum Drag {
    File(PathBuf, FileKind),
    /// a videopong.net clip (downloaded on drop)
    Videopong(crate::videopong::Clip),
    /// "a window or screen…" from the finder's inputs: the desktop's picker opens on drop
    Capture,
    Slot(usize),
    Effect(Owner, usize),
}

#[derive(Clone, Copy, Debug, PartialEq)]
enum Owner {
    Instance(u64),
    Output,
}

/// What "save as" saves: an effect (by its uid) or the generator of an instance.
#[derive(Clone, Copy, Debug, PartialEq)]
enum SaveTarget {
    Effect(Owner, u64),
    Generator(u64),
}

/// The open "save as" dialog (features.md "save as").
struct SaveAs {
    target: SaveTarget,
    /// the file name without .fs
    name: String,
    dir: String,
    error: String,
    /// focus the name field once
    focus: bool,
}

/// The proposed name of a copy: "pixelate" -> "pixelate 2", "pixelate 2" -> "pixelate 3" (a number
/// at the end counts on), the first one that does not exist yet.
fn next_name(stem: &str, exists: impl Fn(&str) -> bool) -> String {
    let (base, from) = match stem.rsplit_once(' ') {
        Some((b, n)) if !b.is_empty() && !n.is_empty() && n.chars().all(|c| c.is_ascii_digit()) => (b, n.parse::<u32>().unwrap_or(1).saturating_add(1)),
        _ => (stem, 2),
    };
    (from..from.saturating_add(1000)).map(|n| format!("{base} {n}")).find(|n| !exists(n)).unwrap_or_else(|| format!("{stem} copy"))
}

/// Whether files can be written into `dir` (tried: permissions alone do not tell).
fn dir_writable(dir: &Path) -> bool {
    let t = dir.join(".videoping-write-test");
    let ok = std::fs::write(&t, b"").is_ok();
    let _ = std::fs::remove_file(&t);
    ok
}

/// "2026-12-05 21:40"
fn now_text() -> String {
    gstreamer::glib::DateTime::now_local().ok().and_then(|d| d.format("%Y-%m-%d %H:%M").ok()).map(|s| s.to_string()).unwrap_or_default()
}

struct FinderEntry {
    path: PathBuf,
    name: String,
    kind: FileKind,
    /// the folder it is in, from the finder folder's name on ("clips/loops/abstract")
    group: String,
}

/// The end-user manual online (source: website/manual.html); the help button adds the chapter.
const MANUAL_URL: &str = "https://videoping.net/manual.html";

/// The finder categories, top-down (accordion: one is open).
const FINDER_CATS: [(&str, FileKind); 5] = [
    ("clips", FileKind::Clip),
    ("generators", FileKind::Generator),
    ("effects", FileKind::Effect),
    // everything live from outside: NDI sources, window capture (named "NDI sources" before 2026-12-13)
    ("inputs", FileKind::Ndi),
    ("videopong.net", FileKind::Videopong),
];

/// Entries grouped by folder, in folder order (indices into the list).
fn finder_groups(entries: &[&FinderEntry]) -> Vec<(String, Vec<usize>)> {
    let mut m: std::collections::BTreeMap<&str, Vec<usize>> = Default::default();
    for (i, e) in entries.iter().enumerate() {
        m.entry(e.group.as_str()).or_default().push(i);
    }
    m.into_iter().map(|(g, v)| (g.to_string(), v)).collect()
}

pub struct App {
    selftest: Option<SelfTest>,
    /// VIDEOPING_SELFTEST_SCRIPT: the scripted mouse of the manual's movies (script.rs)
    script: Option<crate::script::Script>,
    s: Session,
    r: Option<Renderer>,
    rng: Rng,
    last: Instant,
    beat: f64,
    taps: Vec<Instant>,
    finder: Vec<FinderEntry>,
    /// finder folders as last scanned, with the modification time of every scanned directory:
    /// checked every 2 s, a change (new / deleted / renamed file, other folders) rescans
    finder_watch: (Vec<PathBuf>, Vec<(PathBuf, Option<std::time::SystemTime>)>),
    finder_checked: Instant,
    finder_search: String,
    finder_sel: Option<(PathBuf, FileKind)>,
    /// "a window or screen…": the capture while the desktop's picker is open, and the slot it was
    /// dropped on (None = the first free slot)
    capture_pick: Option<(crate::capture::Capture, Option<usize>)>,
    /// cameras and capture devices (started when the finder's inputs are first shown)
    cam_mon: Option<crate::camera::Monitor>,
    /// audio inputs and outputs (started when the general config is first opened)
    audio_mon: Option<crate::audio::Monitor>,
    /// the audio input while it is on (general config, "audio")
    audio: Option<crate::audio::Input>,
    /// why the audio input could not be opened, and when it was tried (tried again every 3 s)
    audio_err: Option<(String, Instant)>,
    /// the level bar: peak (falls back slowly), when it last touched full scale, when it was updated
    audio_peak: (f32, Option<Instant>, Instant),
    finder_new_root: String,
    /// videopong.net in the finder: search, thumbnails, downloads
    vp: crate::videopong::Videopong,
    vp_tex: HashMap<String, egui::TextureHandle>,
    /// the search as last seen (a new search may switch the category)
    finder_last_search: String,
    preview: Option<Instance>,
    preview_key: Option<(PathBuf, Option<u64>)>,
    tex_ids: HashMap<glow::Texture, egui::TextureId>,
    infos: HashMap<PathBuf, IsfInfo>,
    autosave_path: PathBuf,
    /// general config (not part of the session), saved when it changes
    cfg: Config,
    tab: Tab,
    /// midi mapping tab: selected device (port), address, search
    midi_sel_port: Option<String>,
    /// undo: one history per tab (undo.rs): the live tab (the session), projection mapping (the
    /// preset shown), midi mapping (the profile of the selected device)
    undo_live: crate::undo::History<Session>,
    undo_map: crate::undo::History<crate::mapping::Mapping>,
    undo_midi: crate::undo::History<crate::midi::Profile>,
    undo_checked: Instant,
    /// the top of the scrolled content of the column being drawn (the effect stacks fill the
    /// column from there, independent of the scroll position)
    scroll_content_top: f32,
    /// self-test: the detail column's scroll position, and one to set
    detail_scroll: f32,
    detail_scroll_to: Option<f32>,
    /// a bpm tap happened: the next change is taken without an undo step (a tap is not undone)
    undo_absorb: bool,
    midi_sel_addr: Option<String>,
    midi_search: String,
    /// profile name being edited (profile index, text) and a delete waiting for "really?"
    midi_rename: Option<(usize, String)>,
    midi_confirm_delete: Option<usize>,
    /// MCP server (None: off) and a port that failed to open (not retried every frame)
    mcp: Option<crate::mcp::Server>,
    mcp_failed: Option<u16>,
    /// where Claude Code is (looked up once, when the ai tab is first shown)
    cc_exe: Option<Option<PathBuf>>,
    /// MIDI engine (generic, profiles; None while it is being polled)
    midi: Option<crate::midi::Midi>,
    /// control registry: values at the last control_changes() call (change notifications)
    control_snap: std::collections::BTreeMap<String, crate::control::Value>,
    /// last render time and beat per instance (see inst_clock)
    inst_clock: HashMap<u64, (Instant, f64)>,
    /// prepare work runs every n-th video frame (2 = half rate, 4, 8; 0 = paused)
    prepare_div: u32,
    /// the .md docs next to the shaders (features.md "shader documentation")
    docs: crate::shader_doc::Docs,
    favs: crate::favorites::Favorites,
    save_as: Option<SaveAs>,
    /// shaders whose doc window is open
    doc_windows: Vec<PathBuf>,
    md_cache: egui_commonmark::CommonMarkCache,
    /// the chat of the ai tab (runtime only)
    ai: ai_tab::AiChat,
    /// the quit question is open / was answered with quit
    confirm_quit: bool,
    quit_ok: bool,
    /// the shader editor (runtime only)
    shed: shader_editor::ShaderEd,
    /// projection mapping presets (config folder) and the tab's state
    maps: crate::mapping::Presets,
    map_test: bool,
    map_ui: mapping_tab::MapUi,
    /// the chat of the shader editor's ai (runtime only)
    ai_shed: ai_tab::AiChat,
    /// the midi mapping tab's ai (midi_ai.rs), its running `listen`, and whether the tab's right
    /// column shows it (instead of learn)
    ai_midi: ai_tab::AiChat,
    midi_listen: Option<midi_ai::Listen>,
    midi_show_ai: bool,
    /// "edit" clicked somewhere: open this shader in the editor at the next frame
    edit_request: Option<PathBuf>,
    prepare_div_since: Instant,
    /// GPU ms of the main mix per frame (live instances, mixer, output effects, master, REC)
    main_ms: f32,
    /// renders of the selected non-live instance (self-test statistics)
    prepare_renders: u64,
    /// REC clicked: start (true) / stop (false), done in render() where the GL context is
    rec_request: Option<bool>,
    /// bake: start for this instance (the button in the prepare detail) / cancel the running one
    bake_request: Option<u64>,
    bake_cancel: bool,
    /// self-test: when the bake started
    bake_t0: Option<Instant>,
    /// baked files still being finished by the encoder thread: then into a slot (after this one)
    bake_finishing: Vec<(PathBuf, Option<usize>, std::thread::JoinHandle<()>)>,
    /// size of the current recording file (read once per second)
    rec_size: (Option<Instant>, u64),
    last_saved: String,
    last_autosave: Instant,
    last_gc: Instant,
    file_path: String,
    status: String,
    status_time: Instant,
    output_aspect: f32,
    /// available widths of column 3 / column 4 (last frame): both previews get the same size
    preview_avail: [f32; 2],
    /// "new" was clicked: confirmation dialog is open
    confirm_new: bool,
    /// next due time of a video frame (output frame rate)
    next_video: Option<Instant>,
    /// rendered video frames (self-test statistics)
    video_frames: u64,
    /// times of the video frames of the last second (fps counter in the top bar)
    frame_times: std::collections::VecDeque<Instant>,
    /// video frames missed since start (rendered too late by a whole interval or more)
    frames_dropped: u64,
    /// last time a frame was missed (the counter stays marked for a moment)
    last_drop: Option<Instant>,
    /// process CPU / RAM (resource meters)
    proc_stats: crate::meter::ProcStats,
    /// OpenGL renderer string of the gpu in use
    gpu_name: String,
    /// the screens as the window system lists them, each once: (its index in the window system's
    /// list = what the fullscreen output uses, "HDMI-A-1 · 1920×1080 · at 1920, 0"); refreshed every
    /// few seconds
    screens: Vec<(usize, String)>,
    screens_read: Option<Instant>,
    /// (fullscreen, screen) last applied to the output window
    applied_output: Option<(bool, usize)>,
    /// NDI source discovery (started once libndi is loaded)
    ndi_finder: Option<crate::ndi::NdiFinder>,
    ndi_finder_try: Option<Instant>,
}

fn config_path() -> PathBuf {
    dirs::config_dir().unwrap_or_else(|| PathBuf::from(".")).join("videoping").join("config.json")
}

fn load_config() -> Config {
    std::fs::read_to_string(config_path()).ok().and_then(|t| serde_json::from_str(&t).ok()).unwrap_or_default()
}

fn save_config(c: &Config) -> Result<(), String> {
    let p = config_path();
    if let Some(d) = p.parent() {
        std::fs::create_dir_all(d).map_err(|e| e.to_string())?;
    }
    let txt = serde_json::to_string_pretty(c).map_err(|e| e.to_string())?;
    // it holds the ai api keys: readable by the user only, from the first byte on (created with
    // mode 0600, then renamed over the old file, which also replaces an older 0644 file)
    use std::io::Write;
    use std::os::unix::fs::OpenOptionsExt;
    let tmp = p.with_extension("json.tmp");
    let _ = std::fs::remove_file(&tmp);
    let err = |e: std::io::Error| format!("{}: {e}", p.display());
    let mut f = std::fs::OpenOptions::new().write(true).create_new(true).mode(0o600).open(&tmp).map_err(err)?;
    f.write_all(txt.as_bytes()).map_err(err)?;
    drop(f);
    std::fs::rename(&tmp, &p).map_err(err)?;
    Ok(())
}

fn autosave_path() -> PathBuf {
    dirs::data_dir().unwrap_or_else(|| PathBuf::from(".")).join("videoping").join("autosave.json")
}

fn load_session(path: &Path) -> Result<Session, String> {
    let txt = std::fs::read_to_string(path).map_err(|e| format!("{}: {e}", path.display()))?;
    let mut s: Session = serde_json::from_str(&txt).map_err(|e| format!("{}: {e}", path.display()))?;
    s.bpm = s.bpm.round().clamp(20.0, 300.0); // bpm is an integer
    // shaders may have changed on disk: match params to the current inputs
    let fix = |path: &Path, params: &mut Vec<Param>| {
        if let Ok((info, _)) = isf::parse_info(path) {
            isf::reconcile_params(&info, params);
        }
    };
    for inst in s.slots.iter_mut().flatten() {
        if let SourceKind::Generator { path, params } = &mut inst.source {
            fix(path, params);
        }
        for fx in &mut inst.effects {
            fix(&fx.path, &mut fx.params);
        }
    }
    for fx in &mut s.output_effects {
        fix(&fx.path, &mut fx.params);
    }
    s.fit_pages();
    Ok(s)
}

fn save_session(s: &Session, path: &Path) -> Result<String, String> {
    let txt = serde_json::to_string_pretty(s).map_err(|e| e.to_string())?;
    if let Some(dir) = path.parent() {
        let _ = std::fs::create_dir_all(dir);
    }
    let tmp = path.with_extension("json.tmp");
    std::fs::write(&tmp, &txt).map_err(|e| format!("{}: {e}", path.display()))?;
    std::fs::rename(&tmp, path).map_err(|e| format!("{}: {e}", path.display()))?;
    Ok(txt)
}

impl crate::midi::Target for App {
    fn get(&self, addr: &str) -> Option<crate::control::Value> {
        self.control_get(addr)
    }
    fn set(&mut self, addr: &str, value: &crate::control::Value) -> Result<(), String> {
        self.control_set(addr, value)
    }
    fn range(&self, addr: &str) -> Option<(f32, f32)> {
        self.control_range(addr)
    }
}

/// Time step and beat of an instance since its own last render (instances in prepare are rendered
/// less often: their animations still run in real time). First render: the frame's dt.
fn inst_clock(clocks: &mut HashMap<u64, (Instant, f64)>, id: u64, now: Instant, dt: f32, beat_prev: f64, beat_now: f64) -> (f32, f64) {
    let r = match clocks.get(&id) {
        // longer gaps (instance was idle) are not caught up: at most half a second
        Some((t, b)) if now.duration_since(*t).as_secs_f32() < 1.0 => (now.duration_since(*t).as_secs_f32().min(0.5), *b),
        _ => (dt, beat_prev),
    };
    clocks.insert(id, (now, beat_now));
    r
}

fn mtime(p: &Path) -> Option<std::time::SystemTime> {
    std::fs::metadata(p).and_then(|m| m.modified()).ok()
}

/// Files of the finder folders, plus every scanned directory with its modification time.
fn scan_with_dirs(roots: &[PathBuf]) -> (Vec<FinderEntry>, Vec<(PathBuf, Option<std::time::SystemTime>)>) {
    fn walk(root: &Path, dir: &Path, depth: usize, out: &mut Vec<FinderEntry>, dirs: &mut Vec<(PathBuf, Option<std::time::SystemTime>)>) {
        if depth > 5 {
            return;
        }
        dirs.push((dir.to_path_buf(), mtime(dir)));
        let Ok(rd) = std::fs::read_dir(dir) else { return };
        let mut entries: Vec<_> = rd.flatten().collect();
        entries.sort_by_key(|e| e.file_name());
        for e in entries {
            let p = e.path();
            let name = e.file_name().to_string_lossy().to_string();
            if name.starts_with('.') || name == "target" || name == "node_modules" {
                continue;
            }
            if p.is_dir() {
                walk(root, &p, depth + 1, out, dirs);
            } else if let Some(kind) = isf::classify(&p) {
                // the group: the folder relative to the parent of the finder folder
                let base = root.parent().unwrap_or(root);
                let group = dir.strip_prefix(base).unwrap_or(dir).display().to_string();
                out.push(FinderEntry { name: isf::display_name(&p), path: p, kind, group });
            }
        }
    }
    let mut out = vec![];
    let mut dirs = vec![];
    for r in roots {
        walk(r, r, 0, &mut out, &mut dirs);
    }
    // nested finder folders (e.g. ~/Videos and ~/Videos/videopong): every file once
    let mut seen = std::collections::HashSet::new();
    out.retain(|e| seen.insert(e.path.clone()));
    (out, dirs)
}


impl App {
    pub fn new(cc: &eframe::CreationContext) -> App {
        style(&cc.egui_ctx);
        let ap = autosave_path();
        let selftest = std::env::var("VIDEOPING_SELFTEST").ok().map(|dir| SelfTest {
            dir: PathBuf::from(dir),
            start: Instant::now(),
            shot: false,
            dumped: false,
            timeline: None,
            drag_step: 0,
            in_before: None,
            l2_mix: None,
            closing: false,
            empty_slot: None,
            clear_btn: None,
            brightness_slider: None,
            layer_btns: [None; 3],
            fx_handle: None,
            out_fx: None,
            at2s: None,
            ui_frames: 0,
            rec_step: 0,
            rec_file: None,
            rec_stopped_at: None,
            control_done: false,
            midi_sim: None,
            midi_ai_sim: None,
            prep0: 0,
        });
        // the prepare grid size before any session is loaded (it pads the slots to whole pages);
        // the self-test: VIDEOPING_SELFTEST_GRID=<cols>x<rows> (default 4 x 8, never the user's config)
        let grid = if selftest.is_some() {
            std::env::var("VIDEOPING_SELFTEST_GRID")
                .ok()
                .and_then(|g| g.split_once('x').and_then(|(c, r)| Some((c.trim().parse().ok()?, r.trim().parse().ok()?))))
                .unwrap_or((GRID_COLS, GRID_ROWS))
        } else {
            let c = load_config();
            (c.grid_cols, c.grid_rows)
        };
        set_grid(grid.0, grid.1);
        let (s, status) = if let Some(t) = &selftest {
            // VIDEOPING_SELFTEST_SESSION=<file>: that session instead of the built-in one (screenshots)
            match std::env::var("VIDEOPING_SELFTEST_SESSION").ok().map(|p| load_session(Path::new(&p))) {
                Some(Ok(s)) => (s, "selftest".to_string()),
                Some(Err(e)) => panic!("VIDEOPING_SELFTEST_SESSION: {e}"),
                None => (selftest_session(t), "selftest".to_string()),
            }
        } else {
            match load_session(&ap) {
                Ok(s) => (s, format!("restored {}", ap.display())),
                Err(_) => (Session::default(), "new session".to_string()),
            }
        };
        let mut s = s;
        if s.finder_cat.as_deref() == Some("NDI sources") {
            s.finder_cat = Some("inputs".into());
        }
        if selftest.is_some() {
            // VIDEOPING_SELFTEST_FINDER_CAT=effects|generators: that category open (screenshot)
            s.finder_cat = Some(std::env::var("VIDEOPING_SELFTEST_FINDER_CAT").ok().filter(|c| FINDER_CATS.iter().any(|(t, _)| t == c)).unwrap_or_else(|| "clips".into()));
        }
        let (finder, finder_dirs) = scan_with_dirs(&s.finder_roots);
        let finder_roots = s.finder_roots.clone();
        let default_file = dirs::home_dir().unwrap_or_default().join("videoping-session.json");
        App {
            script: selftest.as_ref().and_then(|t| crate::script::Script::from_env(&cc.egui_ctx, &t.dir)),
            selftest,
            s,
            r: None,
            rng: Rng::new(),
            last: Instant::now(),
            beat: 0.0,
            taps: vec![],
            finder_watch: (finder_roots, finder_dirs),
            finder_checked: Instant::now(),
            finder,
            finder_search: std::env::var("VIDEOPING_SELFTEST_FINDER").ok().filter(|_| std::env::var_os("VIDEOPING_SELFTEST").is_some()).unwrap_or_default(),
            finder_sel: None,
            capture_pick: None,
            cam_mon: None,
            audio_mon: None,
            audio: None,
            audio_err: None,
            audio_peak: (0.0, None, Instant::now()),
            finder_new_root: String::new(),
            vp: Default::default(),
            vp_tex: HashMap::new(),
            finder_last_search: String::new(),
            preview: None,
            preview_key: None,
            tex_ids: HashMap::new(),
            infos: HashMap::new(),
            autosave_path: ap,
            // self-test: default config, never saved (VIDEOPING_SELFTEST_NOMETERS: meters off for
            // the overhead comparison)
            cfg: if std::env::var_os("VIDEOPING_SELFTEST").is_some() {
                Config {
                    meters: std::env::var_os("VIDEOPING_SELFTEST_NOMETERS").is_none(),
                    // VIDEOPING_SELFTEST_CONTRAST=high: the screenshot with high contrast
                    high_contrast: std::env::var("VIDEOPING_SELFTEST_CONTRAST").is_ok_and(|v| v == "high"),
                    // the self-test folder only when the self-test records; otherwise the default
                    // (shown in the record box, nothing is written there)
                    // (a script may bake or press REC: always its folder)
                    record_dir: if std::env::var_os("VIDEOPING_SELFTEST_REC").is_some() || std::env::var_os("VIDEOPING_SELFTEST_SCRIPT").is_some() {
                        std::env::var("VIDEOPING_SELFTEST").unwrap_or_default()
                    } else {
                        String::new()
                    },
                    // VIDEOPING_SELFTEST_HAP=1: REC and bake write HAP
                    rec_format: if std::env::var_os("VIDEOPING_SELFTEST_HAP").is_some() { crate::state::RecFormat::Hap } else { Default::default() },
                    // MCP only when asked for: VIDEOPING_SELFTEST_MCP=<port> (_MCP_RO=1: read only)
                    mcp: std::env::var_os("VIDEOPING_SELFTEST_MCP").is_some(),
                    mcp_port: std::env::var("VIDEOPING_SELFTEST_MCP").ok().and_then(|p| p.parse().ok()).unwrap_or(crate::mcp::DEFAULT_PORT),
                    mcp_read_only: std::env::var_os("VIDEOPING_SELFTEST_MCP_RO").is_some(),
                    // VIDEOPING_SELFTEST_AI=<url>: the ai tab talks to a local mock server
                    ai_url_anthropic: std::env::var("VIDEOPING_SELFTEST_AI").unwrap_or_default(),
                    ai_key_anthropic: if std::env::var_os("VIDEOPING_SELFTEST_AI").is_some() { "selftest".into() } else { String::new() },
                    grid_cols: grid.0,
                    grid_rows: grid.1,
                    // VIDEOPING_SELFTEST_AUDIO: the audio input on (the system's default input)
                    audio_on: std::env::var_os("VIDEOPING_SELFTEST_AUDIO").is_some(),
                    // VIDEOPING_SELFTEST_AUDIO=<device key> opens that device ("1" = the default)
                    audio_device: std::env::var("VIDEOPING_SELFTEST_AUDIO").ok().filter(|k| k != "1").unwrap_or_default(),
                    ..Default::default()
                }
            } else {
                load_config()
            },
            last_saved: String::new(),
            last_autosave: Instant::now(),
            last_gc: Instant::now(),
            file_path: default_file.display().to_string(),
            status,
            status_time: Instant::now(),
            output_aspect: 16.0 / 9.0,
            preview_avail: [640.0; 2],
            ndi_finder: None,
            ndi_finder_try: None,
            confirm_new: false,
            next_video: None,
            video_frames: 0,
            frame_times: Default::default(),
            frames_dropped: 0,
            last_drop: None,
            tab: match std::env::var("VIDEOPING_SELFTEST_TAB").as_deref() {
                Ok("midi") => Tab::Midi,
                Ok("ai") => Tab::Ai,
                Ok("shader") => Tab::Shader,
                Ok("mapping") => Tab::Mapping,
                Ok("config") => Tab::Config,
                _ => Tab::Live,
            },
            midi_sel_port: None,
            undo_live: Default::default(),
            undo_map: Default::default(),
            undo_midi: Default::default(),
            undo_checked: Instant::now(),
            scroll_content_top: 0.0,
            detail_scroll: 0.0,
            detail_scroll_to: None,
            undo_absorb: false,
            midi_sel_addr: None,
            midi_search: String::new(),
            midi_rename: None,
            midi_confirm_delete: None,
            mcp: None,
            mcp_failed: None,
            cc_exe: None,
            midi: Some(crate::midi::Midi::new()),
            control_snap: Default::default(),
            inst_clock: HashMap::new(),
            prepare_div: 2,
            docs: Default::default(),
            favs: Default::default(),
            save_as: None,
            doc_windows: std::env::var("VIDEOPING_SELFTEST_DOC").ok().filter(|_| std::env::var_os("VIDEOPING_SELFTEST").is_some()).map(PathBuf::from).into_iter().collect(),
            md_cache: Default::default(),
            ai: Default::default(),
            confirm_quit: false,
            quit_ok: false,
            shed: Default::default(),
            maps: crate::mapping::Presets::load(),
            map_test: false,
            map_ui: Default::default(),
            ai_shed: Default::default(),
            ai_midi: Default::default(),
            midi_listen: None,
            midi_show_ai: false,
            edit_request: std::env::var("VIDEOPING_SELFTEST_EDIT").ok().filter(|_| std::env::var_os("VIDEOPING_SELFTEST").is_some()).map(PathBuf::from),
            prepare_div_since: Instant::now(),
            main_ms: 0.0,
            prepare_renders: 0,
            rec_request: None,
            bake_request: None,
            bake_cancel: false,
            bake_t0: None,
            bake_finishing: vec![],
            rec_size: (None, 0),
            proc_stats: crate::meter::ProcStats::new(),
            gpu_name: String::new(),
            screens: vec![],
            screens_read: None,
            applied_output: None,
        }
    }

    fn set_status(&mut self, msg: impl Into<String>) {
        self.status = msg.into();
        self.status_time = Instant::now();
    }

    fn tex_id(&mut self, frame: &mut eframe::Frame, tex: Option<glow::Texture>) -> Option<egui::TextureId> {
        let tex = tex?;
        Some(*self.tex_ids.entry(tex).or_insert_with(|| frame.register_native_glow_texture(tex)))
    }

    fn new_instance_from_file(&mut self, path: &Path, kind: &FileKind) -> Option<Instance> {
        let source = match kind {
            FileKind::Clip => SourceKind::Clip { path: path.to_path_buf(), transport: ClipTransport::default() },
            FileKind::Generator => {
                let (info, _) = isf::parse_info(path).ok()?;
                SourceKind::Generator { path: path.to_path_buf(), params: isf::default_params(&info) }
            }
            FileKind::Ndi => SourceKind::Ndi { source: path.to_string_lossy().to_string() },
            FileKind::Camera => {
                let device = path.to_string_lossy().to_string();
                let dev = self.cam_mon.get_or_insert_with(crate::camera::Monitor::new).devices().iter().find(|d| d.path == device).cloned();
                SourceKind::Camera {
                    name: dev.as_ref().map(|d| d.name.clone()).unwrap_or_else(|| device.clone()),
                    mode: dev.as_ref().and_then(|d| crate::camera::auto_mode(&d.modes)),
                    device,
                    fill: false,
                    crop: [0.0; 4],
                }
            }
            FileKind::Effect | FileKind::Videopong => return None,
        };
        let name = match (&source, kind) {
            (SourceKind::Camera { name, .. }, _) => name.clone(),
            (_, FileKind::Ndi) => path.to_string_lossy().to_string(),
            // videopong downloads: "<title> [<id>].mp4" -> the title
            _ if path.parent() == Some(crate::videopong::clip_dir().as_path()) => {
                let n = isf::display_name(path);
                n.rsplit_once(" [").map(|(t, _)| t.to_string()).unwrap_or(n)
            }
            _ => isf::display_name(path),
        };
        Some(Instance {
            id: self.s.new_id(),
            name,
            source,
            effects: vec![],
            seed: self.rng.next_f32(),
        })
    }

    fn new_effect(&mut self, path: &Path) -> Option<EffectInst> {
        let (info, _) = isf::parse_info(path).ok()?;
        Some(EffectInst {
            uid: self.s.new_id(),
            path: path.to_path_buf(),
            active: true,
            // a saved look brings its mix along
            mix: info.look.mix.clone().unwrap_or_default(),
            mix_anim: info.look.mix_anim.clone(),
            params: isf::default_params(&info),
            seed: self.rng.next_f32(),
            open: false,
        })
    }

    fn add_effect(&mut self, owner: Owner, path: &Path) {
        let Some(fx) = self.new_effect(path) else { return };
        match owner {
            Owner::Instance(id) => {
                if let Some(inst) = self.s.find_mut(id) {
                    if inst.effects.len() < MAX_EFFECTS {
                        inst.effects.push(fx);
                    } else {
                        self.set_status(format!("max {MAX_EFFECTS} effects per clip"));
                    }
                }
            }
            Owner::Output => {
                if self.s.output_effects.len() < MAX_EFFECTS {
                    self.s.output_effects.push(fx);
                } else {
                    self.set_status(format!("max {MAX_EFFECTS} output effects"));
                }
            }
        }
    }

    fn effects_mut(&mut self, owner: Owner) -> Option<&mut Vec<EffectInst>> {
        match owner {
            Owner::Instance(id) => self.s.find_mut(id).map(|i| &mut i.effects),
            Owner::Output => Some(&mut self.s.output_effects),
        }
    }

    /// double-click in finder / drop on empty slot
    fn add_file_to_slot(&mut self, path: &Path, kind: &FileKind, slot: Option<usize>) {
        if *kind == FileKind::Effect {
            if let Some(id) = self.s.selected_instance {
                self.add_effect(Owner::Instance(id), path);
            } else {
                self.set_status("select an instance in prepare first (effects go onto a clip)");
            }
            return;
        }
        if let Some(inst) = self.new_instance_from_file(path, kind) {
            let slot = match slot {
                Some(s) if s < self.s.slots.len() && self.s.slots[s].is_none() => s,
                _ => self.s.first_free_slot(),
            };
            let id = inst.id;
            self.s.slots[slot] = Some(inst);
            self.s.selected_instance = Some(id);
            self.s.page = slot / slots_per_page();
        }
    }

    /// Undo: show each history its tab's current state, but only after a finished action (no
    /// mouse button down, no text field in use, no midi control moved in the last 0.4 s), at most
    /// every 0.3 s.
    fn undo_observe(&mut self, ctx: &egui::Context) {
        self.undo_baseline();
        if self.undo_checked.elapsed().as_millis() < 300 {
            return;
        }
        let midi_moving = self.midi.as_ref().and_then(|m| m.last_hit.as_ref()).is_some_and(|h| h.at.elapsed().as_millis() < 400);
        if midi_moving || ctx.input(|i| i.pointer.any_down()) || ctx.text_edit_focused() {
            return;
        }
        self.undo_observe_now();
    }

    /// A history without a starting point takes the current state at once (no step), even while
    /// something moves: otherwise a busy controller could delay it past the first change, which
    /// then could not be undone. Later steps wait for a finished action (undo_observe).
    fn undo_baseline(&mut self) {
        use crate::undo::{key_of, live_value};
        if self.undo_live.current().is_none() {
            let v = live_value(&self.s);
            self.undo_live.absorb(&self.s, key_of(&v), v);
        }
        if self.undo_map.current().is_none() {
            if let Some(m) = self.maps.get(&self.s.output.mapping).cloned() {
                let v = serde_json::to_value(&m).unwrap_or_default();
                self.undo_map.absorb(&m, key_of(&v), v);
            }
        }
        if self.undo_midi.current().is_none() {
            let prof = self.midi.as_ref().zip(self.midi_sel_port.as_ref()).and_then(|(m, port)| m.device_profile(port).map(|pi| m.profiles()[pi].clone()));
            if let Some(p) = prof {
                let v = serde_json::to_value(&p).unwrap_or_default();
                self.undo_midi.absorb(&p, key_of(&v), v);
            }
        }
    }

    /// The same now (also before an undo, so a change just made is undoable too).
    fn undo_observe_now(&mut self) {
        use crate::undo::{key_of, live_label_with, live_value, map_label, midi_label};
        self.undo_checked = Instant::now();
        let v = live_value(&self.s);
        let k = key_of(&v);
        if std::mem::take(&mut self.undo_absorb) {
            self.undo_live.absorb(&self.s, k, v);
        } else {
            let infos = &self.infos;
            let slider = |path: &str, name: &str| infos.get(Path::new(path)).and_then(|i| i.inputs.iter().find(|x| x.name == name)).map(|x| x.label.clone());
            self.undo_live.observe(&self.s, k, || v, |a, b| live_label_with(a, b, &slider));
        }
        // projection mapping: the preset shown (another preset chosen: no step)
        if let Some(m) = self.maps.get(&self.s.output.mapping).cloned() {
            let v = serde_json::to_value(&m).unwrap_or_default();
            let k = key_of(&v);
            if self.undo_map.current().is_some_and(|c| c.name != m.name) {
                self.undo_map.absorb(&m, k, v);
            } else {
                self.undo_map.observe(&m, k, || v, map_label);
            }
        }
        // midi mapping: the profile of the selected device (another profile: no step)
        let prof = self.midi.as_ref().zip(self.midi_sel_port.as_ref()).and_then(|(m, port)| m.device_profile(port).map(|pi| m.profiles()[pi].clone()));
        if let Some(p) = prof {
            let v = serde_json::to_value(&p).unwrap_or_default();
            let k = key_of(&v);
            if self.undo_midi.current().is_some_and(|c| c.name != p.name) {
                self.undo_midi.absorb(&p, k, v);
            } else {
                self.undo_midi.observe(&p, k, || v, midi_label);
            }
        }
    }

    /// The history of the open tab (None: the tab has no undo here).
    fn undo_labels(&self) -> Option<(Option<String>, Option<String>)> {
        let l = |u: Option<&str>| u.map(String::from);
        match self.tab {
            Tab::Live => Some((l(self.undo_live.undo_label()), l(self.undo_live.redo_label()))),
            Tab::Mapping => Some((l(self.undo_map.undo_label()), l(self.undo_map.redo_label()))),
            Tab::Midi => Some((l(self.undo_midi.undo_label()), l(self.undo_midi.redo_label()))),
            Tab::Shader | Tab::Ai | Tab::Config => None,
        }
    }

    /// Undo (or redo) in the open tab.
    fn undo_redo(&mut self, redo: bool) {
        use crate::undo::{key_of, live_value};
        self.undo_observe_now();
        let word = if redo { "redo" } else { "undo" };
        let done = match self.tab {
            Tab::Live => {
                let now = self.s.clone();
                let r = if redo { self.undo_live.redo(&now) } else { self.undo_live.undo(&now) };
                r.map(|(mut st, label)| {
                    // where you look stays
                    st.page = self.s.page.min(st.pages() - 1);
                    st.selected_layer = self.s.selected_layer;
                    st.finder_cat = self.s.finder_cat.clone();
                    st.finder_open = self.s.finder_open.clone();
                    st.selected_instance = self.s.selected_instance.filter(|id| st.find(*id).is_some());
                    st.focus_fx = self.s.focus_fx;
                    self.s = st;
                    let v = live_value(&self.s);
                    self.undo_live.restored(&self.s, key_of(&v), v);
                    label
                })
            }
            Tab::Mapping => {
                let cur = self.maps.get(&self.s.output.mapping).cloned();
                let r = cur.as_ref().and_then(|c| if redo { self.undo_map.redo(c) } else { self.undo_map.undo(c) });
                r.map(|(m, label)| {
                    if let Some(t) = self.maps.get_mut(&m.name) {
                        *t = m.clone();
                        self.maps.touch();
                    }
                    let v = serde_json::to_value(&m).unwrap_or_default();
                    self.undo_map.restored(&m, key_of(&v), v);
                    label
                })
            }
            Tab::Midi => {
                let port = self.midi_sel_port.clone();
                let mut out = None;
                if let (Some(m), Some(port)) = (self.midi.as_mut(), port) {
                    if let Some(pi) = m.device_profile(&port) {
                        let cur = m.profiles()[pi].clone();
                        if let Some((p, label)) = if redo { self.undo_midi.redo(&cur) } else { self.undo_midi.undo(&cur) } {
                            if let Some(i) = m.profiles().iter().position(|x| x.name == p.name) {
                                let q = p.clone();
                                m.edit_profile(i, |x| *x = q);
                            }
                            let v = serde_json::to_value(&p).unwrap_or_default();
                            self.undo_midi.restored(&p, key_of(&v), v);
                            out = Some(label);
                        }
                    }
                }
                out
            }
            Tab::Shader | Tab::Ai | Tab::Config => None,
        };
        match done {
            Some(label) => self.set_status(format!("{word}: {label}")),
            None => self.set_status(format!("nothing to {word}")),
        }
    }

    fn tap(&mut self) {
        self.undo_absorb = true;
        self.s.bpm_auto = false; // tapping takes over from auto bpm
        let now = Instant::now();
        if self.taps.last().is_some_and(|t| now.duration_since(*t).as_secs_f32() > 2.0) {
            self.taps.clear();
        }
        self.taps.push(now);
        if self.taps.len() > 5 {
            self.taps.remove(0);
        }
        if self.taps.len() >= 2 {
            let span = now.duration_since(self.taps[0]).as_secs_f32();
            let bpm = 60.0 * (self.taps.len() - 1) as f32 / span;
            self.s.bpm = bpm.round().clamp(20.0, 300.0);
        }
        self.beat = self.beat.floor() + 1.0; // tap = downbeat
    }

    /// Auto bpm: the beat now (the nearest) becomes beat 1 of the bar. Only the count moves (forward,
    /// by whole beats), tempo and phase stay.
    fn bar_one(&mut self) {
        let k = (self.beat.round() as i64).rem_euclid(4);
        self.beat += ((4 - k) % 4) as f64;
    }

    /// Auto bpm is on and the audio input runs.
    fn auto_active(&self) -> bool {
        self.s.bpm_auto && self.cfg.audio_on && self.audio.as_ref().is_some_and(|a| a.error.is_none())
    }

    /// Auto bpm, once per video frame (after the beat clock moved on): the tempo from the beat detector
    /// (rounded, bpm are whole), and the beat clock pulled softly onto the beats it hears (the
    /// latency offset moves them).
    fn auto_bpm(&mut self, dt: f32) {
        let active = self.auto_active();
        if let Some(a) = self.audio.as_ref() {
            a.set_detect(active);
        }
        if !active {
            return;
        }
        let Some(b) = self.audio.as_ref().and_then(|a| a.beat()).filter(|b| b.locked) else { return };
        let mult = self.s.bpm_auto_mult;
        let bpm = (b.bpm * mult).round().clamp(20.0, 300.0);
        if bpm != self.s.bpm {
            self.s.bpm = bpm;
            self.undo_absorb = true; // no undo step for every tempo the music has
        }
        // the phase in the detector's beats (with ½x / 2x one clock beat is 2 / ½ of them)
        let now = Instant::now();
        let since = if now >= b.last { (now - b.last).as_secs_f64() } else { -(b.last - now).as_secs_f64() } - self.cfg.audio_offset_ms as f64 / 1000.0;
        let target = (since * b.bpm as f64 / 60.0).rem_euclid(1.0);
        let cur = (self.beat / mult as f64).rem_euclid(1.0);
        let mut e = target - cur;
        if e > 0.5 {
            e -= 1.0;
        } else if e < -0.5 {
            e += 1.0;
        }
        // soft (about a quarter second), never backwards
        let step = dt as f64 * self.s.bpm as f64 / 60.0;
        let corr = (e * mult as f64 * (1.0 - (-(dt as f64) * 4.0).exp())).max(-0.8 * step);
        self.beat += corr;
    }

    // ------------------------------------------------------------------ frame

    fn render(&mut self, gl: &std::sync::Arc<glow::Context>) {
        // MIDI first: a pad pressed before this frame is already in it
        if let Some(mut m) = self.midi.take() {
            m.poll(self);
            self.midi = Some(m);
        }
        // MCP tool calls (they may read frames: the renderer is there from the second frame on)
        self.mcp_poll(gl);
        let (w, h) = (self.s.output.width as i32, self.s.output.height as i32);
        if self.r.is_none() {
            use glow::HasContext;
            let (vendor, renderer) = unsafe { (gl.get_parameter_string(glow::VENDOR), gl.get_parameter_string(glow::RENDERER)) };
            eprintln!("gpu: {renderer} ({vendor})");
            self.set_status(format!("gpu: {renderer}"));
            self.gpu_name = renderer;
        }
        let fps = self.s.output.fps.clamp(1, 240);
        let r = self.r.get_or_insert_with(|| Renderer::new(gl, w, h));
        r.resize(gl, w, h);
        r.set_ndi(self.s.output.ndi_enabled, &self.s.output.ndi_name, &self.s.output.ndi_lib_dir, fps as i32);
        self.output_aspect = w as f32 / h as f32;

        // output frame rate: video (instances, mixer, output, NDI) is rendered at the chosen fps,
        // the ui itself repaints at the display rate
        let now = Instant::now();
        let interval = std::time::Duration::from_secs_f64(1.0 / fps as f64);
        let due = self.next_video.unwrap_or(now);
        // up to half a frame early is fine: ui repaints come at the display rate, and the
        // average stays exact because `due` advances by exactly one interval per frame
        if now + interval / 2 < due {
            return;
        }
        // missed frames: later than one whole interval
        let late = now.saturating_duration_since(due);
        if late >= interval {
            self.frames_dropped += (late.as_secs_f64() / interval.as_secs_f64()) as u64;
            self.last_drop = Some(now);
        }
        self.frame_times.push_back(now);
        while self.frame_times.front().is_some_and(|t| now.duration_since(*t).as_secs_f32() > 1.0) {
            self.frame_times.pop_front();
        }
        // keep the average rate exact; resync after a stall
        self.next_video = Some(if now.duration_since(due) > interval * 2 { now + interval } else { due + interval });
        let dt = now.duration_since(self.last).as_secs_f32().min(0.1);
        self.last = now;
        self.video_frames += 1;
        let beat_prev = self.beat;
        self.beat += dt as f64 * self.s.bpm as f64 / 60.0;
        self.auto_bpm(dt);
        let r = self.r.as_mut().expect("the renderer was made above");

        // NDI discovery: start as soon as libndi can be loaded (retry every 5 s)
        if self.ndi_finder.is_none() && self.ndi_finder_try.is_none_or(|t| t.elapsed().as_secs() >= 5) {
            self.ndi_finder_try = Some(Instant::now());
            if let Ok(lib) = crate::ndi::lib(&self.s.output.ndi_lib_dir) {
                self.ndi_finder = Some(crate::ndi::NdiFinder::new(lib));
            }
        }

        // egui leaves blending on after painting the ui: our passes write their pixels as they are
        // (a generator with transparent parts would otherwise blend onto its own last frame)
        crate::gfx::reset_state(gl);
        // big previews (prepare detail, finder, shader editor) get a full size view over a checkerboard
        r.view_ids.clear();
        r.view_ids.extend(self.s.selected_instance);
        r.view_ids.push(crate::render::PREVIEW_ID);
        if self.tab == Tab::Shader {
            r.view_ids.push(crate::render::EDITOR_ID);
        }
        // ---- 1. live instances (main mix), each with its own clock
        let now_beat = self.beat;
        let bpm = self.s.bpm;
        let live: Vec<u64> = self.s.layers.iter().filter_map(|l| l.instance).collect();
        let mut layer_tex = [None; NUM_LAYERS];
        for id in &live {
            let (idt, ibeat) = inst_clock(&mut self.inst_clock, *id, now, dt, beat_prev, now_beat);
            if let Some(inst) = self.s.slots.iter_mut().flatten().find(|i| i.id == *id) {
                let mut fc = FrameCtx { dt: idt, bpm, beat_prev: ibeat, beat_now: now_beat, rng: &mut self.rng };
                let tex = r.render_instance(gl, inst, &mut fc);
                for (li, l) in self.s.layers.iter().enumerate() {
                    if l.instance == Some(*id) {
                        layer_tex[li] = tex;
                    }
                }
            }
        }
        // recording: start / stop (asked by the REC button), errors end it
        match self.rec_request.take() {
            Some(true) if r.rec.is_none() => {
                let hap = self.cfg.rec_format == crate::state::RecFormat::Hap;
                let path = crate::record::new_file_name(&self.cfg.record_dir(), hap);
                match r.start_recording(gl, &path, fps, hap) {
                    Ok(()) => {
                        self.rec_size = (None, 0);
                        self.status = format!("recording to {}", path.display());
                        self.status_time = Instant::now();
                    }
                    Err(e) => {
                        self.status = e;
                        self.status_time = Instant::now();
                    }
                }
            }
            Some(false) => {
                if let Some(rec) = r.rec.as_ref() {
                    self.status = format!("recorded {}", rec.path.display());
                    self.status_time = Instant::now();
                }
                r.stop_recording(gl);
            }
            _ => {}
        }
        if let Some(e) = r.rec.as_ref().and_then(|x| x.error.clone()) {
            self.status = e;
            self.status_time = Instant::now();
            r.stop_recording(gl);
        }
        // GPU timing always runs (also with the meters hidden): the prepare priority needs it;
        // its cost is not measurable (every 8th frame)
        r.meter.enabled = true;
        // ---- 2. main mix: mixer, output effects, master, NDI, REC
        let mut fc = FrameCtx { dt, bpm, beat_prev, beat_now: now_beat, rng: &mut self.rng };
        // projection mapping: when on and its preset exists (the test grid also while the tab shows it)
        let o = &self.s.output;
        // (computed for the mapping tab's view also while it is off)
        let map = self.maps.get(&o.mapping).filter(|_| o.mapping_on || self.tab == Tab::Mapping).map(|m| crate::render::MapFrame {
            mapping: m,
            test_grid: self.map_test,
            screen: o.mapping_on,
            ndi: o.map_ndi,
            rec: o.map_rec,
        });
        r.render_output(gl, &mut self.s, layer_tex, &mut fc, map.as_ref());
        if self.cfg.meters {
            self.proc_stats.sample(gl);
        }

        // ---- 3. prepare work (selected non-live instance, finder preview, thumbnails): only after
        // the main mix, at a reduced rate that drops further when the main mix gets tight
        let main_ms = {
            let m = &r.meter;
            let ms = |k| m.ms(k).unwrap_or(0.0);
            let mut sum = ms(Key::Mixer) + ms(Key::Master) + ms(Key::Record);
            sum += self.s.output_effects.iter().filter(|e| e.active).map(|e| ms(Key::Fx(e.uid))).sum::<f32>();
            for inst in self.s.slots.iter().flatten().filter(|i| live.contains(&i.id)) {
                sum += ms(Key::Src(inst.id)) + inst.effects.iter().filter(|e| e.active).map(|e| ms(Key::Fx(e.uid))).sum::<f32>();
            }
            sum
        };
        let budget = 1000.0 / fps as f32;
        // a dropped frame counts only when our own GPU load is significant (on Wayland the
        // compositor alone can drop frames; pausing the preview would not help there)
        let drop_counts = self.last_drop.is_some_and(|t| t.elapsed().as_secs_f32() < 2.0) && r.meter.total_ms > budget * 0.5;
        let p = main_ms / budget;
        let mut want: u32 = if p < 0.6 { 2 } else if p < 0.8 { 4 } else if p < 0.95 { 8 } else { 0 };
        if drop_counts && want == 2 {
            want = 4;
        }
        // slower at once, faster again only after 2 s of calm (no flickering between rates)
        let slower = |a: u32, b: u32| if a == 0 { u32::MAX } else { a } > if b == 0 { u32::MAX } else { b };
        if slower(want, self.prepare_div) {
            self.prepare_div = want;
            self.prepare_div_since = Instant::now();
        } else if want != self.prepare_div && self.prepare_div_since.elapsed().as_secs_f32() > 2.0 {
            self.prepare_div = want;
            self.prepare_div_since = Instant::now();
        }
        self.main_ms = main_ms;
        // self-test comparison: the old behaviour (prepare every frame)
        if std::env::var_os("VIDEOPING_SELFTEST_NOPRIORITY").is_some() && self.selftest.is_some() {
            self.prepare_div = 1;
        }
        let div = self.prepare_div as u64;
        if div > 0 && self.video_frames.is_multiple_of(div) {
            let mut prep: Vec<u64> = vec![];
            if let Some(sel) = self.s.selected_instance.filter(|id| !live.contains(id)) {
                prep.push(sel);
            }
            // thumbnails of slots that never rendered: one at a time, only without pressure
            if div == 2 {
                if let Some(inst) = self.s.slots.iter().flatten().find(|i| {
                    !live.contains(&i.id) && !prep.contains(&i.id) && r.thumb(i.id).is_none() && r.player_error(i.id).is_none()
                }) {
                    prep.push(inst.id);
                }
            }
            for id in prep {
                if Some(id) == self.s.selected_instance {
                    self.prepare_renders += 1;
                }
                let (idt, ibeat) = inst_clock(&mut self.inst_clock, id, now, dt, beat_prev, now_beat);
                if let Some(inst) = self.s.slots.iter_mut().flatten().find(|i| i.id == id) {
                    let mut fc = FrameCtx { dt: idt, bpm, beat_prev: ibeat, beat_now: now_beat, rng: &mut self.rng };
                    r.render_instance(gl, inst, &mut fc);
                }
            }
            if let Some(pv) = self.preview.as_mut() {
                let (idt, ibeat) = inst_clock(&mut self.inst_clock, pv.id, now, dt, beat_prev, now_beat);
                let mut fc = FrameCtx { dt: idt, bpm, beat_prev: ibeat, beat_now: now_beat, rng: &mut self.rng };
                r.render_instance(gl, pv, &mut fc);
            }
            // the shader editor's preview: only while its tab is open
            if self.tab == Tab::Shader {
                if let Some(pv) = self.shed.inst.as_mut() {
                    let (idt, ibeat) = inst_clock(&mut self.inst_clock, pv.id, now, dt, beat_prev, now_beat);
                    let mut fc = FrameCtx { dt: idt, bpm, beat_prev: ibeat, beat_now: now_beat, rng: &mut self.rng };
                    r.render_instance(gl, pv, &mut fc);
                }
            }
            r.close_unused_cameras();
            crate::gfx::reset_state(gl);
        }

        // ---- 4. bake (prepare → clip): a copy of the instance, frame by frame at a fixed step, in
        // what is left of the frame budget after the main mix (at least a little, so it moves on)
        if let Some(id) = self.bake_request.take() {
            let name = self.s.find(id).map(|i| i.name.clone()).unwrap_or_default();
            if let Some(copy) = self.s.bake_copy(id) {
                let hap = self.cfg.rec_format == crate::state::RecFormat::Hap;
                let path = crate::record::bake_file_name(&self.cfg.record_dir(), &name, hap);
                let secs = self.cfg.bake_secs.clamp(1.0, 600.0);
                match r.start_bake(gl, copy, id, &path, fps, secs, bpm, now_beat, hap) {
                    Ok(()) => self.status = format!("baking {name}: {secs} s into {}", path.display()),
                    Err(e) => self.status = e,
                }
                self.status_time = Instant::now();
            }
        }
        if std::mem::take(&mut self.bake_cancel) {
            if let Some((path, h)) = r.cancel_bake(gl) {
                // the half file goes once the encoder let go of it
                std::thread::spawn(move || {
                    let _ = h.join();
                    let _ = std::fs::remove_file(&path);
                });
                self.status = "bake cancelled".to_string();
                self.status_time = Instant::now();
            }
        }
        if r.bake.is_some() {
            let left = (budget - main_ms) * if div == 0 { 0.25 } else { 0.5 };
            match r.bake_step(gl, &mut self.rng, left.max(2.0)) {
                Some(Ok(done)) => {
                    let slot = self.s.slot_of(done.from);
                    eprintln!("bake: {} ({} frames in {:.1} s)", done.path.display(), done.frames, done.secs);
                    if let Some(h) = done.finish {
                        self.bake_finishing.push((done.path, slot, h));
                    }
                }
                Some(Err(e)) => {
                    self.status = e;
                    self.status_time = Instant::now();
                }
                None => {}
            }
        }

        if self.last_gc.elapsed().as_secs() >= 2 {
            self.last_gc = Instant::now();
            r.gc(gl, &self.s);
            self.inst_clock.retain(|_, (t, _)| t.elapsed().as_secs() < 10);
        }

        // shader infos for the ui (labels, ranges)
        let mut paths: Vec<PathBuf> = vec![];
        for inst in self.s.slots.iter().flatten() {
            if let SourceKind::Generator { path, .. } = &inst.source {
                paths.push(path.clone());
            }
            paths.extend(inst.effects.iter().map(|e| e.path.clone()));
        }
        paths.extend(self.s.output_effects.iter().map(|e| e.path.clone()));
        if let Some(Instance { source: SourceKind::Generator { path, .. }, .. }) = &self.preview {
            paths.push(path.clone());
        }
        for p in paths {
            if let Some(info) = r.shader_info(gl, &p) {
                self.infos.insert(p, info.clone());
            }
        }
    }

    fn update_preview(&mut self, gl: &glow::Context) {
        let key = self.finder_sel.as_ref().map(|(p, k)| (p.clone(), if *k == FileKind::Effect { self.s.selected_instance } else { None }));
        if key == self.preview_key {
            return;
        }
        self.preview_key = key;
        if let Some(r) = self.r.as_mut() {
            r.drop_instance(gl, PREVIEW_ID);
        }
        self.preview = None;
        let Some((path, kind)) = self.finder_sel.clone() else { return };
        let inst = match kind {
            FileKind::Effect => {
                // preview an effect on the selected instance
                let base = self.s.selected_instance.and_then(|id| self.s.find(id)).cloned();
                let fx = self.new_effect(&path);
                match (base, fx) {
                    (Some(mut b), Some(fx)) => {
                        b.effects.push(fx);
                        Some(b)
                    }
                    _ => None,
                }
            }
            k => self.new_instance_from_file(&path, &k),
        };
        self.preview = inst.map(|mut i| {
            i.id = PREVIEW_ID;
            i
        });
    }

    fn autosave(&mut self) {
        if self.last_autosave.elapsed().as_secs() < 2 {
            return;
        }
        self.last_autosave = Instant::now();
        if let Ok(txt) = serde_json::to_string(&self.s) {
            if txt != self.last_saved {
                match save_session(&self.s, &self.autosave_path) {
                    Ok(_) => self.last_saved = txt,
                    Err(e) => self.set_status(format!("autosave failed: {e}")),
                }
            }
        }
    }

    // --------------------------------------------------------------------- ui

    /// Replace the whole session (load / new): drops all instance gpu state and the preview.
    fn replace_session(&mut self, s: Session, gl: &glow::Context) {
        self.s = s;
        if let Some(r) = self.r.as_mut() {
            r.drop_all_instances(gl);
        }
        self.preview = None;
        self.preview_key = None;
    }

    /// "new": clear all content, keep the setup (finder folders and favorites, output options).
    fn new_session(&mut self, gl: &glow::Context) {
        let mut s = Session::default();
        s.finder_roots = self.s.finder_roots.clone();
        s.finder_favs = self.s.finder_favs.clone();
        s.finder_cat = self.s.finder_cat.clone();
        s.finder_open = self.s.finder_open.clone();
        s.output = self.s.output.clone();
        self.replace_session(s, gl);
        self.set_status("new session");
    }

    /// Confirmation dialog for "new".
    /// The × of the main window (or Alt+F4): ask first. The self-test closes without asking
    /// (VIDEOPING_SELFTEST_QUIT tests the question).
    fn guard_quit(&mut self, ctx: &egui::Context) {
        let guarded = self.selftest.is_none() || std::env::var_os("VIDEOPING_SELFTEST_QUIT").is_some();
        if guarded && !self.quit_ok && ctx.input(|i| i.viewport().close_requested()) {
            ctx.send_viewport_cmd(egui::ViewportCommand::CancelClose);
            self.confirm_quit = true;
        }
        if !self.confirm_quit {
            return;
        }
        let rec = self.r.as_ref().is_some_and(|r| r.rec.is_some());
        let ndi = self.s.output.ndi_enabled;
        let window = self.s.output.window_open;
        let editor = self.shed.dirty();
        let mut quit = false;
        let mut cancel = false;
        let resp = dialog(ctx, "confirm_quit").show(ctx, |ui| {
            ui.set_width(340.0);
            ui.label(egui::RichText::new("quit videoping?").strong());
            ui.add_space(4.0);
            if window || ndi {
                ui.label(format!("the output stops{}{}.", if window { ": the output window closes" } else { "" }, if ndi { if window { ", NDI ends" } else { ": NDI ends" } } else { "" }));
            }
            if rec {
                ui.label(egui::RichText::new("a recording is running: it is finished and saved.").color(widgets::gray(235)));
            }
            if editor {
                ui.label(egui::RichText::new(format!("the shader editor has unsaved changes ({}): they are lost.", self.shed.name())).color(widgets::gray(235)));
            }
            ui.label(egui::RichText::new("the session is saved by itself and comes back at the next start.").weak());
            ui.add_space(8.0);
            ui.horizontal(|ui| {
                if widgets::choice(ui, true, "quit").clicked() {
                    quit = true;
                }
                if widgets::btn(ui, "cancel").clicked() {
                    cancel = true;
                }
            });
        });
        if quit {
            self.confirm_quit = false;
            self.quit_ok = true;
            ctx.send_viewport_cmd(egui::ViewportCommand::Close);
        } else if cancel || resp.should_close() {
            self.confirm_quit = false;
        }
    }

    fn confirm_new_dialog(&mut self, ctx: &egui::Context, gl: &glow::Context) {
        if !self.confirm_new {
            return;
        }
        let mut clear = false;
        let mut cancel = false;
        let resp = dialog(ctx, "confirm_new").show(ctx, |ui| {
            ui.set_width(320.0);
            ui.label(egui::RichText::new("start a new session?").strong());
            ui.add_space(4.0);
            ui.label("clears the prepare grid, mixer, effects, output effects, bpm and master.");
            ui.label(egui::RichText::new("kept: finder folders and output options. unsaved changes are lost.").weak());
            ui.add_space(8.0);
            ui.horizontal(|ui| {
                let r = widgets::choice(ui, true, "clear everything");
                if let Some(t) = self.selftest.as_mut() {
                    t.clear_btn = Some(r.rect.center());
                }
                if r.clicked() {
                    clear = true;
                }
                if widgets::btn(ui, "cancel").clicked() {
                    cancel = true;
                }
            });
        });
        if clear {
            self.new_session(gl);
            self.confirm_new = false;
        } else if cancel || resp.should_close() {
            self.confirm_new = false;
        }
    }

    fn top_bar(&mut self, ui: &mut Ui, gl: &glow::Context) {
        ui.horizontal(|ui| {
            ui.label(egui::RichText::new("videoping").strong().color(ACCENT));
            ui.label(egui::RichText::new(env!("CARGO_PKG_VERSION")).weak().small())
                .on_hover_text(concat!("videoping ", env!("CARGO_PKG_VERSION"), " (early alpha)\nGPL 3.0 or later; the shaders: CC BY-NC-SA 4.0"));
            ui.separator();
            // the tabs by use: what is played in a show, then (apart) what is set up before it
            for (t, name, tip) in [
                (Tab::Live, "live", "the show: prepare, layers, output"),
                (Tab::Shader, "shader editor", "write and change shaders while they run"),
                (Tab::Ai, "ai", "an assistant that plays videoping with you"),
            ] {
                if widgets::choice(ui, self.tab == t, name).on_hover_text(tip).clicked() {
                    self.tab = t;
                }
            }
            ui.separator();
            for (t, name, tip) in [
                (Tab::Mapping, "projection mapping", "setup: slices and masks onto the stage"),
                (Tab::Midi, "midi mapping", "setup: controllers and their profiles"),
                (Tab::Config, "config", "setup: output, folders, recording, audio, MCP, ai connection"),
            ] {
                if widgets::choice(ui, self.tab == t, name).on_hover_text(tip).clicked() {
                    self.tab = t;
                }
            }
            ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                // the online manual, at the chapter of the tab you are in
                let chapter = match self.tab {
                    Tab::Live => "screen",
                    Tab::Mapping => "projmap",
                    Tab::Shader => "editor",
                    Tab::Midi => "mapping",
                    Tab::Ai => "aitab",
                    Tab::Config => "config",
                };
                let url = format!("{MANUAL_URL}#{chapter}");
                if widgets::btn(ui, "help").on_hover_text(format!("open the manual in the browser\n{url}")).clicked() {
                    ui.ctx().open_url(egui::OpenUrl::new_tab(url));
                }
                ui.separator();
                // undo / redo of the open tab
                let labels = self.undo_labels();
                let (u, r) = labels.clone().unwrap_or((None, None));
                let tip = |word: &str, l: &Option<String>, key: &str| match (&labels, l) {
                    (None, _) => format!("{word}: this tab has its own (shader editor: Ctrl+Z in the text; ai: the undo next to each change; config: changes are not undone)"),
                    (Some(_), Some(l)) => format!("{word}: {l}  ({key})"),
                    (Some(_), None) => format!("nothing to {word} in this tab  ({key})"),
                };
                if ui.add_enabled(r.is_some(), egui::Button::new(egui::RichText::new("↷").size(widgets::BTN_TEXT)).min_size(widgets::BTN)).on_hover_text(tip("redo", &r, "Ctrl+Shift+Z")).on_disabled_hover_text(tip("redo", &r, "Ctrl+Shift+Z")).clicked() {
                    self.undo_redo(true);
                }
                if ui.add_enabled(u.is_some(), egui::Button::new(egui::RichText::new("↶").size(widgets::BTN_TEXT)).min_size(widgets::BTN)).on_hover_text(tip("undo", &u, "Ctrl+Z")).on_disabled_hover_text(tip("undo", &u, "Ctrl+Z")).clicked() {
                    self.undo_redo(false);
                }
                ui.separator();
                if widgets::btn(ui, "load").clicked() {
                    let p = PathBuf::from(self.file_path.trim());
                    match load_session(&p) {
                        Ok(s) => {
                            self.replace_session(s, gl);
                            self.set_status(format!("loaded {}", p.display()));
                        }
                        Err(e) => self.set_status(e),
                    }
                }
                if widgets::btn(ui, "save").clicked() {
                    let p = PathBuf::from(self.file_path.trim());
                    match save_session(&self.s, &p) {
                        Ok(_) => self.set_status(format!("saved {}", p.display())),
                        Err(e) => self.set_status(e),
                    }
                }
                if widgets::btn(ui, "new").on_hover_text("clear everything (asks first)").clicked() {
                    self.confirm_new = true;
                }
                ui.add(egui::TextEdit::singleline(&mut self.file_path).desired_width(260.0));
                ui.separator();
                self.fps_counter(ui);
                ui.separator();
                if self.cfg.meters {
                    self.usage_total(ui);
                    ui.separator();
                }
                if self.status_time.elapsed().as_secs() < 8 {
                    // only the space that is left (a long path must not run over the tabs)
                    ui.add(egui::Label::new(egui::RichText::new(&self.status).weak()).truncate()).on_hover_text(&self.status);
                }
            });
        });
    }

    /// Output frame rate: measured (last second) / target, plus dropped frames.
    /// Grey when on target; bright with ⚠ when below or a frame was missed in the last 2 s
    /// (no color: colors are reserved for the layers).
    fn fps_counter(&mut self, ui: &mut Ui) {
        let target = self.s.output.fps.clamp(1, 240);
        let measured = self.frame_times.len() as u32;
        let warming_up = self.frame_times.front().is_none_or(|t| t.elapsed().as_secs_f32() < 0.9);
        let recent_drop = self.last_drop.is_some_and(|t| t.elapsed().as_secs_f32() < 2.0);
        let low = !warming_up && (measured as f32) < target as f32 * 0.95;
        let bad = low || recent_drop;
        let txt = format!("{}{measured:>3} / {target} fps", if bad { "⚠ " } else { "" });
        let rich = egui::RichText::new(txt).monospace().size(widgets::BTN_TEXT);
        let rich = if bad { rich.strong().color(Color32::WHITE) } else { rich.color(widgets::gray(150)) };
        ui.label(rich).on_hover_text(format!(
            "output frame rate: measured over the last second / target\nframes dropped since start: {}\n\
             on Wayland the compositor can limit this below the target (see install.md)",
            self.frames_dropped
        ));
    }

    // ------------------------------------------------------------ control registry
    // MIDI, MCP (and later OSC) control videoping through these, see control.rs

    fn control_ext(&self) -> crate::control::Ext {
        crate::control::Ext { recording: self.r.as_ref().is_some_and(|r| r.rec.is_some()) }
    }

    /// Every address that exists right now.
    pub fn control_list(&self) -> Vec<crate::control::Desc> {
        crate::control::list(&self.s, &self.infos)
    }

    pub fn control_get(&self, addr: &str) -> Option<crate::control::Value> {
        crate::control::get(&self.s, &self.infos, self.control_ext(), addr)
    }

    /// Set an address; tap and record go through the app like the buttons.
    pub fn control_set(&mut self, addr: &str, value: &crate::control::Value) -> Result<(), String> {
        match crate::control::set(&mut self.s, &self.infos, addr, value)? {
            crate::control::Effect::None => {}
            crate::control::Effect::Tap => self.tap(),
            crate::control::Effect::BarOne => self.bar_one(),
            crate::control::Effect::Record(on) => {
                if on != self.control_ext().recording {
                    self.rec_request = Some(on);
                }
            }
        }
        Ok(())
    }

    /// Addresses whose value changed since the last call (also by mouse): LED feedback, MCP.
    pub fn control_changes(&mut self) -> Vec<(String, crate::control::Value)> {
        let now = crate::control::snapshot(&self.s, &self.infos, self.control_ext());
        let ch = crate::control::changes(&self.control_snap, &now);
        self.control_snap = now;
        ch
    }

    /// "/page/slot/9/..." -> the absolute "/slot/N/..." for the page shown (other addresses as they are)
    pub fn page_slot_resolve(&self, addr: &str) -> String {
        crate::control::resolve(&self.s, addr)
    }

    /// min / max of a range address
    pub fn control_range(&self, addr: &str) -> Option<(f32, f32)> {
        crate::control::range(&self.s, &self.infos, addr)
    }

    /// Frame budget in ms at the output frame rate.
    fn budget_ms(&self) -> f32 {
        1000.0 / self.s.output.fps.clamp(1, 240) as f32
    }

    /// Total resource use next to the fps counter: GPU ms per frame, own VRAM, process CPU / RAM.
    fn usage_total(&self, ui: &mut Ui) {
        let Some(r) = self.r.as_ref() else { return };
        let budget = self.budget_ms();
        let gpu = r.meter.total_ms;
        let vram = r.vram_total();
        let p = &self.proc_stats;
        let txt = format!("GPU {:.1} ms · VRAM {} · CPU {:.0} %", gpu, meter::mb(vram), p.cpu_percent);
        let mut tip = format!(
            "GPU: {gpu:.1} ms per frame ({:.0} % of the {budget:.1} ms frame budget)\n\
             VRAM: {} allocated by videoping (frame buffers)\n\
             CPU: {:.0} % of one core ({} cores), mostly video decoding\n\
             RAM: {}",
            gpu / budget * 100.0,
            meter::mb(vram),
            p.cpu_percent,
            p.cores,
            meter::mb(p.rss_bytes),
        );
        if let Some((used, total)) = p.gpu_mem {
            tip.push_str(&format!("\nGPU memory (all programs): {} of {}", meter::mb(used), meter::mb(total)));
        }
        ui.label(egui::RichText::new(txt).monospace().size(widgets::BTN_TEXT).color(widgets::gray(150))).on_hover_text(tip);
    }

    /// Level 1..3 and tooltip of an instance (source + its active effects), None when it is not rendered.
    fn inst_usage(&self, inst: &Instance) -> Option<(u8, String)> {
        if !self.cfg.meters {
            return None;
        }
        let r = self.r.as_ref()?;
        let budget = self.budget_ms();
        let src_ms = r.meter.ms(Key::Src(inst.id))?;
        let fx: Vec<(f32, u64)> = inst
            .effects
            .iter()
            .filter(|e| e.active)
            .map(|e| (r.meter.ms(Key::Fx(e.uid)).unwrap_or(0.0), r.vram_fx(e.uid)))
            .collect();
        let ms = src_ms + fx.iter().map(|f| f.0).sum::<f32>();
        let vram = r.vram_inst(inst.id) + fx.iter().map(|f| f.1).sum::<u64>();
        let mut level = meter::gpu_level(ms, budget).max(meter::vram_level(vram));
        let mut tip = format!(
            "GPU {ms:.2} ms ({:.0} % of {budget:.1} ms), source {src_ms:.2} ms + {} effects\nVRAM {}",
            ms / budget * 100.0,
            fx.len(),
            meter::mb(vram)
        );
        if let Some(d) = r.decode_info(inst.id) {
            level = level.max(d.level());
            tip.push_str(&format!(
                "\ndecoding: {} ({}), {}x{} {:.0} fps",
                if d.decoder.is_empty() { "?" } else { &d.decoder },
                if d.hardware { "hardware" } else { "software, CPU" },
                d.w,
                d.h,
                d.fps
            ));
            if d.expected() > 0.0 {
                tip.push_str(&format!(", delivers {:.0} of {:.0} fps", d.delivered, d.expected()));
            }
            if d.behind() {
                tip.push_str("\n⚠ decoder does not keep up");
            }
        }
        Some((level, tip))
    }

    fn rescan_finder(&mut self) {
        let (f, dirs) = scan_with_dirs(&self.s.finder_roots);
        self.finder = f;
        self.finder_watch = (self.s.finder_roots.clone(), dirs);
        self.finder_checked = Instant::now();
    }

    /// Every 2 s: rescan when a finder folder changed on disk (new recording, copied files) or
    /// the folders themselves changed (loaded session). Only stats the known directories.
    fn watch_finder(&mut self) {
        if self.finder_checked.elapsed().as_secs() < 2 {
            return;
        }
        self.finder_checked = Instant::now();
        let changed = self.finder_watch.0 != self.s.finder_roots || self.finder_watch.1.iter().any(|(d, t)| mtime(d) != *t);
        if changed {
            self.rescan_finder();
        }
    }

    fn col_finder(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        self.watch_finder();
        // finder preview
        let w = ui.available_width();
        let (rect, _) = ui.allocate_exact_size(vec2(w, w / self.output_aspect), Sense::hover());
        let tex = self.r.as_ref().and_then(|r| r.view_of(PREVIEW_ID));
        let id = self.tex_id(frame, tex);
        paint_tex(ui, rect, id, self.output_aspect);
        if self.preview.is_none() {
            let msg = match &self.finder_sel {
                Some((_, FileKind::Effect)) => "select an instance in prepare to preview this effect",
                _ => "click something in the finder",
            };
            ui.painter().text(rect.center(), egui::Align2::CENTER_CENTER, msg, egui::FontId::proportional(11.0), widgets::gray(160));
        }
        // stop the preview: × top right like everywhere else (also: click the previewed file again)
        if self.finder_sel.is_some() {
            let br = Rect::from_min_size(rect.right_top() + vec2(-22.0, 4.0), vec2(18.0, 18.0));
            let r = ui.interact(br, ui.scope_id().with("preview_stop"), Sense::click()).on_hover_text("stop the preview (or click the file again)");
            ui.painter().rect_filled(br, 3.0, Color32::from_black_alpha(if r.hovered() { 220 } else { 150 }));
            ui.painter().text(br.center(), egui::Align2::CENTER_CENTER, "×", egui::FontId::proportional(14.0), if r.hovered() { Color32::RED } else { widgets::gray(160) });
            if r.clicked() {
                self.finder_sel = None;
            }
        }
        ui.add_space(4.0);
        ui.horizontal(|ui| {
            let r = ui.add(egui::TextEdit::singleline(&mut self.finder_search).hint_text("search all").desired_width(field_width(ui, widgets::BTN.x)));
            // Esc clears the search (the field gives up the focus on Esc)
            if (r.has_focus() || r.lost_focus()) && ui.input(|i| i.key_pressed(egui::Key::Escape)) {
                self.finder_search.clear();
            }
            if widgets::btn(ui, "↻").on_hover_text("rescan the finder folders (which folders: config tab → finder)").clicked() {
                self.rescan_finder();
            }
        });
        ui.separator();
        let action = self.finder_list(ui);
        if let Some((p, k, dbl)) = action {
            // a click on the file that is previewed stops the preview
            if !dbl && self.finder_sel.as_ref().is_some_and(|s| s.0 == p) {
                self.finder_sel = None;
                return;
            }
            if dbl {
                // into the grid: the finder preview stops (it is in the grid now)
                self.finder_sel = None;
                self.add_file_to_slot(&p, &k, None);
            } else {
                self.finder_sel = Some((p.clone(), k.clone()));
            }
        }
    }

    /// The finder list as an accordion: the four category headers stay visible, the open one
    /// fills the rest with its own scroll (each keeps its scroll position). Returns a click:
    /// (path, kind, double-click).
    fn finder_list(&mut self, ui: &mut Ui) -> Option<(PathBuf, FileKind, bool)> {
        let search = self.finder_search.trim().to_lowercase();
        let hit = |name: &str| search.is_empty() || name.to_lowercase().contains(&search);
        let ndi: Vec<String> = self.ndi_finder.as_ref().map(|f| f.sources()).unwrap_or_default();
        let cams: Vec<String> = self.cam_mon.as_mut().map(|m| m.devices().iter().map(|d| d.name.clone()).collect()).unwrap_or_default();
        let count = |k: &FileKind| -> usize {
            match k {
                FileKind::Ndi => ndi.iter().filter(|n| hit(n)).count() + cams.iter().filter(|c| hit(c)).count(),
                // its own search (network): the results so far
                FileKind::Videopong => self.vp.results.len(),
                k => self.finder.iter().filter(|e| &e.kind == k && hit(&e.name)).count(),
            }
        };
        let counts: Vec<usize> = FINDER_CATS.iter().map(|(_, k)| count(k)).collect();
        // a new search: show a category that has hits
        if search != self.finder_last_search {
            self.finder_last_search = search.clone();
            let open = FINDER_CATS.iter().position(|(t, _)| self.s.finder_cat.as_deref() == Some(*t));
            if !search.is_empty() && open.is_none_or(|o| counts[o] == 0) {
                if let Some(c) = counts.iter().enumerate().position(|(i, n)| *n > 0 && FINDER_CATS[i].1 != FileKind::Videopong) {
                    self.s.finder_cat = Some(FINDER_CATS[c].0.into());
                }
            }
        }
        let mut action = None;
        let header_h = 20.0;
        let gap = ui.spacing().item_spacing.y;
        for (ci, (title, kind)) in FINDER_CATS.iter().enumerate() {
            let open = self.s.finder_cat.as_deref() == Some(*title);
            let (rect, resp) = ui.allocate_exact_size(vec2(ui.available_width(), header_h), Sense::click());
            resp.widget_info(|| egui::WidgetInfo::labeled(egui::Role::Button, true, *title));
            let bg = if open { widgets::gray(48) } else if resp.hovered() { widgets::gray(40) } else { widgets::gray(32) };
            ui.painter().rect_filled(rect, 2.0, bg);
            let txt = format!("{} {title}", if open { "▾" } else { "▸" });
            let fg = if open { widgets::gray(230) } else { widgets::gray(180) };
            ui.painter().text(rect.left_center() + vec2(6.0, 0.0), egui::Align2::LEFT_CENTER, txt, egui::FontId::proportional(13.0), fg);
            // the number of files, or of hits while searching (accent = hits there)
            let n = counts[ci];
            let nc = if !search.is_empty() && n > 0 { ACCENT } else { widgets::gray(135) };
            ui.painter().text(rect.right_center() - vec2(6.0, 0.0), egui::Align2::RIGHT_CENTER, n.to_string(), egui::FontId::monospace(11.0), nc);
            if resp.clicked() {
                // the open one closes again (all closed = only the headers)
                self.s.finder_cat = if open { None } else { Some(title.to_string()) };
            }
            if !open {
                continue;
            }
            // the open category: all the height the headers below leave
            let below = (FINDER_CATS.len() - ci - 1) as f32 * (header_h + gap);
            let h = (ui.available_height() - below - gap).max(40.0);
            egui::ScrollArea::vertical().id_salt(("finder", ci)).max_height(h).auto_shrink([false, false]).show(ui, |ui| {
                if *kind == FileKind::Ndi {
                    self.finder_ndi(ui, &ndi, &search, &mut action);
                } else if *kind == FileKind::Videopong {
                    self.finder_videopong(ui, &mut action);
                } else {
                    self.finder_files(ui, kind, &search, &mut action);
                }
            });
        }
        action
    }

    /// One category of files: favorites on top, then the folders (collapsible when there are
    /// several; a folder with one file shows it without a header).
    fn finder_files(&mut self, ui: &mut Ui, kind: &FileKind, search: &str, action: &mut Option<(PathBuf, FileKind, bool)>) {
        let all = std::mem::take(&mut self.finder);
        let items: Vec<&FinderEntry> = all.iter().filter(|e| &e.kind == kind && (search.is_empty() || e.name.to_lowercase().contains(search))).collect();
        let mut fav_toggle: Option<PathBuf> = None;
        if items.is_empty() {
            ui.label(egui::RichText::new(if search.is_empty() { "nothing in the finder folders (add folders: config tab → finder)" } else { "no hits" }).weak());
        }
        let favs: Vec<&FinderEntry> = items.iter().copied().filter(|e| self.s.finder_favs.contains(&e.path)).collect();
        if !favs.is_empty() {
            ui.label(egui::RichText::new("★ favorites").weak().size(widgets::BTN_TEXT));
            for e in &favs {
                self.finder_row(ui, e, action, &mut fav_toggle);
            }
            ui.add_space(4.0);
        }
        let groups = finder_groups(&items);
        let many = groups.len() > 1;
        for (g, idx) in &groups {
            if !many || idx.len() == 1 {
                for i in idx {
                    self.finder_row(ui, items[*i], action, &mut fav_toggle);
                }
                continue;
            }
            // folder header: open by default when there are few folders; always open while searching
            let key = format!("{kind:?}|{g}");
            let open = !search.is_empty() || *self.s.finder_open.get(&key).unwrap_or(&(groups.len() <= 3));
            let label = format!("{} {g}  ", if open { "▾" } else { "▸" });
            let mut job = egui::text::LayoutJob::default();
            job.append(&label, 0.0, egui::TextFormat { font_id: egui::FontId::proportional(widgets::BTN_TEXT), color: widgets::gray(170), ..Default::default() });
            job.append(&idx.len().to_string(), 0.0, egui::TextFormat { font_id: egui::FontId::monospace(10.0), color: widgets::gray(130), ..Default::default() });
            let r = ui.add(egui::Button::new(job).frame(false)).on_hover_text(format!("{} files in {g}", idx.len()));
            if r.clicked() && search.is_empty() {
                self.s.finder_open.insert(key, !open);
            }
            if open {
                ui.indent(("fg", g), |ui| {
                    for i in idx {
                        self.finder_row(ui, items[*i], action, &mut fav_toggle);
                    }
                });
            }
        }
        drop(items);
        self.finder = all;
        if let Some(p) = fav_toggle {
            if let Some(i) = self.s.finder_favs.iter().position(|f| *f == p) {
                self.s.finder_favs.remove(i);
            } else {
                self.s.finder_favs.push(p);
            }
        }
    }

    /// A file: ★ (favorite; shown on hover), the name (click = preview, double-click = add,
    /// drag = onto a slot / effect stack).
    fn finder_row(&mut self, ui: &mut Ui, e: &FinderEntry, action: &mut Option<(PathBuf, FileKind, bool)>, fav_toggle: &mut Option<PathBuf>) {
        let fav = self.s.finder_favs.contains(&e.path);
        let selected = self.finder_sel.as_ref().is_some_and(|s| s.0 == e.path);
        // shaders: their description on hover
        let doc = if e.kind == FileKind::Clip { None } else { self.docs.get(&e.path) };
        let text = e.name.clone();
        let tip = match &doc {
            Some(d) if !d.summary.is_empty() => format!("{}\n\n{}", d.summary, e.path.display()),
            _ => e.path.display().to_string(),
        };
        // FOOTPRINT: the meter's bars, greyed (expected, not measured)
        let footprint = doc.as_ref().and_then(|d| d.footprint);
        let tip = match footprint {
            Some(f) => format!("{tip}\n\nfootprint {}", crate::shader_doc::FOOTPRINT_MEANING[f as usize - 1]),
            None => tip,
        };
        ui.horizontal(|ui| {
            ui.spacing_mut().item_spacing.x = 2.0;
            let (star, star_r) = ui.allocate_exact_size(vec2(14.0, ui.spacing().interact_size.y), Sense::click());
            let r = ui
                .add(egui::Button::selectable(selected, text))
                .interact(Sense::click_and_drag())
                .on_hover_ui(|ui| {
                    ui.set_max_width(360.0);
                    ui.label(tip);
                });
            let row_hover = star_r.hovered() || r.hovered();
            if fav || row_hover {
                let c = if fav { ACCENT } else if star_r.hovered() { widgets::gray(200) } else { widgets::gray(90) };
                ui.painter().text(star.center(), egui::Align2::CENTER_CENTER, if fav { "★" } else { "☆" }, egui::FontId::proportional(12.0), c);
            }
            if star_r.on_hover_text(if fav { "remove from favorites" } else { "favorite: pinned on top" }).clicked() {
                *fav_toggle = Some(e.path.clone());
            }
            if let Some(f) = footprint {
                widgets::footprint(ui, f, &format!("footprint (expected, from the shader): {}\nthe meter on an effect shows what it really takes", crate::shader_doc::FOOTPRINT_MEANING[f as usize - 1]));
            }
            r.dnd_set_drag_payload(Drag::File(e.path.clone(), e.kind.clone()));
            if r.double_clicked() {
                *action = Some((e.path.clone(), e.kind.clone(), true));
            } else if r.clicked() {
                *action = Some((e.path.clone(), e.kind.clone(), false));
            }
            if e.kind != FileKind::Clip {
                r.context_menu(|ui| {
                    if ui.button("✎ edit in the shader editor").clicked() {
                        self.edit_request = Some(e.path.clone());
                        ui.close();
                    }
                });
            }
        });
    }

    /// Use a videopong clip: at once when downloaded, else after the download.
    fn vp_use(&mut self, c: &crate::videopong::Clip, after: crate::videopong::After) {
        match self.vp.fetch(c, after) {
            Some(path) => self.vp_apply(path, after),
            None => self.set_status(format!("videopong: downloading \"{}\" …", c.title)),
        }
    }

    fn vp_apply(&mut self, path: PathBuf, after: crate::videopong::After) {
        use crate::videopong::After;
        // the download folder joins the finder folders (the clips are then also under "clips")
        let dir = crate::videopong::clip_dir();
        if !self.s.finder_roots.contains(&dir) {
            self.s.finder_roots.push(dir);
            self.rescan_finder();
        }
        match after {
            After::Preview => self.finder_sel = Some((path, FileKind::Clip)),
            After::FirstFree => {
                self.finder_sel = None;
                self.add_file_to_slot(&path, &FileKind::Clip, None);
            }
            After::Slot(s) => {
                self.finder_sel = None;
                let free = self.s.slots.get(s).is_some_and(|x| x.is_none());
                self.add_file_to_slot(&path, &FileKind::Clip, if free { Some(s) } else { None });
            }
        }
    }

    /// Once per frame: the favorites of the shaders /fav/N can reach (output effects, what plays in the
    /// selected layer) into their infos, so the control registry sees stars set a moment ago (and ones
    /// kept in the config). Favorites::get looks at a file at most once a second.
    fn sync_fav_infos(&mut self) {
        let mut paths: Vec<PathBuf> = self.s.output_effects.iter().map(|f| f.path.clone()).collect();
        let li = self.s.selected_layer.min(NUM_LAYERS - 1);
        if let Some(inst) = self.s.layers[li].instance.and_then(|id| self.s.find(id)) {
            if let SourceKind::Generator { path, .. } = &inst.source {
                paths.push(path.clone());
            }
            paths.extend(inst.effects.iter().map(|f| f.path.clone()));
        }
        for p in paths {
            let favs = self.favs.get(&p);
            if let Some(info) = self.infos.get_mut(&p) {
                if info.favorites != favs {
                    info.favorites = favs;
                }
            }
        }
    }

    /// Once per frame: a window capture picked in the finder becomes an instance in the first free
    /// slot (selected, its page shown); cancelled or failed: the status line says so.
    /// The audio input follows the general config: opened when on, closed when off, reopened when
    /// the device changes; gain and channel are changed while it runs. After an error (unplugged,
    /// refused) it is tried again every 3 s.
    fn audio_sync(&mut self) {
        let c = &self.cfg;
        if !c.audio_on {
            self.audio = None;
            self.audio_err = None;
            return;
        }
        if self.audio.as_ref().is_some_and(|a| a.key != c.audio_device || a.error.is_some()) {
            if let Some(e) = self.audio.take().and_then(|mut a| a.error.take()) {
                self.audio_err = Some((e, Instant::now()));
            }
        }
        if self.audio.is_none() && self.audio_err.as_ref().is_none_or(|(_, t)| t.elapsed() > std::time::Duration::from_secs(3)) {
            match crate::audio::Input::open(&c.audio_device, c.audio_channel, c.audio_gain_db) {
                Ok(a) => {
                    self.audio = Some(a);
                    self.audio_err = None;
                }
                Err(e) => self.audio_err = Some((e, Instant::now())),
            }
        }
        if let Some(a) = self.audio.as_mut() {
            a.set_gain_db(c.audio_gain_db);
            a.set_channel(c.audio_channel);
            a.poll();
            // the level bar: jumps up, falls back by 20 dB per second
            let p = a.take_peak();
            let dt = self.audio_peak.2.elapsed().as_secs_f32().min(0.5);
            self.audio_peak.2 = Instant::now();
            let fallen = self.audio_peak.0 * crate::audio::db_to_gain(-20.0 * dt);
            self.audio_peak.0 = p.max(fallen);
            if p >= 0.999 {
                self.audio_peak.1 = Some(Instant::now());
            }
        } else {
            self.audio_peak = (0.0, None, Instant::now());
        }
    }

    /// The bpm for the MCP / ai state: the number, and what auto bpm does.
    pub(crate) fn bpm_text(&self) -> String {
        let auto = if !self.s.bpm_auto {
            String::new()
        } else if !self.auto_active() {
            " (auto bpm on, but the audio input is off)".into()
        } else {
            match self.audio.as_ref().and_then(|a| a.beat()) {
                Some(b) if b.locked => format!(
                    " (auto: hears {:.1} bpm{}, sure {:.0} %, beat {} of 4)",
                    b.bpm,
                    if self.s.bpm_auto_mult != 1.0 { format!(" × {}", self.s.bpm_auto_mult) } else { String::new() },
                    b.confidence * 100.0,
                    (self.beat.rem_euclid(4.0)).floor() as u32 + 1
                ),
                _ => " (auto: listening)".into(),
            }
        };
        format!("{}{auto}", self.s.bpm)
    }

    /// The audio input in one line (MCP / ai state, self-test).
    pub(crate) fn audio_text(&self) -> String {
        if !self.cfg.audio_on {
            return "audio input: off".into();
        }
        let dev = if self.cfg.audio_device.is_empty() { "system default" } else { self.cfg.audio_device.as_str() };
        match (&self.audio, &self.audio_err) {
            (Some(a), _) => {
                let st = a.stats();
                let fmt = st.format.map(|(r, c, b)| format!("{r} Hz, {c} ch, blocks of {b:.0} ms")).unwrap_or("starting".into());
                format!(
                    "audio input: on ({dev}; {fmt}); level {:.0} dB peak, {:.0} dB rms; CPU {:.1} % of one core; {} blocks, {} dropped",
                    crate::audio::to_db(self.audio_peak.0),
                    crate::audio::to_db(st.rms),
                    st.cpu_percent,
                    st.blocks,
                    st.dropped
                )
            }
            (None, Some((e, _))) => format!("audio input: on ({dev}), not available: {e}"),
            _ => format!("audio input: on ({dev}), starting"),
        }
    }

    fn capture_poll(&mut self) {
        use crate::capture::State;
        let Some(state) = self.capture_pick.as_ref().map(|c| c.0.state()) else { return };
        match state {
            State::Picking => {}
            State::Cancelled => {
                self.capture_pick = None;
                self.set_status("window capture: nothing picked");
            }
            State::Failed(e) => {
                self.capture_pick = None;
                self.set_status(format!("window capture: {e}"));
            }
            State::Running => {
                let Some((c, target)) = self.capture_pick.take() else { return };
                let n = self.s.slots.iter().flatten().filter(|i| matches!(i.source, SourceKind::Capture { .. })).count() + 1;
                let inst = Instance {
                    id: self.s.new_id(),
                    name: format!("window {n}"),
                    source: SourceKind::Capture { token: c.token(), fill: false, crop: [0.0; 4] },
                    effects: vec![],
                    seed: self.rng.next_f32(),
                };
                let id = inst.id;
                // dropped on a slot: that one (replacing what is there, unless it went live meanwhile)
                let slot = match target {
                    Some(t) if t < self.s.slots.len() && !self.s.slot_is_live(t) => {
                        self.s.delete_slot(t);
                        t
                    }
                    _ => self.s.first_free_slot(),
                };
                self.s.slots[slot] = Some(inst);
                self.s.selected_instance = Some(id);
                self.s.page = slot / slots_per_page();
                if let Some(r) = self.r.as_mut() {
                    r.adopt_capture(id, c);
                }
                self.finder_sel = None;
                self.set_status(format!("window capture in slot {}", slot + 1));
            }
        }
    }

    /// Once per frame: finished videopong searches and downloads.
    fn vp_poll(&mut self) {
        for ev in self.vp.poll() {
            let crate::videopong::Event::Downloaded(c, res, after) = ev;
            match res {
                Ok(path) => {
                    self.set_status(format!("videopong: \"{}\" downloaded", c.title));
                    self.vp_apply(path, after);
                }
                Err(e) => self.set_status(format!("videopong: \"{}\": {e}", c.title)),
            }
        }
    }

    /// The finder category "videopong": search / random, results with thumbnails.
    fn finder_videopong(&mut self, ui: &mut Ui, action: &mut Option<(PathBuf, FileKind, bool)>) {
        let _ = action;
        ui.horizontal(|ui| {
            let r = ui.add(egui::TextEdit::singleline(&mut self.vp.query).hint_text("search videopong.net").desired_width(field_width(ui, 2.0 * widgets::BTN.x + 40.0)));
            if r.lost_focus() && ui.input(|i| i.key_pressed(egui::Key::Enter)) {
                self.vp.search(false);
            }
            if widgets::btn(ui, "search").clicked() {
                self.vp.search(false);
            }
            if widgets::btn(ui, "random").on_hover_text("50 random clips").clicked() {
                self.vp.query.clear();
                self.vp.search(false);
            }
        });
        if self.vp.busy() {
            ui.label(egui::RichText::new("searching …").weak());
        }
        if let Some(e) = &self.vp.error {
            ui.colored_label(Color32::from_rgb(220, 80, 80), e);
        }
        if self.vp.results.is_empty() && !self.vp.busy() {
            ui.label(egui::RichText::new("search clips on videopong.net, or \"random\". Click = preview, double click = into the grid, drag = onto a slot. Downloads (480x360 previews) go to ~/Videos/videopong.").weak());
            return;
        }
        // thumbnails that arrived: textures
        let ready: Vec<(String, (u32, u32, Vec<u8>))> = self.vp.thumbs.lock().map(|mut t| {
            let ids: Vec<String> = t.iter().filter(|(id, v)| v.is_some() && !self.vp_tex.contains_key(*id)).map(|(id, _)| id.clone()).collect();
            ids.into_iter().filter_map(|id| t.get_mut(&id).and_then(|v| v.take()).map(|v| (id, v))).collect()
        }).unwrap_or_default();
        for (id, (w, h, px)) in ready {
            let img = egui::ColorImage::from_rgba_unmultiplied([w as usize, h as usize], &px);
            self.vp_tex.insert(id.clone(), ui.ctx().load_texture(format!("vp{id}"), img, Default::default()));
        }
        let results = self.vp.results.clone();
        let sel = self.finder_sel.as_ref().map(|s| s.0.clone());
        let mut use_clip: Option<(crate::videopong::Clip, crate::videopong::After)> = None;
        for c in &results {
            let local = crate::videopong::clip_path(c);
            let cached = crate::videopong::is_cached(c);
            let progress = self.vp.downloads.get(&c.id).map(|d| {
                let t = d.total.load(std::sync::atomic::Ordering::Relaxed);
                let n = d.done.load(std::sync::atomic::Ordering::Relaxed);
                if t > 0 { format!("{:.0} %", n as f64 / t as f64 * 100.0) } else { format!("{:.1} MB", n as f64 / 1e6) }
            });
            let selected = sel.as_ref() == Some(&local);
            let row = ui.horizontal(|ui| {
                let (r, _) = ui.allocate_exact_size(vec2(64.0, 48.0), Sense::hover());
                match self.vp_tex.get(&c.id) {
                    Some(t) => {
                        ui.painter().image(t.id(), r, Rect::from_min_max(egui::pos2(0.0, 0.0), egui::pos2(1.0, 1.0)), Color32::WHITE);
                    }
                    None => {
                        ui.painter().rect_filled(r, 2.0, widgets::gray(30));
                    }
                }
                ui.vertical(|ui| {
                    let mark = if cached { "✓ " } else { "" };
                    ui.label(egui::RichText::new(format!("{mark}{}", c.title)).color(if selected { Color32::WHITE } else { widgets::gray(210) }));
                    let sub = match &progress {
                        Some(p) => format!("downloading {p}"),
                        None => format!("{} s · {} · {}", c.duration, c.author, c.license),
                    };
                    ui.label(egui::RichText::new(sub).weak().size(widgets::BTN_TEXT));
                });
            });
            let r = ui.interact(row.response.rect, ui.scope_id().with(("vp", &c.id)), Sense::click_and_drag());
            if selected || r.hovered() {
                ui.painter().rect_stroke(row.response.rect, 2.0, egui::Stroke::new(1.0, if selected { ACCENT } else { widgets::gray(80) }), egui::StrokeKind::Outside);
            }
            let r = r.on_hover_text(format!("{}\nby {} · {} s · original {} · license {}\n{}\n\nclick = preview, double click = into the grid, drag = onto a slot{}", c.title, c.author, c.duration, c.resolution, c.license, c.page, if cached { "\ndownloaded: ".to_string() + &local.display().to_string() } else { String::new() }));
            r.dnd_set_drag_payload(Drag::Videopong(c.clone()));
            if r.double_clicked() {
                use_clip = Some((c.clone(), crate::videopong::After::FirstFree));
            } else if r.clicked() && selected {
                // the previewed clip again: stop
                self.finder_sel = None;
            } else if r.clicked() {
                use_clip = Some((c.clone(), crate::videopong::After::Preview));
            }
        }
        if self.vp.results.len() < self.vp.total && !self.vp.busy() && !self.vp.query.trim().is_empty() {
            if widgets::btn(ui, &format!("more ({} of {})", self.vp.results.len(), self.vp.total)).clicked() {
                self.vp.search(true);
            }
        }
        if let Some((c, after)) = use_clip {
            self.vp_use(&c, after);
        }
    }

    fn finder_ndi(&mut self, ui: &mut Ui, sources: &[String], search: &str, action: &mut Option<(PathBuf, FileKind, bool)>) {
        let group = |ui: &mut Ui, t: &str| {
            ui.label(egui::RichText::new(t).color(widgets::gray(170)).size(widgets::BTN_TEXT));
        };
        // windows: one entry; double-click or drop on a slot = the desktop's picker, then the window
        // in the first free slot / that slot
        group(ui, "windows");
        ui.indent("in_win", |ui| {
            let picking = self.capture_pick.is_some();
            let label = if picking { "▣ pick it in the desktop's dialog …" } else { "▣ a window or screen…" };
            let r = ui
                .add(egui::Button::selectable(picking, label))
                .interact(Sense::click_and_drag())
                .on_hover_text("a window (or a screen) of another program as a live input: TiXL, a browser with Hydra, Blender …\nclick = into the first free slot, drag = onto a slot; the desktop's own picker opens\nthe window keeps playing when covered or minimized");
            if !picking {
                r.dnd_set_drag_payload(Drag::Capture);
                // a click is enough: there is nothing to preview (the double-click's second click
                // finds the picker already asked for)
                if r.clicked() || r.double_clicked() {
                    self.capture_pick = Some((crate::capture::Capture::start(""), None));
                }
            }
        });
        ui.add_space(4.0);
        // cameras and capture devices: like NDI sources (click = preview, double-click / drag = slot)
        group(ui, "cameras");
        let cams: Vec<crate::camera::Device> = self.cam_mon.get_or_insert_with(crate::camera::Monitor::new).devices().to_vec();
        ui.indent("in_cam", |ui| {
            if cams.is_empty() {
                ui.label(egui::RichText::new("none connected (webcams, USB / HDMI capture devices)").weak());
            }
            for d in cams.iter().filter(|d| search.is_empty() || d.name.to_lowercase().contains(search)) {
                let path = PathBuf::from(&d.path);
                let selected = self.finder_sel.as_ref().is_some_and(|s| s.0 == path);
                let label = if d.is_gray() { format!("{} · grey", d.name) } else { d.name.clone() };
                let best = crate::camera::auto_mode(&d.modes).map(|m| m.label()).unwrap_or_default();
                let r = ui
                    .add(egui::Button::selectable(selected, label))
                    .interact(Sense::click_and_drag())
                    .on_hover_text(format!("{}\n{best}\n\nclick = preview, double-click = into the grid, drag = onto a slot", d.path));
                r.dnd_set_drag_payload(Drag::File(path.clone(), FileKind::Camera));
                if r.double_clicked() {
                    *action = Some((path, FileKind::Camera, true));
                } else if r.clicked() {
                    *action = Some((path, FileKind::Camera, false));
                }
            }
        });
        ui.add_space(4.0);
        group(ui, "NDI");
        ui.indent("in_ndi", |ui| self.finder_ndi_list(ui, sources, search, action));
    }

    fn finder_ndi_list(&mut self, ui: &mut Ui, sources: &[String], search: &str, action: &mut Option<(PathBuf, FileKind, bool)>) {
        if self.ndi_finder.is_none() {
            ui.label(egui::RichText::new("libndi not loaded: set \"NDI library folder\" in the config tab → NDI").weak());
            return;
        }
        if sources.is_empty() {
            ui.label(egui::RichText::new("searching…").weak());
        }
        for name in sources.iter().filter(|n| search.is_empty() || n.to_lowercase().contains(search)) {
            let path = PathBuf::from(name);
            let selected = self.finder_sel.as_ref().is_some_and(|s| s.0 == path);
            let r = ui.add(egui::Button::selectable(selected, name)).interact(Sense::click_and_drag());
            r.dnd_set_drag_payload(Drag::File(path.clone(), FileKind::Ndi));
            if r.double_clicked() {
                *action = Some((path, FileKind::Ndi, true));
            } else if r.clicked() {
                *action = Some((path, FileKind::Ndi, false));
            }
        }
    }

    /// column 2: prepare grid, below it master, bpm, record (the settings are in the config tab)
    fn col_grid(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        // self-test screenshot of the settings: scrolled to the bottom
        egui::ScrollArea::vertical().id_salt("gridcol").auto_shrink([false, false]).show(ui, |ui| {
            self.prepare_grid(ui, frame);
            ui.add_space(6.0);
            ui.separator();
            self.section_master(ui);
            ui.add_space(6.0);
            ui.separator();
            self.section_bpm(ui);
            ui.add_space(6.0);
            ui.separator();
            self.section_record(ui);
        });
    }

    fn prepare_grid(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        let pages = self.s.pages();
        ui.horizontal(|ui| {
            ui.label("prepare");
            ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                if widgets::btn(ui, "+").on_hover_text("add page").clicked() {
                    self.s.slots.extend(std::iter::repeat_n(None, slots_per_page()));
                    self.s.page = self.s.pages() - 1;
                }
                if widgets::btn(ui, "▶").clicked() && self.s.page + 1 < pages {
                    self.s.page += 1;
                }
                ui.label(format!("page {}/{}", self.s.page + 1, pages));
                if widgets::btn(ui, "◀").clicked() && self.s.page > 0 {
                    self.s.page -= 1;
                }
            });
        });
        let (cols, rows) = crate::state::grid();
        let gap = 4.0;
        let cell_w = ((ui.available_width() - gap * (cols as f32 - 1.0)) / cols as f32).max(24.0);
        let thumb_h = cell_w * 9.0 / 16.0;
        let cell_h = thumb_h + 14.0;
        let origin = ui.cursor().min;
        let (_, _) = ui.allocate_exact_size(vec2(ui.available_width(), (cell_h + gap) * rows as f32), Sense::hover());
        let base = self.s.page * slots_per_page();
        let mut ev_drop: Option<(usize, Drag)> = None;
        let mut ev_click = None;
        let mut ev_click_empty = false;
        let mut ev_dbl = None;
        let mut ev_delete = None;
        for row in 0..rows {
            for col in 0..cols {
                // index runs top-down per column, like the bhoreal columns 2-5
                let slot = base + col * rows + row;
                let rect = Rect::from_min_size(origin + vec2(col as f32 * (cell_w + gap), row as f32 * (cell_h + gap)), vec2(cell_w, cell_h));
                let resp = ui.interact(rect, ui.scope_id().with(("slot", slot)), Sense::click_and_drag());
                resp.widget_info(|| egui::WidgetInfo::labeled(egui::Role::Button, true, format!("slot {}", slot + 1)));
                let inst = self.s.slots.get(slot).and_then(|s| s.as_ref());
                let thumb_rect = Rect::from_min_size(rect.min, vec2(cell_w, thumb_h));
                ui.painter().rect_filled(rect, 3.0, ui.visuals().extreme_bg_color);
                if let Some(inst) = inst {
                    let id = inst.id;
                    let name = inst.name.clone();
                    let badge = source_badge(&inst.source);
                    let usage = self.inst_usage(inst);
                    let live = self.s.live_layer(id);
                    let selected = self.s.selected_instance == Some(id);
                    // with alpha over black (what it adds to the output)
                    let tex = self.r.as_ref().and_then(|r| r.thumb(id));
                    let tid = self.tex_id(frame, tex);
                    paint_tex(ui, thumb_rect, tid, self.output_aspect);
                    // type badge top left: ▶ clip, ∿ generator, NDI (neutral grey: colors belong to the layers)
                    {
                        let font = egui::FontId::proportional(11.0);
                        let galley = ui.painter().layout_no_wrap(badge.to_string(), font, widgets::gray(210));
                        let br = Rect::from_min_size(thumb_rect.left_top() + vec2(2.0, 2.0), galley.size() + vec2(6.0, 2.0));
                        ui.painter().rect_filled(br, 2.0, Color32::from_black_alpha(170));
                        ui.painter().galley(br.min + vec2(3.0, 1.0), galley, widgets::gray(210));
                    }
                    // resource meter bottom left of the thumbnail (only while rendered)
                    if let Some((level, tip)) = usage {
                        let mr = Rect::from_min_size(thumb_rect.left_bottom() + vec2(2.0, -widgets::METER_SIZE.y - 6.0), widgets::METER_SIZE + vec2(4.0, 4.0));
                        ui.painter().rect_filled(mr, 2.0, Color32::from_black_alpha(170));
                        widgets::paint_meter(ui.painter(), mr.shrink(2.0), level);
                        if ui.rect_contains_pointer(mr) {
                            egui::Tooltip::always_open(ui.ctx().clone(), ui.layer_id(), ui.scope_id().with(("meter", slot)), egui::PopupAnchor::Pointer)
                                .show(|ui| ui.label(tip));
                        }
                    }
                    if let Some(err) = self.r.as_ref().and_then(|r| r.player_error(id)) {
                        ui.painter().text(thumb_rect.center(), egui::Align2::CENTER_CENTER, "error", egui::FontId::proportional(11.0), Color32::RED);
                        resp.clone().on_hover_text(err.to_string());
                    }
                    // the name: one line, cut with "…" so it never runs under the × (bottom right)
                    {
                        let mut job = egui::text::LayoutJob::single_section(name.clone(), egui::TextFormat { font_id: egui::FontId::proportional(11.0), color: ui.visuals().text_color(), ..Default::default() });
                        job.wrap = egui::text::TextWrapping { max_width: (cell_w - 3.0 - 18.0).max(10.0), max_rows: 1, break_anywhere: true, overflow_character: Some('…') };
                        let galley = ui.painter().layout_job(job);
                        let pos = rect.left_bottom() + vec2(3.0, -2.0 - galley.size().y);
                        ui.painter().galley(pos, galley, ui.visuals().text_color());
                    }
                    if let Some(l) = live {
                        widgets::outline(ui, rect, 3.0, layer_color(l));
                        ui.painter().text(rect.right_top() + vec2(-4.0, 2.0), egui::Align2::RIGHT_TOP, format!("L{}", l + 1), egui::FontId::monospace(11.0), layer_color(l));
                    } else if selected {
                        widgets::outline(ui, rect, 1.5, Color32::WHITE);
                    } else {
                        // loaded but not live / not selected: same thin border as an empty slot
                        widgets::outline(ui, rect, 1.0, ui.visuals().widgets.noninteractive.bg_stroke.color);
                    }
                    resp.dnd_set_drag_payload(Drag::Slot(slot));
                    if resp.double_clicked() {
                        ev_dbl = Some(id);
                    } else if resp.clicked() {
                        ev_click = Some(id);
                    }
                    // x to delete (on hover); not for instances that are live in the mixer
                    if live.is_none() && (resp.hovered() || ui.rect_contains_pointer(rect)) {
                        let xr = Rect::from_min_size(rect.right_top() + vec2(-16.0, rect.height() - 16.0), vec2(16.0, 16.0));
                        let xresp = ui.interact(xr, ui.scope_id().with(("slotx", slot)), Sense::click());
                        let c = if xresp.hovered() { Color32::RED } else { widgets::gray(160) };
                        ui.painter().text(xr.center(), egui::Align2::CENTER_CENTER, "×", egui::FontId::proportional(14.0), c);
                        if xresp.clicked() {
                            ev_delete = Some(slot);
                        }
                    }
                } else {
                    widgets::outline(ui, rect, 1.0, ui.visuals().widgets.noninteractive.bg_stroke.color);
                    // click on an empty slot: nothing selected -> empty prepare detail
                    if resp.clicked() {
                        ev_click_empty = true;
                    }
                    // the self-test clicks the last slot of the page (empty with every grid size)
                    if slot == base + slots_per_page() - 1 {
                        if let Some(t) = self.selftest.as_mut() {
                            t.empty_slot = Some(rect.center());
                        }
                    }
                }
                // what this slot takes: an effect only onto an instance (an empty slot has nothing to put
                // it on); a new clip / generator / NDI source not onto a live slot; an effect from a
                // stack not at all
                let filled = self.s.slots.get(slot).is_some_and(|x| x.is_some());
                let accepts = |p: &Drag| match p {
                    Drag::File(_, FileKind::Effect) => filled,
                    Drag::File(..) | Drag::Videopong(_) | Drag::Capture => !self.s.slot_is_live(slot),
                    Drag::Slot(_) => true,
                    Drag::Effect(..) => false,
                };
                if resp.dnd_hover_payload::<Drag>().is_some_and(|p| accepts(&p)) {
                    widgets::outline(ui, rect, 2.0, ACCENT);
                }
                // dropped anyway: the drop handler says why not (status line)
                if let Some(p) = resp.dnd_release_payload::<Drag>() {
                    ev_drop = Some((slot, (*p).clone()));
                }
            }
        }
        if let Some(id) = ev_click {
            self.s.selected_instance = Some(id);
        } else if ev_click_empty {
            self.s.selected_instance = None;
        }
        if let Some(id) = ev_dbl {
            self.s.selected_instance = Some(id);
            self.s.load_into_selected_layer(id);
        }
        if let Some(slot) = ev_delete {
            if !self.s.delete_slot(slot) {
                self.set_status("live in the mixer: unload it from the layer first");
            }
        }
        if let Some((slot, d)) = ev_drop {
            // a file from the finder dropped into the grid: the finder preview stops
            if matches!(d, Drag::File(..) | Drag::Videopong(_) | Drag::Capture) {
                self.finder_sel = None;
            }
            match d {
                Drag::Slot(from) => self.s.swap_slots(from, slot),
                Drag::File(path, FileKind::Effect) => {
                    if let Some(id) = self.s.slots.get(slot).and_then(|s| s.as_ref()).map(|i| i.id) {
                        self.add_effect(Owner::Instance(id), &path);
                        self.s.selected_instance = Some(id);
                    } else {
                        self.set_status("an effect goes onto a clip or generator: drop it on a filled slot");
                    }
                }
                Drag::File(path, kind) => {
                    // empty slot: new instance; occupied but not live: replaced; live: not possible
                    if self.s.slot_is_live(slot) {
                        self.set_status("live in the mixer: can't replace it");
                    } else if slot < self.s.slots.len() {
                        self.s.delete_slot(slot);
                        self.add_file_to_slot(&path, &kind, Some(slot));
                    }
                }
                Drag::Videopong(c) => {
                    if self.s.slot_is_live(slot) {
                        self.set_status("live in the mixer: can't replace it");
                    } else {
                        self.vp_use(&c, crate::videopong::After::Slot(slot));
                    }
                }
                Drag::Capture => {
                    if self.s.slot_is_live(slot) {
                        self.set_status("live in the mixer: can't replace it");
                    } else if self.capture_pick.is_none() {
                        self.capture_pick = Some((crate::capture::Capture::start(""), Some(slot)));
                    }
                }
                Drag::Effect(..) => {}
            }
        }
    }

    /// bake (in the prepare detail's row, right to left): the length, the button; while it runs the
    /// progress and × to cancel. One bake at a time; window captures are not baked (the portal
    /// would ask again for the copy).
    fn bake_ui(&mut self, ui: &mut Ui, id: u64) {
        let running = self.r.as_ref().and_then(|r| r.bake.as_ref()).map(|b| (b.from, b.done, b.total, b.realtime));
        let finishing = !self.bake_finishing.is_empty();
        match running {
            Some((from, done, total, realtime)) if from == id => {
                if widgets::btn(ui, "×").on_hover_text("cancel the bake (the half file is deleted)").clicked() {
                    self.bake_cancel = true;
                }
                let pct = done as f32 * 100.0 / total.max(1) as f32;
                let tip = if realtime {
                    "a clip, NDI or camera plays at its own pace: baked in real time"
                } else {
                    "rendered frame by frame in what the main mix leaves of each frame: no dropped frames"
                };
                ui.label(egui::RichText::new(format!("baking {pct:.0} %")).color(widgets::ACCENT).size(widgets::BTN_TEXT)).on_hover_text(tip);
            }
            _ => {
                let capture = self.s.find(id).is_some_and(|i| matches!(i.source, SourceKind::Capture { .. }));
                let busy = running.is_some() || finishing;
                let tip = if capture {
                    "a window capture is not baked: record it with REC".to_string()
                } else if busy {
                    "another bake is running".to_string()
                } else {
                    format!(
                        "bake: render this slot (source and effects) into a clip of {:.0} s, over black, into the recording folder and the next free slot",
                        self.cfg.bake_secs
                    )
                };
                let r = ui.add_enabled_ui(!capture && !busy, |ui| widgets::btn(ui, "bake")).inner;
                if r.on_hover_text(&tip).on_disabled_hover_text(&tip).clicked() {
                    self.bake_request = Some(id);
                }
                let before = self.cfg.bake_secs;
                ui.add(egui::DragValue::new(&mut self.cfg.bake_secs).range(1.0..=600.0).speed(0.2).max_decimals(0).suffix(" s"))
                    .on_hover_text("the length of the baked clip");
                if self.cfg.bake_secs != before && self.selftest.is_none() {
                    let _ = save_config(&self.cfg);
                }
            }
        }
    }

    /// pinned top of column 3: prepare preview + name / live / duplicate.
    /// Returns the instance whose body should be shown below.
    fn prepare_detail_header(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) -> Option<u64> {
        let Some(id) = self.s.selected_instance.filter(|id| self.s.find(*id).is_some()) else {
            // same empty preview area as with an instance: the layout stays the same
            let w = self.preview_width(ui, 0);
            let (rect, _) = ui.allocate_exact_size(vec2(w, w / self.output_aspect), Sense::hover());
            paint_tex(ui, rect, None, self.output_aspect);
            ui.label(egui::RichText::new("select an instance in the grid").weak());
            return None;
        };
        // prepare preview (same size as the main output preview)
        let w = self.preview_width(ui, 0);
        let (rect, _) = ui.allocate_exact_size(vec2(w, w / self.output_aspect), Sense::hover());
        // full size over a checkerboard: transparent parts visible as such
        let tex = self.r.as_ref().and_then(|r| r.view_of(id));
        let tid = self.tex_id(frame, tex);
        paint_tex(ui, rect, tid, self.output_aspect);
        let live = self.s.live_layer(id);
        if let Some(l) = live {
            widgets::outline(ui, rect, 3.0, layer_color(l));
        }
        let mut dup = false;
        let mut to_layer = None;
        ui.horizontal(|ui| {
            let inst = self.s.find(id).unwrap();
            ui.label(egui::RichText::new(&inst.name).strong());
            // live: the filled L button says where (no extra text)
            if live.is_none() {
                // not live: rendered with lower priority than the main mix
                let fps = self.s.output.fps.clamp(1, 240);
                let (txt, tip) = match self.prepare_div {
                    0 => ("paused: main mix has priority".to_string(), "the main mix needs the whole frame budget"),
                    d => (format!("prepare {} fps", fps / d), "not live: rendered after the main mix at a lower rate"),
                };
                let budget = 1000.0 / fps as f32;
                ui.label(egui::RichText::new(txt).weak().size(widgets::BTN_TEXT))
                    .on_hover_text(format!("{tip}\nmain mix: GPU {:.1} ms of {budget:.1} ms per frame", self.main_ms));
            }
            ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                if widgets::btn(ui, "duplicate").clicked() {
                    dup = true;
                }
                ui.add_space(8.0);
                self.bake_ui(ui, id);
                ui.add_space(8.0);
                // straight onto a layer: L3 L2 L1 (right to left), in the layer colors
                for li in (0..self.s.layers.len()).rev() {
                    let (clicked, rect) = layer_button(ui, li, live);
                    if clicked {
                        to_layer = Some(li);
                    }
                    if let Some(b) = self.selftest.as_mut().and_then(|t| t.layer_btns.get_mut(li)) {
                        *b = Some(rect);
                    }
                }
            });
        });
        if let Some(li) = to_layer {
            // the layer it plays in: off that layer (like × in the mixer); another: onto it
            if live == Some(li) {
                self.s.layers[li].instance = None;
            } else {
                self.s.load_into_layer(li, id);
            }
        }
        if dup {
            if let Some(slot) = self.s.slot_of(id) {
                if let Some(ns) = self.s.duplicate_slot(slot, &mut self.rng) {
                    self.s.selected_instance = self.s.slots[ns].as_ref().map(|i| i.id);
                    self.s.page = ns / slots_per_page();
                }
            }
            return None;
        }
        Some(id)
    }

    /// scrollable part of column 3: clip interface / generator params, effect stack
    fn prepare_detail_body(&mut self, ui: &mut Ui, id: u64) {
        if self.s.find(id).is_none() {
            return;
        }
        if let Some(e) = self.r.as_ref().and_then(|r| r.player_error(id)) {
            ui.colored_label(Color32::RED, e.to_string());
        }
        let status = self.r.as_ref().and_then(|r| r.clip_status.get(&id).copied()).unwrap_or_default();
        let ndi_status = self.r.as_ref().and_then(|r| r.ndi_status.get(&id).copied());
        let cap_status = self.r.as_ref().and_then(|r| r.capture_status.get(&id).cloned());
        let mut repick = false;
        let cam_status = self.r.as_ref().and_then(|r| r.camera_status.get(&id).cloned());
        // the camera's modes (from the device list) and a mode picked in the detail
        let cam_dev = self.s.find(id).and_then(|i| match &i.source {
            SourceKind::Camera { device, .. } => Some(device.clone()),
            _ => None,
        });
        let cam_modes: Vec<crate::camera::Mode> = match &cam_dev {
            Some(d) => self.cam_mon.get_or_insert_with(crate::camera::Monitor::new).devices().iter().find(|x| x.path == *d).map(|x| x.modes.clone()).unwrap_or_default(),
            None => vec![],
        };
        let mut cam_mode_set: Option<(String, crate::camera::Mode)> = None;
        let mut scrub = None;
        let mut open_doc: Option<PathBuf> = None;
        let mut fav_toggle: Option<(PathBuf, String, Vec<String>)> = None;
        let mut save_req: Option<SaveTarget> = None;
        let infos = &self.infos;
        let r_ref = self.r.as_ref();
        if let Some(inst) = self.s.find_mut(id) {
            match &mut inst.source {
                SourceKind::Clip { transport, .. } => {
                    let tl_rect = Rect::from_min_size(ui.cursor().min, vec2(ui.available_width(), 22.0));
                    scrub = widgets::timeline(ui, transport, status.position, status.duration);
                    widgets::transport_row(ui, &mut transport.mode, &mut transport.loop_mode, &mut transport.speed, "x");
                    if let Some(t) = self.selftest.as_mut() {
                        t.timeline = Some(tl_rect);
                    }
                }
                SourceKind::Ndi { source } => {
                    ui.horizontal(|ui| {
                        ui.label(egui::RichText::new("NDI").strong());
                        ui.label(source.as_str());
                    });
                    match ndi_status {
                        Some(Some((w, h, fps))) => {
                            ui.label(format!("{w}x{h} @ {fps:.2} fps"));
                        }
                        _ => {
                            ui.label("no signal");
                        }
                    }
                }
                SourceKind::Camera { device, name, mode, fill, crop } => {
                    ui.horizontal(|ui| {
                        ui.label(egui::RichText::new("camera").strong());
                        ui.label(name.as_str()).on_hover_text(device.as_str());
                    });
                    match &cam_status {
                        Some(Ok(Some((w, h, fps)))) => ui.label(format!("{w}x{h} @ {fps:.0} fps")),
                        Some(Ok(None)) => ui.label("no picture yet (no signal?)"),
                        Some(Err(e)) if !e.is_empty() => ui.colored_label(Color32::RED, e),
                        _ => ui.label("starts when it is shown"),
                    };
                    if !cam_modes.is_empty() {
                        widgets::config_row(ui, "mode", |ui| {
                            let cur = mode.as_ref().map(|m| m.label()).unwrap_or_else(|| "as the device starts".into());
                            egui::ComboBox::from_id_salt(("cam_mode", id)).selected_text(cur).width(ui.available_width()).show_ui(ui, |ui| {
                                if let Some(a) = crate::camera::auto_mode(&cam_modes) {
                                    if ui.selectable_label(false, format!("best: {}", a.label())).clicked() {
                                        cam_mode_set = Some((device.clone(), a));
                                    }
                                }
                                for m in &cam_modes {
                                    if ui.selectable_label(mode.as_ref() == Some(m), m.label()).clicked() {
                                        cam_mode_set = Some((device.clone(), m.clone()));
                                    }
                                }
                            });
                        });
                    }
                    frame_controls(ui, fill, crop);
                }
                SourceKind::Capture { fill, crop, .. } => {
                    use crate::capture::State;
                    ui.horizontal(|ui| {
                        ui.label(egui::RichText::new("window capture").strong());
                        if widgets::btn(ui, "pick again").on_hover_text("choose another window or screen (the desktop's picker opens)").clicked() {
                            repick = true;
                        }
                    });
                    match cap_status {
                        Some((State::Running, Some((w, h, fps)))) => ui.label(format!("{w}x{h} @ {fps:.0} fps")),
                        Some((State::Running, None)) => ui.label("no picture (the window shows nothing new)"),
                        Some((State::Picking, _)) => ui.label("waiting for the desktop's picker …"),
                        Some((State::Cancelled, _)) => ui.label("no window picked: pick again"),
                        Some((State::Failed(e), _)) => ui.colored_label(Color32::RED, e),
                        None => ui.label("starts when it is shown"),
                    };
                    frame_controls(ui, fill, crop);
                }
                SourceKind::Generator { path, params } => {
                    if let Some(err) = r_ref.and_then(|r| r.shader_error(path)) {
                        ui.colored_label(Color32::RED, err);
                    }
                    let doc = self.docs.get(path);
                    ui.horizontal(|ui| {
                        ui.label(egui::RichText::new("generator").weak());
                        if let Some(d) = &doc {
                            if doc_buttons(ui, d) {
                                open_doc = Some(path.clone());
                            }
                        }
                        if widgets::btn(ui, "✎").on_hover_text("edit this shader in the shader editor").clicked() {
                            self.edit_request = Some(path.clone());
                        }
                        if widgets::btn(ui, "save as…").on_hover_text(SAVE_AS_TIP).clicked() {
                            save_req = Some(SaveTarget::Generator(id));
                        }
                    });
                    if let Some(info) = infos.get(path) {
                        let favs = self.favs.get(path);
                        if let Some(name) = params_ui(ui, info, params, doc.as_deref(), Some(&favs), ("gen", id)) {
                            fav_toggle = Some((path.clone(), name, input_names(info)));
                        }
                    }
                }
            }
        }
        // one device runs in one mode: every instance of it gets the new one
        if let Some((dev, m)) = cam_mode_set {
            for inst in self.s.slots.iter_mut().flatten() {
                if let SourceKind::Camera { device, mode, .. } = &mut inst.source {
                    if *device == dev {
                        *mode = Some(m.clone());
                    }
                }
            }
        }
        if repick {
            if let Some(r) = self.r.as_mut() {
                r.repick_capture(id);
            }
        }
        if let Some(n) = scrub {
            if let Some(r) = self.r.as_mut() {
                r.pending_scrub.push((id, n));
            }
        }
        if let Some(p) = open_doc {
            self.open_doc(p);
        }
        if let Some((p, name, names)) = fav_toggle {
            self.toggle_favorite(&p, &name, &names);
        }
        if let Some(t) = save_req {
            self.open_save_as(t);
        }
        ui.add_space(4.0);
        self.effect_stack(ui, Owner::Instance(id));
    }

    /// Effect stack (prepare detail and output effects).
    fn effect_stack(&mut self, ui: &mut Ui, owner: Owner) {
        let mut ev_move: Option<(usize, usize)> = None;
        let mut ev_remove = None;
        let mut ev_add: Option<PathBuf> = None;
        // effect dragged in from the other stack (clip <-> output): (from owner, from index, insert at)
        let mut ev_transfer: Option<(Owner, usize, Option<usize>)> = None;
        let mut first_handle: Option<egui::Pos2> = None;
        let infos = self.infos.clone();
        let fx_paths: Vec<PathBuf> = self.effects_mut(owner).map(|v| v.iter().map(|e| e.path.clone()).collect()).unwrap_or_default();
        let shader_errors: Vec<Option<String>> = fx_paths.iter().map(|p| self.r.as_ref().and_then(|r| r.shader_error(p)).map(|s| s.to_string())).collect();
        let fx_docs: Vec<Option<std::rc::Rc<crate::shader_doc::Doc>>> = fx_paths.iter().map(|p| self.docs.get(p)).collect();
        let fx_favs: Vec<Vec<String>> = fx_paths.iter().map(|p| self.favs.get(p)).collect();
        let mut fav_toggle: Option<(PathBuf, String, Vec<String>)> = None;
        let mut save_req: Option<SaveTarget> = None;
        let mut open_doc: Option<PathBuf> = None;
        let mut edit: Option<PathBuf> = None;
        // resource meter per effect: (level, tooltip), None when not rendered
        let fx_usage: Vec<Option<(u8, String)>> = {
            let budget = self.budget_ms();
            let on = self.cfg.meters;
            let uids: Vec<u64> = self.effects_mut(owner).map(|v| v.iter().map(|e| e.uid).collect()).unwrap_or_default();
            uids.iter()
                .map(|uid| {
                    let r = self.r.as_ref().filter(|_| on)?;
                    let ms = r.meter.ms(Key::Fx(*uid))?;
                    let vram = r.vram_fx(*uid);
                    let level = meter::gpu_level(ms, budget).max(meter::vram_level(vram));
                    let tip = format!("GPU {ms:.2} ms ({:.0} % of {budget:.1} ms)\nVRAM {} (own pass buffers)", ms / budget * 100.0, meter::mb(vram));
                    Some((level, tip))
                })
                .collect()
        };
        let count = self.effects_mut(owner).map(|v| v.len()).unwrap_or(0);
        let header = match owner {
            Owner::Instance(_) => format!("effects ({count}/{MAX_EFFECTS})"),
            Owner::Output => format!("output effects ({count}/{MAX_EFFECTS})"),
        };
        // which effect the /sel controls point at (only shown on the selected instance)
        let focus_uid = match owner {
            Owner::Instance(id) if self.s.selected_instance == Some(id) => {
                let inst = self.s.find(id);
                let is_gen = inst.is_some_and(|i| matches!(i.source, SourceKind::Generator { .. }));
                inst.and_then(|i| {
                    i.effects.iter().find(|e| Some(e.uid) == self.s.focus_fx).map(|e| e.uid).or_else(|| if is_gen { None } else { i.effects.first().map(|e| e.uid) })
                })
            }
            _ => None,
        };
        // the ◎ hover: which connected controls follow the focus right now
        let focus_tip = if focus_uid.is_some() {
            let ctl = self.midi.as_ref().map(|m| m.focus_controls()).unwrap_or_default();
            if ctl.is_empty() {
                "the open effect: no connected controller follows it. In the midi mapping tab, map controls to \
                 the \"selected\" parameters (selected · …) and they control whichever effect you opened last"
                    .to_string()
            } else {
                let lines: Vec<String> = ctl.iter().map(|(name, nums)| format!("{name}: parameters {}", crate::midi::ranges_text(nums))).collect();
                format!("these controls follow this effect:\n{}\nopen another effect to switch", lines.join("\n"))
            }
        } else {
            String::new()
        };
        let mut new_focus: Option<u64> = None;
        let content_top = self.scroll_content_top;
        let Some(effects) = self.effects_mut(owner) else { return };
        // the stack (= drop area) reaches down to the bottom of the visible column
        let frame = egui::Frame::group(ui.style());
        let margins = frame.total_margin().sum().y + 2.0;
        // measured from the top of the scrolled content, not from the screen: from the screen it
        // depends on the scroll position, and after folding an effect the column then crept back up
        // over many frames (the stack kept the content long, the scroll area shortened it a bit)
        let used = ui.cursor().top() - content_top;
        let fill_h = (ui.clip_rect().height() - used - margins).max(0.0);
        let frame_resp = frame.show(ui, |ui| {
            ui.set_width(ui.available_width());
            ui.set_min_height(fill_h);
            ui.label(egui::RichText::new(header).weak());
            let n = effects.len();
            for (i, fx) in effects.iter_mut().enumerate() {
                let row = ui.horizontal(|ui| {
                    ui.spacing_mut().item_spacing.x = 4.0;
                    let handle = widgets::drag_handle(ui).on_hover_text("drag to reorder, or onto the other effect stack (clip <-> output)");
                    if i == 0 && matches!(owner, Owner::Instance(_)) {
                        first_handle = Some(handle.rect.center());
                    }
                    handle.dnd_set_drag_payload(Drag::Effect(owner, i));
                    widgets::check(ui, &mut fx.active, ACCENT).on_hover_text("effect on/off");
                    // up / down one place, like the layers in the mixer (the order is the chain: top first)
                    let up = widgets::btn(ui, "↑").on_hover_text("one up (earlier in the chain)");
                    if up.clicked() && i > 0 {
                        ev_move = Some((i, i - 1));
                    }
                    let down = widgets::btn(ui, "↓").on_hover_text("one down (later in the chain)");
                    if down.clicked() && i + 1 < n {
                        ev_move = Some((i, i + 1));
                    }
                    if std::env::var_os("VIDEOPING_SELFTEST_FXMOVE").is_some() && matches!(owner, Owner::Instance(_)) {
                        ui.ctx().data_mut(|d| d.insert_temp(egui::Id::unique(("selftest_fx_arrows", i)), (up.rect, down.rect)));
                    }
                    let arrow = if fx.open { "▾" } else { "▸" };
                    let name = isf::display_name(&fx.path);
                    if ui.add(egui::Button::new(format!("{arrow} {name}")).frame(false)).clicked() {
                        fx.open = !fx.open;
                        // opening an effect points the "selected" controls (Twister) at it
                        if fx.open {
                            new_focus = Some(fx.uid);
                        }
                    }
                    if focus_uid == Some(fx.uid) {
                        ui.label(egui::RichText::new("◎").weak()).on_hover_text(&focus_tip);
                    }
                    if let Some(Some((level, tip))) = fx_usage.get(i) {
                        widgets::meter(ui, *level, tip);
                    }
                    if let Some(Some(e)) = shader_errors.get(i) {
                        ui.colored_label(Color32::RED, "⚠").on_hover_text(e);
                    }
                    if let Some(Some(d)) = fx_docs.get(i) {
                        if doc_buttons(ui, d) {
                            open_doc = Some(fx.path.clone());
                        }
                    }
                    if widgets::btn(ui, "✎").on_hover_text("edit this shader in the shader editor").clicked() {
                        edit = Some(fx.path.clone());
                    }
                    let sa = widgets::btn(ui, "save as…").on_hover_text(SAVE_AS_TIP);
                    if std::env::var_os("VIDEOPING_SELFTEST_SAVEAS").is_some() && i == 0 {
                        ui.ctx().data_mut(|d| d.insert_temp(egui::Id::unique("selftest_save_as"), sa.rect));
                    }
                    if sa.clicked() {
                        save_req = Some(SaveTarget::Effect(owner, fx.uid));
                    }
                    ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                        if widgets::btn(ui, "×").clicked() {
                            ev_remove = Some(i);
                        }
                    });
                });
                if let Some(p) = row.response.dnd_release_payload::<Drag>() {
                    match &*p {
                        Drag::Effect(o, from) if *o == owner => ev_move = Some((*from, i)),
                        Drag::Effect(o, from) => ev_transfer = Some((*o, *from, Some(i))),
                        Drag::File(path, FileKind::Effect) => ev_add = Some(path.clone()),
                        _ => {}
                    }
                }
                if row.response.dnd_hover_payload::<Drag>().is_some() {
                    widgets::outline(ui, row.response.rect, 1.5, ACCENT);
                }
                // mix-type, R G B and mix slider are always visible; parameters only when folded out
                ui.indent(("fx", fx.uid), |ui| {
                    let favs = fx_favs.get(i).map(|f| f.as_slice()).unwrap_or(&[]);
                    let mix_fav = favs.iter().any(|f| f == crate::favorites::MIX);
                    if widgets::effect_mix_controls(ui, fx, Some(mix_fav), ("fxmix", fx.uid)) {
                        if let Some(info) = infos.get(&fx.path) {
                            fav_toggle = Some((fx.path.clone(), crate::favorites::MIX.to_string(), input_names(info)));
                        }
                    }
                    if fx.open {
                        if let Some(info) = infos.get(&fx.path) {
                            if let Some(name) = params_ui(ui, info, &mut fx.params, fx_docs.get(i).and_then(|d| d.as_deref()), Some(favs), ("fxp", fx.uid)) {
                                fav_toggle = Some((fx.path.clone(), name, input_names(info)));
                            }
                        }
                    }
                });
            }
            if effects.is_empty() {
                ui.label(egui::RichText::new("drop effects here").weak());
            }
        });
        let resp = frame_resp.response;
        if let Some(t) = self.selftest.as_mut() {
            match owner {
                Owner::Instance(_) => t.fx_handle = first_handle.or(t.fx_handle),
                Owner::Output => t.out_fx = Some(resp.rect),
            }
        }
        let from_elsewhere = |p: &Drag| match p {
            Drag::File(_, FileKind::Effect) => true,
            Drag::Effect(o, _) => *o != owner,
            _ => false,
        };
        if resp.dnd_hover_payload::<Drag>().is_some_and(|p| from_elsewhere(&p)) {
            widgets::outline(ui, resp.rect, 2.0, ACCENT);
        }
        if let Some(p) = resp.dnd_release_payload::<Drag>() {
            match &*p {
                Drag::File(path, FileKind::Effect) => ev_add = Some(path.clone()),
                Drag::Effect(o, from) if *o != owner => ev_transfer = Some((*o, *from, None)),
                _ => {}
            }
        }
        if let Some((from_owner, from, at)) = ev_transfer {
            self.transfer_effect(from_owner, from, owner, at);
        }
        if let Some(effects) = self.effects_mut(owner) {
            if let Some(i) = ev_remove {
                effects.remove(i);
            } else if let Some((from, to)) = ev_move {
                if from < effects.len() && to < effects.len() && from != to {
                    let fx = effects.remove(from);
                    effects.insert(to, fx);
                }
            }
        }
        if let Some(p) = ev_add {
            self.add_effect(owner, &p);
        }
        if new_focus.is_some() {
            self.s.focus_fx = new_focus;
        }
        if let Some(p) = open_doc {
            self.open_doc(p);
        }
        if let Some((p, name, names)) = fav_toggle {
            self.toggle_favorite(&p, &name, &names);
        }
        if let Some(t) = save_req {
            self.open_save_as(t);
        }
        if edit.is_some() {
            self.edit_request = edit;
        }
    }

    /// Open the "save as" dialog for an effect / a generator: the name "<original> 2" (the first
    /// free one), the folder of the original when it can be written, else the first finder folder
    /// that can.
    fn open_save_as(&mut self, target: SaveTarget) {
        let Some(path) = self.save_as_source(target).map(|(p, ..)| p) else { return };
        let here = path.parent().map(Path::to_path_buf).unwrap_or_default();
        let dir = if dir_writable(&here) {
            here
        } else {
            self.s.finder_roots.iter().find(|d| dir_writable(d)).cloned().unwrap_or_else(|| dirs::home_dir().unwrap_or_default().join("videoping-shaders"))
        };
        let name = next_name(&isf::display_name(&path), |n| dir.join(format!("{n}.fs")).exists());
        self.save_as = Some(SaveAs { target, name, dir: dir.display().to_string(), error: String::new(), focus: true });
    }

    /// The shader file, values and (for an effect) mix that "save as" saves.
    fn save_as_source(&mut self, target: SaveTarget) -> Option<(PathBuf, Vec<Param>, Option<(Mix, Option<AnimParam>)>)> {
        match target {
            SaveTarget::Effect(owner, uid) => {
                let fx = self.effects_mut(owner)?.iter().find(|f| f.uid == uid)?;
                Some((fx.path.clone(), fx.params.clone(), Some((fx.mix.clone(), fx.mix_anim.clone()))))
            }
            SaveTarget::Generator(id) => match &self.s.find(id)?.source {
                SourceKind::Generator { path, params } => Some((path.clone(), params.clone(), None)),
                _ => None,
            },
        }
    }

    fn save_as_window(&mut self, ctx: &egui::Context) {
        let Some(sa) = self.save_as.as_mut() else { return };
        let mut save = false;
        let mut cancel = false;
        let resp = dialog(ctx, "save as").show(ctx, |ui| {
            ui.label(egui::RichText::new("save as").strong());
            ui.add_space(2.0);
            ui.label(egui::RichText::new("a copy of the shader with the current values, animations and mix as its defaults; this effect / generator then uses the copy").weak());
            ui.add_space(4.0);
            ui.horizontal(|ui| {
                ui.label("name");
                let r = ui.add(egui::TextEdit::singleline(&mut sa.name).desired_width(240.0));
                if sa.focus {
                    r.request_focus();
                    sa.focus = false;
                }
                if r.lost_focus() && ui.input(|i| i.key_pressed(egui::Key::Enter)) {
                    save = true;
                }
                ui.label(".fs");
            });
            ui.horizontal(|ui| {
                ui.label("folder");
                ui.add(egui::TextEdit::singleline(&mut sa.dir).desired_width(320.0));
            });
            if !sa.error.is_empty() {
                ui.colored_label(Color32::RED, &sa.error);
            }
            ui.add_space(4.0);
            ui.horizontal(|ui| {
                if widgets::btn(ui, "save").clicked() {
                    save = true;
                }
                if widgets::btn(ui, "cancel").clicked() {
                    cancel = true;
                }
            });
        });
        // Escape or a click outside: cancel
        if cancel || (resp.should_close() && !save) {
            self.save_as = None;
            return;
        }
        if save {
            let (target, name, dir) = (sa.target, sa.name.trim().trim_end_matches(".fs").to_string(), PathBuf::from(sa.dir.trim()));
            match self.save_as_now(target, &name, &dir) {
                Ok(p) => {
                    self.save_as = None;
                    self.set_status(format!("saved as {}", p.display()));
                }
                Err(e) => {
                    if let Some(sa) = self.save_as.as_mut() {
                        sa.error = e;
                    }
                }
            }
        }
    }

    /// Write the copy and switch the effect / generator to it (same values: nothing visible
    /// changes; feedback buffers and time go on, they belong to the effect, not to the file).
    fn save_as_now(&mut self, target: SaveTarget, name: &str, dir: &Path) -> Result<PathBuf, String> {
        if name.is_empty() || name.contains('/') {
            return Err("a name without /".into());
        }
        let (path, params, mix) = self.save_as_source(target).ok_or("the effect / generator is gone")?;
        let dest = dir.join(format!("{name}.fs"));
        if dest.exists() {
            return Err(format!("{} exists already: choose another name", dest.display()));
        }
        let src = std::fs::read_to_string(&path).map_err(|e| format!("{}: {e}", path.display()))?;
        let (info, _) = isf::parse_info(&path)?;
        let look = crate::look::Look {
            params: &params,
            mix: mix.as_ref().map(|(m, a)| (m, a.as_ref())),
            from: path.file_name().map(|n| n.to_string_lossy().to_string()).unwrap_or_default(),
            saved: now_text(),
            bpm: self.s.bpm,
            favorites: self.favs.get(&path),
        };
        let text = crate::look::save_as(&src, &info, &look)?;
        std::fs::create_dir_all(dir).map_err(|e| format!("{}: {e}", dir.display()))?;
        std::fs::write(&dest, text).map_err(|e| format!("{}: {e}", dest.display()))?;
        // switch to the copy
        match target {
            SaveTarget::Effect(owner, uid) => {
                if let Some(fx) = self.effects_mut(owner).and_then(|v| v.iter_mut().find(|f| f.uid == uid)) {
                    fx.path = dest.clone();
                }
            }
            SaveTarget::Generator(id) => {
                if let Some(inst) = self.s.find_mut(id) {
                    if let SourceKind::Generator { path: p, .. } = &mut inst.source {
                        *p = dest.clone();
                    }
                    if inst.name == isf::display_name(&path) {
                        inst.name = name.to_string();
                    }
                }
            }
        }
        // in the finder: its folder (or a folder above it) is there, else it is added
        if !self.s.finder_roots.iter().any(|r| dest.starts_with(r)) {
            self.s.finder_roots.push(dir.to_path_buf());
        }
        self.rescan_finder();
        Ok(dest)
    }

    /// Star / unstar a parameter of a shader (features.md "favorite parameters").
    fn toggle_favorite(&mut self, shader: &Path, name: &str, inputs: &[String]) {
        match self.favs.toggle(shader, name, inputs) {
            Ok(crate::favorites::Stored::Header) => {}
            Ok(crate::favorites::Stored::Config) => {
                self.set_status(format!("{} cannot be changed: favorites kept in the config", isf::display_name(shader)));
            }
            Err(e) => self.set_status(format!("favorites: {e}")),
        }
    }

    /// Open the documentation window of a shader (closes it when it is open already).
    fn open_doc(&mut self, shader: PathBuf) {
        if let Some(i) = self.doc_windows.iter().position(|p| *p == shader) {
            self.doc_windows.remove(i);
        } else {
            self.doc_windows.push(shader);
        }
    }

    /// The open documentation windows (own windows, they stay open while playing).
    fn doc_windows(&mut self, ctx: &egui::Context) {
        let mut close = vec![];
        for (i, shader) in self.doc_windows.clone().iter().enumerate() {
            let Some(doc) = self.docs.get(shader) else {
                close.push(i);
                continue;
            };
            let mut open = true;
            let title = if doc.title.is_empty() { isf::display_name(shader) } else { doc.title.clone() };
            egui::Window::new(egui::RichText::new(title).strong())
                .frame(dialog_frame(ctx, false))
                .id(egui::Id::unique(("doc", shader)))
                .open(&mut open)
                .default_size(vec2(720.0, 640.0))
                .resizable(true)
                .collapsible(true)
                .show(ctx, |ui| {
                    egui::ScrollArea::vertical().auto_shrink([false, false]).show(ui, |ui| {
                        egui_commonmark::CommonMarkViewer::new().show(ui, &mut self.md_cache, &doc.view);
                    });
                });
            if !open {
                close.push(i);
            }
        }
        for i in close.into_iter().rev() {
            self.doc_windows.remove(i);
        }
    }

    /// Move an effect with all its settings between a clip and the output effects.
    fn transfer_effect(&mut self, from: Owner, idx: usize, to: Owner, at: Option<usize>) {
        if from == to {
            return;
        }
        let full = match to {
            Owner::Instance(id) => self.s.find(id).is_some_and(|i| i.effects.len() >= MAX_EFFECTS),
            Owner::Output => self.s.output_effects.len() >= MAX_EFFECTS,
        };
        if full {
            self.set_status(format!("max {MAX_EFFECTS} effects (per clip and on the output)"));
            return;
        }
        let Some(fx) = self.effects_mut(from).and_then(|v| (idx < v.len()).then(|| v.remove(idx))) else { return };
        if let Some(target) = self.effects_mut(to) {
            let at = at.unwrap_or(target.len()).min(target.len());
            target.insert(at, fx);
        }
    }

    fn col_mixer(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        ui.label("mixer");
        let mut ev_move: Option<(usize, usize)> = None;
        for li in 0..NUM_LAYERS {
            let color = layer_color(li);
            let selected = self.s.selected_layer == li;
            // the layer's own click sense is registered *below* its buttons (UiBuilder::sense),
            // so the buttons keep their clicks and a click on the background selects the layer
            let resp = ui.scope_builder(egui::UiBuilder::new().id_salt(("layer", li)).sense(Sense::click()), |ui| {
            egui::Frame::group(ui.style())
                .stroke(egui::Stroke::new(if selected { 2.0 } else { 1.0 }, if selected { color } else { color.gamma_multiply(0.3) }))
                .show(ui, |ui| {
                    ui.set_width(ui.available_width());
                    ui.horizontal(|ui| {
                        ui.spacing_mut().item_spacing.x = 3.0;
                        ui.label(egui::RichText::new(format!("L{}", li + 1)).strong().color(color));
                        let mut active = self.s.layers[li].active;
                        widgets::check(ui, &mut active, color).on_hover_text("layer on/off");
                        self.s.layers[li].active = active;
                        if widgets::btn(ui, "↑").clicked() && li > 0 {
                            ev_move = Some((li, li - 1));
                        }
                        if widgets::btn(ui, "↓").clicked() && li + 1 < NUM_LAYERS {
                            ev_move = Some((li, li + 1));
                        }
                        let name = self.s.layers[li].instance.and_then(|id| self.s.find(id)).map(|i| i.name.clone()).unwrap_or_else(|| "empty".into());
                        ui.label(truncate(&name, 22));
                        ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                            if self.s.layers[li].instance.is_some() && widgets::btn(ui, "×").on_hover_text("unload").clicked() {
                                self.s.layers[li].instance = None;
                            }
                        });
                    });
                    ui.horizontal(|ui| {
                        let pw = 96.0;
                        let (rect, _) = ui.allocate_exact_size(vec2(pw, pw / self.output_aspect), Sense::hover());
                        let tex = self.s.layers[li].instance.and_then(|id| self.r.as_ref().and_then(|r| r.thumb(id)));
                        let tid = self.tex_id(frame, tex);
                        paint_tex(ui, rect, tid, self.output_aspect);
                        ui.vertical(|ui| {
                            if li == 1 {
                                if let Some(t) = self.selftest.as_mut() {
                                    t.l2_mix = Some(ui.cursor().min);
                                }
                            }
                            widgets::layer_mix_controls(ui, &mut self.s.layers[li], widgets::layer_color(li), ("layermix", li));
                        });
                    });
                    // clip basics (only for clips with a timeline)
                    if let Some(id) = self.s.layers[li].instance {
                        let status = self.r.as_ref().and_then(|r| r.clip_status.get(&id).copied()).unwrap_or_default();
                        let mut scrub = None;
                        if let Some(inst) = self.s.find_mut(id) {
                            if let SourceKind::Clip { transport, .. } = &mut inst.source {
                                scrub = widgets::timeline(ui, transport, status.position, status.duration);
                                widgets::transport_row(ui, &mut transport.mode, &mut transport.loop_mode, &mut transport.speed, "x");
                            }
                        }
                        if let (Some(n), Some(r)) = (scrub, self.r.as_mut()) {
                            r.pending_scrub.push((id, n));
                        }
                    }
                });
            });
            // click on a layer (background or any of its controls): select it + focus its instance
            let r = resp.response;
            let clicked_inside = ui.input(|i| i.pointer.primary_clicked()) && r.contains_pointer();
            if r.clicked() || clicked_inside {
                self.s.selected_layer = li;
                // its instance into the prepare detail; an empty layer empties it (like an empty
                // slot), so the "selected" controls (Twister) have nothing to point at
                self.s.selected_instance = self.s.layers[li].instance;
                if let Some(slot) = self.s.layers[li].instance.and_then(|id| self.s.slot_of(id)) {
                    self.s.page = slot / slots_per_page();
                }
            }
            // drop a slot onto a layer = load it there
            if let Some(p) = r.dnd_release_payload::<Drag>() {
                if let Drag::Slot(slot) = &*p {
                    if let Some(id) = self.s.slots.get(*slot).and_then(|s| s.as_ref()).map(|i| i.id) {
                        self.s.selected_layer = li;
                        self.s.load_into_selected_layer(id);
                    }
                }
            }
        }
        if let Some((a, b)) = ev_move {
            self.s.layers.swap(a, b);
            if self.s.selected_layer == a {
                self.s.selected_layer = b;
            } else if self.s.selected_layer == b {
                self.s.selected_layer = a;
            }
        }

    }

    /// bpm tapper (below the prepare grid)
    fn section_bpm(&mut self, ui: &mut Ui) {
        ui.label("bpm");
        // one line: TAP, beat dots, bpm slider (takes the rest), ½x 2x
        ui.horizontal(|ui| {
            if ui
                .add(egui::Button::new(egui::RichText::new("TAP").strong()).min_size(vec2(56.0, 28.0)))
                .on_hover_text("tap the tempo (ends auto bpm)")
                .clicked()
            {
                self.tap();
            }
            // auto bpm: only with the audio input on
            let audio_ok = self.cfg.audio_on && self.audio.as_ref().is_some_and(|a| a.error.is_none());
            let active = self.auto_active();
            let beat = self.audio.as_ref().and_then(|a| a.beat());
            let tip = if !audio_ok {
                "auto bpm: the tempo from the audio input. Switch the input on first: config tab → audio".to_string()
            } else if !active {
                "auto bpm: the tempo from the audio input (the bass is the beat)".to_string()
            } else {
                match beat {
                    Some(b) if b.locked => format!(
                        "auto bpm: hears {:.1} bpm{}, sure {:.0} %\npress the first dot on the 1 of the bar",
                        b.bpm,
                        if self.s.bpm_auto_mult != 1.0 { format!(" (× {})", self.s.bpm_auto_mult) } else { String::new() },
                        (b.confidence * 100.0).min(100.0)
                    ),
                    _ => "auto bpm: listening …".to_string(),
                }
            };
            let r = ui.add_enabled_ui(audio_ok, |ui| widgets::choice(ui, active, if active && !beat.is_some_and(|b| b.locked) { "auto…" } else { "auto" })).inner;
            if r.on_hover_text(&tip).on_disabled_hover_text(&tip).clicked() {
                self.s.bpm_auto = !active;
                if self.s.bpm_auto {
                    self.s.bpm_auto_mult = 1.0;
                }
            }
            if active && self.cfg.meters {
                if let Some(st) = self.audio.as_ref().map(|a| a.stats()) {
                    let level = if st.cpu_percent < 2.0 { 1 } else if st.cpu_percent < 10.0 { 2 } else { 3 };
                    widgets::meter(ui, level, &format!("audio input and beat detection: CPU {:.1} % of one core", st.cpu_percent));
                }
            }
            let beat_in_bar = (self.beat.rem_euclid(4.0)).floor() as usize;
            let frac = self.beat.fract() as f32;
            let mut one = false;
            for i in 0..4 {
                // auto bpm: the first dot is a button (ringed): press it on the 1 of the bar
                let first = active && i == 0;
                let (rect, resp) = ui.allocate_exact_size(vec2(14.0, 14.0), if first { Sense::click() } else { Sense::hover() });
                let on = i == beat_in_bar;
                let c = if on { ACCENT.gamma_multiply(1.0 - frac * 0.7) } else { widgets::gray(50) };
                ui.painter().circle_filled(rect.center(), 5.0, c);
                if first {
                    let ring = if resp.hovered() { Color32::WHITE } else { widgets::gray(150) };
                    ui.painter().circle_stroke(rect.center(), 6.5, egui::Stroke::new(1.2, ring));
                    one |= resp.on_hover_text("press on the 1 of the bar: the beat now becomes beat 1").clicked();
                }
            }
            if one {
                self.bar_one();
            }
            let gap = ui.spacing().item_spacing.x;
            ui.spacing_mut().slider_width = fill_slider_width(ui, 2.0 * (widgets::BTN.x + gap));
            let r = ui.add(egui::Slider::new(&mut self.s.bpm, 20.0..=300.0).step_by(1.0).fixed_decimals(0));
            if r.changed() {
                self.s.bpm_auto = false; // a tempo set by hand ends auto bpm
            }
            r.on_hover_text(if active { "bpm (from the audio; moving it ends auto bpm)" } else { "bpm" });
            let (h, d) = if active { ("½x what it hears", "2x what it hears") } else { ("half the bpm", "double the bpm") };
            if widgets::btn(ui, "½x").on_hover_text(h).clicked() {
                self.s.bpm_half();
            }
            if widgets::btn(ui, "2x").on_hover_text(d).clicked() {
                self.s.bpm_double();
            }
        });
    }

    /// master: blackout, freeze, brightness (below the prepare grid)
    fn section_master(&mut self, ui: &mut Ui) {
        ui.label("master");
        // BLACKOUT and FREEZE on one line, the brightness slider on its own line below, then its
        // transport row
        ui.horizontal(|ui| {
            let m = &mut self.s.master;
            let bo = if m.blackout { Color32::from_rgb(200, 30, 30) } else { ui.visuals().widgets.inactive.weak_bg_fill };
            if ui.add(egui::Button::new(egui::RichText::new("BLACKOUT").strong()).fill(bo).min_size(vec2(84.0, 28.0))).clicked() {
                m.blackout = !m.blackout;
            }
            let fz = if m.freeze { Color32::from_rgb(40, 120, 220) } else { ui.visuals().widgets.inactive.weak_bg_fill };
            if ui.add(egui::Button::new(egui::RichText::new("FREEZE").strong()).fill(fz).min_size(vec2(70.0, 28.0))).clicked() {
                m.freeze = !m.freeze;
            }
        });
        {
            let m = &mut self.s.master;
            // the brightness: a parameter slider in plum, in percent; during blackout it shows 0 %,
            // pulling it up ends the blackout -> fade in from black
            let blackout = m.blackout;
            let a = m.brightness_anim();
            let mut shown = a.clone();
            if blackout {
                shown.value = 0.0;
            }
            let r = widgets::range_slider_styled(ui, &mut shown, 0.0, 1.0, false, Some(ACCENT), true).on_hover_text("brightness of the whole output");
            if let Some(t) = self.selftest.as_mut() {
                t.brightness_slider = Some(r.rect);
            }
            let m = &mut self.s.master;
            if r.changed() {
                let a = m.brightness_anim();
                a.lo = shown.lo;
                a.hi = shown.hi;
                if !blackout || shown.value > 0.0 {
                    a.value = shown.value;
                    a.phase = shown.phase;
                    m.brightness = shown.value;
                    m.blackout = false;
                }
            }
        }
        let a = self.s.master.brightness_anim();
        widgets::transport_row(ui, &mut a.mode, &mut a.loop_mode, &mut a.speed, "/s");
    }

    /// Record box (column 2, below bpm): REC with time, size and meter (the folder is in the REC hover).
    fn section_record(&mut self, ui: &mut Ui) {
        ui.label("record");
        ui.horizontal(|ui| self.rec_button(ui));
    }

    /// REC: records the output (after master) to an H.264 mp4 or a HAP .mov in the recording folder.
    fn rec_button(&mut self, ui: &mut Ui) {
        let rec = self.r.as_ref().and_then(|r| r.rec.as_ref());
        let recording = rec.is_some();
        let hap = self.cfg.rec_format == crate::state::RecFormat::Hap;
        let enc = crate::record::encoder();
        // HAP needs no encoder (the blocks are made on the GPU)
        let available = hap || matches!(enc, Some(Ok(_)));
        let fill = if recording { Color32::from_rgb(170, 25, 25) } else { ui.visuals().widgets.inactive.weak_bg_fill };
        let label = if recording { "● REC" } else { "REC" };
        let resp = ui.add_enabled(available || recording, egui::Button::new(egui::RichText::new(label).strong()).fill(fill).min_size(vec2(60.0, 28.0)));
        let resp = match enc {
            _ if hap => resp.on_hover_text(format!(
                "record the output (after master) to {}\nHAP .mov (config tab → recording): big files, cheap to play",
                self.cfg.record_dir().display()
            )),
            None => resp.on_disabled_hover_text("testing the hardware encoder ..."),
            Some(Err(e)) => resp.on_disabled_hover_text(e.as_str()),
            Some(Ok((name, desc))) => resp.on_hover_text(format!(
                "record the output (after master) to {}\nH.264 mp4, {desc} ({name}), plays again in videoping",
                self.cfg.record_dir().display()
            )),
        };
        if resp.clicked() {
            self.rec_request = Some(!recording);
        }
        if let Some(rec) = rec {
            if self.rec_size.0.is_none_or(|t| t.elapsed().as_secs() >= 1) {
                self.rec_size = (Some(Instant::now()), std::fs::metadata(&rec.path).map(|m| m.len()).unwrap_or(0));
            }
            let secs = rec.elapsed().as_secs();
            let txt = format!("{:02}:{:02} · {}", secs / 60, secs % 60, meter::mb(self.rec_size.1));
            let tip = format!("{}\n{} frames, {} dropped, encoder {}", rec.path.display(), rec.frames, rec.dropped, rec.encoder);
            ui.label(egui::RichText::new(txt).monospace().size(widgets::BTN_TEXT)).on_hover_text(tip);
            // resource meter: GPU conversion + readback, CPU copy to the encoder, encoder queue
            if self.cfg.meters {
                let budget = self.budget_ms();
                let gpu = self.r.as_ref().and_then(|r| r.meter.ms(Key::Record)).unwrap_or(0.0);
                let queue = rec.queue();
                let behind = queue >= crate::record::Recorder::QUEUE_MAX - 2;
                let level = if behind { 3 } else { meter::gpu_level(gpu, budget).max(meter::gpu_level(rec.cpu_ms, budget)) };
                let mut mtip = if rec.hap.is_some() {
                    format!(
                        "GPU {gpu:.2} ms ({:.0} % of {budget:.1} ms): HAP blocks + readback\n\
                         CPU {:.2} ms per frame: hand over to the writer (snappy + disk on its own thread)\n\
                         writer queue {queue} / {}",
                        gpu / budget * 100.0,
                        rec.cpu_ms,
                        crate::record::Recorder::QUEUE_MAX
                    )
                } else {
                    format!(
                        "GPU {gpu:.2} ms ({:.0} % of {budget:.1} ms): NV12 conversion + readback\n\
                         CPU {:.2} ms per frame: copy to the encoder (encoding itself runs on the {})\n\
                         encoder queue {queue} / {}",
                        gpu / budget * 100.0,
                        rec.cpu_ms,
                        if rec.encoder.starts_with("nv") { "NVIDIA GPU" } else { "GPU (VA-API)" },
                        crate::record::Recorder::QUEUE_MAX
                    )
                };
                if behind {
                    mtip.push_str("\n⚠ encoder does not keep up, frames get dropped");
                }
                widgets::meter(ui, level, &mtip);
            }
            ui.ctx().request_repaint_after(std::time::Duration::from_millis(500));
        }
    }

    fn col_output(&mut self, ui: &mut Ui) {
        self.effect_stack(ui, Owner::Output);
    }

    /// output options (config tab, "output")
    /// config tab: the finder's folders (saved with the session)
    fn config_folders(&mut self, ui: &mut Ui) {
        widgets::config_group(ui, "folders", |ui| {
            let mut remove = None;
            for (i, r) in self.s.finder_roots.iter().enumerate() {
                ui.horizontal(|ui| {
                    if widgets::btn(ui, "×").clicked() {
                        remove = Some(i);
                    }
                    let t = r.display().to_string();
                    ui.add(egui::Label::new(&t).truncate()).on_hover_text(t);
                });
            }
            if let Some(i) = remove {
                self.s.finder_roots.remove(i);
                self.rescan_finder();
            }
            ui.horizontal(|ui| {
                ui.add(egui::TextEdit::singleline(&mut self.finder_new_root).hint_text("/path/to/folder").desired_width(field_width(ui, widgets::BTN.x + 8.0)));
                if widgets::btn(ui, "add").clicked() {
                    let p = PathBuf::from(self.finder_new_root.trim());
                    if p.is_dir() {
                        self.s.finder_roots.push(p);
                        self.finder_new_root.clear();
                        self.rescan_finder();
                    } else {
                        self.set_status("not a folder");
                    }
                }
            });
        });
    }

    /// The config tab: everything that is set up before a show, all open (no foldouts), in columns
    /// (3, 2 or 1 by the width): the output, videoping's own settings, the finder folders and the ai.
    fn config_tab(&mut self, ui: &mut Ui) {
        egui::CentralPanel::default().show(ui, |ui| {
            egui::ScrollArea::vertical().id_salt("config").auto_shrink([false, false]).show(ui, |ui| {
                let w = ui.available_width();
                let (cols, slot): (usize, [usize; 4]) = if w > 1150.0 {
                    (3, [0, 1, 2, 2])
                } else if w > 760.0 {
                    (2, [0, 1, 0, 1])
                } else {
                    (1, [0, 0, 0, 0])
                };
                let head = |ui: &mut Ui, t: &str, note: &str| {
                    ui.add_space(6.0);
                    ui.horizontal(|ui| {
                        ui.label(egui::RichText::new(t).strong().size(widgets::BTN_TEXT + 2.0));
                        ui.label(egui::RichText::new(note).weak().small());
                    });
                };
                ui.columns(cols, |c| {
                    head(&mut c[slot[0]], "output", "saved with the session");
                    self.section_output_options(&mut c[slot[0]]);
                    head(&mut c[slot[1]], "videoping", "the same for every session");
                    self.section_general_config(&mut c[slot[1]]);
                    head(&mut c[slot[2]], "finder", "saved with the session");
                    self.config_folders(&mut c[slot[2]]);
                    head(&mut c[slot[3]], "ai", "the connection; model and effort are in the ai tab");
                    self.config_ai(&mut c[slot[3]]);
                });
            });
        });
    }

    fn section_output_options(&mut self, ui: &mut Ui) {
        let screens = self.screens.clone();
        let gpu = self.gpu_name.clone();
        let ndi_state = match self.r.as_ref() {
            Some(r) if r.ndi_error.is_some() => Err(r.ndi_error.clone().unwrap_or_default()),
            Some(r) => Ok(r.ndi.as_ref().map(|n| n.lib_path.clone())),
            None => Ok(None),
        };
        ui.vertical(|ui| {
            let o = &mut self.s.output;
            widgets::config_group(ui, "picture", |ui| {
                widgets::config_row(ui, "resolution", |ui| {
                    let res = [(1280, 720), (1920, 1080), (2560, 1440), (3840, 2160)];
                    egui::ComboBox::from_id_salt("out_res").selected_text(format!("{}x{}", o.width, o.height)).show_ui(ui, |ui| {
                        for (w, h) in res {
                            if ui.selectable_label(o.width == w && o.height == h, format!("{w}x{h}")).clicked() {
                                o.width = w;
                                o.height = h;
                            }
                        }
                    });
                });
                widgets::config_row(ui, "frame rate", |ui| {
                    ui.spacing_mut().item_spacing.x = 2.0;
                    for f in [25, 30, 50, 60] {
                        if widgets::choice(ui, o.fps == f, &f.to_string()).on_hover_text("output frame rate (screen, NDI, recording)").clicked() {
                            o.fps = f;
                        }
                    }
                });
            });
            widgets::config_group(ui, "screen", |ui| {
                widgets::config_row(ui, "screen", |ui| {
                    ui.spacing_mut().item_spacing.x = 2.0;
                    for (k, (idx, d)) in screens.iter().enumerate() {
                        if widgets::choice(ui, o.screen == *idx, &(k + 1).to_string()).on_hover_text(format!("fullscreen output goes here: {d}")).clicked() {
                            o.screen = *idx;
                        }
                    }
                    if screens.is_empty() {
                        ui.label(egui::RichText::new("(no screens reported)").weak().size(widgets::BTN_TEXT));
                    }
                });
                // the screens with their numbers: exactly where the output goes
                for (k, (idx, d)) in screens.iter().enumerate() {
                    widgets::config_row(ui, "", |ui| {
                        let t = egui::RichText::new(format!("{} {d}", k + 1)).size(widgets::BTN_TEXT);
                        ui.label(if *idx == o.screen { t } else { t.weak() });
                    });
                }
                if !screens.is_empty() && !screens.iter().any(|(idx, _)| *idx == o.screen) {
                    widgets::config_row(ui, "", |ui| {
                        ui.label(egui::RichText::new("the chosen screen is not connected now: choose one above").strong().size(widgets::BTN_TEXT));
                    });
                }
                widgets::config_row(ui, "window", |ui| {
                    ui.checkbox(&mut o.window_open, "output window");
                });
                widgets::config_row(ui, "", |ui| {
                    ui.add_enabled(o.window_open, egui::Checkbox::new(&mut o.fullscreen, "fullscreen"))
                        .on_hover_text("on the chosen screen; F or double-click in the output window");
                });
            });
            widgets::config_group(ui, "NDI", |ui| {
                widgets::config_row(ui, "send", |ui| {
                    ui.checkbox(&mut o.ndi_enabled, "NDI output");
                    match &ndi_state {
                        Err(e) => {
                            ui.colored_label(Color32::RED, "error").on_hover_text(e);
                        }
                        Ok(Some(lib)) => {
                            ui.label(egui::RichText::new("sending").weak()).on_hover_text(lib);
                        }
                        Ok(None) => {}
                    }
                });
                widgets::config_row(ui, "name", |ui| {
                    ui.add(egui::TextEdit::singleline(&mut o.ndi_name).desired_width(ui.available_width()));
                });
                widgets::config_row(ui, "library folder", |ui| {
                    ui.add(egui::TextEdit::singleline(&mut o.ndi_lib_dir).hint_text("empty = default places").desired_width(ui.available_width()))
                        .on_hover_text("folder that contains libndi.so.6, e.g. from the NDI SDK for Linux: lib/x86_64-linux-gnu");
                });
                if let Err(e) = &ndi_state {
                    ui.colored_label(Color32::RED, e);
                }
            });
            widgets::config_group(ui, "GPU", |ui| {
                widgets::config_row(ui, "renders on", |ui| {
                    ui.add(egui::Label::new(egui::RichText::new(&gpu).weak().size(widgets::BTN_TEXT)).truncate()).on_hover_text(&gpu);
                });
                if nvidia_available() {
                    widgets::config_row(ui, "", |ui| {
                        ui.checkbox(&mut o.prefer_nvidia, "NVIDIA (applies on restart)")
                            .on_hover_text("restarts itself with PRIME render offload; one-off: start with --nvidia");
                    });
                }
            });
        });
    }

    /// General config: settings of the program, not of the session (own file, untouched by
    /// save / load / new).
    fn section_general_config(&mut self, ui: &mut Ui) {
        ui.vertical(|ui| {
            let before = self.cfg.clone();
            widgets::config_group(ui, "display", |ui| {
                widgets::config_row(ui, "contrast", |ui| {
                    let tip = "high: brighter text and lines, darker panels; for bright rooms and tired eyes";
                    for (high, name) in [(false, "normal"), (true, "high")] {
                        if widgets::choice(ui, self.cfg.high_contrast == high, name).on_hover_text(tip).clicked() {
                            self.cfg.high_contrast = high;
                        }
                    }
                });
                widgets::config_row(ui, "meters", |ui| {
                    ui.checkbox(&mut self.cfg.meters, "resource meters")
                        .on_hover_text("GPU time, VRAM and clip decoding per slot / effect, totals in the top bar");
                });
                // the prepare grid: columns x rows (e.g. 8 x 8 for a Launchpad / APC mini)
                widgets::config_row(ui, "prepare grid", |ui| {
                    let tip = "columns x rows of the prepare grid, 1-8 each (default 4 x 8, the Bhoreal's columns 2-5; \
                        8 x 8 fits a Launchpad or an APC mini). Clips keep their slot number and move to other pages";
                    ui.add(egui::DragValue::new(&mut self.cfg.grid_cols).range(1..=GRID_MAX).speed(0.05)).on_hover_text(tip);
                    ui.label("x");
                    ui.add(egui::DragValue::new(&mut self.cfg.grid_rows).range(1..=GRID_MAX).speed(0.05)).on_hover_text(tip);
                });
            });
            if (self.cfg.grid_cols, self.cfg.grid_rows) != grid() {
                set_grid(self.cfg.grid_cols, self.cfg.grid_rows);
                self.s.fit_pages();
            }
            let mut add_to_finder = false;
            widgets::config_group(ui, "recording", |ui| {
                widgets::config_row(ui, "format", |ui| {
                    use crate::state::RecFormat;
                    let tips = [
                        (RecFormat::Mp4, "mp4", "H.264 mp4 (hardware encoder): small files; a bake comes out on black"),
                        (RecFormat::Hap, "HAP", "HAP .mov: REC as HAP, a bake as HAP Alpha (keeps the slot's transparency); \
                            plays with almost no CPU, but the files are big (around 10 x H.264)"),
                    ];
                    for (f, name, tip) in tips {
                        if widgets::choice(ui, self.cfg.rec_format == f, name).on_hover_text(tip).clicked() {
                            self.cfg.rec_format = f;
                        }
                    }
                });
                widgets::config_row(ui, "folder", |ui| {
                    let hint = self.cfg.record_dir().display().to_string();
                    ui.add(egui::TextEdit::singleline(&mut self.cfg.record_dir).hint_text(hint).desired_width(ui.available_width()));
                });
                let dir = self.cfg.record_dir();
                if !self.s.finder_roots.contains(&dir) {
                    widgets::config_row(ui, "", |ui| {
                        add_to_finder = widgets::btn(ui, "add to finder").on_hover_text("show the recordings in the finder").clicked();
                    });
                }
            });
            if add_to_finder {
                let dir = self.cfg.record_dir();
                let _ = std::fs::create_dir_all(&dir);
                self.s.finder_roots.push(dir);
                self.rescan_finder();
            }
            self.config_audio(ui);
            widgets::config_group(ui, "MCP (AI control)", |ui| {
                widgets::config_row(ui, "server", |ui| {
                    ui.checkbox(&mut self.cfg.mcp, "on").on_hover_text("lets Claude Code and other MCP clients read and control videoping (localhost only)");
                    if self.cfg.mcp {
                        match (&self.mcp, self.mcp_failed) {
                            (Some(_), _) => ui.label(egui::RichText::new("running").weak()),
                            (None, Some(_)) => ui.label(egui::RichText::new("port not free").color(Color32::RED)),
                            _ => ui.label(""),
                        };
                    }
                });
                if self.cfg.mcp {
                    widgets::config_row(ui, "port", |ui| {
                        ui.add(egui::DragValue::new(&mut self.cfg.mcp_port).range(1024..=65535));
                    });
                    widgets::config_row(ui, "for shows", |ui| {
                        ui.checkbox(&mut self.cfg.mcp_read_only, "read only").on_hover_text("MCP may look, but not change anything");
                    });
                    let cmd = format!("claude mcp add --transport http videoping http://127.0.0.1:{}/mcp", self.cfg.mcp_port);
                    widgets::config_row(ui, "connect", |ui| {
                        ui.add(egui::Label::new(egui::RichText::new(&cmd).monospace().size(10.0).weak()).truncate())
                            .on_hover_text(format!("connect Claude Code (run once in a terminal):\n{cmd}"));
                    });
                    if self.mcp_failed.is_some_and(|p| p != self.cfg.mcp_port) {
                        self.mcp_failed = None; // another port: try again
                    }
                }
            });
            if self.cfg != before && self.selftest.is_none() {
                if let Err(e) = save_config(&self.cfg) {
                    self.set_status(e);
                }
            }
        });
    }

    /// The "audio" group of the general config: the input (listened to, never played), its level
    /// and its performance meter.
    fn config_audio(&mut self, ui: &mut Ui) {
        let devices: Vec<crate::audio::Device> = self.audio_mon.get_or_insert_with(crate::audio::Monitor::new).devices().to_vec();
        let stats = self.audio.as_ref().map(|a| a.stats());
        let meters = self.cfg.meters;
        let (peak, clipped) = (self.audio_peak.0, self.audio_peak.1.is_some_and(|t| t.elapsed().as_secs_f32() < 1.0));
        let err = self.audio_err.as_ref().map(|e| e.0.clone());
        let c = &mut self.cfg;
        widgets::config_group(ui, "audio", |ui| {
            widgets::config_row(ui, "input", |ui| {
                ui.checkbox(&mut c.audio_on, "on").on_hover_text("listens to an audio input (never plays it): its level now, the beat detection later");
                if !c.audio_on {
                    return;
                }
                match (&stats, &err) {
                    (Some(st), _) => {
                        let txt = match st.format {
                            Some((rate, ch, _)) => format!("{} kHz · {ch} ch", rate as f32 / 1000.0),
                            None => "starting".into(),
                        };
                        ui.label(egui::RichText::new(txt).weak().size(widgets::BTN_TEXT));
                        if meters {
                            let level = if st.cpu_percent < 2.0 { 1 } else if st.cpu_percent < 10.0 { 2 } else { 3 };
                            let block = st.format.map(|f| format!("{:.0} ms", f.2)).unwrap_or("-".into());
                            widgets::meter(
                                ui,
                                level,
                                &format!(
                                    "audio input: CPU {:.1} % of one core (capture, conversion, level)\n\
                                     blocks of {block} (the delay it adds), {} blocks\n\
                                     dropped: {}",
                                    st.cpu_percent, st.blocks, st.dropped
                                ),
                            );
                        }
                    }
                    (None, Some(e)) => {
                        ui.colored_label(Color32::RED, "not available").on_hover_text(format!("{e}\n(tried again every 3 s)"));
                    }
                    _ => {}
                }
            });
            widgets::config_row(ui, "device", |ui| {
                let name_of = |key: &str| match devices.iter().find(|d| d.key == key) {
                    _ if key.is_empty() => "system default".to_string(),
                    Some(d) => d.name.clone(),
                    None => format!("{key} (not connected)"),
                };
                egui::ComboBox::from_id_salt("audio_device")
                    .selected_text(name_of(&c.audio_device))
                    .width(ui.available_width())
                    .truncate()
                    .show_ui(ui, |ui| {
                        ui.selectable_value(&mut c.audio_device, String::new(), "system default")
                            .on_hover_text("the input chosen in the desktop's sound settings");
                        let mut was_monitor = false;
                        for d in &devices {
                            if d.monitor && !was_monitor {
                                ui.separator();
                                was_monitor = true;
                            }
                            let tip = if d.monitor { "what this output plays (e.g. music on this computer)" } else { "an input (microphone, line in, audio interface)" };
                            ui.selectable_value(&mut c.audio_device, d.key.clone(), &d.name).on_hover_text(tip);
                        }
                    });
            });
            let chans = stats
                .as_ref()
                .and_then(|s| s.format.map(|f| f.1))
                .or_else(|| devices.iter().find(|d| d.key == c.audio_device).map(|d| d.channels))
                .unwrap_or(2);
            if chans > 1 {
                widgets::config_row(ui, "channel", |ui| {
                    let label = |n: u32| if n == 0 { "all (mixed)".to_string() } else { format!("{n}") };
                    egui::ComboBox::from_id_salt("audio_channel").selected_text(label(c.audio_channel)).show_ui(ui, |ui| {
                        for n in 0..=chans {
                            ui.selectable_value(&mut c.audio_channel, n, label(n));
                        }
                    });
                });
            }
            widgets::config_row(ui, "gain", |ui| {
                let r = widgets::value_slider(ui, &mut c.audio_gain_db, -24.0, 24.0, false).on_hover_text("gain in dB (right-click: 0 dB)");
                if r.secondary_clicked() {
                    c.audio_gain_db = 0.0;
                }
            });
            widgets::config_row(ui, "offset", |ui| {
                ui.add(egui::DragValue::new(&mut c.audio_offset_ms).range(-300.0..=300.0).speed(1.0).suffix(" ms").fixed_decimals(0))
                    .on_hover_text("auto bpm: moves the beats it hears; − = earlier (e.g. a projector that lags behind the sound), + = later");
            });
            if c.audio_on {
                widgets::config_row(ui, "level", |ui| {
                    let rms = stats.as_ref().map(|s| s.rms).unwrap_or(0.0);
                    widgets::level_bar(ui, peak, rms, clipped);
                });
            }
        });
    }

    /// Prepare preview (col 0) and main output preview (col 1) share one width:
    /// the narrower of the two columns, max 640.
    fn preview_width(&mut self, ui: &Ui, col: usize) -> f32 {
        self.preview_avail[col] = ui.available_width();
        self.preview_avail[0].min(self.preview_avail[1]).clamp(80.0, 640.0)
    }

    /// main output preview (pinned at the top of column 4)
    fn output_preview(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        let w = self.preview_width(ui, 1);
        let (rect, _) = ui.allocate_exact_size(vec2(w, w / self.output_aspect), Sense::hover());
        // the screen: the projection-mapped output when the mapping is on
        let tex = self.r.as_ref().map(|r| r.screen_tex());
        let tid = self.tex_id(frame, tex);
        paint_tex(ui, rect, tid, self.output_aspect);
        if self.s.master.blackout || self.s.master.freeze {
            let t = [(self.s.master.blackout, "BLACKOUT"), (self.s.master.freeze, "FREEZE")]
                .iter()
                .filter(|x| x.0)
                .map(|x| x.1)
                .collect::<Vec<_>>()
                .join(" + ");
            ui.painter().text(rect.left_top() + vec2(4.0, 4.0), egui::Align2::LEFT_TOP, t, egui::FontId::proportional(11.0), Color32::RED);
        }
    }

    fn output_window(&mut self, ctx: &egui::Context, frame: &mut eframe::Frame) {
        if !self.s.output.window_open {
            return;
        }
        let tex = self.r.as_ref().map(|r| r.out.tex);
        let tid = self.tex_id(frame, tex);
        let aspect = self.output_aspect;
        let vid = egui::ViewportId::from_hash_of("videoping-output");
        let fullscreen = self.s.output.fullscreen;
        let mut close = false;
        let mut toggle_fs = false;
        let screen = self.s.output.screen;
        let mut builder = egui::ViewportBuilder::default()
            .with_title("videoping output")
            .with_icon(crate::app_icon())
            .with_inner_size([960.0, 540.0]);
        builder = if fullscreen { builder.with_monitor(screen) } else { builder.with_fullscreen(false) };
        ctx.show_viewport_immediate(
            vid,
            builder,
            |ui, _class| {
                let rect = ui.max_rect();
                let full = ui.ctx().content_rect();
                let rect = if full.is_positive() { full } else { rect };
                paint_tex(ui, rect, tid, aspect);
                ui.input(|i| {
                    if i.viewport().close_requested() {
                        close = true;
                    }
                    if i.key_pressed(egui::Key::F) {
                        toggle_fs = true;
                    }
                    if i.key_pressed(egui::Key::Escape) && fullscreen {
                        toggle_fs = true;
                    }
                });
                if ui.input(|i| i.pointer.button_double_clicked(egui::PointerButton::Primary)) {
                    toggle_fs = true;
                }
            },
        );
        if close {
            self.s.output.window_open = false;
            self.s.output.fullscreen = false;
            self.applied_output = None;
            return;
        }
        if toggle_fs {
            self.s.output.fullscreen = !self.s.output.fullscreen;
        }
        // fullscreen on the chosen screen / back to a window
        let want = (self.s.output.fullscreen, self.s.output.screen);
        if self.applied_output != Some(want) {
            let cmd = if want.0 { egui::ViewportCommand::SetMonitor(want.1) } else { egui::ViewportCommand::Fullscreen(false) };
            ctx.send_viewport_cmd_to(vid, cmd);
            self.applied_output = Some(want);
        }
    }
}

/// Parameter ui: range slider + animation row per parameter.
/// The NAMEs of a shader's inputs, in their order.
/// The NAMEs a favorites list keeps, in their order: an effect's mix first (it sits above the
/// parameters), then the inputs.
fn input_names(info: &IsfInfo) -> Vec<String> {
    let mix = info.is_effect.then(|| crate::favorites::MIX.to_string());
    mix.into_iter().chain(info.inputs.iter().map(|i| i.name.clone())).collect()
}

/// The parameters of a shader. `favs`: its favorite inputs (None: no stars, e.g. the shader
/// editor); with at least one favorite they come first and the others fold away. Returns the
/// NAME of a parameter whose star was clicked.
fn params_ui(ui: &mut Ui, info: &IsfInfo, params: &mut [Param], doc: Option<&crate::shader_doc::Doc>, favs: Option<&[String]>, salt: impl std::hash::Hash + Copy + std::fmt::Debug) -> Option<String> {
    let mut toggled = None;
    let shown: Vec<&isf::Input> = info.inputs.iter().filter(|inp| params.iter().any(|p| p.name == inp.name)).collect();
    let is_fav = |n: &str| favs.is_some_and(|f| f.iter().any(|x| x == n));
    let star = |n: &str| favs.map(|_| is_fav(n));
    if !shown.iter().any(|i| is_fav(&i.name)) {
        for inp in &shown {
            if param_row(ui, info, inp, params, doc, star(&inp.name), salt) {
                toggled = Some(inp.name.clone());
            }
        }
        return toggled;
    }
    for inp in shown.iter().filter(|i| is_fav(&i.name)) {
        if param_row(ui, info, inp, params, doc, Some(true), salt) {
            toggled = Some(inp.name.clone());
        }
    }
    let rest: Vec<&&isf::Input> = shown.iter().filter(|i| !is_fav(&i.name)).collect();
    if !rest.is_empty() {
        ui.add_space(SINGLE_ROW_GAP);
        egui::CollapsingHeader::new(egui::RichText::new(format!("other parameters ({})", rest.len())).weak())
            .id_salt((salt, "other parameters"))
            .default_open(false)
            .show_unindented(ui, |ui| {
                for inp in rest {
                    if param_row(ui, info, inp, params, doc, Some(false), salt) {
                        toggled = Some(inp.name.clone());
                    }
                }
            });
    }
    toggled
}

/// One parameter row (name column with the star, then the control); true = the star was clicked.
fn param_row(ui: &mut Ui, info: &IsfInfo, inp: &isf::Input, params: &mut [Param], doc: Option<&crate::shader_doc::Doc>, star: Option<bool>, salt: impl std::hash::Hash + Copy + std::fmt::Debug) -> bool {
    let Some(p) = params.iter_mut().find(|p| p.name == inp.name) else { return false };
    let mut starred = false;
        // hover text of the name: what it does (the input's DESCRIPTION), range, default
    let tip = doc.and_then(|d| d.param(&inp.label, &inp.name));
    let tip = tip.map(|t| format!("{}\n\n{t}", inp.label)).unwrap_or_else(|| inp.label.clone());
    let row = ui.push_id((salt, &inp.name), |ui| match (&inp.kind, &mut p.value) {
        (InputKind::Float { min, max, .. }, ParamValue::Anim(a)) => starred |= anim_ui(ui, &inp.label, &tip, &mut a[0], *min, *max, false, star),
        (InputKind::Long { min, max, labels, .. }, ParamValue::Anim(a)) => {
            if labels.is_empty() {
                starred |= anim_ui(ui, &inp.label, &tip, &mut a[0], *min, *max, true, star)
            } else {
                // same layout as the sliders: name column, then the control
                single_row(ui, |ui| {
                    starred |= param_label(ui, &inp.label, &tip, star);
                    let cur = a[0].value.round() as i32;
                    let opts: Vec<(i32, String, String)> = labels.iter().map(|(v, l)| (*v, l.clone(), String::new())).collect();
                    if let Some(v) = widgets::choice_row(ui, &cur, &opts) {
                        a[0].value = v as f32;
                    }
                });
            }
        }
        (InputKind::Point2D { min, max, .. }, ParamValue::Anim(a)) if a.len() == 2 => {
            starred |= anim_ui(ui, &format!("{} x", inp.label), &tip, &mut a[0], min[0], max[0], false, star);
            anim_ui(ui, &format!("{} y", inp.label), &tip, &mut a[1], min[1], max[1], false, None);
        }
        (InputKind::Bool { .. }, ParamValue::Bool(b)) => {
            // same layout as the sliders: name column, then the control
            single_row(ui, |ui| {
                starred |= param_label(ui, &inp.label, &tip, star);
                widgets::check(ui, b, ACCENT);
            });
        }
        (InputKind::Event, ParamValue::Bool(b)) => {
            if ui.button(&inp.label).on_hover_text(&tip).clicked() {
                *b = true;
            }
        }
        (InputKind::Color { .. }, ParamValue::Color(c)) => {
            // same layout as the sliders: name column, then the control
            single_row(ui, |ui| {
                starred |= param_label(ui, &inp.label, &tip, star);
                ui.color_edit_button_rgba_unmultiplied(c);
            });
        }
        _ => {}
    });
    // right click on a parameter row (name or control): back to the default of the isf
    // header, as freshly loaded (value, range limits, animation off)
    if std::env::var_os("VIDEOPING_SELFTEST_RESET").is_some() {
        ui.ctx().data_mut(|d| d.insert_temp(egui::Id::unique(("selftest_param_row", &inp.name)), row.response.rect));
    }
    // (rect_contains_pointer: not when a popup or dragged item lies on top of the row)
    // on press, not on click: a click is not counted when the mouse moves a little or the
    // button is held a bit longer
    let right_click = ui.input(|i| i.pointer.button_pressed(egui::PointerButton::Secondary))
        && ui.rect_contains_pointer(row.response.rect);
    if right_click && let Some(d) = isf::default_params(info).into_iter().find(|d| d.name == inp.name) {
        p.value = d.value;
    }
    starred
}

/// Width of the parameter label column.
const PARAM_LABEL_W: f32 = 120.0;

const SAVE_AS_TIP: &str = "save as: a copy of this shader with the current values, animations (and an effect's mix) as its defaults; this one then uses the copy";

/// Extra space above and below a one-line parameter (choice, checkbox, color): a slider takes two
/// lines (bar + play buttons), so without it the one-line rows sit too close to their neighbours.
const SINGLE_ROW_GAP: f32 = 5.0;

/// A one-line parameter row (name column, then the control), with SINGLE_ROW_GAP around it.
fn single_row<R>(ui: &mut Ui, add: impl FnOnce(&mut Ui) -> R) -> egui::InnerResponse<R> {
    ui.add_space(SINGLE_ROW_GAP);
    let r = ui.horizontal_top(add);
    ui.add_space(SINGLE_ROW_GAP);
    r
}

/// A slider parameter; true = its star was clicked.
fn anim_ui(ui: &mut Ui, label: &str, tip: &str, a: &mut AnimParam, min: f32, max: f32, integer: bool, star: Option<bool>) -> bool {
    // the label column spans both rows (slider + play buttons): a name that wraps onto a second
    // line sits next to the play buttons instead of pushing them down
    ui.horizontal_top(|ui| {
        let starred = param_label(ui, label, tip, star);
        ui.vertical(|ui| {
            widgets::range_slider(ui, a, min, max, integer);
            widgets::transport_row(ui, &mut a.mode, &mut a.loop_mode, &mut a.speed, "/s");
        });
        starred
    })
    .inner
}

/// Width of the star in front of a parameter name.
use widgets::STAR_W;

/// Parameter label: left aligned, normal text size, wraps onto a second line if too long.
/// `star`: Some(favorite?) draws ☆ / ★ in front of the name; returns whether it was clicked.
fn param_label(ui: &mut Ui, label: &str, tip: &str, star: Option<bool>) -> bool {
    let mut clicked = false;
    ui.allocate_ui_with_layout(vec2(PARAM_LABEL_W, 0.0), egui::Layout::left_to_right(egui::Align::Min), |ui| {
        ui.set_width(PARAM_LABEL_W);
        ui.spacing_mut().item_spacing.x = 2.0;
        // the star: a favorite's ★ always, the ☆ only while the name or the star is hovered (as in
        // the finder); its space is always there, so the names do not move
        let star_r = star.map(|on| {
            let (r, resp) = ui.allocate_exact_size(vec2(STAR_W, widgets::BTN_TEXT + 4.0), Sense::click());
            if std::env::var_os("VIDEOPING_SELFTEST_FAV").is_some() {
                ui.ctx().data_mut(|d| d.insert_temp(egui::Id::unique(("selftest_star", label)), r));
            }
            (on, r, resp)
        });
        let w = ui.available_width();
        let name = ui
            .allocate_ui_with_layout(vec2(w, 0.0), egui::Layout::top_down(egui::Align::Min), |ui| {
                ui.set_width(w);
                ui.add(egui::Label::new(egui::RichText::new(label).size(widgets::BTN_TEXT)).wrap()).on_hover_ui(|ui| {
                    ui.set_max_width(360.0);
                    ui.label(tip);
                })
            })
            .inner;
        if let Some((on, r, resp)) = star_r {
            if on || resp.hovered() || name.hovered() {
                let c = if on { ACCENT } else if resp.hovered() { widgets::gray(200) } else { widgets::gray(90) };
                ui.painter().text(r.center(), egui::Align2::CENTER_CENTER, if on { "★" } else { "☆" }, egui::FontId::proportional(13.0), c);
            }
            clicked = resp.on_hover_text(if on { "remove from the favorites" } else { "favorite: on top, the other parameters fold away" }).clicked();
        }
    });
    clicked
}

/// "?" (opens the shader's documentation); true = clicked.
fn doc_buttons(ui: &mut Ui, d: &crate::shader_doc::Doc) -> bool {
    let tip = if d.summary.is_empty() { "documentation".to_string() } else { format!("{}\n\n(click: the whole documentation)", d.summary) };
    let clicked = widgets::btn(ui, "?").on_hover_ui(|ui| {
        ui.set_max_width(360.0);
        ui.label(tip);
    }).clicked();
    clicked
}

/// Fit / fill and crop of a live picture (window capture, camera).
fn frame_controls(ui: &mut Ui, fill: &mut bool, crop: &mut [f32; 4]) {
    widgets::config_row(ui, "size", |ui| {
        if let Some(v) = widgets::choice_row(
            ui,
            fill,
            &[
                (false, "fit".into(), "all of the picture, black bars where the shapes differ".into()),
                (true, "fill".into(), "the whole output, what sticks out is cut".into()),
            ],
        ) {
            *fill = v;
        }
    });
    for (i, side) in ["left", "top", "right", "bottom"].iter().enumerate() {
        // the parameters' slider look, without range brackets (a crop is not animated)
        widgets::config_row(ui, &format!("crop {side}"), |ui| {
            widgets::value_slider(ui, &mut crop[i], 0.0, 0.45, true).on_hover_text("cut away this edge (browser bars, title bars, a tool's own controls, black borders)");
        });
    }
}

/// Type badge of a prepare slot.
fn source_badge(src: &SourceKind) -> &'static str {
    match src {
        SourceKind::Clip { .. } => "▶",
        SourceKind::Generator { .. } => "∿",
        SourceKind::Ndi { .. } => "NDI",
        SourceKind::Capture { .. } => "▣",
        SourceKind::Camera { .. } => "◉",
    }
}

/// The screens as the window system lists them, in its order: the fullscreen output on index N
/// goes to the N-th of exactly this list (egui: `available_monitors().nth(N)`). Wayland can list the
/// same screen twice (same name, size, position): it is shown once, with its first index.
fn window_system_screens(w: &eframe::Frame) -> Option<Vec<(usize, String)>> {
    let win = w.winit_window()?;
    let here = win.current_monitor();
    let mut seen: Vec<(String, (u32, u32), (i32, i32))> = vec![];
    let mut out = vec![];
    for (i, m) in win.available_monitors().enumerate() {
        let s = m.size();
        let p = m.position();
        let name = m.name().unwrap_or_else(|| "screen".into());
        let key = (name.clone(), (s.width, s.height), (p.x, p.y));
        if seen.contains(&key) {
            continue;
        }
        seen.push(key);
        let mark = if here.as_ref() == Some(&m) { " · videoping is here" } else { "" };
        out.push((i, format!("{name} · {}×{} · at {}, {}{mark}", s.width, s.height, p.x, p.y)));
    }
    Some(out)
}

/// Is there an NVIDIA GL/EGL driver that PRIME render offload can use?
pub fn nvidia_available() -> bool {
    std::path::Path::new(crate::NVIDIA_EGL_VENDOR).exists()
}

/// Width for a text field followed by a button of width `button_w` on the same line, so the line
/// never gets wider than the column (a too-wide line makes a resizable panel grow by itself).
/// Slider bar width so that bar + value field + `after` (widgets right of it) fill the rest of the line.
fn fill_slider_width(ui: &Ui, after: f32) -> f32 {
    let value_field = ui.spacing().interact_size.x + 8.0;
    (ui.available_width() - value_field - ui.spacing().item_spacing.x - after - 2.0).max(40.0)
}

fn field_width(ui: &Ui, button_w: f32) -> f32 {
    (ui.available_width() - button_w - ui.spacing().item_spacing.x - ui.spacing().button_padding.x * 2.0 - 2.0).max(40.0)
}

fn truncate(s: &str, n: usize) -> String {
    if s.chars().count() <= n {
        s.to_string()
    } else {
        format!("{}…", s.chars().take(n.saturating_sub(1)).collect::<String>())
    }
}

/// egui's built-in fonts lack symbols like ▶ ◀ ↑ ↓ ≡: DejaVu Sans (built in) as fallback.
fn load_symbol_fonts(ctx: &egui::Context) {
    // DejaVu Sans is built in (assets/fonts, license next to it): the symbols show on every
    // distribution, wherever (or whether) it keeps its fonts
    const DEJAVU: &[u8] = include_bytes!("../assets/fonts/DejaVuSans.ttf");
    let mut fonts = egui::FontDefinitions::default();
    let add = |fonts: &mut egui::FontDefinitions, name: &str, data: egui::FontData| {
        fonts.font_data.insert(name.into(), std::sync::Arc::new(data));
        for fam in [egui::FontFamily::Proportional, egui::FontFamily::Monospace] {
            fonts.families.entry(fam).or_default().push(name.into());
        }
    };
    add(&mut fonts, "dejavu", egui::FontData::from_static(DEJAVU));
    // a few rarer symbols: Noto Symbols 2 from the system, when it is there
    for path in ["/usr/share/fonts/truetype/noto/NotoSansSymbols2-Regular.ttf", "/usr/share/fonts/noto/NotoSansSymbols2-Regular.ttf", "/usr/share/fonts/google-noto/NotoSansSymbols2-Regular.ttf"] {
        if let Ok(bytes) = std::fs::read(path) {
            add(&mut fonts, "noto-symbols2", egui::FontData::from_owned(bytes));
            break;
        }
    }
    ctx.set_fonts(fonts);
}

/// The frame of dialogs and windows over the ui (save as, documentation, the quit / new
/// questions): a plum outline and a deep shadow, so they stand out from the panels behind them.
/// Tooltips and menus keep egui's own frame (they sit at what opened them). `modal`: with inner
/// margin (a Modal has no title bar).
fn dialog_frame(ctx: &egui::Context, modal: bool) -> egui::Frame {
    let style = ctx.global_style();
    let f = if modal { egui::Frame::popup(&style).inner_margin(14) } else { egui::Frame::window(&style) };
    f.stroke(egui::Stroke::new(1.5, ACCENT))
        .fill(widgets::gray(24))
        .shadow(egui::Shadow { offset: [0, 8], blur: 28, spread: 2, color: Color32::from_black_alpha(200) })
}

/// A dialog that waits for an answer (quit, new, save as): the rest of the ui dimmed well below
/// it (egui's default backdrop is black at 40 %, this one 70 %), and the plum frame.
fn dialog(ctx: &egui::Context, id: &str) -> egui::Modal {
    egui::Modal::new(egui::Id::unique(id)).frame(dialog_frame(ctx, true)).backdrop_color(Color32::from_black_alpha(180))
}

fn style(ctx: &egui::Context) {
    load_symbol_fonts(ctx);
    ctx.set_visuals(egui::Visuals::dark());
    ctx.global_style_mut(|s| {
        s.spacing.item_spacing = vec2(6.0, 4.0);
        s.spacing.button_padding = vec2(5.0, 2.0);
        s.visuals.selection.bg_fill = ACCENT;
        // less rounded corners on all buttons / fields
        let w = &mut s.visuals.widgets;
        for st in [&mut w.noninteractive, &mut w.inactive, &mut w.hovered, &mut w.active, &mut w.open] {
            st.corner_radius = egui::CornerRadius::same(widgets::BTN_RADIUS);
        }
    });
    widgets::apply_contrast(ctx, false);
}

impl App {
    /// The tab "live": finder | prepare grid | prepare detail | mixer + output.
    fn live_tab(&mut self, ui: &mut Ui, frame: &mut eframe::Frame, ctx: &egui::Context) {
        egui::Panel::left("col1").resizable(true).default_size(260.0).size_range(160.0..=600.0).show(ui, |ui| {
            self.col_finder(ui, frame);
        });
        // prepare grid: wide enough that the master's transport row fits on one line. The panel ids
        // carry a version: new default widths apply once also to a layout saved before (2026-12-01)
        const GRID_W: f32 = 450.0;
        egui::Panel::left("grid_col_v2").resizable(true).default_size(GRID_W).size_range(240.0..=900.0).show(ui, |ui| {
            self.col_grid(ui, frame);
        });
        // prepare detail and the mixer / output column share the rest equally by default
        let detail_w = ((ctx.content_rect().width() - 260.0 - GRID_W) / 2.0).clamp(320.0, 1000.0);
        egui::Panel::left("detail_col_v2").resizable(true).default_size(detail_w).size_range(260.0..=1000.0).show(ui, |ui| {
            // always claim the full width: an empty detail must not shrink the column
            ui.set_min_width(ui.available_width());
            // preview stays on top, the rest scrolls below it
            if let Some(id) = self.prepare_detail_header(ui, frame) {
                ui.add_space(4.0);
                let mut sa = egui::ScrollArea::vertical().id_salt("detail").auto_shrink([false, false]);
                if let Some(y) = self.detail_scroll_to.take() {
                    sa = sa.vertical_scroll_offset(y);
                }
                let out = sa.show(ui, |ui| {
                    self.scroll_content_top = ui.min_rect().top();
                    self.prepare_detail_body(ui, id);
                });
                self.detail_scroll = out.state.clamped_offset().y;
            }
        });
        // mixer + output merged in the last column (takes the remaining width); with the side panels'
        // margins (8 x 2), so its preview and its bottom line up with the other columns (the central
        // panel's own margin is 8 all round)
        egui::CentralPanel::default().frame(egui::Frame::side_top_panel(ui.style())).show(ui, |ui| {
            // main output preview stays on top, the rest scrolls below it
            self.output_preview(ui, frame);
            ui.separator();
            egui::ScrollArea::vertical().id_salt("mixout").auto_shrink([false, false]).show(ui, |ui| {
                self.scroll_content_top = ui.min_rect().top();
                self.col_mixer(ui, frame);
                ui.add_space(6.0);
                self.col_output(ui);
            });
        });
    }
}

#[path = "midi_tab.rs"]
mod midi_tab;
#[path = "midi_ai.rs"]
mod midi_ai;
#[path = "mcp_tools.rs"]
mod mcp_tools;
#[path = "ai_tab.rs"]
mod ai_tab;
#[path = "shader_editor.rs"]
mod shader_editor;
#[path = "mapping_tab.rs"]
mod mapping_tab;

/// Top-level tabs.
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
enum Tab {
    Live,
    Midi,
    Ai,
    Shader,
    Mapping,
    Config,
}

impl eframe::App for App {
    fn ui(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        let ctx = ui.ctx().clone();
        let Some(gl) = frame.gl().cloned() else { return };
        // baked clips whose file is finished: into the next free slot after where they came from
        let mut i = 0;
        while i < self.bake_finishing.len() {
            if self.bake_finishing[i].2.is_finished() {
                let (path, slot, h) = self.bake_finishing.remove(i);
                let _ = h.join();
                let to = self.s.free_slot_after(slot);
                self.add_file_to_slot(&path, &FileKind::Clip, Some(to));
                self.set_status(format!("baked into slot {}: {}", to + 1, path.display()));
            } else {
                i += 1;
            }
        }
        if self.cfg.high_contrast != widgets::high_contrast() {
            widgets::apply_contrast(&ctx, self.cfg.high_contrast);
        }
        self.update_preview(&gl);
        self.render(&gl);

        self.ai_poll(&gl, &ctx);
        self.maps.poll();
        self.vp_poll();
        self.capture_poll();
        self.audio_sync();
        self.sync_fav_infos();
        if let Some(p) = self.edit_request.take() {
            self.shader_open(p);
        }
        if self.tab == Tab::Shader {
            self.shader_poll(&gl);
        }
        egui::Panel::top("top").show(ui, |ui| self.top_bar(ui, &gl));
        // undo / redo keys (not while typing: text fields have their own)
        if matches!(self.tab, Tab::Live | Tab::Mapping | Tab::Midi) && !ctx.text_edit_focused() {
            use egui::{Key, KeyboardShortcut, Modifiers};
            let redo = ctx.input_mut(|i| {
                i.consume_shortcut(&KeyboardShortcut::new(Modifiers::COMMAND | Modifiers::SHIFT, Key::Z)) || i.consume_shortcut(&KeyboardShortcut::new(Modifiers::COMMAND, Key::Y))
            });
            if redo {
                self.undo_redo(true);
            } else if ctx.input_mut(|i| i.consume_shortcut(&KeyboardShortcut::new(Modifiers::COMMAND, Key::Z))) {
                self.undo_redo(false);
            }
        }
        // the output keeps rendering in every tab (render() above)
        match self.tab {
            Tab::Live => self.live_tab(ui, frame, &ctx),
            Tab::Midi => self.midi_tab(ui),
            Tab::Ai => self.ai_tab(ui, frame),
            Tab::Shader => self.shader_tab(ui, frame, &gl),
            Tab::Mapping => self.mapping_tab(ui, frame),
            Tab::Config => self.config_tab(ui),
        }

        self.doc_windows(&ctx);
        self.save_as_window(&ctx);
        self.confirm_new_dialog(&ctx, &gl);
        self.guard_quit(&ctx);
        // the screens (every 3 s: projectors get plugged in during setup)
        if self.screens_read.is_none_or(|t| t.elapsed().as_secs() >= 3) {
            self.screens_read = Some(Instant::now());
            if let Some(s) = window_system_screens(frame) {
                self.screens = s;
            }
        }
        self.output_window(&ctx, frame);
        self.undo_observe(&ctx);
        if self.selftest.is_some() {
            self.selftest_step(&ctx, &gl);
            if let Some(s) = self.script.as_mut() {
                if s.frame(&ctx) {
                    match s.failed.as_deref() {
                        Some(e) => eprintln!("selftest script FAIL: {e}"),
                        None => eprintln!("selftest script: done"),
                    }
                    ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                }
            }
        } else {
            self.autosave();
        }
        ctx.request_repaint();
    }

    /// the self-test must not touch the stored ui layout
    /// self-test: simulated mouse drag of the in-limiter "[" of the prepare-detail timeline
    fn raw_input_hook(&mut self, ctx: &egui::Context, raw: &mut egui::RawInput) {
        // a script drives the mouse alone
        if let Some(s) = self.script.as_mut() {
            s.input(raw);
            return;
        }
        // mapping self-test: mouse + arrow keys on the output view (from 2 s on, one step a frame)
        if std::env::var_os("VIDEOPING_SELFTEST_MAP").is_some() && self.tab == Tab::Mapping {
            use std::sync::atomic::{AtomicU32, Ordering};
            static STEP: AtomicU32 = AtomicU32::new(0);
            if self.selftest.as_ref().is_some_and(|t| t.start.elapsed().as_secs_f32() > 2.0) {
                let step = STEP.fetch_add(1, Ordering::Relaxed);
                self.selftest_map_input(raw, step);
            }
            return;
        }
        // the MIDI self-test plays without the simulated mouse (its clicks select layers too)
        if ["VIDEOPING_SELFTEST_MIDI", "VIDEOPING_SELFTEST_VP", "VIDEOPING_SELFTEST_QUIT", "VIDEOPING_SELFTEST_SESSION", "VIDEOPING_SELFTEST_UNDO", "VIDEOPING_SELFTEST_FOLD", "VIDEOPING_SELFTEST_LAYERMIX"].iter().any(|v| std::env::var_os(v).is_some()) {
            return;
        }
        let in_pt = self.s.selected_instance.and_then(|id| self.s.find(id)).and_then(|i| match &i.source {
            SourceKind::Clip { transport, .. } => Some(transport.in_pt),
            _ => None,
        });
        let pending = self.r.as_ref().map(|r| r.pending_scrub.len()).unwrap_or(0);
        if std::env::var("VIDEOPING_SELFTEST_FX").is_ok() {
            self.selftest_fx_transfer(raw);
            return;
        }
        if std::env::var("VIDEOPING_SELFTEST_RESET").is_ok() {
            self.selftest_param_reset(ctx, raw);
            return;
        }
        if std::env::var("VIDEOPING_SELFTEST_FAV").is_ok() {
            self.selftest_favorites(ctx, raw);
            return;
        }
        if std::env::var("VIDEOPING_SELFTEST_SAVEAS").is_ok() {
            self.selftest_save_as(ctx, raw);
            return;
        }
        if std::env::var("VIDEOPING_SELFTEST_FXMOVE").is_ok() {
            self.selftest_fx_move(ctx, raw);
            return;
        }
        if std::env::var("VIDEOPING_SELFTEST_FOOTPRINT").is_ok() {
            self.selftest_footprint(ctx);
            return;
        }
        let _ = ctx;
        let l2 = (self.s.layers[1].mix.mix_type, self.s.selected_layer);
        let selected = self.s.selected_instance;
        let Some(t) = self.selftest.as_mut() else { return };
        // after the screenshot: click an empty slot -> nothing selected
        // after "new": blackout on, click the brightness slider at ~40 % -> blackout off, fade in
        // then: the selftest session again, the generator (slot 1, made not live) selected; click L3 in
        // the prepare detail -> it plays in L3; click L3 again -> L3 empty
        if t.drag_step >= 32 {
            if t.drag_step > 42 {
                return;
            }
            let step = t.drag_step;
            let r = t.layer_btns[2];
            let btn = |p, pressed| egui::Event::PointerButton { pos: p, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
            match step {
                32 => {
                    let fresh = selftest_session(t);
                    self.s = fresh;
                    self.s.selected_instance = self.s.slots[0].as_ref().map(|i| i.id);
                    self.s.page = 0;
                    // the selftest session has it live in L1 (L3 would be greyed out): off L1 first
                    self.s.layers[0].instance = None;
                }
                34 | 38 => {
                    if let Some(r) = r {
                        raw.events.push(egui::Event::PointerMoved(r.center()));
                    }
                }
                35 | 39 => {
                    if let Some(r) = r {
                        raw.events.push(btn(r.center(), true));
                    }
                }
                36 | 40 => {
                    if let Some(r) = r {
                        raw.events.push(btn(r.center(), false));
                    }
                }
                37 => {
                    let g = self.s.slots[0].as_ref().map(|i| i.id);
                    eprintln!(
                        "selftest layer button: L3 clicked -> L3 = {:?} (expected the generator {:?}), selected layer = L{} (expected L3)",
                        self.s.layers[2].instance,
                        g,
                        self.s.selected_layer + 1
                    );
                }
                41 => eprintln!("selftest layer button: L3 clicked again -> L3 = {:?} (expected None)", self.s.layers[2].instance),
                _ => {}
            }
            if let Some(t) = self.selftest.as_mut() {
                t.drag_step += 1;
            }
            return;
        }
        if t.drag_step >= 27 {
            if let Some(r) = t.brightness_slider {
                let p = egui::pos2(r.left() + r.width() * 0.4, r.center().y);
                let btn = |pressed| egui::Event::PointerButton { pos: p, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
                match t.drag_step {
                    27 => self.s.master.blackout = true,
                    28 => raw.events.push(egui::Event::PointerMoved(p)),
                    29 => raw.events.push(btn(true)),
                    30 => raw.events.push(btn(false)),
                    _ => eprintln!(
                        "selftest fade in: blackout = {} (expected false), brightness = {:.0} % (expected ~40)",
                        self.s.master.blackout,
                        self.s.master.brightness * 100.0
                    ),
                }
            }
            if let Some(t) = self.selftest.as_mut() {
                t.drag_step += 1;
            }
            return;
        }
        if t.drag_step >= 21 {
            if t.start.elapsed().as_secs_f32() < 5.6 || t.drag_step > 26 {
                return;
            }
            let btn = |p: egui::Pos2, pressed| egui::Event::PointerButton { pos: p, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
            match (t.drag_step, t.clear_btn) {
                (21, _) => self.confirm_new = true,
                (22, _) => {
                    let dir = t.dir.clone();
                    ctx.request_screenshot(move |img| {
                        let bytes: Vec<u8> = img.pixels.iter().flat_map(|c| c.to_array()).collect();
                        let _ = std::fs::write(dir.join(format!("ui-new_{}x{}.rgba", img.size[0], img.size[1])), bytes);
                    });
                }
                (23, Some(p)) => raw.events.push(egui::Event::PointerMoved(p)),
                (24, Some(p)) => raw.events.push(btn(p, true)),
                (25, Some(p)) => raw.events.push(btn(p, false)),
                (26, _) => eprintln!(
                    "selftest new: instances = {}, layers loaded = {}, dialog open = {}, finder folders kept = {}, fps kept = {}",
                    self.s.slots.iter().flatten().count(),
                    self.s.layers.iter().filter(|l| l.instance.is_some()).count(),
                    self.confirm_new,
                    !self.s.finder_roots.is_empty(),
                    self.s.output.fps
                ),
                _ => {}
            }
            if let Some(t) = self.selftest.as_mut() {
                t.drag_step += 1;
            }
            return;
        }
        if t.drag_step >= 17 {
            if t.start.elapsed().as_secs_f32() < 5.0 || t.drag_step > 20 {
                return;
            }
            if let Some(p) = t.empty_slot {
                let btn = |pressed| egui::Event::PointerButton { pos: p, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
                match t.drag_step {
                    17 => raw.events.push(egui::Event::PointerMoved(p)),
                    18 => raw.events.push(btn(true)),
                    19 => raw.events.push(btn(false)),
                    _ => {
                        eprintln!("selftest empty slot click: selected instance = {selected:?} (expected None)");
                        // second screenshot: layout with an empty prepare detail
                        let dir = t.dir.clone();
                        ctx.request_screenshot(move |img| {
                            let bytes: Vec<u8> = img.pixels.iter().flat_map(|c| c.to_array()).collect();
                            let _ = std::fs::write(dir.join(format!("ui-empty_{}x{}.rgba", img.size[0], img.size[1])), bytes);
                        });
                    }
                }
            }
            t.drag_step += 1;
            return;
        }
        let Some(tl) = t.timeline else { return };
        if t.start.elapsed().as_secs_f32() < 2.0 {
            return;
        }
        // after the drag: click "Lk" (2nd mix button) of mixer layer L2
        if t.drag_step >= 13 {
            if let Some(m) = t.l2_mix {
                let p = m + vec2(30.0 + 2.0 + 15.0, 9.0);
                let btn = |pressed| egui::Event::PointerButton {
                    pos: p,
                    button: egui::PointerButton::Primary,
                    pressed,
                    modifiers: Default::default(),
                };
                match t.drag_step {
                    13 => raw.events.push(egui::Event::PointerMoved(p)),
                    14 => raw.events.push(btn(true)),
                    15 => raw.events.push(btn(false)),
                    _ => eprintln!("selftest click: L2 mix-type = {:?} (expected LumaKey), selected layer = L{} (expected L2)", l2.0, l2.1 + 1),
                }
            }
            t.drag_step += 1;
            return;
        }
        let in_pt = in_pt.unwrap_or(0.0);
        let track = tl.shrink2(vec2(2.0, 0.0));
        // press 6 px inside the "[" handle, then move 80 px right in 10 steps, release
        let x0 = track.left() + in_pt * track.width() + 6.0;
        let y = tl.center().y;
        let ev = &mut raw.events;
        let pos = |x: f32| egui::pos2(x, y);
        match t.drag_step {
            0 => {
                t.in_before = Some(in_pt);
                ev.push(egui::Event::PointerMoved(pos(x0)));
            }
            1 => ev.push(egui::Event::PointerButton {
                pos: pos(x0),
                button: egui::PointerButton::Primary,
                pressed: true,
                modifiers: Default::default(),
            }),
            2..=11 => {
                let start = t.in_before.unwrap_or(0.0);
                let x = track.left() + start * track.width() + 6.0 + 8.0 * (t.drag_step - 1) as f32;
                ev.push(egui::Event::PointerMoved(pos(x)));
            }
            _ => {
                let start = t.in_before.unwrap_or(0.0);
                let x = track.left() + start * track.width() + 6.0 + 80.0;
                ev.push(egui::Event::PointerButton {
                    pos: pos(x),
                    button: egui::PointerButton::Primary,
                    pressed: false,
                    modifiers: Default::default(),
                });
                eprintln!(
                    "selftest drag: in_pt {:.3} -> {:.3} (expected +{:.3}), scrubs queued: {pending}",
                    start,
                    in_pt,
                    80.0 / track.width()
                );
            }
        }
        t.drag_step += 1;
    }

    fn persist_egui_memory(&self) -> bool {
        self.selftest.is_none()
    }

    fn on_exit(&mut self, gl: Option<&glow::Context>) {
        if self.selftest.is_none() {
            let _ = save_session(&self.s, &self.autosave_path);
        }
        self.maps.flush();
        // midi profile changes of the last half second; the controller leds off
        if let Some(m) = self.midi.as_mut() {
            m.flush();
            m.shutdown();
        }
        if let (Some(r), Some(gl)) = (self.r.as_mut(), gl) {
            r.ndi = None;
            // a running recording is finished before quitting (otherwise the end is cut off)
            if let Some(h) = r.stop_recording(gl) {
                let _ = h.join();
            }
        }
    }
}

/// Self-test (VIDEOPING_SELFTEST=<dir>): builds a session, saves a ui screenshot and an
/// output frame as raw RGBA into <dir>, then quits. Never touches the autosave.
/// Virtual "Bhoreal" for the MIDI self-test: an output videoping reads the pads from, an input
/// that receives the LED feedback.
struct MidiSim {
    out: midir::MidiOutputConnection,
    _leds_in: midir::MidiInputConnection<()>,
    leds: std::sync::Arc<std::sync::Mutex<HashMap<u8, u8>>>,
    step: u32,
    /// a virtual Twister: encoders out, rings in (cc on channel 1)
    tw_out: Option<midir::MidiOutputConnection>,
    _tw_in: Option<midir::MidiInputConnection<()>>,
    rings: std::sync::Arc<std::sync::Mutex<HashMap<u8, u8>>>,
}

/// The midi-ai self-test's controller: pads out (a press whenever the ai listens), LEDs in.
struct MidiAiSim {
    out: midir::MidiOutputConnection,
    _leds_in: midir::MidiInputConnection<()>,
    leds: std::sync::Arc<std::sync::Mutex<Vec<[u8; 3]>>>,
    /// listens answered (the chat item of the last one)
    presses: usize,
    pressed_item: Option<usize>,
    sent: bool,
    reported: bool,
}

struct SelfTest {
    dir: PathBuf,
    start: Instant,
    shot: bool,
    dumped: bool,
    /// rect of the prepare-detail timeline (for the simulated limiter drag)
    timeline: Option<Rect>,
    drag_step: u32,
    in_before: Option<f32>,
    /// top-left of L2's mix buttons (for the simulated click on "Lk")
    l2_mix: Option<egui::Pos2>,
    closing: bool,
    /// center of an empty prepare slot (simulated click -> deselect)
    empty_slot: Option<egui::Pos2>,
    /// center of "clear everything" in the "new" dialog
    clear_btn: Option<egui::Pos2>,
    /// rect of the brightness slider (blackout -> fade in test)
    brightness_slider: Option<Rect>,
    /// rects of the L1 L2 L3 buttons in the prepare detail (load / unload test)
    layer_btns: [Option<Rect>; 3],
    /// recording test: 0 = not started, 1 = recording, 2 = stopped, 3 = finder checked
    rec_step: u8,
    rec_file: Option<PathBuf>,
    rec_stopped_at: Option<f32>,
    control_done: bool,
    midi_sim: Option<MidiSim>,
    /// VIDEOPING_SELFTEST_MIDIAI: a virtual controller without a profile, the ai maps it
    midi_ai_sim: Option<MidiAiSim>,
    prep0: u64,
    /// "≡" handle of the first clip effect / output effect stack (effect transfer test)
    fx_handle: Option<egui::Pos2>,
    out_fx: Option<Rect>,
    /// (video frames, ui frames) at t = 2 s, ui frame counter
    at2s: Option<(u64, u64)>,
    ui_frames: u64,
}

fn selftest_session(t: &SelfTest) -> Session {
    let mut s = Session::default();
    let mut rng = Rng::new();
    let root = std::env::current_dir().unwrap_or_default();
    let gen_path = root.join("isf-pack/generators/hex-pulse.fs");
    let fx_path = std::env::var("VIDEOPING_SELFTEST_EFFECT")
        .map(PathBuf::from)
        .unwrap_or_else(|_| root.join("isf-pack/effects/color-adjust.fs"));
    // the favorites test stars a copy in the self-test folder (never the pack)
    let fx_path = if std::env::var_os("VIDEOPING_SELFTEST_FAV").is_some() || std::env::var_os("VIDEOPING_SELFTEST_SAVEAS").is_some() {
        let copy = t.dir.join("fav-pixelate.fs");
        let _ = std::fs::copy(root.join("isf-pack/effects/pixelate.fs"), &copy);
        copy
    } else {
        fx_path
    };
    let clip = std::env::var("VIDEOPING_SELFTEST_CLIP").map(PathBuf::from).unwrap_or_else(|_| t.dir.join("testclip.mp4"));
    let gen_info = isf::parse_info(&gen_path).expect("generator").0;
    let fx_info = isf::parse_info(&fx_path).expect("effect").0;
    let gen_id = s.new_id();
    s.slots[0] = Some(Instance {
        id: gen_id,
        name: "hex-pulse".into(),
        source: SourceKind::Generator { path: gen_path, params: isf::default_params(&gen_info) },
        effects: vec![],
        seed: rng.next_f32(),
    });
    let clip_id = s.new_id();
    let fx_uid = s.new_id();
    let fx2_uid = s.new_id();
    s.slots[8] = Some(Instance {
        id: clip_id,
        name: "testclip".into(),
        source: SourceKind::Clip { path: clip, transport: ClipTransport { in_pt: 0.2, out_pt: 0.85, ..Default::default() } },
        effects: vec![EffectInst {
            uid: fx_uid,
            path: fx_path,
            active: true,
            mix: Mix::default(), mix_anim: None,
            params: isf::default_params(&fx_info),
            seed: rng.next_f32(),
            open: true,
        }, EffectInst {
            // second effect, folded in (shows mix controls only)
            uid: fx2_uid,
            path: root.join("isf-pack/effects/color-adjust.fs"),
            active: false,
            mix: Mix { mix_type: MixType::Add, amount: 0.5, rgb: [true, false, true] }, mix_anim: None,
            params: isf::default_params(&fx_info),
            seed: rng.next_f32(),
            open: false,
        }],
        seed: rng.next_f32(),
    });
    // VIDEOPING_SELFTEST_DOC=<effect .fs>: that effect first on the clip, its
    // documentation window open (screenshot of the shader docs)
    if let Ok(p) = std::env::var("VIDEOPING_SELFTEST_DOC") {
        let path = PathBuf::from(p);
        if let (Ok((info, _)), Some(fx)) = (isf::parse_info(&path), s.slots[8].as_mut().and_then(|i| i.effects.first_mut())) {
            fx.params = isf::default_params(&info);
            fx.path = path;
        }
    }
    s.layers[0].instance = Some(gen_id);
    s.layers[0].mix.mix_type = match std::env::var("VIDEOPING_SELFTEST_L1MIX").as_deref() {
        Ok("ilk") => MixType::InvLumaKey,
        Ok("a") => MixType::Alpha,
        Ok("ad") => MixType::Add,
        _ => MixType::LumaKey,
    };
    s.layers[1].instance = Some(clip_id);
    // VIDEOPING_SELFTEST_LONGNAME: a very long clip name (slot name must not run under the ×)
    if std::env::var_os("VIDEOPING_SELFTEST_LONGNAME").is_some() {
        if let Some(i) = s.slots[8].as_mut() {
            i.name = "a very long clip name from videopong festival 2026 final cut".into();
        }
    }
    // VIDEOPING_SELFTEST_L1=clip: clip in layer 1 (over the generator), VIDEOPING_SELFTEST_L1AMOUNT:
    // its mix in % (luma fade check: the clip has several brightness levels)
    if std::env::var("VIDEOPING_SELFTEST_L1").as_deref() == Ok("clip") {
        s.layers[0].instance = Some(clip_id);
        s.layers[1].instance = Some(gen_id);
    }
    if let Some(a) = std::env::var("VIDEOPING_SELFTEST_L1AMOUNT").ok().and_then(|v| v.parse::<f32>().ok()) {
        s.layers[0].set_mix(a / 100.0);
    }
    s.selected_instance = Some(clip_id);
    // finder: only the repo shaders and the self-test folder (no private files in screenshots)
    s.finder_roots = vec![root.join("isf-pack"), t.dir.clone()];
    // VIDEOPING_SELFTEST_FINDER=<search>: two favorites, that search typed (screenshot of the finder)
    if std::env::var_os("VIDEOPING_SELFTEST_FINDER").is_some() {
        s.finder_favs = vec![root.join("isf-pack/effects/color-adjust.fs"), root.join("isf-pack/effects/trails.fs")];
    }
    // VIDEOPING_SELFTEST_PREPARE=<generator .fs>: a (heavy) generator in slot 3, selected but not
    // live -> prepare priority test
    if let Ok(p) = std::env::var("VIDEOPING_SELFTEST_PREPARE") {
        let path = PathBuf::from(p);
        if let Ok((info, _)) = isf::parse_info(&path) {
            let id = s.new_id();
            s.slots[2] = Some(Instance {
                id,
                name: isf::display_name(&path),
                source: SourceKind::Generator { params: isf::default_params(&info), path },
                effects: vec![],
                seed: rng.next_f32(),
            });
            s.selected_instance = Some(id);
        }
    }
    // MIDI test: a copy of the generator that is not live (to load with a pad)
    if std::env::var_os("VIDEOPING_SELFTEST_MIDI").is_some() {
        s.duplicate_slot(0, &mut rng);
    }
    s.output.ndi_enabled = std::env::var("VIDEOPING_SELFTEST_NDI").is_ok();
    if let Some(fps) = std::env::var("VIDEOPING_SELFTEST_FPS").ok().and_then(|f| f.parse().ok()) {
        s.output.fps = fps;
    }
    s
}

impl App {
    /// VIDEOPING_SELFTEST_FX: drag the first clip effect by its handle onto the output effects.
    fn selftest_fx_transfer(&mut self, raw: &mut egui::RawInput) {
        let counts = |s: &Session| {
            let clip = s.selected_instance.and_then(|id| s.find(id)).map(|i| i.effects.len()).unwrap_or(0);
            (clip, s.output_effects.len())
        };
        let (clip_n, out_n) = counts(&self.s);
        let Some(t) = self.selftest.as_mut() else { return };
        let (Some(h), Some(out)) = (t.fx_handle, t.out_fx) else { return };
        if t.start.elapsed().as_secs_f32() < 2.0 || t.drag_step > 16 {
            return;
        }
        let target = out.center();
        let pos = |k: f32| h + (target - h) * k;
        let btn = |p: egui::Pos2, pressed| egui::Event::PointerButton { pos: p, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
        match t.drag_step {
            0 => {
                eprintln!("selftest fx transfer: before clip effects = {clip_n}, output effects = {out_n}");
                raw.events.push(egui::Event::PointerMoved(h));
            }
            1 => raw.events.push(btn(h, true)),
            2..=13 => raw.events.push(egui::Event::PointerMoved(pos((t.drag_step - 1) as f32 / 12.0))),
            14 => raw.events.push(btn(target, false)),
            16 => eprintln!("selftest fx transfer: after  clip effects = {clip_n}, output effects = {out_n} (expected one moved)"),
            _ => {}
        }
        t.drag_step += 1;
    }

    /// VIDEOPING_SELFTEST_FOOTPRINT=<dir>[:<dir>...]: the GPU time of every shader there, as the
    /// resource meter sees it: a generator live in L1 (its own time), an effect as the only effect
    /// on the clip in L2 (the effect's time); 3 s each, then the meter's step at the 60 fps budget
    /// (features.md "footprint"). Prints one line per shader, then quits.
    fn selftest_footprint(&mut self, ctx: &egui::Context) {
        let Some(t) = self.selftest.as_mut() else { return };
        let secs = t.start.elapsed().as_secs_f32();
        if secs < 2.0 {
            return;
        }
        let files: Vec<PathBuf> = {
            let mut v: Vec<PathBuf> = std::env::var("VIDEOPING_SELFTEST_FOOTPRINT")
                .unwrap_or_default()
                .split(':')
                .flat_map(|d| std::fs::read_dir(d).into_iter().flatten().flatten().map(|e| e.path()))
                .filter(|p| p.extension().is_some_and(|e| e == "fs"))
                .collect();
            v.sort();
            v
        };
        // step k: shader k is set up at 2 + 3k s, read at 2 + 3k + 2.8 s
        let k = ((secs - 2.0) / 3.0) as usize;
        let step = t.drag_step as usize;
        let (gen_id, clip_id) = (self.s.layers[0].instance, self.s.layers[1].instance);
        if k >= files.len() {
            if step == 2 * files.len() {
                eprintln!("selftest footprint: done");
                t.drag_step += 1;
                ctx.send_viewport_cmd(egui::ViewportCommand::Close);
            }
            return;
        }
        let f = &files[k];
        let into = (secs - 2.0) - 3.0 * k as f32;
        if step == 2 * k {
            // set up
            t.drag_step += 1;
            let Ok((info, _)) = isf::parse_info(f) else { return };
            if info.is_effect {
                if let Some(fx) = self.new_effect(f) {
                    if let Some(c) = clip_id.and_then(|id| self.s.find_mut(id)) {
                        c.effects = vec![fx];
                    }
                }
            } else if let Some(g) = gen_id.and_then(|id| self.s.find_mut(id)) {
                g.source = SourceKind::Generator { path: f.clone(), params: isf::default_params(&info) };
                if let Some(c) = clip_id.and_then(|id| self.s.find_mut(id)) {
                    c.effects.clear();
                }
            }
        } else if step == 2 * k + 1 && into > 2.8 {
            t.drag_step += 1;
            let Some(r) = self.r.as_ref() else { return };
            let effect = isf::classify(f) == Some(FileKind::Effect);
            let ms = if effect {
                clip_id.and_then(|id| self.s.find(id)).and_then(|c| c.effects.first()).and_then(|fx| r.meter.ms(meter::Key::Fx(fx.uid)))
            } else {
                gen_id.and_then(|id| r.meter.ms(meter::Key::Src(id)))
            };
            let budget = 1000.0 / 60.0;
            match ms {
                Some(ms) => eprintln!(
                    "selftest footprint {}: {ms:.2} ms ({:.0} % of a 60 fps frame) -> {}",
                    f.display(),
                    ms / budget * 100.0,
                    ["", "light", "medium", "heavy"][meter::gpu_level(ms, budget) as usize]
                ),
                None => eprintln!("selftest footprint {}: no reading", f.display()),
            }
        }
    }

    /// VIDEOPING_SELFTEST_SAVEAS: the clip effect (a copy of pixelate in the self-test folder) gets
    /// a value, an animation and an Add mix; real click on "save as…", Enter in the dialog; then
    /// the file, the switch to it, and the copy added again (same values, animation, mix).
    /// VIDEOPING_SELFTEST_FXMOVE=1: real clicks on the effect arrows of the selected instance (the test
    /// session's clip has two): ↓ of the first, then ↑ of the (new) second; prints the order each time.
    fn selftest_fx_move(&mut self, ctx: &egui::Context, raw: &mut egui::RawInput) {
        let Some(t) = self.selftest.as_mut() else { return };
        if t.start.elapsed().as_secs_f32() < 2.0 || t.drag_step > 20 {
            return;
        }
        let step = t.drag_step;
        t.drag_step += 1;
        let Some(id) = self.s.selected_instance else { return };
        let order: Vec<u64> = self.s.find(id).map(|i| i.effects.iter().map(|e| e.uid).collect()).unwrap_or_default();
        let arrows = |i: usize| -> Option<(Rect, Rect)> { ctx.data(|d| d.get_temp(egui::Id::unique(("selftest_fx_arrows", i)))) };
        let click = |pos, pressed| egui::Event::PointerButton { pos, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
        match step {
            0 => eprintln!("selftest fx move: order {order:?}"),
            1 | 2 | 3 => {
                if let Some((_, down)) = arrows(0) {
                    raw.events.push(match step {
                        1 => egui::Event::PointerMoved(down.center()),
                        2 => click(down.center(), true),
                        _ => click(down.center(), false),
                    });
                }
            }
            6 => eprintln!("selftest fx move: after ↓ of the first: {order:?} (expected the two swapped)"),
            7 | 8 | 9 => {
                if let Some((up, _)) = arrows(1) {
                    raw.events.push(match step {
                        7 => egui::Event::PointerMoved(up.center()),
                        8 => click(up.center(), true),
                        _ => click(up.center(), false),
                    });
                }
            }
            12 => eprintln!("selftest fx move: after ↑ of the second: {order:?} (expected the first order again)"),
            _ => {}
        }
    }

    fn selftest_save_as(&mut self, ctx: &egui::Context, raw: &mut egui::RawInput) {
        let Some(t) = self.selftest.as_mut() else { return };
        if t.start.elapsed().as_secs_f32() < 2.0 || t.drag_step > 40 {
            return;
        }
        let dir = t.dir.clone();
        let step = t.drag_step;
        // "hold": the dialog stays open until 6 s (the screenshot at 4.5 s shows it)
        let hold = std::env::var("VIDEOPING_SELFTEST_SAVEAS").is_ok_and(|v| v == "hold") && t.start.elapsed().as_secs_f32() < 6.0;
        if !(step == 8 && hold) {
            t.drag_step += 1;
        }
        if step == 8 && hold {
            return;
        }
        let btn: Option<Rect> = ctx.data(|d| d.get_temp(egui::Id::unique("selftest_save_as")));
        let click = |pos, pressed| egui::Event::PointerButton { pos, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
        let Some(id) = self.s.selected_instance else { return };
        match (step, btn) {
            (0, _) => {
                let Some(fx) = self.s.find_mut(id).and_then(|i| i.effects.first_mut()) else { return };
                for p in fx.params.iter_mut() {
                    match (p.name.as_str(), &mut p.value) {
                        ("size", ParamValue::Anim(a)) => {
                            a[0].value = 30.0;
                            a[0].lo = 20.0;
                            a[0].hi = 60.0;
                            a[0].mode = crate::state::PlayMode::Forward;
                            a[0].loop_mode = crate::state::LoopMode::Bounce;
                        }
                        ("shape", ParamValue::Anim(a)) => a[0].value = 1.0,
                        _ => {}
                    }
                }
                fx.mix.mix_type = MixType::Add;
                fx.set_mix(0.7);
                eprintln!("selftest save as: effect {} set (size 20..60 bounce, shape 1, Add 70 %)", fx.path.display());
            }
            (2, Some(r)) => raw.events.push(egui::Event::PointerMoved(r.center())),
            (3, Some(r)) => raw.events.push(click(r.center(), true)),
            (4, Some(r)) => raw.events.push(click(r.center(), false)),
            (8, _) => {
                let name = self.save_as.as_ref().map(|s| s.name.clone());
                eprintln!("selftest save as: dialog open = {}, name {:?} (expected \"fav-pixelate 2\")", self.save_as.is_some(), name);
                raw.events.push(egui::Event::Key { key: egui::Key::Enter, physical_key: None, pressed: true, repeat: false, modifiers: egui::Modifiers::NONE });
            }
            (12, _) => {
                let dest = dir.join("fav-pixelate 2.fs");
                let h = std::fs::read_to_string(&dest).ok().and_then(|s| isf::header(&s).ok());
                let def = |n: &str| h.as_ref().and_then(|h| h["INPUTS"].as_array()?.iter().find(|i| i["NAME"] == n).map(|i| i["DEFAULT"].clone()));
                let vp = h.as_ref().map(|h| h["VIDEOPING"].clone()).unwrap_or_default();
                let path_now = self.s.find(id).and_then(|i| i.effects.first()).map(|f| f.path.clone());
                eprintln!(
                    "selftest save as: dialog closed = {}, file {} = {}, DEFAULT size {:?} shape {:?} (expected the value at that moment, 20..60, and 1), anim size lo/hi {:?}/{:?}, mix {:?}, from {:?}",
                    self.save_as.is_none(),
                    dest.display(),
                    dest.exists(),
                    def("size"),
                    def("shape"),
                    vp["anim"]["size"][0]["lo"],
                    vp["anim"]["size"][0]["hi"],
                    vp["mix"]["mix_type"],
                    vp["from"]
                );
                eprintln!("selftest save as: the effect now uses {:?} (expected the copy), status {:?}", path_now, self.status);
                // the copy added again: the same look
                self.add_effect(Owner::Instance(id), &dest);
            }
            (20, _) => {
                let shader_err = self.r.as_ref().and_then(|r| r.shader_error(&dir.join("fav-pixelate 2.fs")).map(|e| e.to_string()));
                if let Some(fx2) = self.s.find(id).and_then(|i| i.effects.last()) {
                    let a = fx2.params.iter().find(|p| p.name == "size").and_then(|p| if let ParamValue::Anim(a) = &p.value { Some(a[0].clone()) } else { None });
                    eprintln!(
                        "selftest save as: added again: size {:?} (expected 20..60 Forward Bounce), mix {:?} {:.2} (expected Add 0.70), compile error {:?} (expected None)",
                        a.map(|a| (a.value, a.lo, a.hi, a.mode, a.loop_mode)),
                        fx2.mix.mix_type,
                        fx2.mix_anim.as_ref().map(|m| m.value).unwrap_or(fx2.mix.amount),
                        shader_err
                    );
                }
            }
            _ => {}
        }
    }

    /// VIDEOPING_SELFTEST_FAV: real clicks on the stars of the clip effect (a copy of pixelate in
    /// the self-test folder): star "Shape" (-> into the header, the others fold away, no
    /// recompile), then make the file read-only and unstar it (-> the config, the header stays).
    fn selftest_favorites(&mut self, ctx: &egui::Context, raw: &mut egui::RawInput) {
        let Some(t) = self.selftest.as_mut() else { return };
        if t.start.elapsed().as_secs_f32() < 2.0 || t.drag_step > 400 {
            return;
        }
        let file = t.dir.join("fav-pixelate.fs");
        let star: Option<Rect> = ctx.data(|d| d.get_temp(egui::Id::unique(("selftest_star", "Shape"))));
        let size_id = egui::Id::unique(("selftest_star", "Pixel size (px)"));
        let btn = |pos, pressed| egui::Event::PointerButton { pos, button: egui::PointerButton::Primary, pressed, modifiers: Default::default() };
        let header_favs = || std::fs::read_to_string(&file).ok().and_then(|s| isf::header(&s).ok()).and_then(|h| crate::favorites::from_header(&h));
        let reloads = self.r.as_ref().map(|r| r.hot_reloads).unwrap_or(0);
        let since = t.start.elapsed().as_secs_f32();
        // steps advance one per frame; the waits are in seconds (the renderer checks files once a second)
        let at = |s: f32| since >= s;
        let step = t.drag_step;
        let mut next = true;
        match (step, star) {
            (0, _) => eprintln!("selftest favorites: before: header {:?}, Pixel size star shown = {}", header_favs(), ctx.data(|d| d.get_temp::<Rect>(size_id)).is_some()),
            (1, Some(r)) => raw.events.push(egui::Event::PointerMoved(r.center())),
            (2, Some(r)) => raw.events.push(btn(r.center(), true)),
            (3, Some(r)) => raw.events.push(btn(r.center(), false)),
            (4, _) => ctx.data_mut(|d| d.remove::<Rect>(size_id)),
            (5, _) => next = at(5.0),
            (6, _) => {
                eprintln!(
                    "selftest favorites: Shape starred: header {:?} (expected [\"shape\"]), Pixel size folded away = {} (expected true), hot reloads after 3 s = {reloads} (expected 0)",
                    header_favs(),
                    ctx.data(|d| d.get_temp::<Rect>(size_id)).is_none()
                );
                if let Ok(m) = std::fs::metadata(&file) {
                    let mut p = m.permissions();
                    p.set_readonly(true);
                    let _ = std::fs::set_permissions(&file, p);
                }
            }
            (7, Some(r)) => raw.events.push(egui::Event::PointerMoved(r.center())),
            (8, Some(r)) => raw.events.push(btn(r.center(), true)),
            (9, Some(r)) => raw.events.push(btn(r.center(), false)),
            (12, _) => {
                let cfg = std::fs::read_to_string(t.dir.join("favorites.json")).unwrap_or_default();
                let n = self.favs.get(&file).len();
                eprintln!(
                    "selftest favorites: read-only, Shape unstarred: header {:?} (expected unchanged [\"shape\"]), config {} (expected the path with []), favorites now {n} (expected 0), status {:?}",
                    header_favs(),
                    cfg.split_whitespace().collect::<Vec<_>>().join(" "),
                    self.status
                );
                // writable again (as copied), then a real change of the code: that one recompiles
                {
                    use std::os::unix::fs::PermissionsExt;
                    let _ = std::fs::set_permissions(&file, std::fs::Permissions::from_mode(0o644));
                }
                if let Ok(src) = std::fs::read_to_string(&file) {
                    let _ = std::fs::write(&file, format!("{src}\n// changed by the self-test\n"));
                }
            }
            (13, _) => next = at(9.0),
            (14, _) => eprintln!("selftest favorites: after a change of the code: hot reloads = {reloads} (expected 1)"),
            _ => {}
        }
        if next {
            t.drag_step += 1;
        }
    }

    /// VIDEOPING_SELFTEST_RESET: change the first parameter of the first clip effect, then
    /// right click its row -> back to the default.
    fn selftest_param_reset(&mut self, ctx: &egui::Context, raw: &mut egui::RawInput) {
        let Some(t) = self.selftest.as_mut() else { return };
        if t.start.elapsed().as_secs_f32() < 2.0 || t.drag_step > 17 {
            return;
        }
        let Some(fx) = self.s.selected_instance.and_then(|id| self.s.find_mut(id)).and_then(|i| i.effects.first_mut()) else { return };
        let Some(p) = fx.params.iter_mut().find(|p| matches!(p.value, ParamValue::Anim(_))) else { return };
        let ParamValue::Anim(a) = &mut p.value else { return };
        let rect: Option<Rect> = ctx.data(|d| d.get_temp(egui::Id::unique(("selftest_param_row", &p.name))));
        let btn = |pos, pressed| egui::Event::PointerButton { pos, button: egui::PointerButton::Secondary, pressed, modifiers: Default::default() };
        let slider_pos = |r: Rect| egui::pos2(r.left() + PARAM_LABEL_W + (r.width() - PARAM_LABEL_W) * 0.3, r.top() + widgets::BAR_H / 2.0);
        match (t.drag_step, rect) {
            (0, _) => {
                a[0].lo = (a[0].lo + a[0].hi) / 2.0;
                a[0].value = a[0].hi;
                eprintln!("selftest param reset: {} set to value {} range {}..{}", p.name, a[0].value, a[0].lo, a[0].hi);
            }
            // on the slider bar itself (top of the row, right of the label column); a real
            // press: held for some frames, the mouse moves a little
            (2, Some(r)) => raw.events.push(egui::Event::PointerMoved(slider_pos(r))),
            (3, Some(r)) => raw.events.push(btn(slider_pos(r), true)),
            (4..=14, Some(r)) => raw.events.push(egui::Event::PointerMoved(slider_pos(r) + egui::vec2((t.drag_step % 3) as f32, 0.0))),
            (15, Some(r)) => raw.events.push(btn(slider_pos(r), false)),
            (3..=16, _) => eprintln!("selftest param reset: step {} value {}", t.drag_step, a[0].value),
            (17, _) => eprintln!(
                "selftest param reset: {} after right click = value {} range {}..{} (expected the default)",
                p.name, a[0].value, a[0].lo, a[0].hi
            ),
            _ => {}
        }
        t.drag_step += 1;
    }

    fn selftest_midi_ai(&mut self) {
        use midir::os::unix::{VirtualInput, VirtualOutput};
        let secs = self.selftest.as_ref().map(|t| t.start.elapsed().as_secs_f32()).unwrap_or(0.0);
        static NO_PORTS: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
        let Some(t) = self.selftest.as_mut() else { return };
        if NO_PORTS.load(std::sync::atomic::Ordering::Relaxed) {
            return;
        }
        if t.midi_ai_sim.is_none() {
            if secs < 0.5 {
                return;
            }
            let leds: std::sync::Arc<std::sync::Mutex<Vec<[u8; 3]>>> = Default::default();
            let l2 = leds.clone();
            let out = midir::MidiOutput::new("vp-selftest ctrl").ok().and_then(|o| o.create_virtual("vp-selftest ctrl").ok());
            let inp = midir::MidiInput::new("vp-selftest ctrl").ok().and_then(|i| {
                i.create_virtual(
                    "vp-selftest ctrl",
                    move |_, b, _| {
                        if b.len() == 3 {
                            l2.lock().unwrap().push([b[0], b[1], b[2]]);
                        }
                    },
                    (),
                )
                .ok()
            });
            match (out, inp) {
                (Some(out), Some(inp)) => t.midi_ai_sim = Some(MidiAiSim { out, _leds_in: inp, leds, presses: 0, pressed_item: None, sent: false, reported: false }),
                _ => {
                    if !NO_PORTS.swap(true, std::sync::atomic::Ordering::Relaxed) {
                        eprintln!("selftest midi ai: no virtual MIDI ports (ALSA sequencer missing?)");
                    }
                }
            }
            return;
        }
        // the controller found: select it, open the ai column, ask
        let port = self.midi.as_ref().and_then(|m| m.devices().into_iter().find(|d| d.0.contains("vp-selftest ctrl")).map(|d| d.0));
        let Some(port) = port else { return };
        let sim = self.selftest.as_mut().and_then(|t| t.midi_ai_sim.as_mut()).expect("made above");
        if !sim.sent && secs > 9.0 {
            sim.sent = true;
            self.tab = Tab::Midi;
            self.midi_sel_port = Some(port.clone());
            self.midi_show_ai = true;
            self.ai_selftest_send(ai_tab::Which::Midi, "pads: top left = slot 1, top right = blackout, bottom left = select layer 1; the first fader = layer 1 mix");
            return;
        }
        // listening: press the pad the mock asked for (top left, top right, bottom left, then the
        // check press on the top right pad, which is bound to blackout: it must not fire)
        let pads = [56u8, 63, 0, 63];
        let sim = self.selftest.as_mut().and_then(|t| t.midi_ai_sim.as_mut()).expect("made above");
        if let Some(l) = self.midi_listen.as_ref() {
            if sim.pressed_item != Some(l.item) && l.started.elapsed().as_secs_f32() > 0.5 {
                sim.pressed_item = Some(l.item);
                let n = pads[sim.presses.min(pads.len() - 1)];
                sim.presses += 1;
                let _ = sim.out.send(&[0x90, n, 100]);
                let _ = sim.out.send(&[0x80, n, 0]);
            }
            return;
        }
        if sim.sent && !sim.reported && !self.ai_midi.busy() && secs > 12.0 {
            sim.reported = true;
            let (leds, test) = sim.leds.lock().map(|l| (l.len(), l.iter().position(|m| *m == [0x90, 56, 5]).map(|i| {
                // what pad 56 got after the test color: the state again (slot 1 empty: 0), only after the hold
                let after: Vec<u8> = l[i + 1..].iter().filter(|m| m[1] == 56 && m[0] == 0x90).map(|m| m[2]).collect();
                format!("test color 5 on note 56 arrived, then {after:?}")
            }))).unwrap_or((0, None));
            eprintln!("selftest midi ai: led test: {}", test.unwrap_or("the test color did not arrive".into()));
            let presses = sim.presses;
            let m = self.midi.as_ref().expect("midi");
            let bindings: Vec<String> = m.device_profile(&port).map(|pi| m.profiles()[pi].bindings.iter().map(|b| format!("ch{} {} {:?} {}", b.channel + 1, crate::midi::msg_text(b.msg), b.mode, b.addr)).collect()).unwrap_or_default();
            eprintln!("selftest midi ai: {presses} presses answered, profile {:?}, bindings {bindings:?}", m.device_profile(&port).map(|pi| m.profiles()[pi].name.clone()));
            eprintln!("selftest midi ai: blackout = {} (expected false: the check press only listens), LED messages received {leds}", self.s.master.blackout);
            eprintln!("selftest midi ai: chat: {}", self.ai_selftest_summary(ai_tab::Which::Midi));
        }
    }

    fn selftest_midi(&mut self) {
        use midir::os::unix::{VirtualInput, VirtualOutput};
        let Some(t) = self.selftest.as_mut() else { return };
        if t.midi_sim.is_none() {
            if t.start.elapsed().as_secs_f32() < 0.5 {
                return;
            }
            let leds: std::sync::Arc<std::sync::Mutex<HashMap<u8, u8>>> = Default::default();
            let l2 = leds.clone();
            // both virtual ports under one name, like a real device (its leds are found by name)
            let out = midir::MidiOutput::new("vp-selftest").and_then(|o| o.create_virtual("vp-selftest pads").map_err(|e| e.kind()).map_err(|_| midir::InitError));
            let inp = midir::MidiInput::new("vp-selftest").ok().and_then(|i| {
                i.create_virtual(
                    "vp-selftest pads",
                    move |_, b, _| {
                        if b.len() == 3 && b[0] & 0xF0 == 0x90 {
                            l2.lock().unwrap().insert(b[1], b[2]);
                        }
                    },
                    (),
                )
                .ok()
            });
            match (out, inp) {
                (Ok(out), Some(inp)) => {
                    // the virtual Twister (ports named alike, like a real device)
                    let rings: std::sync::Arc<std::sync::Mutex<HashMap<u8, u8>>> = Default::default();
                    let r2 = rings.clone();
                    let tw_out = midir::MidiOutput::new("vp-selftest twister").ok().and_then(|o| o.create_virtual("vp-selftest twister").ok());
                    let tw_in = midir::MidiInput::new("vp-selftest twister").ok().and_then(|i| {
                        i.create_virtual(
                            "vp-selftest twister",
                            move |_, b, _| {
                                if b.len() == 3 && b[0] == 0xB0 {
                                    r2.lock().unwrap().insert(b[1], b[2]);
                                }
                            },
                            (),
                        )
                        .ok()
                    });
                    t.midi_sim = Some(MidiSim { out, _leds_in: inp, leds, step: 0, tw_out, _tw_in: tw_in, rings })
                }
                _ => {
                    eprintln!("selftest midi: could not create virtual ports (ALSA sequencer?)");
                    std::process::exit(1);
                }
            }
            return;
        }
        let connected = self.midi.as_ref().is_some_and(|m| m.devices().iter().any(|d| d.0.contains("vp-selftest pads")));
        // the copy of the generator: the generator in a slot other than slot 1
        let dup = self.s.slots.iter().enumerate().skip(1).find(|(_, x)| x.as_ref().is_some_and(|i| matches!(i.source, SourceKind::Generator { .. }))).map(|(i, _)| i);
        let sel1 = self.control_get("/fav/1");
        let Some(t) = self.selftest.as_mut() else { return };
        let Some(sim) = t.midi_sim.as_mut() else { return };
        if sim.step == 0 && !connected {
            return; // wait for the port scan (every 2 s)
        }
        // pads by position (column, row), slot i of the page sits in column 1 + i / 8, row i % 8
        // the device's note of a pad as you see it (default orientation)
        let pad = |c: u8, r: u8| crate::midi::BHOREAL_GRID.to_device(crate::midi::bhoreal_note(c, r));
        let slot_pad = |i: usize| pad(1 + (i / 8) as u8, (i % 8) as u8);
        let dup_note = slot_pad(dup.unwrap_or(0));
        let (sel_l3, blackout, rec, l2_fx1, l2_fx3, l1_fx1) = (pad(0, 2), pad(0, 6), pad(0, 7), pad(6, 0), pad(6, 2), pad(5, 0));
        // pad presses (press / release on consecutive frames, like a finger)
        let seq: [(u32, u8, u8); 8] = [(1, sel_l3, 64), (2, sel_l3, 0), (3, dup_note, 64), (4, dup_note, 0), (5, blackout, 64), (6, blackout, 0), (7, l2_fx1, 64), (8, l2_fx1, 0)];
        if let Some(&(_, note, vel)) = seq.iter().find(|x| x.0 == sim.step) {
            let _ = sim.out.send(&[0x90, note, vel]);
        }
        if sim.step == 1 {
            eprintln!("selftest midi: connected: {:?}", self.midi.as_ref().map(|m| m.devices()));
        }
        if sim.step == 40 {
            let leds = sim.leds.lock().unwrap().clone();
            let led = |n: u8| leds.get(&n).copied();
            eprintln!(
                "selftest midi: selected layer = L{} (expected L3), L3 = slot {:?} (expected the copy in slot {}), blackout = {} (expected true), clip fx 1 on = {} (expected false)",
                self.s.selected_layer + 1,
                self.s.layers[2].instance.and_then(|id| self.s.slot_of(id)).map(|x| x + 1),
                dup.map(|x| x + 1).unwrap_or(0),
                self.s.master.blackout,
                self.s.slots[8].as_ref().is_some_and(|i| i.effects.first().is_some_and(|e| e.active)),
            );
            eprintln!(
                "selftest midi: leds: L1 select {:?} (0), L3 select {:?} (orange 10), blackout {:?} (red 1), record {:?} (0), slot 1 {:?} (blue 72), copy {:?} (orange 10), clip slot 9 {:?} (green 44), empty slot 32 {:?} (0), L2 fx1 {:?} (plum 108), L2 fx3 {:?} (0), L1 fx1 {:?} (0); {} leds received",
                led(pad(0, 0)), led(sel_l3), led(blackout), led(rec), led(slot_pad(0)), led(dup_note), led(slot_pad(8)), led(slot_pad(31)), led(l2_fx1), led(l2_fx3), led(l1_fx1), leds.len()
            );
        }
        // learn: cc 20 of the virtual device -> /master/freeze, then use it
        let port = self.midi.as_ref().and_then(|m| m.devices().into_iter().find(|d| d.0.contains("vp-selftest pads")).map(|d| d.0));
        let mut midi_undo_check = false;
        match sim.step {
            42 => {
                if let (Some(m), Some(port)) = (self.midi.as_mut(), port.clone()) {
                    m.learn = Some(crate::midi::Learn { port: port.clone(), addr: "/master/freeze".into(), kind: crate::control::Kind::Toggle });
                    self.midi_sel_port = Some(port);
                    self.midi_sel_addr = Some("/master/freeze".into());
                }
            }
            45 => {
                let _ = sim.out.send(&[0xB0, 20, 127]);
            }
            46 | 56 => {
                let _ = sim.out.send(&[0xB0, 20, 0]);
            }
            55 => {
                let _ = sim.out.send(&[0xB0, 20, 127]);
            }
            // calibrate: the device now sends note 7 for the pad next to the cable (as on 2026-11-22)
            70 => {
                if let (Some(m), Some(port)) = (self.midi.as_mut(), port.clone()) {
                    m.start_calibrate(&port);
                }
            }
            71 => {
                // during calibration everything is dark
                let lit = sim.leds.lock().unwrap().values().filter(|v| **v > 0).count();
                eprintln!("selftest midi calibrate: leds lit while waiting for the press = {lit} (expected 0)");
            }
            72 => {
                let _ = sim.out.send(&[0x90, 7, 64]);
            }
            73 => {
                let _ = sim.out.send(&[0x90, 7, 0]);
            }
            90 => {
                let m = self.midi.as_ref();
                let g = m.and_then(|m| m.profiles().iter().find(|p| p.name == "Bhoreal").and_then(|p| p.grid));
                let leds = sim.leds.lock().unwrap().clone();
                let lit: Vec<(u8, u8)> = { let mut v: Vec<(u8, u8)> = leds.iter().filter(|x| *x.1 > 0).map(|(a, b)| (*a, *b)).collect(); v.sort(); v };
                eprintln!(
                    "selftest midi calibrate: lit after = {lit:?}; selected layer L{}, layers {:?}, slots {:?}, t = {:.1} s",
                    self.s.selected_layer + 1,
                    self.s.layers.iter().map(|l| (l.instance.and_then(|id| self.s.slot_of(id)).map(|x| x + 1), l.active)).collect::<Vec<_>>(),
                    self.s.slots.iter().enumerate().filter(|x| x.1.is_some()).map(|x| x.0 + 1).collect::<Vec<_>>(),
                    t.start.elapsed().as_secs_f32()
                );
                eprintln!(
                    "selftest midi calibrate: {:?}; orientation {:?} (expected as is); select L3 led now on note {} = {:?} (orange 10)",
                    m.and_then(|m| m.learned.clone()),
                    g.map(|g| g.describe()),
                    crate::midi::bhoreal_note(0, 2),
                    leds.get(&crate::midi::bhoreal_note(0, 2)),
                );
            }
            // Twister: the clip (slot 9) in the selected layer, its effect 1 (color-adjust) with the
            // favorite brightness (-1..1, default 0; in memory only) = /fav/1 (the output effects
            // without favorites); encoder 1 to full, then push
            100 => {
                if let Some(id) = self.s.slots[8].as_ref().map(|i| i.id) {
                    self.s.selected_instance = Some(id);
                    // it is live already (a layer plays one instance only): select that layer
                    match self.s.live_layer(id) {
                        Some(l) => self.s.selected_layer = l,
                        None => self.s.load_into_selected_layer(id),
                    }
                }
                for f in self.s.output_effects.iter().map(|f| f.path.clone()).collect::<Vec<_>>() {
                    self.favs.selftest_set(&f, vec![]);
                }
                // the pads switched it off before: on again (/fav leaves switched-off effects out)
                if let Some(fx) = self.s.slots[8].as_mut().and_then(|i| i.effects.first_mut()) {
                    fx.active = true;
                    let p = fx.path.clone();
                    self.favs.selftest_set(&p, vec!["brightness".into()]);
                }
            }
            102 => {
                if let Some(o) = sim.tw_out.as_mut() {
                    let _ = o.send(&[0xB0, 0, 127]);
                }
            }
            108 => {
                let v = sel1.clone();
                let ring = sim.rings.lock().unwrap().get(&0).copied();
                eprintln!("selftest twister: encoder 1 turned to 127 -> /fav/1 = {v:?} (expected 1), ring {ring:?} (127)");
                if let Some(o) = sim.tw_out.as_mut() {
                    let _ = o.send(&[0xB1, 0, 127]); // push (channel 2)
                    let _ = o.send(&[0xB1, 0, 0]);
                }
            }
            124 => midi_undo_check = true,
            116 => {
                let v = sel1.clone();
                let ring = sim.rings.lock().unwrap().get(&0).copied();
                let brightness_ring = sim.rings.lock().unwrap().get(&15).copied();
                eprintln!("selftest twister: pushed -> /fav/1 = {v:?} (expected the default 0), ring {ring:?} (~64); brightness ring {brightness_ring:?} (127 = 100 %)");
            }
            62 => {
                let m = self.midi.as_ref();
                let bound = m.and_then(|m| m.profiles().iter().find(|p| p.name == "Bhoreal").map(|p| p.bindings.iter().any(|b| b.msg == crate::midi::Msg::Cc(20) && b.addr == "/master/freeze")));
                eprintln!(
                    "selftest midi learn: {:?}; binding in the Bhoreal profile = {:?} (expected true); freeze after using it = {} (expected true)",
                    m.and_then(|m| m.learned.clone()),
                    bound,
                    self.s.master.freeze
                );
            }
            _ => {}
        }
        sim.step += 1;
        if midi_undo_check {
            // undo in the midi mapping tab: the learned binding goes again
            self.tab = Tab::Midi;
            let pads = self.midi.as_ref().and_then(|m| m.devices().into_iter().find(|d| d.0.contains("vp-selftest pads")).map(|d| d.0));
            self.midi_sel_port = pads;
            self.undo_observe_now();
            let bound = |a: &App| a.midi.as_ref().and_then(|m| m.profiles().iter().find(|p| p.name == "Bhoreal").map(|p| p.bindings.iter().any(|b| b.msg == crate::midi::Msg::Cc(20) && b.addr == "/master/freeze")));
            let mut undone = vec![];
            for _ in 0..3 {
                if bound(self) != Some(true) {
                    break;
                }
                let l = self.undo_midi.undo_label().map(String::from);
                self.undo_redo(false);
                undone.push(l);
            }
            eprintln!("selftest midi undo: undone {undone:?}; learned binding still there = {:?} (expected false)", bound(self));
            self.undo_redo(true);
            eprintln!("selftest midi redo: binding back = {:?} (expected true), status {:?}", bound(self), self.status);
            self.tab = Tab::Live;
        }
    }

    fn selftest_step(&mut self, ctx: &egui::Context, gl: &glow::Context) {
        // VIDEOPING_SELFTEST_SHADERS=<dir>: compile every .fs in that folder, report, quit
        if let (Ok(dir), Some(r)) = (std::env::var("VIDEOPING_SELFTEST_SHADERS"), self.r.as_mut()) {
            let mut files: Vec<_> = std::fs::read_dir(&dir).into_iter().flatten().flatten().map(|e| e.path()).collect();
            files.sort();
            for f in files.iter().filter(|f| f.extension().is_some_and(|e| e == "fs")) {
                let t0 = Instant::now();
                r.shader_info(gl, f);
                let ms = t0.elapsed().as_secs_f32() * 1000.0;
                match r.shader_error(f) {
                    Some(e) => eprintln!("selftest shader FAIL {}: {e}", f.display()),
                    None => eprintln!("selftest shader ok   {} ({ms:.1} ms to compile)", f.display()),
                }
            }
            ctx.send_viewport_cmd(egui::ViewportCommand::Close);
            return;
        }
        let Some(t) = self.selftest.as_mut() else { return };
        let secs = t.start.elapsed().as_secs_f32();
        // VIDEOPING_SELFTEST_EDIT=<.fs>: open in the shader editor; at 1.5 s an error is typed in,
        // at 2.5 s the mapped error line is printed and the error taken out again
        // VIDEOPING_SELFTEST_QUIT: at 2 s the window's close is requested (like its ×): the question
        // must come and videoping must still run at 3 s; then "quit" is answered
        if std::env::var_os("VIDEOPING_SELFTEST_QUIT").is_some() {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            match STEP.load(Ordering::Relaxed) {
                0 if secs > 2.0 => {
                    STEP.store(1, Ordering::Relaxed);
                    ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                }
                1 if secs > 3.0 => {
                    STEP.store(2, Ordering::Relaxed);
                    eprintln!("selftest quit: after the close request still running, question open = {} (expected true)", self.confirm_quit);
                    self.confirm_quit = false;
                    self.quit_ok = true;
                    ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                }
                _ => {}
            }
        }
        // VIDEOPING_SELFTEST_VP=<query>: videopong in the finder: search at once, at 3.5 s the
        // results + thumbnails, then the first clip downloaded into slot 3 (without the mouse script
        // of the regular self-test, its "new" would clear it); as soon as it is there (max 20 s)
        if let Ok(q) = std::env::var("VIDEOPING_SELFTEST_VP") {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            match STEP.load(Ordering::Relaxed) {
                0 => {
                    STEP.store(1, Ordering::Relaxed);
                    self.s.finder_cat = Some("videopong.net".into());
                    self.vp.query = q;
                    self.vp.search(false);
                }
                1 if secs > 3.5 => {
                    STEP.store(2, Ordering::Relaxed);
                    eprintln!(
                        "selftest videopong: {} results of {} (error {:?}), {} thumbnails shown; first: {:?}",
                        self.vp.results.len(),
                        self.vp.total,
                        self.vp.error,
                        self.vp_tex.len(),
                        self.vp.results.first().map(|c| (&c.title, &c.author, &c.duration))
                    );
                    if let Some(c) = self.vp.results.first().cloned() {
                        self.vp_use(&c, crate::videopong::After::Slot(2));
                    }
                }
                2 if self.s.slots[2].is_some() || secs > 20.0 => {
                    STEP.store(3, Ordering::Relaxed);
                    let slot3 = self.s.slots[2].as_ref().map(|i| (i.name.clone(), match &i.source { SourceKind::Clip { path, .. } => path.exists(), _ => false }));
                    let dir = crate::videopong::clip_dir();
                    eprintln!(
                        "selftest videopong: slot 3 = {slot3:?} (expected the first clip, file present); downloads running {}; download folder in the finder folders = {}, its clips under \"clips\" = {}",
                        self.vp.downloads.len(),
                        self.s.finder_roots.contains(&dir),
                        self.finder.iter().filter(|e| e.kind == FileKind::Clip && e.path.starts_with(&dir)).count()
                    );
                }
                _ => {}
            }
        }
        // VIDEOPING_SELFTEST_MAP=1|grid: a preset with two slices (one corner-pinned) and a soft
        // mask, mapping on (grid: the test grid); at 3 s pixels of the mapped output are checked
        if let Ok(mode) = std::env::var("VIDEOPING_SELFTEST_MAP") {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            if STEP.load(Ordering::Relaxed) == 0 {
                STEP.store(1, Ordering::Relaxed);
                let mut m = crate::mapping::Mapping::new("selftest stage");
                m.slices[0] = crate::mapping::Slice { name: "left box".into(), input: [0.0, 0.0, 0.5, 1.0], output: [[0.05, 0.1], [0.42, 0.18], [0.40, 0.85], [0.08, 0.92]] };
                m.slices.push(crate::mapping::Slice { name: "right box".into(), input: [0.5, 0.0, 0.5, 1.0], output: [[0.55, 0.2], [0.95, 0.2], [0.95, 0.8], [0.55, 0.8]] });
                m.masks.push(crate::mapping::Mask { name: "booth".into(), points: vec![[0.62, 0.55], [0.88, 0.55], [0.88, 0.8], [0.62, 0.8]], feather: 30.0, invert: false });
                self.maps.list.retain(|x| x.name != m.name);
                self.s.output.mapping = self.maps.add(m);
                self.s.output.mapping_on = true;
                self.map_test = mode == "grid";
                self.map_ui = Default::default();
            } else if secs > 3.0 && STEP.load(Ordering::Relaxed) == 1 {
                STEP.store(2, Ordering::Relaxed);
                if let Some(r) = self.r.as_ref() {
                    let (w, h) = r.size();
                    let at = |x: f32, y: f32| r.mapped_pixel(gl, (x * w as f32) as i32, (y * h as f32) as i32);
                    let lum = |p: [u8; 4]| p[0] as u32 + p[1] as u32 + p[2] as u32;
                    eprintln!(
                        "selftest mapping: outside (0.5,0.05) = {} (expected 0), left box centre = {} (>0), right box above mask (0.75,0.3) = {} (>0), mask centre (0.75,0.7) = {} (expected 0), screen shows mapped = {}",
                        lum(at(0.5, 0.05)),
                        lum(at(0.24, 0.5)),
                        lum(at(0.75, 0.3)),
                        lum(at(0.75, 0.7)),
                        r.mapping_on
                    );
                }
            }
        }
        // VIDEOPING_SELFTEST_EDIT + VIDEOPING_SELFTEST_AI_PROMPT (no _AI): the editor's ai for real
        // (key from ANTHROPIC_API_KEY, effort from VIDEOPING_SELFTEST_AI_EFFORT): sends the prompt at
        // 1.5 s, waits for the whole turn, prints time / rounds / tokens / compile state, writes the
        // editor text to <dir>/ai-result.fs and quits (set VIDEOPING_SELFTEST_STAY long enough)
        if let (Some(_), Ok(prompt), None) = (std::env::var_os("VIDEOPING_SELFTEST_EDIT"), std::env::var("VIDEOPING_SELFTEST_AI_PROMPT"), std::env::var_os("VIDEOPING_SELFTEST_AI")) {
            use std::sync::Mutex;
            static SENT: Mutex<Option<Instant>> = Mutex::new(None);
            let mut sent = SENT.lock().unwrap();
            if secs > 1.5 && sent.is_none() {
                if let Ok(e) = std::env::var("VIDEOPING_SELFTEST_AI_EFFORT") {
                    self.cfg.ai_effort_shader = e;
                }
                self.shed.show_ai = true;
                self.ai_selftest_send(ai_tab::Which::Shader, &prompt);
                *sent = Some(Instant::now());
            } else if let Some(t0) = *sent {
                if !self.ai_shed.busy() && t0.elapsed().as_millis() > 300 {
                    let compiles = self.r.as_ref().is_some_and(|r| r.shader_error(&self.shed.work).is_none());
                    eprintln!(
                        "selftest editor ai (real): {:.1} s, effort {}, compiles = {compiles}, changed = {}; chat: {}",
                        t0.elapsed().as_secs_f32(),
                        self.cfg.ai_effort_shader,
                        self.shed.dirty(),
                        self.ai_selftest_summary(ai_tab::Which::Shader)
                    );
                    if let Ok(dir) = std::env::var("VIDEOPING_SELFTEST") {
                        let _ = std::fs::write(std::path::Path::new(&dir).join("ai-result.fs"), &self.shed.text);
                    }
                    *sent = Some(Instant::now() + std::time::Duration::from_secs(3600));
                    ctx.send_viewport_cmd(egui::ViewportCommand::Close);
                }
            }
        }
        // VIDEOPING_SELFTEST_EDIT + VIDEOPING_SELFTEST_AI: the editor's ai against the mock (get,
        // a broken set, a fixed set, look); the result at 4.2 s
        if std::env::var_os("VIDEOPING_SELFTEST_EDIT").is_some() && std::env::var_os("VIDEOPING_SELFTEST_AI").is_some() {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            if secs > 1.5 && STEP.load(Ordering::Relaxed) == 0 {
                STEP.store(1, Ordering::Relaxed);
                self.shed.show_ai = true;
                self.ai_selftest_send(ai_tab::Which::Shader, "invert the colours with a slider");
            } else if secs > 4.2 && STEP.load(Ordering::Relaxed) == 1 {
                STEP.store(2, Ordering::Relaxed);
                self.cfg.ai_url_anthropic.clear();
                eprintln!("selftest editor ai: dirty = {}, text has uInvert = {}, compiles = {}; chat: {}", self.shed.dirty(), self.shed.text.contains("uInvert"), self.r.as_ref().is_some_and(|r| r.shader_error(&self.shed.work).is_none()), self.ai_selftest_summary(ai_tab::Which::Shader));
            }
        } else if std::env::var_os("VIDEOPING_SELFTEST_EDIT").is_some() {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            if secs > 1.5 && STEP.load(Ordering::Relaxed) == 0 {
                STEP.store(1, Ordering::Relaxed);
                let line = self.shed.text.lines().position(|l| l.contains("gl_FragColor =")).map(|i| i + 1);
                eprintln!("selftest editor: {} opened, {} lines, kind {:?}; typing an error into line {line:?}", self.shed.name(), self.shed.text.lines().count(), self.infos.get(&self.shed.work).map(|i| i.is_effect));
                self.shed.text = self.shed.text.replacen("gl_FragColor =", "gl_FragColour =", 1);
                self.shed_touch();
            } else if secs > 2.5 && STEP.load(Ordering::Relaxed) == 1 {
                STEP.store(2, Ordering::Relaxed);
                let err = self.r.as_ref().and_then(|r| r.shader_error(&self.shed.work)).map(String::from).unwrap_or_default();
                let mapped = shader_editor::map_errors(&self.shed.text, &err);
                eprintln!("selftest editor: errors {:?}; file unchanged on disk = {}", mapped.iter().map(|(l, t)| (*l, t.chars().take(60).collect::<String>())).collect::<Vec<_>>(), self.shed.path.as_ref().and_then(|p| std::fs::read_to_string(p).ok()).is_some_and(|t| !t.contains("gl_FragColour")));
                self.shed.text = self.shed.text.replacen("gl_FragColour =", "gl_FragColor =", 1);
                self.shed_touch();
            } else if secs > 3.5 && STEP.load(Ordering::Relaxed) == 2 {
                STEP.store(3, Ordering::Relaxed);
                let err = self.r.as_ref().and_then(|r| r.shader_error(&self.shed.work)).map(String::from);
                eprintln!("selftest editor: fixed -> error {err:?} (expected None), dirty = {} (expected false), preview = {}", self.shed.dirty(), self.r.as_ref().is_some_and(|r| r.output_of(crate::render::EDITOR_ID).is_some()));
            }
        }
        // VIDEOPING_SELFTEST_LAYERMIX=1: layer 1's mix bounces (1 s per sweep, range 0.2..0.8): its
        // amount must move over time and stay inside the range; then /layer/1/mix sets it
        if std::env::var_os("VIDEOPING_SELFTEST_LAYERMIX").is_some() {
            use std::sync::Mutex;
            static SEEN: Mutex<Vec<f32>> = Mutex::new(vec![]);
            static FX: Mutex<Vec<f32>> = Mutex::new(vec![]);
            static STEP: Mutex<u8> = Mutex::new(0);
            let mut step = STEP.lock().unwrap();
            match *step {
                0 if secs > 1.0 => {
                    let a = self.s.layers[0].mix_anim();
                    a.lo = 0.2;
                    a.hi = 0.8;
                    a.mode = crate::state::PlayMode::Forward;
                    a.loop_mode = crate::state::LoopMode::Bounce;
                    a.speed.bpm_mode = false;
                    a.speed.free = 1.0;
                    // and the clip's effect 1 (slot 9): bouncing 0.1..0.5
                    if let Some(fx) = self.s.slots[8].as_mut().and_then(|i| i.effects.first_mut()) {
                        let a = fx.mix_anim();
                        a.lo = 0.1;
                        a.hi = 0.5;
                        a.mode = crate::state::PlayMode::Forward;
                        a.loop_mode = crate::state::LoopMode::Bounce;
                        a.speed.bpm_mode = false;
                        a.speed.free = 1.0;
                    }
                    *step = 1;
                }
                1 if secs < 3.0 => {
                    SEEN.lock().unwrap().push(self.s.layers[0].mix.amount);
                    if let Some(fx) = self.s.slots[8].as_ref().and_then(|i| i.effects.first()) {
                        FX.lock().unwrap().push(fx.mix.amount);
                    }
                }
                1 => {
                    let seen = SEEN.lock().unwrap();
                    let (lo, hi) = seen.iter().fold((f32::MAX, f32::MIN), |(a, b), v| (a.min(*v), b.max(*v)));
                    eprintln!("selftest layer mix: bouncing 0.2..0.8 for 2 s: amount went from {lo:.2} to {hi:.2} over {} frames (expected about 0.20 .. 0.80)", seen.len());
                    let fxs = FX.lock().unwrap();
                    let (flo, fhi) = fxs.iter().fold((f32::MAX, f32::MIN), |(a, b), v| (a.min(*v), b.max(*v)));
                    eprintln!("selftest effect mix: bouncing 0.1..0.5 for 2 s: amount went from {flo:.2} to {fhi:.2} (expected about 0.10 .. 0.50; the clip's effects render while it is live)");
                    let _ = self.control_set("/layer/1/mix", &crate::control::Value::Num(0.5));
                    let (value, mode) = (self.s.layers[0].mix_anim().value, self.s.layers[0].mix_anim().mode);
                    eprintln!("selftest layer mix: /layer/1/mix set to 0.5 while bouncing -> value {value:.2}, still {mode:?}");
                    *step = 2;
                }
                _ => {}
            }
        }
        // VIDEOPING_SELFTEST_FOLD=1: the clip's two effects unfolded, the detail column scrolled to
        // the bottom, then effect 1 folded: the scroll position per frame (it must settle at once)
        if std::env::var_os("VIDEOPING_SELFTEST_FOLD").is_some() {
            use std::sync::Mutex;
            static LOG: Mutex<Vec<f32>> = Mutex::new(vec![]);
            static STEP: Mutex<u8> = Mutex::new(0);
            let mut step = STEP.lock().unwrap();
            let clip = self.s.slots[8].as_ref().map(|i| i.id);
            match *step {
                0 if secs > 1.5 => {
                    self.s.selected_instance = clip;
                    if let Some(i) = self.s.slots[8].as_mut() {
                        i.effects.iter_mut().for_each(|e| e.open = true);
                    }
                    *step = 1;
                }
                1 if secs > 2.0 => {
                    self.detail_scroll_to = Some(1.0e6);
                    *step = 2;
                }
                2 if secs > 2.5 => {
                    eprintln!("selftest fold: scrolled to the bottom: {:.0} px", self.detail_scroll);
                    if let Some(i) = self.s.slots[8].as_mut() {
                        i.effects[0].open = false;
                    }
                    *step = 3;
                }
                3 => {
                    let mut log = LOG.lock().unwrap();
                    log.push(self.detail_scroll);
                    if log.len() >= 40 {
                        let last = *log.last().unwrap();
                        let settled = log.iter().position(|v| (v - last).abs() < 0.5).unwrap_or(0);
                        eprintln!("selftest fold: after folding effect 1 the scroll position settles after {settled} frames (expected 0-2) at {last:.0} px; first frames {:?}", &log[..8].iter().map(|v| v.round()).collect::<Vec<_>>());
                        *step = 4;
                    }
                }
                _ => {}
            }
        }
        // VIDEOPING_SELFTEST_UNDO=1 (with _MAP=1): a parameter change, undo, redo; an effect removed,
        // undo; a mapping slice moved, undo in the mapping tab; the clip must keep its GPU state
        if std::env::var_os("VIDEOPING_SELFTEST_UNDO").is_some() {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            let p = "/slot/9/fx/1/param/1";
            let clip_id = self.s.slots[8].as_ref().map(|i| i.id).unwrap_or(0);
            let alive = |a: &App| a.r.as_ref().is_some_and(|r| r.output_of(clip_id).is_some());
            let step = STEP.load(Ordering::Relaxed);
            match step {
                0 if secs > 1.5 => {
                    let _ = self.control_set(p, &crate::control::Value::Num(0.5));
                    eprintln!("selftest undo: {p} set to {:?}; clip playing = {}", self.control_get(p), alive(self));
                    STEP.store(1, Ordering::Relaxed);
                }
                1 if secs > 2.1 => {
                    eprintln!("selftest undo: label = {:?}", self.undo_live.undo_label());
                    self.undo_redo(false);
                    eprintln!("selftest undo: after undo {p} = {:?} (expected 0), status {:?}, clip playing = {}", self.control_get(p), self.status, alive(self));
                    STEP.store(2, Ordering::Relaxed);
                }
                2 if secs > 2.5 => {
                    self.undo_redo(true);
                    eprintln!("selftest undo: after redo {p} = {:?} (expected 0.5), status {:?}", self.control_get(p), self.status);
                    STEP.store(3, Ordering::Relaxed);
                }
                3 if secs > 2.9 => {
                    if let Some(i) = self.s.slots[8].as_mut() {
                        i.effects.pop();
                    }
                    eprintln!("selftest undo: an effect removed, effects = {}", self.s.slots[8].as_ref().map(|i| i.effects.len()).unwrap_or(0));
                    STEP.store(4, Ordering::Relaxed);
                }
                4 if secs > 3.5 => {
                    self.undo_redo(false);
                    eprintln!("selftest undo: after undo effects = {} (expected 2), status {:?}, clip playing = {}", self.s.slots[8].as_ref().map(|i| i.effects.len()).unwrap_or(0), self.status, alive(self));
                    STEP.store(5, Ordering::Relaxed);
                }
                5 if secs > 3.9 => {
                    self.tab = Tab::Mapping;
                    let name = self.s.output.mapping.clone();
                    if let Some(m) = self.maps.get_mut(&name) {
                        m.slices[0].input[0] += 100.0;
                        eprintln!("selftest undo: mapping {name:?} slice 1 x = {}", m.slices[0].input[0]);
                    } else {
                        eprintln!("selftest undo: no mapping preset (use VIDEOPING_SELFTEST_MAP=1)");
                    }
                    self.maps.touch();
                    STEP.store(6, Ordering::Relaxed);
                }
                6 if secs > 4.5 => {
                    self.undo_redo(false);
                    let x = self.maps.get(&self.s.output.mapping).map(|m| m.slices[0].input[0]);
                    eprintln!("selftest undo: after undo in the mapping tab slice 1 x = {x:?}, status {:?}; live undo label now {:?}", self.status, self.undo_live.undo_label());
                    self.tab = Tab::Live;
                    STEP.store(7, Ordering::Relaxed);
                }
                _ => {}
            }
        }
        // VIDEOPING_SELFTEST_AI=<mock url>: a chat message at 2 s, the result at 5.5 s (with
        // VIDEOPING_SELFTEST_EDIT the editor's ai is tested instead, above)
        // (not in the midi ai test: that one uses the mock for the midi chat, and clearing the url here
        // would send its requests to the real server)
        if std::env::var_os("VIDEOPING_SELFTEST_AI").is_some() && std::env::var_os("VIDEOPING_SELFTEST_EDIT").is_none() && std::env::var_os("VIDEOPING_SELFTEST_MIDIAI").is_none() {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            if secs > 2.0 && STEP.load(Ordering::Relaxed) == 0 {
                STEP.store(1, Ordering::Relaxed);
                self.ai_selftest_send(ai_tab::Which::Live, "dim the output to half and look at it");
            } else if secs > 4.0 && STEP.load(Ordering::Relaxed) == 1 {
                // the chat is done: no mock url in the screenshot (4.5 s)
                self.cfg.ai_url_anthropic.clear();
                STEP.store(3, Ordering::Relaxed);
            } else if secs > 5.5 && STEP.load(Ordering::Relaxed) == 3 {
                STEP.store(2, Ordering::Relaxed);
                eprintln!("selftest ai: brightness = {:.2} (expected 0.50); chat: {}", self.s.master.brightness, self.ai_selftest_summary(ai_tab::Which::Live));
            }
        }
        // VIDEOPING_SELFTEST_CLAUDE=<scripts/claude-mock.py> (with VIDEOPING_SELFTEST_MCP=<port>): the ai
        // tab with the Claude Code provider; a message at 9 s, another program's tool skipped when it
        // asks, videoping's `set` (brightness 0.5) through the MCP server; the chat printed at 13 s
        if std::env::var_os("VIDEOPING_SELFTEST_CLAUDE").is_some() {
            use std::sync::atomic::{AtomicU8, Ordering};
            static STEP: AtomicU8 = AtomicU8::new(0);
            let step = STEP.load(Ordering::Relaxed);
            if step == 0 && secs > 9.0 {
                STEP.store(1, Ordering::Relaxed);
                self.cfg.ai_provider = "claude-code".into();
                self.ai_selftest_send(ai_tab::Which::Live, "dim the output to half");
            } else if step == 1 && secs > 10.0 && self.ai_selftest_decide(false) {
                STEP.store(2, Ordering::Relaxed);
            } else if step == 2 && secs > 13.0 {
                STEP.store(3, Ordering::Relaxed);
                eprintln!("selftest claude code: brightness = {:.2} (expected 0.50); chat: {}", self.s.master.brightness, self.ai_selftest_summary(ai_tab::Which::Live));
                let args = std::fs::read_to_string(PathBuf::from(std::env::var("VIDEOPING_SELFTEST").unwrap_or_default()).join("claude-code/args.json")).unwrap_or_default();
                eprintln!("selftest claude code: args {}", args.split_whitespace().collect::<Vec<_>>().join(" "));
            }
        }
        // VIDEOPING_SELFTEST_BAKE=<generator.fs>: at 9 s (after the click script's "new") that generator
        // with an effect into slot 20, baked for 2 s into the self-test folder; printed when its clip is in
        // a slot (needs _STAY >= 14)
        if let Ok(gen_fs) = std::env::var("VIDEOPING_SELFTEST_BAKE") {
            use std::sync::atomic::{AtomicU8, Ordering};
            static BAKE: AtomicU8 = AtomicU8::new(0);
            let step = BAKE.load(Ordering::Relaxed);
            if step == 0 && secs > 9.0 {
                BAKE.store(1, Ordering::Relaxed);
                self.cfg.record_dir = std::env::var("VIDEOPING_SELFTEST").unwrap_or_default();
                self.cfg.bake_secs = 2.0;
                if let Some(inst) = self.new_instance_from_file(Path::new(&gen_fs), &FileKind::Generator) {
                    let id = inst.id;
                    self.s.slots[19] = Some(inst);
                    self.s.selected_instance = Some(id);
                    let fx = PathBuf::from(env!("CARGO_MANIFEST_DIR")).join("isf-pack/effects/invert.fs");
                    self.add_effect(Owner::Instance(id), &fx);
                    self.bake_request = Some(id);
                    self.bake_t0 = Some(Instant::now());
                }
            } else if step == 1 && self.r.as_ref().is_some_and(|r| r.bake.is_none()) && self.bake_finishing.is_empty() && secs > 9.5 {
                BAKE.store(2, Ordering::Relaxed);
                let took = self.bake_t0.map(|t| t.elapsed().as_secs_f32()).unwrap_or(0.0);
                let baked: Vec<String> = self.s.slots.iter().enumerate().filter_map(|(i, s)| {
                    let inst = s.as_ref()?;
                    match &inst.source {
                        SourceKind::Clip { path, .. } => Some(format!("slot {}: {}", i + 1, path.display())),
                        _ => None,
                    }
                }).filter(|l| l.contains(&std::env::var("VIDEOPING_SELFTEST").unwrap_or_default())).collect();
                eprintln!("selftest bake: done after {took:.2} s (2 s of clip); output frames dropped so far {}; original still in slot 20: {}; baked: {baked:?}", self.frames_dropped, self.s.slots[19].is_some());
            }
        }
        // VIDEOPING_SELFTEST_CAMERA=<device>: that camera into slot 17 (selected) at 9 s (after the click
        // script's "new"), its device list and status printed at 14 s
        if let Ok(dev) = std::env::var("VIDEOPING_SELFTEST_CAMERA") {
            use std::sync::atomic::{AtomicU8, Ordering};
            static CAM: AtomicU8 = AtomicU8::new(0);
            if secs > 9.0 && CAM.load(Ordering::Relaxed) == 0 {
                CAM.store(1, Ordering::Relaxed);
                for d in self.cam_mon.get_or_insert_with(crate::camera::Monitor::new).devices() {
                    eprintln!("selftest camera: device {} {:?}, {} modes, best {:?}", d.path, d.name, d.modes.len(), crate::camera::auto_mode(&d.modes).map(|m| m.label()));
                }
                if let Some(inst) = self.new_instance_from_file(Path::new(&dev), &FileKind::Camera) {
                    self.s.selected_instance = Some(inst.id);
                    self.s.slots[16] = Some(inst);
                }
            }
            if secs > 14.0 && CAM.load(Ordering::Relaxed) == 1 {
                CAM.store(2, Ordering::Relaxed);
                let id = self.s.slots[16].as_ref().map(|i| i.id).unwrap_or(0);
                eprintln!("selftest camera: status {:?}", self.r.as_ref().and_then(|r| r.camera_status.get(&id).cloned()));
            }
        }
        // VIDEOPING_SELFTEST_AUDIO: the audio input (on from the start) and its devices, printed at 6 s;
        // VIDEOPING_SELFTEST_AUTOBPM=1: auto bpm on at 9 s (after the click script's "new"), every 2 s
        // from 13 s the bpm line and how far the beat clock is from the ticks (needs _STAY >= 20)
        if std::env::var_os("VIDEOPING_SELFTEST_AUDIO").is_some() {
            use std::sync::atomic::{AtomicBool, AtomicU32, Ordering};
            static DONE: AtomicBool = AtomicBool::new(false);
            static AUTO: AtomicU32 = AtomicU32::new(0);
            if secs > 6.0 && !DONE.swap(true, Ordering::Relaxed) {
                for d in self.audio_mon.get_or_insert_with(crate::audio::Monitor::new).devices() {
                    eprintln!("selftest audio: device {:?} {:?}, {} ch{}", d.key, d.name, d.channels, if d.monitor { ", output" } else { "" });
                }
                eprintln!("selftest {}", self.audio_text());
            }
            if std::env::var_os("VIDEOPING_SELFTEST_AUTOBPM").is_some() {
                let step = AUTO.load(Ordering::Relaxed);
                if step == 0 && secs > 9.0 {
                    AUTO.store(1, Ordering::Relaxed);
                    self.s.bpm_auto = true;
                }
                if step >= 1 && secs > 11.0 + 2.0 * step as f32 {
                    AUTO.store(step + 1, Ordering::Relaxed);
                    if step == 3 {
                        // the first dot pressed: the nearest beat becomes 1 (expected: bar position ~0 or ~3.9x)
                        self.bar_one();
                        eprintln!("selftest auto bpm: beat 1 set, bar position {:.2}", self.beat.rem_euclid(4.0));
                    }
                    let b = self.audio.as_ref().and_then(|a| a.beat());
                    // the beat clock against the heard beats, in beats (0 = on them)
                    let err = b.map(|b| {
                        let e = (Instant::now().saturating_duration_since(b.last).as_secs_f64() * b.bpm as f64 / 60.0 - self.beat).rem_euclid(1.0);
                        if e > 0.5 { e - 1.0 } else { e }
                    });
                    eprintln!("selftest auto bpm: bpm {}; clock vs heard beats {:?} beats; detector {:?}", self.bpm_text(), err.map(|e| (e * 1000.0).round() / 1000.0), b.map(|b| (b.bpm, b.confidence, b.locked)));
                }
            }
        }
        // NDI input test: receive our own NDI output as soon as it is discovered
        if std::env::var("VIDEOPING_SELFTEST_NDI").is_ok() && !self.s.slots.iter().flatten().any(|i| matches!(i.source, SourceKind::Ndi { .. })) {
            let own = self.ndi_finder.as_ref().and_then(|f| f.sources().into_iter().find(|s| s.ends_with("(videoping)")));
            if let Some(src) = own {
                eprintln!("selftest: NDI source {src:?} found after {secs:.1}s");
                if let Some(inst) = self.new_instance_from_file(Path::new(&src), &FileKind::Ndi) {
                    self.s.selected_instance = Some(inst.id);
                    self.s.slots[16] = Some(inst);
                }
            }
        }
        // VIDEOPING_SELFTEST_REC: record from 1.5 s to 4 s (file in the self-test folder)
        if std::env::var_os("VIDEOPING_SELFTEST_REC").is_some() {
            if let Some(t) = self.selftest.as_mut() {
                let secs = t.start.elapsed().as_secs_f32();
                // VIDEOPING_SELFTEST_REC_OFF: same timing without recording (overhead comparison)
                if t.rec_step == 0 && secs > 1.5 && crate::record::encoder().is_some() && std::env::var_os("VIDEOPING_SELFTEST_REC_OFF").is_none() {
                    t.rec_step = 1;
                    self.rec_request = Some(true);
                    // the recording folder is in the finder: the new file must show up there
                    let dir = self.cfg.record_dir();
                    if !self.s.finder_roots.contains(&dir) {
                        self.s.finder_roots.push(dir);
                    }
                } else if t.rec_step == 1 && secs > std::env::var("VIDEOPING_SELFTEST_REC").ok().and_then(|v| v.parse::<f32>().ok()).filter(|v| *v > 1.5).unwrap_or(4.0) {
                    t.rec_step = 2;
                    if let Some(rec) = self.r.as_ref().and_then(|r| r.rec.as_ref()) {
                        eprintln!("selftest rec: {} frames, {} dropped -> {}", rec.frames, rec.dropped, rec.path.display());
                        let gpu = self.r.as_ref().and_then(|r| r.meter.ms(Key::Record));
                        eprintln!("selftest rec meter: gpu {gpu:?} ms, cpu {:.2} ms, encoder queue {}", rec.cpu_ms, rec.queue());
                        t.rec_file = Some(rec.path.clone());
                    } else {
                        eprintln!("selftest rec: not recording ({})", self.status);
                    }
                    self.rec_request = Some(false);
                } else if t.rec_step == 2 && t.rec_stopped_at.is_none() {
                    t.rec_stopped_at = Some(secs);
                } else if t.rec_step == 2 && t.rec_stopped_at.is_some_and(|s0| secs > s0 + 2.5) {
                    t.rec_step = 3;
                    let listed = t.rec_file.as_ref().is_some_and(|f| self.finder.iter().any(|e| &e.path == f));
                    eprintln!("selftest rec finder: recording listed in the finder = {listed} (expected true)");
                }
            }
        }
        // VIDEOPING_SELFTEST_MIDI: a virtual Bhoreal presses pads, the LED feedback is checked
        if std::env::var_os("VIDEOPING_SELFTEST_MIDI").is_some() {
            self.selftest_midi();
        }
        // VIDEOPING_SELFTEST_MIDIAI (with VIDEOPING_SELFTEST_AI=<mock url>): the midi tab's ai maps a
        // virtual controller; it presses the pads the mock asks for whenever the ai listens
        if std::env::var_os("VIDEOPING_SELFTEST_MIDIAI").is_some() {
            self.selftest_midi_ai();
        }
        // VIDEOPING_SELFTEST_CONTROL: drive the session through the control registry at 2 s
        if std::env::var_os("VIDEOPING_SELFTEST_CONTROL").is_some() && self.selftest.as_ref().is_some_and(|t| !t.control_done && t.start.elapsed().as_secs_f32() > 2.0) {
            use crate::control::Value;
            let _ = self.control_changes(); // baseline
            let n = self.control_list().len();
            let bpm0 = self.s.bpm;
            let steps: [(&str, Value); 6] = [
                ("/layer/1/mixtype", Value::Text("iLk".into())),
                ("/layer/1/mix", Value::Num(0.6)),
                ("/master/brightness", Value::Num(0.5)),
                ("/bpm/double", Value::Bool(true)),
                ("/layer/2/fx/1/active", Value::Bool(false)),
                ("/layer/9/mix", Value::Num(0.5)),
            ];
            for (a, v) in &steps {
                eprintln!("selftest control: set {a} = {v:?} -> {:?}", self.control_set(a, v));
            }
            let ch = self.control_changes();
            eprintln!(
                "selftest control: {n} addresses; layer 1 = {:?} {:.2}, brightness {:.2}, bpm {} -> {}, clip fx 1 on = {:?}",
                self.s.layers[0].mix.mix_type,
                self.s.layers[0].mix.amount,
                self.s.master.brightness,
                bpm0,
                self.s.bpm,
                self.control_get("/layer/2/fx/1/active")
            );
            eprintln!("selftest control: changes reported: {:?}", ch.iter().map(|c| c.0.as_str()).collect::<Vec<_>>());
            if let Some(t) = self.selftest.as_mut() {
                t.control_done = true;
            }
        }
        // VIDEOPING_SELFTEST_SHOT_AT=<seconds>: a later screenshot (e.g. until an NDI source shows)
        let shot_at = std::env::var("VIDEOPING_SELFTEST_SHOT_AT").ok().and_then(|v| v.parse::<f32>().ok()).unwrap_or(4.5).max(1.0);
        // clean status line for the screenshot (no temporary paths)
        if self.selftest.as_ref().is_some_and(|t| !t.shot && t.start.elapsed().as_secs_f32() > shot_at - 0.5) {
            self.status.clear();
        }
        // resource meters of the session at screenshot time
        if self.selftest.as_ref().is_some_and(|t| !t.shot && t.start.elapsed().as_secs_f32() > shot_at) {
            eprintln!(
                "selftest prepare priority: main mix GPU {:.2} ms of {:.1} ms, prepare every {} frames (0 = paused)",
                self.main_ms,
                1000.0 / self.s.output.fps.max(1) as f32,
                self.prepare_div
            );
            for inst in self.s.slots.iter().flatten() {
                if let Some((level, tip)) = self.inst_usage(inst) {
                    eprintln!("selftest meter {}: level {level}, {}", inst.name, tip.replace('\n', " | "));
                }
            }
        }
        let Some(t) = self.selftest.as_mut() else { return };
        if secs > shot_at - 0.5 && !t.dumped {
            t.dumped = true;
            if let Some(r) = self.r.as_ref() {
                let (w, h) = r.size();
                let px = r.read_output(gl);
                let _ = std::fs::write(t.dir.join(format!("out_{w}x{h}.rgba")), px);
            }
        }
        if secs > shot_at && !t.shot {
            t.shot = true;
            let dir = t.dir.clone();
            ctx.request_screenshot(move |img| {
                let bytes: Vec<u8> = img.pixels.iter().flat_map(|c| c.to_array()).collect();
                let _ = std::fs::write(dir.join(format!("ui_{}x{}.rgba", img.size[0], img.size[1])), bytes);
            });
        }
        t.ui_frames += 1;
        if secs >= 2.0 && t.at2s.is_none() {
            t.at2s = Some((self.video_frames, t.ui_frames));
            t.prep0 = self.prepare_renders;
        }
        // a longer test recording (VIDEOPING_SELFTEST_REC=<seconds>) keeps the self-test open
        let close_at = std::env::var("VIDEOPING_SELFTEST_REC").ok().and_then(|v| v.parse::<f32>().ok()).map(|v| v + 4.0).unwrap_or(0.0).max(6.5).max(shot_at + 2.0)
            // VIDEOPING_SELFTEST_STAY=<seconds>: stay open (e.g. for MCP calls from outside)
            .max(std::env::var("VIDEOPING_SELFTEST_STAY").ok().and_then(|v| v.parse::<f32>().ok()).unwrap_or(0.0));
        if secs > close_at && !t.closing && self.script.is_none() {
            t.closing = true;
            let (v0, u0) = t.at2s.unwrap_or((0, 0));
            let span = secs - 2.0;
            eprintln!(
                "selftest fps (2 s .. {:.1} s): video {:.1} fps (output set to {}), ui {:.1} fps",
                secs,
                (self.video_frames - v0) as f32 / span,
                self.s.output.fps,
                (t.ui_frames - u0) as f32 / span
            );
            eprintln!("selftest prepare: selected non-live instance rendered {:.1} times per second", (self.prepare_renders - t.prep0) as f32 / span);
            ctx.send_viewport_cmd(egui::ViewportCommand::Close);
        }
    }
}

#[cfg(test)]
mod tests {
    #[test]
    fn next_name_counts_on() {
        let none = |_: &str| false;
        assert_eq!(super::next_name("pixelate", none), "pixelate 2");
        assert_eq!(super::next_name("pixelate 2", none), "pixelate 3");
        assert_eq!(super::next_name("pixelate 9", none), "pixelate 10");
        assert_eq!(super::next_name("pixelate 3", |n| n == "pixelate 4" || n == "pixelate 5"), "pixelate 6");
        assert_eq!(super::next_name("pixelate", |n| n == "pixelate 2"), "pixelate 3");
        // not a number at the end: counts from 2
        assert_eq!(super::next_name("trails v2", none), "trails v2 2");
        assert_eq!(super::next_name("2", none), "2 2");
    }

    use super::*;

    #[test]
    fn finder_folder_groups() {
        let e = |name: &str, group: &str| FinderEntry { path: PathBuf::from(format!("/x/{group}/{name}")), name: name.into(), kind: FileKind::Clip, group: group.into() };
        // the walk can split a folder (files before and after a subfolder): one group each
        let list = [e("a", "clips"), e("b", "clips/loops"), e("c", "clips"), e("d", "clips/loops")];
        let refs: Vec<&FinderEntry> = list.iter().collect();
        let g = finder_groups(&refs);
        assert_eq!(g, vec![("clips".to_string(), vec![0, 2]), ("clips/loops".to_string(), vec![1, 3])]);
    }
}

/// L1 / L2 / L3 button of the prepare detail: the layer number in its color; filled when the
/// instance is live there (a click takes it off), disabled when it is live in another layer.
/// Returns (clicked, its rect).
fn layer_button(ui: &mut Ui, li: usize, live: Option<usize>) -> (bool, Rect) {
    let c = layer_color(li);
    let here = live == Some(li);
    let other = live.is_some_and(|l| l != li);
    let text = egui::RichText::new(format!("L{}", li + 1)).size(widgets::BTN_TEXT).color(if here { widgets::readable_on(c) } else { c });
    let mut b = egui::Button::new(text).min_size(vec2(30.0, widgets::BTN.y)).stroke(egui::Stroke::new(1.0, c));
    if here {
        b = b.fill(c);
    }
    let r = ui.add_enabled(!other, b);
    let r = if other {
        r.on_disabled_hover_text(format!("live in L{}: an instance plays in one layer only (duplicate it)", live.unwrap() + 1))
    } else if here {
        r.on_hover_text(format!("live in L{}: click to take it off the layer", li + 1))
    } else {
        r.on_hover_text(format!("put it on L{} (replaces what plays there)", li + 1))
    };
    (r.clicked(), r.rect)
}
