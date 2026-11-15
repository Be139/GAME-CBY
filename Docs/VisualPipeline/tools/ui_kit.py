"""HEARTH UI style kit, 2026-11-09. Two families share one shape language: cyan for the system and the companion unit's view, warm for the human's glasses.
Panels are dark glass with a hairline border and two corner brackets; the viewfinder frames the companion view; chips hold key hints."""
import os
import sys
from PIL import Image, ImageDraw

out = sys.argv[1]
os.makedirs(out, exist_ok=True)


def panel(name, fill_top, fill_bottom, border, bracket, size=96, arm=14):
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    for y in range(size):
        k = y / (size - 1)
        c = tuple(int(fill_top[i] + (fill_bottom[i] - fill_top[i]) * k) for i in range(4))
        d.line((0, y, size - 1, y), fill=c)
    d.rectangle((0, 0, size - 1, size - 1), outline=border, width=1)
    d.rectangle((0, 0, arm, 1), fill=bracket); d.rectangle((0, 0, 1, arm), fill=bracket)
    d.rectangle((size - 1 - arm, size - 2, size - 1, size - 1), fill=bracket); d.rectangle((size - 2, size - 1 - arm, size - 1, size - 1), fill=bracket)
    im.save(f"{out}/{name}.png")


panel("UI_Panel_System", (14, 32, 44, 222), (8, 20, 30, 214), (110, 190, 210, 110), (150, 222, 236, 235))
panel("UI_Panel_Human", (22, 24, 30, 214), (14, 16, 22, 206), (228, 184, 139, 100), (240, 204, 160, 235))

# viewfinder: four corner brackets and small mid-edge ticks, white so the image colour tints it
S, A, T = 256, 44, 3
im = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(im); w = (255, 255, 255, 255)
for (x, y, sx, sy) in ((0, 0, 1, 1), (S - 1, 0, -1, 1), (0, S - 1, 1, -1), (S - 1, S - 1, -1, -1)):
    d.rectangle(sorted((x, x + sx * A))[0:1] + [min(y, y + sy * (T - 1))] + sorted((x, x + sx * A))[1:2] + [max(y, y + sy * (T - 1))], fill=w)
    d.rectangle([min(x, x + sx * (T - 1)), min(y, y + sy * A), max(x, x + sx * (T - 1)), max(y, y + sy * A)], fill=w)
m = S // 2
d.rectangle((m - 1, 0, m + 1, 10), fill=(255, 255, 255, 160)); d.rectangle((m - 1, S - 11, m + 1, S - 1), fill=(255, 255, 255, 160))
d.rectangle((0, m - 1, 10, m + 1), fill=(255, 255, 255, 160)); d.rectangle((S - 11, m - 1, S - 1, m + 1), fill=(255, 255, 255, 160))
im.save(f"{out}/UI_Viewfinder.png")


def chip(name, accent):
    im = Image.new("RGBA", (64, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, 63, 63), fill=(6, 16, 24, 228), outline=accent[:3] + (170,), width=1)
    d.rectangle((0, 0, 2, 63), fill=accent)
    im.save(f"{out}/{name}.png")


chip("UI_Chip_System", (130, 220, 235, 255))
chip("UI_Chip_Human", (232, 190, 140, 255))

# divider that fades out at both ends
im = Image.new("RGBA", (256, 4), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
for x in range(256):
    a = int(255 * min(1, x / 40, (255 - x) / 40))
    d.line((x, 1, x, 2), fill=(255, 255, 255, a))
im.save(f"{out}/UI_Rule.png")

im = Image.new("RGBA", (32, 32), (0, 0, 0, 0)); ImageDraw.Draw(im).ellipse((4, 4, 27, 27), fill=(255, 255, 255, 255)); im.save(f"{out}/UI_Dot.png")
print(sorted(os.listdir(out)))


def frame(name, border, bracket, size=96, arm=14):
    """Border and corner brackets only, for laying over a backdrop whose colour scripts control."""
    im = Image.new("RGBA", (size, size), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, size - 1, size - 1), outline=border, width=1)
    d.rectangle((0, 0, arm, 1), fill=bracket); d.rectangle((0, 0, 1, arm), fill=bracket)
    d.rectangle((size - 1 - arm, size - 2, size - 1, size - 1), fill=bracket); d.rectangle((size - 2, size - 1 - arm, size - 1, size - 1), fill=bracket)
    im.save(f"{out}/{name}.png")


frame("UI_Frame_System", (110, 190, 210, 120), (150, 222, 236, 235))
frame("UI_Frame_Human", (228, 184, 139, 110), (240, 204, 160, 235))
print("frames")

# 2026-11-09 pass 2: red frame for the shutdown and warning screens, the only place red appears
frame("UI_Frame_Alert", (224, 106, 90, 130), (240, 128, 108, 240))
print("alert frame")
