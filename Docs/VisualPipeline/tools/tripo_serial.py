"""Tripo, one model at a time: design image -> textured model -> FBX, finishing each item before the next is submitted.
Usage: tripo_serial.py <list file with lines id|face limit[|image path]> [max new submissions]

Why serial: on 2026-11-16 the Tripo session was revoked twice after 10 to 12 paid jobs were submitted back to back. Jobs that were already
submitted keep running in the cloud, so anything with a remote project id (task.json or the plugin's task list) is adopted and only exported.
The run stops at the first authentication error instead of carrying on. The user authorised confirming the plugin's configuration card directly."""
import glob
import json
import os
import shutil
import subprocess
import sys
import threading
import time
import zipfile

V = sorted(glob.glob(r"C:/CodexHome/plugins/cache/tripo-studio-plugins/tripo-studio-plugin/*/mcp/bootstrap.mjs"))[-1].replace("\\", "/").rsplit("/mcp/", 1)[0]
OUT = r"E:/GAME-CBY_VisualBackup/generated/tripo"
REFS = r"E:/GAME-CBY_VisualBackup/generated/refs"
MAX_NEW = int(sys.argv[2]) if len(sys.argv) > 2 else 99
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


class AuthLost(Exception):
    pass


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
    text = json.dumps(res.get("content") or r.get("error") or "", ensure_ascii=False)
    if res.get("isError") or "error" in r:
        print("ERROR", name, text[:260], flush=True)
        if "AUTH_" in text:
            raise AuthLost(name)
        return None
    sc = res.get("structuredContent") or {}
    top = sc.get("error") if isinstance(sc, dict) else None
    if isinstance(top, dict) and str(top.get("code", "")).startswith("AUTH"):
        raise AuthLost(name)
    return sc


def review_id(s):
    return (s.get("task") or {}).get("task_id") or s.get("review_id") or (s.get("review") or {}).get("review_id")


def project_of(task):
    if not task:
        return None
    return (task.get("result") or {}).get("project_id") or (task.get("remote") or {}).get("project_id") or ((task.get("remote") or {}).get("project_ids") or [None])[0]


def export(item, project):
    s = call("tripo_export_model", {"project_id": project, "format": "fbx", "texture_size": 2048, "texture_packaging": "zip", "name": item["id"]})
    rid = review_id(s or {})
    if not rid:
        print("no export review", item["id"], flush=True)
        return False
    call("tripo_ui_review", {"review_id": rid, "action": "confirm"})
    w = call("tripo_task_wait", {"task_id": rid, "timeout_seconds": 900, "poll_seconds": 8}, timeout=960) or {}
    if w.get("task", {}).get("status") != "succeeded":
        t = w.get("task", {}); print("export failed", item["id"], t.get("status"), json.dumps(t.get("error"), ensure_ascii=False)[:300], json.dumps(t.get("progress"), ensure_ascii=False)[:120], flush=True)
        return False
    d = call("tripo_download", {"task_id": rid}, timeout=300) or {}
    src = (d.get("download") or {}).get("path") or d.get("path")
    if not src:
        print("no download", item["id"], json.dumps(d, ensure_ascii=False)[:240], flush=True)
        return False
    ext = os.path.splitext(src)[1].lower()
    shutil.copy2(src, os.path.join(item["dir"], item["id"] + ext))
    if ext == ".zip":
        with zipfile.ZipFile(src) as z:
            for n in z.namelist():
                low = n.lower()
                if low.endswith(".fbx"):
                    open(os.path.join(item["dir"], item["id"] + ".fbx"), "wb").write(z.read(n))
                elif low.endswith((".png", ".jpg", ".jpeg")):
                    open(os.path.join(item["dir"], "texture_0" + os.path.splitext(low)[1]), "wb").write(z.read(n))
    print("saved", item["id"], flush=True)
    return True


rpc("initialize", {"protocolVersion": "2025-03-26", "capabilities": {}, "clientInfo": {"name": "tripo-serial", "version": "1"}})
p.stdin.write((json.dumps({"jsonrpc": "2.0", "method": "notifications/initialized"}) + "\n").encode())
p.stdin.flush()
new_count = 0
try:
    before = (call("tripo_get_payment", {}) or {}).get("payment", {}).get("wallet", {}).get("total_credit")
    print("credits before", before, flush=True)
    known = {}
    for t in (call("tripo_list_tasks", {"limit": 100}) or {}).get("tasks") or []:
        if t.get("kind") == "model.generate":
            known[t.get("task_id")] = t
    for line in open(sys.argv[1], encoding="utf-8"):
        f = line.strip().split("|")
        if len(f) < 2:
            continue
        item = {"id": f[0], "faces": int(f[1])}
        item["image"] = f[2] if len(f) > 2 and f[2] else os.path.join(REFS, item["id"], "ref", "image_0.png")
        item["dir"] = os.path.join(OUT, item["id"])
        if os.path.exists(os.path.join(item["dir"], item["id"] + ".fbx")):
            continue
        os.makedirs(item["dir"], exist_ok=True)
        project = None
        tf = os.path.join(item["dir"], "task.json")
        rf = os.path.join(item["dir"], "review_id.txt")
        if os.path.exists(tf):
            project = project_of(json.load(open(tf, encoding="utf-8")).get("task"))
        if not project and os.path.exists(rf):
            project = project_of(known.get(open(rf, encoding="utf-8").read().strip()))
        if project:
            print("adopting", item["id"], project[:8], flush=True)
        else:
            if new_count >= MAX_NEW:
                print("skipped (submission limit)", item["id"], flush=True)
                continue
            if not os.path.exists(item["image"]):
                print("no image", item["id"], flush=True)
                continue
            s = call("tripo_generate_model", {"tier": "high_detail", "mode": "image", "image_path": item["image"], "face_limit": item["faces"], "texture": True, "pbr": False, "texture_quality": "standard"})
            rid = review_id(s or {})
            if not rid:
                print("no review", item["id"], flush=True)
                continue
            call("tripo_ui_review", {"review_id": rid, "action": "confirm"})
            open(rf, "w", encoding="utf-8").write(rid)
            new_count += 1
            print("submitted", item["id"], flush=True)
            w = call("tripo_task_wait", {"task_id": rid, "timeout_seconds": 1200, "poll_seconds": 10}, timeout=1260) or {}
            json.dump(w, open(tf, "w", encoding="utf-8"), ensure_ascii=False, indent=1)
            if w.get("task", {}).get("status") != "succeeded":
                print("model failed", item["id"], w.get("task", {}).get("status"), flush=True)
                continue
            project = project_of(w.get("task"))
            print("model ok", item["id"], flush=True)
        if project:
            export(item, project)
        time.sleep(4)
    after = (call("tripo_get_payment", {}) or {}).get("payment", {}).get("wallet", {}).get("total_credit")
    print("credits", before, "->", after, "new submissions", new_count, flush=True)
except AuthLost as e:
    print("STOPPED: login lost at", e, "- nothing further was submitted", flush=True)
p.terminate()
