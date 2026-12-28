//! Small OpenGL helpers on top of glow: render targets, programs, fullscreen quad
//! and the built-in shaders (blit, mix, master).
//!
//! `unsafe` here: glow marks every OpenGL call unsafe (Rust cannot check the driver). Plain state calls
//! (bind, uniforms, draw, delete) on objects we created are fine as they are; blocks that hand GL a
//! pointer or a size say why that is right in a `SAFETY:` comment.

use glow::HasContext;
use std::collections::HashMap;

pub type Gl = glow::Context;

/// Texture + framebuffer.
pub struct Target {
    pub tex: glow::Texture,
    pub fbo: glow::Framebuffer,
    pub w: i32,
    pub h: i32,
}

impl Target {
    pub fn new(gl: &Gl, w: i32, h: i32) -> Target {
        Target::with_format(gl, w, h, glow::RGBA8, glow::RGBA)
    }

    /// One byte per pixel (recording: NV12 planes).
    pub fn new_r8(gl: &Gl, w: i32, h: i32) -> Target {
        Target::with_format(gl, w, h, glow::R8, glow::RED)
    }

    /// One DXT block per pixel (recording in HAP): 8 bytes (RG32UI, DXT1) or 16 (RGBA32UI, DXT5).
    pub fn new_blocks(gl: &Gl, w: i32, h: i32, sixteen: bool) -> Target {
        let (internal, format) = if sixteen { (glow::RGBA32UI, glow::RGBA_INTEGER) } else { (glow::RG32UI, glow::RG_INTEGER) };
        Target::with_type(gl, w, h, internal, format, glow::UNSIGNED_INT)
    }

    fn with_format(gl: &Gl, w: i32, h: i32, internal: u32, format: u32) -> Target {
        Target::with_type(gl, w, h, internal, format, glow::UNSIGNED_BYTE)
    }

    fn with_type(gl: &Gl, w: i32, h: i32, internal: u32, format: u32, ty: u32) -> Target {
        unsafe {
            let tex = gl.create_texture().expect("texture");
            gl.bind_texture(glow::TEXTURE_2D, Some(tex));
            gl.tex_image_2d(
                glow::TEXTURE_2D,
                0,
                internal as i32,
                w,
                h,
                0,
                format,
                ty,
                glow::PixelUnpackData::Slice(None),
            );
            // integer textures (DXT blocks) cannot be filtered
            let filter = if ty == glow::UNSIGNED_INT { glow::NEAREST } else { glow::LINEAR } as i32;
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_MIN_FILTER, filter);
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_MAG_FILTER, filter);
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_WRAP_S, glow::CLAMP_TO_EDGE as i32);
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_WRAP_T, glow::CLAMP_TO_EDGE as i32);
            let fbo = gl.create_framebuffer().expect("fbo");
            gl.bind_framebuffer(glow::FRAMEBUFFER, Some(fbo));
            gl.framebuffer_texture_2d(glow::FRAMEBUFFER, glow::COLOR_ATTACHMENT0, glow::TEXTURE_2D, Some(tex), 0);
            if ty != glow::UNSIGNED_INT {
                gl.clear_color(0.0, 0.0, 0.0, 1.0);
                gl.clear(glow::COLOR_BUFFER_BIT);
            }
            gl.bind_framebuffer(glow::FRAMEBUFFER, None);
            Target { tex, fbo, w, h }
        }
    }

    pub fn bind(&self, gl: &Gl) {
        unsafe {
            gl.bind_framebuffer(glow::FRAMEBUFFER, Some(self.fbo));
            gl.viewport(0, 0, self.w, self.h);
        }
    }

    pub fn clear(&self, gl: &Gl) {
        self.bind(gl);
        unsafe {
            gl.clear_color(0.0, 0.0, 0.0, 1.0);
            gl.clear(glow::COLOR_BUFFER_BIT);
        }
    }

    pub fn delete(&self, gl: &Gl) {
        unsafe {
            gl.delete_framebuffer(self.fbo);
            gl.delete_texture(self.tex);
        }
    }
}

/// Plain texture for CPU uploads (video frames).
pub struct UploadTex {
    pub tex: glow::Texture,
    pub w: i32,
    pub h: i32,
    /// the texture's internal format: RGBA8, or a compressed one (HAP)
    fmt: u32,
    /// what the texture holds: RGBA, or HAP Q's scaled YCoCg (the blit converts it)
    pub color: ColorKind,
    /// HAP Q Alpha: the alpha plane (BC4), made with the first such frame
    pub alpha: Option<glow::Texture>,
    alpha_size: (i32, i32),
}

/// What an uploaded texture holds, for the blit into the source.
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum ColorKind {
    Rgba = 0,
    /// HAP Q: scaled YCoCg in DXT5 (alpha 1)
    YCoCg = 1,
    /// HAP Q Alpha: scaled YCoCg plus the alpha plane in a second texture
    YCoCgAlpha = 2,
    /// alpha-only HAP (a matte, BC4): shown as grey, white = opaque (for luma key)
    Gray = 3,
    /// DXV's DXT5: premultiplied alpha, made straight
    Premult = 4,
}

/// Whether `len` bytes hold an RGBA frame of w x h with `stride` bytes per row (the last row needs
/// only w * 4). The stride has to be a whole number of pixels (GL's UNPACK_ROW_LENGTH is in pixels).
pub fn upload_fits(w: i32, h: i32, stride: i32, len: usize) -> bool {
    if w <= 0 || h <= 0 || stride < w.saturating_mul(4) || stride % 4 != 0 {
        return false;
    }
    let need = (stride as usize).checked_mul(h as usize - 1).and_then(|n| n.checked_add(w as usize * 4));
    need.is_some_and(|n| len >= n)
}

