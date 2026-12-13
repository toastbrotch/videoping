//! Favorite parameters (features.md "favorite parameters"): starred inputs of a shader, by NAME.
//! An effect's mix slider (videoping's, not an input) is starred as MIX ("@mix": no input NAME can
//! start with "@").
//!
//! Stored in the shader's own header under videoping's host key (isf-extensions.md):
//! `"VIDEOPING": { "favorites": ["pixelSize", "shape"] }`, so they travel with the file; other ISF
//! hosts skip the key. A shader that cannot be written (the installed pack in /usr/share) keeps
//! them in `~/.config/videoping/favorites.json` instead: an entry there wins over the header (so
//! the stars of a read-only shader can still change), and goes away once the header is written.
//! Only the header text is changed (in place, the rest stays as it is), and the renderer does not
//! recompile a shader when only this key changed (isf::compile_key).

use serde_json::Value;
use std::collections::{BTreeMap, HashMap};
use std::path::{Path, PathBuf};
use std::time::{Duration, Instant, SystemTime};

/// Where a toggle was stored.
#[derive(Debug, PartialEq)]
pub enum Stored {
    Header,
    Config,
}

struct Entry {
    checked: Instant,
    mtime: Option<SystemTime>,
    /// the header's list (None: the header has no favorites key)
    header: Option<Vec<String>>,
}

#[derive(Default)]
pub struct Favorites {
    files: HashMap<PathBuf, Entry>,
    config: Option<BTreeMap<String, Vec<String>>>,
}

fn config_path() -> PathBuf {
    // the self-test keeps its own (never the user's)
    if let Ok(d) = std::env::var("VIDEOPING_SELFTEST") {
        return PathBuf::from(d).join("favorites.json");
    }
    dirs::config_dir().unwrap_or_else(|| PathBuf::from(".")).join("videoping").join("favorites.json")
}

fn mtime(p: &Path) -> Option<SystemTime> {
    std::fs::metadata(p).and_then(|m| m.modified()).ok()
}

/// The favorites in a header (None when it has no such key).
/// The favorite NAME of an effect's mix slider.
pub const MIX: &str = "@mix";

pub fn from_header(h: &Value) -> Option<Vec<String>> {
    h.get("VIDEOPING")?.get("favorites")?.as_array().map(|a| a.iter().filter_map(|x| x.as_str().map(String::from)).collect())
}

impl Favorites {
    fn config(&mut self) -> &mut BTreeMap<String, Vec<String>> {
        self.config.get_or_insert_with(|| std::fs::read_to_string(config_path()).ok().and_then(|t| serde_json::from_str(&t).ok()).unwrap_or_default())
    }

    fn save_config(&mut self) -> Result<(), String> {
        let p = config_path();
        let text = serde_json::to_string_pretty(self.config()).map_err(|e| e.to_string())?;
        if let Some(d) = p.parent() {
            std::fs::create_dir_all(d).map_err(|e| e.to_string())?;
        }
        std::fs::write(&p, text).map_err(|e| format!("{}: {e}", p.display()))
    }

    /// The favorites of a shader (input NAMEs; may hold names the shader no longer has).
    /// The file is checked at most once a second.
    pub fn get(&mut self, shader: &Path) -> Vec<String> {
        let now = Instant::now();
        let fresh = self.files.get(shader).is_some_and(|e| now.duration_since(e.checked) < Duration::from_secs(1));
        if !fresh {
            let mt = mtime(shader);
            let changed = self.files.get(shader).is_none_or(|e| e.mtime != mt);
            if changed {
                let header = std::fs::read_to_string(shader).ok().and_then(|t| crate::isf::header(&t).ok()).and_then(|h| from_header(&h));
                self.files.insert(shader.to_path_buf(), Entry { checked: now, mtime: mt, header });
            } else if let Some(e) = self.files.get_mut(shader) {
                e.checked = now;
            }
        }
        let key = shader.to_string_lossy().to_string();
        if let Some(c) = self.config().get(&key) {
            return c.clone();
        }
        self.files.get(shader).and_then(|e| e.header.clone()).unwrap_or_default()
    }

