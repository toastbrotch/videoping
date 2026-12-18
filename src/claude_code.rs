//! Claude Code as a provider of the ai tab (features.md "Claude Code in the ai tab").
//!
//! videoping starts the user's `claude` in its mode for programs (`-p`, stream-json in and out) and
//! keeps it running for the conversation. It reaches videoping through videoping's own MCP server
//! (added with --mcp-config) and brings the MCP servers the user added to Claude Code: other programs
//! in the same chat. Its own tools (shell, files, web) are switched off (`--tools ""`). Its permission
//! questions come here (`--permission-prompt-tool stdio`: `can_use_tool` control requests) and are
//! answered by the chat: apply / skip. It uses the user's Claude Code login, no key in videoping.
//!
//! Reading runs in a thread (one JSON event per line); the app picks the events up at a frame.

use serde_json::{json, Value};
use std::io::{BufRead, BufReader, Write};
use std::path::PathBuf;
use std::process::{Child, ChildStdin, Command, Stdio};
use std::sync::mpsc::{channel, Receiver};
use std::sync::{Arc, Mutex};

/// Model aliases Claude Code knows ("" = its default).
pub const MODELS: [&str; 4] = ["opus", "sonnet", "haiku", "fable"];

/// Where `claude` is: PATH first, then the usual install places (a desktop launcher's PATH often
/// lacks ~/.local/bin and nvm's folders).
pub fn find() -> Option<PathBuf> {
    // the self-test's stand-in (scripts/claude-mock.py)
    if let Some(p) = std::env::var_os("VIDEOPING_SELFTEST_CLAUDE") {
        return Some(std::fs::canonicalize(&p).unwrap_or_else(|_| p.into()));
    }
    let home = dirs::home_dir().unwrap_or_default();
    let mut dirs_: Vec<PathBuf> = std::env::var_os("PATH").map(|p| std::env::split_paths(&p).collect()).unwrap_or_default();
    dirs_.push(home.join(".local/bin"));
    dirs_.push(home.join(".claude/local"));
    dirs_.push(home.join(".npm-global/bin"));
    if let Ok(rd) = std::fs::read_dir(home.join(".nvm/versions/node")) {
        let mut v: Vec<PathBuf> = rd.flatten().map(|e| e.path().join("bin")).collect();
        v.sort();
        dirs_.extend(v.into_iter().rev());
    }
    dirs_.push("/usr/local/bin".into());
    dirs_.into_iter().map(|d| d.join("claude")).find(|p| p.is_file())
}

/// What the running `claude` reports.
#[derive(Debug, Clone, PartialEq)]
pub enum Event {
    /// the session started: its id, model, and the MCP servers (name, status)
    Init { session: String, model: String, servers: Vec<(String, String)> },
    Text(String),
    ToolUse { id: String, name: String, input: Value },
    ToolResult { id: String, text: String, is_error: bool, png: Option<Vec<u8>> },
    /// it wants to run a tool: answer with `answer`
    Ask { request: String, tool: String, input: Value },
    /// the output of a command typed in the chat (e.g. /mcp, /cost)
    Local(String),
    /// the turn is over
    Done { error: Option<String>, usage: (u64, u64) },
    /// the process ended (with what it said on stderr)
    Exit(String),
}