impl UploadTex {
    pub fn new(gl: &Gl) -> Self {
        unsafe {
            let tex = gl.create_texture().expect("texture");
            gl.bind_texture(glow::TEXTURE_2D, Some(tex));
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_MIN_FILTER, glow::LINEAR as i32);
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_MAG_FILTER, glow::LINEAR as i32);
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_WRAP_S, glow::CLAMP_TO_EDGE as i32);
            gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_WRAP_T, glow::CLAMP_TO_EDGE as i32);
            UploadTex { tex, w: 0, h: 0, fmt: glow::RGBA8, color: ColorKind::Rgba, alpha: None, alpha_size: (0, 0) }
        }
    }

    /// Upload RGBA rows (stride in bytes). A frame whose data is shorter than w, h and stride say is
    /// skipped (the driver would read past its end); returns whether it was uploaded.
    pub fn upload(&mut self, gl: &Gl, w: i32, h: i32, stride: i32, data: &[u8]) -> bool {
        if !upload_fits(w, h, stride, data.len()) {
            static WARNED: std::sync::atomic::AtomicBool = std::sync::atomic::AtomicBool::new(false);
            if !WARNED.swap(true, std::sync::atomic::Ordering::Relaxed) {
                eprintln!("upload: frame skipped, {} bytes do not fit {w}x{h} with stride {stride}", data.len());
            }
            return false;
        }
        // SAFETY: upload_fits checked that `data` holds every row GL reads (stride per row, w * 4 in the
        // last one); the texture is ours and bound here.
        unsafe {
            gl.bind_texture(glow::TEXTURE_2D, Some(self.tex));
            gl.pixel_store_i32(glow::UNPACK_ROW_LENGTH, stride / 4);
            gl.pixel_store_i32(glow::UNPACK_ALIGNMENT, 4);
            self.color = ColorKind::Rgba;
            if w != self.w || h != self.h || self.fmt != glow::RGBA8 {
                self.fmt = glow::RGBA8;
                gl.tex_image_2d(
                    glow::TEXTURE_2D,
                    0,
                    glow::RGBA8 as i32,
                    w,
                    h,
                    0,
                    glow::RGBA,
                    glow::UNSIGNED_BYTE,
                    glow::PixelUnpackData::Slice(Some(data)),
                );
                self.w = w;
                self.h = h;
            } else {
                gl.tex_sub_image_2d(
                    glow::TEXTURE_2D,
                    0,
                    0,
                    0,
                    w,
                    h,
                    glow::RGBA,
                    glow::UNSIGNED_BYTE,
                    glow::PixelUnpackData::Slice(Some(data)),
                );
            }
            gl.pixel_store_i32(glow::UNPACK_ROW_LENGTH, 0);
        }
        true
    }

    /// Upload a HAP frame as it is (DXT1 / DXT5 blocks, HAP Q Alpha's BC4 alpha plane into a second
    /// texture): the GPU decodes the blocks when sampling. Returns whether it was uploaded (a format
    /// this path does not take, or too few bytes: skipped).
    pub fn upload_compressed(&mut self, gl: &Gl, w: i32, h: i32, planes: &[crate::hap::Texture]) -> bool {
        use crate::hap::TexFormat;
        let alpha_only = planes.len() == 1 && planes[0].format == TexFormat::Alpha;
        let Some(c) = planes.iter().find(|t| alpha_only || t.format != TexFormat::Alpha) else { return false };
        let a = planes.iter().find(|t| !alpha_only && t.format == TexFormat::Alpha);
        let (fmt, color) = match (c.format, a.is_some()) {
            (TexFormat::Alpha, false) => (glow::COMPRESSED_RED_RGTC1, ColorKind::Gray),
            (TexFormat::Dxt1, false) => (glow::COMPRESSED_RGB_S3TC_DXT1_EXT, ColorKind::Rgba),
            (TexFormat::Dxt5, false) => (glow::COMPRESSED_RGBA_S3TC_DXT5_EXT, ColorKind::Rgba),
            (TexFormat::Dxt5Premult, false) => (glow::COMPRESSED_RGBA_S3TC_DXT5_EXT, ColorKind::Premult),
            (TexFormat::YCoCgDxt5, false) => (glow::COMPRESSED_RGBA_S3TC_DXT5_EXT, ColorKind::YCoCg),
            (TexFormat::YCoCgDxt5, true) => (glow::COMPRESSED_RGBA_S3TC_DXT5_EXT, ColorKind::YCoCgAlpha),
            _ => return false,
        };
        if w <= 0 || h <= 0 || c.data.len() < c.format.size(w, h) || a.is_some_and(|a| a.data.len() < a.format.size(w, h)) {
            return false;
        }
        let tex = self.tex;
        let same = w == self.w && h == self.h && self.fmt == fmt;
        compressed(gl, tex, w, h, fmt, &c.data[..c.format.size(w, h)], same);
        if let Some(a) = a {
            let at = *self.alpha.get_or_insert_with(|| new_tex(gl));
            let same = self.alpha_size == (w, h);
            compressed(gl, at, w, h, glow::COMPRESSED_RED_RGTC1, &a.data[..a.format.size(w, h)], same);
            self.alpha_size = (w, h);
        }
        self.w = w;
        self.h = h;
        self.fmt = fmt;
        self.color = color;
        true
    }

    pub fn delete(&self, gl: &Gl) {
        unsafe {
            gl.delete_texture(self.tex);
            if let Some(a) = self.alpha {
                gl.delete_texture(a);
            }
        }
    }
}

fn new_tex(gl: &Gl) -> glow::Texture {
    unsafe {
        let tex = gl.create_texture().expect("texture");
        gl.bind_texture(glow::TEXTURE_2D, Some(tex));
        gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_MIN_FILTER, glow::LINEAR as i32);
        gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_MAG_FILTER, glow::LINEAR as i32);
        gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_WRAP_S, glow::CLAMP_TO_EDGE as i32);
        gl.tex_parameter_i32(glow::TEXTURE_2D, glow::TEXTURE_WRAP_T, glow::CLAMP_TO_EDGE as i32);
        tex
    }
}

/// Compressed blocks into a texture: allocated anew unless it already has this size and format.
fn compressed(gl: &Gl, tex: glow::Texture, w: i32, h: i32, fmt: u32, data: &[u8], same: bool) {
    // SAFETY: the callers pass exactly the block data of a w x h texture in `fmt`; the texture is ours.
    unsafe {
        gl.bind_texture(glow::TEXTURE_2D, Some(tex));
        gl.pixel_store_i32(glow::UNPACK_ALIGNMENT, 1);
        if same {
            gl.compressed_tex_sub_image_2d(glow::TEXTURE_2D, 0, 0, 0, w, h, fmt, glow::CompressedPixelUnpackData::Slice(data));
        } else {
            gl.compressed_tex_image_2d(glow::TEXTURE_2D, 0, fmt as i32, w, h, 0, data.len() as i32, data);
        }
        gl.pixel_store_i32(glow::UNPACK_ALIGNMENT, 4);
    }
}

pub struct Program {
    pub prog: glow::Program,
    uniforms: HashMap<String, Option<glow::UniformLocation>>,
}

impl Program {
    pub fn new(gl: &Gl, vs: &str, fs: &str) -> Result<Program, String> {
        unsafe {
            let prog = gl.create_program()?;
            let mut shaders = vec![];
            for (ty, src) in [(glow::VERTEX_SHADER, vs), (glow::FRAGMENT_SHADER, fs)] {
                let sh = gl.create_shader(ty)?;
                gl.shader_source(sh, src);
                gl.compile_shader(sh);
                if !gl.get_shader_compile_status(sh) {
                    let log = gl.get_shader_info_log(sh);
                    gl.delete_shader(sh);
                    for s in shaders {
                        gl.delete_shader(s);
                    }
                    gl.delete_program(prog);
                    let kind = if ty == glow::VERTEX_SHADER { "vertex" } else { "fragment" };
                    return Err(format!("{kind} shader: {log}"));
                }
                gl.attach_shader(prog, sh);
                shaders.push(sh);
            }
            gl.bind_attrib_location(prog, 0, "isf_position");
            gl.link_program(prog);
            for s in shaders {
                gl.detach_shader(prog, s);
                gl.delete_shader(s);
            }
            if !gl.get_program_link_status(prog) {
                let log = gl.get_program_info_log(prog);
                gl.delete_program(prog);
                return Err(format!("link: {log}"));
            }
            Ok(Program { prog, uniforms: HashMap::new() })
        }
    }

