//! The "ai" tab and the ai of the shader editor: chats with an LLM (features.md "ai tab",
//! "shader editor"). Child module of app: the tools run in the app.
//!
//! - three chats with the same engine: `Which::Live` (the ai tab: the MCP tools, mcp_tools.rs),
//!   `Which::Shader` (the shader editor: read / replace the editor text, look at its preview;
//!   shader_editor.rs) and `Which::Midi` (the midi mapping tab: listen to the controller, write
//!   its profile; midi_ai.rs)
//! - the request runs in a worker thread (ai.rs); the answer is picked up at a frame
//! - tool calls run at a frame, one after the other; every call is shown in the chat with its
//!   result; `set` / `set_shader` can be undone; with "ask before changes" the changing live
//!   tools wait for apply
//! - the loops run on when another tab is open; at most MAX_ROUNDS requests per message
//! - the conversations are not saved (a new start = new conversations)
//! - provider "local Claude Code" (live chat only): the user's `claude` runs the conversation
//!   (claude_code.rs) and reaches videoping through the MCP server; its events become the chat, its
//!   permission questions apply / skip

use super::*;
use crate::ai::{self, Provider, Reply, Settings, ToolCall, ToolOut};
use crate::control::Value as CValue;
use crate::mcp::{Content, ToolResult};
use serde_json::Value as J;
use std::collections::VecDeque;
use std::sync::mpsc::Receiver;

const MAX_ROUNDS: u32 = 25;

/// Added to the MCP instructions for the chat inside videoping.
const CHAT: &str = "You are the assistant inside videoping's \"ai\" tab. The user is a VJ, maybe in the middle of a live show: \
answer short, act directly with the tools instead of explaining how, and say in one line what you changed. Every change \
shows on the output at once. Use `frame` to look at the output when what you see matters. Do not change things the user \
did not ask for.";

/// Which chat.
#[derive(Clone, Copy, PartialEq, Eq, Debug)]
pub(super) enum Which {
    Live,
    Shader,
    Midi,
}

/// The tools that change something (they wait for "apply" with "ask before changes").
fn changes(name: &str) -> bool {
    matches!(name, "set" | "load_file" | "add_effect") || super::midi_ai::changes(name)
}

#[derive(Clone)]
pub(super) enum Undo {
    /// `set`: the address and its value before
    Set(String, CValue),
    /// `set_shader`: the editor text before
    Text(String),
    /// the midi chat's `set_bindings` / `remove_bindings`: the device (port) and its profile's
    /// bindings before (None: it had no profile)
    Midi(String, Option<Vec<crate::midi::Binding>>),
}

pub(super) struct ToolItem {
    name: String,
    args: String,
    result: String,
    error: bool,
    undo: Option<Undo>,
    undone: bool,
    image: Option<egui::TextureHandle>,
    /// waiting for apply / skip
    asking: bool,
}

pub(super) enum Item {
    User(String),
    Text(String),
    Tool(ToolItem),
    Note(String),
    Error(String),
}

/// Added for Claude Code: it may also have tools of other programs.
const CHAT_CC: &str = "Tools whose names do not start with mcp__videoping__ belong to other programs of the user (their MCP servers): \
use them when the user asks for those programs. You have no shell and no file tools here.";

#[derive(Default)]
pub(super) struct AiChat {
    /// the conversation in the provider's format
    msgs: Vec<J>,
    provider: Option<Provider>,
    view: Vec<Item>,
    pub input: String,
    waiting: Option<(Receiver<Result<Reply, String>>, Instant)>,
    /// tool calls still to run (in order)
    pending: VecDeque<ToolCall>,
    /// the chat item of the call that waits for apply / skip
    asking: Option<usize>,
    decision: Option<bool>,
    apply_all: bool,
    outs: Vec<ToolOut>,
    rounds: u32,
    /// tokens of the whole chat (input, output)
    usage: (u64, u64),
    /// for the model with the next message (undo)
    notes: Vec<String>,
    show_key: bool,
    /// frames to wait before the next tool call (the editor preview must render the new shader
    /// before `look`)
    hold: u8,
    /// Claude Code: the running `claude`, since when it works on the turn, its session id (to go on
    /// after a restart), its tool calls (id -> chat item), the permission question waiting for
    /// apply / skip (request id, tool, input)
    cc: Option<crate::claude_code::Session>,
    cc_since: Option<Instant>,
    cc_session: Option<String>,
    cc_items: HashMap<String, usize>,
    cc_ask: Option<(String, String, J)>,
    /// its MCP servers and their status (from its start)
    cc_servers: Vec<(String, String)>,
}

impl AiChat {
    pub fn busy(&self) -> bool {
        self.waiting.is_some() || !self.pending.is_empty() || self.cc_since.is_some()
    }
}

/// The provider setting is Claude Code.
pub(super) fn is_claude_code(provider: &str) -> bool {
    provider == "claude-code"
}

fn env_key(p: Provider) -> &'static str {
    match p {
        Provider::Anthropic => "ANTHROPIC_API_KEY",
        Provider::OpenAi => "OPENAI_API_KEY",
    }
}

/// Short text of a tool call: `set /layer/1/mix 0.5`.
fn call_text(c: &ToolCall) -> String {
    let i = &c.input;
    let s = |k: &str| i.get(k).map(|v| v.as_str().map(String::from).unwrap_or_else(|| v.to_string()));
    let t = match c.name.as_str() {
        "set" => format!("{} {}", s("address").unwrap_or_default(), s("value").unwrap_or_default()),
        "get" => i["addresses"].as_array().map(|a| a.iter().filter_map(|x| x.as_str()).collect::<Vec<_>>().join(" ")).unwrap_or_default(),
        "set_shader" => {
            let n = i["text"].as_str().map(|t| t.lines().count()).unwrap_or(0);
            format!("{n} lines{}", s("note").map(|n| format!(" · {n}")).unwrap_or_default())
        }
        "set_bindings" => {
            let b = i["bindings"].as_array().map(|a| a.as_slice()).unwrap_or_default();
            let addrs: Vec<&str> = b.iter().filter_map(|x| x["address"].as_str()).take(3).collect();
            format!("{} bindings: {}{}", b.len(), addrs.join(", "), if b.len() > 3 { ", …" } else { "" })
        }
        "listen" => String::new(),
        _ => {
            let t = i.to_string();
            if t == "{}" { String::new() } else { t }
        }
    };
    t.chars().take(200).collect()
}

