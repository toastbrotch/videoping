//! Clip playback with GStreamer (playbin -> appsink RGBA). HAP clips (.mov) skip the decoder: the
//! appsink also takes their frames as they are, hap.rs unpacks them and the GPU decodes the blocks.
//!
//! The transport (forward/backward/jumpcut/pause, loop/once/bounce, free/bpm speed,
//! limiters) is driven from the main thread with rate seeks.

use crate::state::{ClipTransport, LoopMode, PlayMode, Rng};
use gstreamer as gst;
use gstreamer::prelude::*;
use gstreamer_app as gst_app;
use gstreamer_video as gst_video;
use std::path::Path;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::time::Instant;

pub fn init() -> Result<(), String> {
    gst::init().map_err(|e| e.to_string())
}

pub struct Frame {
    pub w: i32,
    pub h: i32,
    pub stride: i32,
    /// RGBA rows (empty for a HAP frame)
    pub data: Vec<u8>,
    /// a HAP frame: its textures, still compressed (empty for RGBA)
    pub hap: Vec<crate::hap::Texture>,
}

/// The HAP variants the appsink takes as they are (the codec tags in the .mov): HAP, HAP Alpha, HAP Q,
/// HAP Q Alpha, alpha only (a grey matte); HAP R is not played but gets a clear error instead of
/// playbin's "missing decoder".
const HAP_CAPS: &[&str] = &["Hap1", "Hap5", "HapY", "HapM", "Hap7", "HapA", "DXD3", "DXDI"];

#[derive(Default)]
struct Shared {
    frame: Mutex<Option<Frame>>,
    seq: AtomicU64,
    /// frame rate of the clip in millihertz (from the caps)
    fps_milli: AtomicU64,
    /// a HAP clip: its format (the resource meter's "decoder")
    hap: Mutex<Option<&'static str>>,
    /// a frame that could not be unpacked (HAP), for the slot's error
    error: Mutex<Option<String>>,
}

pub struct Player {
    pipeline: gst::Element,
    shared: Arc<Shared>,
    pub last_seq: u64,
    pub duration: Option<f64>,
    pub position: f64,
    applied_rate: f64,
    playing: bool,
    last_seek: Instant,
    bounce_dir: f64,
    held: bool,
    last_mode: Option<PlayMode>,
    last_loop: Option<LoopMode>,
    pub error: Option<String>,
    eos: bool,
    /// decoder element (resource meter), found after preroll
    decoder: Option<(String, bool)>,
    /// (time, seq) at the start of the current delivered-fps window
    rate_window: (Instant, u64),
    delivered: f64,
}

impl Player {
    pub fn new(path: &Path) -> Result<Player, String> {
        let abs = std::fs::canonicalize(path).map_err(|e| format!("{}: {e}", path.display()))?;
        let uri = gst::glib::filename_to_uri(&abs, None).map_err(|e| e.to_string())?;
        let mut caps = gst_video::VideoCapsBuilder::new().format(gst_video::VideoFormat::Rgba).build();
        {
            // playbin stops autoplugging where the sink takes the caps: HAP goes from qtdemux straight here
            let c = caps.make_mut();
            for tag in HAP_CAPS {
                c.append_structure(gst::Structure::new_empty(format!("video/x-gst-fourcc-{tag}")));
            }
        }
        let sink = gst_app::AppSink::builder().caps(&caps).max_buffers(1).drop(true).sync(true).build();
        let shared = Arc::new(Shared::default());
        let sh = shared.clone();
        let sh2 = shared.clone();
        sink.set_callbacks(
            gst_app::AppSinkCallbacks::builder()
                .new_sample(move |s| {
                    let sample = s.pull_sample().map_err(|_| gst::FlowError::Eos)?;
                    store_sample(&sh, &sample);
                    Ok(gst::FlowSuccess::Ok)
                })
                // preroll = first frame while paused (thumbnail, pause mode, scrubbing)
                .new_preroll(move |s| {
                    if let Ok(sample) = s.pull_preroll() {
                        store_sample(&sh2, &sample);
                    }
                    Ok(gst::FlowSuccess::Ok)
                })
                .build(),
        );
        // no sound and no subtitles (videoping plays no sound): an audio track went to a fakesink that does
        // not wait for the clock, ran to its end at once and took the position (and EOS) with it, so every
        // clip with sound had a broken transport; without the flag it is not even decoded
        let pipeline = gst::ElementFactory::make("playbin")
            .property("uri", uri.as_str())
            .property("video-sink", &sink)
            .property_from_str("flags", "video+deinterlace+soft-colorbalance")
            .build()
            .map_err(|e| format!("playbin: {e}"))?;
        pipeline.set_state(gst::State::Paused).map_err(|e| format!("{e:?}"))?;
        Ok(Player {
            pipeline,
            shared,
            last_seq: 0,
            duration: None,
            position: 0.0,
            applied_rate: 0.0,
            playing: false,
            last_seek: Instant::now(),
            bounce_dir: 1.0,
            held: false,
            last_mode: None,
            last_loop: None,
            error: None,
            eos: false,
            decoder: None,
            rate_window: (Instant::now(), 0),
            delivered: 0.0,
        })
    }

