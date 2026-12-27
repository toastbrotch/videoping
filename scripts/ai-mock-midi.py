# Mock of the Anthropic Messages API for the midi mapping ai self-test (VIDEOPING_SELFTEST_MIDIAI):
# a scripted mapping: three corner pads (listen), an LED test, the bindings, a check press.
# usage: ai-mock-midi.py <port> <log.jsonl>
import json, sys
from http.server import BaseHTTPRequestHandler, HTTPServer
LOG = sys.argv[2]

def use(i, name, inp):
    return {"type": "tool_use", "id": f"tu{i}", "name": name, "input": inp}

STEPS = [
    [{"type": "text", "text": "Press the **top left** pad."}, use(1, "listen", {})],
    [{"type": "text", "text": "Now the **top right** pad."}, use(2, "listen", {})],
    [{"type": "text", "text": "And the **bottom left** pad."}, use(3, "listen", {})],
    [{"type": "text", "text": "8 x 8, notes 56..63 in the top row, rows step down by 8. Writing the bindings and trying a color."},
     use(4, "led_test", {"messages": [{"channel": 1, "note": 56, "value": 5}], "seconds": 2}),
     use(5, "set_bindings", {"bindings": [
         {"channel": 1, "note": 56, "address": "/page/slot/1/load", "feedback": {"type": "values", "map": {"loaded": 5, "L1": 45}, "other": 0}, "feedback_address": "/page/slot/1/state"},
         {"channel": 1, "note": 63, "address": "/master/blackout"},
         {"channel": 1, "note": 0, "address": "/layer/1/select"},
         {"channel": 1, "cc": 48, "address": "/layer/1/mix"}]})],
    [{"type": "text", "text": "Press any pad to check."}, use(6, "listen", {})],
    [{"type": "text", "text": "That was note 63: **blackout**. Done."}],
]

class H(BaseHTTPRequestHandler):
    def log_message(self, *a): pass
    def do_POST(self):
        body = json.loads(self.rfile.read(int(self.headers["content-length"])))
        msgs = body["messages"]
        step = sum(1 for m in msgs if m["role"] == "assistant")
        info = {"step": step, "tools": [t["name"] for t in body["tools"]], "system_starts": body["system"][0]["text"][:40] if isinstance(body["system"], list) else body["system"][:40]}
        last = msgs[-1]
        if isinstance(last["content"], list):
            info["results"] = [(b.get("tool_use_id"), b["content"][0]["text"] if b.get("content") else "") for b in last["content"] if b.get("type") == "tool_result"]
            info["user_text"] = [b["text"][:200] for b in last["content"] if b.get("type") == "text"]
        else:
            info["user_text"] = last["content"][:200]
        content = STEPS[min(step, len(STEPS) - 1)]
        stop = "tool_use" if any(c["type"] == "tool_use" for c in content) else "end_turn"
        out = {"content": content, "stop_reason": stop, "usage": {"input_tokens": 100, "output_tokens": 20}}
        open(LOG, "a").write(json.dumps(info) + "\n")
        data = json.dumps(out).encode()
        self.send_response(200); self.send_header("content-type", "application/json"); self.send_header("content-length", str(len(data))); self.end_headers()
        self.wfile.write(data)

HTTPServer(("127.0.0.1", int(sys.argv[1])), H).serve_forever()