    /// The self-test: favorites for a shader in memory only (never written anywhere).
    pub fn selftest_set(&mut self, shader: &Path, favs: Vec<String>) {
        self.config().insert(shader.to_string_lossy().to_string(), favs);
    }

    /// Star / unstar `name`. `inputs`: the shader's input NAMEs in their order (the list is kept
    /// in this order; names the shader no longer has are dropped). Written into the header, or
    /// into the config when the file cannot be written.
    pub fn toggle(&mut self, shader: &Path, name: &str, inputs: &[String]) -> Result<Stored, String> {
        let mut cur = self.get(shader);
        if cur.iter().any(|n| n == name) {
            cur.retain(|n| n != name);
        } else {
            cur.push(name.to_string());
        }
        let list: Vec<String> = inputs.iter().filter(|n| cur.contains(n)).cloned().collect();
        let key = shader.to_string_lossy().to_string();
        match write_header(shader, &list) {
            Ok(()) => {
                self.files.remove(shader);
                // the header has them now: an old config entry is no longer needed
                if self.config().remove(&key).is_some() {
                    self.save_config()?;
                }
                Ok(Stored::Header)
            }
            Err(WriteError::NotWritable) => {
                // also an empty list: it overrides the header's favorites
                self.config().insert(key, list);
                self.save_config()?;
                Ok(Stored::Config)
            }
            Err(WriteError::Other(e)) => Err(e),
        }
    }
}

enum WriteError {
    NotWritable,
    Other(String),
}

/// Write the favorites into the shader's header: a new file next to it, renamed over it (the
/// renderer never reads a half-written file), with the old file's permissions.
fn write_header(shader: &Path, favs: &[String]) -> Result<(), WriteError> {
    let meta = std::fs::metadata(shader).map_err(|e| WriteError::Other(e.to_string()))?;
    if meta.permissions().readonly() {
        return Err(WriteError::NotWritable);
    }
    let src = std::fs::read_to_string(shader).map_err(|e| WriteError::Other(e.to_string()))?;
    let new = with_favorites(&src, favs).map_err(WriteError::Other)?;
    if new == src {
        return Ok(());
    }
    let name = shader.file_name().map(|n| n.to_string_lossy().to_string()).unwrap_or_default();
    let tmp = shader.with_file_name(format!(".{name}.videoping-tmp"));
    let not_writable = |e: std::io::Error| match e.kind() {
        std::io::ErrorKind::PermissionDenied | std::io::ErrorKind::ReadOnlyFilesystem => WriteError::NotWritable,
        _ => WriteError::Other(e.to_string()),
    };
    std::fs::write(&tmp, &new).map_err(not_writable)?;
    let _ = std::fs::set_permissions(&tmp, meta.permissions());
    std::fs::rename(&tmp, shader).map_err(|e| {
        let _ = std::fs::remove_file(&tmp);
        not_writable(e)
    })
}

/// Byte ranges in the header text: (start, end) of the JSON object, and of the top-level key
/// "VIDEOPING" with its value (from the key's quote to the end of the value) when it is there.
struct Spans {
    obj: (usize, usize),
    key: Option<(usize, usize)>,
}