    /// New frame since the last call?
    pub fn take_frame<R>(&mut self, f: impl FnOnce(&Frame) -> R) -> Option<R> {
        let seq = self.shared.seq.load(Ordering::Acquire);
        if seq == self.last_seq {
            return None;
        }
        self.last_seq = seq;
        let guard = self.shared.frame.lock().ok()?;
        guard.as_ref().map(f)
    }

    /// Decoding info for the resource meter.
    pub fn decode_info(&self) -> crate::meter::DecodeInfo {
        let (decoder, hardware) = self.decoder.clone().unwrap_or_default();
        let (w, h) = self.shared.frame.lock().ok().and_then(|g| g.as_ref().map(|f| (f.w, f.h))).unwrap_or((0, 0));
        crate::meter::DecodeInfo {
            decoder,
            hardware,
            w,
            h,
            fps: self.shared.fps_milli.load(Ordering::Relaxed) as f64 / 1000.0,
            rate: if self.playing { self.applied_rate } else { 0.0 },
            delivered: self.delivered,
        }
    }

    /// The video decoder playbin picked (name, is hardware).
    fn find_decoder(&self) -> Option<(String, bool)> {
        let bin = self.pipeline.downcast_ref::<gst::Bin>()?;
        for e in bin.iterate_recurse().into_iter().flatten() {
            let Some(f) = e.factory() else { continue };
            let klass = f.metadata(gst::ELEMENT_METADATA_KLASS).unwrap_or_default();
            if klass.contains("Decoder") && klass.contains("Video") {
                let name = f.name().to_string();
                let hw = ["va", "nv", "v4l2", "msdk", "qsv"].iter().any(|p| name.starts_with(p));
                return Some((name, hw));
            }
        }
        None
    }

    fn poll_bus(&mut self) {
        let Some(bus) = self.pipeline.bus() else { return };
        while let Some(msg) = bus.pop() {
            match msg.view() {
                gst::MessageView::Eos(_) => self.eos = true,
                gst::MessageView::Error(e) => {
                    self.error = Some(format!("{}", e.error()));
                }
                _ => {}
            }
        }
        if let Some(e) = self.shared.error.lock().ok().and_then(|mut g| g.take()) {
            self.error = Some(e);
        }
    }

    fn seek(&mut self, pos: f64, rate: f64) {
        let pos = pos.max(0.0);
        let p = gst::ClockTime::from_nseconds((pos * 1e9) as u64);
        let flags = gst::SeekFlags::FLUSH | gst::SeekFlags::ACCURATE;
        let res = if rate >= 0.0 {
            self.pipeline.seek(rate.max(0.01), flags, gst::SeekType::Set, p, gst::SeekType::None, gst::ClockTime::NONE)
        } else {
            self.pipeline.seek(rate.min(-0.01), flags, gst::SeekType::Set, gst::ClockTime::ZERO, gst::SeekType::Set, p)
        };
        if res.is_ok() {
            self.applied_rate = rate;
            self.position = pos;
        }
        self.eos = false;
        self.last_seek = Instant::now();
    }

    fn set_playing(&mut self, on: bool) {
        if on != self.playing {
            let _ = self.pipeline.set_state(if on { gst::State::Playing } else { gst::State::Paused });
            self.playing = on;
        }
    }

