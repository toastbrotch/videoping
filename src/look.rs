//! "save as" on an effect / generator (features.md "save as"): a copy of the shader with the
//! current values as its DEFAULTs, and the videoping state (animations, an effect's mix) under its
//! VIDEOPING key (isf-extensions.md). The header text is edited in place, so the file stays as
//! readable as it was; the result is checked against the parsed header.

use crate::isf::{InputKind, IsfInfo};
use crate::state::{AnimParam, Mix, Param, ParamValue};
use serde_json::Value;

/// What is saved besides the values.
pub struct Look<'a> {
    pub params: &'a [Param],
    /// an effect's mix (None for a generator)
    pub mix: Option<(&'a Mix, Option<&'a AnimParam>)>,
    /// file name of the original ("pixelate.fs")
    pub from: String,
    /// "2026-12-05 21:40"
    pub saved: String,
    pub bpm: f32,
    /// the original's favorites (also those kept in the config for a read-only original)
    pub favorites: Vec<String>,
}

// ------------------------------------------------------------ a small JSON scanner with positions

fn ws(b: &[u8], mut i: usize) -> usize {
    while i < b.len() && b[i].is_ascii_whitespace() {
        i += 1;
    }
    i
}

/// The index after the JSON value that starts at `i`.
fn value_end(s: &str, i: usize) -> Result<usize, String> {
    let b = s.as_bytes();
    match b.get(i) {
        Some(b'"') => {
            let mut k = i + 1;
            while k < b.len() && b[k] != b'"' {
                k += if b[k] == b'\\' { 2 } else { 1 };
            }
            if k >= b.len() {
                return Err("string not closed".into());
            }
            Ok(k + 1)
        }
        Some(b'{') => Ok(members(s, i)?.1 + 1),
        Some(b'[') => Ok(items(s, i)?.1 + 1),
        Some(_) => {
            let mut k = i;
            while k < b.len() && !matches!(b[k], b',' | b'}' | b']') && !b[k].is_ascii_whitespace() {
                k += 1;
            }
            Ok(k)
        }
        None => Err("value missing".into()),
    }
}

/// A member of an object: its key and the span of its value.
struct Member {
    key: String,
    val: (usize, usize),
}

/// The members of the object at `start` ('{') and the index of its closing '}'.
fn members(s: &str, start: usize) -> Result<(Vec<Member>, usize), String> {
    let b = s.as_bytes();
    let mut out = vec![];
    let mut i = ws(b, start + 1);
    if b.get(i) == Some(&b'}') {
        return Ok((out, i));
    }
    loop {
        let ke = value_end(s, i)?;
        let key: String = serde_json::from_str(&s[i..ke]).map_err(|e| e.to_string())?;
        i = ws(b, ke);
        if b.get(i) != Some(&b':') {
            return Err("':' missing".into());
        }
        let vs = ws(b, i + 1);
        let ve = value_end(s, vs)?;
        out.push(Member { key, val: (vs, ve) });
        i = ws(b, ve);
        match b.get(i) {
            Some(b',') => i = ws(b, i + 1),
            Some(b'}') => return Ok((out, i)),
            _ => return Err("',' or '}' missing".into()),
        }
    }
}

/// The items of the array at `start` ('[') and the index of its closing ']'.
fn items(s: &str, start: usize) -> Result<(Vec<(usize, usize)>, usize), String> {
    let b = s.as_bytes();
    let mut out = vec![];
    let mut i = ws(b, start + 1);
    if b.get(i) == Some(&b']') {
        return Ok((out, i));
    }
    loop {
        let e = value_end(s, i)?;
        out.push((i, e));
        i = ws(b, e);
        match b.get(i) {
            Some(b',') => i = ws(b, i + 1),
            Some(b']') => return Ok((out, i)),
            _ => return Err("',' or ']' missing".into()),
        }
    }
}

// ------------------------------------------------------------ the copy

/// A number as JSON text: 12 -> "12.0" (floats), 0.25 -> "0.25".
fn num(x: f32) -> String {
    let t = format!("{:.4}", x);
    let t = t.trim_end_matches('0');
    let t = if t.ends_with('.') { format!("{t}0") } else { t.to_string() };
    if t == "-0.0" { "0.0".into() } else { t }
}