fn decode_png(bytes: &[u8]) -> Option<egui::ColorImage> {
    let dec = ::png::Decoder::new(std::io::Cursor::new(bytes));
    let mut reader = dec.read_info().ok()?;
    let mut buf = vec![0; reader.output_buffer_size()?];
    let info = reader.next_frame(&mut buf).ok()?;
    (info.color_type == ::png::ColorType::Rgba).then(|| egui::ColorImage::from_rgba_unmultiplied([info.width as usize, info.height as usize], &buf[..info.buffer_size()]))
}

impl App {
    pub(super) fn chat(&mut self, w: Which) -> &mut AiChat {
        match w {
            Which::Live => &mut self.ai,
            Which::Shader => &mut self.ai_shed,
            Which::Midi => &mut self.ai_midi,
        }
    }

    fn chat_ref(&self, w: Which) -> &AiChat {
        match w {
            Which::Live => &self.ai,
            Which::Shader => &self.ai_shed,
            Which::Midi => &self.ai_midi,
        }
    }

    fn ai_settings(&self, w: Which) -> Settings {
        let c = &self.cfg;
        let provider = Provider::from_str(&c.ai_provider);
        let mut st = match provider {
            Provider::Anthropic => Settings { provider, model: c.ai_model_anthropic.trim().to_string(), key: c.ai_key_anthropic.clone(), url: c.ai_url_anthropic.clone(), effort: c.ai_effort.clone() },
            Provider::OpenAi => Settings { provider, model: c.ai_model_openai.trim().to_string(), key: c.ai_key_openai.clone(), url: c.ai_url_openai.clone(), effort: c.ai_effort.clone() },
        };
        // the shader editor thinks more by default: reading and writing GLSL needs it
        if w == Which::Shader {
            st.effort = c.ai_effort_shader.clone();
        }
        // empty key field: the usual environment variable
        if st.key.trim().is_empty() {
            st.key = std::env::var(env_key(provider)).unwrap_or_default();
        }
        st
    }

    fn ai_request(&mut self, w: Which) {
        let s = self.ai_settings(w);
        let (system, tools) = match w {
            Which::Live => (format!("{}\n\n{CHAT}", crate::mcp::INSTRUCTIONS), crate::mcp::tools()),
            Which::Shader => (shader_editor::AI_SYSTEM.to_string(), shader_editor::ai_tools()),
            Which::Midi => (super::midi_ai::AI_SYSTEM.to_string(), super::midi_ai::ai_tools()),
        };
        let msgs = self.chat(w).msgs.clone();
        self.chat(w).waiting = Some((ai::spawn(s, system, tools, msgs), Instant::now()));
    }

    pub(super) fn ai_send(&mut self, w: Which) {
        let text = self.chat(w).input.trim().to_string();
        if text.is_empty() || self.chat(w).busy() {
            return;
        }
        if is_claude_code(&self.cfg.ai_provider) {
            if w == Which::Shader {
                self.chat(w).view.push(Item::Error("the shader editor's ai needs Anthropic or OpenAI-compatible (ai tab): Claude Code can't reach the editor".into()));
            } else if w == Which::Midi {
                self.chat(w).view.push(Item::Error("the midi mapping ai needs Anthropic or OpenAI-compatible (config tab → ai): Claude Code can't listen to the controller".into()));
            } else {
                self.cc_send(text);
            }
            return;
        }
        let s = self.ai_settings(w);
        if s.model.is_empty() {
            self.chat(w).view.push(Item::Error("no model set (ai tab)".into()));
            return;
        }
        if s.provider == Provider::Anthropic && s.key.trim().is_empty() {
            self.chat(w).view.push(Item::Error("no Anthropic API key: paste it into \"key\" in the ai tab (\"get a key\" opens the Anthropic console), or set ANTHROPIC_API_KEY".into()));
            return;
        }
        if w == Which::Live && (self.ai.cc.is_some() || self.ai.cc_session.is_some()) {
            // from Claude Code to another provider
            self.ai.cc = None;
            self.ai.cc_session = None;
            self.ai.view.push(Item::Note("other provider: new conversation".into()));
        }
        let c = self.chat(w);
        // another provider: its own message format, a new conversation
        if c.provider.is_some_and(|p| p != s.provider) && !c.msgs.is_empty() {
            c.msgs.clear();
            c.view.push(Item::Note("other provider: new conversation".into()));
        }
        c.provider = Some(s.provider);
        let mut full = text.clone();
        if !c.notes.is_empty() {
            full = format!("[{}]\n{full}", c.notes.join("; "));
            c.notes.clear();
        }
        let fresh = c.msgs.is_empty();
        if w == Which::Shader {
            let ctx = self.shed_context(fresh);
            full = format!("{ctx}\n\n{full}");
        }
        if w == Which::Midi {
            full = format!("{}\n\n{full}", self.midi_ai_context());
        }
        let c = self.chat(w);
        ai::push_user_text(s.provider, &mut c.msgs, &full);
        c.view.push(Item::User(text));
        c.input.clear();
        c.rounds = 0;
        c.apply_all = false;
        self.ai_request(w);
    }

