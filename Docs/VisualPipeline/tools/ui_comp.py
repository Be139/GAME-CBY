"""Composites a UI render over its scene frame in linear space (as the overlay UI blends in game): coverage = 1 - (white - black), colour = the black render."""
import sys
import numpy as np
from PIL import Image


def lin(x):
    return np.where(x <= 0.04045, x / 12.92, ((x + 0.055) / 1.055) ** 2.4)


def srgb(x):
    x = np.clip(x, 0, 1)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * x ** (1 / 2.4) - 0.055)


d, name = sys.argv[1], sys.argv[2]
load = lambda f: np.asarray(Image.open(f"{d}/{name}_{f}.png").convert("RGB")).astype(np.float32) / 255
sc, b, w = lin(load("scene")), lin(load("uiB")), lin(load("uiW"))
a = np.clip(1 - (w - b).mean(axis=2, keepdims=True), 0, 1)
out = srgb(sc * (1 - a) + b)
Image.fromarray((out * 255).astype(np.uint8)).save(f"{d}/{name}.jpg", quality=90)
if len(sys.argv) > 4:
    y, x = int(sys.argv[3]), int(sys.argv[4])
    print(name, "coverage", round(float(a[y, x, 0]), 3))
else:
    print("composited", name)
