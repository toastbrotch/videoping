//! Shader documentation, from the ISF header (isf-extensions.md) or, for shaders that have one,
//! a markdown file next to the shader (`chaos-feedback.fs` + `chaos-feedback.md`). Read-only;
//! re-read when the file changes.
//!
//! The header (videoping's ISF extensions, usable by any host):
//! - `DESCRIPTION` (standard ISF): one paragraph; hover text in the finder
//! - `FOOTPRINT`: light / medium / heavy, how much of a frame it takes (the same three steps as
//!   the resource meter); the meter's bars, greyed, next to the shader name in the finder
//! - `DESCRIPTION` in an input: what the slider does; hover text of the parameter
//! - `DOC`: markdown, a list of lines (or one string): the text of the "?" window, with the slider
//!   table built from the inputs after its intro
//!
//! From an .md (when the header has none of DOC, FOOTPRINT, input DESCRIPTIONs; features.md "shader
//! documentation"): the first paragraph after the `# title`, the slider table
//! `| **Label** | range | default | what it does |`, the whole text.

use std::collections::HashMap;
use std::path::{Path, PathBuf};
use std::rc::Rc;
use std::time::{Duration, Instant, SystemTime};

#[derive(Debug, Default)]
pub struct Doc {
    pub title: String,
    /// the first paragraph (plain text)
    pub summary: String,
    /// the text as shown in the window: tables with long text cells as lists (table cells
    /// do not wrap in the viewer)
    pub view: String,
    /// parameter label -> description (plain text, with range / default)
    pub params: HashMap<String, String>,
    /// FOOTPRINT as the meter's level: 1 light, 2 medium, 3 heavy
    pub footprint: Option<u8>,
}

impl Doc {
    pub fn param(&self, label: &str, name: &str) -> Option<&str> {
        self.params.get(label).or_else(|| self.params.get(name)).map(|s| s.as_str())
    }
}

/// The .md file that belongs to a shader.
pub fn md_path(shader: &Path) -> PathBuf {
    shader.with_extension("md")
}

/// Markdown inline marks away: **bold**, *italic*, `code`, [text](link) -> text.
pub fn plain(s: &str) -> String {
    let mut out = String::with_capacity(s.len());
    let mut chars = s.chars().peekable();
    while let Some(c) = chars.next() {
        match c {
            '*' | '`' => {}
            '_' if out.ends_with(' ') || out.is_empty() || chars.peek().is_none_or(|n| n.is_whitespace() || n.is_ascii_punctuation()) => {}
            '[' => {
                // [text](link) -> text
                let mut text = String::new();
                let mut closed = false;
                for c in chars.by_ref() {
                    if c == ']' {
                        closed = true;
                        break;
                    }
                    text.push(c);
                }
                out.push_str(&text);
                if closed && chars.peek() == Some(&'(') {
                    for c in chars.by_ref() {
                        if c == ')' {
                            break;
                        }
                    }
                }
            }
            _ => out.push(c),
        }
    }
    out.trim().to_string()
}

fn cells(line: &str) -> Vec<String> {
    let t = line.trim().trim_start_matches('|').trim_end_matches('|');
    t.split('|').map(|c| c.trim().to_string()).collect()
}

/// Tables whose rows have a long cell (> 50 characters) become lists:
/// `- **Label** · range · default — what it does` (header names before the middle cells).
pub fn view_text(text: &str) -> String {
    let lines: Vec<&str> = text.lines().collect();
    let mut out: Vec<String> = vec![];
    let mut i = 0;
    while i < lines.len() {
        let is_row = |l: &str| l.trim_start().starts_with('|');
        if !is_row(lines[i]) {
            out.push(lines[i].to_string());
            i += 1;
            continue;
        }
        let start = i;
        while i < lines.len() && is_row(lines[i]) {
            i += 1;
        }
        let rows: Vec<Vec<String>> = lines[start..i].iter().map(|l| cells(l)).collect();
        let is_sep = |r: &Vec<String>| r.iter().all(|x| x.chars().all(|c| c == '-' || c == ':' || c == ' '));
        let long = rows.iter().any(|r| r.iter().any(|c| c.chars().count() > 50));
        if !long || rows.len() < 2 || !is_sep(&rows[1]) {
            out.extend(lines[start..i].iter().map(|l| l.to_string()));
            continue;
        }
        let head = &rows[0];
        for r in rows.iter().skip(2) {
            if r.is_empty() {
                continue;
            }
            let first = if r[0].starts_with("**") { r[0].clone() } else { format!("**{}**", r[0]) };
            let mut line = format!("- {first}");
            let n = r.len();
            for (k, c) in r.iter().enumerate().take(n.saturating_sub(1)).skip(1) {
                if c.is_empty() {
                    continue;
                }
                let h = head.get(k).map(|h| plain(h).to_lowercase()).unwrap_or_default();
                line += &if h.is_empty() || h == "range" { format!(" · {c}") } else { format!(" · {h} {c}") };
            }
            if n > 1 {
                line += &format!(" — {}", r[n - 1]);
            }
            out.push(line);
        }
    }
    out.join("\n")
}

