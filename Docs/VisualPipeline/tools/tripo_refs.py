"""Design images for the prop list through Tripo Studio (same account as the models), in the look of the project's style references.
Usage: tripo_refs.py <list file with lines id|faces|description> [max items]. Existing images are skipped. Prints the credit balance before and after.
The configuration card is confirmed directly, as the user authorised for this visual work."""
import glob
import json
import os
import shutil
import subprocess
import sys
import threading
import time

V = sorted(glob.glob(r"C:/CodexHome/plugins/cache/tripo-studio-plugins/tripo-studio-plugin/*/mcp/bootstrap.mjs"))[-1].replace("\\", "/").rsplit("/mcp/", 1)[0]
REFS = r"E:/GAME-CBY_VisualBackup/generated/refs"
STYLE = r"D:/UGit/GAME-CBY/Docs/VisualPipeline/references/style"
STYLE_IMAGES = [STYLE + "/clay_room.jpg", STYLE + "/virginia_home.jpg", STYLE + "/laststop_study.jpg"]
HEAD = ("Create one single object for a 3D game in the exact visual language of the reference images: very simple low-poly forms, large flat planes, "
        "soft small bevels, clean flat matte colours with only gentle gradients, muted warm-and-cool palette, no fabric texture, no wrinkle detail, no wood grain, no small clutter. Object:")
TAIL = "Complete object fully visible, three-quarter view, plain neutral grey background, soft even light, no cast shadow, no text, no logo, no people."

p = subprocess.Popen(["node", V + "/mcp/bootstrap.mjs"], stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL, cwd=V, env=dict(os.environ))
lines = {}
counter = [100]


def reader():
    for raw in p.stdout:
        try:
            m = json.loads(raw.decode("utf-8", "replace"))
        except Exception:
            continue
        if "id" in m:
            lines[m["id"]] = m


threading.Thread(target=reader, daemon=True).start()


def rpc(method, params, timeout=180):
    counter[0] += 1
    i = counter[0]
    p.stdin.write((json.dumps({"jsonrpc": "2.0", "id": i, "method": method, "params": params}) + "\n").encode())
    p.stdin.flush()
    t = time.time()
    while i not in lines and time.time() - t < timeout:
        time.sleep(0.2)
    return lines.get(i)


def call(name, args, timeout=180):
    r = rpc("tools/call", {"name": name, "arguments": args}, timeout) or {}
    res = r.get("result", {})
    if res.get("isError") or "error" in r:
        print("ERROR", name, json.dumps(res.get("content") or r.get("error"), ensure_ascii=False)[:400], flush=True)
        return None
    return res.get("structuredContent") or {}


def review_id(s):
    return (s.get("task") or {}).get("task_id") or s.get("review_id") or (s.get("review") or {}).get("review_id")


def credits():
    return (call("tripo_get_payment", {}) or {}).get("payment", {}).get("wallet", {}).get("total_credit")


rpc("initialize", {"protocolVersion": "2025-03-26", "capabilities": {}, "clientInfo": {"name": "tripo-refs", "version": "1"}})
p.stdin.write((json.dumps({"jsonrpc": "2.0", "method": "notifications/initialized"}) + "\n").encode())
p.stdin.flush()
before = credits()
limit = int(sys.argv[2]) if len(sys.argv) > 2 else 999
jobs = []
for line in open(sys.argv[1], encoding="utf-8"):
    f = line.strip().split("|")
    if len(f) < 3:
        continue
    item, desc = f[0], f[2]
    out = os.path.join(REFS, item, "ref", "image_0.png")
    if os.path.exists(out):
        continue
    if len(jobs) >= limit:
        break
    os.makedirs(os.path.dirname(out), exist_ok=True)
    s = call("tripo_generate_image", {"prompt": f"{HEAD} {desc}. {TAIL}", "image_paths": STYLE_IMAGES, "model_version": "gpt_image_2", "amount": 1, "resolution": "1K", "scale": "1:1"})
    rid = review_id(s or {})
    if not rid:
        print("no review", item, json.dumps(s, ensure_ascii=False)[:300], flush=True)
        continue
    c = call("tripo_ui_review", {"review_id": rid, "action": "confirm"})
    print("submitted", item, (c or {}).get("review", {}).get("status"), flush=True)
    jobs.append((item, rid, out))

for item, rid, out in jobs:
    w = call("tripo_task_wait", {"task_id": rid, "timeout_seconds": 600, "poll_seconds": 5}, timeout=660) or {}
    json.dump(w, open(os.path.join(os.path.dirname(out), "..", "image_task.json"), "w", encoding="utf-8"), ensure_ascii=False, indent=1)
    t = w.get("task", {})
    if t.get("status") != "succeeded":
        print("image failed", item, t.get("status"), json.dumps(t.get("error"), ensure_ascii=False)[:200], flush=True)
        continue
    d = call("tripo_download", {"task_id": rid}, timeout=300) or {}
    src = (d.get("download") or {}).get("path") or d.get("path")
    if not src:
        files = (d.get("download") or {}).get("files") or d.get("files") or []
        src = files[0].get("path") if files and isinstance(files[0], dict) else (files[0] if files else None)
    if not src or not os.path.exists(src):
        print("no download", item, json.dumps(d, ensure_ascii=False)[:400], flush=True)
        continue
    from PIL import Image
    Image.open(src).convert("RGB").save(out)
    print("image ok", item, flush=True)

print("credits", before, "->", credits(), flush=True)
p.terminate()
