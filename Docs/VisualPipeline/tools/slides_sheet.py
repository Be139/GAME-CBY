"""Composite each rendered HUD panel over the scene frame (linear light, like the in-game overlay) and lay them out as a labelled contact sheet.
usage: slides_sheet.py <dir> <tag> [names...]"""
import os
import sys
import numpy as np
from PIL import Image, ImageDraw

d, tag = sys.argv[1], sys.argv[2]
only = sys.argv[3:]


def lin(a):
    a = a / 255.0
    return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)


def srgb(a):
    a = np.clip(a, 0, 1)
    return (np.where(a <= 0.0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - 0.055) * 255).astype(np.uint8)


sc = lin(np.asarray(Image.open(f"{d}/scene.png").convert("RGB"), dtype=np.float64))
names = sorted({f[len(tag) + 1:-8] for f in os.listdir(d) if f.startswith(tag + "_") and f.endswith("_uiB.png")})
if only:
    names = [n for n in names if any(o in n for o in only)]
tiles = []
for n in names:
    b = lin(np.asarray(Image.open(f"{d}/{tag}_{n}_uiB.png").convert("RGB"), dtype=np.float64))
    w = lin(np.asarray(Image.open(f"{d}/{tag}_{n}_uiW.png").convert("RGB"), dtype=np.float64))
    a = np.clip(1 - (w - b).mean(axis=2, keepdims=True), 0, 1)
    out = Image.fromarray(srgb(sc * (1 - a) + b))
    out.save(f"{d}/{tag}_{n}.jpg", quality=90)
    t = out.resize((640, 360), Image.LANCZOS)
    ImageDraw.Draw(t).rectangle((0, 0, 640, 22), fill=(0, 0, 0))
    ImageDraw.Draw(t).text((6, 5), n, fill=(255, 255, 255))
    tiles.append(t)
cols = 3
rows = (len(tiles) + cols - 1) // cols
for page in range(0, rows, 4):
    sheet = Image.new("RGB", (cols * 640, min(4, rows - page) * 360), (20, 20, 20))
    for i, t in enumerate(tiles[page * cols:(page + 4) * cols]):
        sheet.paste(t, ((i % cols) * 640, (i // cols) * 360))
    sheet.save(f"{d}/{tag}_sheet_{page // 4}.jpg", quality=88)
print(len(names), names)