/// Scan the JSON text of the header (strings respected).
fn spans(json: &str) -> Result<Spans, String> {
    let b = json.as_bytes();
    let mut i = 0;
    let mut depth = 0;
    let mut obj_start = None;
    let mut key = None;
    let mut pending: Option<usize> = None; // start of a top-level "VIDEOPING" key string
    let mut value_start: Option<usize> = None;
    while i < b.len() {
        match b[i] {
            b'"' => {
                let s = i;
                i += 1;
                while i < b.len() && b[i] != b'"' {
                    i += if b[i] == b'\\' { 2 } else { 1 };
                }
                if depth == 1 {
                    // a key "VIDEOPING" (any other string, also a value, clears it)
                    pending = (&json[s..=i.min(b.len() - 1)] == "\"VIDEOPING\"").then_some(s);
                }
            }
            b':' if depth == 1 && pending.is_some() => value_start = pending.take(),
            b'{' | b'[' => {
                if depth == 0 {
                    obj_start = Some(i);
                }
                depth += 1;
            }
            b'}' | b']' => {
                depth -= 1;
                if depth == 0 {
                    let obj = (obj_start.ok_or("no header object")?, i + 1);
                    return Ok(Spans { obj, key });
                }
                if depth == 1 {
                    if let Some(s) = value_start.take() {
                        key = Some((s, i + 1));
                    }
                }
            }
            b',' if depth == 1 => {
                // a scalar value of "VIDEOPING" (not an object): ends here
                if let Some(s) = value_start.take() {
                    key = Some((s, i));
                }
            }
            _ => {}
        }
        i += 1;
    }
    Err("header not closed".into())
}

/// The shader text with these favorites in its header (an empty list removes the key, and the
/// VIDEOPING key when nothing else is in it). Checked: the header is the old one with exactly
/// this change.
pub fn with_favorites(src: &str, favs: &[String]) -> Result<String, String> {
    with_videoping(src, |m| {
        if favs.is_empty() {
            m.remove("favorites");
        } else {
            m.insert("favorites".into(), Value::from(favs.to_vec()));
        }
    })
}

/// The shader text with its VIDEOPING object changed by `edit` (written on one line; removed when
/// it ends up empty). Only that key's text changes; checked against the parsed result.
pub fn with_videoping(src: &str, edit: impl FnOnce(&mut serde_json::Map<String, Value>)) -> Result<String, String> {
    let start = src.find("/*").ok_or("no ISF header")? + 2;
    let end = src[start..].find("*/").ok_or("ISF header not closed")? + start;
    let json = &src[start..end];
    let old: Value = serde_json::from_str(json).map_err(|e| format!("ISF header json: {e}"))?;
    let sp = spans(json)?;
    // the new value of VIDEOPING
    let mut vp = old.get("VIDEOPING").cloned().filter(|v| v.is_object()).unwrap_or_else(|| Value::Object(Default::default()));
    let m = vp.as_object_mut().expect("object");
    edit(m);
    let keep = !m.is_empty();
    let vp_text = format!("\"VIDEOPING\": {}", serde_json::to_string(&vp).map_err(|e| e.to_string())?);
    let new_json = match (sp.key, keep) {
        (Some((a, b)), true) => format!("{}{}{}", &json[..a], vp_text, &json[b..]),
        (Some((a, b)), false) => {
            // remove the key with one comma: the one before it, or (first key) the one after it
            let before = json[..a].trim_end();
            if before.ends_with(',') {
                format!("{}{}", &json[..before.len() - 1], &json[b..])
            } else {
                let after = &json[b..];
                let rest = after.trim_start().strip_prefix(',').unwrap_or(after).trim_start();
                format!("{}{}", &json[..a], rest)
            }
        }
        (None, true) => {
            // a new key before the closing brace
            let close = sp.obj.1 - 1;
            let body = json[..close].trim_end();
            let comma = if body.ends_with('{') { "" } else { "," };
            format!("{body}{comma}\n  {vp_text}\n{}", &json[close..])
        }
        (None, false) => json.to_string(),
    };
    // check: the old header with exactly this change
    let new: Value = serde_json::from_str(&new_json).map_err(|e| format!("favorites: the header would break ({e})"))?;
    let mut want = old.clone();
    let w = want.as_object_mut().ok_or("the header is not an object")?;
    if keep {
        w.insert("VIDEOPING".into(), vp);
    } else {
        w.remove("VIDEOPING");
    }
    if new != want {
        return Err("favorites: could not change the header safely".into());
    }
    Ok(format!("{}{}{}", &src[..start], new_json, &src[end..]))
}