    pub fn loc(&mut self, gl: &Gl, name: &str) -> Option<glow::UniformLocation> {
        if let Some(l) = self.uniforms.get(name) {
            return l.clone();
        }
        let l = unsafe { gl.get_uniform_location(self.prog, name) };
        self.uniforms.insert(name.to_string(), l.clone());
        l
    }

    pub fn use_prog(&self, gl: &Gl) {
        unsafe { gl.use_program(Some(self.prog)) }
    }

    pub fn f1(&mut self, gl: &Gl, name: &str, v: f32) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_1_f32(l.as_ref(), v) }
    }
    pub fn i1(&mut self, gl: &Gl, name: &str, v: i32) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_1_i32(l.as_ref(), v) }
    }
    pub fn f2(&mut self, gl: &Gl, name: &str, a: f32, b: f32) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_2_f32(l.as_ref(), a, b) }
    }
    pub fn f3(&mut self, gl: &Gl, name: &str, v: [f32; 3]) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_3_f32(l.as_ref(), v[0], v[1], v[2]) }
    }
    pub fn f4(&mut self, gl: &Gl, name: &str, v: [f32; 4]) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_4_f32(l.as_ref(), v[0], v[1], v[2], v[3]) }
    }
    /// 3x3 matrix, row-major
    pub fn m3(&mut self, gl: &Gl, name: &str, m: &[f32; 9]) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_matrix_3_f32_slice(l.as_ref(), true, m) }
    }
    /// vec2 array
    pub fn f2v(&mut self, gl: &Gl, name: &str, v: &[f32]) {
        let l = self.loc(gl, name);
        unsafe { gl.uniform_2_f32_slice(l.as_ref(), v) }
    }
    /// bind texture to unit and set sampler uniform
    pub fn tex(&mut self, gl: &Gl, name: &str, unit: u32, tex: Option<glow::Texture>) {
        let l = self.loc(gl, name);
        unsafe {
            gl.active_texture(glow::TEXTURE0 + unit);
            gl.bind_texture(glow::TEXTURE_2D, tex);
            gl.uniform_1_i32(l.as_ref(), unit as i32);
        }
    }

    pub fn delete(&self, gl: &Gl) {
        unsafe { gl.delete_program(self.prog) }
    }
}

/// Fullscreen quad (triangle strip, attribute 0 = position in clip space).
pub struct Quad {
    vao: glow::VertexArray,
    _vbo: glow::Buffer,
}

impl Quad {
    pub fn new(gl: &Gl) -> Quad {
        unsafe {
            let vao = gl.create_vertex_array().expect("vao");
            let vbo = gl.create_buffer().expect("vbo");
            gl.bind_vertex_array(Some(vao));
            gl.bind_buffer(glow::ARRAY_BUFFER, Some(vbo));
            let verts: [f32; 8] = [-1.0, -1.0, 1.0, -1.0, -1.0, 1.0, 1.0, 1.0];
            let bytes: Vec<u8> = verts.iter().flat_map(|v| v.to_ne_bytes()).collect();
            gl.buffer_data_u8_slice(glow::ARRAY_BUFFER, &bytes, glow::STATIC_DRAW);
            gl.enable_vertex_attrib_array(0);
            gl.vertex_attrib_pointer_f32(0, 2, glow::FLOAT, false, 8, 0);
            gl.bind_vertex_array(None);
            gl.bind_buffer(glow::ARRAY_BUFFER, None);
            Quad { vao, _vbo: vbo }
        }
    }

    pub fn draw(&self, gl: &Gl) {
        unsafe {
            gl.bind_vertex_array(Some(self.vao));
            gl.draw_arrays(glow::TRIANGLE_STRIP, 0, 4);
            gl.bind_vertex_array(None);
        }
    }
}

const VS: &str = "#version 330
in vec2 isf_position;
out vec2 uv;
void main() { gl_Position = vec4(isf_position, 0.0, 1.0); uv = isf_position * 0.5 + 0.5; }
";

/// Copies a texture, optionally flipping vertically and letterboxing (fit) by aspect.
const BLIT_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform sampler2D src;
uniform int flip;
uniform vec2 scale; // fit: >1 = letterbox (<1 = fill: cropped)
uniform vec4 crop;  // the part of the source shown, in its own space (y down): x0, y0, x1, y1
// 0 = the colors as they are (alpha dropped), 1 = with alpha over black (what the picture adds to
// the output), 2 = with alpha over a dark checkerboard (transparency visible), 3 = colors and alpha
// as they are (a clip's own transparency: HAP Alpha)
uniform int mode;
uniform float cell; // checkerboard cell in pixels
// what src holds: 0 = RGBA, 1 = HAP Q's scaled YCoCg (CoCg scale Y), 2 = that plus the alpha plane,
// 3 = a matte in red (alpha-only HAP): grey, 4 = premultiplied alpha (DXV): made straight
uniform int color;
uniform sampler2D alphaTex;
void main() {
    vec2 p = (uv - 0.5) * scale + 0.5;
    if (flip == 1) p.y = 1.0 - p.y;
    if (p.x < 0.0 || p.x > 1.0 || p.y < 0.0 || p.y > 1.0) { o = vec4(0.0, 0.0, 0.0, 1.0); return; }
    vec2 tc = mix(crop.xy, crop.zw, p);
    vec4 t = texture(src, tc);
    if (color == 3) t = vec4(t.rrr, 1.0);
    if (color == 4) t = vec4(t.a > 0.0 ? min(t.rgb / t.a, vec3(1.0)) : t.rgb, t.a);
    if (color == 1 || color == 2) {
        // Vidvox's ScaledCoCgYToRGBA: Co, Cg around 128/255, divided by the block's scale
        vec4 c = t - vec4(0.50196078431373, 0.50196078431373, 0.0, 0.0);
        float s = c.z * (255.0 / 8.0) + 1.0;
        float co = c.x / s, cg = c.y / s, y = c.w;
        t = vec4(clamp(vec3(y + co - cg, y + cg, y - co - cg), 0.0, 1.0), color == 2 ? texture(alphaTex, tc).r : 1.0);
    }
    if (mode == 0) { o = vec4(t.rgb, 1.0); return; }
    if (mode == 3) { o = t; return; }
    vec3 under = vec3(0.0);
    if (mode == 2) {
        vec2 c = floor(gl_FragCoord.xy / cell);
        under = vec3(mod(c.x + c.y, 2.0) < 0.5 ? 0.09 : 0.15);
    }
    o = vec4(mix(under, t.rgb, clamp(t.a, 0.0, 1.0)), 1.0);
}
";