    /// Claude Code: start it (or again with the same session after a change of model / effort), send.
    fn cc_send(&mut self, text: String) {
        let model = self.cfg.ai_model_claude_code.trim().to_string();
        let effort = self.cfg.ai_effort.clone();
        // /mcp: the servers by name (Claude Code itself only counts them here)
        if text == "/mcp" {
            let c = &mut self.ai;
            c.view.push(Item::User(text));
            c.input.clear();
            let note = if c.cc.is_some() && !c.cc_servers.is_empty() {
                let list: Vec<String> = c.cc_servers.iter().map(|(n, st)| format!("{n}: {st}")).collect();
                format!("MCP servers of this chat: {}", list.join(" · "))
            } else {
                "the MCP servers show when Claude Code starts, with the first message".to_string()
            };
            c.view.push(Item::Note(note));
            return;
        }
        let elsewhere = crate::claude_code::servers_elsewhere();
        let extra: Vec<(String, J)> = self
            .cfg
            .ai_cc_servers
            .iter()
            .filter_map(|n| elsewhere.iter().find(|(m, _, _)| m == n).map(|(m, _, conf)| (m.clone(), conf.clone())))
            .collect();
        let names: Vec<String> = extra.iter().map(|x| x.0.clone()).collect();
        if !self.cfg.mcp || self.mcp.is_none() {
            self.ai.view.push(Item::Error("Claude Code reaches videoping through the MCP server: switch it on (config tab → MCP)".into()));
            return;
        }
        let Some(exe) = crate::claude_code::find() else {
            self.ai.view.push(Item::Error("Claude Code is not installed (no `claude` found): see claude.com/claude-code".into()));
            return;
        };
        if self.ai.cc.as_ref().is_some_and(|s| s.model != model || s.effort != effort || s.servers != names) {
            self.ai.cc = None; // other settings: started again, the conversation goes on
        }
        if self.ai.provider.is_some() && !self.ai.msgs.is_empty() {
            self.ai.msgs.clear();
            self.ai.view.push(Item::Note("other provider: new conversation".into()));
        }
        self.ai.provider = None;
        if self.ai.cc.is_none() {
            let dir = match &self.selftest {
                Some(_) => PathBuf::from(std::env::var("VIDEOPING_SELFTEST").unwrap_or_default()).join("claude-code"),
                None => dirs::data_dir().unwrap_or_else(|| ".".into()).join("videoping").join("claude-code"),
            };
            let o = crate::claude_code::Options {
                exe,
                model,
                effort,
                system: format!("{}\n\n{CHAT}\n\n{CHAT_CC}", crate::mcp::INSTRUCTIONS),
                mcp_port: self.cfg.mcp_port,
                dir,
                resume: self.ai.cc_session.clone(),
                extra,
            };
            match crate::claude_code::Session::start(&o) {
                Ok(s) => self.ai.cc = Some(s),
                Err(e) => {
                    self.ai.view.push(Item::Error(e));
                    return;
                }
            }
        }
        let c = &mut self.ai;
        let mut full = text.clone();
        if !c.notes.is_empty() {
            full = format!("[{}]\n{full}", c.notes.join("; "));
            c.notes.clear();
        }
        c.view.push(Item::User(text));
        c.input.clear();
        c.apply_all = false;
        match c.cc.as_mut().map(|s| s.send(&full)) {
            Some(Ok(())) => c.cc_since = Some(Instant::now()),
            Some(Err(e)) => c.view.push(Item::Error(e)),
            None => {}
        }
    }

    /// Claude Code: its events into the chat; tool permissions (ours by "ask before changes",
    /// other programs' always asked).
    fn cc_poll(&mut self, ctx: &egui::Context) {
        let events = self.ai.cc.as_ref().map(|s| s.events()).unwrap_or_default();
        for e in events {
            use crate::claude_code::{is_ours, short_name, Event};
            match e {
                Event::Init { session, model, servers } => {
                    let first = self.ai.cc_session.as_deref() != Some(session.as_str());
                    self.ai.cc_session = Some(session);
                    self.ai.cc_servers = servers.clone();
                    if first {
                        let list: Vec<String> = servers.iter().map(|(n, st)| if st == "connected" { n.clone() } else { format!("{n} ({st})") }).collect();
                        self.ai.view.push(Item::Note(format!("Claude Code · {model} · MCP servers: {}", list.join(", "))));
                    }
                }
                Event::Text(t) => self.ai.view.push(Item::Text(t)),
                Event::Local(t) => self.ai.view.push(Item::Note(t)),
                Event::ToolUse { id, name, input } => {
                    let short = short_name(&name);
                    // undo for videoping's `set`: the value before (asked before it runs)
                    let undo = (is_ours(&name) && short == "set")
                        .then(|| input["address"].as_str().map(String::from))
                        .flatten()
                        .and_then(|a| self.control_get(&a).map(|v| Undo::Set(a, v)));
                    let call = ToolCall { id: id.clone(), name: short.clone(), input };
                    let c = &mut self.ai;
                    c.view.push(Item::Tool(ToolItem { name: short, args: call_text(&call), result: String::new(), error: false, undo, undone: false, image: None, asking: false }));
                    c.cc_items.insert(id, c.view.len() - 1);
                }
                Event::ToolResult { id, text, is_error, png } => {
                    let n = self.ai.view.len();
                    let image = png.as_ref().and_then(|b| decode_png(b)).map(|img| ctx.load_texture(format!("aicc{n}"), img, Default::default()));
                    let c = &mut self.ai;
                    if let Some(Item::Tool(t)) = c.cc_items.get(&id).and_then(|&i| c.view.get_mut(i)) {
                        t.result = text;
                        t.error = is_error;
                        t.image = image;
                        if is_error {
                            t.undo = None;
                        }
                    }
                }
                Event::Ask { request, tool, input } => {
                    let needs = if is_ours(&tool) { self.cfg.ai_ask && changes(&short_name(&tool)) } else { true };
                    let c = &mut self.ai;
                    if needs && !c.apply_all {
                        // the item of this call (the newest one of that tool)
                        let short = short_name(&tool);
                        let item = c.view.iter().rposition(|it| matches!(it, Item::Tool(t) if t.name == short && t.result.is_empty()));
                        if let Some(Item::Tool(t)) = item.and_then(|i| c.view.get_mut(i)) {
                            t.asking = true;
                        }
                        c.asking = item;
                        c.decision = None;
                        c.cc_ask = Some((request, tool, input));
                    } else if let Some(s) = c.cc.as_mut() {
                        if let Err(e) = s.answer(&request, true, &input, "") {
                            c.view.push(Item::Error(e));
                        }
                    }
                }
                Event::Done { error, usage } => {
                    let c = &mut self.ai;
                    c.cc_since = None;
                    c.usage.0 += usage.0;
                    c.usage.1 += usage.1;
                    if let Some(e) = error {
                        c.view.push(Item::Error(format!("Claude Code: {e}")));
                    }
                }
                Event::Exit(tail) => {
                    let c = &mut self.ai;
                    let was_busy = c.cc_since.take().is_some();
                    c.cc = None;
                    c.cc_ask = None;
                    if was_busy || !tail.trim().is_empty() {
                        let last = tail.lines().rev().find(|l| !l.trim().is_empty()).unwrap_or("it ended").to_string();
                        c.view.push(Item::Error(format!("Claude Code stopped: {last}")));
                    }
                }
            }
        }
        // apply / skip of a waiting permission question
        let c = &mut self.ai;
        if c.cc_ask.is_some() && (c.decision.is_some() || c.apply_all) {
            let allow = c.apply_all || c.decision == Some(true);
            c.decision = None;
            let (request, _, input) = c.cc_ask.take().expect("checked");
            if let Some(Item::Tool(t)) = c.asking.take().and_then(|i| c.view.get_mut(i)) {
                t.asking = false;
                if !allow {
                    t.result = "skipped".into();
                    t.error = true;
                    t.undo = None;
                }
            }
            if let Some(s) = c.cc.as_mut() {
                if let Err(e) = s.answer(&request, allow, &input, "the user did not apply this change") {
                    c.view.push(Item::Error(e));
                }
            }
        }
    }

