//! Session state: everything that gets saved (see features.md "save / load").

use serde::{Deserialize, Serialize};
use std::path::PathBuf;

/// The prepare grid's default size: 4 x 8 (mirrors the bhoreal's columns 2-5). The size in use is
/// a global setting (config.json, config tab): grid() / slots_per_page().
pub const GRID_COLS: usize = 4;
pub const GRID_ROWS: usize = 8;
/// the largest grid: 8 x 8 (Launchpad, APC mini, Push)
pub const GRID_MAX: usize = 8;

static GRID: std::sync::atomic::AtomicU32 = std::sync::atomic::AtomicU32::new(((GRID_COLS as u32) << 8) | GRID_ROWS as u32);

/// The prepare grid in use: (columns, rows).
pub fn grid() -> (usize, usize) {
    let g = GRID.load(std::sync::atomic::Ordering::Relaxed);
    ((g >> 8) as usize, (g & 0xff) as usize)
}

/// Set the prepare grid (each 1..=GRID_MAX).
pub fn set_grid(cols: usize, rows: usize) {
    let (c, r) = (cols.clamp(1, GRID_MAX) as u32, rows.clamp(1, GRID_MAX) as u32);
    GRID.store((c << 8) | r, std::sync::atomic::Ordering::Relaxed);
}

/// Slots on one page of the prepare grid.
pub fn slots_per_page() -> usize {
    let (c, r) = grid();
    c * r
}
pub const NUM_LAYERS: usize = 3;
/// effects per instance and on the output (fits the bhoreal: 4 pads per layer + 4 for the output)
/// effects per instance and on the output: a safety cap (an ai or MCP client adding effects in a
/// loop stops here), not a design limit; midi profiles map as many as they have pads for
pub const MAX_EFFECTS: usize = 16;

/// Layer colors (ui live-marking and later bhoreal LEDs).
/// L1 #1B6898 (blue), L2 #388E3C (green), L3 #C8640A (orange)
pub const LAYER_COLORS: [[u8; 3]; NUM_LAYERS] = [[0x1B, 0x68, 0x98], [0x38, 0x8E, 0x3C], [0xC8, 0x64, 0x0A]];

#[derive(Clone, Copy, Debug, PartialEq, Eq, Serialize, Deserialize, Default)]
pub enum MixType {
    #[default]
    Alpha,
    LumaKey,
    InvLumaKey,
    Add,
}

impl MixType {
    pub const ALL: [MixType; 4] = [MixType::Alpha, MixType::LumaKey, MixType::InvLumaKey, MixType::Add];
    pub fn label(self) -> &'static str {
        match self {
            MixType::Alpha => "alpha",
            MixType::LumaKey => "lumakey",
            MixType::InvLumaKey => "inv lumakey",
            MixType::Add => "add",
        }
    }
    /// short button label (like resolume 2: A, Lk, iLk, Ad)
    pub fn short(self) -> &'static str {
        match self {
            MixType::Alpha => "A",
            MixType::LumaKey => "Lk",
            MixType::InvLumaKey => "iLk",
            MixType::Add => "Ad",
        }
    }
    pub fn shader_id(self) -> i32 {
        self as i32
    }
}

/// Mix-type, mix percentage and r/g/b channel mask: used by mixer layers and effects.
#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Mix {
    pub mix_type: MixType,
    pub amount: f32,
    pub rgb: [bool; 3],
}

impl Default for Mix {
    fn default() -> Self {
        Mix { mix_type: MixType::Alpha, amount: 1.0, rgb: [true; 3] }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Serialize, Deserialize, Default)]
pub enum PlayMode {
    #[default]
    Forward,
    Backward,
    Jumpcut,
    Pause,
}

impl PlayMode {
    pub const ALL: [PlayMode; 4] = [PlayMode::Forward, PlayMode::Backward, PlayMode::Jumpcut, PlayMode::Pause];
    pub fn icon(self) -> &'static str {
        match self {
            PlayMode::Forward => "▶",
            PlayMode::Backward => "◀",
            PlayMode::Jumpcut => "↯",
            PlayMode::Pause => "⏸",
        }
    }
    pub fn label(self) -> &'static str {
        match self {
            PlayMode::Forward => "forward",
            PlayMode::Backward => "backward",
            PlayMode::Jumpcut => "jumpcut",
            PlayMode::Pause => "pause",
        }
    }
}

#[derive(Clone, Copy, Debug, PartialEq, Eq, Serialize, Deserialize, Default)]
pub enum LoopMode {
    #[default]
    Loop,
    Once,
    Bounce,
}

impl LoopMode {
    pub const ALL: [LoopMode; 3] = [LoopMode::Loop, LoopMode::Once, LoopMode::Bounce];
    pub fn label(self) -> &'static str {
        match self {
            LoopMode::Loop => "loop",
            LoopMode::Once => "once",
            LoopMode::Bounce => "bounce",
        }
    }
}

/// The jump rate's range in free mode (jumps per second).
pub const JUMP_HZ: (f32, f32) = (0.05, 30.0);

/// Speed: free (multiplier / cycles per second) or bpm (beats per limited part / cycle).
#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Speed {
    pub bpm_mode: bool,
    /// free mode: clip = playback rate (1.0 = normal), param = cycles per second
    pub free: f32,
    /// bpm mode: beats per limited part / per cycle; also the jumpcut interval N
    pub beats: f32,
    /// free mode, jumpcut: jumps per second (independent of the bpm)
    #[serde(default = "jump_hz")]
    pub jump_hz: f32,
}