/// The new DEFAULT of an input as JSON (value and text), or None (nothing to save).
fn default_of(kind: &InputKind, p: &Param) -> Option<(Value, String)> {
    match (kind, &p.value) {
        (InputKind::Float { .. }, ParamValue::Anim(a)) => a.first().map(|a| (Value::from(num(a.value).parse::<f64>().unwrap_or(0.0)), num(a.value))),
        (InputKind::Long { .. }, ParamValue::Anim(a)) => a.first().map(|a| {
            let v = a.value.round() as i64;
            (Value::from(v), v.to_string())
        }),
        (InputKind::Point2D { .. }, ParamValue::Anim(a)) if a.len() == 2 => {
            let t = format!("[{}, {}]", num(a[0].value), num(a[1].value));
            Some((serde_json::from_str(&t).ok()?, t))
        }
        (InputKind::Bool { .. }, ParamValue::Bool(b)) => Some((Value::from(*b), b.to_string())),
        (InputKind::Color { .. }, ParamValue::Color(c)) => {
            let t = format!("[{}, {}, {}, {}]", num(c[0]), num(c[1]), num(c[2]), num(c[3]));
            Some((serde_json::from_str(&t).ok()?, t))
        }
        _ => None,
    }
}

/// Numbers from f32 rounded to 4 decimals (0.6000000238 -> 0.6), so the file stays readable.
fn tidy(v: &mut Value) {
    match v {
        Value::Number(n) if n.is_f64() => {
            if let Some(x) = n.as_f64() {
                *v = Value::from((x * 10000.0).round() / 10000.0);
            }
        }
        Value::Array(a) => a.iter_mut().for_each(tidy),
        Value::Object(o) => o.values_mut().for_each(tidy),
        _ => {}
    }
}

/// Whether an animation differs from a freshly loaded one (range, play mode, loop, speed).
fn animated(a: &AnimParam, min: f32, max: f32) -> bool {
    let d = AnimParam::new(a.value, min, max);
    let (s, t) = (&a.speed, &d.speed);
    a.lo != d.lo || a.hi != d.hi || a.mode != d.mode || a.loop_mode != d.loop_mode || s.bpm_mode != t.bpm_mode || s.free != t.free || s.beats != t.beats
}

