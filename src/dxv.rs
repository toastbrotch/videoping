//! DXV frames (Resolume's codec, .mov fourcc DXD3 for DXV3, DXDI for the old DXV): the texture of a
//! frame as DXT1 / DXT5 blocks, packed with DXV's own back-reference scheme (DXV3), LZF or not at all
//! (old DXV). There is no public spec: this follows ffmpeg's decoder (libavcodec/dxv.c, LGPL-2.1+,
//! by Vittorio Giovara, Paul B Mahol and others), which is the reference the tests compare with. Like
//! HAP (hap.rs) the frames come from qtdemux as they are, are unpacked here on GStreamer's streaming
//! thread and go to the GPU still compressed. DXV's "DXT5" is premultiplied alpha (ffmpeg decodes it
//! as DXT4): the blit makes it straight (gfx.rs BLIT_FS `color` 4). DXV3 high quality (YCG6, YG10:
//! YCoCg 4:2:0 in BC4 / BC5) is not read yet.

use crate::hap::{TexFormat, Texture};

/// The frame header's tag (a little-endian u32 of the bytes "1TXD" etc.).
const fn tag(s: &[u8; 4]) -> u32 {
    ((s[0] as u32) << 24) | ((s[1] as u32) << 16) | ((s[2] as u32) << 8) | s[3] as u32
}
const DXT1: u32 = tag(b"DXT1");
const DXT5: u32 = tag(b"DXT5");
const YCG6: u32 = tag(b"YCG6");
const YG10: u32 = tag(b"YG10");

#[derive(Clone, Copy, Debug, PartialEq, Eq)]
enum Pack {
    /// DXV3's back references (one scheme for DXT1, one for DXT5)
    Dxv,
    Lzf,
    Raw,
}

/// A byte reader like ffmpeg's bytestream2: reads past the end give 0 (ffmpeg's decoder relies on it
/// in the last elements of a frame); `left()` for its explicit checks.
struct Rd<'a> {
    b: &'a [u8],
    p: usize,
}

impl Rd<'_> {
    fn left(&self) -> usize {
        self.b.len().saturating_sub(self.p)
    }
    fn u8(&mut self) -> u32 {
        let v = self.b.get(self.p).copied().unwrap_or(0) as u32;
        self.p = (self.p + 1).min(self.b.len());
        v
    }
    fn le16(&mut self) -> u32 {
        if self.left() < 2 {
            self.p = self.b.len();
            return 0;
        }
        let v = u16::from_le_bytes([self.b[self.p], self.b[self.p + 1]]) as u32;
        self.p += 2;
        v
    }
    fn le32(&mut self) -> u32 {
        if self.left() < 4 {
            self.p = self.b.len();
            return 0;
        }
        let v = u32::from_le_bytes(self.b[self.p..self.p + 4].try_into().unwrap());
        self.p += 4;
        v
    }
}

/// What a frame is: its texture format and how it is packed (for the slot's codec name too).
pub fn kind(frame: &[u8]) -> Result<&'static str, String> {
    let (fmt, _, _) = header(frame)?;
    let dxv3 = frame.len() >= 4 && matches!(u32::from_le_bytes(frame[..4].try_into().unwrap()), DXT1 | DXT5);
    Ok(match (fmt, dxv3) {
        (TexFormat::Dxt1, true) => "DXV3",
        (_, true) => "DXV3 Alpha",
        (TexFormat::Dxt1, false) => "DXV",
        _ => "DXV Alpha",
    })
}