pub fn parse(md: &Path, text: &str) -> Doc {
    let _ = md;
    let mut d = Doc { view: view_text(text), ..Default::default() };
    let mut header: Vec<String> = vec![];
    let mut para: Vec<String> = vec![];
    let mut seen_title = false;
    for line in text.lines() {
        let t = line.trim();
        if let Some(h) = t.strip_prefix("# ") {
            if d.title.is_empty() {
                d.title = plain(h);
                seen_title = true;
                continue;
            }
        }
        // the first paragraph after the title
        if d.summary.is_empty() && (seen_title || d.title.is_empty()) {
            let block = t.is_empty() || t.starts_with('#') || t.starts_with('|') || t.starts_with('>') || t.starts_with("```");
            if block {
                if !para.is_empty() {
                    d.summary = plain(&para.join(" "));
                }
            } else {
                para.push(t.to_string());
            }
        }
        if t.starts_with('>') {
            continue;
        }
        if t.starts_with('|') {
            let c = cells(t);
            if c.iter().all(|x| x.chars().all(|ch| ch == '-' || ch == ':' || ch == ' ')) {
                continue; // |---|---|
            }
            // a parameter row: the first cell bold
            let first = &c[0];
            if first.starts_with("**") && first.ends_with("**") && first.len() > 4 && c.len() >= 2 {
                let label = first[2..first.len() - 2].trim().to_string();
                let desc = plain(c.last().unwrap());
                // the cells between: range, default ... with their column names
                let extra: Vec<String> = c[1..c.len() - 1]
                    .iter()
                    .enumerate()
                    .filter(|(_, v)| !v.is_empty())
                    .map(|(i, v)| match header.get(i + 1) {
                        Some(h) if !h.is_empty() => format!("{}: {}", plain(h).to_lowercase(), plain(v)),
                        _ => plain(v),
                    })
                    .collect();
                let full = if extra.is_empty() { desc } else { format!("{desc}\n({})", extra.join(", ")) };
                d.params.entry(label).or_insert(full);
            } else {
                header = c;
            }
        } else if !t.is_empty() {
            header.clear();
        }
    }
    if d.summary.is_empty() && !para.is_empty() {
        d.summary = plain(&para.join(" "));
    }
    d
}

/// The documentation of a shader: from its header when it has any (DESCRIPTION, FOOTPRINT, DOC, an
/// input DESCRIPTION), else from the .md next to it; None when there is none.
pub fn load(shader: &Path) -> Option<Doc> {
    let src = std::fs::read_to_string(shader).ok();
    let h = src.as_deref().and_then(|t| crate::isf::header(t).ok());
    let hd = h.as_ref().map(HeaderDoc::from_json).unwrap_or_default();
    if hd.has_extensions() {
        return Some(from_header(shader, &hd));
    }
    let md = md_path(shader);
    if let Ok(t) = std::fs::read_to_string(&md) {
        return Some(parse(&md, &t));
    }
    (!hd.description.is_empty()).then(|| from_header(shader, &hd))
}

