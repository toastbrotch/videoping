//! Render engine: instances (clip / generator + effect chain), mixer, output effects,
//! master, NDI readback.
//!
//! `unsafe` here: glow marks every OpenGL call unsafe (Rust cannot check the driver). Plain state calls
//! (bind, uniforms, draw, delete) on objects we created are fine as they are; blocks that hand GL a
//! pointer or a size say why that is right in a `SAFETY:` comment.

use crate::gfx::{reset_state, Alpha, Builtins, Gl, Program, Target, UploadTex};
use crate::isf::{self, InputKind, IsfInfo};
use crate::meter::{DecodeInfo, GpuTimer, Key};
use crate::record::Recorder;
use crate::ndi::{FrameMsg, NdiReceiver, NdiSender};
use crate::state::{EffectInst, Instance, Param, ParamValue, Rng, Session, SourceKind, NUM_LAYERS};
use crate::video::Player;
use glow::HasContext;
use std::collections::HashMap;
use std::path::{Path, PathBuf};
use std::time::{Instant, SystemTime};

pub const THUMB_W: i32 = 256;
pub const THUMB_H: i32 = 144;

pub struct Shader {
    pub info: Option<IsfInfo>,
    prog: Option<Program>,
    /// bool inputs had to be declared as float (see isf::build_fragment)
    bool_as_float: bool,
    pub error: Option<String>,
    mtime: Option<SystemTime>,
    /// isf::compile_key of the file: a change of only the favorites needs no recompile
    key: u64,
    checked: Instant,
}

fn file_key(p: &Path) -> u64 {
    std::fs::read_to_string(p).map(|t| isf::compile_key(&t)).unwrap_or(0)
}

fn mtime(p: &Path) -> Option<SystemTime> {
    std::fs::metadata(p).and_then(|m| m.modified()).ok()
}

impl Shader {
    fn load(gl: &Gl, path: &Path) -> Shader {
        let mt = mtime(path);
        let key = file_key(path);
        let built = isf::parse_info(path).and_then(|(info, body)| {
            let custom_vs = isf::custom_vertex(path);
            let compile = |bool_as_float| {
                let vs = isf::build_vertex(&info, custom_vs.as_deref(), bool_as_float);
                let fs = isf::build_fragment(&info, &body, bool_as_float);
                Program::new(gl, &vs, &fs)
            };
            match compile(false) {
                Ok(p) => Ok((info, p, false)),
                Err(e) => {
                    let has_bool = info.inputs.iter().any(|i| matches!(i.kind, InputKind::Bool { .. } | InputKind::Event));
                    let retry = has_bool
                        .then(|| compile(true).ok())
                        .flatten();
                    match retry {
                        Some(p) => Ok((info, p, true)),
                        None => Err(format!("{}: {e}", info.name)),
                    }
                }
            }
        });
        match built {
            Ok((info, prog, bool_as_float)) => Shader {
                info: Some(info),
                prog: Some(prog),
                bool_as_float,
                error: None,
                mtime: mt,
                key,
                checked: Instant::now(),
            },
            Err(e) => {
                eprintln!("isf: {e}");
                Shader {
                    info: isf::parse_info(path).ok().map(|x| x.0),
                    prog: None,
                    bool_as_float: false,
                    error: Some(e),
                    mtime: mt,
                    key,
                    checked: Instant::now(),
                }
            }
        }
    }
}

/// Render state of one ISF shader use (generator or effect): pass buffers, time.
#[derive(Default)]
pub struct PassState {
    targets: HashMap<String, [Target; 2]>,
    time: f32,
    frame: i32,
}

impl PassState {
    fn delete(&mut self, gl: &Gl) {
        for (_, [a, b]) in self.targets.drain() {
            a.delete(gl);
            b.delete(gl);
        }
    }
}

struct InstGpu {
    player: Option<Player>,
    ndi_recv: Option<NdiReceiver>,
    /// window capture (kept while the instance exists: restarting it could bring up the picker)
    capture: Option<crate::capture::Capture>,
    /// the last frame taken from its camera (cameras are shared: Renderer::cameras)
    cam_seen: u64,
    player_error: Option<String>,
    upload: UploadTex,
    src: Target,
    fx_raw: Target,
    ping: [Target; 2],
    thumb: Target,
    /// full size, over a checkerboard: only while the app shows the instance in a big preview
    /// (Renderer::view_ids)
    view: Option<Target>,
    gen_state: PassState,
    out: Option<glow::Texture>,
    last_active: Instant,
    has_frame: bool,
}

impl InstGpu {
    fn new(gl: &Gl, w: i32, h: i32) -> InstGpu {
        InstGpu {
            player: None,
            ndi_recv: None,
            capture: None,
            cam_seen: 0,
            player_error: None,
            upload: UploadTex::new(gl),
            src: Target::new(gl, w, h),
            fx_raw: Target::new(gl, w, h),
            ping: [Target::new(gl, w, h), Target::new(gl, w, h)],
            thumb: Target::new(gl, THUMB_W, THUMB_H),
            view: None,
            gen_state: PassState::default(),
            out: None,
            last_active: Instant::now(),
            has_frame: false,
        }
    }
    fn delete(&mut self, gl: &Gl) {
        self.upload.delete(gl);
        self.src.delete(gl);
        self.fx_raw.delete(gl);
        for t in &self.ping {
            t.delete(gl);
        }
        self.thumb.delete(gl);
        if let Some(v) = self.view.take() {
            v.delete(gl);
        }
        self.gen_state.delete(gl);
    }
}

pub struct FrameCtx<'a> {
    pub dt: f32,
    pub bpm: f32,
    pub beat_prev: f64,
    pub beat_now: f64,
    pub rng: &'a mut Rng,
}

impl FrameCtx<'_> {
    /// did a jumpcut boundary (every `n` beats) pass this frame?
    pub fn jump(&self, n: f32) -> bool {
        let n = n.max(0.0625) as f64;
        (self.beat_now / n).floor() != (self.beat_prev / n).floor()
    }
}

/// Clip info shown in the ui (timeline).
#[derive(Clone, Copy, Default)]
pub struct ClipStatus {
    pub position: f64,
    pub duration: Option<f64>,
}