    /// Jump to a normalized position (timeline click).
    pub fn scrub(&mut self, norm: f32) {
        if let Some(d) = self.duration {
            let r = if self.applied_rate == 0.0 { 1.0 } else { self.applied_rate };
            self.held = false;
            self.seek(norm as f64 * d, r);
        }
    }

    pub fn update(&mut self, t: &ClipTransport, bpm: f32, jump: bool, rng: &mut Rng) {
        self.poll_bus();
        if self.duration.is_none() {
            if let Some(d) = self.pipeline.query_duration::<gst::ClockTime>() {
                self.duration = Some(d.nseconds() as f64 / 1e9);
            } else {
                return; // still prerolling
            }
        }
        if self.decoder.is_none() {
            // HAP has no decoder element: the GPU decodes it (light, like a hardware decoder)
            let hap = self.shared.hap.lock().ok().and_then(|g| *g);
            self.decoder = match hap {
                Some(f) => Some((format!("{f} (GPU)"), true)),
                None => self.find_decoder(),
            };
        }
        // delivered frames per second (resource meter)
        let secs = self.rate_window.0.elapsed().as_secs_f64();
        if secs >= 1.0 {
            let seq = self.shared.seq.load(Ordering::Relaxed);
            self.delivered = seq.saturating_sub(self.rate_window.1) as f64 / secs;
            self.rate_window = (Instant::now(), seq);
        }
        let dur = self.duration.unwrap_or(1.0).max(0.04);
        if let Some(p) = self.pipeline.query_position::<gst::ClockTime>() {
            self.position = p.nseconds() as f64 / 1e9;
        }
        let in_s = (t.in_pt.min(t.out_pt) as f64 * dur).clamp(0.0, dur);
        // at least 40 ms between the limiters, but never past the end (a clip of one frame is shorter)
        let out_s = (t.out_pt.max(t.in_pt) as f64 * dur).clamp((in_s + 0.04).min(dur), dur);
        let len = out_s - in_s;

        let base_rate = if t.speed.bpm_mode {
            len / (t.speed.beats.max(0.0625) as f64 * 60.0 / bpm.max(1.0) as f64)
        } else {
            t.speed.free as f64
        }
        .clamp(0.01, 16.0);

        if self.last_mode != Some(t.mode) {
            self.held = false;
            self.bounce_dir = 1.0;
            self.last_mode = Some(t.mode);
        }
        // stopped at the end in "once" and then switched to loop / bounce: play again
        // (loop restarts from the start, bounce turns around at the end)
        if self.last_loop != Some(t.loop_mode) {
            if t.loop_mode != LoopMode::Once {
                self.held = false;
            }
            self.last_loop = Some(t.loop_mode);
        }

        if t.mode == PlayMode::Pause || self.held {
            self.set_playing(false);
            return;
        }

        let base_dir = if t.mode == PlayMode::Backward { -1.0 } else { 1.0 };
        let dir = if t.loop_mode == LoopMode::Bounce { base_dir * self.bounce_dir } else { base_dir };
        let mut rate = dir * base_rate;
        let eps = 0.03 * base_rate.max(1.0);

        if t.mode == PlayMode::Jumpcut && jump {
            let target = in_s + rng.next_f32() as f64 * len;
            self.seek(target, rate);
            self.set_playing(true);
            return;
        }

        // outside the limiters (limiter moved / first start) -> into the range
        if self.position < in_s - 0.05 || self.position > out_s + 0.05 {
            let start = if rate >= 0.0 { in_s } else { out_s };
            self.seek(start, rate);
            self.set_playing(true);
            return;
        }

        let at_end = rate > 0.0 && (self.position >= out_s - eps || self.eos);
        let at_start = rate < 0.0 && (self.position <= in_s + eps || self.eos);
        if at_end || at_start {
            match t.loop_mode {
                LoopMode::Loop => {
                    let start = if rate > 0.0 { in_s } else { out_s };
                    self.seek(start, rate);
                }
                LoopMode::Once => {
                    self.held = true;
                    self.set_playing(false);
                    return;
                }
                LoopMode::Bounce => {
                    self.bounce_dir = -self.bounce_dir;
                    rate = -rate;
                    let p = self.position.clamp(in_s, out_s);
                    self.seek(p, rate);
                }
            }
        } else if self.applied_rate == 0.0
            || self.applied_rate.signum() != rate.signum()
            || ((self.applied_rate - rate).abs() / rate.abs() > 0.02 && self.last_seek.elapsed().as_millis() > 120)
        {
            self.seek(self.position.clamp(in_s, out_s), rate);
        }
        self.set_playing(true);
    }
}

