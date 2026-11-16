# UI screen share from real renders: ui_measure.py TAG NAME1 NAME2 ...   (files from shot.sh in _work/shots)
# Coverage comes from the black/white pair (alpha = 1 - (white - black)); element sizes from NAME_rects.tsv (1920x1080 pixels).
# Visual angle assumes a 24-inch 1080p monitor at 60 cm: one pixel = 0.0264 degrees.
import sys, math, csv
import numpy as np
from PIL import Image

D = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/shots"
tag, names = sys.argv[1], sys.argv[2:]
DEG_PER_PX = math.degrees(math.atan((53.13 / 1920) / 60.0))
out = []
for n in names:
    b = np.asarray(Image.open(f"{D}/{n}_uiB.png").convert("RGB").resize((960, 540)), dtype=np.float32) / 255
    w = np.asarray(Image.open(f"{D}/{n}_uiW.png").convert("RGB").resize((960, 540)), dtype=np.float32) / 255
    alpha = np.clip(1 - (w - b).mean(axis=2), 0, 1)
    touched = (alpha > 0.06).mean() * 100          # share of the screen with anything drawn on it
    weighted = alpha.mean() * 100                  # opacity-weighted share: how much picture is actually hidden
    centre = (alpha[135:405, 240:720] > 0.06).mean() * 100   # middle half of the screen in each direction
    lower_mid = (alpha[297:486, 240:720] > 0.06).mean() * 100  # the band where the subject usually sits
    rows = list(csv.reader(open(f"{D}/{n}_rects.tsv", encoding="utf-8"), delimiter="\t"))
    texts = [r for r in rows if r and r[0] == "text"]
    sizes = sorted({round(float(r[7])) for r in texts})
    bold = sum(1 for r in texts if "Bold" in r[8].split("/")[0] or r[8].endswith("Bold") or r[8].endswith("SemiBold") or r[8].endswith("Heavy") or r[8].endswith("Black"))
    out.append((n, touched, weighted, centre, lower_mid, len(texts), sizes, bold))
    print(f"\n== {n}: drawn on {touched:.1f}% of screen, opacity-weighted {weighted:.1f}%, centre area {centre:.1f}%, lower-middle band {lower_mid:.1f}%")
    print(f"   texts {len(texts)}, distinct sizes {sizes}, bold {bold}")
    big = sorted(rows, key=lambda r: -float(r[4]) * float(r[5]))
    seen = 0
    for r in big:
        if not r: continue
        area = float(r[4]) * float(r[5]) / (1920 * 1080) * 100
        if r[0] == "graphic" and area < 1.0: continue
        if r[0] == "text":
            cap = float(r[7]) * 0.7
            print(f"   text  {r[1][:44]:44s} x{r[2]:>5} y{r[3]:>5} {r[4]:>5}x{r[5]:<4} {area:5.2f}%  {float(r[7]):4.0f}px {cap * DEG_PER_PX * 60:4.0f}'  {r[8]:18s} {r[9][:22]:22s} {r[10][:26]}")
        else:
            seen += 1
            if seen > 8: continue
            print(f"   panel {r[1][:44]:44s} x{r[2]:>5} y{r[3]:>5} {r[4]:>5}x{r[5]:<4} {area:5.2f}%  alpha {r[6]}")
with open(f"{D}/{tag}_summary.tsv", "w", encoding="utf-8") as f:
    for o in out:
        f.write("\t".join([o[0], f"{o[1]:.1f}", f"{o[2]:.1f}", f"{o[3]:.1f}", f"{o[4]:.1f}", str(o[5]), ",".join(map(str, o[6])), str(o[7])]) + "\n")