fn jump_hz() -> f32 {
    2.0
}

impl Speed {
    pub fn clip_default() -> Self {
        Speed { bpm_mode: false, free: 1.0, beats: 4.0, jump_hz: jump_hz() }
    }
    pub fn param_default() -> Self {
        Speed { bpm_mode: false, free: 0.25, beats: 4.0, jump_hz: jump_hz() }
    }
    /// ½x button (`jumpcut`: in free mode it halves the jump rate)
    pub fn half(&mut self, jumpcut: bool) {
        if self.bpm_mode {
            self.beats = (self.beats * 2.0).min(64.0);
        } else if jumpcut {
            self.jump_hz = (self.jump_hz * 0.5).max(JUMP_HZ.0);
        } else {
            self.free = (self.free * 0.5).max(0.01);
        }
    }
    /// 2x button
    pub fn double(&mut self, jumpcut: bool) {
        if self.bpm_mode {
            self.beats = (self.beats * 0.5).max(0.25);
        } else if jumpcut {
            self.jump_hz = (self.jump_hz * 2.0).min(JUMP_HZ.1);
        } else {
            self.free = (self.free * 2.0).min(16.0);
        }
    }
    /// jumpcut interval in beats
    /// (bpm mode: N beats; free mode: 1 / jump_hz seconds, as beats at this bpm, so the beat clock
    /// still drives it)
    pub fn jump_beats(&self, bpm: f32) -> f32 {
        if self.bpm_mode {
            self.beats.max(0.25)
        } else {
            bpm.max(1.0) / 60.0 / self.jump_hz.clamp(JUMP_HZ.0, JUMP_HZ.1)
        }
    }
}

/// Animated range parameter (one float channel).
#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct AnimParam {
    pub value: f32,
    pub lo: f32,
    pub hi: f32,
    pub mode: PlayMode,
    pub loop_mode: LoopMode,
    pub speed: Speed,
    /// runtime: phase 0..1 inside the range and direction (not essential to save, but harmless)
    #[serde(default)]
    pub phase: f32,
    #[serde(default = "one")]
    pub dir: f32,
}

fn one() -> f32 {
    1.0
}

impl AnimParam {
    pub fn new(value: f32, min: f32, max: f32) -> Self {
        AnimParam {
            value,
            lo: min,
            hi: max,
            mode: PlayMode::Pause,
            loop_mode: LoopMode::Loop,
            speed: Speed::param_default(),
            phase: 0.0,
            dir: 1.0,
        }
    }

    /// Advance the animation. `jump` is true on the frame a jumpcut should happen.
    pub fn tick(&mut self, dt: f32, bpm: f32, jump: bool, rng: &mut Rng) {
        let rate = if self.speed.bpm_mode {
            let secs = self.speed.beats.max(0.0625) * 60.0 / bpm.max(1.0);
            1.0 / secs
        } else {
            self.speed.free
        };
        match self.mode {
            PlayMode::Pause => return,
            PlayMode::Jumpcut => {
                if jump {
                    self.phase = rng.next_f32();
                } else {
                    return;
                }
            }
            PlayMode::Forward | PlayMode::Backward => {
                let base = if self.mode == PlayMode::Forward { 1.0 } else { -1.0 };
                let dir = if self.loop_mode == LoopMode::Bounce { self.dir } else { 1.0 };
                let mut p = self.phase + base * dir * rate * dt;
                match self.loop_mode {
                    LoopMode::Loop => p = p.rem_euclid(1.0),
                    LoopMode::Once => p = p.clamp(0.0, 1.0),
                    LoopMode::Bounce => {
                        if p > 1.0 {
                            p = 2.0 - p;
                            self.dir = -self.dir;
                        } else if p < 0.0 {
                            p = -p;
                            self.dir = -self.dir;
                        }
                        p = p.clamp(0.0, 1.0);
                    }
                }
                self.phase = p;
            }
        }
        self.value = self.lo + (self.hi - self.lo) * self.phase;
    }
}

