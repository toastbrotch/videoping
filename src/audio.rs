//! Audio input: listened to, never played: the level, and the beat detector (auto bpm).
//!
//! Devices: GStreamer's device monitor lists the inputs (microphones, line-in, USB interfaces) and the
//! outputs; an output is captured through its monitor ("what the computer plays", e.g. music from
//! the same laptop). Every device is opened with pulsesrc (plugins-good; PipeWire answers it through
//! pipewire-pulse), by its node name: the same name after a restart, unlike PipeWire's serials.
//! pulsesrc -> audioconvert -> F32 interleaved -> appsink; the samples are handled in the streaming
//! thread (no queue), which is also what the performance meter measures.
//!
//! The beat detector (only while auto bpm is on): an onset curve from the spectral flux (1024-point
//! FFT every 512 samples, log magnitudes, the rise summed over the bins), its autocorrelation over the
//! last 6 s gives the tempo (60..200 bpm, weighted towards 120 so it picks the usual octave), a comb
//! over the curve at that tempo gives where the beats fall. Which beat is the 1 is not detected: the
//! user sets it (the first beat dot).

use gstreamer as gst;
use gstreamer::prelude::*;
use gstreamer_app as gst_app;
use std::collections::VecDeque;
use std::sync::atomic::{AtomicBool, AtomicU32, AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

/// One block of samples: 10 ms (pulsesrc's latency-time), the delay the analysis adds.
const BLOCK_US: i64 = 10_000;

/// A device as listed.
#[derive(Clone, Debug, PartialEq)]
pub struct Device {
    /// what pulsesrc opens: a source's node name, or "<sink>.monitor" for an output
    pub key: String,
    pub name: String,
    pub channels: u32,
    /// an output, captured through its monitor
    pub monitor: bool,
}

fn caps_channels(caps: Option<gst::Caps>) -> u32 {
    caps.and_then(|c| {
        c.iter().find_map(|s| s.get::<i32>("channels").ok().or_else(|| s.get::<gst::IntRange<i32>>("channels").ok().map(|r| r.max().min(8))))
    })
    .unwrap_or(2)
    .max(1) as u32
}

/// The pulse name of a device: PipeWire's node name, else what the pulse provider sets on its pulsesrc.
fn pulse_name(d: &gst::Device) -> Option<String> {
    if let Some(n) = d.properties().and_then(|p| p.get::<String>("node.name").ok()) {
        return Some(n);
    }
    let e = d.create_element(None).ok()?;
    if e.find_property("device").is_none() {
        return None;
    }
    e.property::<Option<String>>("device")
}

/// Lists the audio inputs and outputs (plugged / unplugged devices show up).
pub struct Monitor {
    mon: gst::DeviceMonitor,
    list: Vec<Device>,
    checked: Option<Instant>,
}

impl Monitor {
    pub fn new() -> Monitor {
        let mon = gst::DeviceMonitor::new();
        mon.add_filter(Some("Audio/Source"), None);
        mon.add_filter(Some("Audio/Sink"), None);
        let _ = mon.start();
        Monitor { mon, list: vec![], checked: None }
    }

    /// The devices, inputs first (refreshed at most every second).
    pub fn devices(&mut self) -> &[Device] {
        if self.checked.is_none_or(|t| t.elapsed() > Duration::from_secs(1)) {
            self.checked = Some(Instant::now());
            let mut list: Vec<Device> = vec![];
            for d in self.mon.devices() {
                let Some(pulse) = pulse_name(&d) else { continue };
                let sink = d.has_classes("Audio/Sink");
                let key = if sink { format!("{pulse}.monitor") } else { pulse };
                if list.iter().any(|x| x.key == key) {
                    continue; // the pulse provider lists the monitors as sources too
                }
                let name = d.display_name().to_string();
                let monitor = sink || key.ends_with(".monitor");
                let name = if sink { format!("{name} (what it plays)") } else { name };
                list.push(Device { key, name, channels: caps_channels(d.caps()), monitor });
            }
            list.sort_by(|a, b| (a.monitor, &a.name).cmp(&(b.monitor, &b.name)));
            self.list = list;
        }
        &self.list
    }
}

impl Drop for Monitor {
    fn drop(&mut self) {
        self.mon.stop();
    }
}

/// Written by the streaming thread, read by the ui.
#[derive(Default)]
struct Shared {
    /// gain as a factor (f32 bits)
    gain: AtomicU32,
    /// 0 = all channels mixed, n = channel n
    channel: AtomicU32,
    /// the highest peak since the ui last read it (f32 bits; positive floats order like their bits)
    peak: AtomicU32,
    /// RMS of the last block (f32 bits)
    rms: AtomicU32,
    blocks: AtomicU64,
    dropped: AtomicU64,
    /// CPU of the streaming thread in 1/10000 of one core, over about one second
    cpu: AtomicU32,
    format: Mutex<Option<(u32, u32, f32)>>,
    /// run the beat detector (auto bpm is on)
    detect: AtomicBool,
    beat: Mutex<Option<Beat>>,
}

/// What the beat detector hears.
#[derive(Clone, Copy, Debug)]
pub struct Beat {
    pub bpm: f32,
    /// when the last beat was heard (in the sound; the latency offset is applied by the user of it)
    pub last: Instant,
    /// how clearly the curve repeats at this tempo (0..1; ~0.1 and more = a beat)
    pub confidence: f32,
    /// a tempo it is sure of (it held for a moment, and the confidence is enough)
    pub locked: bool,
}

/// What the input does, for the ui, the meters and MCP.
#[derive(Clone, Debug, Default)]
pub struct Stats {
    /// sample rate, channels, block length in ms
    pub format: Option<(u32, u32, f32)>,
    pub rms: f32,
    pub blocks: u64,
    pub dropped: u64,
    /// % of one core
    pub cpu_percent: f32,
}

/// The open audio input.
pub struct Input {
    pipeline: gst::Pipeline,
    shared: Arc<Shared>,
    /// the device key it was opened with ("" = the system default)
    pub key: String,
    pub error: Option<String>,
}

impl Input {
    /// Open `key` ("" = the system's default input).
    pub fn open(key: &str, channel: u32, gain_db: f32) -> Result<Input, String> {
        let src = gst::ElementFactory::make("pulsesrc")
            .property("client-name", "videoping")
            .property("latency-time", BLOCK_US)
            .build()
            .map_err(|_| "pulsesrc is missing (GStreamer plugins-good)".to_string())?;
        if !key.is_empty() {
            src.set_property("device", key);
        }
        let conv = gst::ElementFactory::make("audioconvert").build().map_err(|e| e.to_string())?;
        let sink = gst_app::AppSink::builder()
            .caps(&gst::Caps::builder("audio/x-raw").field("format", "F32LE").field("layout", "interleaved").build())
            .sync(false)
            .build();
        let pipeline = gst::Pipeline::new();
        pipeline.add_many([&src, &conv, sink.upcast_ref()]).map_err(|e| e.to_string())?;
        gst::Element::link_many([&src, &conv, sink.upcast_ref()]).map_err(|e| e.to_string())?;
        let shared = Arc::new(Shared::default());
        shared.gain.store(db_to_gain(gain_db).to_bits(), Ordering::Relaxed);
        shared.channel.store(channel, Ordering::Relaxed);
        let sh = shared.clone();
        let mut cpu_mark: Option<(Instant, Duration)> = None;
        let mut det: Option<Detector> = None;
        sink.set_callbacks(
            gst_app::AppSinkCallbacks::builder()
                .new_sample(move |s| {
                    let sample = s.pull_sample().map_err(|_| gst::FlowError::Eos)?;
                    handle(&sh, &sample, &mut det);
                    // the CPU of this thread (pulsesrc, audioconvert and the analysis all run in it)
                    let now = Instant::now();
                    if let Some(cpu) = thread_cpu() {
                        match cpu_mark {
                            Some((t0, c0)) if now.duration_since(t0) >= Duration::from_secs(1) => {
                                let share = (cpu.saturating_sub(c0)).as_secs_f64() / now.duration_since(t0).as_secs_f64();
                                sh.cpu.store((share * 10_000.0) as u32, Ordering::Relaxed);
                                cpu_mark = Some((now, cpu));
                            }
                            None => cpu_mark = Some((now, cpu)),
                            _ => {}
                        }
                    }
                    Ok(gst::FlowSuccess::Ok)
                })
                .build(),
        );
        pipeline.set_state(gst::State::Playing).map_err(|_| "the audio input can't be opened".to_string())?;
        Ok(Input { pipeline, shared, key: key.to_string(), error: None })
    }

    pub fn set_gain_db(&self, db: f32) {
        self.shared.gain.store(db_to_gain(db).to_bits(), Ordering::Relaxed);
    }

    pub fn set_channel(&self, channel: u32) {
        self.shared.channel.store(channel, Ordering::Relaxed);
    }

    /// Run the beat detector (it starts from scratch each time it is switched on).
    pub fn set_detect(&self, on: bool) {
        if self.shared.detect.swap(on, Ordering::Relaxed) != on && !on {
            if let Ok(mut g) = self.shared.beat.lock() {
                *g = None;
            }
        }
    }

    /// The beat detector's latest estimate (None while it is off or has not heard enough).
    pub fn beat(&self) -> Option<Beat> {
        self.shared.beat.lock().ok().and_then(|g| *g)
    }

    /// Once per frame: errors from GStreamer (unplugged, refused).
    pub fn poll(&mut self) {
        if let Some(bus) = self.pipeline.bus() {
            while let Some(msg) = bus.pop() {
                if let gst::MessageView::Error(e) = msg.view() {
                    self.error = Some(format!("{}", e.error()));
                }
            }
        }
    }

    /// The highest peak since the last call (after the gain; 1.0 = full scale).
    pub fn take_peak(&self) -> f32 {
        f32::from_bits(self.shared.peak.swap(0, Ordering::Relaxed))
    }

    pub fn stats(&self) -> Stats {
        let sh = &self.shared;
        Stats {
            format: sh.format.lock().ok().and_then(|g| *g),
            rms: f32::from_bits(sh.rms.load(Ordering::Relaxed)),
            blocks: sh.blocks.load(Ordering::Relaxed),
            dropped: sh.dropped.load(Ordering::Relaxed),
            cpu_percent: sh.cpu.load(Ordering::Relaxed) as f32 / 100.0,
        }
    }
}

impl Drop for Input {
    fn drop(&mut self) {
        let _ = self.pipeline.set_state(gst::State::Null);
    }
}

pub fn db_to_gain(db: f32) -> f32 {
    10f32.powf(db / 20.0)
}

/// Level in dB (full scale = 0), at least -90.
pub fn to_db(v: f32) -> f32 {
    (20.0 * v.max(1e-9).log10()).max(-90.0)
}

/// CPU time of the calling thread.
fn thread_cpu() -> Option<Duration> {
    let mut ts = libc::timespec { tv_sec: 0, tv_nsec: 0 };
    // SAFETY: clock_gettime only writes the timespec it gets
    let r = unsafe { libc::clock_gettime(libc::CLOCK_THREAD_CPUTIME_ID, &mut ts) };
    (r == 0).then(|| Duration::new(ts.tv_sec as u64, ts.tv_nsec as u32))
}

fn handle(sh: &Shared, sample: &gst::Sample, det: &mut Option<Detector>) {
    let (Some(caps), Some(buf)) = (sample.caps(), sample.buffer()) else { return };
    let Some(s) = caps.structure(0) else { return };
    let (Ok(rate), Ok(chans)) = (s.get::<i32>("rate"), s.get::<i32>("channels")) else { return };
    let chans = chans.max(1) as usize;
    let blocks = sh.blocks.fetch_add(1, Ordering::Relaxed);
    if blocks > 0 && buf.flags().contains(gst::BufferFlags::DISCONT) {
        sh.dropped.fetch_add(1, Ordering::Relaxed);
    }
    let Ok(map) = buf.map_readable() else { return };
    let samples: Vec<f32> = map.as_slice().chunks_exact(4).map(|b| f32::from_le_bytes([b[0], b[1], b[2], b[3]])).collect();
    let frames = samples.len() / chans;
    if let Ok(mut g) = sh.format.lock() {
        *g = Some((rate as u32, chans as u32, frames as f32 * 1000.0 / rate.max(1) as f32));
    }
    let gain = f32::from_bits(sh.gain.load(Ordering::Relaxed));
    let channel = sh.channel.load(Ordering::Relaxed) as usize;
    let (peak, rms) = level(&samples, chans, channel, gain);
    sh.peak.fetch_max(peak.to_bits(), Ordering::Relaxed);
    sh.rms.store(rms.to_bits(), Ordering::Relaxed);
    if !sh.detect.load(Ordering::Relaxed) {
        *det = None;
        return;
    }
    let d = match det {
        Some(d) if d.rate == rate as u32 => d,
        _ => det.insert(Detector::new(rate as u32)),
    };
    let mono = samples.chunks_exact(chans).map(|f| if channel >= 1 && channel <= chans { f[channel - 1] } else { f.iter().sum::<f32>() / chans as f32 });
    if let Some(e) = d.push(mono) {
        // stream time -> now: the newest sample arrived just now
        let ago = (d.time() - e.last).max(0.0);
        let beat = Beat { bpm: e.bpm, last: Instant::now() - Duration::from_secs_f64(ago), confidence: e.confidence, locked: e.locked };
        if let Ok(mut g) = sh.beat.lock() {
            *g = Some(beat);
        }
    }
}

const FFT_N: usize = 1024;
const HOP: usize = 512;
/// seconds of onset curve the tempo is taken from
const ENV_SECS: f32 = 6.0;
const BPM_MIN: f32 = 60.0;
const BPM_MAX: f32 = 200.0;
/// the bass, where the beat is: kick and bass line
const BASS_HZ: f32 = 200.0;

/// An estimate in stream time (seconds since the detector started).
#[derive(Clone, Copy, Debug)]
pub struct Est {
    pub bpm: f32,
    pub last: f64,
    pub confidence: f32,
    pub locked: bool,
}

/// The beat detector, fed with mono samples (see the module doc).
pub struct Detector {
    rate: u32,
    win: Vec<f32>,
    hist: VecDeque<f32>,
    fresh: usize,
    samples: u64,
    prev: Vec<f32>,
    /// the onset curves: the bass (up to 200 Hz: the beat) and the whole spectrum (for music without
    /// a clear bass)
    env: VecDeque<(f32, f32)>,
    /// stream time of the newest onset value (the middle of its window)
    env_t: f64,
    hops: usize,
    bpm: Option<f32>,
    /// a different tempo that keeps coming: (bpm, how often in a row)
    cand: Option<(f32, u32)>,
    held: u32,
}

impl Detector {
    pub fn new(rate: u32) -> Detector {
        let win = (0..FFT_N).map(|i| 0.5 - 0.5 * (std::f32::consts::TAU * i as f32 / FFT_N as f32).cos()).collect();
        Detector {
            rate: rate.max(8000),
            win,
            hist: VecDeque::with_capacity(FFT_N),
            fresh: 0,
            samples: 0,
            prev: vec![0.0; FFT_N / 2],
            env: VecDeque::new(),
            env_t: 0.0,
            hops: 0,
            bpm: None,
            cand: None,
            held: 0,
        }
    }

    /// Onset values per second.
    fn fr(&self) -> f32 {
        self.rate as f32 / HOP as f32
    }

    /// Stream time of the newest sample.
    pub fn time(&self) -> f64 {
        self.samples as f64 / self.rate as f64
    }

    /// Feed samples; returns a new estimate about 5 times a second.
    pub fn push(&mut self, mono: impl Iterator<Item = f32>) -> Option<Est> {
        let mut out = None;
        for v in mono {
            if self.hist.len() == FFT_N {
                self.hist.pop_front();
            }
            self.hist.push_back(v);
            self.samples += 1;
            self.fresh += 1;
            if self.fresh >= HOP && self.hist.len() == FFT_N {
                self.fresh = 0;
                self.onset();
                self.hops += 1;
                if self.hops % 16 == 0 {
                    out = self.estimate().or(out);
                }
            }
        }
        out
    }

    /// One value of the onset curve: the spectral flux of the newest window.
    fn onset(&mut self) {
        let mut re: Vec<f32> = self.hist.iter().zip(&self.win).map(|(a, w)| a * w).collect();
        let mut im = vec![0.0; FFT_N];
        fft(&mut re, &mut im);
        let low = ((BASS_HZ * FFT_N as f32 / self.rate as f32) as usize).max(2);
        let (mut bass, mut all) = (0.0, 0.0);
        for k in 1..FFT_N / 2 {
            let m = (1.0 + 1.0 * (re[k] * re[k] + im[k] * im[k]).sqrt()).ln();
            let rise = (m - self.prev[k]).max(0.0);
            if k <= low {
                bass += rise;
            }
            all += rise;
            self.prev[k] = m;
        }
        let max = (ENV_SECS * self.fr()) as usize;
        if self.env.len() == max {
            self.env.pop_front();
        }
        self.env.push_back((bass, all));
        self.env_t = (self.samples as f64 - FFT_N as f64 / 2.0) / self.rate as f64;
    }

    fn estimate(&mut self) -> Option<Est> {
        let fr = self.fr();
        let n = self.env.len();
        if (n as f32) < 3.0 * fr {
            return None;
        }
        // the bass is the beat; the whole spectrum only when the bass does not repeat clearly
        let bass: Vec<f32> = self.env.iter().map(|e| e.0).collect();
        let all: Vec<f32> = self.env.iter().map(|e| e.1).collect();
        let pick = match periodicity(&bass, fr) {
            Some(b) if b.2 >= 0.1 => Some(b),
            b => match (b, periodicity(&all, fr)) {
                (Some(b), Some(a)) => Some(if a.2 > b.2 * 1.5 { a } else { b }),
                (b, a) => b.or(a),
            },
        };
        let Some((x, raw_bpm, confidence)) = pick else {
            self.bpm = None;
            return None;
        };
        // follow the tempo: small changes smoothly, a new tempo after it came 4 times in a row
        let near = |a: f32, b: f32| (a / b - 1.0).abs() < 0.04;
        match self.bpm {
            Some(cur) if near(raw_bpm, cur) => {
                self.bpm = Some(cur * 0.8 + raw_bpm * 0.2);
                self.cand = None;
                self.held += 1;
            }
            _ => {
                let count = match self.cand {
                    Some((c, k)) if near(raw_bpm, c) => k + 1,
                    _ => 1,
                };
                self.cand = Some((raw_bpm, count));
                if count >= if self.bpm.is_none() { 2 } else { 4 } {
                    self.bpm = Some(raw_bpm);
                    self.cand = None;
                    self.held = 0;
                }
            }
        }
        let bpm = self.bpm?;
        // where the beats fall: a comb at this tempo over the last 4 s, newer beats count more
        let p = 60.0 * fr / bpm;
        let at = |pos: f32| -> f32 {
            if pos < 0.0 {
                return 0.0;
            }
            let i = pos.floor() as usize;
            let t = pos - i as f32;
            x.get(i).copied().unwrap_or(0.0) * (1.0 - t) + x.get(i + 1).copied().unwrap_or(0.0) * t
        };
        let beats = ((4.0 * fr / p) as usize).max(2);
        let steps = (p * 2.0).ceil() as usize;
        let comb = |phi: f32| -> f32 { (0..beats).map(|k| 0.85f32.powi(k as i32) * at((n - 1) as f32 - phi - k as f32 * p)).sum() };
        let (best, _) = (0..steps).map(|i| i as f32 * 0.5).map(|phi| (phi, comb(phi))).max_by(|a, b| a.1.total_cmp(&b.1))?;
        let last = self.env_t - best as f64 / fr as f64;
        Some(Est { bpm, last, confidence, locked: self.held >= 2 && confidence > 0.08 })
    }
}

/// The tempo an onset curve repeats at: (the curve minus its moving average, only the rises; bpm;
/// confidence 0..1, the autocorrelation at that tempo). None for silence.
fn periodicity(raw: &[f32], fr: f32) -> Option<(Vec<f32>, f32, f32)> {
    let n = raw.len();
    let w = ((0.2 * fr) as usize).max(1);
    let mut pre = vec![0.0f32; n + 1];
    for i in 0..n {
        pre[i + 1] = pre[i] + raw[i];
    }
    let x: Vec<f32> = (0..n)
        .map(|i| {
            let (a, b) = (i.saturating_sub(w), (i + w + 1).min(n));
            (raw[i] - (pre[b] - pre[a]) / (b - a) as f32).max(0.0)
        })
        .collect();
    let acf = |l: usize| -> f32 {
        if l >= n {
            return 0.0;
        }
        (0..n - l).map(|i| x[i] * x[i + l]).sum::<f32>() / (n - l) as f32
    };
    let r0 = acf(0);
    if r0 <= 1e-9 {
        return None;
    }
    let lmin = (60.0 * fr / BPM_MAX).floor().max(2.0) as usize;
    let lmax = (60.0 * fr / BPM_MIN).ceil() as usize;
    // weighted towards 120 bpm (the usual octave), plus the double period (a real beat repeats there too)
    let score = |l: usize| -> f32 {
        let bpm = 60.0 * fr / l as f32;
        let prior = (-0.5 * ((bpm / 120.0).log2() / 0.9).powi(2)).exp();
        (acf(l) + 0.5 * acf(2 * l)) / r0 * prior
    };
    let scores: Vec<f32> = (lmin - 1..=lmax + 1).map(score).collect();
    let (bi, _) = scores.iter().enumerate().skip(1).take(scores.len() - 2).max_by(|a, b| a.1.total_cmp(b.1))?;
    let (a, b, c) = (scores[bi - 1], scores[bi], scores[bi + 1]);
    let den = a - 2.0 * b + c;
    let off = if den.abs() > 1e-9 { (0.5 * (a - c) / den).clamp(-0.5, 0.5) } else { 0.0 };
    let lag0 = (lmin - 1 + bi) as f32 + off;
    let confidence = (acf(lag0.round() as usize) / r0).clamp(0.0, 1.0);
    // finer: the peaks at 2, 3, 4 beats' distance (a frame is ~11 ms, at 128 bpm 0.5 bpm)
    let peak_near = |center: f32| -> Option<f32> {
        let c = center.round() as usize;
        let (i, _) = (c.saturating_sub(2).max(1)..=c + 2).map(|l| (l, acf(l))).max_by(|a, b| a.1.total_cmp(&b.1))?;
        let (a, b, c) = (acf(i - 1), acf(i), acf(i + 1));
        let den = a - 2.0 * b + c;
        Some(i as f32 + if den.abs() > 1e-12 { (0.5 * (a - c) / den).clamp(-0.5, 0.5) } else { 0.0 })
    };
    let mut lag = lag0;
    for m in 2..=4 {
        if (m as f32 * lag0 + 3.0) as usize >= n * 2 / 3 {
            break;
        }
        if let Some(l) = peak_near(m as f32 * lag0) {
            lag = l / m as f32;
        }
    }
    Some((x, 60.0 * fr / lag, confidence))
}

/// In-place radix-2 FFT (the length a power of two).
fn fft(re: &mut [f32], im: &mut [f32]) {
    let n = re.len();
    let mut j = 0;
    for i in 1..n {
        let mut bit = n >> 1;
        while j & bit != 0 {
            j ^= bit;
            bit >>= 1;
        }
        j |= bit;
        if i < j {
            re.swap(i, j);
            im.swap(i, j);
        }
    }
    let mut len = 2;
    while len <= n {
        let ang = -std::f32::consts::TAU / len as f32;
        for start in (0..n).step_by(len) {
            for k in 0..len / 2 {
                let (s, c) = (ang * k as f32).sin_cos();
                let (a, b) = (start + k, start + k + len / 2);
                let (tr, ti) = (re[b] * c - im[b] * s, re[b] * s + im[b] * c);
                re[b] = re[a] - tr;
                im[b] = im[a] - ti;
                re[a] += tr;
                im[a] += ti;
            }
        }
        len <<= 1;
    }
}

/// Peak and RMS of interleaved samples: one channel (1-based) or all mixed (0, or a channel the
/// device does not have), times the gain.
pub fn level(samples: &[f32], chans: usize, channel: usize, gain: f32) -> (f32, f32) {
    let chans = chans.max(1);
    let (mut peak, mut sum, mut n) = (0f32, 0f64, 0usize);
    for f in samples.chunks_exact(chans) {
        let v = if channel >= 1 && channel <= chans { f[channel - 1] } else { f.iter().sum::<f32>() / chans as f32 } * gain;
        peak = peak.max(v.abs());
        sum += (v as f64) * (v as f64);
        n += 1;
    }
    (peak, if n > 0 { (sum / n as f64).sqrt() as f32 } else { 0.0 })
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn level_of_a_channel_or_all() {
        // stereo: left full, right silent
        let s = [1.0, 0.0, -1.0, 0.0];
        assert_eq!(level(&s, 2, 1, 1.0), (1.0, 1.0));
        assert_eq!(level(&s, 2, 2, 1.0), (0.0, 0.0));
        // mixed: the mean of the channels
        assert_eq!(level(&s, 2, 0, 1.0), (0.5, 0.5));
        // a channel the device does not have: mixed
        assert_eq!(level(&s, 2, 5, 1.0), (0.5, 0.5));
        // gain
        assert_eq!(level(&s, 2, 1, 0.5).0, 0.5);
        assert_eq!(level(&[], 2, 0, 1.0), (0.0, 0.0));
        assert!((to_db(db_to_gain(-6.0)) + 6.0).abs() < 1e-4);
        assert_eq!(to_db(0.0), -90.0);
    }

    /// A drum-like signal: a decaying low thump on every beat, a click on the off-beats, noise.
    fn drums(bpm: f32, secs: f32, rate: u32, offset: f32) -> Vec<f32> {
        let mut seed = 1u32;
        let mut noise = move || {
            seed = seed.wrapping_mul(1664525).wrapping_add(1013904223);
            (seed >> 8) as f32 / (1u32 << 24) as f32 - 0.5
        };
        let beat = 60.0 / bpm;
        (0..(secs * rate as f32) as usize)
            .map(|i| {
                let t = i as f32 / rate as f32 - offset;
                let tb = t.rem_euclid(beat);
                let toff = (t + beat / 2.0).rem_euclid(beat);
                let kick = if t >= 0.0 { (-tb * 25.0).exp() * (std::f32::consts::TAU * 60.0 * tb).sin() * 0.8 } else { 0.0 };
                let hat = (-toff * 200.0).exp() * noise() * 0.4;
                kick + hat + noise() * 0.05
            })
            .collect()
    }

    fn detect(sig: &[f32], rate: u32) -> Est {
        let mut d = Detector::new(rate);
        let mut last = None;
        for c in sig.chunks(441) {
            if let Some(e) = d.push(c.iter().copied()) {
                last = Some((e, d.time()));
            }
        }
        last.expect("an estimate").0
    }

    #[test]
    fn detects_tempo_and_beats() {
        for (bpm, rate) in [(128.0, 44100), (95.0, 48000), (174.0, 44100), (85.0, 48000), (70.0, 48000)] {
            let e = detect(&drums(bpm, 10.0, rate, 0.1), rate);
            assert!((e.bpm - bpm).abs() < 0.5, "{bpm} bpm: heard {}", e.bpm);
            assert!(e.locked, "{bpm} bpm: not locked ({e:?})");
            // the last beat is on the grid (the thumps start at 0.1 s)
            let beat = 60.0 / bpm as f64;
            let off = ((e.last - 0.1) / beat).rem_euclid(1.0);
            let err = off.min(1.0 - off) * beat;
            assert!(err < 0.03, "{bpm} bpm: beat {:.0} ms off", err * 1000.0);
        }
    }

    #[test]
    fn quiet_music_too() {
        let quiet: Vec<f32> = drums(128.0, 10.0, 44100, 0.0).iter().map(|v| v * 0.05).collect();
        let e = detect(&quiet, 44100);
        assert!((e.bpm - 128.0).abs() < 1.5 && e.locked, "quiet: {e:?}");
    }

    #[test]
    fn follows_a_tempo_jump_and_silence_is_no_beat() {
        let rate = 44100;
        let mut sig = drums(122.0, 8.0, rate, 0.0);
        sig.extend(drums(140.0, 8.0, rate, 0.0));
        let e = detect(&sig, rate);
        assert!((e.bpm - 140.0).abs() < 1.5, "after the jump: {}", e.bpm);
        let mut d = Detector::new(rate);
        let silence = vec![0.0; rate as usize * 6];
        let got: Vec<Est> = silence.chunks(441).filter_map(|c| d.push(c.iter().copied())).collect();
        assert!(got.iter().all(|e| !e.locked), "silence: {got:?}");
    }
}
