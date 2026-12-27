//! The ai of the "midi mapping" tab (features.md "a midi mapping made by the ai"): a chat that maps
//! the selected controller. It does not trust what it knows about a device: it asks the user to move
//! or press a control and reads the message (`listen`); for a pad grid three corners, the rest it
//! works out. The result is a normal profile (midi.rs), editable in the tab. Child module of app; the
//! chat engine is ai_tab.rs (`Which::Midi`).

use super::*;
use crate::control::Kind;
use crate::mcp::ToolResult;
use crate::midi::{Binding, Capture, Feedback, Mode, Msg};
use serde_json::{json, Value as J};

pub(super) const AI_SYSTEM: &str = "You are the assistant in videoping's \"midi mapping\" tab. videoping is live VJ software; you map the \
user's MIDI controller (the device selected in the tab, see each message's [device: ...] line) to videoping's control addresses. \
The bindings you write appear in the tab's table at once and are saved by themselves; the user can edit them there.\n\
\n\
How to work:\n\
- Do not trust what you know about a controller's note / cc numbers or LED values: they differ between models and firmware. \
Ask the user to move or press one control, and call `listen` in the same answer; it returns what the device sent. Say exactly \
which control (\"press the top left pad\", \"move the first fader all the way\"). One control per listen.\n\
- A pad grid: ask for the top left pad, then the top right pad, then the bottom left pad (three listens), work out the \
numbering of the rest (the step between columns and between rows), tell the user in one line how you read the grid (e.g. \"8 x 8, \
notes 56..63 in the top row, rows step down by 8\"). After writing the bindings, ask the user to press any pad to check, `listen`, \
and say which binding it hit. A row of faders or knobs: the first and the last one (and one in between if the numbers do not \
step by 1).\n\
- Modes: a pad / button = trigger (fires once), toggle (on / off) or momentary (on while held); a fader or knob = absolute; an \
endless encoder (sends 1 / 127 or 63 / 65 when turned) = relative. Ranges (mix, brightness, parameters) need a fader, knob or \
encoder, not a pad. Choice addresses (e.g. mixtype) can not be mapped yet.\n\
- LEDs: feedback makes a control show the state. onoff = velocity `on` when on, `off` when off; range = the value 0..127 \
(rings, motor faders); values = a color per state of a choice (slot pads: feedback_address /page/slot/N/state with the states \
empty, loaded, L1, L2, L3). Which velocity gives which color depends on the device: try with `led_test` and ask the user what \
they see, then use those values. videoping's colors: layer 1 blue, layer 2 green, layer 3 orange; selected / active things plum \
(or the device's closest color); errors / blackout / record red.\n\
- Slots: /page/slot/N follows the prepare page shown (a controller usually wants that); slots count top-down per column of the \
prepare grid (its size is in the [device ...] line). /slot/N is a fixed slot. /layer/N/... is whatever plays in layer N.\n\
- `addresses` lists what exists; layer and slot addresses work also when nothing is there right now.\n\
- Write all bindings of one part in one `set_bindings` (it replaces bindings of the same controls); do not remove bindings the \
user did not ask about. Look at `bindings` first when the profile is not empty.\n\
- Keep your messages short: one instruction at a time while mapping, then one line of what you wrote.";