/// The header: texture format, packing, the body (its size checked like ffmpeg does).
fn header(frame: &[u8]) -> Result<(TexFormat, Pack, &[u8]), String> {
    if frame.len() < 4 {
        return Err("DXV: frame too short".into());
    }
    let t = u32::from_le_bytes(frame[..4].try_into().unwrap());
    let (fmt, pack, size, head) = match t {
        DXT1 | DXT5 => {
            // the new header: tag, version major + 1, minor, raw flag, one unknown byte, the size
            if frame.len() < 12 {
                return Err("DXV: frame too short".into());
            }
            let raw = frame[6] != 0;
            let size = u32::from_le_bytes(frame[8..12].try_into().unwrap()) as usize;
            (if t == DXT1 { TexFormat::Dxt1 } else { TexFormat::Dxt5Premult }, if raw { Pack::Raw } else { Pack::Dxv }, size, 12)
        }
        YCG6 | YG10 => return Err("DXV3 high quality is not supported yet (DXV3 normal quality and the old DXV are)".into()),
        _ => {
            // the old DXV: a 24-bit size and a type byte
            let ty = t >> 24;
            let major = (ty & 0x0F) as i32 - 1;
            let pack = if ty & 0x80 != 0 { Pack::Raw } else { Pack::Lzf };
            let fmt = if ty & 0x40 != 0 {
                TexFormat::Dxt5Premult
            } else if ty & 0x20 != 0 || major == 1 {
                TexFormat::Dxt1
            } else {
                return Err(format!("DXV: unknown frame header 0x{t:08X}"));
            };
            (fmt, pack, (t & 0x00FF_FFFF) as usize, 4)
        }
    };
    let body = &frame[head..];
    if size != body.len() {
        return Err(format!("DXV: damaged frame (header says {size} bytes, there are {})", body.len()));
    }
    Ok((fmt, pack, body))
}

/// A frame of w x h into its texture (blocks of `w` x `h` rounded up to 4, rows as GL wants them).
pub fn decode(frame: &[u8], w: i32, h: i32) -> Result<Vec<Texture>, String> {
    if w <= 0 || h <= 0 || w > 16384 || h > 16384 {
        return Err(format!("DXV: frame size {w} x {h}"));
    }
    let (format, pack, body) = header(frame)?;
    // ffmpeg: the coded width is aligned to 16, the height to 4; the texture covers that
    let cw = (w as usize).div_ceil(16) * 16;
    let ch = (h as usize).div_ceil(4) * 4;
    let bb = format.block_bytes();
    let size = cw / 4 * (ch / 4) * bb;
    let mut tex = vec![0u8; size];
    match (pack, format) {
        (Pack::Raw, _) => {
            if body.len() < size {
                return Err("DXV: damaged frame (raw texture too short)".into());
            }
            tex.copy_from_slice(&body[..size]);
        }
        (Pack::Lzf, _) => lzf(body, &mut tex)?,
        (Pack::Dxv, TexFormat::Dxt1) => unpack_dxt1(body, &mut tex)?,
        (Pack::Dxv, _) => unpack_dxt5(body, &mut tex)?,
    }
    // the GL texture is w x h: its block rows have ceil(w / 4) blocks, the coded ones cw / 4
    let bw = (w as usize).div_ceil(4);
    let data = if bw == cw / 4 {
        tex
    } else {
        let row = cw / 4 * bb;
        tex.chunks(row).flat_map(|r| &r[..bw * bb]).copied().collect()
    };
    Ok(vec![Texture { format, data }])
}

fn rd32(t: &[u8], i: usize) -> [u8; 4] {
    t[4 * i..4 * i + 4].try_into().unwrap()
}

fn copy_el(t: &mut [u8], to: usize, from: usize) {
    let v = rd32(t, from);
    t[4 * to..4 * to + 4].copy_from_slice(&v);
}

fn put_el(t: &mut [u8], to: usize, v: u32) {
    t[4 * to..4 * to + 4].copy_from_slice(&v.to_le_bytes());
}

/// The 2-bit op of DXV3's back references (ffmpeg's CHECKPOINT): 0 = a new element from the input,
/// 1 = the element `x` back, 2 = (byte + 2) * x back, 3 = (le16 + 0x102) * x back. Returns (op, idx).
struct Ops {
    value: u32,
    state: u32,
}

impl Ops {
    fn next(&mut self, r: &mut Rd, x: usize, pos: usize, idx: usize) -> Result<(u32, usize), String> {
        if self.state == 0 {
            if r.left() < 4 {
                return Err("DXV: damaged frame (ops end early)".into());
            }
            self.value = r.le32();
            self.state = 16;
        }
        let op = self.value & 3;
        self.value >>= 2;
        self.state -= 1;
        let idx = match op {
            1 => x,
            2 => (r.u8() as usize + 2) * x,
            3 => (r.le16() as usize + 0x102) * x,
            _ => idx,
        };
        if op >= 2 && idx > pos {
            return Err("DXV: damaged frame (reference before the start)".into());
        }
        Ok((op, idx))
    }
}