    /// Stop: the request is dropped, waiting calls are answered "stopped".
    fn ai_stop(&mut self, w: Which) {
        if w == Which::Live && self.ai.cc.is_some() {
            let c = &mut self.ai;
            if let Some((request, _, input)) = c.cc_ask.take() {
                if let Some(s) = c.cc.as_mut() {
                    let _ = s.answer(&request, false, &input, "stopped by the user");
                }
                if let Some(Item::Tool(t)) = c.asking.take().and_then(|i| c.view.get_mut(i)) {
                    t.asking = false;
                    t.result = "stopped".into();
                }
            }
            if c.cc_since.take().is_some() {
                if let Some(s) = c.cc.as_mut() {
                    let _ = s.interrupt();
                }
                c.view.push(Item::Note("stopped".into()));
            }
            return;
        }
        let listening = if w == Which::Midi { self.midi_listen_cancel() } else { None };
        let c = self.chat(w);
        c.waiting = None;
        let p = c.provider.unwrap_or(Provider::Anthropic);
        let mut outs = std::mem::take(&mut c.outs);
        if let Some(l) = listening {
            if let Some(Item::Tool(t)) = c.view.get_mut(l.item) {
                t.result = "stopped".into();
            }
            outs.push(ToolOut { id: l.call.id, text: "not run: stopped by the user".into(), is_error: true, png: None });
        }
        for call in c.pending.drain(..) {
            outs.push(ToolOut { id: call.id, text: "not run: stopped by the user".into(), is_error: true, png: None });
        }
        if let Some(i) = c.asking.take() {
            if let Some(Item::Tool(t)) = c.view.get_mut(i) {
                t.asking = false;
                t.result = "stopped".into();
            }
        }
        if !outs.is_empty() {
            ai::push_tool_results(p, &mut c.msgs, &outs);
        }
        c.view.push(Item::Note("stopped".into()));
    }

    /// Once per frame (in every tab): pick up answers, run the tool calls of both chats.
    pub(super) fn ai_poll(&mut self, gl: &glow::Context, ctx: &egui::Context) {
        self.ai_poll_one(Which::Live, gl, ctx);
        self.ai_poll_one(Which::Shader, gl, ctx);
        self.ai_poll_one(Which::Midi, gl, ctx);
    }

    fn ai_poll_one(&mut self, w: Which, gl: &glow::Context, ctx: &egui::Context) {
        if w == Which::Live && self.ai.cc.is_some() {
            self.cc_poll(ctx);
        }
        let c = self.chat(w);
        if let Some((rx, _)) = &c.waiting {
            match rx.try_recv() {
                Ok(res) => {
                    c.waiting = None;
                    match res {
                        Ok(r) => self.ai_reply(w, r),
                        Err(e) => c.view.push(Item::Error(e)),
                    }
                }
                Err(std::sync::mpsc::TryRecvError::Empty) => {}
                Err(_) => {
                    c.waiting = None;
                    c.view.push(Item::Error("the request ended without an answer".into()));
                }
            }
        }
        let ask = self.cfg.ai_ask && w != Which::Shader;
        loop {
            // the midi chat's `listen` waits for the user's move (nothing else runs meanwhile)
            if w == Which::Midi && self.midi_listen.is_some() {
                let Some(text) = self.midi_listen_poll() else { return };
                let l = self.midi_listen.take().expect("checked");
                let c = self.chat(w);
                if let Some(Item::Tool(t)) = c.view.get_mut(l.item) {
                    t.result = text.clone();
                }
                c.outs.push(ToolOut { id: l.call.id, text, is_error: false, png: None });
                continue;
            }
            let c = self.chat(w);
            if c.hold > 0 {
                c.hold -= 1;
                return;
            }
            let Some(call) = c.pending.front().cloned() else { break };
            if ask && changes(&call.name) && !c.apply_all {
                match c.decision.take() {
                    None => {
                        if c.asking.is_none() {
                            c.view.push(Item::Tool(ToolItem { name: call.name.clone(), args: call_text(&call), result: String::new(), error: false, undo: None, undone: false, image: None, asking: true }));
                            c.asking = Some(c.view.len() - 1);
                        }
                        return;
                    }
                    Some(false) => {
                        c.pending.pop_front();
                        if let Some(Item::Tool(t)) = c.asking.take().and_then(|i| c.view.get_mut(i)) {
                            t.asking = false;
                            t.result = "skipped".into();
                            t.error = true;
                        }
                        c.outs.push(ToolOut { id: call.id, text: "the user did not apply this change".into(), is_error: true, png: None });
                        continue;
                    }
                    Some(true) => {}
                }
            }
            c.pending.pop_front();
            self.ai_run(w, gl, ctx, call);
        }
        // all calls of this answer done: send the results
        let c = self.chat(w);
        if c.waiting.is_none() && !c.outs.is_empty() {
            let outs = std::mem::take(&mut c.outs);
            let p = c.provider.unwrap_or(Provider::Anthropic);
            ai::push_tool_results(p, &mut c.msgs, &outs);
            c.rounds += 1;
            if c.rounds >= MAX_ROUNDS {
                c.view.push(Item::Note(format!("stopped after {MAX_ROUNDS} rounds of tool calls; send a message to go on")));
            } else {
                self.ai_request(w);
            }
        }
    }