/// One line of claude's stream-json output as events.
pub fn parse(line: &str) -> Vec<Event> {
    let Ok(v) = serde_json::from_str::<Value>(line) else { return vec![] };
    let s = |x: &Value| x.as_str().unwrap_or_default().to_string();
    match v["type"].as_str() {
        Some("system") if v["subtype"] == "init" => {
            let servers = v["mcp_servers"].as_array().map(|a| a.iter().map(|m| (s(&m["name"]), s(&m["status"]))).collect()).unwrap_or_default();
            vec![Event::Init { session: s(&v["session_id"]), model: s(&v["model"]), servers }]
        }
        Some("system") if v["subtype"] == "local_command" => {
            let t = s(&v["content"]);
            let t = t.replace("<local-command-stdout>", "").replace("</local-command-stdout>", "");
            vec![Event::Local(t.trim().to_string())]
        }
        Some("assistant") => v["message"]["content"]
            .as_array()
            .map(|a| {
                a.iter()
                    .filter_map(|b| match b["type"].as_str() {
                        Some("text") if !s(&b["text"]).trim().is_empty() => Some(Event::Text(s(&b["text"]))),
                        Some("tool_use") => Some(Event::ToolUse { id: s(&b["id"]), name: s(&b["name"]), input: b["input"].clone() }),
                        _ => None,
                    })
                    .collect()
            })
            .unwrap_or_default(),
        Some("user") => v["message"]["content"]
            .as_array()
            .map(|a| {
                a.iter()
                    .filter(|b| b["type"] == "tool_result")
                    .map(|b| {
                        let (mut text, mut png) = (vec![], None);
                        match &b["content"] {
                            Value::String(t) => text.push(t.clone()),
                            Value::Array(parts) => {
                                for p in parts {
                                    match p["type"].as_str() {
                                        Some("text") => text.push(s(&p["text"])),
                                        Some("image") => {
                                            use base64::Engine;
                                            png = base64::engine::general_purpose::STANDARD.decode(s(&p["source"]["data"])).ok();
                                        }
                                        _ => {}
                                    }
                                }
                            }
                            _ => {}
                        }
                        Event::ToolResult { id: s(&b["tool_use_id"]), text: text.join("\n"), is_error: b["is_error"].as_bool().unwrap_or(false), png }
                    })
                    .collect()
            })
            .unwrap_or_default(),
        Some("control_request") if v["request"]["subtype"] == "can_use_tool" => {
            vec![Event::Ask { request: s(&v["request_id"]), tool: s(&v["request"]["tool_name"]), input: v["request"]["input"].clone() }]
        }
        Some("result") => {
            let u = &v["usage"];
            let n = |k: &str| u[k].as_u64().unwrap_or(0);
            let usage = (n("input_tokens") + n("cache_read_input_tokens") + n("cache_creation_input_tokens"), n("output_tokens"));
            let error = (v["is_error"].as_bool().unwrap_or(false) || v["subtype"].as_str().is_some_and(|t| t != "success"))
                .then(|| v["result"].as_str().map(String::from).unwrap_or_else(|| s(&v["subtype"])));
            vec![Event::Done { error, usage }]
        }
        _ => vec![],
    }
}

/// The name of a tool for the chat: videoping's without its prefix, others as "server: tool".
pub fn short_name(tool: &str) -> String {
    match tool.strip_prefix("mcp__") {
        Some(rest) => match rest.split_once("__") {
            Some(("videoping", t)) => t.to_string(),
            Some((server, t)) => format!("{server}: {t}"),
            None => rest.to_string(),
        },
        None => tool.to_string(),
    }
}

/// A videoping tool (not another program's).
pub fn is_ours(tool: &str) -> bool {
    tool.starts_with("mcp__videoping__")
}

/// MCP servers the user added to Claude Code for single folders (`claude mcp add` without -s user):
/// (name, the folder, its configuration), from ~/.claude.json; videoping's own server is left out
/// (it is always added). Servers "for all folders" come along by themselves and are not listed.
pub fn servers_elsewhere() -> Vec<(String, String, Value)> {
    // read at most every 5 s (the ai tab asks every frame); the self-test never reads it
    static CACHE: Mutex<Option<(std::time::Instant, Vec<(String, String, Value)>)>> = Mutex::new(None);
    if std::env::var_os("VIDEOPING_SELFTEST").is_some() {
        return vec![];
    }
    let mut g = CACHE.lock().unwrap_or_else(|e| e.into_inner());
    if let Some((t, v)) = g.as_ref() {
        if t.elapsed().as_secs() < 5 {
            return v.clone();
        }
    }
    let v = read_servers_elsewhere();
    *g = Some((std::time::Instant::now(), v.clone()));
    v
}

fn read_servers_elsewhere() -> Vec<(String, String, Value)> {
    let Some(home) = dirs::home_dir() else { return vec![] };
    let Ok(v) = std::fs::read_to_string(home.join(".claude.json")).map(|t| serde_json::from_str::<Value>(&t).unwrap_or_default()) else { return vec![] };
    let mut out: Vec<(String, String, Value)> = vec![];
    if let Some(projects) = v["projects"].as_object() {
        for (dir, p) in projects {
            if let Some(servers) = p["mcpServers"].as_object() {
                for (name, conf) in servers {
                    if name != "videoping" && !out.iter().any(|(n, _, _)| n == name) {
                        out.push((name.clone(), dir.clone(), conf.clone()));
                    }
                }
            }
        }
    }
    out.sort_by(|a, b| a.0.cmp(&b.0));
    out
}