pub(super) fn ai_tools() -> J {
    let control = json!({
        "type": "object",
        "properties": {
            "channel": { "type": "integer", "description": "MIDI channel 1..16" },
            "note": { "type": "integer", "description": "note number 0..127 (a pad / key); give note or cc" },
            "cc": { "type": "integer", "description": "control change number 0..127 (a fader, knob, encoder, or a button that sends cc)" }
        },
        "required": ["channel"]
    });
    json!([
        { "name": "device", "description": "The selected device: its port name, its profile (or none), how many bindings, whether it has LEDs (a MIDI output).", "inputSchema": { "type": "object", "properties": {} } },
        { "name": "listen", "description": "Wait until the user moves or presses a control on the selected device and return what it sent (channel, note / cc, values, press / release). Tell the user in your text what to do before calling it. While listening, the controls do not trigger their bindings. Ends 0.8 s after the last message, or after `seconds` (default 20) without any.", "inputSchema": { "type": "object", "properties": { "seconds": { "type": "number", "description": "how long to wait for the first message (default 20, max 60)" } } } },
        { "name": "bindings", "description": "The bindings of the device's profile: channel, note / cc, mode, address, feedback.", "inputSchema": { "type": "object", "properties": {} } },
        { "name": "set_bindings", "description": "Add bindings to the device's profile (made when there is none). A binding of the same control (channel + note / cc) is replaced. mode and feedback can be left out: then they follow the address (a trigger / toggle address on a pad: trigger / toggle with onoff 0 / 127; a range on a cc: absolute with range).", "inputSchema": { "type": "object", "properties": { "bindings": { "type": "array", "items": {
            "type": "object",
            "properties": {
                "channel": { "type": "integer", "description": "1..16" },
                "note": { "type": "integer" },
                "cc": { "type": "integer" },
                "mode": { "type": "string", "enum": ["trigger", "toggle", "momentary", "absolute", "relative"] },
                "address": { "type": "string", "description": "e.g. /layer/1/mix, /page/slot/5/load, /master/blackout" },
                "feedback": { "type": "object", "description": "LEDs: {\"type\": \"none\"} | {\"type\": \"onoff\", \"off\": 0, \"on\": 127} | {\"type\": \"range\"} | {\"type\": \"values\", \"map\": {\"loaded\": 5, \"L1\": 45}, \"other\": 0}" },
                "feedback_address": { "type": "string", "description": "where the LED state comes from when it is not the address (slot pads: /page/slot/N/state)" }
            },
            "required": ["channel", "address"]
        } } }, "required": ["bindings"] } },
        { "name": "remove_bindings", "description": "Remove the bindings of these controls, or all of the profile's bindings with all = true.", "inputSchema": { "type": "object", "properties": { "controls": { "type": "array", "items": control }, "all": { "type": "boolean" } } } },
        { "name": "addresses", "description": "videoping's control addresses that can be mapped (address, kind, meaning), optionally filtered by a substring of the address or its meaning.", "inputSchema": { "type": "object", "properties": { "filter": { "type": "string" } } } },
        { "name": "led_test", "description": "Light the device's LEDs to find its colors: send these values (velocity for a note, value for a cc). The normal LED feedback pauses for `seconds` (default 10), then the state is shown again. Ask the user what they see.", "inputSchema": { "type": "object", "properties": { "messages": { "type": "array", "items": {
            "type": "object",
            "properties": { "channel": { "type": "integer" }, "note": { "type": "integer" }, "cc": { "type": "integer" }, "value": { "type": "integer", "description": "0..127" } },
            "required": ["channel", "value"]
        } }, "seconds": { "type": "number" } }, "required": ["messages"] } }
    ])
}

/// The tools that change something (they wait for "apply" with "ask before changes").
pub(super) fn changes(name: &str) -> bool {
    matches!(name, "set_bindings" | "remove_bindings")
}

/// A running `listen`: the tool call waits until the user moved a control.
pub(super) struct Listen {
    pub call: crate::ai::ToolCall,
    pub item: usize,
    pub port: String,
    pub started: Instant,
    pub wait: f32,
}

fn mode_name(m: Mode) -> &'static str {
    match m {
        Mode::Trigger => "trigger",
        Mode::Toggle => "toggle",
        Mode::Momentary => "momentary",
        Mode::Absolute => "absolute",
        Mode::Relative => "relative",
    }
}

fn control_of(v: &J) -> Result<(u8, Msg), String> {
    let ch = v["channel"].as_u64().filter(|c| (1..=16).contains(c)).ok_or("channel 1..16 missing")? as u8 - 1;
    let n = |k: &str| v[k].as_u64().map(|x| x.min(127) as u8);
    let msg = match (n("note"), n("cc")) {
        (Some(x), None) => Msg::Note(x),
        (None, Some(x)) => Msg::Cc(x),
        _ => return Err("give either note or cc".into()),
    };
    Ok((ch, msg))
}

