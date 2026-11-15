# Street blockout textures for the target preview: one night facade per low-rise (shopfront, sign, upper windows, small fittings).
# tgt_facades.py OUT_DIR  -> facade_<row><i>.png and facades.tsv (name, width m, height m, accent)
import os, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops

out = sys.argv[1]
os.makedirs(out, exist_ok=True)
PX = 56  # pixels per metre
FONTS = ["C:/Windows/Fonts/bahnschrift.ttf", "C:/Windows/Fonts/arialbd.ttf", "C:/Windows/Fonts/impact.ttf", "C:/Windows/Fonts/georgiab.ttf"]
ROWS = {
    'E': [("NOODLE BAR", 12, "ffb05a", 2), ("24H MART", 16, "9df0d0", 0), ("HEARTH CARE", 10, "ffd9a8", 0), ("LAUNDRETTE", 14, "8fc8ff", 1),
          ("PHARMACY +", 18, "7dffa0", 1), ("UNIT REPAIR", 11, "5fe0ff", 0), ("FLORIST", 15, "ff9ac0", 3)],
    'S': [("BOOKS", 14, "ffc880", 3), ("CAFE LUNA", 10, "ffb070", 3), ("TAILOR", 16, "e8d8ff", 1), ("HEARTH HOME", 12, "ffd9a8", 0),
          ("BAKERY", 18, "ffbe78", 2), ("CLINIC", 11, "a8e0ff", 1)],
}


def rgb(h, k=1.0):
    return tuple(min(255, int(int(h[i:i + 2], 16) * k)) for i in (0, 2, 4))


