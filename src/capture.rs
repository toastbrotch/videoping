//! Window capture: a window (or a screen) of another program as a live source.
//!
//! The desktop's ScreenCast portal (org.freedesktop.portal.ScreenCast over D-Bus) shows its own
//! picker; on Wayland that is the only way to see another program's window. The picked stream comes
//! as a PipeWire node, read with GStreamer's pipewiresrc (package gstreamer1.0-pipewire) into RGBA
//! frames, latest frame wins (like the NDI receiver). The portal's restore token is kept with the
//! session: with it the next start skips the picker where the desktop allows it.
//!
//! Everything runs on its own thread: the picker may wait for minutes, the main loop never blocks.

use gio::glib;
use gio::prelude::*;
use gstreamer as gst;
use gstreamer::prelude::*;
use gstreamer_app as gst_app;
use gstreamer_video as gst_video;
use std::cell::RefCell;
use std::os::fd::AsRawFd;
use std::rc::Rc;
use std::sync::atomic::{AtomicBool, AtomicU64, Ordering};
use std::sync::{Arc, Mutex};
use std::thread::JoinHandle;
use std::time::{Duration, Instant};

pub use crate::ndi::Frame;

const PORTAL: &str = "org.freedesktop.portal.Desktop";
const PORTAL_PATH: &str = "/org/freedesktop/portal/desktop";
const SCREENCAST: &str = "org.freedesktop.portal.ScreenCast";

/// Where a capture is.
#[derive(Clone, Debug, PartialEq)]
pub enum State {
    /// the desktop's picker is open (or the portal is being asked)
    Picking,
    /// frames are coming
    Running,
    /// the picker was closed without a pick
    Cancelled,
    /// the portal or the stream failed (also: the captured window was closed)
    Failed(String),
}

#[derive(Default)]
struct Shared {
    frame: Mutex<Option<Frame>>,
    seq: AtomicU64,
    state: Mutex<Option<State>>,
    /// the restore token the portal gave (empty: none)
    token: Mutex<String>,
}

/// One window capture on its own thread.
pub struct Capture {
    shared: Arc<Shared>,
    stop: Arc<AtomicBool>,
    thread: Option<JoinHandle<()>>,
    last_seq: u64,
    last_frame: Instant,
    /// frames per second, counted over about one second
    rate: (Instant, u64, f32),
}

impl Capture {
    /// Start: with a restore token the desktop may skip its picker; empty = the picker.
    pub fn start(token: &str) -> Capture {
        let shared = Arc::new(Shared::default());
        *shared.state.lock().unwrap() = Some(State::Picking);
        let stop = Arc::new(AtomicBool::new(false));
        let (sh, st, tok) = (shared.clone(), stop.clone(), token.to_string());
        let thread = std::thread::Builder::new()
            .name("capture".into())
            .spawn(move || {
                let r = run(&sh, &st, &tok);
                let mut s = sh.state.lock().unwrap();
                match r {
                    Err(e) if !st.load(Ordering::Relaxed) => *s = Some(e),
                    _ => {}
                }
            })
            .ok();
        if thread.is_none() {
            *shared.state.lock().unwrap() = Some(State::Failed("could not start a thread".into()));
        }
        Capture { shared, stop, thread, last_seq: 0, last_frame: Instant::now(), rate: (Instant::now(), 0, 0.0) }
    }

    pub fn state(&self) -> State {
        self.shared.state.lock().ok().and_then(|s| s.clone()).unwrap_or(State::Picking)
    }

    /// The portal's restore token (empty until the portal gave one).
    pub fn token(&self) -> String {
        self.shared.token.lock().map(|t| t.clone()).unwrap_or_default()
    }

    /// New frame since the last call?
    pub fn take_frame<R>(&mut self, f: impl FnOnce(&Frame) -> R) -> Option<R> {
        let seq = self.shared.seq.load(Ordering::Acquire);
        if self.rate.0.elapsed() >= Duration::from_secs(1) {
            let dt = self.rate.0.elapsed().as_secs_f32();
            self.rate = (Instant::now(), seq, (seq - self.rate.1) as f32 / dt);
        }
        if seq == self.last_seq {
            return None;
        }
        self.last_seq = seq;
        self.last_frame = Instant::now();
        let g = self.shared.frame.lock().ok()?;
        g.as_ref().map(f)
    }