/// Mixes `top` over `bottom`: mix-type, amount, rgb channel mask.
const MIX_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform sampler2D bottom;
uniform sampler2D top;
uniform int mixType;   // 0 alpha, 1 lumakey, 2 inv lumakey, 3 add
uniform float amount;
uniform vec3 rgb;
void main() {
    vec4 b = texture(bottom, uv);
    vec4 t = texture(top, uv);
    float l = dot(t.rgb, vec3(0.299, 0.587, 0.114));
    // luma key: dark parts of the top become transparent; inverted luma key: the same key on the
    // inverted luma, so bright parts become transparent (not the inverted matte, which would also
    // throw away all mid tones).
    // In both, the mix slider moves the cut instead of fading (luma fade): 100 % = only black (iLk:
    // white) is removed, soft edge 0.05..0.35; going down the cut moves towards white (iLk: black),
    // 0 % = nothing left. Dark parts disappear first, the brightest last.
    float lo = 0.05 + (1.0 - amount) * 0.95;
    float key = smoothstep(lo, lo + 0.3, l);
    float inv_key = smoothstep(lo, lo + 0.3, 1.0 - l);
    vec3 r;
    if (mixType == 0)      r = mix(b.rgb, t.rgb, t.a * amount);
    else if (mixType == 1) r = mix(b.rgb, t.rgb, key * t.a);
    else if (mixType == 2) r = mix(b.rgb, t.rgb, inv_key * t.a);
    else                   r = b.rgb + t.rgb * amount;
    r = mix(b.rgb, r, rgb);
    o = vec4(clamp(r, 0.0, 1.0), 1.0);
}
";

/// One effect of a chain: its output (`top`) replaces its input (`bottom`), alpha included, so an
/// effect can make things transparent (keys, transform outside, vignette edges, strobe) and keeps
/// a transparent generator transparent. Straight alpha in and out; blended premultiplied.
/// Mix types as in the mixer: A = crossfade by the mix amount, Lk / iLk = by the luma key of the
/// effect's output (the amount moves the cut), add = the effect's light added on top.
const FX_MIX_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform sampler2D bottom;
uniform sampler2D top;
uniform int mixType;   // 0 alpha, 1 lumakey, 2 inv lumakey, 3 add
uniform float amount;
uniform vec3 rgb;
void main() {
    vec4 b = texture(bottom, uv);
    vec4 t = texture(top, uv);
    float l = dot(t.rgb, vec3(0.299, 0.587, 0.114));
    float lo = 0.05 + (1.0 - amount) * 0.95;
    vec3 cp;
    float a;
    if (mixType == 3) {
        cp = b.rgb * b.a + t.rgb * t.a * amount;
        a = max(b.a, t.a * amount);
    } else {
        float w = mixType == 0 ? amount : mixType == 1 ? smoothstep(lo, lo + 0.3, l) : smoothstep(lo, lo + 0.3, 1.0 - l);
        cp = mix(b.rgb * b.a, t.rgb * t.a, w);
        a = mix(b.a, t.a, w);
    }
    vec3 c = a > 1e-4 ? cp / a : b.rgb;
    // channels switched off keep the input
    c = mix(b.rgb, c, rgb);
    o = vec4(clamp(c, 0.0, 1.0), clamp(a, 0.0, 1.0));
}
";

/// Master: brightness, blackout.
const MASTER_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform sampler2D src;
uniform float brightness;
void main() { o = vec4(texture(src, uv).rgb * brightness, 1.0); }
";

/// RGBA -> NV12 (BT.709, limited range) for recording, into an R8 target of w x h*3/2:
/// rows 0..h = Y, rows h.. = interleaved U V of 2x2 blocks. Row 0 is the top of the image
/// (glReadPixels reads it first), the source texture has row 0 at the bottom.
const NV12_FS: &str = "#version 330
out vec4 o;
uniform sampler2D src;
uniform ivec2 size;
const vec3 K = vec3(0.2126, 0.7152, 0.0722);
vec3 px(ivec2 p) { return texelFetch(src, ivec2(p.x, size.y - 1 - p.y), 0).rgb; }
void main() {
    ivec2 f = ivec2(gl_FragCoord.xy);
    if (f.y < size.y) {
        o = vec4(vec3((16.0 + 219.0 * dot(px(f), K)) / 255.0), 1.0);
        return;
    }
    ivec2 p = ivec2((f.x / 2) * 2, (f.y - size.y) * 2);
    vec3 c = (px(p) + px(p + ivec2(1, 0)) + px(p + ivec2(0, 1)) + px(p + ivec2(1, 1))) * 0.25;
    float y = dot(c, K);
    float v = (f.x % 2 == 0) ? (c.b - y) / 1.8556 : (c.r - y) / 1.5748;
    o = vec4(vec3((128.0 + 224.0 * v) / 255.0), 1.0); // alpha 1: blending may still be on
}
";