pub struct Renderer {
    pub b: Builtins,
    /// how often a loaded shader was compiled again because its file changed (self-test)
    pub hot_reloads: u32,
    /// instances shown in a big preview (prepare detail, finder, shader editor): they get a full
    /// size view over a checkerboard; set by the app every frame
    pub view_ids: Vec<u64>,
    w: i32,
    h: i32,
    shaders: HashMap<PathBuf, Shader>,
    insts: HashMap<u64, InstGpu>,
    fx_states: HashMap<u64, PassState>,
    black: Target,
    comp: [Target; 2],
    fx_raw: Target,
    frozen: Target,
    pub out: Target,
    /// the projection-mapped output (screen; NDI / recording when chosen)
    pub mapped: Target,
    /// test grid (mapping), drawn when used
    grid: Target,
    /// the mapping was applied this frame: the screen shows `mapped`
    pub mapping_on: bool,
    ndi_flip: Target,
    pbos: [glow::Buffer; 2],
    pbo_pending: [bool; 2],
    pbo_idx: usize,
    pub ndi: Option<NdiSender>,
    pub ndi_error: Option<String>,
    /// folder with libndi (from the output options), also used for NDI input
    pub ndi_lib_dir: String,
    /// NDI input status per instance: (w, h, fps), None = no signal
    pub ndi_status: HashMap<u64, Option<(i32, i32, f32)>>,
    /// window captures: where each is, and (width, height, fps) while frames come
    pub capture_status: HashMap<u64, (crate::capture::State, Option<(i32, i32, f32)>)>,
    /// open cameras by device, shared by every instance (and the preview) using it; closed 1 s after
    /// nothing shows it any more (its light goes off, other programs can use it)
    cameras: HashMap<String, (crate::camera::Camera, Instant)>,
    /// a device that failed to open: the error, retried after 3 s (e.g. plugged in again)
    camera_errors: HashMap<String, (String, Instant)>,
    /// cameras: (width, height, fps) while frames come, or the error
    pub camera_status: HashMap<u64, Result<Option<(i32, i32, f32)>, String>>,
    /// captures picked in the finder, handed to their new instance at its first frame
    pending_captures: HashMap<u64, crate::capture::Capture>,
    ndi_key: Option<String>,
    pub clip_status: HashMap<u64, ClipStatus>,
    pub pending_scrub: Vec<(u64, f32)>,
    /// GPU time per source / effect (resource meters)
    pub meter: GpuTimer,
    /// recording of the output (None = not recording)
    pub rec: Option<Recorder>,
    /// a prepare instance being baked into a clip (one at a time)
    pub bake: Option<Bake>,
    /// the recording's conversion target (NV12: R8, w x h*3/2; HAP: one DXT block per pixel) and its
    /// readback buffers
    rec_nv12: Option<Target>,
    rec_pbos: [glow::Buffer; 2],
    rec_pending: [bool; 2],
    rec_idx: usize,
}

impl Renderer {
    pub fn new(gl: &Gl, w: i32, h: i32) -> Renderer {
        let pbos = unsafe { [gl.create_buffer().expect("pbo"), gl.create_buffer().expect("pbo")] };
        let rec_pbos = unsafe { [gl.create_buffer().expect("pbo"), gl.create_buffer().expect("pbo")] };
        let r = Renderer {
            b: Builtins::new(gl),
            view_ids: Vec::new(),
            w,
            h,
            shaders: HashMap::new(),
            hot_reloads: 0,
            insts: HashMap::new(),
            fx_states: HashMap::new(),
            black: Target::new(gl, 4, 4),
            comp: [Target::new(gl, w, h), Target::new(gl, w, h)],
            fx_raw: Target::new(gl, w, h),
            frozen: Target::new(gl, w, h),
            out: Target::new(gl, w, h),
            mapped: Target::new(gl, w, h),
            grid: Target::new(gl, w, h),
            mapping_on: false,
            ndi_flip: Target::new(gl, w, h),
            pbos,
            pbo_pending: [false; 2],
            pbo_idx: 0,
            ndi: None,
            ndi_error: None,
            ndi_lib_dir: String::new(),
            ndi_status: HashMap::new(),
            capture_status: HashMap::new(),
            pending_captures: HashMap::new(),
            cameras: HashMap::new(),
            camera_errors: HashMap::new(),
            camera_status: HashMap::new(),
            ndi_key: None,
            clip_status: HashMap::new(),
            pending_scrub: vec![],
            meter: GpuTimer::new(),
            rec: None,
            bake: None,
            rec_nv12: None,
            rec_pbos,
            rec_pending: [false; 2],
            rec_idx: 0,
        };
        reset_state(gl);
        r
    }

    pub fn size(&self) -> (i32, i32) {
        (self.w, self.h)
    }

    /// Change output resolution: all full-size targets are recreated.
    pub fn resize(&mut self, gl: &Gl, w: i32, h: i32) {
        if w == self.w && h == self.h {
            return;
        }
        self.w = w;
        self.h = h;
        // a recording has one fixed size: it ends when the output resolution changes
        self.stop_recording(gl);
        for t in self.comp.iter().chain([&self.fx_raw, &self.frozen, &self.out, &self.ndi_flip, &self.mapped, &self.grid]) {
            t.delete(gl);
        }
        self.mapped = Target::new(gl, w, h);
        self.grid = Target::new(gl, w, h);
        self.comp = [Target::new(gl, w, h), Target::new(gl, w, h)];
        self.fx_raw = Target::new(gl, w, h);
        self.frozen = Target::new(gl, w, h);
        self.out = Target::new(gl, w, h);
        self.ndi_flip = Target::new(gl, w, h);
        for (_, mut g) in self.insts.drain() {
            g.delete(gl);
        }
        for (_, mut s) in self.fx_states.drain() {
            s.delete(gl);
        }
        self.pbo_pending = [false; 2];
    }

    /// Drop the GPU state of all instances and effects (new / load session). Output buffers, NDI
    /// and a running recording stay.
    pub fn drop_all_instances(&mut self, gl: &Gl) {
        for (_, mut g) in self.insts.drain() {
            g.delete(gl);
        }
        for (_, mut st) in self.fx_states.drain() {
            st.delete(gl);
        }
        self.clip_status.clear();
        self.ndi_status.clear();
        self.capture_status.clear();
        self.camera_status.clear();
        self.cameras.clear();
    }

    /// Compile again at the next use (the shader editor wrote the file).
    pub fn reload_shader(&mut self, gl: &Gl, path: &Path) {
        if let Some(old) = self.shaders.remove(path) {
            if let Some(p) = old.prog {
                p.delete(gl);
            }
        }
    }

    pub fn shader_info(&mut self, gl: &Gl, path: &Path) -> Option<&IsfInfo> {
        self.shader(gl, path).info.as_ref()
    }

    /// Every loaded shader that does not compile, with its error (MCP).
    pub fn shader_errors(&self) -> Vec<(PathBuf, String)> {
        let mut v: Vec<(PathBuf, String)> = self.shaders.iter().filter_map(|(p, s)| s.error.clone().map(|e| (p.clone(), e))).collect();
        v.sort();
        v
    }