fn feedback_text(f: &Feedback) -> String {
    match f {
        Feedback::None => "none".into(),
        Feedback::OnOff { off, on } => format!("onoff off {off} on {on}"),
        Feedback::Range => "range".into(),
        Feedback::Values { map, other } => format!("values {} other {other}", map.iter().map(|(k, v)| format!("{k}={v}")).collect::<Vec<_>>().join(" ")),
    }
}

fn binding_text(b: &Binding) -> String {
    let fa = b.feedback_addr.as_ref().map(|a| format!(" (from {a})")).unwrap_or_default();
    format!("ch {} {} · {} · {} · feedback {}{fa}", b.channel + 1, crate::midi::msg_text(b.msg), mode_name(b.mode), b.addr, feedback_text(&b.feedback))
}

/// What the collected messages were, grouped by control: what the model needs to write bindings.
fn listen_text(msgs: &[(u8, Msg, u8, bool)]) -> String {
    if msgs.is_empty() {
        return "nothing arrived: the user did not move a control (ask again, or check that the right device is selected)".into();
    }
    let mut keys: Vec<(u8, Msg)> = vec![];
    for (ch, m, _, _) in msgs {
        if !keys.contains(&(*ch, *m)) {
            keys.push((*ch, *m));
        }
    }
    let mut out = vec![];
    for (ch, m) in keys {
        let mine: Vec<&(u8, Msg, u8, bool)> = msgs.iter().filter(|x| x.0 == ch && x.1 == m).collect();
        let vals: Vec<u8> = mine.iter().filter(|x| !x.3 || matches!(m, Msg::Cc(_))).map(|x| x.2).collect();
        let (lo, hi) = (vals.iter().min().copied().unwrap_or(0), vals.iter().max().copied().unwrap_or(0));
        let what = match m {
            Msg::Note(_) => {
                let pressed = mine.iter().find(|x| !x.3).map(|x| x.2);
                let released = mine.iter().any(|x| x.3);
                format!("{}{}", pressed.map(|v| format!("pressed (velocity {v})")).unwrap_or("no press".into()), if released { ", released" } else { "" })
            }
            Msg::Cc(_) if mine.len() <= 2 && vals.iter().all(|v| *v == 0 || *v == 127) => "button: 127 on press, 0 on release".to_string(),
            Msg::Cc(_) if vals.iter().all(|v| matches!(v, 1 | 63 | 65 | 127)) => format!("{} messages, values {:?}: looks like an endless encoder (relative)", mine.len(), vals.iter().take(6).collect::<Vec<_>>()),
            Msg::Cc(_) => format!("{} messages, values {lo}..{hi}: a fader or knob (absolute)", mine.len()),
        };
        out.push(format!("channel {} {}: {what}", ch + 1, crate::midi::msg_text(m)));
    }
    if out.len() > 1 {
        out.push("(several controls sent: maybe the user touched two, or one control sends several messages)".into());
    }
    out.join("\n")
}

impl App {
    /// The [device: ...] line in front of every user message.
    pub(super) fn midi_ai_context(&self) -> String {
        let (cols, rows) = crate::state::grid();
        let grid = format!("prepare grid {cols} columns x {rows} rows (slots count top-down per column: slot 1..{rows} = column 1)");
        let Some(m) = self.midi.as_ref() else { return format!("[device: none; {grid}]") };
        let Some(port) = self.midi_sel_port.as_ref() else {
            return format!("[device: none selected (the user has to plug in a controller and select it on the left); {grid}]");
        };
        let prof = match m.device_profile(port) {
            Some(pi) => {
                let p = &m.profiles()[pi];
                format!("profile \"{}\" with {} bindings{}", p.name, p.bindings.len(), if p.grid.is_some() { ", a pad grid with its own orientation (notes as the user sees the pads)" } else { "" })
            }
            None => "no profile yet (set_bindings makes one named after the device)".into(),
        };
        let leds = if m.has_output(port) { "has LEDs (MIDI output)" } else { "no MIDI output: no LEDs" };
        format!("[device: {} (port \"{port}\"), {prof}, {leds}; {grid}]", crate::midi::port_base(port))
    }

    /// The bindings of the selected device's profile before a change (for undo): None = no profile.
    pub(super) fn midi_ai_snapshot(&self) -> Option<Vec<Binding>> {
        let m = self.midi.as_ref()?;
        let port = self.midi_sel_port.as_ref()?;
        m.device_profile(port).map(|pi| m.profiles()[pi].bindings.clone())
    }

