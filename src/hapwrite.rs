//! Writing HAP: the DXT blocks of a frame (made on the GPU, gfx.rs DXT_FS) packed into a HAP frame
//! (snappy) and into a QuickTime .mov, by our own small writer (GStreamer's qtmux does not take HAP).
//! It runs on its own thread, so the render thread only hands the blocks over.
//!
//! Crash-safe like the H.264 recordings: the index (moov) lives in space reserved at the start of the
//! file and is rewritten every 2 s, the mdat size with it, so a file cut off by a crash plays up to
//! the last update. The space holds an hour; after that the index is only written on stop (at the end).

use std::fs::File;
use std::io::{Seek, SeekFrom, Write};
use std::path::Path;
use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::mpsc::{sync_channel, Receiver, SyncSender, TrySendError};
use std::sync::{Arc, Mutex};
use std::time::{Duration, Instant};

/// HAP (DXT1, opaque) or HAP Alpha (DXT5).
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Kind {
    Hap,
    HapAlpha,
}

impl Kind {
    pub fn block_bytes(self) -> usize {
        match self {
            Kind::Hap => 8,
            Kind::HapAlpha => 16,
        }
    }
    fn tag(self) -> &'static [u8; 4] {
        match self {
            Kind::Hap => b"Hap1",
            Kind::HapAlpha => b"Hap5",
        }
    }
    /// The section type of a frame: compressor in the high 4 bits (A none, B snappy), format in the low.
    fn section(self, snappy: bool) -> u8 {
        (if snappy { 0xB0 } else { 0xA0 })
            | match self {
                Kind::Hap => 0x0B,
                Kind::HapAlpha => 0x0E,
            }
    }
}

/// The bytes of the blocks of a w x h frame.
#[cfg(test)]
fn frame_bytes(kind: Kind, w: i32, h: i32) -> usize {
    (w.max(1) as usize).div_ceil(4) * (h.max(1) as usize).div_ceil(4) * kind.block_bytes()
}

/// A HAP frame from its blocks: snappy when that makes it smaller, one section.
pub fn pack(kind: Kind, blocks: &[u8]) -> Vec<u8> {
    let packed = snap::raw::Encoder::new().compress_vec(blocks).ok().filter(|p| p.len() < blocks.len());
    let (body, snappy) = match &packed {
        Some(p) => (p.as_slice(), true),
        None => (blocks, false),
    };
    let ty = kind.section(snappy);
    let mut out = Vec::with_capacity(body.len() + 8);
    if body.len() < 1 << 24 {
        out.extend_from_slice(&(body.len() as u32).to_le_bytes()[..3]);
        out.push(ty);
    } else {
        out.extend_from_slice(&[0, 0, 0, ty]);
        out.extend_from_slice(&(body.len() as u32).to_le_bytes());
    }
    out.extend_from_slice(body);
    out
}

fn bx(t: &[u8; 4], body: &[u8]) -> Vec<u8> {
    let mut v = Vec::with_capacity(body.len() + 8);
    v.extend_from_slice(&(body.len() as u32 + 8).to_be_bytes());
    v.extend_from_slice(t);
    v.extend_from_slice(body);
    v
}

fn full(t: &[u8; 4], flags: u32, body: &[u8]) -> Vec<u8> {
    let mut b = flags.to_be_bytes().to_vec();
    b.extend_from_slice(body);
    bx(t, &b)
}

const MATRIX: [u32; 9] = [0x10000, 0, 0, 0, 0x10000, 0, 0, 0, 0x4000_0000];

/// The .mov file: ftyp, the reserved index space (a free box, later moov + free), mdat (64-bit size).
pub struct MovWriter {
    file: File,
    kind: Kind,
    w: i32,
    h: i32,
    fps: u32,
    sizes: Vec<u32>,
    offsets: Vec<u64>,
    /// sample durations in frames (a dropped frame makes the one before it longer)
    durations: Vec<u32>,
    /// the frame number where the last sample ends (the sum of the durations)
    end: u64,
    /// the number of the first frame (the file starts there)
    base: Option<u64>,
    reserve_at: u64,
    reserve: u64,
    mdat_at: u64,
    pos: u64,
    /// the index still fits into the reserved space (crash safety)
    safe: bool,
}