    fn ai_reply(&mut self, w: Which, r: Reply) {
        let c = self.chat(w);
        c.usage.0 += r.usage.0;
        c.usage.1 += r.usage.1;
        if let Some(why) = &r.refusal {
            c.view.push(Item::Error(format!("the model declined{}", if why.is_empty() { String::new() } else { format!(": {why}") })));
            return;
        }
        if let Some(m) = r.message {
            c.msgs.push(m);
        }
        for t in r.text {
            c.view.push(Item::Text(t));
        }
        if r.stop == "max_tokens" && r.calls.is_empty() {
            c.view.push(Item::Note("answer cut off (too long)".into()));
        }
        c.pending.extend(r.calls);
    }

    fn ai_run(&mut self, w: Which, gl: &glow::Context, ctx: &egui::Context, call: ToolCall) {
        let (r, undo): (ToolResult, Option<Undo>) = match w {
            Which::Live => {
                // undo for `set`: the value before (triggers have none)
                let undo = (call.name == "set")
                    .then(|| call.input["address"].as_str().map(String::from))
                    .flatten()
                    .and_then(|a| self.control_get(&a).map(|v| Undo::Set(a, v)));
                (self.mcp_call(gl, &call.name, &call.input, true), undo)
            }
            Which::Shader => {
                let writes = call.name == "set_shader" || call.name == "edit_shader";
                let undo = writes.then(|| Undo::Text(self.shed.text.clone()));
                let r = self.shed_tool(gl, &call.name, &call.input);
                if writes && !r.is_error {
                    // `look` right after must see the new shader: let the preview render first
                    self.ai_shed.hold = 3;
                }
                (r, undo)
            }
            Which::Midi => {
                if call.name == "listen" {
                    // runs on over the next frames (ai_poll_one); its item fills in when it is over
                    let item = ToolItem { name: call.name.clone(), args: String::new(), result: String::new(), error: false, undo: None, undone: false, image: None, asking: false };
                    let c = self.chat(w);
                    let i = match c.asking.take() {
                        Some(i) if i < c.view.len() => {
                            c.view[i] = Item::Tool(item);
                            i
                        }
                        _ => {
                            c.view.push(Item::Tool(item));
                            c.view.len() - 1
                        }
                    };
                    let id = call.id.clone();
                    if let Err(e) = self.midi_listen_start(call, i) {
                        let c = self.chat(w);
                        if let Some(Item::Tool(t)) = c.view.get_mut(i) {
                            t.result = e.clone();
                            t.error = true;
                        }
                        c.outs.push(ToolOut { id, text: e, is_error: true, png: None });
                    }
                    return;
                }
                let undo = changes(&call.name).then(|| self.midi_sel_port.clone().map(|p| Undo::Midi(p, self.midi_ai_snapshot()))).flatten();
                (self.midi_tool(&call.name, &call.input), undo)
            }
        };
        let text: Vec<String> = r.content.iter().filter_map(|x| if let Content::Text(t) = x { Some(t.clone()) } else { None }).collect();
        let mut png = r.content.iter().find_map(|x| if let Content::Png(b) = x { Some(b.clone()) } else { None });
        let n = self.chat(w).view.len();
        let image = png.as_ref().and_then(|b| decode_png(b)).map(|img| ctx.load_texture(format!("ai{w:?}{n}"), img, Default::default()));
        let mut text = text.join("\n");
        if png.is_some() && !self.cfg.ai_images {
            png = None;
            text += "\n(the image is not sent: images are off in the ai tab)";
        }
        // set_shader: the whole text is in the call; the chat shows the compile result only.
        // It changed the text also when it does not compile: undo stays
        let item = ToolItem { name: call.name.clone(), args: call_text(&call), result: text.clone(), error: r.is_error, undo: undo.filter(|u| !r.is_error || matches!(u, Undo::Text(_))), undone: false, image, asking: false };
        let c = self.chat(w);
        match c.asking.take() {
            Some(i) if i < c.view.len() => c.view[i] = Item::Tool(item),
            _ => c.view.push(Item::Tool(item)),
        }
        c.outs.push(ToolOut { id: call.id, text, is_error: r.is_error, png });
    }

    /// Self-test: apply / skip, as the buttons do.
    pub(super) fn ai_selftest_decide(&mut self, apply: bool) -> bool {
        let asking = self.ai.asking.is_some();
        if asking {
            self.ai.decision = Some(apply);
        }
        asking
    }

    pub(super) fn ai_selftest_send(&mut self, w: Which, text: &str) {
        self.chat(w).input = text.into();
        self.ai_send(w);
    }

    /// The chat as one line (self-test).
    pub(super) fn ai_selftest_summary(&self, w: Which) -> String {
        let c = self.chat_ref(w);
        let items: Vec<String> = c
            .view
            .iter()
            .map(|it| match it {
                Item::User(t) => format!("user {t:?}"),
                Item::Text(t) => format!("text {t:?}"),
                Item::Tool(t) => format!("tool {} [{}] -> {:?}{}{}", t.name, t.args, t.result.lines().next().unwrap_or(""), if t.image.is_some() { " +image" } else { "" }, if t.undo.is_some() { " +undo" } else { "" }),
                Item::Note(t) => format!("note {t:?}"),
                Item::Error(t) => format!("ERROR {t:?}"),
            })
            .collect();
        format!("{} | tokens {:?} | {} messages", items.join(" | "), c.usage, c.msgs.len())
    }