/// For the ai and MCP: the documentation as text (FOOTPRINT and DOC from the header, or the .md),
/// and each input's description by NAME. The header itself comes with the shader text.
pub fn for_ai(shader: &Path) -> (Option<String>, HashMap<String, String>) {
    let src = std::fs::read_to_string(shader).ok();
    let hd = src.as_deref().and_then(|t| crate::isf::header(t).ok()).as_ref().map(HeaderDoc::from_json).unwrap_or_default();
    let descs: HashMap<String, String> = hd.inputs.iter().filter(|i| !i.description.is_empty()).map(|i| (i.name.clone(), i.description.clone())).collect();
    if hd.has_extensions() {
        let mut t = vec![];
        if let Some(f) = hd.footprint {
            t.push(format!("FOOTPRINT: {}", FOOTPRINTS[f as usize - 1]));
        }
        if !hd.doc.is_empty() {
            t.push(hd.doc.join("\n"));
        }
        return ((!t.is_empty()).then(|| t.join("\n\n")), descs);
    }
    (std::fs::read_to_string(md_path(shader)).ok(), descs)
}

/// What a header documents (isf-extensions.md).
#[derive(Default, Debug)]
pub struct HeaderDoc {
    pub description: String,
    /// 1 light, 2 medium, 3 heavy
    pub footprint: Option<u8>,
    pub doc: Vec<String>,
    pub inputs: Vec<InputDoc>,
}

#[derive(Default, Debug)]
pub struct InputDoc {
    pub name: String,
    pub label: String,
    pub description: String,
    /// range and default as text ("1 – 600", "12")
    pub range: String,
    pub default: String,
}

impl HeaderDoc {
    pub fn from_json(h: &serde_json::Value) -> HeaderDoc {
        let s = |v: Option<&serde_json::Value>| v.and_then(|x| x.as_str()).unwrap_or("").trim().to_string();
        let doc = match h.get("DOC") {
            Some(serde_json::Value::Array(a)) => a.iter().map(|x| x.as_str().unwrap_or("").to_string()).collect(),
            Some(serde_json::Value::String(t)) => t.lines().map(|l| l.to_string()).collect(),
            _ => vec![],
        };
        let inputs = h
            .get("INPUTS")
            .and_then(|v| v.as_array())
            .map(|a| {
                a.iter()
                    .filter(|i| !matches!(i.get("TYPE").and_then(|t| t.as_str()), Some("image" | "audio")))
                    .filter_map(|i| {
                        let name = s(i.get("NAME"));
                        if name.is_empty() {
                            return None;
                        }
                        let label = Some(s(i.get("LABEL"))).filter(|l| !l.is_empty()).unwrap_or_else(|| name.clone());
                        let (range, default) = range_default(i);
                        Some(InputDoc { name, label, description: s(i.get("DESCRIPTION")), range, default })
                    })
                    .collect()
            })
            .unwrap_or_default();
        HeaderDoc { description: s(h.get("DESCRIPTION")), footprint: footprint_level(&s(h.get("FOOTPRINT"))), doc, inputs }
    }

    /// Any of videoping's documentation keys (beyond the standard DESCRIPTION).
    pub fn has_extensions(&self) -> bool {
        self.footprint.is_some() || !self.doc.is_empty() || self.inputs.iter().any(|i| !i.description.is_empty())
    }
}

fn num(v: Option<&serde_json::Value>) -> Option<f64> {
    v.and_then(|x| x.as_f64().or_else(|| x.as_bool().map(|b| if b { 1.0 } else { 0.0 })))
}

/// 12.0 -> "12", 0.25 -> "0.25"
fn fmt_num(x: f64) -> String {
    let t = format!("{:.4}", x);
    let t = t.trim_end_matches('0').trim_end_matches('.');
    if t == "-0" { "0".into() } else { t.to_string() }
}