def facade(name, wm, hm, accent, font_i, seed):
    rnd = random.Random(seed)
    W, H = wm * PX, hm * PX
    wall = rnd.choice([(26, 31, 46), (30, 30, 42), (22, 28, 40), (34, 32, 44)])
    im = Image.new('RGB', (W, H), wall)
    glow = Image.new('RGB', (W, H), (0, 0, 0))
    d, g = ImageDraw.Draw(im), ImageDraw.Draw(glow)
    gy = H - int(4.2 * PX)  # top of the ground floor
    # upper floors: ledges, windows, fittings
    floors = int((hm - 4.2) // 3.1)
    cols = rnd.choice([4, 5, 6])
    cw = W / cols
    for f in range(floors):
        y0 = gy - int((f + 1) * 3.1 * PX)
        d.rectangle((0, y0 + int(3.0 * PX), W, y0 + int(3.1 * PX)), fill=tuple(c + 10 for c in wall))
        for c in range(cols):
            x0 = int(c * cw + cw * 0.18); x1 = int((c + 1) * cw - cw * 0.18)
            wy0, wy1 = y0 + int(0.75 * PX), y0 + int(2.45 * PX)
            d.rectangle((x0 - 4, wy0 - 4, x1 + 4, wy1 + 4), fill=tuple(max(0, c2 - 10) for c2 in wall))
            r = rnd.random()
            if r < 0.30:
                col = rnd.choice([(255, 206, 140), (255, 190, 120), (255, 224, 176), (150, 190, 255)])
                for yy in range(wy0, wy1):
                    k = 0.72 + 0.28 * (yy - wy0) / (wy1 - wy0)
                    d.line((x0, yy, x1, yy), fill=tuple(int(v * k) for v in col))
                g.rectangle((x0, wy0, x1, wy1), fill=tuple(int(v * 0.55) for v in col))
                kind = rnd.random()
                if kind < 0.4:  # half-drawn curtain
                    d.rectangle((x0, wy0, x0 + (x1 - x0) // 3, wy1), fill=tuple(int(v * 0.6) for v in col))
                elif kind < 0.7:  # blinds
                    for yy in range(wy0, wy1, 9): d.line((x0, yy, x1, yy), fill=tuple(int(v * 0.55) for v in col), width=3)
                else:  # plant on the sill
                    d.ellipse((x0 + 8, wy1 - 34, x0 + 44, wy1 - 4), fill=(30, 46, 40))
            else:
                d.rectangle((x0, wy0, x1, wy1), fill=(12, 17, 30))
                d.rectangle((x0, wy0, x1, wy0 + (wy1 - wy0) // 3), fill=(24, 33, 56))  # sky in the glass
            d.line(((x0 + x1) // 2, wy0, (x0 + x1) // 2, wy1), fill=tuple(max(0, c2 - 6) for c2 in wall), width=3)
            if rnd.random() < 0.35:  # air conditioner under the window
                d.rectangle((x0 + 6, wy1 + 10, x0 + 6 + int(0.8 * PX), wy1 + 10 + int(0.5 * PX)), fill=(58, 62, 74)); d.ellipse((x0 + 14, wy1 + 14, x0 + 36, wy1 + 36), fill=(36, 40, 52))
    for x in (int(W * 0.03), int(W * 0.97)):  # drain pipes
        d.line((x, 0, x, gy), fill=tuple(c + 14 for c in wall), width=5)
    d.rectangle((0, 0, W, int(0.35 * PX)), fill=tuple(c + 16 for c in wall))  # parapet
    # ground floor: sign band, awning, glass, door
    a = rgb(accent)
    d.rectangle((0, gy, W, H), fill=(18, 20, 30))
    band0, band1 = gy + int(0.15 * PX), gy + int(1.05 * PX)
    d.rectangle((int(0.3 * PX), band0, W - int(0.3 * PX), band1), fill=(14, 16, 24))
    font = ImageFont.truetype(FONTS[font_i], int(0.62 * PX))
    tw = d.textlength(name, font=font)
    tx, ty = (W - tw) // 2, band0 + int(0.12 * PX)
    d.text((tx, ty), name, font=font, fill=a); g.text((tx, ty), name, font=font, fill=a)
    aw0, aw1 = band1 + int(0.08 * PX), band1 + int(0.5 * PX)
    stripe = int(0.5 * PX)
    for x in range(0, W, stripe):
        d.rectangle((x, aw0, x + stripe, aw1), fill=rgb(accent, 0.38) if (x // stripe) % 2 else (40, 42, 54))
    gl0, gl1 = aw1 + int(0.1 * PX), H - int(0.45 * PX)
    door = int(W * rnd.choice([0.18, 0.5, 0.8])); dw = int(1.1 * PX)
    warm = rnd.choice([(255, 214, 150), (255, 200, 130), (236, 240, 255) if font_i == 0 else (255, 220, 170)])
    lvl = rnd.choice([1.0, 0.85, 0.7, 0.28])  # some shops are dimmed or closed for the night
    warm = tuple(int(v * lvl) for v in warm)
    for x0, x1 in ((int(0.4 * PX), door - dw // 2 - 12), (door + dw // 2 + 12, W - int(0.4 * PX))):
        if x1 - x0 < PX: continue
        for yy in range(gl0, gl1):
            k = 0.95 - 0.45 * (yy - gl0) / (gl1 - gl0)
            d.line((x0, yy, x1, yy), fill=tuple(int(v * k) for v in warm))
        g.rectangle((x0, gl0, x1, gl1), fill=tuple(int(v * 0.6) for v in warm))
        for sy in range(gl0 + int(0.5 * PX), gl1 - 10, int(0.55 * PX)):  # shelves and goods
            d.line((x0 + 10, sy, x1 - 10, sy), fill=tuple(int(v * 0.45) for v in warm), width=4)
            for bx in range(x0 + 14, x1 - 24, rnd.randint(18, 34)):
                bh = rnd.randint(10, 24); d.rectangle((bx, sy - bh, bx + rnd.randint(8, 16), sy), fill=rnd.choice([rgb(accent, 0.7), (90, 70, 60), (60, 80, 100), (200, 170, 120)]))
        for mx in range(x0, x1, int(1.6 * PX)): d.line((mx, gl0, mx, gl1), fill=(22, 24, 34), width=5)
    d.rectangle((door - dw // 2, gl0, door + dw // 2, H - int(0.1 * PX)), fill=tuple(int(v * 0.5) for v in warm)); d.rectangle((door - dw // 2, gl0, door + dw // 2, H - int(0.1 * PX)), outline=(20, 22, 30), width=6)
    # posters and a blade sign
    for _ in range(rnd.randint(1, 3)):
        px = rnd.randint(int(0.5 * PX), W - int(1.2 * PX)); py = gl1 - int(1.3 * PX)
        d.rectangle((px, py, px + int(0.55 * PX), py + int(0.8 * PX)), fill=rnd.choice([(210, 200, 180), rgb(accent, 0.8), (160, 180, 210)]))
    bx = rnd.choice([int(0.2 * PX), W - int(0.9 * PX)]); by = gy - int(2.6 * PX)
    d.rectangle((bx, by, bx + int(0.7 * PX), by + int(2.4 * PX)), fill=(12, 14, 22)); d.rectangle((bx + 5, by + 5, bx + int(0.7 * PX) - 5, by + int(2.4 * PX) - 5), outline=a, width=4)
    g.rectangle((bx + 5, by + 5, bx + int(0.7 * PX) - 5, by + int(2.4 * PX) - 5), outline=a, width=6)
    sf = ImageFont.truetype(FONTS[0], int(0.36 * PX))
    for i, ch in enumerate(name.replace(' ', '')[:6]):
        d.text((bx + int(0.2 * PX), by + 12 + i * int(0.36 * PX)), ch, font=sf, fill=a)
    im = ImageChops.add(im, glow.filter(ImageFilter.GaussianBlur(14)))
    return im


rows = []
for row, items in ROWS.items():
    for i, (name, hm, accent, fi) in enumerate(items):
        facade(name, 12, hm, accent, fi, hash((row, i)) & 0xffff).save(f"{out}/facade_{row}{i}.png")
        rows.append(f"{row}{i}\t12\t{hm}\t{accent}\t{name}")
open(f"{out}/facades.tsv", 'w', encoding='utf-8').write("\n".join(rows))
print("facades", len(rows))
