//! HAP frames (Vidvox, github.com/Vidvox/hap): the texture of a frame as DXT / BC blocks, packed with
//! snappy (or not), in sections. GStreamer's qtdemux hands the frames over as they are in the .mov
//! (playbin links them straight to our appsink, no decoder), they are unpacked here on the streaming
//! thread and go to the GPU still compressed (gfx.rs `UploadTex::upload_compressed`): the GPU decodes
//! the blocks itself, so a HAP clip costs almost no CPU. HAP Q's YCoCg is converted in the blit
//! into the source (gfx.rs BLIT_FS `color`).

/// The texture formats of HAP; the one of a frame is in its section type (the low 4 bits).
#[derive(Clone, Copy, Debug, PartialEq, Eq)]
pub enum TexFormat {
    /// HAP: RGB, 8 bytes per 4x4 block
    Dxt1,
    /// HAP Alpha: RGBA, 16 bytes per block
    Dxt5,
    /// HAP Q: scaled YCoCg in DXT5, 16 bytes per block (needs a color conversion after the GPU decode)
    YCoCgDxt5,
    /// the alpha plane of HAP Q Alpha (RGTC1 / BC4), 8 bytes per block
    Alpha,
    /// HAP R: BC7, 16 bytes per block
    Bc7,
    /// DXV's DXT5 (dxv.rs): premultiplied alpha, 16 bytes per block (made straight after the GPU decode)
    Dxt5Premult,
}

impl TexFormat {
    fn from_type(t: u8) -> Option<TexFormat> {
        Some(match t & 0x0F {
            0x0B => TexFormat::Dxt1,
            0x0E => TexFormat::Dxt5,
            0x0F => TexFormat::YCoCgDxt5,
            0x01 => TexFormat::Alpha,
            0x0C => TexFormat::Bc7,
            _ => return None,
        })
    }
    /// Bytes per 4x4 block.
    pub fn block_bytes(self) -> usize {
        match self {
            TexFormat::Dxt1 | TexFormat::Alpha => 8,
            _ => 16,
        }
    }
    /// The bytes of a w x h texture (rounded up to whole blocks).
    pub fn size(self, w: i32, h: i32) -> usize {
        let bw = (w.max(0) as usize).div_ceil(4);
        let bh = (h.max(0) as usize).div_ceil(4);
        bw * bh * self.block_bytes()
    }
    pub fn name(self) -> &'static str {
        match self {
            TexFormat::Dxt1 => "HAP",
            TexFormat::Dxt5 => "HAP Alpha",
            TexFormat::YCoCgDxt5 => "HAP Q",
            TexFormat::Alpha => "HAP Alpha Only",
            TexFormat::Bc7 => "HAP R",
            TexFormat::Dxt5Premult => "DXV Alpha",
        }
    }
}

/// One texture of a frame (HAP Q Alpha has two: color and alpha).
pub struct Texture {
    pub format: TexFormat,
    pub data: Vec<u8>,
}

/// A section: its type and its body. The header is 4 bytes (3 bytes size, little endian, 1 byte type),
/// or 8 when those 3 bytes are 0 (then a 4 byte size follows).
fn section(b: &[u8]) -> Result<(u8, &[u8], &[u8]), String> {
    if b.len() < 4 {
        return Err("HAP: section header cut off".into());
    }
    let size24 = b[0] as usize | (b[1] as usize) << 8 | (b[2] as usize) << 16;
    let ty = b[3];
    let (size, head): (usize, usize) = if size24 == 0 {
        if b.len() < 8 {
            return Err("HAP: section header cut off".into());
        }
        (u32::from_le_bytes([b[4], b[5], b[6], b[7]]) as usize, 8)
    } else {
        (size24, 4)
    };
    let end = head.checked_add(size).filter(|&e| e <= b.len()).ok_or("HAP: section longer than the frame")?;
    Ok((ty, &b[head..end], &b[end..]))
}

