# f01_morning_view.py OUT.png [seed]: paints the morning view behind the 17F01 living-room window (2026-12-01).
# Soft sky gradient, a sun glow and three hazy layers of building silhouettes (aerial perspective, low contrast), so the
# window reads as a bright morning instead of a flat white sheet. Pure image, no models. Used by M_F01_MorningGlass (URP Unlit).
import sys, random
from PIL import Image, ImageDraw, ImageFilter

W, H = 1024, 512
out = sys.argv[1]
rng = random.Random(int(sys.argv[2]) if len(sys.argv) > 2 else 1201)

def lerp(a, b, t):
    return tuple(int(round(a[i] + (b[i] - a[i]) * t)) for i in range(3))

horizon = 0.40  # fraction from the bottom
top, mid, low = (250, 246, 238), (255, 233, 205), (247, 214, 186)
img = Image.new("RGB", (W, H))
px = img.load()
for y in range(H):
    v = 1.0 - y / (H - 1)  # 1 at the top
    if v >= horizon:
        c = lerp(mid, top, ((v - horizon) / (1 - horizon)) ** 0.7)
    else:
        c = lerp(low, mid, v / horizon)
    for x in range(W):
        px[x, y] = c

# sun glow (upper right, where Light_MorningSun comes from)
glow = Image.new("L", (W, H), 0)
gd = ImageDraw.Draw(glow)
cx, cy, r = int(W * 0.78), int(H * 0.22), int(H * 0.55)
for i in range(r, 0, -4):
    a = int(255 * (1 - i / r) ** 2.2)
    gd.ellipse((cx - i, cy - i, cx + i, cy + i), fill=a)
img = Image.composite(Image.new("RGB", (W, H), (255, 251, 244)), img, glow.point(lambda a: int(a * 0.85)))

def layer(color, base_v, min_h, max_h, min_w, max_w, blur, density):
    m = Image.new("L", (W, H), 0)
    d = ImageDraw.Draw(m)
    x = -rng.randint(0, max_w)
    while x < W:
        w = rng.randint(min_w, max_w)
        h = rng.uniform(min_h, max_h)
        top_y = int(H * (1 - (base_v + h)))
        d.rectangle((x, top_y, x + w, H), fill=255)
        if rng.random() < 0.25:  # a stepped top or a mast on some towers
            sw = max(2, w // 3)
            d.rectangle((x + w // 3, top_y - int(H * rng.uniform(0.01, 0.04)), x + w // 3 + sw, top_y), fill=255)
        x += w + (0 if rng.random() < density else rng.randint(2, max_w))
    m = m.filter(ImageFilter.GaussianBlur(blur))
    return Image.composite(Image.new("RGB", (W, H), color), img, m)

img = layer((240, 222, 208), horizon - 0.02, 0.015, 0.09, 8, 26, 2.4, 0.5)    # far, almost sky
img = layer((229, 207, 193), horizon - 0.12, 0.05, 0.16, 14, 44, 1.6, 0.35)   # middle distance
img = layer((218, 196, 184), 0.0, 0.26, 0.40, 36, 84, 1.2, 0.0)              # a few nearer towers, still hazy
img.save(out)
print("wrote", out, img.size)
