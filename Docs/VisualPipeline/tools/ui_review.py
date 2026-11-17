# Used by ui_review.sh: with "prep" it fills ui_review.cs for a job list; without, it tiles the rendered results.
# ui_review.py SHEET.jpg COLS "name|kind|arg;..." [prep]
import json, os, subprocess, sys
from PIL import Image, ImageDraw
T = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
sheet, cols, jobs = sys.argv[1], int(sys.argv[2]), sys.argv[3]
src = open(T + "/ui_review.cs", encoding="utf-8").read().replace('"JOBS"', json.dumps(jobs)).replace("ROOTDIR", os.environ.get("REVIEW_ROOT", "Assets/Prefabs/UI/HearthHud/V2")).replace("SUFFIX", os.environ.get("REVIEW_SUFFIX", ""))
open(T + "/_work/ui_review_run.cs", "w", encoding="utf-8").write(src)
if len(sys.argv) > 4 and sys.argv[4] == "prep":
    sys.exit(0)
names = [j.split("|")[0] for j in jobs.split(";") if j.strip()]
W, H = 800, 450
rows = (len(names) + cols - 1) // cols
S = Image.new("RGB", (W * cols, H * rows), (0, 0, 0))
d = ImageDraw.Draw(S)
for i, n in enumerate(names):
    try:
        im = Image.open(f"{T}/_work/ui_review/{n}{os.environ.get("REVIEW_SUFFIX", "")}.jpg").convert("RGB").resize((W, H), Image.LANCZOS)
    except Exception:
        continue
    S.paste(im, ((i % cols) * W, (i // cols) * H))
    d.rectangle(((i % cols) * W, (i // cols) * H, (i % cols) * W + 8 * len(n) + 8, (i // cols) * H + 15), fill=(0, 0, 0))
    d.text(((i % cols) * W + 4, (i // cols) * H + 2), n, fill=(255, 255, 0))
S.save(f"{T}/_work/ui_review/{sheet}", quality=88)
print("sheet", sheet)