/// Unpack a frame into its textures (w, h: the size from the caps, to check the data).
pub fn decode(frame: &[u8], w: i32, h: i32) -> Result<Vec<Texture>, String> {
    let (ty, body, _) = section(frame)?;
    if ty == 0x0D {
        // several textures (HAP Q Alpha): one section each
        let mut out = vec![];
        let mut rest = body;
        while !rest.is_empty() {
            let (t, b, r) = section(rest)?;
            out.push(texture(t, b, w, h)?);
            rest = r;
        }
        if out.is_empty() {
            return Err("HAP: no texture in the frame".into());
        }
        return Ok(out);
    }
    Ok(vec![texture(ty, body, w, h)?])
}

fn texture(ty: u8, body: &[u8], w: i32, h: i32) -> Result<Texture, String> {
    let format = TexFormat::from_type(ty).ok_or_else(|| format!("HAP: unknown texture format 0x{ty:02X}"))?;
    let want = format.size(w, h);
    let data = match ty >> 4 {
        0x0A => body.to_vec(),
        0x0B => snappy(body, want)?,
        0x0C => chunked(body, want)?,
        c => return Err(format!("HAP: unknown compressor 0x{c:X}")),
    };
    if data.len() < want {
        return Err(format!("HAP: {} bytes, a {w}x{h} {} frame needs {want}", data.len(), format.name()));
    }
    Ok(Texture { format, data })
}

fn snappy(b: &[u8], want: usize) -> Result<Vec<u8>, String> {
    let n = snap::raw::decompress_len(b).map_err(|e| format!("HAP: snappy: {e}"))?;
    // a damaged length must not allocate gigabytes: at most a little more than the texture
    if n > want + 4096 {
        return Err(format!("HAP: snappy length {n} for a texture of {want} bytes"));
    }
    snap::raw::Decoder::new().decompress_vec(b).map_err(|e| format!("HAP: snappy: {e}"))
}

/// "Complex" frames: a decode instructions section (how each chunk is packed, its size and offset),
/// then the chunks; unpacked they follow each other. Several chunks are unpacked on several threads.
fn chunked(body: &[u8], want: usize) -> Result<Vec<u8>, String> {
    let (ty, instr, data) = section(body)?;
    if ty != 0x01 {
        return Err(format!("HAP: decode instructions expected, section 0x{ty:02X}"));
    }
    let (mut comp, mut sizes, mut offsets): (Vec<u8>, Vec<usize>, Option<Vec<usize>>) = (vec![], vec![], None);
    let mut rest = instr;
    let u32s = |b: &[u8]| b.chunks_exact(4).map(|c| u32::from_le_bytes([c[0], c[1], c[2], c[3]]) as usize).collect::<Vec<_>>();
    while !rest.is_empty() {
        let (t, b, r) = section(rest)?;
        match t {
            0x02 => comp = b.to_vec(),
            0x03 => sizes = u32s(b),
            0x04 => offsets = Some(u32s(b)),
            _ => {} // unknown instructions are skipped (the spec allows new ones)
        }
        rest = r;
    }
    if comp.is_empty() || comp.len() != sizes.len() || offsets.as_ref().is_some_and(|o| o.len() != sizes.len()) {
        return Err("HAP: decode instructions do not match".into());
    }
    let offsets = offsets.unwrap_or_else(|| {
        sizes.iter().scan(0, |o, s| {
            let here = *o;
            *o += s;
            Some(here)
        }).collect()
    });
    let mut parts: Vec<&[u8]> = vec![];
    for (&o, &s) in offsets.iter().zip(&sizes) {
        parts.push(o.checked_add(s).and_then(|e| data.get(o..e)).ok_or("HAP: chunk outside the frame")?);
    }
    let unpack = |i: usize| -> Result<Vec<u8>, String> {
        match comp[i] {
            0x0A => Ok(parts[i].to_vec()),
            0x0B => snappy(parts[i], want),
            c => Err(format!("HAP: unknown chunk compressor 0x{c:02X}")),
        }
    };
    let out: Vec<Result<Vec<u8>, String>> = if parts.len() == 1 {
        vec![unpack(0)]
    } else {
        std::thread::scope(|s| {
            let hs: Vec<_> = (0..parts.len()).map(|i| s.spawn(move || unpack(i))).collect();
            hs.into_iter().map(|h| h.join().unwrap_or_else(|_| Err("HAP: chunk thread".into()))).collect()
        })
    };
    let mut tex = Vec::with_capacity(want);
    for p in out {
        tex.extend_from_slice(&p?);
        if tex.len() > want + 4096 {
            return Err("HAP: chunks longer than the texture".into());
        }
    }
    Ok(tex)
}