    /// (width, height, frames per second) of the stream; None = no frame for 2 s
    pub fn status(&self) -> Option<(i32, i32, f32)> {
        if self.last_seq == 0 || self.last_frame.elapsed() > Duration::from_secs(2) {
            return None;
        }
        let g = self.shared.frame.lock().ok()?;
        g.as_ref().map(|f| (f.w, f.h, self.rate.2))
    }
}

impl Drop for Capture {
    fn drop(&mut self) {
        self.stop.store(true, Ordering::Relaxed);
        if let Some(t) = self.thread.take() {
            let _ = t.join();
        }
    }
}

/// The capture thread: portal, then the stream until stopped. Err = the state to show.
fn run(sh: &Arc<Shared>, stop: &Arc<AtomicBool>, token: &str) -> Result<(), State> {
    let fail = |e: String| State::Failed(e);
    // the portal's Response signals arrive on this thread's own main context
    let ctx = glib::MainContext::new();
    let conn = gio::bus_get_sync(gio::BusType::Session, None::<&gio::Cancellable>).map_err(|e| fail(format!("D-Bus: {e}")))?;
    let (session, node, fd) = ctx
        .with_thread_default(|| portal(&conn, &ctx, stop, sh, token))
        .map_err(|e| fail(e.to_string()))??;
    let close = || {
        let _ = conn.call_sync(Some(PORTAL), &session, "org.freedesktop.portal.Session", "Close", None, None, gio::DBusCallFlags::NONE, 1000, None::<&gio::Cancellable>);
    };
    if stop.load(Ordering::Relaxed) {
        close();
        return Ok(());
    }
    let pipeline = match stream(sh, fd.as_raw_fd(), node) {
        Ok(p) => p,
        Err(e) => {
            close();
            return Err(fail(e));
        }
    };
    *sh.state.lock().unwrap() = Some(State::Running);
    let bus = pipeline.bus();
    let mut res = Ok(());
    while !stop.load(Ordering::Relaxed) {
        let Some(msg) = bus.as_ref().and_then(|b| b.timed_pop(gst::ClockTime::from_mseconds(100))) else { continue };
        match msg.view() {
            gst::MessageView::Error(e) => {
                res = Err(fail(format!("{}", e.error())));
                break;
            }
            gst::MessageView::Eos(_) => {
                res = Err(fail("the window was closed".into()));
                break;
            }
            _ => {}
        }
    }
    let _ = pipeline.set_state(gst::State::Null);
    close();
    drop(fd);
    res
}