    /// A downscaled copy of a texture (src_w x src_h, bottom-up) as RGBA rows, top row first:
    /// scaled on the GPU, then one small synchronous read (MCP "frame").
    pub fn snapshot(&mut self, gl: &Gl, tex: glow::Texture, src_w: i32, src_h: i32, width: i32) -> (i32, i32, Vec<u8>) {
        let w = width.clamp(16, src_w.max(16));
        let h = ((w as f32 * src_h as f32 / src_w.max(1) as f32).round() as i32).max(1);
        let t = Target::new(gl, w, h);
        // with alpha over black: what it adds to the output (opaque pictures are unchanged)
        self.b.blit_mode(gl, tex, src_w, src_h, &t, true, Alpha::OverBlack);
        let mut buf = vec![0u8; (w * h * 4) as usize];
        unsafe {
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, Some(t.fbo));
            gl.read_pixels(0, 0, w, h, glow::RGBA, glow::UNSIGNED_BYTE, glow::PixelPackData::Slice(Some(&mut buf)));
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, None);
        }
        t.delete(gl);
        reset_state(gl);
        (w, h, buf)
    }

    pub fn shader_error(&self, path: &Path) -> Option<&str> {
        self.shaders.get(path).and_then(|s| s.error.as_deref())
    }

    /// Get (compile on first use, hot-reload when the file changes).
    fn shader(&mut self, gl: &Gl, path: &Path) -> &mut Shader {
        let reload = match self.shaders.get_mut(path) {
            None => true,
            Some(s) => {
                if s.checked.elapsed().as_millis() > 1000 {
                    s.checked = Instant::now();
                    let mt = mtime(path);
                    // changed, unless only the favorites in the header did (no recompile, no
                    // reset of feedback buffers while it plays)
                    if mt != s.mtime && file_key(path) == s.key {
                        s.mtime = mt;
                    }
                    mt != s.mtime
                } else {
                    false
                }
            }
        };
        if reload {
            if self.shaders.contains_key(path) {
                self.hot_reloads += 1;
            }
            if let Some(old) = self.shaders.remove(path) {
                if let Some(p) = old.prog {
                    p.delete(gl);
                }
            }
            self.shaders.insert(path.to_path_buf(), Shader::load(gl, path));
        }
        self.shaders.get_mut(path).unwrap()
    }

    pub fn player_error(&self, id: u64) -> Option<&str> {
        self.insts.get(&id).and_then(|g| g.player_error.as_deref())
    }

    pub fn thumb(&self, id: u64) -> Option<glow::Texture> {
        self.insts.get(&id).filter(|g| g.has_frame).map(|g| g.thumb.tex)
    }

    /// Own VRAM of an instance (source, effect ping-pong, thumbnail, generator passes).
    pub fn vram_inst(&self, id: u64) -> u64 {
        let Some(g) = self.insts.get(&id) else { return 0 };
        let t = |t: &Target| t.w as u64 * t.h as u64 * 4;
        t(&g.src) + t(&g.fx_raw) + t(&g.ping[0]) + t(&g.ping[1]) + t(&g.thumb) + g.view.as_ref().map_or(0, t)
            + g.upload.w.max(0) as u64 * g.upload.h.max(0) as u64 * 4
            + pass_bytes(&g.gen_state)
    }

    /// Own VRAM of an effect (its persistent / pass buffers).
    pub fn vram_fx(&self, uid: u64) -> u64 {
        self.fx_states.get(&uid).map(pass_bytes).unwrap_or(0)
    }

    /// All VRAM videoping allocated for frames (instances, effects, mixer / output buffers).
    pub fn vram_total(&self) -> u64 {
        let t = |t: &Target| t.w as u64 * t.h as u64 * 4;
        let own: u64 = self.comp.iter().chain([&self.fx_raw, &self.frozen, &self.out, &self.ndi_flip]).map(t).sum();
        own + self.insts.keys().map(|id| self.vram_inst(*id)).sum::<u64>() + self.fx_states.values().map(pass_bytes).sum::<u64>()
    }

    /// Decoding info of a clip instance (None: not a clip or not playing).
    pub fn decode_info(&self, id: u64) -> Option<DecodeInfo> {
        self.insts.get(&id).and_then(|g| g.player.as_ref()).map(|p| p.decode_info())
    }

    pub fn output_of(&self, id: u64) -> Option<glow::Texture> {
        self.insts.get(&id).and_then(|g| g.out)
    }

    /// The big preview of an instance: full size over a checkerboard (when its id is in
    /// view_ids), else the thumbnail (over black).
    pub fn view_of(&self, id: u64) -> Option<glow::Texture> {
        self.insts.get(&id).filter(|g| g.has_frame).map(|g| g.view.as_ref().map_or(g.thumb.tex, |v| v.tex))
    }

    /// Run all passes of an ISF shader into `dst`.
    #[allow(clippy::too_many_arguments)]
    fn run_isf(
        &mut self,
        gl: &Gl,
        path: &Path,
        params: &mut [Param],
        state_key: StateKey,
        input: Option<glow::Texture>,
        dst: &Target,
        seed: f32,
        dt: f32,
    ) -> bool {
        let black = self.black.tex;
        let (w, h) = (dst.w, dst.h);
        let shader = self.shader(gl, path);
        let (Some(info), Some(_)) = (shader.info.clone(), shader.prog.as_ref()) else {
            dst.clear(gl);
            return false;
        };
        // take the pass state out to avoid double borrows
        let mut state = match state_key {
            StateKey::Gen(id) => self.insts.get_mut(&id).map(|g| std::mem::take(&mut g.gen_state)).unwrap_or_default(),
            StateKey::Fx(uid) => self.fx_states.remove(&uid).unwrap_or_default(),
        };
        state.time += dt;
        let npasses = info.passes.len();
        for (pi, pass) in info.passes.iter().enumerate() {
            if let Some(t) = &pass.target {
                if !state.targets.contains_key(t) {
                    state.targets.insert(t.clone(), [Target::new(gl, w, h), Target::new(gl, w, h)]);
                }
            }
            let shader = self.shaders.get_mut(path).unwrap();
            let bool_as_float = shader.bool_as_float;
            let prog = shader.prog.as_mut().unwrap();
            match &pass.target {
                Some(t) => state.targets[t][1].bind(gl),
                None => dst.bind(gl),
            }
            prog.use_prog(gl);
            prog.f1(gl, "TIME", state.time);
            prog.f1(gl, "TIMEDELTA", dt);
            prog.f2(gl, "RENDERSIZE", w as f32, h as f32);
            prog.i1(gl, "PASSINDEX", pi as i32);
            prog.i1(gl, "FRAMEINDEX", state.frame);
            prog.f1(gl, "uInstanceSeed", seed);
            prog.f4(gl, "DATE", date_uniform());
            let mut unit = 0u32;
            for inp in &info.inputs {
                let p = params.iter().find(|p| p.name == inp.name);
                match (&inp.kind, p.map(|p| &p.value)) {
                    (InputKind::Float { .. }, Some(ParamValue::Anim(a))) => prog.f1(gl, &inp.name, a[0].value),
                    (InputKind::Long { .. }, Some(ParamValue::Anim(a))) => {
                        prog.i1(gl, &inp.name, a[0].value.round() as i32)
                    }
                    (InputKind::Bool { .. } | InputKind::Event, Some(ParamValue::Bool(v))) => {
                        if bool_as_float {
                            prog.f1(gl, &inp.name, *v as i32 as f32)
                        } else {
                            prog.i1(gl, &inp.name, *v as i32)
                        }
                    }
                    (InputKind::Color { .. }, Some(ParamValue::Color(c))) => prog.f4(gl, &inp.name, *c),
                    (InputKind::Point2D { .. }, Some(ParamValue::Anim(a))) if a.len() == 2 => {
                        prog.f2(gl, &inp.name, a[0].value, a[1].value)
                    }
                    (InputKind::Image, _) => {
                        let tex = if inp.name == "inputImage" { input.unwrap_or(black) } else { black };
                        prog.tex(gl, &inp.name, unit, Some(tex));
                        unit += 1;
                    }
                    (InputKind::Audio, _) => {
                        prog.tex(gl, &inp.name, unit, Some(black));
                        unit += 1;
                    }
                    _ => {}
                }
            }
            for (name, pair) in &state.targets {
                prog.tex(gl, name, unit, Some(pair[0].tex));
                unit += 1;
            }
            // pass target bound again (tex() calls don't change the framebuffer)
            match &pass.target {
                Some(t) => state.targets[t][1].bind(gl),
                None => dst.bind(gl),
            }
            self.b.quad.draw(gl);
            if let Some(t) = &pass.target {
                let pair = state.targets.get_mut(t).unwrap();
                pair.swap(0, 1);
                if pi + 1 == npasses {
                    let tex = pair[0].tex;
                    self.b.blit(gl, tex, w, h, dst, false);
                }
            }
        }
        // events are one-frame pulses
        for inp in &info.inputs {
            if inp.kind == InputKind::Event {
                if let Some(p) = params.iter_mut().find(|p| p.name == inp.name) {
                    p.value = ParamValue::Bool(false);
                }
            }
        }
        state.frame += 1;
        match state_key {
            StateKey::Gen(id) => {
                if let Some(g) = self.insts.get_mut(&id) {
                    g.gen_state = state;
                }
            }
            StateKey::Fx(uid) => {
                self.fx_states.insert(uid, state);
            }
        }
        true
    }

    /// Effect chain: input -> (effect -> mix with input) * n. Returns the result texture.
    fn run_effects(
        &mut self,
        gl: &Gl,
        effects: &mut [EffectInst],
        input: glow::Texture,
        raw: Option<u64>,
        pings: PingSel,
        fc: &mut FrameCtx,
    ) -> glow::Texture {
        let mut cur = input;
        let mut pi = 0;
        for fx in effects.iter_mut() {
            tick_params(&mut fx.params, fc);
            // the effect's mix animation moves on (like parameters); the effect mix uses its value
            let a = fx.mix_anim();
            let jump = a.mode == crate::state::PlayMode::Jumpcut && fc.jump(a.speed.jump_beats(fc.bpm));
            a.tick(fc.dt, fc.bpm, jump, fc.rng);
            let v = a.value.clamp(0.0, 1.0);
            fx.mix.amount = v;
            if !fx.active {
                continue;
            }
            let idx = pi;
            let (raw_t, ping_t) = self.take_targets(raw, pings, idx);
            self.meter.begin(gl, Key::Fx(fx.uid));
            let ok = self.run_isf(gl, &fx.path, &mut fx.params, StateKey::Fx(fx.uid), Some(cur), &raw_t, fx.seed, fc.dt);
            if ok {
                // the effect's alpha becomes the alpha of what comes out (keys, transparency)
                self.b.fx_mix(gl, cur, raw_t.tex, &fx.mix, &ping_t);
                cur = ping_t.tex;
                pi ^= 1;
            }
            self.meter.end(gl);
            self.put_targets(raw, pings, raw_t, ping_t, idx);
        }
        cur
    }

    // Targets are moved out temporarily so that `run_isf(&mut self)` can be called.
    fn take_targets(&mut self, raw: Option<u64>, pings: PingSel, pi: usize) -> (Target, Target) {
        match (raw, pings) {
            (Some(id), PingSel::Inst) => {
                let g = self.insts.get_mut(&id).unwrap();
                let r = std::mem::replace(&mut g.fx_raw, ph(&self.black));
                let p = std::mem::replace(&mut g.ping[pi], ph(&self.black));
                (r, p)
            }
            _ => {
                let r = std::mem::replace(&mut self.fx_raw, ph(&self.black));
                let p = std::mem::replace(&mut self.comp[pi], ph(&self.black));
                (r, p)
            }
        }
    }

    fn put_targets(&mut self, raw: Option<u64>, pings: PingSel, r: Target, p: Target, pi: usize) {
        match (raw, pings) {
            (Some(id), PingSel::Inst) => {
                let g = self.insts.get_mut(&id).unwrap();
                g.fx_raw = r;
                g.ping[pi] = p;
            }
            _ => {
                self.fx_raw = r;
                self.comp[pi] = p;
            }
        }
    }

    /// Render one instance (source + effects). Returns its output texture.
    pub fn render_instance(&mut self, gl: &Gl, inst: &mut Instance, fc: &mut FrameCtx) -> Option<glow::Texture> {
        let (w, h) = (self.w, self.h);
        let id = inst.id;
        self.insts.entry(id).or_insert_with(|| InstGpu::new(gl, w, h));
        self.meter.begin(gl, Key::Src(id));
        let g = self.insts.get_mut(&id).unwrap();
        g.last_active = Instant::now();

        match &mut inst.source {
            SourceKind::Clip { path, transport } => {
                if g.player.is_none() && g.player_error.is_none() {
                    match Player::new(path) {
                        Ok(p) => g.player = Some(p),
                        Err(e) => {
                            eprintln!("video: {e}");
                            g.player_error = Some(e);
                        }
                    }
                }
                if let Some(p) = g.player.as_mut() {
                    if let Some(pos) = self.pending_scrub.iter().rev().find(|s| s.0 == id).map(|s| s.1) {
                        p.scrub(pos);
                    }
                    p.update(transport, fc.bpm, fc.jump(transport.speed.jump_beats(fc.bpm)), fc.rng);
                    if let Some(e) = p.error.take() {
                        if g.player_error.as_deref() != Some(e.as_str()) {
                            eprintln!("video: {}: {e}", path.display());
                        }
                        g.player_error = Some(e);
                    }
                    self.clip_status.insert(id, ClipStatus { position: p.position, duration: p.duration });
                    let up = &mut g.upload;
                    let got = p.take_frame(|f| match f.hap.first() {
                        Some(_) => up.upload_compressed(gl, f.w, f.h, &f.hap),
                        None => up.upload(gl, f.w, f.h, f.stride, &f.data),
                    });
                    if got.is_some() {
                        g.has_frame = true;
                    }
                    if g.upload.w > 0 {
                        let src = std::mem::replace(&mut g.src, ph(&self.black));
                        // clips keep their alpha (HAP Alpha); opaque ones come with 255
                        self.b.blit_upload(gl, &g.upload, &src, true, Alpha::Keep);
                        self.insts.get_mut(&id).unwrap().src = src;
                    }
                }
            }
            SourceKind::Ndi { source } => {
                // retry once libndi got loaded (e.g. after setting the NDI library folder)
                if g.ndi_recv.is_none() && g.player_error.is_some() && crate::ndi::loaded().is_some() {
                    g.player_error = None;
                }
                if g.ndi_recv.is_none() && g.player_error.is_none() {
                    match crate::ndi::lib(&self.ndi_lib_dir).and_then(|l| NdiReceiver::new(l, source)) {
                        Ok(r) => g.ndi_recv = Some(r),
                        Err(e) => g.player_error = Some(e),
                    }
                }
                if let Some(rx) = g.ndi_recv.as_mut() {
                    let up = &mut g.upload;
                    if rx.take_frame(|f| up.upload(gl, f.w, f.h, f.stride, &f.data)).is_some() {
                        g.has_frame = true;
                    }
                    self.ndi_status.insert(id, rx.status());
                    if g.upload.w > 0 {
                        let (tex, uw, uh) = (g.upload.tex, g.upload.w, g.upload.h);
                        let src = std::mem::replace(&mut g.src, ph(&self.black));
                        self.b.blit(gl, tex, uw, uh, &src, true);
                        self.insts.get_mut(&id).unwrap().src = src;
                    }
                }
            }
            SourceKind::Camera { device, mode, fill, crop, .. } => {
                // the device's camera, opened once (again with another mode)
                let reopen = self.cameras.get(device.as_str()).is_some_and(|(c, _)| mode.as_ref().is_some_and(|m| *m != c.mode) || c.error.is_some());
                if reopen {
                    self.cameras.remove(device.as_str());
                }
                if !self.cameras.contains_key(device.as_str()) && self.camera_errors.get(device.as_str()).is_none_or(|(_, t)| t.elapsed().as_secs() >= 3) {
                    match crate::camera::Camera::open(device, mode.as_ref()) {
                        Ok(c) => {
                            self.camera_errors.remove(device.as_str());
                            self.cameras.insert(device.clone(), (c, Instant::now()));
                        }
                        Err(e) => {
                            self.camera_errors.insert(device.clone(), (e, Instant::now()));
                        }
                    }
                }
                let g = self.insts.get_mut(&id).unwrap();
                match self.cameras.get_mut(device.as_str()) {
                    Some((c, used)) => {
                        *used = Instant::now();
                        c.poll();
                        let up = &mut g.upload;
                        if c.take_frame(&mut g.cam_seen, |f| up.upload(gl, f.w, f.h, f.stride, &f.data)).is_some() {
                            g.has_frame = true;
                        }
                        self.camera_status.insert(id, match &c.error {
                            Some(e) => Err(e.clone()),
                            None => Ok(c.status()),
                        });
                    }
                    None => {
                        let e = self.camera_errors.get(device.as_str()).map(|e| e.0.clone()).unwrap_or_default();
                        self.camera_status.insert(id, Err(e));
                    }
                }
                if g.upload.w > 0 {
                    let (tex, uw, uh) = (g.upload.tex, g.upload.w, g.upload.h);
                    let src = std::mem::replace(&mut g.src, ph(&self.black));
                    self.b.blit_full(gl, tex, uw, uh, &src, true, Alpha::Drop, *crop, *fill);
                    self.insts.get_mut(&id).unwrap().src = src;
                }
            }
            SourceKind::Capture { token, fill, crop } => {
                if g.capture.is_none() {
                    g.capture = Some(self.pending_captures.remove(&id).unwrap_or_else(|| crate::capture::Capture::start(token)));
                }
                if let Some(c) = g.capture.as_mut() {
                    let up = &mut g.upload;
                    if c.take_frame(|f| up.upload(gl, f.w, f.h, f.stride, &f.data)).is_some() {
                        g.has_frame = true;
                    }
                    // the portal may hand out a new token at every start: the session keeps the latest
                    let t = c.token();
                    if !t.is_empty() && t != *token {
                        *token = t;
                    }
                    self.capture_status.insert(id, (c.state(), c.status()));
                    if g.upload.w > 0 {
                        let (tex, uw, uh) = (g.upload.tex, g.upload.w, g.upload.h);
                        let src = std::mem::replace(&mut g.src, ph(&self.black));
                        self.b.blit_full(gl, tex, uw, uh, &src, true, Alpha::Drop, *crop, *fill);
                        self.insts.get_mut(&id).unwrap().src = src;
                    }
                }
            }
            SourceKind::Generator { path, params } => {
                tick_params(params, fc);
                let src = std::mem::replace(&mut g.src, ph(&self.black));
                let path = path.clone();
                self.run_isf(gl, &path, params, StateKey::Gen(id), None, &src, inst.seed, fc.dt);
                let g = self.insts.get_mut(&id).unwrap();
                g.src = src;
                g.has_frame = true;
            }
        }
        self.pending_scrub.retain(|s| s.0 != id);
        self.meter.end(gl);

        let src_tex = self.insts[&id].src.tex;
        let out = self.run_effects(gl, &mut inst.effects, src_tex, Some(id), PingSel::Inst, fc);
        // thumbnail = last rendered frame (static when the instance is not active)
        let g = self.insts.get_mut(&id).unwrap();
        g.out = Some(out);
        if g.has_frame {
            let thumb = std::mem::replace(&mut g.thumb, ph(&self.black));
            self.meter.begin(gl, Key::Src(id));
            // with its alpha over black: what it adds to the output (the colors under transparent
            // pixels must not show)
            self.b.blit_mode(gl, out, w, h, &thumb, false, Alpha::OverBlack);
            // a big preview of it is shown: full size over a checkerboard (transparency visible)
            let wants_view = self.view_ids.contains(&id);
            let g = self.insts.get_mut(&id).unwrap();
            let view = if wants_view {
                match g.view.take() {
                    Some(v) if v.w == w && v.h == h => Some(v),
                    old => {
                        if let Some(v) = old {
                            v.delete(gl);
                        }
                        Some(Target::new(gl, w, h))
                    }
                }
            } else {
                if let Some(v) = g.view.take() {
                    v.delete(gl);
                }
                None
            };
            if let Some(v) = &view {
                self.b.blit_mode(gl, out, w, h, v, false, Alpha::Checker);
            }
            self.meter.end(gl);
            let g = self.insts.get_mut(&id).unwrap();
            g.thumb = thumb;
            g.view = view;
        }
        Some(out)
    }

    /// Mixer + output effects + master, then the projection mapping (when on). Returns the
    /// output texture (unmapped).
    pub fn render_output(
        &mut self,
        gl: &Gl,
        s: &mut Session,
        layer_tex: [Option<glow::Texture>; NUM_LAYERS],
        fc: &mut FrameCtx,
        map: Option<&MapFrame>,
    ) -> glow::Texture {
        // the master brightness animation moves on (like a parameter)
        {
            let a = s.master.brightness_anim();
            let jump = a.mode == crate::state::PlayMode::Jumpcut && fc.jump(a.speed.jump_beats(fc.bpm));
            a.tick(fc.dt, fc.bpm, jump, fc.rng);
            let v = a.value.clamp(0.0, 1.0);
            s.master.brightness = v;
        }
        // the layers' mix animations move on (like parameters); the mix uses their value
        for layer in s.layers.iter_mut() {
            let a = layer.mix_anim();
            let jump = a.mode == crate::state::PlayMode::Jumpcut && fc.jump(a.speed.jump_beats(fc.bpm));
            a.tick(fc.dt, fc.bpm, jump, fc.rng);
            let v = a.value.clamp(0.0, 1.0);
            layer.mix.amount = v;
        }
        // mixer: bottom layer (3) first, top layer (1) last
        self.meter.begin(gl, Key::Mixer);
        self.comp[0].clear(gl);
        let mut cur = 0usize;
        for li in (0..NUM_LAYERS).rev() {
            let layer = &s.layers[li];
            if !layer.active {
                continue;
            }
            if let Some(tex) = layer_tex[li] {
                let (a, b) = if cur == 0 { (0, 1) } else { (1, 0) };
                let bottom = self.comp[a].tex;
                let dst = std::mem::replace(&mut self.comp[b], ph(&self.black));
                self.b.mix(gl, bottom, tex, &layer.mix, &dst);
                self.comp[b] = dst;
                cur = b;
            }
        }
        // copy mix result into fx_raw-independent buffer: use frozen as staging only if not frozen
        let mix_tex = self.comp[cur].tex;
        // output effects use comp ping-pong; first move the mix result to a stable texture
        let stage = std::mem::replace(&mut self.ndi_flip, ph(&self.black));
        let (w, h) = (self.w, self.h);
        self.b.blit(gl, mix_tex, w, h, &stage, false);
        let stage_tex = stage.tex;
        self.meter.end(gl);
        let result = self.run_effects(gl, &mut s.output_effects, stage_tex, None, PingSel::Comp, fc);
        self.meter.begin(gl, Key::Master);
        if !s.master.freeze {
            self.b.blit(gl, result, w, h, &self.frozen, false);
        }
        self.ndi_flip = stage;
        let brightness = if s.master.blackout { 0.0 } else { s.master.brightness };
        let frozen = self.frozen.tex;
        let out = std::mem::replace(&mut self.out, ph(&self.black));
        self.b.master(gl, frozen, brightness, &out);
        self.out = out;
        // projection mapping: after master; the test grid replaces the composition
        self.mapping_on = map.is_some_and(|m| m.screen);
        if let Some(m) = map {
            let src = if m.test_grid {
                self.b.grid(gl, w, h, &self.grid);
                self.grid.tex
            } else {
                self.out.tex
            };
            let dst = std::mem::replace(&mut self.mapped, ph(&self.black));
            // with the test grid: corner names, corner arrows and slice numbers in every slice
            self.b.mapping(gl, src, m.mapping, w, h, &dst, m.test_grid);
            self.mapped = dst;
        }
        let ndi_src = if map.is_some_and(|m| m.screen && m.ndi) { self.mapped.tex } else { self.out.tex };
        let rec_src = if map.is_some_and(|m| m.screen && m.rec) { self.mapped.tex } else { self.out.tex };

        if self.ndi.is_some() {
            self.ndi_readback(gl, ndi_src);
        }
        self.meter.end(gl);
        if self.rec.is_some() {
            self.meter.begin(gl, Key::Record);
            self.rec_readback(gl, rec_src);
            self.meter.end(gl);
        }
        self.meter.end_frame(gl);
        reset_state(gl);
        self.out.tex
    }

    /// Async readback through two PBOs: read this frame, send the previous one.
    fn ndi_readback(&mut self, gl: &Gl, out_tex: glow::Texture) {
        let (w, h) = (self.w, self.h);
        let size = (w * h * 4) as usize;
        let flip = std::mem::replace(&mut self.ndi_flip, ph(&self.black));
        self.b.blit(gl, out_tex, w, h, &flip, true); // NDI wants top-down rows
        unsafe {
            let i = self.pbo_idx;
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, Some(flip.fbo));
            gl.bind_buffer(glow::PIXEL_PACK_BUFFER, Some(self.pbos[i]));
            gl.buffer_data_size(glow::PIXEL_PACK_BUFFER, size as i32, glow::STREAM_READ);
            gl.read_pixels(0, 0, w, h, glow::RGBA, glow::UNSIGNED_BYTE, glow::PixelPackData::BufferOffset(0));
            self.pbo_pending[i] = true;
            let j = i ^ 1;
            if self.pbo_pending[j] {
                gl.bind_buffer(glow::PIXEL_PACK_BUFFER, Some(self.pbos[j]));
                // SAFETY: GL maps `size` bytes of the buffer or returns null (also when the buffer is
                // smaller, e.g. right after a resize); the copy reads `size` bytes into a buffer of `size`
                // and ends before unmap_buffer.
                let ptr = gl.map_buffer_range(glow::PIXEL_PACK_BUFFER, 0, size as i32, glow::MAP_READ_BIT);
                if !ptr.is_null() {
                    if let Some(ndi) = &self.ndi {
                        let mut buf = ndi.buffer(size);
                        std::ptr::copy_nonoverlapping(ptr, buf.as_mut_ptr(), size);
                        ndi.send(FrameMsg { w, h, data: buf });
                    }
                    gl.unmap_buffer(glow::PIXEL_PACK_BUFFER);
                }
                self.pbo_pending[j] = false;
            }
            gl.bind_buffer(glow::PIXEL_PACK_BUFFER, None);
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, None);
            self.pbo_idx = j;
        }
        self.ndi_flip = flip;
    }

    /// Start baking `inst` (a copy with its own ids, see Session::bake_copy) into a clip of `secs` seconds
    /// at `fps`: frame by frame at a fixed step; H.264 over black (it has no alpha), HAP as HAP Alpha
    /// (with the instance's transparency).
    #[allow(clippy::too_many_arguments)]
    pub fn start_bake(&mut self, gl: &Gl, inst: Instance, from: u64, path: &Path, fps: u32, secs: f32, bpm: f32, beat: f64, hap: bool) -> Result<(), String> {
        if self.bake.is_some() {
            return Err("already baking".into());
        }
        let kind = hap.then_some(crate::hapwrite::Kind::HapAlpha);
        let (w, h) = if hap { (self.w, self.h) } else { (self.w & !1, self.h & !1) };
        let rec = Recorder::start_baked(path, w, h, fps, kind)?;
        // clips, NDI and cameras play at their own pace: one frame per real frame interval
        let realtime = !matches!(inst.source, SourceKind::Generator { .. });
        self.bake = Some(Bake {
            inst,
            from,
            path: path.to_path_buf(),
            nv12: conv_target(gl, w, h, kind),
            rec,
            over: Target::new(gl, self.w, self.h),
            done: 0,
            total: ((secs * fps as f32).round() as u64).max(1),
            fps,
            bpm,
            beat,
            realtime,
            next: Instant::now(),
            started: Instant::now(),
            waited: 0,
            pbos: unsafe { [gl.create_buffer()?, gl.create_buffer()?] },
            pending: [None; 2],
            pbo_idx: 0,
        });
        Ok(())
    }

    /// Bake some frames: as many as fit into `budget_ms` of this frame (generators), or the one that
    /// is due (clips, NDI, cameras); only while the encoder keeps up. Returns the finished bake (its
    /// file is completed by the returned thread) or an error.
    pub fn bake_step(&mut self, gl: &Gl, rng: &mut Rng, budget_ms: f32) -> Option<Result<BakeDone, String>> {
        let mut b = self.bake.take()?;
        b.rec.poll();
        if let Some(e) = b.rec.error.clone() {
            self.end_bake(gl, b);
            return Some(Err(e));
        }
        let dt = 1.0 / b.fps as f32;
        // what one frame costs on the GPU (the resource meter of the copy: source + effects); before
        // the first measurement a guess
        let gpu = self.meter.ms(Key::Src(b.inst.id)).map(|src| src + b.inst.effects.iter().filter_map(|e| self.meter.ms(Key::Fx(e.uid))).sum::<f32>());
        let cost = gpu.map(|g| g + 1.0).unwrap_or(4.0); // + the over-black and NV12 passes
        // the live output first: frames only while their cost fits into what is left of this frame;
        // when not even one fits, one every 4th output frame, so the bake moves on
        b.waited += 1;
        let n = if b.realtime {
            1
        } else if cost <= budget_ms {
            ((budget_ms / cost) as u64).clamp(1, 8)
        } else if b.waited >= 4 {
            1
        } else {
            0
        };
        for _ in 0..n {
            if b.done >= b.total || b.rec.queue() >= Recorder::QUEUE_MAX {
                break;
            }
            if b.realtime {
                if Instant::now() < b.next {
                    break;
                }
                b.next += std::time::Duration::from_secs_f32(dt);
            }
            let beat_now = b.beat + dt as f64 * b.bpm as f64 / 60.0;
            let mut fc = FrameCtx { dt, bpm: b.bpm, beat_prev: b.beat, beat_now, rng };
            b.beat = beat_now;
            let out = self.render_instance(gl, &mut b.inst, &mut fc);
            let src = out.unwrap_or(self.black.tex);
            let (w, h) = (b.rec.w, b.rec.h);
            if b.rec.hap.is_some() {
                // HAP Alpha: the instance as it is, transparency included
                self.b.dxt(gl, src, w, h, true, &b.nv12);
            } else {
                self.b.blit_mode(gl, src, self.w, self.h, &b.over, false, Alpha::OverBlack);
                self.b.nv12(gl, b.over.tex, w, h, &b.nv12);
            }
            // async readback (two buffers): this frame is read into one, the one before is pushed from
            // the other; the CPU does not wait for the GPU
            let i = b.pbo_idx;
            read_into(gl, &b.nv12, b.pbos[i], b.rec.hap);
            b.pending[i] = Some(b.done);
            b.done += 1;
            b.waited = 0;
            b.pbo_idx ^= 1;
            bake_push(gl, &mut b, i ^ 1);
        }
        reset_state(gl);
        if b.done >= b.total {
            // the last frames still in the buffers
            let k = b.pbo_idx;
            bake_push(gl, &mut b, k);
            bake_push(gl, &mut b, k ^ 1);
            let done = BakeDone { path: b.path.clone(), from: b.from, frames: b.done, secs: b.started.elapsed().as_secs_f32(), finish: None };
            let finish = self.end_bake(gl, b);
            return Some(Ok(BakeDone { finish, ..done }));
        }
        self.bake = Some(b);
        None
    }

    /// Stop baking now (the file is finished as far as it got; the caller deletes it when cancelled).
    pub fn cancel_bake(&mut self, gl: &Gl) -> Option<(PathBuf, std::thread::JoinHandle<()>)> {
        let b = self.bake.take()?;
        let path = b.path.clone();
        self.end_bake(gl, b).map(|h| (path, h))
    }

    fn end_bake(&mut self, gl: &Gl, b: Bake) -> Option<std::thread::JoinHandle<()>> {
        b.nv12.delete(gl);
        unsafe {
            gl.delete_buffer(b.pbos[0]);
            gl.delete_buffer(b.pbos[1]);
        }
        b.over.delete(gl);
        if let Some(mut g) = self.insts.remove(&b.inst.id) {
            g.delete(gl);
        }
        for fx in &b.inst.effects {
            if let Some(mut st) = self.fx_states.remove(&fx.uid) {
                st.delete(gl);
            }
        }
        Some(b.rec.stop())
    }

    /// Start recording the output to `path` (H.264 mp4, or HAP .mov).
    pub fn start_recording(&mut self, gl: &Gl, path: &Path, fps: u32, hap: bool) -> Result<(), String> {
        self.stop_recording(gl);
        let kind = hap.then_some(crate::hapwrite::Kind::Hap);
        // NV12 needs even sizes; HAP takes any (blocks are rounded up)
        let (w, h) = if hap { (self.w, self.h) } else { (self.w & !1, self.h & !1) };
        let rec = Recorder::start(path, w, h, fps, kind)?;
        self.rec_nv12 = Some(conv_target(gl, w, h, kind));
        self.rec_pending = [false; 2];
        self.rec = Some(rec);
        Ok(())
    }

    /// Stop recording (the file is finished in the background; the handle ends when it is done).
    pub fn stop_recording(&mut self, gl: &Gl) -> Option<std::thread::JoinHandle<()>> {
        let h = self.rec.take().map(|r| r.stop());
        if let Some(t) = self.rec_nv12.take() {
            t.delete(gl);
        }
        self.rec_pending = [false; 2];
        h
    }

    /// NV12 conversion (or HAP's DXT blocks) on the GPU, async readback through two PBOs: read this
    /// frame, push the previous one to the encoder (the CPU never waits for the GPU).
    fn rec_readback(&mut self, gl: &Gl, src: glow::Texture) {
        let (Some(rec), Some(nv)) = (self.rec.as_mut(), self.rec_nv12.as_ref()) else { return };
        rec.poll();
        let (w, h) = (rec.w, rec.h);
        let size = read_size(nv, rec.hap);
        match rec.hap {
            Some(_) => self.b.dxt(gl, src, w, h, false, nv),
            None => self.b.nv12(gl, src, w, h, nv),
        }
        unsafe {
            let i = self.rec_idx;
            read_into(gl, nv, self.rec_pbos[i], rec.hap);
            self.rec_pending[i] = true;
            let j = i ^ 1;
            if self.rec_pending[j] {
                gl.bind_buffer(glow::PIXEL_PACK_BUFFER, Some(self.rec_pbos[j]));
                // SAFETY: as in ndi_readback: `size` bytes mapped or null; the slice is used only until
                // unmap_buffer (rec.push copies it).
                let ptr = gl.map_buffer_range(glow::PIXEL_PACK_BUFFER, 0, size as i32, glow::MAP_READ_BIT);
                if !ptr.is_null() {
                    rec.push(std::slice::from_raw_parts(ptr, size));
                    gl.unmap_buffer(glow::PIXEL_PACK_BUFFER);
                }
                self.rec_pending[j] = false;
            }
            gl.bind_buffer(glow::PIXEL_PACK_BUFFER, None);
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, None);
            self.rec_idx = j;
        }
    }

    pub fn set_ndi(&mut self, enabled: bool, name: &str, lib_dir: &str, fps: i32) {
        if self.ndi_lib_dir != lib_dir {
            self.ndi_lib_dir = lib_dir.to_string();
        }
        let want = enabled.then(|| format!("{name}\u{0}{lib_dir}\u{0}{fps}"));
        if want == self.ndi_key {
            return;
        }
        self.ndi = None;
        self.ndi_error = None;
        self.pbo_pending = [false; 2];
        self.ndi_key = want.clone();
        if want.is_some() {
            // tried once per name / folder (not every frame)
            match NdiSender::new(name, fps, lib_dir) {
                Ok(s) => {
                    eprintln!("ndi: sending as \"{name}\" ({})", s.lib_path);
                    self.ndi = Some(s);
                }
                Err(e) => {
                    eprintln!("ndi: {e}");
                    self.ndi_error = Some(e);
                }
            }
        }
    }

    /// Once per frame: close the cameras nothing rendered for a second (not live, not selected, no
    /// preview).
    pub fn close_unused_cameras(&mut self) {
        self.cameras.retain(|_, (_, used)| used.elapsed().as_millis() < 1000);
    }

    /// A capture picked in the finder: used by instance `id` (instead of starting its own).
    pub fn adopt_capture(&mut self, id: u64, c: crate::capture::Capture) {
        self.pending_captures.insert(id, c);
    }

    /// Pick the window of a capture instance again (the desktop's picker opens).
    pub fn repick_capture(&mut self, id: u64) {
        if let Some(g) = self.insts.get_mut(&id) {
            g.capture = Some(crate::capture::Capture::start(""));
            g.has_frame = false;
        }
    }

    /// Free GPU state of deleted instances; stop players of long inactive instances.
    pub fn gc(&mut self, gl: &Gl, s: &Session) {
        let alive: std::collections::HashSet<u64> = s.slots.iter().flatten().chain(self.bake.as_ref().map(|b| &b.inst)).map(|i| i.id).collect();
        let dead: Vec<u64> = self.insts.keys().filter(|k| !alive.contains(k) && **k != PREVIEW_ID && **k != EDITOR_ID).copied().collect();
        for id in dead {
            if let Some(mut g) = self.insts.remove(&id) {
                g.delete(gl);
            }
            self.clip_status.remove(&id);
            self.ndi_status.remove(&id);
            self.capture_status.remove(&id);
            self.pending_captures.remove(&id);
            self.camera_status.remove(&id);
        }
        for g in self.insts.values_mut() {
            if g.last_active.elapsed().as_secs() > 10 {
                g.player = None;
                g.ndi_recv = None;
            }
        }
        let fx_alive: std::collections::HashSet<u64> = s
            .slots
            .iter()
            .flatten()
            .chain(self.bake.as_ref().map(|b| &b.inst))
            .flat_map(|i| i.effects.iter().map(|e| e.uid))
            .chain(s.output_effects.iter().map(|e| e.uid))
            .collect();
        let dead_fx: Vec<u64> = self.fx_states.keys().filter(|k| !fx_alive.contains(k)).copied().collect();
        for uid in dead_fx {
            if let Some(mut st) = self.fx_states.remove(&uid) {
                st.delete(gl);
            }
        }
    }

    /// Synchronous readback of the output (self-test only), rows bottom-up.
    pub fn read_output(&self, gl: &Gl) -> Vec<u8> {
        let mut buf = vec![0u8; (self.w * self.h * 4) as usize];
        unsafe {
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, Some(self.out.fbo));
            gl.read_pixels(0, 0, self.w, self.h, glow::RGBA, glow::UNSIGNED_BYTE, glow::PixelPackData::Slice(Some(&mut buf)));
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, None);
        }
        buf
    }

    /// One pixel of the mapped output (x, y from the top left; self-test).
    pub fn mapped_pixel(&self, gl: &Gl, x: i32, y: i32) -> [u8; 4] {
        let mut px = [0u8; 4];
        unsafe {
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, Some(self.mapped.fbo));
            gl.read_pixels(x, self.h - 1 - y, 1, 1, glow::RGBA, glow::UNSIGNED_BYTE, glow::PixelPackData::Slice(Some(&mut px)));
            gl.bind_framebuffer(glow::READ_FRAMEBUFFER, None);
        }
        px
    }

    /// Drop the finder preview's GPU state.
    pub fn drop_instance(&mut self, gl: &Gl, id: u64) {
        if let Some(mut g) = self.insts.remove(&id) {
            g.delete(gl);
        }
    }
}