#[cfg(test)]
mod tests {
    use super::*;

    fn head(ty: u8, len: usize, long: bool) -> Vec<u8> {
        if long || len >= 1 << 24 {
            let mut v = vec![0, 0, 0, ty];
            v.extend_from_slice(&(len as u32).to_le_bytes());
            v
        } else {
            vec![len as u8, (len >> 8) as u8, (len >> 16) as u8, ty]
        }
    }
    fn sec(ty: u8, body: &[u8], long: bool) -> Vec<u8> {
        let mut v = head(ty, body.len(), long);
        v.extend_from_slice(body);
        v
    }
    fn blocks(n: usize) -> Vec<u8> {
        (0..n).map(|i| (i * 7 % 251) as u8).collect()
    }

    #[test]
    fn plain_and_snappy() {
        let tex = blocks(TexFormat::Dxt1.size(64, 32));
        let f = decode(&sec(0xAB, &tex, false), 64, 32).unwrap();
        assert_eq!((f.len(), f[0].format), (1, TexFormat::Dxt1));
        assert_eq!(f[0].data, tex);
        let packed = snap::raw::Encoder::new().compress_vec(&tex).unwrap();
        // the 8 byte header (as ffmpeg writes it) and the 4 byte one
        for long in [true, false] {
            let f = decode(&sec(0xBE, &packed, long), 32, 32).unwrap();
            assert_eq!(f[0].format, TexFormat::Dxt5);
            assert_eq!(f[0].data, tex);
        }
    }

    #[test]
    fn chunks() {
        let tex = blocks(TexFormat::Dxt5.size(64, 64));
        let (a, b) = tex.split_at(1000);
        let pa = snap::raw::Encoder::new().compress_vec(a).unwrap();
        let mut instr = sec(0x02, &[0x0B, 0x0A], false);
        let sizes: Vec<u8> = [pa.len() as u32, b.len() as u32].iter().flat_map(|s| s.to_le_bytes()).collect();
        instr.extend(sec(0x03, &sizes, false));
        let mut body = sec(0x01, &instr, false);
        body.extend_from_slice(&pa);
        body.extend_from_slice(b);
        let f = decode(&sec(0xCE, &body, true), 64, 64).unwrap();
        assert_eq!(f[0].data, tex);
    }

    #[test]
    fn q_alpha_two_textures() {
        let c = blocks(TexFormat::YCoCgDxt5.size(16, 16));
        let a = blocks(TexFormat::Alpha.size(16, 16));
        let mut body = sec(0xAF, &c, false);
        body.extend(sec(0xA1, &a, false));
        let f = decode(&sec(0x0D, &body, false), 16, 16).unwrap();
        assert_eq!(f.iter().map(|t| t.format).collect::<Vec<_>>(), [TexFormat::YCoCgDxt5, TexFormat::Alpha]);
    }

    #[test]
    fn broken_frames_are_errors() {
        let tex = blocks(TexFormat::Dxt1.size(64, 32));
        // too short for the size, cut off, a size past the end, unknown format, a lying snappy length
        assert!(decode(&sec(0xAB, &tex[..100], false), 64, 32).is_err());
        assert!(decode(&[1, 2], 4, 4).is_err());
        assert!(decode(&head(0xAB, 999_999, false), 4, 4).is_err());
        assert!(decode(&sec(0xA7, &tex, false), 64, 32).is_err());
        assert!(decode(&sec(0xBB, &[0xFF, 0xFF, 0xFF, 0xFF, 0x0F], false), 64, 32).is_err());
    }
}