    /// The transcript (scrolls, sticks to the bottom); undo, apply / skip.
    pub(super) fn ai_chat_ui(&mut self, ui: &mut Ui, w: Which, empty_hint: &str) {
        let mut undo: Option<usize> = None;
        let mut decide: Option<bool> = None;
        let mut apply_all = false;
        let md = &mut self.md_cache;
        let c = match w {
            Which::Live => &self.ai,
            Which::Shader => &self.ai_shed,
            Which::Midi => &self.ai_midi,
        };
        // the midi chat's running `listen`: its chat item and device
        let listening = (w == Which::Midi).then(|| self.midi_listen.as_ref().map(|l| (l.item, crate::midi::port_base(&l.port), l.started))).flatten();
        egui::ScrollArea::vertical().id_salt(("ai_chat", w as u8)).stick_to_bottom(true).auto_shrink([false, false]).show(ui, |ui| {
            if c.view.is_empty() {
                ui.label(egui::RichText::new(empty_hint).weak());
            }
            for (i, it) in c.view.iter().enumerate() {
                match it {
                    Item::User(t) => {
                        ui.add_space(6.0);
                        egui::Frame::new().fill(widgets::gray(38)).corner_radius(4.0).inner_margin(6.0).show(ui, |ui| {
                            ui.set_width(ui.available_width());
                            ui.label(t);
                        });
                    }
                    Item::Text(t) => {
                        egui_commonmark::CommonMarkViewer::new().show(ui, md, t);
                    }
                    Item::Note(t) => {
                        ui.label(egui::RichText::new(t).weak().italics());
                    }
                    Item::Error(t) => {
                        ui.colored_label(Color32::from_rgb(220, 80, 80), t);
                    }
                    Item::Tool(t) => {
                        ui.horizontal_wrapped(|ui| {
                            ui.spacing_mut().item_spacing.x = 6.0;
                            let col = if t.error { Color32::from_rgb(220, 80, 80) } else { ACCENT };
                            ui.label(egui::RichText::new(format!("⚙ {}", t.name)).color(col).monospace().size(widgets::BTN_TEXT));
                            ui.label(egui::RichText::new(&t.args).monospace().size(widgets::BTN_TEXT));
                            if t.asking {
                                if widgets::btn(ui, "apply").clicked() {
                                    decide = Some(true);
                                }
                                if widgets::btn(ui, "skip").clicked() {
                                    decide = Some(false);
                                }
                                if widgets::btn(ui, "apply all").on_hover_text("apply this and the rest of this answer").clicked() {
                                    apply_all = true;
                                }
                            } else if let Some(u) = &t.undo {
                                let tip = match u {
                                    Undo::Set(addr, _) => format!("{addr} back to its value before"),
                                    Undo::Text(_) => "the editor text back to before this change".to_string(),
                                    Undo::Midi(..) => "the profile's bindings back to before this change".to_string(),
                                };
                                if t.undone {
                                    ui.label(egui::RichText::new("undone").weak());
                                } else if widgets::btn(ui, "undo").on_hover_text(tip).clicked() {
                                    undo = Some(i);
                                }
                            }
                        });
                        if let Some((_, dev, since)) = listening.as_ref().filter(|l| l.0 == i) {
                            // the user has to act: plum, like the learn bar
                            let text = format!("listening …  move or press a control on {dev}  ({:.0} s)", since.elapsed().as_secs_f32());
                            egui::Frame::new().fill(ACCENT).corner_radius(4.0).inner_margin(8.0).show(ui, |ui| {
                                ui.set_width(ui.available_width());
                                ui.label(egui::RichText::new(text).strong().color(widgets::readable_on(ACCENT)));
                            });
                            ui.ctx().request_repaint_after(std::time::Duration::from_millis(200));
                        }
                        if !t.result.is_empty() {
                            let short: String = t.result.lines().take(4).collect::<Vec<_>>().join("\n");
                            let short = if short.chars().count() > 400 { format!("{}…", short.chars().take(400).collect::<String>()) } else { short };
                            let more = short.len() < t.result.len();
                            let r = ui.label(egui::RichText::new(short).weak().monospace().size(10.0));
                            if more {
                                r.on_hover_ui(|ui| {
                                    ui.set_max_width(600.0);
                                    ui.label(egui::RichText::new(&t.result).monospace().size(10.0));
                                });
                            }
                        }
                        if let Some(tex) = &t.image {
                            let s = tex.size_vec2();
                            let iw = s.x.min(320.0).min(ui.available_width());
                            ui.image((tex.id(), vec2(iw, iw * s.y / s.x.max(1.0))));
                        }
                    }
                }
            }
        });
        let undo = undo.and_then(|i| match self.chat(w).view.get(i) {
            Some(Item::Tool(t)) => t.undo.clone().map(|u| (i, u)),
            _ => None,
        });
        if let Some((i, u)) = undo {
            let res = match &u {
                Undo::Set(addr, v) => self.control_set(addr, v).map(|_| format!("the user undid your change: {addr} is back to {}", super::mcp_tools::value_text(v))),
                Undo::Text(t) => {
                    self.shed.text = t.clone();
                    self.shed_touch();
                    Ok("the user undid your last set_shader: the editor text is back to before it (read it with get_shader)".to_string())
                }
                Undo::Midi(port, before) => self
                    .midi_ai_restore(port, before)
                    .map(|_| "the user undid one of your binding changes: the profile's bindings are back to before it (read them with `bindings`)".to_string()),
            };
            match res {
                Ok(note) => {
                    let c = self.chat(w);
                    if let Some(Item::Tool(t)) = c.view.get_mut(i) {
                        t.undone = true;
                    }
                    c.notes.push(note);
                }
                Err(e) => self.chat(w).view.push(Item::Error(format!("undo: {e}"))),
            }
        }
        let c = self.chat(w);
        if apply_all {
            c.apply_all = true;
            c.decision = Some(true);
        } else if decide.is_some() {
            c.decision = decide;
        }
    }