/// DXV3 DXT1 (ffmpeg dxv_decompress_dxt1); elements are 32 bits, a block is two.
fn unpack_dxt1(body: &[u8], tex: &mut [u8]) -> Result<(), String> {
    let n = tex.len() / 4;
    let mut r = Rd { b: body, p: 0 };
    if n < 2 {
        return Err("DXV: frame too small".into());
    }
    put_el(tex, 0, r.le32());
    put_el(tex, 1, r.le32());
    let mut pos = 2;
    let mut ops = Ops { value: 0, state: 0 };
    let mut idx = 0;
    while pos + 2 <= n {
        let (op, i) = ops.next(&mut r, 2, pos, idx)?;
        idx = i;
        if op != 0 {
            copy_el(tex, pos, pos - idx);
            copy_el(tex, pos + 1, pos + 1 - idx);
            pos += 2;
        } else {
            for _ in 0..2 {
                let (op, i) = ops.next(&mut r, 2, pos, idx)?;
                idx = i;
                if op != 0 {
                    copy_el(tex, pos, pos - idx);
                } else {
                    put_el(tex, pos, r.le32());
                }
                pos += 1;
            }
        }
    }
    Ok(())
}

/// A run length of DXV3 DXT5: a byte, extended by le16s while they are 0xFFFF (`ext` = the byte that
/// starts the extension).
fn run_len(r: &mut Rd, first: u32, ext: u32) -> usize {
    let mut n = first as usize;
    if first == ext {
        loop {
            let p = r.le16();
            n += p as usize;
            if p != 0xFFFF || r.left() == 0 {
                break;
            }
        }
    }
    n
}

/// DXV3 DXT5 (ffmpeg dxv_decompress_dxt5); a block is four 32-bit elements.
fn unpack_dxt5(body: &[u8], tex: &mut [u8]) -> Result<(), String> {
    let n = tex.len() / 4;
    let mut r = Rd { b: body, p: 0 };
    if n < 4 {
        return Err("DXV: frame too small".into());
    }
    for i in 0..4 {
        put_el(tex, i, r.le32());
    }
    let mut pos = 4;
    let mut run = 0usize;
    let mut ops = Ops { value: 0, state: 0 };
    let mut idx = 0usize;
    let bad = || Err::<(), String>("DXV: damaged frame (reference outside the texture)".into());
    while pos + 2 <= n {
        if run > 0 {
            run -= 1;
            copy_el(tex, pos, pos - 4);
            copy_el(tex, pos + 1, pos + 1 - 4);
            pos += 2;
        } else {
            if r.left() < 1 {
                return Err("DXV: damaged frame (ends early)".into());
            }
            if ops.state == 0 {
                ops.value = r.le32();
                ops.state = 16;
            }
            let o = ops.value & 3;
            ops.value >>= 2;
            ops.state -= 1;
            match o {
                0 => {
                    // a long copy of whole blocks from one block back
                    let first = r.u8() + 1;
                    let mut check = run_len(&mut r, first, 256);
                    while check > 0 && pos + 4 <= n {
                        for k in 0..4 {
                            copy_el(tex, pos + k, pos + k - 4);
                        }
                        pos += 4;
                        check -= 1;
                    }
                    continue;
                }
                1 => {
                    let first = r.u8();
                    run = run_len(&mut r, first, 255);
                    copy_el(tex, pos, pos - 4);
                    copy_el(tex, pos + 1, pos + 1 - 4);
                    pos += 2;
                }
                2 => {
                    idx = 8 + 4 * r.le16() as usize;
                    if idx > pos || pos - idx + 2 > n {
                        return bad();
                    }
                    copy_el(tex, pos, pos - idx);
                    copy_el(tex, pos + 1, pos + 1 - idx);
                    pos += 2;
                }
                _ => {
                    let a = r.le32();
                    let b = r.le32();
                    put_el(tex, pos, a);
                    put_el(tex, pos + 1, b);
                    pos += 2;
                }
            }
        }
        // the second half of the block: two elements, by the ops (x = 4)
        let (o, i) = ops.next(&mut r, 4, pos, idx)?;
        idx = i;
        if pos + 2 > n {
            return Err("DXV: damaged frame (texture overrun)".into());
        }
        if o != 0 {
            if idx > pos || pos - idx + 2 > n {
                return bad();
            }
            copy_el(tex, pos, pos - idx);
            copy_el(tex, pos + 1, pos + 1 - idx);
            pos += 2;
        } else {
            for _ in 0..2 {
                let (o, i) = ops.next(&mut r, 4, pos, idx)?;
                idx = i;
                if o != 0 {
                    if idx > pos || pos - idx + 2 > n {
                        return bad();
                    }
                    copy_el(tex, pos, pos - idx);
                } else {
                    put_el(tex, pos, r.le32());
                }
                pos += 1;
            }
        }
    }
    Ok(())
}