fn pass_bytes(s: &PassState) -> u64 {
    s.targets.values().flat_map(|p| p.iter()).map(|t| t.w as u64 * t.h as u64 * 4).sum()
}

/// Placeholder while a target is moved out (never drawn to, never deleted).
fn ph(t: &Target) -> Target {
    Target { tex: t.tex, fbo: t.fbo, w: 0, h: 0 }
}

/// Id of the transient finder preview instance.
pub const PREVIEW_ID: u64 = u64::MAX;
/// The projection mapping for one frame.
pub struct MapFrame<'a> {
    pub mapping: &'a crate::mapping::Mapping,
    pub test_grid: bool,
    /// on the screen output (false: only computed for the mapping tab's view)
    pub screen: bool,
    /// also on NDI / on the recording
    pub ndi: bool,
    pub rec: bool,
}

/// What the screen shows: the mapped output when the mapping is on.
impl Renderer {
    pub fn grid_tex(&self) -> glow::Texture {
        self.grid.tex
    }

    pub fn screen_tex(&self) -> glow::Texture {
        if self.mapping_on { self.mapped.tex } else { self.out.tex }
    }
}

/// Id of the shader editor's preview instance.
pub const EDITOR_ID: u64 = u64::MAX - 1;

#[derive(Clone, Copy)]
enum StateKey {
    Gen(u64),
    Fx(u64),
}