impl MovWriter {
    pub fn create(path: &Path, kind: Kind, w: i32, h: i32, fps: u32) -> std::io::Result<MovWriter> {
        let mut file = File::create(path)?;
        let ftyp = bx(b"ftyp", b"qt  \x00\x00\x02\x00qt  ");
        // 12 bytes per frame (size + 64-bit offset) for an hour, plus the rest of the index
        let reserve = fps.max(1) as u64 * 3600 * 12 + 64 * 1024;
        file.write_all(&ftyp)?;
        let reserve_at = ftyp.len() as u64;
        file.write_all(&free_header(reserve))?;
        file.seek(SeekFrom::Start(reserve_at + reserve))?;
        let mdat_at = reserve_at + reserve;
        // mdat with a 64-bit size (size field 1), filled in by every index update
        let mut m = vec![0, 0, 0, 1];
        m.extend_from_slice(b"mdat");
        m.extend_from_slice(&16u64.to_be_bytes());
        file.write_all(&m)?;
        Ok(MovWriter { file, kind, w, h, fps: fps.max(1), sizes: vec![], offsets: vec![], durations: vec![], end: 0, base: None, reserve_at, reserve, mdat_at, pos: mdat_at + 16, safe: true })
    }

    /// One frame (a packed HAP frame) at frame number `index` (counted from 0; gaps = dropped frames).
    pub fn add(&mut self, index: u64, frame: &[u8]) -> std::io::Result<()> {
        let index = index.saturating_sub(*self.base.get_or_insert(index));
        if index < self.end && !self.durations.is_empty() {
            return Ok(()); // the same frame slot twice: keep the first
        }
        if let Some(last) = self.durations.last_mut() {
            // the last sample lasts until this one starts
            let start = self.end - *last as u64;
            *last = (index - start) as u32;
            self.end = index;
        }
        self.file.write_all(frame)?;
        self.sizes.push(frame.len() as u32);
        self.offsets.push(self.pos);
        self.durations.push(1);
        self.end += 1;
        self.pos += frame.len() as u64;
        Ok(())
    }

    fn moov(&self) -> Vec<u8> {
        let n = self.sizes.len() as u32;
        let dur: u32 = self.durations.iter().sum();
        let ts = self.fps;
        let mut stts = vec![];
        let mut runs: Vec<(u32, u32)> = vec![];
        for &d in &self.durations {
            match runs.last_mut() {
                Some((c, v)) if *v == d => *c += 1,
                _ => runs.push((1, d)),
            }
        }
        stts.extend_from_slice(&(runs.len() as u32).to_be_bytes());
        for (c, v) in runs {
            stts.extend_from_slice(&c.to_be_bytes());
            stts.extend_from_slice(&v.to_be_bytes());
        }
        let mut stsz = 0u32.to_be_bytes().to_vec();
        stsz.extend_from_slice(&n.to_be_bytes());
        let mut co64 = n.to_be_bytes().to_vec();
        for (s, o) in self.sizes.iter().zip(&self.offsets) {
            stsz.extend_from_slice(&s.to_be_bytes());
            co64.extend_from_slice(&o.to_be_bytes());
        }
        let (w, h) = (self.w as u16, self.h as u16);
        let mut entry = vec![0u8; 6];
        entry.extend_from_slice(&1u16.to_be_bytes()); // data reference 1
        entry.extend_from_slice(&[0; 16]);
        entry.extend_from_slice(&w.to_be_bytes());
        entry.extend_from_slice(&h.to_be_bytes());
        entry.extend_from_slice(&0x48_0000u32.to_be_bytes());
        entry.extend_from_slice(&0x48_0000u32.to_be_bytes());
        entry.extend_from_slice(&[0; 4]);
        entry.extend_from_slice(&1u16.to_be_bytes()); // frames per sample
        let mut name = [0u8; 32];
        let label = match self.kind {
            Kind::Hap => &b"Hap"[..],
            Kind::HapAlpha => &b"Hap Alpha"[..],
        };
        name[0] = label.len() as u8;
        name[1..1 + label.len()].copy_from_slice(label);
        entry.extend_from_slice(&name);
        entry.extend_from_slice(&(if self.kind == Kind::HapAlpha { 32u16 } else { 24 }).to_be_bytes());
        entry.extend_from_slice(&(-1i16).to_be_bytes());
        let mut stsd = 1u32.to_be_bytes().to_vec();
        stsd.extend(bx(self.kind.tag(), &entry));
        let mut stsc = 1u32.to_be_bytes().to_vec();
        for v in [1u32, 1, 1] {
            stsc.extend_from_slice(&v.to_be_bytes());
        }
        let stbl = bx(b"stbl", &[full(b"stsd", 0, &stsd), full(b"stts", 0, &stts), full(b"stsc", 0, &stsc), full(b"stsz", 0, &stsz), full(b"co64", 0, &co64)].concat());
        let dref = full(b"dref", 0, &[1u32.to_be_bytes().to_vec(), full(b"url ", 1, &[])].concat());
        let minf = bx(b"minf", &[full(b"vmhd", 1, &[0; 8]), bx(b"dinf", &dref), stbl].concat());
        let mut mdhd = vec![0u8; 8];
        mdhd.extend_from_slice(&ts.to_be_bytes());
        mdhd.extend_from_slice(&dur.to_be_bytes());
        mdhd.extend_from_slice(&[0; 4]);
        let mut hdlr = vec![0u8; 4];
        hdlr.extend_from_slice(b"vide");
        hdlr.extend_from_slice(&[0; 12]);
        hdlr.extend_from_slice(b"\x0bVideoHandler");
        let mdia = bx(b"mdia", &[full(b"mdhd", 0, &mdhd), full(b"hdlr", 0, &hdlr), minf].concat());
        let mut tkhd = vec![0u8; 8];
        tkhd.extend_from_slice(&1u32.to_be_bytes()); // track 1
        tkhd.extend_from_slice(&[0; 4]);
        tkhd.extend_from_slice(&dur.to_be_bytes());
        tkhd.extend_from_slice(&[0; 16]);
        for m in MATRIX {
            tkhd.extend_from_slice(&m.to_be_bytes());
        }
        tkhd.extend_from_slice(&((self.w as u32) << 16).to_be_bytes());
        tkhd.extend_from_slice(&((self.h as u32) << 16).to_be_bytes());
        let trak = bx(b"trak", &[full(b"tkhd", 3, &tkhd), mdia].concat());
        let mut mvhd = vec![0u8; 8];
        mvhd.extend_from_slice(&ts.to_be_bytes());
        mvhd.extend_from_slice(&dur.to_be_bytes());
        mvhd.extend_from_slice(&0x10000u32.to_be_bytes());
        mvhd.extend_from_slice(&0x100u16.to_be_bytes());
        mvhd.extend_from_slice(&[0; 10]);
        for m in MATRIX {
            mvhd.extend_from_slice(&m.to_be_bytes());
        }
        mvhd.extend_from_slice(&[0; 24]);
        mvhd.extend_from_slice(&2u32.to_be_bytes()); // next track id
        bx(b"moov", &[full(b"mvhd", 0, &mvhd), trak].concat())
    }

