# Light UI kit, 2026-11-15: thin-line frames, a soft fill, a keycap, small icons and motion helpers. White on transparent, so Image.color tints them.
# ui_kit_1115.py OUT_DIR
import os, sys
from PIL import Image, ImageDraw, ImageFilter

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
S = 4  # supersample


def save(im, name, size):
    im.resize(size, Image.LANCZOS).save(os.path.join(out, name))


def chamfer(w, h, cut):
    # cut corners top-right and bottom-left
    return [(0, 0), (w - cut, 0), (w, cut), (w, h), (cut, h), (0, h - cut)]


# soft fill: chamfered, a little denser at the top (96x96, 9-slice border 28)
W = 96 * S
fill = Image.new('RGBA', (W, W), (255, 255, 255, 0))
mask = Image.new('L', (W, W), 0)
ImageDraw.Draw(mask).polygon(chamfer(W - 1, W - 1, 16 * S), fill=255)
grad = Image.new('L', (W, W), 0)
gd = ImageDraw.Draw(grad)
for y in range(W):
    gd.line((0, y, W, y), fill=int(255 - 70 * y / W))
fill.putalpha(Image.composite(grad, Image.new('L', (W, W), 0), mask))
save(fill, 'UI_Light_Fill.png', (96, 96))
# the same shape, nearly opaque: for dialogue boxes that sit over busy pictures
solid = Image.new('RGBA', (W, W), (255, 255, 255, 0))
g2 = Image.new('L', (W, W), 0)
d2 = ImageDraw.Draw(g2)
for y in range(W):
    d2.line((0, y, W, y), fill=int(255 - 18 * y / W))
solid.putalpha(Image.composite(g2, Image.new('L', (W, W), 0), mask))
save(solid, 'UI_Light_FillSolid.png', (96, 96))

# thin line frame (96x96, border 28)
line = Image.new('RGBA', (W, W), (255, 255, 255, 0))
d = ImageDraw.Draw(line)
pts = chamfer(W - 1 - 2 * S, W - 1 - 2 * S, 16 * S)
pts = [(x + S, y + S) for x, y in pts]
d.line(pts + [pts[0]], fill=(255, 255, 255, 150), width=int(1.4 * S), joint='curve')
# (the two short accent strokes were removed on 2026-11-16: on large boxes they read as a stray line at the corner)

save(line, 'UI_Light_Line.png', (96, 96))

# keycap: rounded outline with a faint fill (48x48, border 14)
K = 48 * S
key = Image.new('RGBA', (K, K), (255, 255, 255, 0))
d = ImageDraw.Draw(key)
d.rounded_rectangle((2 * S, 2 * S, K - 2 * S, K - 2 * S), radius=8 * S, fill=(255, 255, 255, 34), outline=(255, 255, 255, 235), width=int(1.8 * S))
save(key, 'UI_Keycap.png', (48, 48))

# icons 32x32
I = 32 * S
ic = Image.new('RGBA', (I, I), (255, 255, 255, 0)); d = ImageDraw.Draw(ic)
c = I // 2
d.polygon([(c, 5 * S), (I - 5 * S, c), (c, I - 5 * S), (5 * S, c)], outline=(255, 255, 255, 255), width=int(2.2 * S))
d.polygon([(c, 11 * S), (I - 11 * S, c), (c, I - 11 * S), (11 * S, c)], fill=(255, 255, 255, 255))
save(ic, 'Icon_Task.png', (32, 32))

ic = Image.new('RGBA', (I, I), (255, 255, 255, 0)); d = ImageDraw.Draw(ic)
d.ellipse((7 * S, 7 * S, I - 7 * S, I - 7 * S), outline=(255, 255, 255, 255), width=int(2.2 * S))
d.ellipse((c - 2.5 * S, c - 2.5 * S, c + 2.5 * S, c + 2.5 * S), fill=(255, 255, 255, 255))
for a, b in (((c, 1 * S), (c, 9 * S)), ((c, I - 9 * S), (c, I - 1 * S)), ((1 * S, c), (9 * S, c)), ((I - 9 * S, c), (I - 1 * S, c))):
    d.line((a, b), fill=(255, 255, 255, 255), width=int(2.2 * S))
save(ic, 'Icon_Locate.png', (32, 32))

ic = Image.new('RGBA', (I, I), (255, 255, 255, 0)); d = ImageDraw.Draw(ic)
d.ellipse((9 * S, 9 * S, I - 9 * S, I - 9 * S), fill=(255, 255, 255, 255))
glow = ic.filter(ImageFilter.GaussianBlur(4 * S))
ic = Image.alpha_composite(glow, ic)
save(ic, 'Icon_Dot.png', (32, 32))

# tick ruler, tiles horizontally (128x8): a tick every 8 px, a longer one every 40
T = Image.new('RGBA', (128 * S, 8 * S), (255, 255, 255, 0)); d = ImageDraw.Draw(T)
for i in range(16):
    x = i * 8 * S + S
    d.line((x, 0, x, (8 if i % 5 == 0 else 4) * S), fill=(255, 255, 255, 255), width=S)
save(T, 'UI_Ticks.png', (128, 8))

# sweep highlight: a soft slanted band (128x64)
B = Image.new('L', (128 * S, 64 * S), 0); d = ImageDraw.Draw(B)
d.polygon([(52 * S, 0), (92 * S, 0), (76 * S, 64 * S), (36 * S, 64 * S)], fill=255)
B = B.filter(ImageFilter.GaussianBlur(9 * S))
sw = Image.new('RGBA', B.size, (255, 255, 255, 0)); sw.putalpha(B)
save(sw, 'UI_Sweep.png', (128, 64))

# scan line: soft horizontal line (64x16)
L = Image.new('L', (64 * S, 16 * S), 0); d = ImageDraw.Draw(L)
d.rectangle((0, 7 * S, 64 * S, 9 * S), fill=255)
L = L.filter(ImageFilter.GaussianBlur(2.2 * S))
sl = Image.new('RGBA', L.size, (255, 255, 255, 0)); sl.putalpha(L)
save(sl, 'UI_ScanLine.png', (64, 16))
# scrim: soft-edged blob (128x64), tinted dark behind HUD text that may sit on a bright part of the picture
M = Image.new('L', (128 * S, 64 * S), 0); d = ImageDraw.Draw(M)
d.rounded_rectangle((22 * S, 16 * S, 106 * S, 48 * S), radius=14 * S, fill=255)
M = M.filter(ImageFilter.GaussianBlur(9 * S))
sc = Image.new('RGBA', M.size, (255, 255, 255, 0)); sc.putalpha(M)
save(sc, 'UI_Scrim.png', (128, 64))
print('kit written to', out)