    /// The message field with send / stop / new chat, and the status line.
    pub(super) fn ai_input_ui(&mut self, ui: &mut Ui, w: Which, hint: &str, rows: usize) {
        let mut send = false;
        let mut stop = false;
        let mut clear = false;
        ui.horizontal(|ui| {
            let busy = self.chat(w).busy();
            let width = ui.available_width() - 80.0;
            let r = ui.add(
                egui::TextEdit::multiline(&mut self.chat(w).input)
                    .id_salt(("ai_input", w as u8))
                    .desired_rows(rows)
                    .desired_width(width)
                    .hint_text(hint)
                    .return_key(Some(egui::KeyboardShortcut::new(egui::Modifiers::SHIFT, egui::Key::Enter))),
            );
            if r.has_focus() && ui.input(|i| i.key_pressed(egui::Key::Enter) && !i.modifiers.shift) {
                send = true;
            }
            ui.vertical(|ui| {
                if busy {
                    if widgets::btn(ui, "stop").clicked() {
                        stop = true;
                    }
                } else if widgets::btn(ui, "send").clicked() {
                    send = true;
                }
                if widgets::btn(ui, "new chat").on_hover_text("forget the conversation").clicked() {
                    clear = true;
                }
            });
        });
        ui.horizontal(|ui| {
            let c = self.chat_ref(w);
            let status = match c.waiting.as_ref().map(|x| x.1).or(c.cc_since) {
                Some(_) if c.asking.is_some() => "waiting for apply / skip".into(),
                Some(t) => format!("thinking … {:.0} s", t.elapsed().as_secs_f32()),
                None if c.asking.is_some() => "waiting for apply / skip".into(),
                None if c.hold > 0 || !c.pending.is_empty() => "working …".into(),
                None => String::new(),
            };
            ui.label(egui::RichText::new(status).weak());
            ui.with_layout(egui::Layout::right_to_left(egui::Align::Center), |ui| {
                ui.label(egui::RichText::new(format!("tokens: {} in, {} out", c.usage.0, c.usage.1)).weak().size(widgets::BTN_TEXT))
                    .on_hover_text("this chat so far (every message costs API usage; input includes the cached part)");
            });
        });
        if stop {
            self.ai_stop(w);
        }
        if clear {
            self.ai_stop(w);
            let show_key = self.chat(w).show_key;
            *self.chat(w) = AiChat { show_key, ..Default::default() };
        }
        if send {
            self.ai_send(w);
        }
    }

    pub(super) fn ai_tab(&mut self, ui: &mut Ui, frame: &mut eframe::Frame) {
        let before = self.cfg.clone();
        // ---- right: the output (what the ai changes)
        egui::Panel::right("ai_out").resizable(true).default_size(420.0).size_range(240.0..=900.0).show(ui, |ui| {
            self.output_preview(ui, frame);
            ui.add_space(6.0);
            ui.label(egui::RichText::new("The assistant uses the same tools as the MCP server: it reads the state, sets addresses, loads files, adds effects and looks at the output. Which ai, its key and url: config tab → ai.").weak());
        });
        // ---- top: which ai (set in the config tab), model, effort, ask (changed during a show)
        egui::Panel::top("ai_settings").show(ui, |ui| {
            ui.add_space(4.0);
            let cc = is_claude_code(&self.cfg.ai_provider);
            ui.horizontal(|ui| {
                let p = Provider::from_str(&self.cfg.ai_provider);
                let name = match (cc, p) {
                    (true, _) => "local Claude Code",
                    (_, Provider::Anthropic) => "Anthropic",
                    (_, Provider::OpenAi) => "OpenAI-compatible",
                };
                if widgets::btn(ui, name).on_hover_text("the ai this chat runs on, its key and url: config tab → ai").clicked() {
                    self.tab = super::Tab::Config;
                }
                ui.separator();
                ui.label("model");
                if cc {
                    ui.add(egui::TextEdit::singleline(&mut self.cfg.ai_model_claude_code).desired_width(150.0).hint_text("Claude Code's default"));
                    ui.menu_button("▾", |ui| {
                        for m in std::iter::once("").chain(crate::claude_code::MODELS) {
                            let label = if m.is_empty() { "default (Claude Code's)" } else { m };
                            if ui.selectable_label(self.cfg.ai_model_claude_code == m, label).clicked() {
                                self.cfg.ai_model_claude_code = m.into();
                                ui.close();
                            }
                        }
                    });
                } else {
                    match p {
                        Provider::Anthropic => {
                            ui.add(egui::TextEdit::singleline(&mut self.cfg.ai_model_anthropic).desired_width(150.0));
                            ui.menu_button("▾", |ui| {
                                for m in ai::ANTHROPIC_MODELS {
                                    if ui.selectable_label(self.cfg.ai_model_anthropic == m, m).clicked() {
                                        self.cfg.ai_model_anthropic = m.into();
                                        ui.close();
                                    }
                                }
                            });
                        }
                        Provider::OpenAi => {
                            ui.add(egui::TextEdit::singleline(&mut self.cfg.ai_model_openai).desired_width(150.0).hint_text("e.g. gpt-5, qwen3"));
                        }
                    }
                }
                if cc || p == Provider::Anthropic {
                    ui.label("effort");
                    for e in ["low", "medium", "high"] {
                        if widgets::choice(ui, self.cfg.ai_effort == e, e).on_hover_text("how much the model thinks in this chat: low = fastest and cheapest (the shader editor has its own setting)").clicked() {
                            self.cfg.ai_effort = e.into();
                        }
                    }
                }
                ui.separator();
                let tip = if cc { "videoping's set / load / add effect wait for apply in the chat (for shows); tools of other programs always ask" } else { "set / load / add effect wait for apply in the chat (for shows)" };
                ui.checkbox(&mut self.cfg.ai_ask, "ask before changes").on_hover_text(tip);
                if !cc {
                    ui.checkbox(&mut self.cfg.ai_images, "images").on_hover_text("send output frames to the model (some local models cannot take images)");
                }
            });
            ui.add_space(2.0);
        });
        // ---- bottom: the message
        egui::Panel::bottom("ai_input").show(ui, |ui| {
            ui.add_space(4.0);
            self.ai_input_ui(ui, Which::Live, "e.g. \"put a slow feedback effect on the output\" · Enter = send, Shift+Enter = new line", 2);
        });
        // ---- the chat
        egui::CentralPanel::default().show(ui, |ui| {
            self.ai_chat_ui(
                ui,
                Which::Live,
                "Ask for something, e.g. \"what is playing?\", \"make layer 2 slowly fade out\", \"load a synthwave generator into layer 3\". The assistant changes videoping directly; every change is listed here.",
            );
        });
        if self.cfg != before && self.selftest.is_none() {
            if let Err(e) = save_config(&self.cfg) {
                self.set_status(e);
            }
        }
    }