    /// Undo: the profile's bindings back.
    pub(super) fn midi_ai_restore(&mut self, port: &str, before: &Option<Vec<Binding>>) -> Result<(), String> {
        let m = self.midi.as_mut().ok_or("MIDI is not running")?;
        let pi = m.device_profile(port).ok_or("the device has no profile any more")?;
        let b = before.clone().unwrap_or_default();
        m.edit_profile(pi, |p| p.bindings = b);
        Ok(())
    }

    /// Run one tool of the midi chat (all but `listen`, which waits: midi_ai_listen_*).
    pub(super) fn midi_tool(&mut self, name: &str, a: &J) -> ToolResult {
        let Some(port) = self.midi_sel_port.clone() else {
            return ToolResult::error("no device selected: the user has to plug in a controller and select it in the tab");
        };
        match name {
            "device" => ToolResult::text(self.midi_ai_context().trim_matches(|c| c == '[' || c == ']').to_string()),
            "bindings" => {
                let Some(m) = self.midi.as_ref() else { return ToolResult::error("MIDI is not running") };
                match m.device_profile(&port) {
                    None => ToolResult::text("no profile yet: no bindings"),
                    Some(pi) => {
                        let b = &m.profiles()[pi].bindings;
                        if b.is_empty() {
                            ToolResult::text("the profile has no bindings yet")
                        } else {
                            ToolResult::text(b.iter().map(binding_text).collect::<Vec<_>>().join("\n"))
                        }
                    }
                }
            }
            "addresses" => {
                let f = a["filter"].as_str().unwrap_or("").to_lowercase();
                let list: Vec<String> = self
                    .control_list()
                    .into_iter()
                    .filter(|d| d.writable && (f.is_empty() || d.addr.to_lowercase().contains(&f) || d.label.to_lowercase().contains(&f)))
                    .map(|d| {
                        let k = match &d.kind {
                            Kind::Trigger => "trigger".to_string(),
                            Kind::Toggle => "on / off".to_string(),
                            Kind::Range { min, max, .. } => format!("range {min}..{max}"),
                            Kind::Choice(c) => format!("choice {}", c.join(" ")),
                        };
                        format!("{} · {k} · {}", d.addr, d.label)
                    })
                    .collect();
                let n = list.len();
                let mut t = list.into_iter().take(300).collect::<Vec<_>>().join("\n");
                if n > 300 {
                    t += &format!("\n… {} more: use a filter", n - 300);
                }
                if t.is_empty() {
                    t = "nothing matches".into();
                }
                ToolResult::text(t)
            }
            "set_bindings" => self.midi_set_bindings(&port, a),
            "remove_bindings" => {
                let Some(m) = self.midi.as_mut() else { return ToolResult::error("MIDI is not running") };
                let Some(pi) = m.device_profile(&port) else { return ToolResult::text("no profile: nothing to remove") };
                let before = m.profiles()[pi].bindings.len();
                if a["all"].as_bool() == Some(true) {
                    m.edit_profile(pi, |p| p.bindings.clear());
                } else {
                    let mut ctl = vec![];
                    for c in a["controls"].as_array().cloned().unwrap_or_default() {
                        match control_of(&c) {
                            Ok(x) => ctl.push(x),
                            Err(e) => return ToolResult::error(e),
                        }
                    }
                    m.edit_profile(pi, |p| p.bindings.retain(|b| !ctl.contains(&(b.channel, b.msg))));
                }
                let after = m.profiles()[pi].bindings.len();
                ToolResult::text(format!("removed {} bindings, {after} left", before - after))
            }
            "led_test" => {
                let Some(m) = self.midi.as_mut() else { return ToolResult::error("MIDI is not running") };
                let mut msgs = vec![];
                for x in a["messages"].as_array().cloned().unwrap_or_default() {
                    match control_of(&x) {
                        Ok((ch, msg)) => msgs.push((ch, msg, x["value"].as_u64().unwrap_or(0).min(127) as u8)),
                        Err(e) => return ToolResult::error(e),
                    }
                }
                let secs = a["seconds"].as_f64().unwrap_or(10.0) as f32;
                match m.led_test(&port, &msgs, secs) {
                    Ok(n) => ToolResult::text(format!("sent {n} messages; the LEDs keep them for {:.0} s, then show the state again. Ask the user what they see.", secs.clamp(1.0, 30.0))),
                    Err(e) => ToolResult::error(e),
                }
            }
            _ => ToolResult::error(format!("unknown tool {name}")),
        }
    }