#[derive(Clone, Copy)]
enum PingSel {
    Inst,
    Comp,
}

pub fn tick_params(params: &mut [Param], fc: &mut FrameCtx) {
    for p in params {
        if let ParamValue::Anim(chs) = &mut p.value {
            for a in chs {
                let jump = a.mode == crate::state::PlayMode::Jumpcut && fc.jump(a.speed.jump_beats(fc.bpm));
                a.tick(fc.dt, fc.bpm, jump, fc.rng);
            }
        }
    }
}

fn date_uniform() -> [f32; 4] {
    let secs = SystemTime::now().duration_since(SystemTime::UNIX_EPOCH).map(|d| d.as_secs_f64()).unwrap_or(0.0);
    let days = (secs / 86400.0).floor();
    let sod = secs - days * 86400.0;
    // approximate year/month/day (good enough for shaders that animate on DATE)
    let year = 1970.0 + (days / 365.2425).floor();
    [year as f32, 1.0, 1.0, sod as f32]
}

/// A prepare instance being baked into a clip (Renderer::start_bake).
pub struct Bake {
    /// a copy of the instance with its own ids: its own clock and buffers, the original plays on
    pub inst: Instance,
    /// the id of the original (the ui shows the progress there)
    pub from: u64,
    pub path: PathBuf,
    rec: Recorder,
    /// the conversion target (NV12, or the DXT blocks of HAP Alpha)
    nv12: Target,
    /// the instance over black (H.264 has no alpha)
    over: Target,
    pub done: u64,
    pub total: u64,
    fps: u32,
    bpm: f32,
    beat: f64,
    /// clips, NDI, cameras: one frame per real frame interval (they deliver at their own pace)
    pub realtime: bool,
    next: Instant,
    started: Instant,
    /// output frames since the last bake frame
    waited: u32,
    /// async readback: two pixel buffers, the frame number waiting in each
    pbos: [glow::Buffer; 2],
    pending: [Option<u64>; 2],
    pbo_idx: usize,
}

