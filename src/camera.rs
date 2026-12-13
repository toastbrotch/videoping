//! Cameras: webcams, USB / HDMI capture devices, virtual cameras (v4l2loopback) as live inputs.
//!
//! All of them are V4L2 devices (/dev/videoN). GStreamer's device monitor lists them (and notices
//! plugging); a device is read with v4l2src -> decodebin (MJPEG or raw) -> RGBA appsink. A device can
//! be opened by one program at a time, so the renderer opens each one once and every instance (and
//! the finder preview) shares its frames.

use gstreamer as gst;
use gstreamer::prelude::*;
use gstreamer_app as gst_app;
use gstreamer_video as gst_video;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

pub use crate::ndi::Frame;

pub use crate::state::CameraMode as Mode;

/// GStreamer caps for v4l2src.
fn caps_of(m: &Mode) -> String {
    let (name, fmt) = if m.format == "MJPEG" { ("image/jpeg", String::new()) } else { ("video/x-raw", format!(",format={}", m.format)) };
    format!("{name}{fmt},width={},height={},framerate={}/{}", m.w, m.h, m.fps_n, m.fps_d)
}

/// A device as listed.
#[derive(Clone, Debug)]
pub struct Device {
    pub name: String,
    pub path: String,
    pub modes: Vec<Mode>,
}

impl Device {
    /// Only grey modes (e.g. a laptop's infrared camera for face login).
    pub fn is_gray(&self) -> bool {
        !self.modes.is_empty() && self.modes.iter().all(|m| m.format.starts_with("GRAY"))
    }
}

/// The mode used when none is chosen: the most pixels at 25 fps or more (else the most pixels), then
/// the higher frame rate, then raw before MJPEG.
pub fn auto_mode(modes: &[Mode]) -> Option<Mode> {
    let key = |m: &Mode| (m.fps() >= 24.5, m.w as i64 * m.h as i64, (m.fps() * 100.0) as i64, m.format != "MJPEG");
    modes.iter().max_by_key(|m| key(m)).cloned()
}

/// The modes in a device's caps (fixed sizes; frame rates as one value or a list).
fn modes_of(caps: &gst::Caps) -> Vec<Mode> {
    let mut out = vec![];
    for s in caps.iter() {
        let format = match s.name().as_str() {
            "image/jpeg" => "MJPEG".to_string(),
            "video/x-raw" => match s.get::<&str>("format") {
                Ok(f) => f.to_string(),
                Err(_) => continue,
            },
            _ => continue,
        };
        let (Ok(w), Ok(h)) = (s.get::<i32>("width"), s.get::<i32>("height")) else { continue };
        let mut rates: Vec<gst::Fraction> = vec![];
        if let Ok(f) = s.get::<gst::Fraction>("framerate") {
            rates.push(f);
        } else if let Ok(l) = s.get::<gst::List>("framerate") {
            rates.extend(l.iter().filter_map(|v| v.get::<gst::Fraction>().ok()));
        }
        for f in rates {
            if f.numer() > 0 {
                let m = Mode { w, h, fps_n: f.numer(), fps_d: f.denom(), format: format.clone() };
                if !out.contains(&m) {
                    out.push(m);
                }
            }
        }
    }
    out.sort_by_key(|m| (std::cmp::Reverse(m.w as i64 * m.h as i64), std::cmp::Reverse((m.fps() * 100.0) as i64), m.format.clone()));
    out
}

/// Lists the V4L2 devices (GStreamer's device monitor; plugged / unplugged devices show up).
pub struct Monitor {
    mon: gst::DeviceMonitor,
    list: Vec<Device>,
    checked: Option<Instant>,
}

impl Monitor {
    pub fn new() -> Monitor {
        let mon = gst::DeviceMonitor::new();
        mon.add_filter(Some("Video/Source"), None);
        let _ = mon.start();
        Monitor { mon, list: vec![], checked: None }
    }