pub struct Options {
    pub exe: PathBuf,
    /// "" = Claude Code's default
    pub model: String,
    pub effort: String,
    pub system: String,
    pub mcp_port: u16,
    /// the folder it runs in (its sessions are kept per folder)
    pub dir: PathBuf,
    /// go on with this session (after a settings change)
    pub resume: Option<String>,
    /// servers of other folders brought along (name, configuration)
    pub extra: Vec<(String, Value)>,
}

/// The running `claude`.
pub struct Session {
    child: Child,
    stdin: ChildStdin,
    rx: Receiver<Event>,
    /// what it was started with (another model / effort / servers restarts it)
    pub model: String,
    pub effort: String,
    pub servers: Vec<String>,
    next_id: u64,
}

impl Session {
    pub fn start(o: &Options) -> Result<Session, String> {
        let _ = std::fs::create_dir_all(&o.dir);
        let mut servers = serde_json::Map::new();
        for (name, conf) in &o.extra {
            servers.insert(name.clone(), conf.clone());
        }
        servers.insert("videoping".into(), json!({"type": "http", "url": format!("http://127.0.0.1:{}/mcp", o.mcp_port)}));
        // in a file only the user can read (the servers' settings may hold keys; arguments are
        // visible to everyone on the machine)
        let mcp_file = o.dir.join("mcp.json");
        {
            use std::os::unix::fs::OpenOptionsExt;
            let mut f = std::fs::OpenOptions::new()
                .write(true)
                .create(true)
                .truncate(true)
                .mode(0o600)
                .open(&mcp_file)
                .map_err(|e| format!("{}: {e}", mcp_file.display()))?;
            f.write_all(json!({ "mcpServers": servers }).to_string().as_bytes()).map_err(|e| e.to_string())?;
        }
        let mcp = mcp_file.display().to_string();
        let mut cmd = Command::new(&o.exe);
        cmd.current_dir(&o.dir)
            .args(["-p", "--input-format", "stream-json", "--output-format", "stream-json", "--verbose"])
            .args(["--tools", ""])
            .args(["--mcp-config", &mcp])
            .args(["--permission-prompt-tool", "stdio"])
            .args(["--system-prompt", &o.system]);
        if !o.model.trim().is_empty() {
            cmd.args(["--model", o.model.trim()]);
        }
        if !o.effort.is_empty() {
            cmd.args(["--effort", &o.effort]);
        }
        if let Some(id) = &o.resume {
            cmd.args(["--resume", id]);
        }
        let mut child = cmd
            .stdin(Stdio::piped())
            .stdout(Stdio::piped())
            .stderr(Stdio::piped())
            .spawn()
            .map_err(|e| format!("Claude Code could not be started ({}): {e}", o.exe.display()))?;
        let stdin = child.stdin.take().ok_or("no stdin")?;
        let stdout = child.stdout.take().ok_or("no stdout")?;
        let stderr = child.stderr.take().ok_or("no stderr")?;
        let err_tail = Arc::new(Mutex::new(Vec::<String>::new()));
        let et = err_tail.clone();
        std::thread::spawn(move || {
            for line in BufReader::new(stderr).lines().map_while(Result::ok) {
                if let Ok(mut g) = et.lock() {
                    g.push(line);
                    let n = g.len();
                    if n > 8 {
                        g.drain(..n - 8);
                    }
                }
            }
        });
        let (tx, rx) = channel();
        std::thread::spawn(move || {
            for line in BufReader::new(stdout).lines().map_while(Result::ok) {
                for e in parse(&line) {
                    if tx.send(e).is_err() {
                        return;
                    }
                }
            }
            // let stderr arrive
            std::thread::sleep(std::time::Duration::from_millis(200));
            let tail = err_tail.lock().map(|g| g.join("\n")).unwrap_or_default();
            let _ = tx.send(Event::Exit(tail));
        });
        Ok(Session { child, stdin, rx, model: o.model.clone(), effort: o.effort.clone(), servers: o.extra.iter().map(|x| x.0.clone()).collect(), next_id: 0 })
    }