/// HAP recording: one fragment per 4x4 block, its DXT1 (uvec2) or DXT5 (uvec4) bytes as little endian
/// words, block rows from the top (read back in that order). Endpoints: the colors' bounding box, inset
/// by 1/16 (van Waveren, "Real-Time DXT Compression"); each pixel takes the nearest of the 4 colors (and
/// of the 8 alphas). Pixels past the picture's edge repeat the last row / column.
const DXT_FS: &str = "#version 330
uniform sampler2D src;
uniform ivec2 size;
uniform int alpha; // 1 = DXT5 (alpha block, then the color block), 0 = DXT1
out uvec4 o;
vec4 px(ivec2 p) { p = min(p, size - 1); return texelFetch(src, ivec2(p.x, size.y - 1 - p.y), 0); }
uint c565(vec3 c) {
    uvec3 q = uvec3(clamp(c, 0.0, 1.0) * vec3(31.0, 63.0, 31.0) + 0.5);
    return (q.r << 11u) | (q.g << 5u) | q.b;
}
vec3 rgb565(uint c) { return vec3(float((c >> 11u) & 31u) / 31.0, float((c >> 5u) & 63u) / 63.0, float(c & 31u) / 31.0); }
void main() {
    ivec2 b = ivec2(gl_FragCoord.xy) * 4;
    vec4 t[16];
    vec3 lo = vec3(1.0), hi = vec3(0.0);
    float alo = 1.0, ahi = 0.0;
    for (int i = 0; i < 16; i++) {
        t[i] = clamp(px(b + ivec2(i % 4, i / 4)), 0.0, 1.0);
        lo = min(lo, t[i].rgb); hi = max(hi, t[i].rgb);
        alo = min(alo, t[i].a); ahi = max(ahi, t[i].a);
    }
    vec3 inset = max((hi - lo) / 16.0 - 0.5 / 255.0, vec3(0.0));
    uint c0 = c565(hi - inset), c1 = c565(lo + inset);
    if (c0 < c1) { uint s = c0; c0 = c1; c1 = s; }
    uint idx = 0u;
    if (c0 != c1) {
        vec3 e0 = rgb565(c0), e1 = rgb565(c1);
        vec3 pal[4] = vec3[4](e0, e1, (2.0 * e0 + e1) / 3.0, (e0 + 2.0 * e1) / 3.0);
        for (int i = 0; i < 16; i++) {
            uint k = 0u; float best = 1e9;
            for (int j = 0; j < 4; j++) {
                vec3 d = t[i].rgb - pal[j];
                float e = dot(d, d);
                if (e < best) { best = e; k = uint(j); }
            }
            idx |= k << uint(2 * i);
        }
    }
    uvec2 color = uvec2(c0 | (c1 << 16u), idx);
    if (alpha == 0) { o = uvec4(color, 0u, 0u); return; }
    uint a0 = uint(ahi * 255.0 + 0.5), a1 = uint(alo * 255.0 + 0.5);
    uint lo32 = 0u, hi16 = 0u;
    if (a0 != a1) {
        for (int i = 0; i < 16; i++) {
            // level 7 = a0 (index 0), 0 = a1 (index 1), 6..1 = (L a0 + (7 - L) a1) / 7 (indices 2..7)
            int l = int(floor((t[i].a * 255.0 - float(a1)) / float(a0 - a1) * 7.0 + 0.5));
            l = clamp(l, 0, 7);
            uint k = l == 7 ? 0u : (l == 0 ? 1u : uint(8 - l));
            int bit = 3 * i;
            if (bit < 32) lo32 |= k << uint(bit);
            if (bit > 29 && bit < 32) hi16 |= k >> uint(32 - bit);
            if (bit >= 32) hi16 |= k << uint(bit - 32);
        }
    }
    o = uvec4(a0 | (a1 << 8u) | ((lo32 & 0xFFFFu) << 16u), (lo32 >> 16u) | (hi16 << 16u), color);
}
";

/// Mapping: one slice. Output pixels (origin top left) -> slice-local (u, v) through the inverse
/// corner pin, then the input rectangle of the composition; outside the quad nothing is drawn.
const SLICE_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform sampler2D src;
uniform mat3 hinv;
uniform vec4 rect; // input x, y, w, h (origin top left)
// test grid on: corner names, corner arrows and the slice number in the slice (labels = 1)
uniform int labels;
uniform int index;
uniform float aspect; // the slice's width / height on the output
// a 5x7 pixel font: 0-9 B E F G H I L M O P R T, 7 rows of 5 bits per glyph
const int FONT[154] = int[154](14, 17, 19, 21, 25, 17, 14, 4, 12, 4, 4, 4, 4, 14, 14, 17, 1, 2, 4, 8, 31, 31, 2, 4, 2, 1, 17, 14, 2, 6, 10, 18, 31, 2, 2, 31, 16, 30, 1, 1, 17, 14, 6, 8, 16, 30, 17, 17, 14, 31, 1, 2, 4, 8, 8, 8, 14, 17, 17, 14, 17, 17, 14, 14, 17, 17, 15, 1, 2, 12, 30, 17, 17, 30, 17, 17, 30, 31, 16, 16, 30, 16, 16, 31, 31, 16, 16, 30, 16, 16, 16, 14, 17, 16, 23, 17, 17, 15, 17, 17, 17, 31, 17, 17, 17, 14, 4, 4, 4, 4, 4, 14, 16, 16, 16, 16, 16, 16, 31, 17, 27, 21, 21, 17, 17, 17, 14, 17, 17, 17, 17, 17, 14, 30, 17, 17, 30, 16, 16, 16, 30, 17, 17, 30, 20, 18, 17, 31, 4, 4, 4, 4, 4, 4);
// TOP LEFT, TOP RIGHT, BOTTOM RIGHT, BOTTOM LEFT: glyph numbers, -1 = space, -2 = end
const int TEXT[48] = int[48](21, 18, 19, -1, 16, 11, 12, 21, -2, -2, -2, -2, 21, 18, 19, -1, 20, 15, 13, 14, 21, -2, -2, -2, 10, 18, 21, 21, 18, 17, -1, 20, 15, 13, 14, 21, 10, 18, 21, 21, 18, 17, -1, 16, 11, 12, 21, -2);
float glyph(int g, vec2 p) { // p in glyph cells (0..5, 0..7), y down
    if (g < 0 || p.x < 0.0 || p.y < 0.0 || p.x >= 5.0 || p.y >= 7.0) return 0.0;
    int row = FONT[g * 7 + int(p.y)];
    return float((row >> (4 - int(p.x))) & 1);
}
// one label (k = 0..3) with its top left at `at`, cell size `c` (a glyph is 5 x 7 cells, 6 wide with the gap)
float label(int k, vec2 t, vec2 at, float c) {
    vec2 p = (t - at) / c;
    int i = int(floor(p.x / 6.0));
    if (p.y < 0.0 || p.y >= 7.0 || i < 0 || i >= 12) return 0.0;
    int g = TEXT[k * 12 + i];
    if (g == -2) return 0.0;
    return glyph(g, vec2(p.x - float(i) * 6.0, p.y));
}
int label_len(int k) {
    int n = 0;
    for (int i = 0; i < 12; i++) if (TEXT[k * 12 + i] != -2) n = i + 1;
    return n;
}
void main() {
    vec3 q = hinv * vec3(uv.x, 1.0 - uv.y, 1.0);
    if (q.z <= 0.0) discard;
    vec2 st = q.xy / q.z;
    if (st.x < 0.0 || st.x > 1.0 || st.y < 0.0 || st.y > 1.0) discard;
    vec2 p = rect.xy + st * rect.zw;
    vec3 col = texture(src, vec2(p.x, 1.0 - p.y)).rgb;
    if (labels == 1) {
        // the slice in its own space: x 0..aspect, y 0..1, y down (the labels warp with the slice)
        vec2 t = vec2(st.x * aspect, st.y);
        float m = 0.03;                       // margin from the edge
        float tri = 0.06;                     // corner arrow size
        // one font cell: at most 1.1 % of the slice height, and small enough that the longest label
        // (BOTTOM RIGHT: 71 cells) fits in half the slice width next to its arrow
        float c = min(0.011, (aspect * 0.5 - m - tri * 0.6 - 0.02) / 71.0);
        vec2 W = vec2(aspect, 1.0);
        // corner arrows: a triangle in each corner, pointing into it
        vec2 d0 = t, d1 = vec2(W.x - t.x, t.y), d2 = W - t, d3 = vec2(t.x, W.y - t.y);
        float arrow = step(d0.x + d0.y, tri) + step(d1.x + d1.y, tri) + step(d2.x + d2.y, tri) + step(d3.x + d3.y, tri);
        col = mix(col, vec3(0.784, 0.392, 0.039), clamp(arrow, 0.0, 1.0)); // L3 orange (plum = ui selection)
        // corner names next to the arrows, on a dark box
        float lh = 7.0 * c;
        for (int k = 0; k < 4; k++) {
            float lw = (float(label_len(k)) * 6.0 - 1.0) * c;
            bool right = (k == 1 || k == 2), bottom = (k == 2 || k == 3);
            vec2 at = vec2(right ? W.x - m - tri * 0.6 - lw : m + tri * 0.6, bottom ? W.y - m - lh : m);
            vec2 b0 = at - vec2(c * 1.5), b1 = at + vec2(lw, lh) + vec2(c * 1.5);
            if (t.x > b0.x && t.y > b0.y && t.x < b1.x && t.y < b1.y) col = mix(col, vec3(0.0), 0.7);
            col = mix(col, vec3(1.0), label(k, t, at, c));
        }
        // the slice number in the middle, big, white on a dark box
        float nc = min(0.04, aspect * 0.25 / 11.0);
        int tens = index / 10, ones = index - tens * 10;
        float nw = (tens > 0 ? 11.0 : 5.0) * nc;
        vec2 nat = vec2(W.x * 0.5 - nw * 0.5, 0.5 - 3.5 * nc);
        vec2 nb0 = nat - vec2(nc * 1.5), nb1 = nat + vec2(nw, 7.0 * nc) + vec2(nc * 1.5);
        if (t.x > nb0.x && t.y > nb0.y && t.x < nb1.x && t.y < nb1.y) col = mix(col, vec3(0.0), 0.7);
        vec2 np = (t - nat) / nc;
        float num = tens > 0 ? glyph(tens, np) + glyph(ones, np - vec2(6.0, 0.0)) : glyph(ones, np);
        col = mix(col, vec3(1.0), clamp(num, 0.0, 1.0));
    }
    o = vec4(col, 1.0);
}
";