    fn midi_set_bindings(&mut self, port: &str, a: &J) -> ToolResult {
        let list = self.control_list();
        let mut new = vec![];
        let mut notes = vec![];
        for (i, x) in a["bindings"].as_array().cloned().unwrap_or_default().iter().enumerate() {
            let (channel, msg) = match control_of(x) {
                Ok(c) => c,
                Err(e) => return ToolResult::error(format!("binding {}: {e}", i + 1)),
            };
            let Some(addr) = x["address"].as_str().map(|s| s.trim().to_string()).filter(|s| s.starts_with('/')) else {
                return ToolResult::error(format!("binding {}: address missing", i + 1));
            };
            // the kind of the address: as it is now (a page slot as the slot shown); layer / slot
            // addresses of things that are not there right now are fine (their kind is unknown)
            let shown = self.page_slot_resolve(&addr);
            let kind = list.iter().find(|d| d.addr == addr || d.addr == shown).map(|d| d.kind.clone());
            if !list.iter().any(|d| d.addr == addr || d.addr == shown) {
                let known = ["/layer/", "/slot/", "/page/slot/", "/out/fx/", "/sel/", "/fav/"].iter().any(|p| addr.starts_with(p));
                if !known {
                    return ToolResult::error(format!("binding {}: {addr} is no address of videoping (see `addresses`)", i + 1));
                }
                notes.push(format!("{addr}: not there right now (fine for a layer / slot / effect that may come)"));
            }
            if matches!(kind, Some(Kind::Choice(_))) {
                return ToolResult::error(format!("binding {}: {addr} is a choice; choices can not be mapped yet", i + 1));
            }
            let mode = match x["mode"].as_str() {
                Some("trigger") => Mode::Trigger,
                Some("toggle") => Mode::Toggle,
                Some("momentary") => Mode::Momentary,
                Some("absolute") => Mode::Absolute,
                Some("relative") => Mode::Relative,
                Some(o) => return ToolResult::error(format!("binding {}: unknown mode {o}", i + 1)),
                None => match (&kind, msg) {
                    (Some(Kind::Toggle), _) => Mode::Toggle,
                    (Some(Kind::Range { .. }), Msg::Cc(_)) => Mode::Absolute,
                    (_, Msg::Cc(_)) if !addr.ends_with("/active") && !addr.ends_with("/load") && !addr.ends_with("/select") => Mode::Absolute,
                    (_, _) if addr.ends_with("/active") => Mode::Toggle,
                    _ => Mode::Trigger,
                },
            };
            if matches!(kind, Some(Kind::Range { .. })) && matches!(msg, Msg::Note(_)) {
                return ToolResult::error(format!("binding {}: {addr} is a range: it needs a fader, knob or encoder (cc), not a pad", i + 1));
            }
            let f = &x["feedback"];
            let feedback = match f["type"].as_str() {
                Some("none") => Feedback::None,
                Some("onoff") => Feedback::OnOff { off: f["off"].as_u64().unwrap_or(0).min(127) as u8, on: f["on"].as_u64().unwrap_or(127).min(127) as u8 },
                Some("range") => Feedback::Range,
                Some("values") => Feedback::Values {
                    map: f["map"].as_object().map(|o| o.iter().map(|(k, v)| (k.clone(), v.as_u64().unwrap_or(0).min(127) as u8)).collect()).unwrap_or_default(),
                    other: f["other"].as_u64().unwrap_or(0).min(127) as u8,
                },
                Some(o) => return ToolResult::error(format!("binding {}: unknown feedback type {o}", i + 1)),
                None => match mode {
                    Mode::Absolute | Mode::Relative => Feedback::Range,
                    _ => Feedback::OnOff { off: 0, on: 127 },
                },
            };
            let feedback_addr = x["feedback_address"].as_str().map(|s| s.trim().to_string()).filter(|s| !s.is_empty());
            new.push(Binding { channel, msg, mode, addr, feedback, feedback_addr });
        }
        if new.is_empty() {
            return ToolResult::error("no bindings given");
        }
        let Some(m) = self.midi.as_mut() else { return ToolResult::error("MIDI is not running") };
        let pi = match m.device_profile(port) {
            Some(pi) => pi,
            None => m.new_profile(port),
        };
        let n = new.len();
        m.edit_profile(pi, |p| {
            p.bindings.retain(|b| !new.iter().any(|x| x.channel == b.channel && x.msg == b.msg));
            p.bindings.extend(new);
        });
        let total = m.profiles()[pi].bindings.len();
        let name = m.profiles()[pi].name.clone();
        let mut t = format!("{n} bindings written to the profile \"{name}\" ({total} in all); the LEDs show the state now");
        if !notes.is_empty() {
            t += &format!("\n{}", notes.into_iter().take(8).collect::<Vec<_>>().join("\n"));
        }
        ToolResult::text(t)
    }