/// Parameter value of an ISF input.
#[derive(Clone, Debug, Serialize, Deserialize)]
pub enum ParamValue {
    /// float, long (rounded), point2D (2 channels)
    Anim(Vec<AnimParam>),
    Bool(bool),
    Color([f32; 4]),
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Param {
    pub name: String,
    pub value: ParamValue,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct EffectInst {
    pub uid: u64,
    pub path: PathBuf,
    pub active: bool,
    pub mix: Mix,
    /// the mix slider as an animated range (like a parameter); the renderer copies its value into
    /// mix.amount every frame. None in sessions from before: made from mix.amount
    #[serde(default)]
    pub mix_anim: Option<AnimParam>,
    pub params: Vec<Param>,
    #[serde(default)]
    pub seed: f32,
    /// ui: parameters folded out
    #[serde(default)]
    pub open: bool,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct ClipTransport {
    pub mode: PlayMode,
    pub loop_mode: LoopMode,
    pub speed: Speed,
    /// limiters, normalized 0..1
    pub in_pt: f32,
    pub out_pt: f32,
}

impl Default for ClipTransport {
    fn default() -> Self {
        ClipTransport {
            mode: PlayMode::Forward,
            loop_mode: LoopMode::Loop,
            speed: Speed::clip_default(),
            in_pt: 0.0,
            out_pt: 1.0,
        }
    }
}

/// One way a camera can deliver pictures (camera.rs lists and opens them).
#[derive(Clone, Debug, PartialEq, Eq, Serialize, Deserialize)]
pub struct CameraMode {
    pub w: i32,
    pub h: i32,
    /// frame rate as a fraction
    pub fps_n: i32,
    pub fps_d: i32,
    /// "MJPEG" or a raw format (YUY2, NV12, GRAY8 …)
    pub format: String,
}

impl CameraMode {
    pub fn fps(&self) -> f32 {
        self.fps_n as f32 / self.fps_d.max(1) as f32
    }

    pub fn label(&self) -> String {
        format!("{}x{} @ {:.0} fps · {}", self.w, self.h, self.fps(), self.format)
    }
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub enum SourceKind {
    /// mp4 clip with timeline
    Clip { path: PathBuf, transport: ClipTransport },
    /// isf generator
    Generator { path: PathBuf, params: Vec<Param> },
    /// NDI input (live, no timeline)
    Ndi { source: String },
    /// a camera or capture device (V4L2, live)
    Camera {
        /// the device (/dev/videoN)
        device: String,
        /// its name, as the system calls it
        #[serde(default)]
        name: String,
        /// the mode it runs in (None: whatever the device starts with)
        #[serde(default)]
        mode: Option<CameraMode>,
        #[serde(default)]
        fill: bool,
        #[serde(default)]
        crop: [f32; 4],
    },
    /// a window (or screen) of another program, through the desktop's screen-cast portal (live)
    Capture {
        /// the portal's restore token: the next start skips the picker where the desktop allows it
        #[serde(default)]
        token: String,
        /// fill the output (cropping what sticks out) instead of fitting it in (black bars)
        #[serde(default)]
        fill: bool,
        /// cut away at the edges, fractions of the window: left, top, right, bottom
        #[serde(default)]
        crop: [f32; 4],
    },
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Instance {
    pub id: u64,
    pub name: String,
    pub source: SourceKind,
    pub effects: Vec<EffectInst>,
    /// uInstanceSeed (random per instance, new on duplicate, saved)
    pub seed: f32,
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Layer {
    pub instance: Option<u64>,
    pub active: bool,
    pub mix: Mix,
    /// the mix slider as an animated range, like a parameter (range limits, forward / backward /
    /// bounce / jumpcut, loop, speed free or with the bpm); the renderer copies its value into
    /// mix.amount every frame. None in sessions from before: made from mix.amount
    #[serde(default)]
    pub mix_anim: Option<AnimParam>,
}

/// A mix animation (of a layer or an effect), made from mix.amount when there is none yet.
pub fn mix_anim<'a>(mix: &Mix, anim: &'a mut Option<AnimParam>) -> &'a mut AnimParam {
    let amount = mix.amount;
    anim.get_or_insert_with(|| AnimParam::new(amount, 0.0, 1.0))
}

/// Set a mix (ui, midi, mcp): the value and its animation together. With an animation running, it
/// moves on from there (as a parameter does).
pub fn set_mix(mix: &mut Mix, anim: &mut Option<AnimParam>, v: f32) {
    let v = v.clamp(0.0, 1.0);
    mix.amount = v;
    mix_anim(mix, anim).value = v;
}

impl Layer {
    /// The mix animation (made from mix.amount when the session has none yet).
    pub fn mix_anim(&mut self) -> &mut AnimParam {
        mix_anim(&self.mix, &mut self.mix_anim)
    }

    pub fn set_mix(&mut self, v: f32) {
        set_mix(&mut self.mix, &mut self.mix_anim, v);
    }
}

impl Master {
    pub fn brightness_anim(&mut self) -> &mut AnimParam {
        let b = self.brightness;
        self.brightness_anim.get_or_insert_with(|| AnimParam::new(b, 0.0, 1.0))
    }

    /// Set the brightness (ui, midi, mcp): value and animation together; pulling it up during a
    /// blackout ends the blackout.
    pub fn set_brightness(&mut self, v: f32) {
        let v = v.clamp(0.0, 1.0);
        if self.blackout && v > 0.0 {
            self.blackout = false;
        }
        self.brightness = v;
        self.brightness_anim().value = v;
    }
}

impl EffectInst {
    pub fn mix_anim(&mut self) -> &mut AnimParam {
        mix_anim(&self.mix, &mut self.mix_anim)
    }

    pub fn set_mix(&mut self, v: f32) {
        set_mix(&mut self.mix, &mut self.mix_anim, v);
    }

    /// Back to the default: always 100 %, the range open, no animation (right click, MIDI reset).
    pub fn reset_mix(&mut self) {
        self.mix.amount = 1.0;
        self.mix_anim = Some(AnimParam::new(1.0, 0.0, 1.0));
    }
}

impl Default for Layer {
    fn default() -> Self {
        Layer { instance: None, active: true, mix: Mix::default(), mix_anim: Some(AnimParam::new(1.0, 0.0, 1.0)) }
    }
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Master {
    pub brightness: f32,
    /// the brightness slider as an animated range (like a parameter); the renderer copies its value
    /// into brightness every frame. None in sessions from before: made from brightness
    #[serde(default)]
    pub brightness_anim: Option<AnimParam>,
    /// not saved as "on": always start with blackout/freeze off
    #[serde(skip)]
    pub blackout: bool,
    #[serde(skip)]
    pub freeze: bool,
}

impl Default for Master {
    fn default() -> Self {
        Master { brightness: 1.0, brightness_anim: Some(AnimParam::new(1.0, 0.0, 1.0)), blackout: false, freeze: false }
    }
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct OutputOptions {
    pub width: u32,
    pub height: u32,
    pub window_open: bool,
    pub fullscreen: bool,
    pub ndi_enabled: bool,
    pub ndi_name: String,
    /// folder with libndi.so.6 (empty = search the default places)
    #[serde(default)]
    pub ndi_lib_dir: String,
    /// output frame rate (25 / 30 / 50 / 60)
    #[serde(default = "default_fps")]
    pub fps: u32,
    /// screen index for the fullscreen output window (0 = first)
    #[serde(default)]
    pub screen: usize,
    /// start on the discrete NVIDIA GPU (PRIME render offload, applied at program start)
    #[serde(default)]
    pub prefer_nvidia: bool,
    /// projection mapping: the active preset (by name; the presets live in the config folder)
    #[serde(default)]
    pub mapping: String,
    /// the mapping is applied to the screen output
    #[serde(default)]
    pub mapping_on: bool,
    /// the mapping also on NDI / on the recording (default: they stay the clean composition)
    #[serde(default)]
    pub map_ndi: bool,
    #[serde(default)]
    pub map_rec: bool,
}

fn default_fps() -> u32 {
    60
}

fn bake_secs() -> f32 {
    10.0
}

fn yes() -> bool {
    true
}

impl Default for OutputOptions {
    fn default() -> Self {
        OutputOptions {
            width: 1920,
            height: 1080,
            window_open: false,
            fullscreen: false,
            ndi_enabled: false,
            ndi_name: "videoping".into(),
            ndi_lib_dir: String::new(),
            fps: 60,
            screen: 0,
            prefer_nvidia: false,
            mapping: String::new(),
            mapping_on: false,
            map_ndi: false,
            map_rec: false,
        }
    }
}

/// What recordings are written as: one setting for REC and bake.
#[derive(Clone, Copy, Debug, Default, PartialEq, Eq, Serialize, Deserialize)]
pub enum RecFormat {
    /// H.264 in mp4, hardware encoder: small files
    #[default]
    Mp4,
    /// HAP in .mov (REC: HAP, bake: HAP Alpha, with the slot's transparency): big files, cheap to play
    Hap,
}

/// General config of the program (not part of a session: save / load / new do not touch it).
/// Saved in ~/.config/videoping/config.json.
#[derive(Clone, Debug, PartialEq, Serialize, Deserialize)]
pub struct Config {
    /// resource meters (GPU time, VRAM, clip decoding) on slots, effects and in the top bar
    #[serde(default = "yes")]
    pub meters: bool,
    /// high contrast: brighter text and lines, darker panels (config tab → display)
    #[serde(default)]
    pub high_contrast: bool,
    /// folder for recordings (empty = ~/Videos/videoping)
    #[serde(default)]
    pub record_dir: String,
    /// what REC and bake write (config tab → recording): H.264 mp4 or HAP .mov
    #[serde(default)]
    pub rec_format: RecFormat,
    /// MCP server on localhost (Claude Code and other MCP clients control videoping)
    #[serde(default = "yes")]
    pub mcp: bool,
    #[serde(default = "mcp_port")]
    pub mcp_port: u16,
    /// MCP may read but not change anything (for shows)
    #[serde(default)]
    pub mcp_read_only: bool,
    /// ai tab: "anthropic" or "openai" (openai-compatible: OpenAI, Ollama, LM Studio ...)
    #[serde(default = "ai_provider")]
    pub ai_provider: String,
    #[serde(default = "ai_model")]
    pub ai_model_anthropic: String,
    #[serde(default)]
    pub ai_model_openai: String,
    /// ai tab with Claude Code: its model alias ("" = Claude Code's default)
    #[serde(default)]
    pub ai_model_claude_code: String,
    /// ai tab with Claude Code: MCP servers of other folders to bring along (names)
    #[serde(default)]
    pub ai_cc_servers: Vec<String>,
    /// api keys (this file is only readable by the user)
    #[serde(default)]
    pub ai_key_anthropic: String,
    #[serde(default)]
    pub ai_key_openai: String,
    /// empty = https://api.anthropic.com
    #[serde(default)]
    pub ai_url_anthropic: String,
    /// e.g. http://localhost:11434/v1 for Ollama; empty = https://api.openai.com/v1
    #[serde(default)]
    pub ai_url_openai: String,
    /// anthropic: low / medium / high
    #[serde(default = "ai_effort")]
    pub ai_effort: String,
    /// the shader editor's ai: reading and writing GLSL needs more thinking than the live chat
    #[serde(default = "ai_effort_shader")]
    pub ai_effort_shader: String,
    /// changes (set, load_file, add_effect) wait for "apply" in the chat
    #[serde(default)]
    pub ai_ask: bool,
    /// send output frames to the model as images (some local models cannot take images)
    #[serde(default = "yes")]
    pub ai_images: bool,
    /// the prepare grid: columns x rows, 1..=8 each (default 4 x 8, the bhoreal's columns 2-5)
    #[serde(default = "grid_cols")]
    pub grid_cols: usize,
    #[serde(default = "grid_rows")]
    pub grid_rows: usize,
    /// audio input (listened to, never played; for the level and the beat detector)
    #[serde(default)]
    pub audio_on: bool,
    /// pulse name of the device ("" = the system's default input; "<output>.monitor" = what it plays)
    #[serde(default)]
    pub audio_device: String,
    /// 0 = all channels mixed, n = channel n
    #[serde(default)]
    pub audio_channel: u32,
    #[serde(default)]
    pub audio_gain_db: f32,
    /// auto bpm: + = the beat clock later than the sound, - = earlier (a projector or screen that lags)
    #[serde(default)]
    pub audio_offset_ms: f32,
    /// bake (prepare detail): the length of a baked clip in seconds
    #[serde(default = "bake_secs")]
    pub bake_secs: f32,
}

fn grid_cols() -> usize {
    GRID_COLS
}
fn grid_rows() -> usize {
    GRID_ROWS
}

fn ai_provider() -> String {
    "anthropic".into()
}
fn ai_model() -> String {
    "claude-opus-5-5".into()
}
fn ai_effort_shader() -> String {
    "medium".into()
}
fn ai_effort() -> String {
    "low".into()
}

fn mcp_port() -> u16 {
    7466
}

impl Default for Config {
    fn default() -> Self {
        Config {
            meters: true,
            high_contrast: false,
            record_dir: String::new(),
            rec_format: RecFormat::default(),
            mcp: true,
            mcp_port: mcp_port(),
            mcp_read_only: false,
            ai_provider: ai_provider(),
            ai_model_anthropic: ai_model(),
            ai_model_openai: String::new(),
            ai_model_claude_code: String::new(),
            ai_cc_servers: vec![],
            ai_key_anthropic: String::new(),
            ai_key_openai: String::new(),
            ai_url_anthropic: String::new(),
            ai_url_openai: String::new(),
            ai_effort: ai_effort(),
            ai_effort_shader: ai_effort_shader(),
            ai_ask: false,
            ai_images: true,
            grid_cols: GRID_COLS,
            grid_rows: GRID_ROWS,
            audio_on: false,
            audio_device: String::new(),
            audio_channel: 0,
            audio_gain_db: 0.0,
            audio_offset_ms: 0.0,
            bake_secs: bake_secs(),
        }
    }
}

impl Config {
    pub fn record_dir(&self) -> std::path::PathBuf {
        if self.record_dir.trim().is_empty() {
            dirs::video_dir().or_else(|| dirs::home_dir().map(|h| h.join("Videos"))).unwrap_or_else(|| ".".into()).join("videoping")
        } else {
            std::path::PathBuf::from(self.record_dir.trim())
        }
    }
}

#[derive(Clone, Debug, Serialize, Deserialize)]
pub struct Session {
    pub slots: Vec<Option<Instance>>,
    pub page: usize,
    pub selected_instance: Option<u64>,
    /// the effect (uid) the "selected instance" controls point at (/sel/param/N: the Twister
    /// encoders); set by opening an effect; not saved
    #[serde(skip)]
    pub focus_fx: Option<u64>,
    pub layers: [Layer; NUM_LAYERS],
    pub selected_layer: usize,
    pub bpm: f32,
    /// auto bpm: the tempo from the audio input's beat detector (needs the audio input on)
    #[serde(default)]
    pub bpm_auto: bool,
    /// auto bpm: ½x / 2x on what it hears (e.g. 0.5 when it hears the hi-hats' double time)
    #[serde(default = "one")]
    pub bpm_auto_mult: f32,
    pub output_effects: Vec<EffectInst>,
    pub master: Master,
    pub output: OutputOptions,
    pub finder_roots: Vec<PathBuf>,
    /// finder favorites (★): pinned on top of their category
    #[serde(default)]
    pub finder_favs: Vec<PathBuf>,
    /// the finder as it was left (restored at start): the open category ("clips", "generators", …;
    /// None = all closed) and the folder groups opened / closed by hand ("kind|group" -> open);
    /// not undo steps
    #[serde(default = "finder_cat")]
    pub finder_cat: Option<String>,
    #[serde(default)]
    pub finder_open: std::collections::BTreeMap<String, bool>,
    pub next_id: u64,
}

fn finder_cat() -> Option<String> {
    Some("clips".into())
}

/// The shader pack that comes with videoping (generators and effects), first found of:
/// $VIDEOPING_PACK, <exe>/../share/videoping/isf-pack (a package: /usr/bin -> /usr/share, Flatpak
/// /app/bin -> /app/share, the tarball's bin/ -> share/), the repository when run from
/// target/release or target/debug, ./isf-pack.
pub fn pack_dir() -> Option<PathBuf> {
    find_pack(std::env::var_os("VIDEOPING_PACK").map(PathBuf::from), std::env::current_exe().ok(), std::env::current_dir().ok())
}

fn find_pack(env: Option<PathBuf>, exe: Option<PathBuf>, cwd: Option<PathBuf>) -> Option<PathBuf> {
    let mut c: Vec<PathBuf> = env.into_iter().collect();
    if let Some(bin) = exe.as_ref().and_then(|e| e.parent()) {
        c.push(bin.join("../share/videoping/isf-pack"));
        c.push(bin.join("../../isf-pack"));
    }
    if let Some(cwd) = cwd {
        c.push(cwd.join("isf-pack"));
    }
    c.into_iter().find(|p| p.is_dir()).map(|p| p.canonicalize().unwrap_or(p))
}

/// The finder folders of a new session: the current folder (only when it is a project folder:
/// started from the desktop menu it is the home folder or /, and scanning all of that would be
/// slow and full of unrelated files), the Videos folder, the shader pack.
pub fn default_finder_roots() -> Vec<PathBuf> {
    let home = dirs::home_dir();
    let mut roots: Vec<PathBuf> = vec![];
    if let Ok(cwd) = std::env::current_dir() {
        if Some(&cwd) != home.as_ref() && cwd.parent().is_some() {
            roots.push(cwd);
        }
    }
    if let Some(v) = dirs::video_dir() {
        roots.push(v);
    }
    if let Some(p) = pack_dir() {
        // not twice: the repository folder already contains the pack
        if !roots.iter().any(|r| p.starts_with(r)) {
            roots.push(p);
        }
    }
    roots
}

impl Default for Session {
    fn default() -> Self {
        let roots = default_finder_roots();
        Session {
            slots: vec![None; slots_per_page()],
            page: 0,
            selected_instance: None,
            focus_fx: None,
            layers: Default::default(),
            selected_layer: 0,
            bpm: 120.0,
            bpm_auto: false,
            bpm_auto_mult: 1.0,
            output_effects: vec![],
            master: Master::default(),
            output: OutputOptions::default(),
            finder_roots: roots,
            finder_favs: vec![],
            finder_cat: finder_cat(),
            finder_open: Default::default(),
            next_id: 1,
        }
    }
}

impl Session {
    /// ½x: the tempo, or in auto bpm what it hears
    pub fn bpm_half(&mut self) {
        if self.bpm_auto {
            self.bpm_auto_mult = (self.bpm_auto_mult * 0.5).max(0.25);
        } else {
            self.bpm = (self.bpm * 0.5).round().max(20.0);
        }
    }

    /// 2x: the tempo, or in auto bpm what it hears
    pub fn bpm_double(&mut self) {
        if self.bpm_auto {
            self.bpm_auto_mult = (self.bpm_auto_mult * 2.0).min(4.0);
        } else {
            self.bpm = (self.bpm * 2.0).round().min(300.0);
        }
    }

    pub fn new_id(&mut self) -> u64 {
        let id = self.next_id;
        self.next_id += 1;
        id
    }

    pub fn pages(&self) -> usize {
        self.slots.len().div_ceil(slots_per_page()).max(1)
    }

    pub fn find(&self, id: u64) -> Option<&Instance> {
        self.slots.iter().flatten().find(|i| i.id == id)
    }

    pub fn find_mut(&mut self, id: u64) -> Option<&mut Instance> {
        self.slots.iter_mut().flatten().find(|i| i.id == id)
    }

    pub fn slot_of(&self, id: u64) -> Option<usize> {
        self.slots.iter().position(|s| s.as_ref().is_some_and(|i| i.id == id))
    }

    /// mixer-layer the instance is live in
    pub fn live_layer(&self, id: u64) -> Option<usize> {
        self.layers.iter().position(|l| l.instance == Some(id))
    }

    /// first free slot (adds a page if all are full)
    pub fn first_free_slot(&mut self) -> usize {
        if let Some(i) = self.slots.iter().position(|s| s.is_none()) {
            return i;
        }
        let i = self.slots.len();
        self.slots.extend(std::iter::repeat_n(None, slots_per_page()));
        i
    }

    /// After the grid size changed (or a session was loaded): the flat slot list padded to whole
    /// pages (at least one), the page in range. Slots keep their number, so /slot/N keeps its clip;
    /// they just fall onto other pages.
    pub fn fit_pages(&mut self) {
        self.fit_pages_to(slots_per_page());
    }

    fn fit_pages_to(&mut self, per: usize) {
        let n = self.slots.len().max(1).div_ceil(per) * per;
        self.slots.resize(n, None);
        self.page = self.page.min(n / per - 1);
    }

    /// load instance into the selected mixer-layer. Already live in another layer -> nothing happens.
    /// L1 / L2 / L3 buttons and the thumbnail menu: load into layer `li` and select that layer.
    /// Not when it is live in another layer (an instance plays in one layer only): false then.
    pub fn load_into_layer(&mut self, li: usize, id: u64) -> bool {
        if li >= self.layers.len() || self.live_layer(id).is_some_and(|l| l != li) {
            return false;
        }
        self.selected_layer = li;
        self.load_into_selected_layer(id);
        true
    }

    pub fn load_into_selected_layer(&mut self, id: u64) {
        if let Some(l) = self.live_layer(id) {
            if l != self.selected_layer {
                return;
            }
        }
        self.layers[self.selected_layer].instance = Some(id);
        self.selected_instance = Some(id);
    }

    /// x on a slot: removes the instance, also from the mixer
    /// Is the instance in this slot loaded in a mixer-layer?
    pub fn slot_is_live(&self, slot: usize) -> bool {
        self.slots.get(slot).and_then(|s| s.as_ref()).is_some_and(|i| self.live_layer(i.id).is_some())
    }

    /// x on a slot: removes the instance. Not possible while it is live in the mixer
    /// (returns false then).
    pub fn delete_slot(&mut self, slot: usize) -> bool {
        if slot >= self.slots.len() || self.slot_is_live(slot) {
            return false;
        }
        if let Some(inst) = self.slots[slot].take() {
            if self.selected_instance == Some(inst.id) {
                self.selected_instance = None;
            }
        }
        true
    }

    /// A copy of an instance with its own ids (and so its own clocks and buffers), for baking: the
    /// original keeps playing as it is. Not put into a slot.
    pub fn bake_copy(&mut self, id: u64) -> Option<Instance> {
        let mut copy = self.find(id)?.clone();
        copy.id = self.new_id();
        for fx in &mut copy.effects {
            fx.uid = self.new_id();
        }
        Some(copy)
    }

    /// The first free slot after `slot` (else the first free one; new page when all are full).
    pub fn free_slot_after(&mut self, slot: Option<usize>) -> usize {
        if let Some(i) = slot.and_then(|s| (s + 1..self.slots.len()).find(|i| self.slots[*i].is_none())) {
            return i;
        }
        self.first_free_slot()
    }

    pub fn duplicate_slot(&mut self, slot: usize, rng: &mut Rng) -> Option<usize> {
        let mut copy = self.slots.get(slot)?.clone()?;
        copy.id = self.new_id();
        copy.seed = rng.next_f32();
        for fx in &mut copy.effects {
            fx.uid = self.new_id();
        }
        let free = self.first_free_slot();
        self.slots[free] = Some(copy);
        Some(free)
    }

    pub fn swap_slots(&mut self, a: usize, b: usize) {
        if a < self.slots.len() && b < self.slots.len() {
            self.slots.swap(a, b);
        }
    }
}

/// Small xorshift rng (no external dependency, deterministic enough for vj randomness).
pub struct Rng(u64);

impl Rng {
    pub fn new() -> Self {
        let seed = std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .map(|d| d.as_nanos() as u64)
            .unwrap_or(0x1234_5678)
            | 1;
        Rng(seed)
    }
    pub fn next_u64(&mut self) -> u64 {
        let mut x = self.0;
        x ^= x << 13;
        x ^= x >> 7;
        x ^= x << 17;
        self.0 = x;
        x
    }
    pub fn next_f32(&mut self) -> f32 {
        (self.next_u64() >> 40) as f32 / (1u64 << 24) as f32
    }
}

#[cfg(test)]
mod tests {

    #[test]
    fn finds_the_shader_pack() {
        let t = std::env::temp_dir().join(format!("vp-pack-{}", std::process::id()));
        let _ = std::fs::remove_dir_all(&t);
        // an installed package: <prefix>/bin/videoping and <prefix>/share/videoping/isf-pack
        std::fs::create_dir_all(t.join("usr/bin")).unwrap();
        std::fs::create_dir_all(t.join("usr/share/videoping/isf-pack/effects")).unwrap();
        let installed = super::find_pack(None, Some(t.join("usr/bin/videoping")), Some(t.join("nowhere")));
        assert_eq!(installed, Some(t.join("usr/share/videoping/isf-pack").canonicalize().unwrap()));
        // the repository: target/release/videoping
        std::fs::create_dir_all(t.join("repo/target/release")).unwrap();
        std::fs::create_dir_all(t.join("repo/isf-pack")).unwrap();
        let repo = super::find_pack(None, Some(t.join("repo/target/release/videoping")), None);
        assert_eq!(repo, Some(t.join("repo/isf-pack").canonicalize().unwrap()));
        // $VIDEOPING_PACK wins; nothing found: None
        assert_eq!(super::find_pack(Some(t.join("repo/isf-pack")), Some(t.join("usr/bin/videoping")), None), repo);
        assert_eq!(super::find_pack(None, Some(t.join("x/y")), Some(t.join("nowhere"))), None);
        let _ = std::fs::remove_dir_all(&t);
        // here (cargo test runs in the repository): the real pack
        assert!(super::pack_dir().is_some_and(|p| p.join("generators").is_dir() && p.join("effects").is_dir()));
    }

    use super::*;

    fn inst(s: &mut Session, slot: usize) -> u64 {
        let id = s.new_id();
        s.slots[slot] = Some(Instance {
            id,
            name: format!("i{id}"),
            source: SourceKind::Clip { path: "x.mp4".into(), transport: ClipTransport::default() },
            effects: vec![],
            seed: 0.5,
        });
        id
    }

    #[test]
    fn live_instance_not_loaded_into_second_layer() {
        let mut s = Session::default();
        let a = inst(&mut s, 0);
        s.selected_layer = 0;
        s.load_into_selected_layer(a);
        s.selected_layer = 1;
        s.load_into_selected_layer(a);
        assert_eq!(s.layers[0].instance, Some(a));
        assert_eq!(s.layers[1].instance, None);
    }

    #[test]
    fn live_instance_cannot_be_deleted() {
        let mut s = Session::default();
        let a = inst(&mut s, 3);
        s.load_into_selected_layer(a);
        assert!(!s.delete_slot(3));
        assert!(s.slots[3].is_some());
        assert_eq!(s.layers[0].instance, Some(a));
        s.layers[0].instance = None; // unloaded -> can be deleted
        assert!(s.delete_slot(3));
        assert!(s.slots[3].is_none());
    }

    #[test]
    fn load_into_layer_picks_the_layer() {
        let mut s = Session::default();
        let a = inst(&mut s, 0);
        let b = inst(&mut s, 1);
        assert!(s.load_into_layer(2, a));
        assert_eq!((s.layers[2].instance, s.selected_layer), (Some(a), 2));
        assert!(!s.load_into_layer(0, a), "live in L3: not into another layer too");
        assert_eq!(s.layers[0].instance, None);
        assert!(s.load_into_layer(2, b), "replaces what plays there");
        assert_eq!(s.layers[2].instance, Some(b));
        assert!(s.load_into_layer(0, a), "a is free again");
        assert!(!s.load_into_layer(7, a), "no such layer");
    }

    #[test]
    fn duplicate_gets_new_id_and_seed() {
        let mut s = Session::default();
        let a = inst(&mut s, 0);
        let mut rng = Rng::new();
        let ns = s.duplicate_slot(0, &mut rng).unwrap();
        let b = s.slots[ns].as_ref().unwrap();
        assert_ne!(b.id, a);
        assert_ne!(b.seed, 0.5);
    }

    #[test]
    fn full_page_adds_page() {
        let mut s = Session::default();
        for i in 0..slots_per_page() {
            inst(&mut s, i);
        }
        let free = s.first_free_slot();
        assert_eq!(free, slots_per_page());
        assert_eq!(s.pages(), 2);
    }

    /// A new grid size: the flat slot list re-flows into pages of the new size; no clip is lost,
    /// each keeps its slot number (so /slot/N keeps its clip), the page stays in range.
    #[test]
    fn grid_size_reflows_pages() {
        let mut s = Session::default();
        s.slots.resize(40, None);
        let a = inst(&mut s, 0);
        let b = inst(&mut s, 33);
        s.page = 1;
        // 8 x 8: one page of 64
        s.fit_pages_to(64);
        assert_eq!((s.slots.len(), s.page), (64, 0));
        // 4 x 4: pages of 16; the clip in slot 33 is on page 3 now
        s.fit_pages_to(16);
        assert_eq!(s.slots.len(), 64);
        assert_eq!((s.slot_of(a), s.slot_of(b)), (Some(0), Some(33)));
        assert_eq!(s.slots.len().div_ceil(16), 4);
        s.page = 3;
        // back to 4 x 8: never shorter (nothing is dropped), the page clamped
        s.fit_pages_to(32);
        assert_eq!((s.slots.len(), s.page), (64, 1));
        assert_eq!(s.slot_of(b), Some(33));
        // an empty list becomes one page
        let mut e = Session::default();
        e.slots.clear();
        e.fit_pages_to(32);
        assert_eq!(e.slots.len(), 32);
    }

    #[test]
    fn speed_half_double() {
        let mut sp = Speed::clip_default();
        sp.double(false);
        assert_eq!(sp.free, 2.0);
        // free jumpcut: ½x / 2x change the jumps per second, not the playback rate
        sp.double(true);
        assert_eq!((sp.free, sp.jump_hz), (2.0, 4.0));
        // 4 jumps/s at 120 bpm (2 beats/s) = every half beat; the bpm does not change the rate in seconds
        assert_eq!(sp.jump_beats(120.0), 0.5);
        assert_eq!(sp.jump_beats(60.0), 0.25);
        sp.bpm_mode = true;
        assert_eq!(sp.jump_beats(120.0), 4.0, "bpm mode: every N beats");
        sp.double(true); // 2x in bpm mode = half the beats
        assert_eq!(sp.beats, 2.0);
        sp.half(false);
        assert_eq!(sp.beats, 4.0);
    }

    #[test]
    fn anim_bpm_cycle_and_bounce() {
        let mut rng = Rng::new();
        let mut a = AnimParam::new(0.0, 0.0, 1.0);
        a.mode = PlayMode::Forward;
        a.speed.bpm_mode = true;
        a.speed.beats = 4.0; // 120 bpm -> one cycle = 2 s
        a.tick(1.0, 120.0, false, &mut rng);
        assert!((a.value - 0.5).abs() < 1e-4);
        a.loop_mode = LoopMode::Bounce;
        a.tick(1.5, 120.0, false, &mut rng); // 0.5 + 0.75 = 1.25 -> bounces to 0.75
        assert!((a.value - 0.75).abs() < 1e-4);
        assert_eq!(a.dir, -1.0);
    }

    #[test]
    fn anim_jumpcut_only_on_jump() {
        let mut rng = Rng::new();
        let mut a = AnimParam::new(0.3, 0.0, 1.0);
        a.mode = PlayMode::Jumpcut;
        a.tick(0.5, 120.0, false, &mut rng);
        assert_eq!(a.value, 0.3);
        a.tick(0.5, 120.0, true, &mut rng);
        assert!(a.value >= 0.0 && a.value <= 1.0);
    }

    #[test]
    fn blackout_freeze_not_saved_on() {
        let mut s = Session::default();
        s.master.blackout = true;
        s.master.freeze = true;
        let back: Session = serde_json::from_str(&serde_json::to_string(&s).unwrap()).unwrap();
        assert!(!back.master.blackout && !back.master.freeze);
    }
}
