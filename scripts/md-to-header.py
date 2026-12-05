#!/usr/bin/env python3
"""Move a shader's .md documentation into its ISF header (one-time conversion of the shader pack).

    scripts/md-to-header.py [--write] <shader.fs>...

Without --write it only reports. What goes where (isf-extensions.md):
- the first paragraph of the .md (without "`x.fs` is an ISF ... from the videoping shader pack.") stays
  only when it says more than the header's DESCRIPTION; then it opens DOC
- "> ⚠ ..." lines -> a "## Notes" section in DOC (a FOOTPRINT is not derived: measure it, see
  VIDEOPING_SELFTEST_FOOTPRINT in dev.md)
- slider table rows (| **Label** | range | default | what it does |) -> a DESCRIPTION in the input whose
  LABEL (or NAME) is the label (plain text); range and default are dropped (they are in the header)
- everything else (sections, tips, other tables) -> DOC, a list of markdown lines, at the end of the header
- the title and the license line are dropped (file name, CREDIT)
The header text is edited in place (its formatting stays); the result is checked: the new header is the
old one plus exactly these keys. The .md is deleted with --write.
"""
import json
import re
import sys
from pathlib import Path


def plain(s: str) -> str:
    s = re.sub(r"\[([^\]]+)\]\([^)]*\)", r"\1", s)
    s = s.replace("**", "").replace("`", "")
    s = re.sub(r"(?<![\w*])\*(?!\s)(.+?)(?<!\s)\*(?![\w*])", r"\1", s)
    return s.strip()


def cells(line: str):
    t = line.strip().strip("|")
    return [c.strip() for c in t.split("|")]


def is_sep(c):
    return all(set(x) <= set("-: ") for x in c)


def header_span(src: str):
    a = src.index("/*")
    b = src.index("*/", a)
    return a + 2, b


def obj_end(s: str, i: int) -> int:
    """index of the } that closes the { at s[i] (json strings respected)"""
    depth, k, n = 0, i, len(s)
    while k < n:
        c = s[k]
        if c == '"':
            k += 1
            while s[k] != '"':
                k += 2 if s[k] == "\\" else 1
        elif c in "{[":
            depth += 1
        elif c in "}]":
            depth -= 1
            if depth == 0:
                return k
        k += 1
    raise ValueError("unbalanced")


