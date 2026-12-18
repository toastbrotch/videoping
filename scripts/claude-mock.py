#!/usr/bin/env python3
"""A stand-in for Claude Code in its stream-json mode, for the self-test of the ai tab's Claude Code
provider (VIDEOPING_SELFTEST_CLAUDE=scripts/claude-mock.py): nothing is sent to Anthropic.

Per user message: a tool of another program (mcp__tixl__ping) and videoping's `set` (brightness 0.5),
each with a permission question (can_use_tool); an allowed `set` really goes to videoping's MCP
server (the url from --mcp-config). Its arguments are written to args.json in its folder."""
import json, sys, urllib.request

args = sys.argv[1:]
json.dump(args, open("args.json", "w"), indent=1)
mcp = json.load(open(args[args.index("--mcp-config") + 1]))["mcpServers"]["videoping"]["url"]


def out(v):
    sys.stdout.write(json.dumps(v) + "\n")
    sys.stdout.flush()


def ask(rid, tool, inp):
    out({"type": "control_request", "request_id": rid, "request": {"subtype": "can_use_tool", "tool_name": tool, "input": inp, "tool_use_id": rid}})
    for line in sys.stdin:
        v = json.loads(line)
        if v.get("type") == "control_response" and v["response"]["request_id"] == rid:
            return v["response"]["response"]["behavior"] == "allow"
    sys.exit(0)


def mcp_call(name, arguments):
    body = json.dumps({"jsonrpc": "2.0", "id": 1, "method": "tools/call", "params": {"name": name, "arguments": arguments}}).encode()
    req = urllib.request.Request(mcp, body, {"Content-Type": "application/json", "Accept": "application/json, text/event-stream"})
    return json.loads(urllib.request.urlopen(req, timeout=10).read())["result"]


def result(tid, content, err=False):
    out({"type": "user", "message": {"role": "user", "content": [{"type": "tool_result", "tool_use_id": tid, "content": content, "is_error": err}]}})


inited = False
for line in sys.stdin:
    v = json.loads(line)
    if v.get("type") != "user":
        continue
    if not inited:
        inited = True
        out({"type": "system", "subtype": "init", "session_id": "mock-session", "model": "mock-model", "mcp_servers": [{"name": "videoping", "status": "connected"}, {"name": "tixl", "status": "connected"}]})
    out({"type": "assistant", "message": {"content": [{"type": "text", "text": "On it."}, {"type": "tool_use", "id": "t1", "name": "mcp__tixl__ping", "input": {}}]}})
    if ask("r1", "mcp__tixl__ping", {}):
        result("t1", "pong")
    else:
        result("t1", "the user did not apply this change", True)
    inp = {"address": "/master/brightness", "value": 0.5}
    out({"type": "assistant", "message": {"content": [{"type": "tool_use", "id": "t2", "name": "mcp__videoping__set", "input": inp}]}})
    if ask("r2", "mcp__videoping__set", inp):
        r = mcp_call("set", inp)
        result("t2", r["content"], r.get("isError", False))
    else:
        result("t2", "the user did not apply this change", True)
    out({"type": "assistant", "message": {"content": [{"type": "text", "text": "Brightness is at half."}]}})
    out({"type": "result", "subtype": "success", "is_error": False, "result": "Brightness is at half.", "usage": {"input_tokens": 12, "output_tokens": 34}})