    /// Write the index into the reserved space (and the mdat size): the file plays up to here.
    pub fn update(&mut self) -> std::io::Result<()> {
        if !self.safe {
            return Ok(());
        }
        let moov = self.moov();
        // the rest of the reserved space stays a free box (at least its 8 byte header)
        if moov.len() as u64 + 8 > self.reserve {
            self.safe = false;
            return Ok(());
        }
        self.file.seek(SeekFrom::Start(self.reserve_at))?;
        self.file.write_all(&moov)?;
        self.file.write_all(&free_header(self.reserve - moov.len() as u64))?;
        self.file.seek(SeekFrom::Start(self.mdat_at + 8))?;
        self.file.write_all(&(self.pos - self.mdat_at).to_be_bytes())?;
        self.file.seek(SeekFrom::Start(self.pos))?;
        Ok(())
    }

    /// The final index: into the reserved space if it fits, else at the end (the reserved space
    /// becomes one free box again, so no old index is left in the file).
    pub fn finish(mut self) -> std::io::Result<()> {
        let moov = self.moov();
        if moov.len() as u64 + 8 <= self.reserve {
            self.safe = true;
            self.update()?;
        } else {
            self.file.seek(SeekFrom::Start(self.reserve_at))?;
            self.file.write_all(&free_header(self.reserve))?;
            self.file.seek(SeekFrom::Start(self.mdat_at + 8))?;
            self.file.write_all(&(self.pos - self.mdat_at).to_be_bytes())?;
            self.file.seek(SeekFrom::Start(self.pos))?;
            self.file.write_all(&moov)?;
        }
        self.file.flush()
    }
}

fn free_header(size: u64) -> Vec<u8> {
    let mut v = (size as u32).to_be_bytes().to_vec();
    v.extend_from_slice(b"free");
    v
}

/// What the writer thread reports back.
#[derive(Default)]
struct Shared {
    error: Mutex<Option<String>>,
    queued: AtomicU64,
}

/// A HAP recording: the blocks go to a thread that packs and writes them.
pub struct HapRec {
    tx: Option<SyncSender<(u64, Vec<u8>)>>,
    shared: Arc<Shared>,
    thread: Option<std::thread::JoinHandle<()>>,
}

