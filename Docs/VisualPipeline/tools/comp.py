"""comp.py dir name: NAME_scene.png (+ NAME_uiB/uiW.png) -> NAME.png. UI coverage comes from the black/white pair; compositing is in linear light like the in-game overlay."""
import os
import sys
import numpy as np
from PIL import Image

d, n = sys.argv[1], sys.argv[2]


def lin(a):
    a = a / 255.0
    return np.where(a <= 0.04045, a / 12.92, ((a + 0.055) / 1.055) ** 2.4)


def srgb(a):
    a = np.clip(a, 0, 1)
    return (np.where(a <= 0.0031308, a * 12.92, 1.055 * a ** (1 / 2.4) - 0.055) * 255 + 0.5).astype(np.uint8)


scene = np.asarray(Image.open(f"{d}/{n}_scene.png").convert("RGB"), dtype=np.float64)
if os.path.exists(f"{d}/{n}_uiB.png"):
    b = lin(np.asarray(Image.open(f"{d}/{n}_uiB.png").convert("RGB"), dtype=np.float64))
    w = lin(np.asarray(Image.open(f"{d}/{n}_uiW.png").convert("RGB"), dtype=np.float64))
    a = np.clip(1 - (w - b).mean(axis=2, keepdims=True), 0, 1)
    out = srgb(lin(scene) * (1 - a) + b)
else:
    out = scene.astype(np.uint8)
Image.fromarray(out).save(f"{d}/{n}.png")
Image.fromarray(out).resize((960, 540), Image.LANCZOS).save(f"{d}/{n}_s.jpg", quality=85)
print("composited", n)
