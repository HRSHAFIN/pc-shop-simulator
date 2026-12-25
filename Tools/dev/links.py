"""Checks every link in the documents: file, picture, line number, heading. Usage: links.py"""
import os, re, sys
from urllib.parse import unquote
sys.stdout.reconfigure(encoding="utf-8")
root = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
docs = [os.path.join(root, "README.md")] + [os.path.join(r, f) for r, d, fs in os.walk(os.path.join(root, "docs")) if "private" not in r for f in fs if f.endswith(".md")]

def slug(h):  # the way GitHub turns a heading into an anchor
    h = re.sub(r"\[([^\]]*)\]\([^)]*\)", r"\1", h).replace("`", "").replace("*", "").strip().lower()
    return re.sub(r"[^\w\- ]", "", h).replace(" ", "-")

def text(p):
    return re.sub(r"```.*?```", "", open(p, encoding="utf-8").read(), flags=re.S)

heads = {}
def anchors(p):
    if p not in heads:
        seen, out = {}, set()
        for h in re.findall(r"^#+ (.+)$", text(p), re.M):
            s = slug(h); n = seen.get(s, 0); seen[s] = n + 1; out.add(s if n == 0 else f"{s}-{n}")
        heads[p] = out
    return heads[p]

links = bad = 0; used = set()
for d in docs:
    for t in re.findall(r"\]\(([^)\s]+)\)", text(d)):
        if re.match(r"[a-z]+:", t): continue
        links += 1
        path, _, a = t.partition("#")
        f = os.path.normpath(os.path.join(os.path.dirname(d), unquote(path))) if path else d
        used.add(f); why = None
        if not os.path.exists(f): why = "missing"
        elif a and re.fullmatch(r"L\d+(-L\d+)?", a):
            if int(re.findall(r"\d+", a)[-1]) > sum(1 for _ in open(f, encoding="utf-8")): why = "no such line"
        elif a and f.endswith(".md") and a not in anchors(f): why = "no such heading"
        if why: bad += 1; print(f"{os.path.relpath(d, root)}: {t} ({why})")
for r, _, fs in os.walk(os.path.join(root, "docs")):
    if "private" in r: continue
    for x in fs:
        if x.lower().endswith((".jpg", ".png")) and os.path.join(r, x) not in used: print("not used:", os.path.relpath(os.path.join(r, x), root))
print(f"{links} links in {len(docs)} documents, {bad} broken"); sys.exit(bad > 0)