def convert(fs: Path):
    md_p = fs.with_suffix(".md")
    src = fs.read_text()
    md = md_p.read_text()
    a, b = header_span(src)
    hjson = src[a:b]
    head = json.loads(hjson)
    if any(k in head for k in ("DOC", "FOOTPRINT")):
        return None, ["already converted"]
    inputs = head.get("INPUTS", [])
    by_label = {}
    for inp in inputs:
        if inp.get("TYPE") in ("image", "audio"):
            continue
        by_label.setdefault(inp.get("LABEL", inp["NAME"]), inp["NAME"])
        by_label.setdefault(inp["NAME"], inp["NAME"])

    notes = []
    lines = md.split("\n")
    # drop the title
    i = 0
    while i < len(lines) and not lines[i].strip():
        i += 1
    if i < len(lines) and lines[i].startswith("# "):
        i += 1
    while i < len(lines) and not lines[i].strip():
        i += 1
    lines = lines[i:]

    notes, descs, doc = [], {}, []
    first_para_done = False
    intro = []
    k = 0
    while k < len(lines):
        ln = lines[k]
        t = ln.strip()
        if t.startswith("License:") and "CC BY-NC-SA" in t:
            k += 1
            continue
        if t.startswith(">") and "⚠" in t:
            w = [t.lstrip("> ").replace("⚠️", "").replace("⚠", "").strip()]
            k += 1
            while k < len(lines) and lines[k].strip().startswith(">"):
                w.append(lines[k].strip().lstrip("> ").strip())
                k += 1
            notes.append(plain(" ".join(w)))
            continue
        if t.startswith("|"):
            # a table: slider rows go to the inputs, the rest stays
            rows = []
            while k < len(lines) and lines[k].strip().startswith("|"):
                rows.append(lines[k])
                k += 1
            kept = []
            for r in rows:
                c = cells(r)
                first = c[0]
                if first.startswith("**") and first.endswith("**") and len(c) >= 3:
                    label = first[2:-2].strip()
                    name = by_label.get(label)
                    if name and name not in descs:
                        descs[name] = plain(c[-1])
                        continue
                    if not name:
                        notes.append(f"row without input: {label}")
                kept.append(r)
            # header + separator only left -> the table is gone
            body = [r for r in kept if not is_sep(cells(r))]
            if len(body) > 1:
                doc.extend(kept)
            continue
        if not first_para_done:
            if t == "" and intro:
                first_para_done = True
                k += 1
                continue
            if t and not t.startswith("#"):
                intro.append(ln)
                k += 1
                continue
            first_para_done = True
        doc.append(ln)
        k += 1

    # the intro without the pack sentence
    intro_text = "\n".join(intro)
    intro_text = re.sub(r"^`[^`]+\.fs` is an ISF (effect|generator)[^.]*?videoping shader pack\.\s*", "", intro_text)
    desc = head.get("DESCRIPTION", "")
    if intro_text.strip() and plain(intro_text).replace("\n", " ") != plain(desc):
        doc = intro_text.split("\n") + [""] + doc
        notes.append("intro differs from DESCRIPTION: kept in DOC")

    # headings whose section became empty
    out = []
    for j, ln in enumerate(doc):
        if ln.startswith("#"):
            rest = doc[j + 1:]
            nxt = next((x for x in rest if x.strip()), None)
            if nxt is None or (nxt.startswith("#") and nxt.count("#") <= ln.split(" ")[0].count("#")):
                continue
        out.append(ln)
    # blank lines: none at the ends, never two
    doc = []
    for ln in out:
        if not ln.strip() and (not doc or not doc[-1].strip()):
            continue
        doc.append(ln.rstrip())
    while doc and not doc[-1].strip():
        doc.pop()

    missing = [i["NAME"] for i in inputs if i.get("TYPE") not in ("image", "audio") and i["NAME"] not in descs]
    if missing:
        notes.append("inputs without a description: " + ", ".join(missing))

    # edit the header text
    h = hjson
    # inputs, from the last one (offsets stay valid)
    ins_pos = []
    for inp in inputs:
        if inp["NAME"] not in descs:
            continue
        m = re.search(r'\{\s*"NAME"\s*:\s*' + re.escape(json.dumps(inp["NAME"])), h)
        if not m:
            notes.append(f"input not found in text: {inp['NAME']}")
            continue
        e = obj_end(h, m.start())
        # indentation of the input line
        ls = h.rfind("\n", 0, m.start()) + 1
        ind = re.match(r"\s*", h[ls:]).group(0)
        ins_pos.append((e, f',\n{ind}  "DESCRIPTION": {json.dumps(descs[inp["NAME"]], ensure_ascii=False)} '))
    for e, txt in sorted(ins_pos, reverse=True):
        # trim spaces before the closing brace
        s0 = e
        while h[s0 - 1] == " ":
            s0 -= 1
        h = h[:s0] + txt + h[e:]
    # the "> ⚠" lines: a "Notes" section in DOC, before its first heading
    if notes:
        k = next((i for i, l in enumerate(doc) if l.startswith("## ")), len(doc))
        notes_sec = ["## Notes", ""] + notes + [""]
        doc = doc[:k] + notes_sec + doc[k:]
        while doc and not doc[-1].strip():
            doc.pop()
    # DOC at the end
    if doc:
        end = h.rstrip().rfind("}")
        body = ",\n".join("    " + json.dumps(x, ensure_ascii=False) for x in doc)
        pre = h[:end].rstrip()
        h = pre + ',\n  "DOC": [\n' + body + "\n  ]\n" + h[end:]
    new_head = json.loads(h)
    # check: old + exactly the new keys
    chk = json.loads(hjson)
    if doc:
        chk["DOC"] = doc
    for inp in chk.get("INPUTS", []):
        if inp["NAME"] in descs:
            inp["DESCRIPTION"] = descs[inp["NAME"]]
    assert new_head == chk, f"{fs}: header check failed"
    return src[:a] + h + src[b:], notes


def main():
    args = sys.argv[1:]
    write = "--write" in args
    files = [Path(x) for x in args if x != "--write"]
    for fs in files:
        if not fs.with_suffix(".md").exists():
            print(f"{fs}: no .md")
            continue
        new, notes = convert(fs)
        print(f"{fs}: " + ("; ".join(notes) if notes else "ok"))
        if write and new:
            fs.write_text(new)
            fs.with_suffix(".md").unlink()


if __name__ == "__main__":
    main()