/// The conversion target of a recording: NV12 (R8, w x h*3/2) for H.264, one DXT block per pixel for HAP.
fn conv_target(gl: &Gl, w: i32, h: i32, hap: Option<crate::hapwrite::Kind>) -> Target {
    match hap {
        None => Target::new_r8(gl, w, h * 3 / 2),
        Some(k) => Target::new_blocks(gl, (w + 3) / 4, (h + 3) / 4, k == crate::hapwrite::Kind::HapAlpha),
    }
}

/// The bytes of one frame read back from a conversion target.
fn read_size(t: &Target, hap: Option<crate::hapwrite::Kind>) -> usize {
    (t.w * t.h) as usize * hap.map_or(1, |k| k.block_bytes())
}

/// Start reading a conversion target into a pixel buffer (returns at once; the rows come out in
/// the order the shader wrote them: NV12 and the DXT blocks top row first).
fn read_into(gl: &Gl, t: &Target, pbo: glow::Buffer, hap: Option<crate::hapwrite::Kind>) {
    let (format, ty) = match hap {
        None => (glow::RED, glow::UNSIGNED_BYTE),
        Some(crate::hapwrite::Kind::Hap) => (glow::RG_INTEGER, glow::UNSIGNED_INT),
        Some(crate::hapwrite::Kind::HapAlpha) => (glow::RGBA_INTEGER, glow::UNSIGNED_INT),
    };
    unsafe {
        gl.bind_framebuffer(glow::READ_FRAMEBUFFER, Some(t.fbo));
        gl.pixel_store_i32(glow::PACK_ALIGNMENT, 1);
        gl.bind_buffer(glow::PIXEL_PACK_BUFFER, Some(pbo));
        gl.buffer_data_size(glow::PIXEL_PACK_BUFFER, read_size(t, hap) as i32, glow::STREAM_READ);
        gl.read_pixels(0, 0, t.w, t.h, format, ty, glow::PixelPackData::BufferOffset(0));
        gl.pixel_store_i32(glow::PACK_ALIGNMENT, 4);
        gl.bind_buffer(glow::PIXEL_PACK_BUFFER, None);
        gl.bind_framebuffer(glow::READ_FRAMEBUFFER, None);
    }
}

/// Push the frame waiting in buffer `i` (if any) to the encoder.
fn bake_push(gl: &Gl, b: &mut Bake, i: usize) {
    let Some(index) = b.pending[i].take() else { return };
    let size = read_size(&b.nv12, b.rec.hap);
    unsafe {
        gl.bind_buffer(glow::PIXEL_PACK_BUFFER, Some(b.pbos[i]));
        // SAFETY: as in rec_readback: `size` bytes mapped or null; the slice is used only until
        // unmap_buffer (push_at copies it).
        let ptr = gl.map_buffer_range(glow::PIXEL_PACK_BUFFER, 0, size as i32, glow::MAP_READ_BIT);
        if !ptr.is_null() {
            b.rec.push_at(index, std::slice::from_raw_parts(ptr, size));
            gl.unmap_buffer(glow::PIXEL_PACK_BUFFER);
        }
        gl.bind_buffer(glow::PIXEL_PACK_BUFFER, None);
    }
}

/// A finished bake: the file (completed by `finish`), where it came from.
pub struct BakeDone {
    pub path: PathBuf,
    pub from: u64,
    pub frames: u64,
    pub secs: f32,
    pub finish: Option<std::thread::JoinHandle<()>>,
}