impl Drop for Player {
    fn drop(&mut self) {
        let _ = self.pipeline.set_state(gst::State::Null);
    }
}

fn store_sample(sh: &Shared, sample: &gst::Sample) {
    let Some(buffer) = sample.buffer() else { return };
    let Some(caps) = sample.caps() else { return };
    if let Some(s) = caps.structure(0).filter(|s| s.name().starts_with("video/x-gst-fourcc-Hap") || s.name().starts_with("video/x-gst-fourcc-DXD")) {
        store_hap(sh, s, buffer);
        return;
    }
    let Ok(info) = gst_video::VideoInfo::from_caps(caps) else { return };
    let Ok(map) = buffer.map_readable() else { return };
    let w = info.width() as i32;
    let h = info.height() as i32;
    let stride = info.stride()[0];
    let fps = info.fps();
    if fps.denom() > 0 {
        sh.fps_milli.store((fps.numer() as u64 * 1000) / fps.denom() as u64, Ordering::Relaxed);
    }
    let need = (stride * h) as usize;
    if map.len() < need {
        return;
    }
    if let Ok(mut g) = sh.frame.lock() {
        match g.as_mut() {
            Some(f) if f.data.len() == need => {
                f.data.copy_from_slice(&map[..need]);
                f.hap.clear();
                f.w = w;
                f.h = h;
                f.stride = stride;
            }
            _ => *g = Some(Frame { w, h, stride, data: map[..need].to_vec(), hap: vec![] }),
        }
    }
    sh.seq.fetch_add(1, Ordering::Release);
}

/// A HAP frame: unpacked here (on GStreamer's thread), uploaded compressed on the render thread.
fn store_hap(sh: &Shared, s: &gst::StructureRef, buffer: &gst::BufferRef) {
    let (Ok(w), Ok(h)) = (s.get::<i32>("width"), s.get::<i32>("height")) else { return };
    if let Ok(fps) = s.get::<gst::Fraction>("framerate") {
        if fps.denom() > 0 && fps.numer() > 0 {
            sh.fps_milli.store((fps.numer() as u64 * 1000) / fps.denom() as u64, Ordering::Relaxed);
        }
    }
    let Ok(map) = buffer.map_readable() else { return };
    use crate::hap::TexFormat;
    // DXV (Resolume, dxv.rs) takes the same way: compressed blocks to the GPU
    if s.name().starts_with("video/x-gst-fourcc-DXD") {
        match crate::dxv::decode(&map, w, h) {
            Ok(tex) => {
                if let Ok(mut g) = sh.hap.lock() {
                    *g = Some(crate::dxv::kind(&map).unwrap_or("DXV"));
                }
                if let Ok(mut g) = sh.frame.lock() {
                    *g = Some(Frame { w, h, stride: 0, data: vec![], hap: tex });
                }
                sh.seq.fetch_add(1, Ordering::Release);
            }
            Err(e) => {
                if let Ok(mut g) = sh.error.lock() {
                    g.get_or_insert(e);
                }
            }
        }
        return;
    }
    let tex = match crate::hap::decode(&map, w, h) {
        Ok(t) if t[0].format == TexFormat::Bc7 => Err("HAP R is not supported (HAP, HAP Alpha, HAP Q, HAP Q Alpha and alpha only are)".into()),
        r => r,
    };
    let tex = match tex {
        Ok(t) => t,
        Err(e) => {
            if let Ok(mut g) = sh.error.lock() {
                g.get_or_insert(e);
            }
            return;
        }
    };
    if let Ok(mut g) = sh.hap.lock() {
        *g = Some(if tex.len() > 1 { "HAP Q Alpha" } else { tex[0].format.name() });
    }
    if let Ok(mut g) = sh.frame.lock() {
        *g = Some(Frame { w, h, stride: 0, data: vec![], hap: tex });
    }
    sh.seq.fetch_add(1, Ordering::Release);
}