/// LZF (the old DXV; ffmpeg ff_lzf_uncompress): literal runs and back references; what is missing
/// at the end stays 0.
fn lzf(body: &[u8], tex: &mut [u8]) -> Result<(), String> {
    let mut r = Rd { b: body, p: 0 };
    let mut len = 0usize;
    while r.left() > 2 && len < tex.len() {
        let s = r.u8() as usize;
        if s < 32 {
            let s = s + 1;
            if r.left() < s {
                return Err("DXV: damaged frame (LZF literal)".into());
            }
            let end = (len + s).min(tex.len());
            tex[len..end].copy_from_slice(&body[r.p..r.p + (end - len)]);
            r.p += s;
            len += s;
        } else {
            let mut l = 2 + (s >> 5);
            if l == 9 {
                l += r.u8() as usize;
            }
            let off = ((s & 0x1f) << 8) + 1 + r.u8() as usize;
            if off > len {
                return Err("DXV: damaged frame (LZF reference)".into());
            }
            // byte by byte: the source may overlap what is written
            for k in 0..l {
                if len + k >= tex.len() {
                    break;
                }
                tex[len + k] = tex[len + k - off];
            }
            len += l;
        }
    }
    Ok(())
}

/// ffmpeg's DXT1 / DXT5 block decoding (texturedsp.c), the reference of the tests: our unpacked
/// texture decoded with exactly its formula must give exactly ffmpeg's RGBA.
#[cfg(test)]
pub fn decode_rgba(tex: &Texture, w: usize, h: usize) -> Vec<u8> {
    let c565 = |c: u32| -> [i32; 3] {
        let r = ((c >> 11) * 255 + 16) as i32;
        let g = (((c & 0x07E0) >> 5) * 255 + 32) as i32;
        let b = ((c & 0x1F) * 255 + 16) as i32;
        [(r / 32 + r) / 32, (g / 64 + g) / 64, (b / 32 + b) / 32]
    };
    let bb = tex.format.block_bytes();
    let bw = w.div_ceil(4);
    let mut out = vec![0u8; w * h * 4];
    for by in 0..h.div_ceil(4) {
        for bx in 0..bw {
            let b = &tex.data[(by * bw + bx) * bb..][..bb];
            let cb = if bb == 16 { &b[8..] } else { b };
            let (c0, c1) = (u16::from_le_bytes([cb[0], cb[1]]) as u32, u16::from_le_bytes([cb[2], cb[3]]) as u32);
            let code = u32::from_le_bytes(cb[4..8].try_into().unwrap());
            let (p0, p1) = (c565(c0), c565(c1));
            let four = bb == 16 || c0 > c1;
            let col = |i: u32| -> [i32; 3] {
                match i {
                    0 => p0,
                    1 => p1,
                    2 if four => [(2 * p0[0] + p1[0]) / 3, (2 * p0[1] + p1[1]) / 3, (2 * p0[2] + p1[2]) / 3],
                    3 if four => [(2 * p1[0] + p0[0]) / 3, (2 * p1[1] + p0[1]) / 3, (2 * p1[2] + p0[2]) / 3],
                    2 => [(p0[0] + p1[0]) / 2, (p0[1] + p1[1]) / 2, (p0[2] + p1[2]) / 2],
                    _ => [0, 0, 0],
                }
            };
            let mut alpha = [255u8; 16];
            if bb == 16 {
                let (a0, a1) = (b[0] as i32, b[1] as i32);
                let bits = u64::from_le_bytes([b[2], b[3], b[4], b[5], b[6], b[7], 0, 0]);
                for (i, a) in alpha.iter_mut().enumerate() {
                    let code = ((bits >> (3 * i)) & 7) as i32;
                    *a = match code {
                        0 => a0,
                        1 => a1,
                        _ if a0 > a1 => ((8 - code) * a0 + (code - 1) * a1) / 7,
                        6 => 0,
                        7 => 255,
                        _ => ((6 - code) * a0 + (code - 1) * a1) / 5,
                    } as u8;
                }
            }
            for i in 0..16 {
                let (x, y) = (bx * 4 + i % 4, by * 4 + i / 4);
                if x >= w || y >= h {
                    continue;
                }
                let c = col((code >> (2 * i)) & 3);
                let a = alpha[i] as i32;
                let mut px = [c[0] as u8, c[1] as u8, c[2] as u8, a as u8];
                if bb == 16 && a > 0 {
                    // DXT4: premultiplied to straight, as ffmpeg does
                    for k in 0..3 {
                        px[k] = (c[k] * 255 / a).min(255) as u8;
                    }
                }
                out[(y * w + x) * 4..][..4].copy_from_slice(&px);
            }
        }
    }
    out
}