#[cfg(test)]
mod tests {
    use super::*;

    const SRC: &str = "/*{\n  \"DESCRIPTION\": \"x\",\n  \"INPUTS\": [\n    { \"NAME\": \"a\", \"TYPE\": \"float\" },\n    { \"NAME\": \"b\", \"TYPE\": \"float\" }\n  ]\n}*/\nvoid main() { gl_FragColor = vec4(1.0); }\n";

    fn favs(src: &str) -> Option<Vec<String>> {
        from_header(&crate::isf::header(src).unwrap())
    }

    #[test]
    fn add_change_remove() {
        let a = with_favorites(SRC, &["b".into()]).unwrap();
        assert_eq!(favs(&a), Some(vec!["b".into()]));
        assert!(a.ends_with("void main() { gl_FragColor = vec4(1.0); }\n"));
        assert!(a.contains("  ]\n,") || a.contains("  ],\n  \"VIDEOPING\""), "{a}");
        // the rest of the header text stays as it was
        assert!(a.starts_with("/*{\n  \"DESCRIPTION\": \"x\",\n  \"INPUTS\": [\n    { \"NAME\": \"a\""));
        let b = with_favorites(&a, &["a".into(), "b".into()]).unwrap();
        assert_eq!(favs(&b), Some(vec!["a".into(), "b".into()]));
        assert_eq!(b.matches("VIDEOPING").count(), 1);
        // empty: the key goes, the text is the original again
        let c = with_favorites(&b, &[]).unwrap();
        assert_eq!(favs(&c), None);
        assert_eq!(c, SRC);
    }

    #[test]
    fn other_videoping_data_stays() {
        let src = "/*{ \"VIDEOPING\": { \"bpm\": 128 }, \"INPUTS\": [] }*/\nvoid main() {}";
        let a = with_favorites(src, &["x".into()]).unwrap();
        let h = crate::isf::header(&a).unwrap();
        assert_eq!(h["VIDEOPING"]["bpm"], 128);
        assert_eq!(favs(&a), Some(vec!["x".into()]));
        let b = with_favorites(&a, &[]).unwrap();
        assert_eq!(crate::isf::header(&b).unwrap()["VIDEOPING"]["bpm"], 128);
        assert_eq!(favs(&b), None);
        // VIDEOPING as the first key, removed: the comma after it goes too
        let c = with_favorites("/*{ \"VIDEOPING\": { \"favorites\": [\"x\"] }, \"INPUTS\": [] }*/", &[]).unwrap();
        assert_eq!(c, "/*{ \"INPUTS\": [] }*/");
        // strings that look like the key are not the key
        let d = with_favorites("/*{ \"DESCRIPTION\": \"\\\"VIDEOPING\\\": {\", \"INPUTS\": [] }*/", &["y".into()]).unwrap();
        assert_eq!(crate::isf::header(&d).unwrap()["DESCRIPTION"], "\"VIDEOPING\": {");
        assert_eq!(favs(&d), Some(vec!["y".into()]));
        let e = with_favorites("/*{ \"DESCRIPTION\": \"VIDEOPING\", \"INPUTS\": [] }*/", &["z".into()]).unwrap();
        assert_eq!(crate::isf::header(&e).unwrap()["DESCRIPTION"], "VIDEOPING");
        assert_eq!(favs(&e), Some(vec!["z".into()]));
    }

    #[test]
    fn compile_key_ignores_favorites() {
        let a = with_favorites(SRC, &["a".into()]).unwrap();
        assert_eq!(crate::isf::compile_key(SRC), crate::isf::compile_key(&a));
        assert_ne!(crate::isf::compile_key(SRC), crate::isf::compile_key(&SRC.replace("vec4(1.0)", "vec4(0.5)")));
    }
}