    fn write(&mut self, v: &Value) -> Result<(), String> {
        writeln!(self.stdin, "{v}").and_then(|_| self.stdin.flush()).map_err(|e| format!("Claude Code: {e}"))
    }

    /// A message from the user (a new turn).
    pub fn send(&mut self, text: &str) -> Result<(), String> {
        self.write(&json!({"type": "user", "message": {"role": "user", "content": text}}))
    }

    /// The answer to an `Ask`.
    pub fn answer(&mut self, request: &str, allow: bool, input: &Value, why: &str) -> Result<(), String> {
        let decision = if allow { json!({"behavior": "allow", "updatedInput": input}) } else { json!({"behavior": "deny", "message": why}) };
        self.write(&json!({"type": "control_response", "response": {"subtype": "success", "request_id": request, "response": decision}}))
    }

    /// Stop the turn (the session stays).
    pub fn interrupt(&mut self) -> Result<(), String> {
        self.next_id += 1;
        let id = format!("videoping-{}", self.next_id);
        self.write(&json!({"type": "control_request", "request_id": id, "request": {"subtype": "interrupt"}}))
    }

    pub fn events(&self) -> Vec<Event> {
        self.rx.try_iter().collect()
    }
}

impl Drop for Session {
    fn drop(&mut self) {
        let _ = self.child.kill();
        let _ = self.child.wait();
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn stream_json_events() {
        let init = r#"{"type":"system","subtype":"init","session_id":"s1","model":"claude-opus-5-5","mcp_servers":[{"name":"videoping","status":"connected"},{"name":"tixl","status":"failed"}]}"#;
        assert_eq!(parse(init), vec![Event::Init { session: "s1".into(), model: "claude-opus-5-5".into(), servers: vec![("videoping".into(), "connected".into()), ("tixl".into(), "failed".into())] }]);
        let asst = r#"{"type":"assistant","message":{"content":[{"type":"thinking","thinking":"x"},{"type":"text","text":"On it."},{"type":"tool_use","id":"t1","name":"mcp__videoping__set","input":{"address":"/bpm","value":128}}]}}"#;
        assert_eq!(
            parse(asst),
            vec![Event::Text("On it.".into()), Event::ToolUse { id: "t1".into(), name: "mcp__videoping__set".into(), input: json!({"address": "/bpm", "value": 128}) }]
        );
        let res = r#"{"type":"user","message":{"content":[{"type":"tool_result","tool_use_id":"t1","content":[{"type":"text","text":"ok"},{"type":"image","source":{"type":"base64","data":"iVBO"}}]}]}}"#;
        match &parse(res)[0] {
            Event::ToolResult { id, text, is_error, png } => {
                assert_eq!((id.as_str(), text.as_str(), *is_error), ("t1", "ok", false));
                assert_eq!(png.as_deref(), Some(&[0x89, 0x50, 0x4e][..]));
            }
            e => panic!("{e:?}"),
        }
        let ask = r#"{"type":"control_request","request_id":"r9","request":{"subtype":"can_use_tool","tool_name":"mcp__videoping__set","input":{"address":"/bpm"},"tool_use_id":"t1"}}"#;
        assert_eq!(parse(ask), vec![Event::Ask { request: "r9".into(), tool: "mcp__videoping__set".into(), input: json!({"address": "/bpm"}) }]);
        let done = r#"{"type":"result","subtype":"success","is_error":false,"result":"On it.","usage":{"input_tokens":10,"cache_read_input_tokens":100,"cache_creation_input_tokens":5,"output_tokens":7}}"#;
        assert_eq!(parse(done), vec![Event::Done { error: None, usage: (115, 7) }]);
        let fail = r#"{"type":"result","subtype":"error_during_execution","is_error":true}"#;
        assert_eq!(parse(fail), vec![Event::Done { error: Some("error_during_execution".into()), usage: (0, 0) }]);
        assert!(parse("not json").is_empty());
        let local = r#"{"type":"system","subtype":"local_command","content":"<local-command-stdout>5 MCP server(s)</local-command-stdout>"}"#;
        assert_eq!(parse(local), vec![Event::Local("5 MCP server(s)".into())]);
        assert_eq!(short_name("mcp__videoping__frame"), "frame");
        assert_eq!(short_name("mcp__tixl__set_param"), "tixl: set_param");
        assert!(is_ours("mcp__videoping__set") && !is_ours("mcp__tixl__x"));
    }
}