#[cfg(test)]
mod tests {
    use super::*;

    /// a DXV3 DXT1 frame: the new header around a body
    fn frame(t: &[u8; 4], raw: bool, body: &[u8]) -> Vec<u8> {
        let mut f = vec![t[3], t[2], t[1], t[0], 4, 0, raw as u8, 0];
        f.extend((body.len() as u32).to_le_bytes());
        f.extend(body);
        f
    }

    #[test]
    fn header_tags() {
        assert_eq!(&DXT1.to_le_bytes(), b"1TXD");
        let f = frame(b"DXT1", true, &[7; 16 * 4 / 2 * 4]);
        assert_eq!(kind(&f).unwrap(), "DXV3");
        // wrong size in the header
        let mut g = f.clone();
        g.pop();
        assert!(decode(&g, 16, 4).is_err());
    }

    #[test]
    fn raw_dxt1_and_rows() {
        // 16 x 4 coded: 4 blocks of 8 bytes; a 13 x 4 frame uses the first 4 blocks too (ceil(13/4) = 4)
        let body: Vec<u8> = (0..32).collect();
        let t = decode(&frame(b"DXT1", true, &body), 16, 4).unwrap();
        assert_eq!(t[0].data, body);
        // 20 x 4: coded 32 wide (8 blocks), the texture keeps 5 per row
        let body: Vec<u8> = (0..64).collect();
        let t = decode(&frame(b"DXT1", true, &body), 20, 4).unwrap();
        assert_eq!(t[0].data, body[..40].to_vec());
    }

    #[test]
    fn dxt1_back_references() {
        // two elements, then ops: 0 0 0 (a block from the input), 1 (copy the block before)
        let mut body = vec![];
        body.extend(1u32.to_le_bytes());
        body.extend(2u32.to_le_bytes());
        // ops word: op0=0 (block from input), op1=0, op2=0 -> two new elements; then op3=1, op4=1 ->
        // the block before, twice
        let ops: u32 = 0b01_01_00_00_00;
        body.extend(ops.to_le_bytes());
        body.extend(3u32.to_le_bytes());
        body.extend(4u32.to_le_bytes());
        let t = decode(&frame(b"DXT1", false, &body), 16, 4).unwrap();
        let el: Vec<u32> = t[0].data.chunks(4).map(|c| u32::from_le_bytes(c.try_into().unwrap())).collect();
        assert_eq!(el, vec![1, 2, 3, 4, 3, 4, 3, 4]);
        // a frame of 16 x 8 needs more ops than there are: an error, as in ffmpeg
        assert!(decode(&frame(b"DXT1", false, &body), 16, 8).is_err());
    }