/// Mapping: one mask. Coverage of the polygon (soft edge `feather` pixels) as alpha; blended
/// with (ZERO, ONE_MINUS_SRC_ALPHA) it darkens the output there.
const MASK_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform vec2 pts[64];
uniform int n;
uniform float feather;
uniform int invert;
uniform vec2 size;
void main() {
    vec2 p = vec2(uv.x, 1.0 - uv.y) * size;
    bool inside = false;
    float d = 1e9;
    for (int i = 0, j = n - 1; i < n; j = i++) {
        vec2 a = pts[i] * size;
        vec2 b = pts[j] * size;
        if (((a.y > p.y) != (b.y > p.y)) && (p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x)) inside = !inside;
        vec2 e = b - a;
        float t = clamp(dot(p - a, e) / max(dot(e, e), 1e-6), 0.0, 1.0);
        d = min(d, length(p - a - e * t));
    }
    float sd = inside ? -d : d;
    float cov = feather > 0.0 ? 1.0 - smoothstep(-feather * 0.5, feather * 0.5, sd) : (inside ? 1.0 : 0.0);
    if (invert == 1) cov = 1.0 - cov;
    o = vec4(0.0, 0.0, 0.0, cov);
}
";

/// Mapping: test pattern in composition space, in the three layer colors (never plum: that marks
/// the selected slice / handles in the ui) and greys: square cells with finer subdivisions,
/// border with corner brackets, diagonals (keystone), a big centre circle and four corner circles
/// (roundness), a centre target, colour bars and a grey ramp (channels, gamma), 1 px stripe patches
/// (focus) and a turning radar sweep (the picture is live, motion smoothness).
const GRID_FS: &str = "#version 330
in vec2 uv;
out vec4 o;
uniform vec2 size;
uniform float time;
const vec3 L1 = vec3(0.106, 0.408, 0.596); // #1B6898 blue
const vec3 L2 = vec3(0.220, 0.557, 0.235); // #388E3C green
const vec3 L3 = vec3(0.784, 0.392, 0.039); // #C8640A orange
float ln(float d, float w) { return 1.0 - smoothstep(w * 0.5, w * 0.5 + 1.0, d); }
float seg(vec2 p, vec2 a, vec2 b) {
    vec2 e = b - a;
    return length(p - a - e * clamp(dot(p - a, e) / dot(e, e), 0.0, 1.0));
}
bool inbox(vec2 p, vec2 a, vec2 b) { return p.x >= a.x && p.y >= a.y && p.x < b.x && p.y < b.y; }
void main() {
    vec2 px = vec2(uv.x, 1.0 - uv.y) * size;
    vec2 c = size * 0.5;
    float cell = size.y / 9.0;
    vec2 q = px - c;                      // from the centre, in pixels
    vec2 k = q / cell;                    // in cells
    // background: dark checkerboard, fine lines every quarter cell, lines every cell
    vec3 col = mix(vec3(0.07), vec3(0.12), mod(floor(k.x + 0.5) + floor(k.y + 0.5), 2.0));
    vec2 g4 = abs(mod(q + cell * 0.125, cell * 0.25) - cell * 0.125);
    col += vec3(0.08) * ln(min(g4.x, g4.y), 1.0);
    vec2 g = abs(mod(q + cell * 0.5, cell) - cell * 0.5);
    col = mix(col, vec3(0.5), ln(min(g.x, g.y), 1.0));
    // diagonals corner to corner (keystone): orange
    float diag = min(seg(px, vec2(0.0), size), seg(px, vec2(0.0, size.y), vec2(size.x, 0.0)));
    col = mix(col, L3, ln(diag, 2.0));
    // big circle (blue) and a circle in each corner (green): round on the surface = no distortion
    float r = size.y * 0.45;
    col = mix(col, L1, ln(abs(length(q) - r), 3.0));
    vec2 cq = abs(q) - (c - vec2(cell * 1.25));
    col = mix(col, L2, ln(abs(length(cq) - cell), 3.0));
    // radar sweep in the big circle: turns once every 4 s, a fading blue trail
    float a = atan(q.y, q.x) - time * 1.5708;
    float trail = fract(-a / 6.28318);
    if (length(q) < r) col = mix(col, L1, 0.55 * pow(1.0 - trail, 6.0));
    // colour bars above the centre: the three layer colours and white
    vec2 bar0 = vec2(-3.0, -2.6), bar1 = vec2(3.0, -1.9);
    if (inbox(k, bar0, bar1)) {
        int i = int(floor((k.x - bar0.x) / 1.5));
        col = i == 0 ? L1 : i == 1 ? L2 : i == 2 ? L3 : vec3(1.0);
    }
    // grey ramp below the centre: 11 steps 0..100 %
    vec2 ramp0 = vec2(-3.0, 1.9), ramp1 = vec2(3.0, 2.6);
    if (inbox(k, ramp0, ramp1)) col = vec3(floor((k.x - ramp0.x) / 6.0 * 11.0) / 10.0);
    // focus patches left and right of the centre: 1 px stripes, vertical above, horizontal below
    vec2 f = vec2(abs(k.x) - 3.0, k.y);
    if (inbox(f, vec2(0.6, -0.6), vec2(1.6, 0.6))) {
        float s = f.y < 0.0 ? mod(floor(px.x), 2.0) : mod(floor(px.y), 2.0);
        col = vec3(s);
    }
    // centre target: white rings and cross
    float ring = min(abs(length(q) - cell * 0.5), abs(length(q) - cell));
    float cross = max(abs(q.x), abs(q.y)) < cell * 1.25 ? min(abs(q.x), abs(q.y)) : 1e9;
    col = mix(col, vec3(1.0), ln(min(ring, cross), 2.0));
    // border with corner brackets
    vec2 e = min(px, size - px);
    col = mix(col, vec3(1.0), ln(min(e.x, e.y), 4.0));
    float bracket = (e.x < cell * 0.6 && e.y < cell * 0.6) ? min(abs(e.x - 8.0), abs(e.y - 8.0)) : 1e9;
    col = mix(col, vec3(1.0), ln(bracket, 3.0));
    o = vec4(col, 1.0);
}
";