    /// Start a `listen`: the device's messages are collected from now on.
    pub(super) fn midi_listen_start(&mut self, call: crate::ai::ToolCall, item: usize) -> Result<(), String> {
        let port = self.midi_sel_port.clone().ok_or("no device selected: the user has to plug in a controller and select it in the tab")?;
        let m = self.midi.as_mut().ok_or("MIDI is not running")?;
        m.learn = None;
        m.capture = Some(Capture { port: port.clone(), msgs: vec![], last: None });
        let wait = call.input["seconds"].as_f64().unwrap_or(20.0).clamp(2.0, 60.0) as f32;
        self.midi_listen = Some(Listen { call, item, port, started: Instant::now(), wait });
        Ok(())
    }

    /// The running `listen`: Some(result text) when it is over (0.8 s after the last message, at
    /// most 10 s after the first, or `wait` s without any).
    pub(super) fn midi_listen_poll(&mut self) -> Option<String> {
        let l = self.midi_listen.as_ref()?;
        let Some(c) = self.midi.as_ref().and_then(|m| m.capture.as_ref()) else {
            return Some("listening ended (MIDI stopped)".into());
        };
        let first = c.msgs.first().is_some();
        let quiet = c.last.is_some_and(|t| t.elapsed().as_secs_f32() > 0.8);
        let long = c.last.is_some() && l.started.elapsed().as_secs_f32() > l.wait + 10.0;
        let timeout = !first && l.started.elapsed().as_secs_f32() > l.wait;
        if !(quiet || long || timeout) {
            return None;
        }
        let msgs = c.msgs.clone();
        if let Some(m) = self.midi.as_mut() {
            m.capture = None;
        }
        Some(listen_text(&msgs))
    }

    /// Stop listening (stop / new chat).
    pub(super) fn midi_listen_cancel(&mut self) -> Option<Listen> {
        if let Some(m) = self.midi.as_mut() {
            m.capture = None;
        }
        self.midi_listen.take()
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn listen_reads_controls() {
        // a pad: press + release
        let t = listen_text(&[(0, Msg::Note(56), 127, false), (0, Msg::Note(56), 0, true)]);
        assert!(t.contains("channel 1 note 56: pressed (velocity 127), released"), "{t}");
        // a fader moved
        let fader: Vec<_> = (0..40u8).map(|v| (0u8, Msg::Cc(48), v * 3, v == 0)).collect();
        assert!(listen_text(&fader).contains("cc 48: 40 messages, values 0..117: a fader or knob"));
        // an encoder
        let enc: Vec<_> = (0..6).map(|_| (1u8, Msg::Cc(3), 65u8, false)).collect();
        assert!(listen_text(&enc).contains("channel 2 cc 3: 6 messages, values [65, 65, 65, 65, 65, 65]: looks like an endless encoder"));
        // a cc button
        assert!(listen_text(&[(0, Msg::Cc(20), 127, false), (0, Msg::Cc(20), 0, true)]).contains("button"));
        assert!(listen_text(&[]).starts_with("nothing arrived"));
    }
}