    #[test]
    fn lzf_old_dxv() {
        // old header: type 0x02 | 0x20 (DXT1, LZF), 24-bit size; a literal of 8 bytes, then a back
        // reference of 24 bytes 8 back (length code 7: 9 + the next byte; offset 1 + 7)
        let body = vec![7u8, 1, 2, 3, 4, 5, 6, 7, 8, 7 << 5, 15, 7];
        let mut f = ((0x22u32 << 24) | body.len() as u32).to_le_bytes().to_vec();
        f.extend(&body);
        assert_eq!(kind(&f).unwrap(), "DXV");
        let t = decode(&f, 16, 4).unwrap();
        let want: Vec<u8> = (0..32).map(|i| (i % 8 + 1) as u8).collect();
        assert_eq!(t[0].data, want);
    }

    #[test]
    fn high_quality_is_named() {
        let Err(e) = decode(&frame(b"YCG6", false, &[0; 8]), 16, 4) else { panic!("HQ decoded") };
        assert!(e.contains("high quality"), "{e}");
    }

    /// Damaged frames are errors or garbage pictures, never a panic or a hang.
    #[test]
    fn damaged_frames_never_panic() {
        let mut seed = 0x1234_5678u32;
        let mut rnd = || {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            seed
        };
        for t in [b"DXT1", b"DXT5"] {
            for _ in 0..3000 {
                let len = (rnd() % 600) as usize;
                let body: Vec<u8> = (0..len).map(|_| rnd() as u8).collect();
                let _ = decode(&frame(t, rnd() % 4 == 0, &body), 64, 32);
            }
        }
        for _ in 0..3000 {
            let len = (rnd() % 600) as usize;
            let body: Vec<u8> = (0..len).map(|_| rnd() as u8).collect();
            let ty = [0x22u32, 0x62, 0xA2, 0xE2][(rnd() % 4) as usize];
            let mut f = ((ty << 24) | len as u32).to_le_bytes().to_vec();
            f.extend(&body);
            let _ = decode(&f, 64, 32);
        }
    }