/// Frames waiting for the writer at most (the render thread does not wait: live REC drops, a bake waits).
pub const QUEUE_MAX: u64 = 8;

impl HapRec {
    pub fn start(path: &Path, kind: Kind, w: i32, h: i32, fps: u32) -> Result<HapRec, String> {
        let mov = MovWriter::create(path, kind, w, h, fps).map_err(|e| format!("{}: {e}", path.display()))?;
        let (tx, rx) = sync_channel::<(u64, Vec<u8>)>(QUEUE_MAX as usize);
        let shared = Arc::new(Shared::default());
        let sh = shared.clone();
        let thread = std::thread::Builder::new().name("hap writer".into()).spawn(move || write_loop(mov, kind, rx, &sh)).map_err(|e| e.to_string())?;
        Ok(HapRec { tx: Some(tx), shared, thread: Some(thread) })
    }

    /// Hand over the blocks of frame `index`; false when the writer queue is full (the frame is not taken).
    pub fn push(&self, index: u64, blocks: Vec<u8>) -> bool {
        let Some(tx) = &self.tx else { return false };
        self.shared.queued.fetch_add(1, Ordering::Relaxed);
        match tx.try_send((index, blocks)) {
            Ok(()) => true,
            Err(TrySendError::Full(_)) | Err(TrySendError::Disconnected(_)) => {
                self.shared.queued.fetch_sub(1, Ordering::Relaxed);
                false
            }
        }
    }

    pub fn queue(&self) -> u64 {
        self.shared.queued.load(Ordering::Relaxed)
    }

    pub fn error(&self) -> Option<String> {
        self.shared.error.lock().ok().and_then(|g| g.clone())
    }

    /// Finish the file in the background (the queued frames, then the final index).
    pub fn stop(mut self) -> std::thread::JoinHandle<()> {
        self.tx = None;
        self.thread.take().unwrap_or_else(|| std::thread::spawn(|| {}))
    }
}

fn write_loop(mut mov: MovWriter, kind: Kind, rx: Receiver<(u64, Vec<u8>)>, sh: &Shared) {
    let mut last_update = Instant::now();
    let mut failed = false;
    for (index, blocks) in rx {
        sh.queued.fetch_sub(1, Ordering::Relaxed);
        if failed {
            continue;
        }
        let frame = pack(kind, &blocks);
        let mut r = mov.add(index, &frame);
        if r.is_ok() && last_update.elapsed() >= Duration::from_secs(2) {
            r = mov.update();
            last_update = Instant::now();
        }
        if let Err(e) = r {
            if let Ok(mut g) = sh.error.lock() {
                *g = Some(format!("recording stopped: {e}"));
            }
            failed = true;
        }
    }
    if let Err(e) = mov.finish() {
        eprintln!("record: the HAP file was not finished: {e}");
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn packed_frames_unpack() {
        // compressible (one color) and incompressible (noise) blocks, both kinds
        for kind in [Kind::Hap, Kind::HapAlpha] {
            let n = frame_bytes(kind, 37, 21); // no multiple of 4: blocks rounded up
            assert_eq!(n, 10 * 6 * kind.block_bytes());
            let flat = vec![7u8; n];
            let mut x = 1u32;
            let noise: Vec<u8> = (0..n).map(|_| {
                x ^= x << 13;
                x ^= x >> 17;
                x ^= x << 5;
                x as u8
            }).collect();
            for blocks in [flat, noise] {
                let f = crate::hap::decode(&pack(kind, &blocks), 37, 21).unwrap();
                assert_eq!(f[0].data, blocks);
            }
        }
    }

    #[test]
    fn durations_follow_the_frame_numbers() {
        let dir = std::env::temp_dir().join(format!("vp-hapwrite-{}", std::process::id()));
        std::fs::create_dir_all(&dir).unwrap();
        let p = dir.join("t.mov");
        let mut m = MovWriter::create(&p, Kind::Hap, 8, 8, 30).unwrap();
        for i in [0u64, 1, 2, 5, 5, 6] {
            m.add(i, &pack(Kind::Hap, &[0u8; 32])).unwrap();
        }
        // 0, 1, 2 one frame each, 2 lasts until 5 (two dropped), the second 5 is skipped
        assert_eq!(m.durations, [1, 1, 3, 1, 1]);
        m.finish().unwrap();
        let _ = std::fs::remove_dir_all(&dir);
    }
}