/// Range and default of an input as the slider table shows them.
fn range_default(i: &serde_json::Value) -> (String, String) {
    let ty = i.get("TYPE").and_then(|t| t.as_str()).unwrap_or("float");
    let min = num(i.get("MIN"));
    let max = num(i.get("MAX"));
    let def = num(i.get("DEFAULT"));
    let span = || match (min, max) {
        (Some(a), Some(b)) => format!("{} – {}", fmt_num(a), fmt_num(b)),
        _ => String::new(),
    };
    match ty {
        "bool" => ("on/off".into(), if def.unwrap_or(0.0) != 0.0 { "on".into() } else { "off".into() }),
        "event" => ("button".into(), String::new()),
        "color" => {
            let c: Vec<f64> = i.get("DEFAULT").and_then(|v| v.as_array()).map(|a| a.iter().filter_map(|x| x.as_f64()).collect()).unwrap_or_default();
            let hex = if c.len() >= 3 { format!("#{:02x}{:02x}{:02x}", (c[0].clamp(0.0, 1.0) * 255.0).round() as u8, (c[1].clamp(0.0, 1.0) * 255.0).round() as u8, (c[2].clamp(0.0, 1.0) * 255.0).round() as u8) } else { String::new() };
            ("color".into(), hex)
        }
        "point2D" => {
            let p: Vec<String> = i.get("DEFAULT").and_then(|v| v.as_array()).map(|a| a.iter().filter_map(|x| x.as_f64()).map(fmt_num).collect()).unwrap_or_default();
            ("x, y".into(), if p.is_empty() { String::new() } else { format!("({})", p.join(", ")) })
        }
        "long" => {
            let labels: Vec<String> = i.get("LABELS").and_then(|v| v.as_array()).map(|a| a.iter().map(|x| x.as_str().unwrap_or("").to_string()).collect()).unwrap_or_default();
            let values: Vec<f64> = i.get("VALUES").and_then(|v| v.as_array()).map(|a| a.iter().filter_map(|x| x.as_f64()).collect()).unwrap_or_default();
            if labels.is_empty() {
                (span(), def.map(fmt_num).unwrap_or_default())
            } else {
                let d = def.and_then(|d| values.iter().position(|v| *v == d)).and_then(|k| labels.get(k).cloned()).or_else(|| def.map(fmt_num)).unwrap_or_default();
                ("choice".into(), d)
            }
        }
        _ => (span(), def.map(fmt_num).unwrap_or_default()),
    }
}

/// "pixelate" / "optical-feedback-keyer" -> "Pixelate" / "Optical feedback keyer"
fn title_of(shader: &Path) -> String {
    let n = crate::isf::display_name(shader).replace(['-', '_'], " ");
    let mut c = n.chars();
    c.next().map(|f| f.to_uppercase().collect::<String>() + c.as_str()).unwrap_or_default()
}

/// The values of FOOTPRINT, the meter's steps (isf-extensions.md).
pub const FOOTPRINTS: [&str; 3] = ["light", "medium", "heavy"];

/// What a step means, for the hover text.
pub const FOOTPRINT_MEANING: [&str; 3] = [
    "light: hardly counts, many can run together",
    "medium: noticeable, a few at once",
    "heavy: takes a large part of a frame on a laptop GPU",
];

/// "heavy" -> 3 (any case); None for anything else.
pub fn footprint_level(s: &str) -> Option<u8> {
    FOOTPRINTS.iter().position(|f| f.eq_ignore_ascii_case(s.trim())).map(|i| i as u8 + 1)
}

/// The doc from a header: the intro (DOC up to its first heading, else DESCRIPTION), the footprint,
/// the slider table from the inputs, the rest of DOC.
pub fn from_header(shader: &Path, h: &HeaderDoc) -> Doc {
    let split = h.doc.iter().position(|l| l.trim_start().starts_with('#')).unwrap_or(h.doc.len());
    let intro = h.doc[..split].join("\n");
    let rest = h.doc[split..].join("\n");
    let mut text = vec![];
    text.push(if intro.trim().is_empty() { h.description.clone() } else { intro.trim().to_string() });
    if let Some(f) = h.footprint {
        text.push(format!("**Footprint:** {}", FOOTPRINT_MEANING[f as usize - 1]));
    }
    if !h.inputs.is_empty() {
        let cell = |t: &str| t.replace('|', "\\|").replace('\n', " ");
        let mut t = vec!["## Sliders".to_string(), String::new(), "| Slider | Range | Default | What it does |".into(), "|---|---|---|---|".into()];
        for i in &h.inputs {
            t.push(format!("| **{}** | {} | {} | {} |", cell(&i.label), cell(&i.range), cell(&i.default), cell(&i.description)));
        }
        text.push(t.join("\n"));
    }
    if !rest.trim().is_empty() {
        text.push(rest.trim().to_string());
    }
    let view = view_text(&text.join("\n\n"));
    let mut params = HashMap::new();
    for i in &h.inputs {
        if i.description.is_empty() {
            continue;
        }
        let extra: Vec<String> = [("range", &i.range), ("default", &i.default)].iter().filter(|(_, v)| !v.is_empty()).map(|(k, v)| format!("{k}: {v}")).collect();
        let full = if extra.is_empty() { i.description.clone() } else { format!("{}\n({})", i.description, extra.join(", ")) };
        params.entry(i.label.clone()).or_insert(full);
    }
    Doc {
        title: title_of(shader),
        summary: plain(&h.description),
        view,
        params,
        footprint: h.footprint,
    }
}