    /// Against ffmpeg's decoder: every frame of the .mov files in VIDEOPING_DXV_FILES (a folder, e.g.
    /// ffmpeg's test files from fate-suite.ffmpeg.org/dxv/ and longer clips) must decode bit-exactly
    /// like `ffmpeg -pix_fmt rgba`. Needs ffmpeg 7.0 or newer (VIDEOPING_FFMPEG_DIR, see below); run:
    /// cargo test dxv_matches_ffmpeg -- --ignored
    #[test]
    #[ignore]
    fn dxv_matches_ffmpeg() {
        let dir = std::env::var("VIDEOPING_DXV_FILES").expect("VIDEOPING_DXV_FILES=<folder of DXV .mov files>");
        // ffmpeg before 7.0 decodes DXV wrongly (DXT5 copies at 8 + n instead of 8 + 4n, and its DXT5 not
        // as premultiplied): it is no reference. VIDEOPING_FFMPEG_DIR = the folder of a newer ffmpeg / ffprobe
        let bin = |name: &str| std::env::var("VIDEOPING_FFMPEG_DIR").map(|d| std::path::Path::new(&d).join(name)).unwrap_or_else(|_| name.into());
        let ver = std::process::Command::new(bin("ffmpeg")).arg("-version").output().expect("ffmpeg");
        let ver = String::from_utf8_lossy(&ver.stdout).split_whitespace().nth(2).unwrap_or("").to_string();
        let major: u32 = ver.trim_start_matches('n').split('.').next().and_then(|m| m.parse().ok()).unwrap_or(0);
        assert!(major >= 7, "ffmpeg {ver} decodes DXV wrongly (fixed in 7.0): set VIDEOPING_FFMPEG_DIR to a newer one");
        let mut files: Vec<_> = std::fs::read_dir(&dir).unwrap().flatten().map(|e| e.path()).filter(|p| p.extension().is_some_and(|e| e == "mov")).collect();
        files.sort();
        let mut checked = 0;
        for f in files {
            let probe = std::process::Command::new(bin("ffprobe"))
                .args(["-v", "error", "-select_streams", "v:0", "-show_entries", "stream=width,height,codec_tag_string", "-of", "csv=p=0"])
                .arg(&f)
                .output()
                .unwrap();
            let p = String::from_utf8_lossy(&probe.stdout).trim().to_string();
            let v: Vec<&str> = p.split(',').collect();
            // ffprobe prints them in its own order: codec_tag_string, width, height
            if v.len() < 3 || !v[0].starts_with("DXD") {
                continue;
            }
            let (w, h): (usize, usize) = (v[1].parse().unwrap(), v[2].parse().unwrap());
            // the packets as they are (ffmpeg's demuxer = qtdemux's)
            let pk = std::process::Command::new(bin("ffmpeg")).args(["-v", "error", "-i"]).arg(&f).args(["-map", "0:v:0", "-c", "copy", "-f", "data", "-"]).output().unwrap();
            let sizes = std::process::Command::new(bin("ffprobe"))
                .args(["-v", "error", "-select_streams", "v:0", "-show_entries", "packet=size", "-of", "csv=p=0"])
                .arg(&f)
                .output()
                .unwrap();
            let sizes: Vec<usize> = String::from_utf8_lossy(&sizes.stdout).lines().filter_map(|l| l.trim().trim_end_matches(',').parse().ok()).collect();
            let fsz = w * h * 4;
            match kind(&pk.stdout[..sizes.first().copied().unwrap_or(0).min(pk.stdout.len())]) {
                Ok(k) => eprintln!("{}: {w} x {h}, {} frames, {k}", f.display(), sizes.len()),
                Err(e) => {
                    eprintln!("{}: skipped ({e})", f.display());
                    continue;
                }
            }
            // ffmpeg's frames one at a time (4K: 33 MB each, a whole clip would not fit in memory)
            let mut child = std::process::Command::new(bin("ffmpeg"))
                .args(["-v", "error", "-i"])
                .arg(&f)
                .args(["-map", "0:v:0", "-f", "rawvideo", "-pix_fmt", "rgba", "-"])
                .stdout(std::process::Stdio::piped())
                .spawn()
                .unwrap();
            let mut out = child.stdout.take().unwrap();
            let mut theirs = vec![0u8; fsz];
            let mut at = 0;
            let mut worst = 0usize;
            for (i, s) in sizes.iter().enumerate() {
                let pkt = &pk.stdout[at..at + s];
                at += s;
                let t = decode(pkt, w as i32, h as i32).unwrap_or_else(|e| panic!("{} frame {i}: {e}", f.display()));
                let ours = decode_rgba(&t[0], w, h);
                use std::io::Read;
                out.read_exact(&mut theirs).unwrap_or_else(|e| panic!("{} frame {i}: ffmpeg gave no frame ({e})", f.display()));
                let theirs = &theirs[..];
                let diff = ours.iter().zip(theirs).filter(|(a, b)| a != b).count();
                if diff > 0 {
                    // where: per channel (R G B A) and the largest difference
                    let mut ch = [0usize; 4];
                    let mut maxd = [0i32; 4];
                    for (k, (a, b)) in ours.iter().zip(theirs).enumerate() {
                        if a != b {
                            ch[k % 4] += 1;
                            maxd[k % 4] = maxd[k % 4].max((*a as i32 - *b as i32).abs());
                        }
                    }
                    eprintln!("{} frame {i}: differs in R G B A {ch:?}, at most {maxd:?}", f.display());
                }
                worst = worst.max(diff);
                assert_eq!(diff, 0, "{} frame {i}: {diff} bytes differ from ffmpeg", f.display());
            }
            assert_eq!(at, pk.stdout.len(), "{}: packet sizes", f.display());
            let _ = child.wait();
            checked += 1;
        }
        assert!(checked > 0, "no DXV files in {dir}");
    }
}