    /// The devices (refreshed at most every second).
    pub fn devices(&mut self) -> &[Device] {
        if self.checked.is_none_or(|t| t.elapsed() > Duration::from_secs(1)) {
            self.checked = Some(Instant::now());
            let mut list: Vec<Device> = vec![];
            for d in self.mon.devices() {
                let Some(p) = d.properties() else { continue };
                // V4L2 only (other providers, e.g. PipeWire, list the same cameras again)
                if p.get::<&str>("device.api").ok() != Some("v4l2") {
                    continue;
                }
                let Some(path) = p.get::<&str>("api.v4l2.path").ok().or_else(|| p.get::<&str>("device.path").ok()) else { continue };
                let modes = d.caps().map(|c| modes_of(&c)).unwrap_or_default();
                if modes.is_empty() {
                    continue;
                }
                let name = d.display_name().trim_end_matches(" (V4L2)").to_string();
                list.push(Device { name, path: path.to_string(), modes });
            }
            list.sort_by(|a, b| a.path.cmp(&b.path));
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

#[derive(Default)]
struct Shared {
    frame: Mutex<Option<Frame>>,
    seq: AtomicU64,
}

/// One open device. Frames are shared: every user keeps its own last seen sequence number.
pub struct Camera {
    pipeline: gst::Element,
    shared: Arc<Shared>,
    pub mode: Mode,
    pub error: Option<String>,
    /// frames per second, counted over about one second
    rate: (Instant, u64, f32),
    last_frame: (u64, Instant),
}

impl Camera {
    /// Open a device, in `mode` (None: whatever it starts with).
    pub fn open(path: &str, mode: Option<&Mode>) -> Result<Camera, String> {
        if !std::path::Path::new(path).exists() {
            return Err(format!("{path} is not connected"));
        }
        let caps = mode.map(|m| format!(" ! {}", caps_of(m))).unwrap_or_default();
        let pipeline = gst::parse::launch(&format!("v4l2src device={path}{caps} ! decodebin ! videoconvert ! appsink name=sink"))
            .map_err(|e| format!("camera: {e}"))?;
        let bin = pipeline.clone().downcast::<gst::Bin>().map_err(|_| "camera pipeline".to_string())?;
        let sink = bin.by_name("sink").and_then(|s| s.downcast::<gst_app::AppSink>().ok()).ok_or("camera pipeline: no sink")?;
        sink.set_caps(Some(&gst_video::VideoCapsBuilder::new().format(gst_video::VideoFormat::Rgba).build()));
        sink.set_max_buffers(1);
        sink.set_drop(true);
        sink.set_sync(false);
        let shared = Arc::new(Shared::default());
        let sh = shared.clone();
        sink.set_callbacks(
            gst_app::AppSinkCallbacks::builder()
                .new_sample(move |s| {
                    let sample = s.pull_sample().map_err(|_| gst::FlowError::Eos)?;
                    store(&sh, &sample);
                    Ok(gst::FlowSuccess::Ok)
                })
                .build(),
        );
        pipeline.set_state(gst::State::Playing).map_err(|_| format!("{path}: can't be opened (in use by another program?)"))?;
        let mode = mode.cloned().unwrap_or(Mode { w: 0, h: 0, fps_n: 0, fps_d: 1, format: String::new() });
        Ok(Camera { pipeline, shared, mode, error: None, rate: (Instant::now(), 0, 0.0), last_frame: (0, Instant::now()) })
    }

    /// Once per frame: errors from GStreamer (unplugged, busy), the frame rate.
    pub fn poll(&mut self) {
        if let Some(bus) = self.pipeline.bus() {
            while let Some(msg) = bus.pop() {
                if let gst::MessageView::Error(e) = msg.view() {
                    self.error = Some(format!("{}", e.error()));
                }
            }
        }
        let seq = self.shared.seq.load(Ordering::Acquire);
        if seq != self.last_frame.0 {
            self.last_frame = (seq, Instant::now());
        }
        if self.rate.0.elapsed() >= Duration::from_secs(1) {
            let dt = self.rate.0.elapsed().as_secs_f32();
            self.rate = (Instant::now(), seq, (seq - self.rate.1) as f32 / dt);
        }
    }

    /// The newest frame, when it is newer than `seen` (which is updated).
    pub fn take_frame<R>(&self, seen: &mut u64, f: impl FnOnce(&Frame) -> R) -> Option<R> {
        let seq = self.shared.seq.load(Ordering::Acquire);
        if seq == *seen {
            return None;
        }
        *seen = seq;
        let g = self.shared.frame.lock().ok()?;
        g.as_ref().map(f)
    }

    /// (width, height, frames per second); None = no frame for 2 s
    pub fn status(&self) -> Option<(i32, i32, f32)> {
        if self.last_frame.0 == 0 || self.last_frame.1.elapsed() > Duration::from_secs(2) {
            return None;
        }
        let g = self.shared.frame.lock().ok()?;
        g.as_ref().map(|f| (f.w, f.h, self.rate.2))
    }
}

impl Drop for Camera {
    fn drop(&mut self) {
        let _ = self.pipeline.set_state(gst::State::Null);
    }
}

fn store(sh: &Shared, sample: &gst::Sample) {
    let (Some(caps), Some(buf)) = (sample.caps(), sample.buffer()) else { return };
    let Ok(info) = gst_video::VideoInfo::from_caps(caps) else { return };
    let Ok(map) = buf.map_readable() else { return };
    let (w, h, stride) = (info.width() as i32, info.height() as i32, info.stride()[0]);
    let data = map.as_slice();
    if !crate::gfx::upload_fits(w, h, stride, data.len()) {
        return;
    }
    if let Ok(mut g) = sh.frame.lock() {
        match g.as_mut() {
            Some(f) if f.data.len() == data.len() => {
                f.data.copy_from_slice(data);
                (f.w, f.h, f.stride) = (w, h, stride);
            }
            _ => *g = Some(Frame { w, h, stride, data: data.to_vec() }),
        }
    }
    sh.seq.fetch_add(1, Ordering::Release);
}

#[cfg(test)]
mod tests {
    use super::*;

    fn m(w: i32, h: i32, fps: i32, f: &str) -> Mode {
        Mode { w, h, fps_n: fps, fps_d: 1, format: f.into() }
    }

    #[test]
    fn auto_mode_prefers_big_and_smooth() {
        // a cheap HDMI dongle: 1080p only smooth as MJPEG
        let modes = [m(1920, 1080, 5, "YUY2"), m(1920, 1080, 60, "MJPEG"), m(1280, 720, 10, "YUY2"), m(640, 480, 30, "YUY2")];
        assert_eq!(auto_mode(&modes), Some(m(1920, 1080, 60, "MJPEG")));
        // same size and rate: raw before MJPEG
        let modes = [m(1280, 720, 30, "MJPEG"), m(1280, 720, 30, "YUY2")];
        assert_eq!(auto_mode(&modes), Some(m(1280, 720, 30, "YUY2")));
        // nothing smooth: the most pixels
        let modes = [m(640, 360, 15, "GRAY8"), m(320, 180, 15, "GRAY8")];
        assert_eq!(auto_mode(&modes), Some(m(640, 360, 15, "GRAY8")));
        assert_eq!(auto_mode(&[]), None);
    }
}