struct Entry {
    checked: Instant,
    mtime: (Option<SystemTime>, Option<SystemTime>),
    doc: Option<Rc<Doc>>,
}

/// The docs of all shaders seen, re-read when the .md changes (checked at most once a second).
#[derive(Default)]
pub struct Docs {
    map: HashMap<PathBuf, Entry>,
}

impl Docs {
    pub fn get(&mut self, shader: &Path) -> Option<Rc<Doc>> {
        let now = Instant::now();
        if let Some(e) = self.map.get(shader) {
            if now.duration_since(e.checked) < Duration::from_secs(1) {
                return e.doc.clone();
            }
        }
        let md = md_path(shader);
        let mt = |p: &Path| std::fs::metadata(p).and_then(|m| m.modified()).ok();
        let mtime = (mt(shader), mt(&md));
        if let Some(e) = self.map.get_mut(shader) {
            e.checked = now;
            if e.mtime == mtime {
                return e.doc.clone();
            }
        }
        let doc = load(shader).map(Rc::new);
        self.map.insert(shader.to_path_buf(), Entry { checked: now, mtime, doc: doc.clone() });
        doc
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn parse_doc() {
        let md = "# Chaos Feedback\n\n`chaos.fs` is an ISF effect: a **black-and-white** loop, see [videoskillet](https://x.y) (MIT).\nSecond line.\n\n1. list\n\n> ⚠️ **Flashing:** with *Haerte* high it flips.\n\n## Sliders\n\n| Slider | Range | Default | What it does |\n|---|---|---|---|\n| **Feedback-Gain (<0 = invers)** | -2 – 2 | -1.05 | Gain of the *loop*. |\n| **Reset** | on/off | off | Empties it. |\n\n| Value | Name |\n|---|---|\n| 1 | Mono |\n";
        let d = parse(Path::new("a.md"), md);
        assert_eq!(d.title, "Chaos Feedback");
        assert_eq!(d.summary, "chaos.fs is an ISF effect: a black-and-white loop, see videoskillet (MIT). Second line.");
        assert_eq!(d.param("Feedback-Gain (<0 = invers)", "x"), Some("Gain of the loop.\n(range: -2 – 2, default: -1.05)"));
        assert_eq!(d.param("nope", "Reset"), Some("Empties it.\n(range: on/off, default: off)"));
        assert_eq!(d.params.len(), 2);
        // the slider table (long cells) as a list, the short table stays
        let v = view_text("| Slider | Range | Default | What it does |\n|---|---|---|---|\n| **Gain** | -2 – 2 | -1.05 | Gain of the loop, negative inverts every generation. |\n\n| Value | Name |\n|---|---|\n| 1 | Mono |");
        assert_eq!(v, "- **Gain** · -2 – 2 · default -1.05 — Gain of the loop, negative inverts every generation.\n\n| Value | Name |\n|---|---|\n| 1 | Mono |");
    }

    #[test]
    fn doc_from_header() {
        let h: serde_json::Value = serde_json::from_str(r###"{
          "DESCRIPTION": "Big **pixels**.",
          "FOOTPRINT": "Heavy",
          "INPUTS": [
            { "NAME": "inputImage", "TYPE": "image" },
            { "NAME": "size", "LABEL": "Pixel size (px)", "TYPE": "float", "DEFAULT": 12.0, "MIN": 1.0, "MAX": 600.0,
              "DESCRIPTION": "Size of the pixels." },
            { "NAME": "shape", "LABEL": "Shape", "TYPE": "long", "DEFAULT": 1, "VALUES": [0, 1], "LABELS": ["squares", "dots"],
              "DESCRIPTION": "squares | dots" },
            { "NAME": "on", "TYPE": "bool", "DEFAULT": true },
            { "NAME": "gap", "LABEL": "Gap color", "TYPE": "color", "DEFAULT": [1.0, 0.5, 0.0, 1.0] }
          ],
          "DOC": ["Intro line.", "", "## Tips", "", "- a tip"]
        }"###).unwrap();
        let hd = HeaderDoc::from_json(&h);
        assert!(hd.has_extensions());
        assert_eq!(hd.inputs.len(), 4);
        assert_eq!((hd.inputs[0].range.as_str(), hd.inputs[0].default.as_str()), ("1 – 600", "12"));
        assert_eq!((hd.inputs[1].range.as_str(), hd.inputs[1].default.as_str()), ("choice", "dots"));
        assert_eq!((hd.inputs[2].label.as_str(), hd.inputs[2].default.as_str()), ("on", "on"));
        assert_eq!(hd.inputs[3].default, "#ff8000");
        let d = from_header(Path::new("x/optical-feedback.fs"), &hd);
        assert_eq!(d.title, "Optical feedback");
        assert_eq!(d.summary, "Big pixels.");
        assert_eq!(d.footprint, Some(3));
        assert_eq!(d.param("Pixel size (px)", "size"), Some("Size of the pixels.\n(range: 1 – 600, default: 12)"));
        // the intro, the footprint, the slider table, then the rest of DOC
        let (i, w, t, r) = (d.view.find("Intro line.").unwrap(), d.view.find("**Footprint:** heavy").unwrap(), d.view.find("## Sliders").unwrap(), d.view.find("## Tips").unwrap());
        assert!(i < w && w < t && t < r, "{}", d.view);
        assert!(d.view.contains("| **Shape** | choice | dots | squares \\| dots |"), "{}", d.view);
        // DOC as one string; no DOC: the DESCRIPTION is the intro
        let h2: serde_json::Value = serde_json::from_str(r#"{ "DESCRIPTION": "Only this.", "DOC": "a\nb" }"#).unwrap();
        assert_eq!(HeaderDoc::from_json(&h2).doc, vec!["a", "b"]);
        let h3: serde_json::Value = serde_json::from_str(r#"{ "DESCRIPTION": "Only this." }"#).unwrap();
        let hd3 = HeaderDoc::from_json(&h3);
        assert!(!hd3.has_extensions());
        assert!(from_header(Path::new("a.fs"), &hd3).view.starts_with("Only this."));
    }

    /// The pack documents every shader in its header (isf-extensions.md); no .md files.
    #[test]
    fn pack_is_documented_in_the_headers() {
        let mut n = 0;
        for dir in ["isf-pack/generators", "isf-pack/effects"] {
            for e in std::fs::read_dir(dir).unwrap() {
                let p = e.unwrap().path();
                assert_ne!(p.extension().and_then(|x| x.to_str()), Some("md"), "{}: the documentation belongs into the header", p.display());
                if p.extension().and_then(|x| x.to_str()) != Some("fs") {
                    continue;
                }
                n += 1;
                let h = crate::isf::header(&std::fs::read_to_string(&p).unwrap()).unwrap();
                let hd = HeaderDoc::from_json(&h);
                assert!(!hd.description.is_empty(), "{}: no DESCRIPTION", p.display());
                assert!(hd.footprint.is_some(), "{}: no FOOTPRINT (light / medium / heavy)", p.display());
                for i in &hd.inputs {
                    assert!(!i.description.is_empty(), "{}: input {} has no DESCRIPTION", p.display(), i.name);
                }
                if let Some(d) = h.get("DOC") {
                    assert!(d.as_array().is_some_and(|a| a.iter().all(|l| l.is_string())), "{}: DOC is a list of strings", p.display());
                }
            }
        }
        assert!(n > 40);
    }

    #[test]
    fn plain_keeps_snake_case() {
        assert_eq!(plain("uses my_param and _x_"), "uses my_param and x");
    }
}