/// The text of the copy.
pub fn save_as(src: &str, info: &IsfInfo, look: &Look) -> Result<String, String> {
    let start = src.find("/*").ok_or("no ISF header")? + 2;
    let end = src[start..].find("*/").ok_or("ISF header not closed")? + start;
    let json = &src[start..end];
    let old: Value = serde_json::from_str(json).map_err(|e| format!("ISF header json: {e}"))?;
    let obj = json.find('{').ok_or("the header is not an object")?;
    let (top, _) = members(json, obj)?;
    let mut want = old.clone();
    // (start, end, new text), applied from the back
    let mut edits: Vec<(usize, usize, String)> = vec![];
    // the DEFAULTs
    if let Some(m) = top.iter().find(|m| m.key == "INPUTS") {
        let (list, _) = items(json, m.val.0)?;
        for (k, (is, _)) in list.iter().enumerate() {
            if json.as_bytes()[*is] != b'{' {
                continue;
            }
            let (ms, close) = members(json, *is)?;
            let Some(name) = ms.iter().find(|m| m.key == "NAME").and_then(|m| serde_json::from_str::<String>(&json[m.val.0..m.val.1]).ok()) else { continue };
            let (Some(inp), Some(p)) = (info.inputs.iter().find(|i| i.name == name), look.params.iter().find(|p| p.name == name)) else { continue };
            let Some((v, text)) = default_of(&inp.kind, p) else { continue };
            want["INPUTS"][k]["DEFAULT"] = v;
            match ms.iter().find(|m| m.key == "DEFAULT") {
                Some(d) => edits.push((d.val.0, d.val.1, text)),
                None => {
                    let at = json[..close].trim_end().len();
                    edits.push((at, at, format!(", \"DEFAULT\": {text}")));
                }
            }
        }
    }
    // DESCRIPTION: where it comes from (for other hosts too)
    if let Some(m) = top.iter().find(|m| m.key == "DESCRIPTION") {
        let d: String = serde_json::from_str(&json[m.val.0..m.val.1]).unwrap_or_default();
        // a copy of a copy: the old note goes
        let d = match d.rfind("Saved look of ") {
            Some(i) if d.ends_with(".fs.") => d[..i].trim_end().to_string(),
            _ => d,
        };
        let note = format!("Saved look of {}.", look.from);
        let d = if d.trim().is_empty() { note } else { format!("{} {note}", d.trim_end()) };
        want["DESCRIPTION"] = Value::from(d.clone());
        edits.push((m.val.0, m.val.1, serde_json::to_string(&d).map_err(|e| e.to_string())?));
    }
    edits.sort_by_key(|e| std::cmp::Reverse(e.0));
    let mut new_json = json.to_string();
    for (a, b, t) in edits {
        new_json.replace_range(a..b, &t);
    }
    let text = format!("{}{}{}", &src[..start], new_json, &src[end..]);
    // the videoping state
    let mut anim = serde_json::Map::new();
    for inp in &info.inputs {
        let Some(ParamValue::Anim(a)) = look.params.iter().find(|p| p.name == inp.name).map(|p| &p.value) else { continue };
        let lim: Vec<(f32, f32)> = match &inp.kind {
            InputKind::Float { min, max, .. } | InputKind::Long { min, max, .. } => vec![(*min, *max)],
            InputKind::Point2D { min, max, .. } => vec![(min[0], max[0]), (min[1], max[1])],
            _ => continue,
        };
        if a.iter().zip(&lim).any(|(a, (lo, hi))| animated(a, *lo, *hi)) {
            let mut v = serde_json::to_value(a).map_err(|e| e.to_string())?;
            tidy(&mut v);
            anim.insert(inp.name.clone(), v);
        }
    }
    let mix = match look.mix {
        Some((m, ma)) => {
            let mut m = serde_json::to_value(m).map_err(|e| e.to_string())?;
            tidy(&mut m);
            let mut ma = ma.map(serde_json::to_value).transpose().map_err(|e| e.to_string())?;
            if let Some(v) = ma.as_mut() {
                tidy(v);
            }
            Some((m, ma))
        }
        None => None,
    };
    let text = crate::favorites::with_videoping(&text, |m| {
        m.insert("from".into(), Value::from(look.from.clone()));
        m.insert("saved".into(), Value::from(look.saved.clone()));
        m.insert("bpm".into(), Value::from((look.bpm as f64 * 100.0).round() / 100.0));
        if anim.is_empty() {
            m.remove("anim");
        } else {
            m.insert("anim".into(), Value::Object(anim.clone()));
        }
        m.remove("mix");
        m.remove("mix_anim");
        if let Some((mx, ma)) = &mix {
            m.insert("mix".into(), mx.clone());
            if let Some(ma) = ma {
                m.insert("mix_anim".into(), ma.clone());
            }
        }
        if look.favorites.is_empty() {
            m.remove("favorites");
        } else {
            m.insert("favorites".into(), Value::from(look.favorites.clone()));
        }
    })?;
    // check: everything but VIDEOPING as expected (with_videoping checked its own part)
    let mut got = crate::isf::header(&text)?;
    if let Some(o) = got.as_object_mut() {
        o.remove("VIDEOPING");
    }
    if let Some(o) = want.as_object_mut() {
        o.remove("VIDEOPING");
    }
    if got != want {
        return Err("save as: could not change the header safely".into());
    }
    // the code itself stays as it is
    if text[text.find("*/").unwrap_or(0)..] != src[end..] {
        return Err("save as: the code would change".into());
    }
    Ok(text)
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::state::{LoopMode, MixType, PlayMode};

    const SRC: &str = "/*{\n  \"DESCRIPTION\": \"Big pixels.\",\n  \"INPUTS\": [\n    { \"NAME\": \"inputImage\", \"TYPE\": \"image\" },\n    { \"NAME\": \"size\", \"LABEL\": \"Size\", \"TYPE\": \"float\", \"DEFAULT\": 12.0, \"MIN\": 1.0, \"MAX\": 600.0,\n      \"DESCRIPTION\": \"How big.\" },\n    { \"NAME\": \"shape\", \"TYPE\": \"long\", \"VALUES\": [0, 1], \"LABELS\": [\"a\", \"b\"] },\n    { \"NAME\": \"on\", \"TYPE\": \"bool\", \"DEFAULT\": false },\n    { \"NAME\": \"tint\", \"TYPE\": \"color\", \"DEFAULT\": [1.0, 1.0, 1.0, 1.0] }\n  ]\n}*/\nvoid main() { gl_FragColor = IMG_THIS_PIXEL(inputImage); }\n";

    fn info() -> IsfInfo {
        let dir = std::env::temp_dir().join(format!("videoping-look-test-{}", std::process::id()));
        std::fs::create_dir_all(&dir).unwrap();
        let p = dir.join("pix.fs");
        std::fs::write(&p, SRC).unwrap();
        let (i, _) = crate::isf::parse_info(&p).unwrap();
        let _ = std::fs::remove_dir_all(&dir);
        i
    }

    #[test]
    fn copy_with_the_current_values() {
        let info = info();
        let mut params = crate::isf::default_params(&info);
        for p in params.iter_mut() {
            match (p.name.as_str(), &mut p.value) {
                ("size", ParamValue::Anim(a)) => {
                    a[0].value = 40.0;
                    a[0].lo = 20.0;
                    a[0].hi = 80.0;
                    a[0].mode = PlayMode::Forward;
                    a[0].loop_mode = LoopMode::Bounce;
                }
                ("shape", ParamValue::Anim(a)) => a[0].value = 1.0,
                ("on", ParamValue::Bool(b)) => *b = true,
                ("tint", ParamValue::Color(c)) => *c = [1.0, 0.5, 0.25, 1.0],
                _ => {}
            }
        }
        let mix = Mix { mix_type: MixType::Add, amount: 0.6, rgb: [true, false, true] };
        let look = Look { params: &params, mix: Some((&mix, None)), from: "pix.fs".into(), saved: "2026-12-05 21:40".into(), bpm: 128.0, favorites: vec!["size".into()] };
        let out = save_as(SRC, &info, &look).unwrap();
        let h = crate::isf::header(&out).unwrap();
        assert_eq!(h["INPUTS"][1]["DEFAULT"], 40.0);
        assert_eq!(h["INPUTS"][2]["DEFAULT"], 1); // inserted (it had none)
        assert_eq!(h["INPUTS"][3]["DEFAULT"], true);
        assert_eq!(h["INPUTS"][4]["DEFAULT"], serde_json::json!([1.0, 0.5, 0.25, 1.0]));
        assert_eq!(h["DESCRIPTION"], "Big pixels. Saved look of pix.fs.");
        assert_eq!(h["VIDEOPING"]["from"], "pix.fs");
        assert_eq!(h["VIDEOPING"]["bpm"], 128.0);
        assert_eq!(h["VIDEOPING"]["favorites"], serde_json::json!(["size"]));
        assert_eq!(h["VIDEOPING"]["mix"]["amount"], 0.6);
        // only the animated input is in anim
        assert!(h["VIDEOPING"]["anim"].get("size").is_some());
        assert!(h["VIDEOPING"]["anim"].get("shape").is_none());
        // the layout stays: the input lines and the code
        assert!(out.contains("{ \"NAME\": \"size\", \"LABEL\": \"Size\", \"TYPE\": \"float\", \"DEFAULT\": 40.0, \"MIN\": 1.0, \"MAX\": 600.0,\n      \"DESCRIPTION\": \"How big.\" }"), "{out}");
        assert!(out.ends_with("void main() { gl_FragColor = IMG_THIS_PIXEL(inputImage); }\n"));
        // loaded again: the same values and the animation
        let dir = std::env::temp_dir().join(format!("videoping-look-test2-{}", std::process::id()));
        std::fs::create_dir_all(&dir).unwrap();
        let p = dir.join("pix dots.fs");
        std::fs::write(&p, &out).unwrap();
        let (i2, _) = crate::isf::parse_info(&p).unwrap();
        let _ = std::fs::remove_dir_all(&dir);
        let back = crate::isf::default_params(&i2);
        let size = back.iter().find(|p| p.name == "size").unwrap();
        let ParamValue::Anim(a) = &size.value else { panic!() };
        assert_eq!((a[0].value, a[0].lo, a[0].hi, a[0].mode, a[0].loop_mode), (40.0, 20.0, 80.0, PlayMode::Forward, LoopMode::Bounce));
        assert_eq!(i2.look.mix.as_ref().map(|m| (m.mix_type, m.amount)), Some((MixType::Add, 0.6)));
        // a copy of the copy: still one VIDEOPING key, the note not twice
        let again = save_as(&out, &i2, &Look { from: "pix dots.fs".into(), ..look }).unwrap();
        assert_eq!(again.matches("\"VIDEOPING\"").count(), 1);
        assert_eq!(crate::isf::header(&again).unwrap()["DESCRIPTION"], "Big pixels. Saved look of pix dots.fs.");
    }

    #[test]
    fn numbers() {
        assert_eq!(num(12.0), "12.0");
        assert_eq!(num(0.25), "0.25");
        assert_eq!(num(-0.0), "0.0");
        assert_eq!(num(1.0 / 3.0), "0.3333");
    }
}