/// A crop (left, top, right, bottom cut away, fractions) as the shown rectangle x0, y0, x1, y1; each
/// side at most 45 %, so something always stays.
pub fn crop_rect(c: [f32; 4]) -> [f32; 4] {
    let c = c.map(|v| v.clamp(0.0, 0.45));
    [c[0], c[1], 1.0 - c[2], 1.0 - c[3]]
}

/// What a blit does with the alpha of its source.
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub enum Alpha {
    /// the colors as they are (alpha dropped): sources, the output
    Drop = 0,
    /// over black: what the picture adds to the output (thumbnails, "frame" snapshots)
    OverBlack = 1,
    /// over a dark checkerboard: transparency visible (the big previews)
    Checker = 2,
    /// colors and alpha as they are: clips (HAP Alpha brings its transparency; opaque clips have 255)
    Keep = 3,
}

pub struct Builtins {
    pub quad: Quad,
    pub blit: Program,
    pub mix: Program,
    pub fx_mix: Program,
    pub master: Program,
    pub nv12: Program,
    pub dxt: Program,
    pub slice: Program,
    pub mask: Program,
    pub grid: Program,
    /// the test pattern's clock (its radar sweep turns)
    start: std::time::Instant,
}

impl Builtins {
    pub fn new(gl: &Gl) -> Builtins {
        Builtins {
            quad: Quad::new(gl),
            blit: Program::new(gl, VS, BLIT_FS).expect("blit shader"),
            mix: Program::new(gl, VS, MIX_FS).expect("mix shader"),
            fx_mix: Program::new(gl, VS, FX_MIX_FS).expect("effect mix shader"),
            master: Program::new(gl, VS, MASTER_FS).expect("master shader"),
            nv12: Program::new(gl, VS, NV12_FS).expect("nv12 shader"),
            dxt: Program::new(gl, VS, DXT_FS).expect("dxt shader"),
            slice: Program::new(gl, VS, SLICE_FS).expect("slice shader"),
            mask: Program::new(gl, VS, MASK_FS).expect("mask shader"),
            grid: Program::new(gl, VS, GRID_FS).expect("grid shader"),
            start: std::time::Instant::now(),
        }
    }

    /// Projection mapping of `src` into `dst` (w x h): slices, then masks.
    pub fn mapping(&mut self, gl: &Gl, src: glow::Texture, m: &crate::mapping::Mapping, w: i32, h: i32, dst: &Target, labels: bool) {
        dst.bind(gl);
        unsafe {
            gl.clear_color(0.0, 0.0, 0.0, 1.0);
            gl.clear(glow::COLOR_BUFFER_BIT);
        }
        self.slice.use_prog(gl);
        self.slice.tex(gl, "src", 0, Some(src));
        self.slice.i1(gl, "labels", labels as i32);
        for (k, sl) in m.slices.iter().enumerate() {
            let Some(inv) = crate::mapping::invert3(&crate::mapping::square_to_quad(&sl.output)) else { continue };
            self.slice.m3(gl, "hinv", &inv);
            self.slice.f4(gl, "rect", sl.input);
            self.slice.i1(gl, "index", (k + 1) as i32);
            // the slice's shape on the output (average of opposite edges), so the labels are not stretched
            let o = &sl.output;
            let len = |a: [f32; 2], b: [f32; 2]| (((a[0] - b[0]) * w as f32).powi(2) + ((a[1] - b[1]) * h as f32).powi(2)).sqrt();
            let sw = (len(o[0], o[1]) + len(o[3], o[2])) * 0.5;
            let sh = (len(o[0], o[3]) + len(o[1], o[2])) * 0.5;
            self.slice.f1(gl, "aspect", if sh > 1e-3 { sw / sh } else { 1.0 });
            self.quad.draw(gl);
        }
        unsafe {
            gl.enable(glow::BLEND);
            gl.blend_func(glow::ZERO, glow::ONE_MINUS_SRC_ALPHA);
        }
        self.mask.use_prog(gl);
        for mk in m.masks.iter().filter(|k| k.points.len() >= 3) {
            let pts: Vec<f32> = mk.points.iter().take(crate::mapping::MAX_MASK_POINTS).flat_map(|p| [p[0], p[1]]).collect();
            self.mask.f2v(gl, "pts", &pts);
            self.mask.i1(gl, "n", (pts.len() / 2) as i32);
            self.mask.f1(gl, "feather", mk.feather.max(0.0));
            self.mask.i1(gl, "invert", mk.invert as i32);
            self.mask.f2(gl, "size", w as f32, h as f32);
            self.quad.draw(gl);
        }
        unsafe { gl.disable(glow::BLEND) }
    }

    pub fn grid(&mut self, gl: &Gl, w: i32, h: i32, dst: &Target) {
        dst.bind(gl);
        self.grid.use_prog(gl);
        self.grid.f2(gl, "size", w as f32, h as f32);
        self.grid.f1(gl, "time", self.start.elapsed().as_secs_f32());
        self.quad.draw(gl);
    }

    /// src -> dst, optional vertical flip, keeps aspect (letterbox) of src_w/src_h in dst.
    pub fn blit(&mut self, gl: &Gl, src: glow::Texture, src_w: i32, src_h: i32, dst: &Target, flip: bool) {
        self.blit_mode(gl, src, src_w, src_h, dst, flip, Alpha::Drop);
    }

    /// blit, choosing what happens with the alpha (previews: over black or a checkerboard)
    #[allow(clippy::too_many_arguments)]
    pub fn blit_mode(&mut self, gl: &Gl, src: glow::Texture, src_w: i32, src_h: i32, dst: &Target, flip: bool, alpha: Alpha) {
        self.blit_full(gl, src, src_w, src_h, dst, flip, alpha, [0.0; 4], false);
    }