/// CreateSession, SelectSources (a window or a screen, pointer hidden, remembered), Start (the
/// picker), OpenPipeWireRemote. Returns (session path, PipeWire node, PipeWire fd).
fn portal(conn: &gio::DBusConnection, ctx: &glib::MainContext, stop: &AtomicBool, sh: &Shared, token: &str) -> Result<(String, u32, std::os::fd::OwnedFd), State> {
    let fail = |e: String| State::Failed(e);
    let sender = conn.unique_name().map(|n| n.trim_start_matches(':').replace('.', "_")).unwrap_or_default();
    let mut n = 0u32;
    let mut request = |method: &str, head: Vec<glib::Variant>, opts: glib::VariantDict| -> Result<glib::VariantDict, State> {
        n += 1;
        let handle = format!("videoping{}_{n}", std::process::id());
        let path = format!("{PORTAL_PATH}/request/{sender}/{handle}");
        let got: Rc<RefCell<Option<glib::Variant>>> = Rc::new(RefCell::new(None));
        let g2 = got.clone();
        // dropped = unsubscribed
        let _sub = conn.subscribe_to_signal(Some(PORTAL), Some("org.freedesktop.portal.Request"), Some("Response"), Some(&path), None, gio::DBusSignalFlags::NONE, move |sig| {
            *g2.borrow_mut() = Some(sig.parameters.clone());
        });
        opts.insert_value("handle_token", &handle.to_variant());
        let mut args = head;
        args.push(opts.end());
        let call = conn.call_sync(Some(PORTAL), PORTAL_PATH, SCREENCAST, method, Some(&glib::Variant::tuple_from_iter(args)), None, gio::DBusCallFlags::NONE, -1, None::<&gio::Cancellable>);
        if let Err(e) = call {
            return Err(fail(format!("screen capture portal: {e}")));
        }
        // the answer (the picker can take its time); stop = the instance is gone
        while got.borrow().is_none() && !stop.load(Ordering::Relaxed) {
            if !ctx.iteration(false) {
                std::thread::sleep(Duration::from_millis(20));
            }
        }
        let Some(p) = got.borrow_mut().take() else { return Err(State::Cancelled) };
        let code = p.child_value(0).get::<u32>().unwrap_or(2);
        let results = glib::VariantDict::new(Some(&p.child_value(1)));
        match code {
            0 => Ok(results),
            1 => Err(State::Cancelled),
            _ => Err(fail(format!("screen capture portal: {method} failed"))),
        }
    };
    let opts = glib::VariantDict::new(None);
    opts.insert_value("session_handle_token", &format!("videoping{}", std::process::id()).to_variant());
    let r = request("CreateSession", vec![], opts)?;
    let session: String = r.lookup_value("session_handle", None).and_then(|v| v.str().map(String::from)).ok_or_else(|| fail("no portal session".into()))?;
    let session_v = glib::variant::ObjectPath::try_from(session.clone()).map_err(|e| fail(e.to_string()))?.to_variant();
    let opts = glib::VariantDict::new(None);
    opts.insert_value("types", &3u32.to_variant()); // 1 screen + 2 window
    opts.insert_value("multiple", &false.to_variant());
    opts.insert_value("cursor_mode", &1u32.to_variant()); // hidden
    opts.insert_value("persist_mode", &2u32.to_variant()); // until revoked
    if !token.is_empty() {
        opts.insert_value("restore_token", &token.to_variant());
    }
    request("SelectSources", vec![session_v.clone()], opts)?;
    let r = request("Start", vec![session_v.clone(), "".to_variant()], glib::VariantDict::new(None))?;
    if let Some(t) = r.lookup_value("restore_token", None).and_then(|v| v.str().map(String::from)) {
        *sh.token.lock().unwrap() = t;
    }
    let streams = r.lookup_value("streams", None).ok_or_else(|| fail("the portal gave no stream".into()))?;
    if streams.n_children() == 0 {
        return Err(fail("the portal gave no stream".into()));
    }
    let node = streams.child_value(0).child_value(0).get::<u32>().ok_or_else(|| fail("no PipeWire node".into()))?;
    let (v, fds) = conn
        .call_with_unix_fd_list_sync(
            Some(PORTAL),
            PORTAL_PATH,
            SCREENCAST,
            "OpenPipeWireRemote",
            Some(&glib::Variant::tuple_from_iter([session_v, glib::VariantDict::new(None).end()])),
            Some(glib::VariantTy::new("(h)").unwrap()),
            gio::DBusCallFlags::NONE,
            -1,
            None::<&gio::UnixFDList>,
            None::<&gio::Cancellable>,
        )
        .map_err(|e| fail(format!("PipeWire: {e}")))?;
    let idx = v.child_value(0).get::<glib::variant::Handle>().map(|h| h.0).unwrap_or(0);
    let fd = fds.ok_or_else(|| fail("PipeWire: no fd".into()))?.get(idx).map_err(|e| fail(format!("PipeWire: {e}")))?;
    Ok((session, node, fd))
}

/// pipewiresrc -> RGBA -> appsink, latest frame into `sh`.
fn stream(sh: &Arc<Shared>, fd: i32, node: u32) -> Result<gst::Element, String> {
    if gst::ElementFactory::find("pipewiresrc").is_none() {
        return Err("GStreamer's PipeWire plugin is missing: install gstreamer1.0-pipewire".into());
    }
    let pipeline = gst::parse::launch(&format!(
        "pipewiresrc fd={fd} path={node} always-copy=true do-timestamp=true ! videoconvert ! appsink name=sink"
    ))
    .map_err(|e| format!("capture pipeline: {e}"))?;
    let bin = pipeline.clone().downcast::<gst::Bin>().map_err(|_| "capture pipeline".to_string())?;
    let sink = bin.by_name("sink").and_then(|s| s.downcast::<gst_app::AppSink>().ok()).ok_or("capture pipeline: no sink")?;
    sink.set_caps(Some(&gst_video::VideoCapsBuilder::new().format(gst_video::VideoFormat::Rgba).build()));
    sink.set_max_buffers(1);
    sink.set_drop(true);
    sink.set_sync(false);
    let s2 = sh.clone();
    sink.set_callbacks(
        gst_app::AppSinkCallbacks::builder()
            .new_sample(move |s| {
                let sample = s.pull_sample().map_err(|_| gst::FlowError::Eos)?;
                store(&s2, &sample);
                Ok(gst::FlowSuccess::Ok)
            })
            .build(),
    );
    pipeline.set_state(gst::State::Playing).map_err(|e| format!("capture: {e:?}"))?;
    Ok(pipeline)
}

/// One sample into the shared frame (its size may change from frame to frame: a resized window).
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