    /// The config tab's "ai" group: which ai, its key and url; for local Claude Code the servers of other
    /// folders. Model, effort and "ask before changes" stay in the ai tab (changed during a show).
    pub(super) fn config_ai(&mut self, ui: &mut Ui) {
        let before = self.cfg.clone();
        let cc = is_claude_code(&self.cfg.ai_provider);
        let p = Provider::from_str(&self.cfg.ai_provider);
        widgets::config_group(ui, "connection", |ui| {
            widgets::config_row(ui, "provider", |ui| {
                if widgets::choice(ui, !cc && p == Provider::Anthropic, "Anthropic").clicked() {
                    self.cfg.ai_provider = "anthropic".into();
                }
                if widgets::choice(ui, !cc && p == Provider::OpenAi, "OpenAI-compatible").on_hover_text("OpenAI, or a local server: Ollama (http://localhost:11434/v1), LM Studio (http://localhost:1234/v1) ...").clicked() {
                    self.cfg.ai_provider = "openai".into();
                }
            });
            widgets::config_row(ui, "", |ui| {
                let found = self.cc_exe.get_or_insert_with(crate::claude_code::find).clone();
                let tip = match &found {
                    Some(p) => format!("your Claude Code ({}) runs the chat: your Claude Code login (no key here), and the MCP servers you added to it, so other programs are in the same chat", p.display()),
                    None => "Claude Code is not installed (no `claude` found in PATH, ~/.local/bin or nvm)".into(),
                };
                let r = ui.add_enabled_ui(found.is_some() || cc, |ui| widgets::choice(ui, cc, "local Claude Code")).inner;
                if r.on_hover_text(&tip).on_disabled_hover_text(&tip).clicked() {
                    self.cfg.ai_provider = "claude-code".into();
                }
            });
            if cc {
                widgets::config_row(ui, "servers", |ui| {
                    let elsewhere = crate::claude_code::servers_elsewhere();
                    let n = self.cfg.ai_cc_servers.iter().filter(|s| elsewhere.iter().any(|e| &e.0 == *s)).count();
                    ui.menu_button(format!("other folders ({n}) ▾"), |ui| {
                        ui.label(egui::RichText::new("MCP servers you added to Claude Code in other folders; ticked ones come along").weak());
                        if elsewhere.is_empty() {
                            ui.label("none found");
                        }
                        for (name, dir, _) in &elsewhere {
                            let mut on = self.cfg.ai_cc_servers.contains(name);
                            if ui.checkbox(&mut on, name).on_hover_text(format!("added in {dir}")).changed() {
                                self.cfg.ai_cc_servers.retain(|x| x != name);
                                if on {
                                    self.cfg.ai_cc_servers.push(name.clone());
                                }
                            }
                        }
                    })
                    .response
                    .on_hover_text("bring MCP servers of other folders into the chat (servers added for all folders, and your claude.ai connectors, come by themselves); /mcp in the chat lists what it has");
                });
                widgets::config_row(ui, "", |ui| {
                    ui.label(egui::RichText::new("uses your Claude Code login · no shell or file tools").weak())
                        .on_hover_text("videoping starts `claude` in its own folder with videoping's MCP server added; MCP servers you added to Claude Code for all folders (claude mcp add -s user …) come along. It reaches videoping like any MCP client: \"read only\" (MCP) applies to it too");
                });
                return;
            }
            let (key, url, hint) = match p {
                Provider::Anthropic => (&mut self.cfg.ai_key_anthropic, &mut self.cfg.ai_url_anthropic, ai::ANTHROPIC_URL),
                Provider::OpenAi => (&mut self.cfg.ai_key_openai, &mut self.cfg.ai_url_openai, ai::OPENAI_URL),
            };
            let show_key = &mut self.ai.show_key;
            widgets::config_row(ui, "key", |ui| {
                let from_env = key.trim().is_empty() && std::env::var(env_key(p)).is_ok_and(|v| !v.trim().is_empty());
                let key_hint = if from_env {
                    format!("from {}", env_key(p))
                } else if p == Provider::OpenAi {
                    "not needed for local servers".into()
                } else {
                    "paste your key: sk-ant-...".into()
                };
                let w = (ui.available_width() - widgets::BTN.x - 8.0).max(80.0);
                ui.add(egui::TextEdit::singleline(key).password(!*show_key).desired_width(w).hint_text(key_hint))
                    .on_hover_text(format!("stored in ~/.config/videoping/config.json (readable by you only); empty = the environment variable {}", env_key(p)));
                if widgets::choice(ui, *show_key, "show").clicked() {
                    *show_key = !*show_key;
                }
            });
            if p == Provider::Anthropic {
                widgets::config_row(ui, "", |ui| {
                    ui.hyperlink_to("get a key", "https://console.anthropic.com/settings/keys").on_hover_text("Anthropic console → API keys → create key (usage is billed to that account)");
                });
            }
            widgets::config_row(ui, "url", |ui| {
                ui.add(egui::TextEdit::singleline(url).desired_width(ui.available_width() - 8.0).hint_text(hint));
            });
        });
        ui.label(egui::RichText::new("The same connection serves the ai of the shader editor (Anthropic or OpenAI-compatible).").weak().small());
        if self.cfg != before && self.selftest.is_none() {
            if let Err(e) = save_config(&self.cfg) {
                self.set_status(e);
            }
        }
    }
}