    /// blit of a part of the source: `crop` cuts away left, top, right, bottom (fractions of the
    /// picture, as it is seen); `fill` = cover dst (cropping what sticks out) instead of fitting in
    #[allow(clippy::too_many_arguments)]
    pub fn blit_full(&mut self, gl: &Gl, src: glow::Texture, src_w: i32, src_h: i32, dst: &Target, flip: bool, alpha: Alpha, crop: [f32; 4], fill: bool) {
        self.blit_color(gl, src, src_w, src_h, dst, flip, alpha, crop, fill, ColorKind::Rgba, None);
    }

    #[allow(clippy::too_many_arguments)]
    fn blit_color(&mut self, gl: &Gl, src: glow::Texture, src_w: i32, src_h: i32, dst: &Target, flip: bool, alpha: Alpha, crop: [f32; 4], fill: bool, color: ColorKind, alpha_tex: Option<glow::Texture>) {
        dst.bind(gl);
        let r = crop_rect(crop);
        let src_aspect = (src_w.max(1) as f32 * (r[2] - r[0])) / (src_h.max(1) as f32 * (r[3] - r[1]));
        let dst_aspect = dst.w as f32 / dst.h as f32;
        let scale = if (src_aspect > dst_aspect) != fill {
            [1.0, src_aspect / dst_aspect]
        } else {
            [dst_aspect / src_aspect, 1.0]
        };
        // the crop rectangle is given as seen (y down); without flip the texture's rows are bottom-up
        let r = if flip { r } else { [r[0], 1.0 - r[3], r[2], 1.0 - r[1]] };
        self.blit.use_prog(gl);
        self.blit.tex(gl, "src", 0, Some(src));
        self.blit.i1(gl, "flip", flip as i32);
        self.blit.f2(gl, "scale", scale[0], scale[1]);
        self.blit.f4(gl, "crop", r);
        self.blit.i1(gl, "mode", alpha as i32);
        self.blit.f1(gl, "cell", (dst.h as f32 / 24.0).max(6.0).round());
        self.blit.i1(gl, "color", color as i32);
        // unit 1 always gets a texture (a sampler without one is undefined): the alpha plane or src again
        self.blit.tex(gl, "alphaTex", 1, alpha_tex.or(Some(src)));
        self.quad.draw(gl);
    }

    /// blit of an uploaded clip frame: converts HAP Q's YCoCg (and adds its alpha plane) on the way
    pub fn blit_upload(&mut self, gl: &Gl, up: &UploadTex, dst: &Target, flip: bool, alpha: Alpha) {
        self.blit_color(gl, up.tex, up.w, up.h, dst, flip, alpha, [0.0; 4], false, up.color, up.alpha);
    }

    pub fn mix(&mut self, gl: &Gl, bottom: glow::Texture, top: glow::Texture, mix: &crate::state::Mix, dst: &Target) {
        dst.bind(gl);
        self.mix.use_prog(gl);
        self.mix.tex(gl, "bottom", 0, Some(bottom));
        self.mix.tex(gl, "top", 1, Some(top));
        self.mix.i1(gl, "mixType", mix.mix_type.shader_id());
        self.mix.f1(gl, "amount", mix.amount);
        self.mix.f3(gl, "rgb", mix.rgb.map(|b| if b { 1.0 } else { 0.0 }));
        self.quad.draw(gl);
    }

    /// An effect over its input (alpha included, see FX_MIX_FS).
    pub fn fx_mix(&mut self, gl: &Gl, bottom: glow::Texture, top: glow::Texture, mix: &crate::state::Mix, dst: &Target) {
        dst.bind(gl);
        self.fx_mix.use_prog(gl);
        self.fx_mix.tex(gl, "bottom", 0, Some(bottom));
        self.fx_mix.tex(gl, "top", 1, Some(top));
        self.fx_mix.i1(gl, "mixType", mix.mix_type.shader_id());
        self.fx_mix.f1(gl, "amount", mix.amount);
        self.fx_mix.f3(gl, "rgb", mix.rgb.map(|b| if b { 1.0 } else { 0.0 }));
        self.quad.draw(gl);
    }

    /// `src` (w x h RGBA) -> `dst` (R8, w x h*3/2) as NV12.
    pub fn nv12(&mut self, gl: &Gl, src: glow::Texture, w: i32, h: i32, dst: &Target) {
        dst.bind(gl);
        self.nv12.use_prog(gl);
        self.nv12.tex(gl, "src", 0, Some(src));
        if let Some(l) = self.nv12.loc(gl, "size") {
            unsafe { gl.uniform_2_i32(Some(&l), w, h) };
        }
        self.quad.draw(gl);
    }

    /// HAP recording: `src` (w x h, rows bottom up) into DXT blocks, one per pixel of `dst`
    /// (ceil(w / 4) x ceil(h / 4), made with Target::new_blocks).
    pub fn dxt(&mut self, gl: &Gl, src: glow::Texture, w: i32, h: i32, alpha: bool, dst: &Target) {
        dst.bind(gl);
        unsafe { gl.disable(glow::BLEND) };
        self.dxt.use_prog(gl);
        self.dxt.tex(gl, "src", 0, Some(src));
        if let Some(l) = self.dxt.loc(gl, "size") {
            unsafe { gl.uniform_2_i32(Some(&l), w, h) };
        }
        self.dxt.i1(gl, "alpha", alpha as i32);
        self.quad.draw(gl);
    }

    pub fn master(&mut self, gl: &Gl, src: glow::Texture, brightness: f32, dst: &Target) {
        dst.bind(gl);
        self.master.use_prog(gl);
        self.master.tex(gl, "src", 0, Some(src));
        self.master.f1(gl, "brightness", brightness);
        self.quad.draw(gl);
    }
}

/// Reset GL state so egui's painter starts clean.
pub fn reset_state(gl: &Gl) {
    unsafe {
        gl.bind_framebuffer(glow::FRAMEBUFFER, None);
        gl.use_program(None);
        gl.active_texture(glow::TEXTURE0);
        gl.bind_texture(glow::TEXTURE_2D, None);
        gl.disable(glow::BLEND);
        gl.disable(glow::SCISSOR_TEST);
    }
}

#[cfg(test)]
mod tests {
    use super::upload_fits;

    #[test]
    fn upload_fits_checks_the_length() {
        assert!(upload_fits(4, 2, 16, 32)); // tight rows
        assert!(upload_fits(4, 2, 32, 48)); // padded rows: the last one needs only w * 4
        assert!(!upload_fits(4, 2, 32, 47)); // one byte short
        assert!(!upload_fits(4, 2, 12, 100)); // stride shorter than a row
        assert!(!upload_fits(4, 2, 18, 100)); // stride not whole pixels
        assert!(!upload_fits(0, 2, 16, 100));
        assert!(!upload_fits(4, -1, 16, 100));
    }
}
