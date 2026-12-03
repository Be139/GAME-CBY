# Draws the HEARTH app icon: a light "H" in Rajdhani Medium (the game's UI font) over the dark
# navy of the title screen, with the amber selection line of the menus underneath.
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter
font_path, out_path = sys.argv[1], sys.argv[2]
S = 1024
img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
# rounded square with a soft vertical gradient (deep navy -> slightly lighter blue-violet)
bg = Image.new("RGBA", (S, S))
top, bottom = (16, 22, 40), (34, 36, 66)
px = bg.load()
for y in range(S):
    t = y / (S - 1)
    c = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,)
    for x in range(S):
        px[x, y] = c
mask = Image.new("L", (S, S), 0)
ImageDraw.Draw(mask).rounded_rectangle((24, 24, S - 25, S - 25), radius=180, fill=255)
img.paste(bg, (0, 0), mask)
# faint warm glow low in the frame (the city's small light sources)
glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
ImageDraw.Draw(glow).ellipse((212, 610, 812, 980), fill=(224, 151, 63, 60))
glow = glow.filter(ImageFilter.GaussianBlur(110))
img = Image.alpha_composite(img, Image.composite(glow, Image.new("RGBA", (S, S), (0, 0, 0, 0)), mask))
d = ImageDraw.Draw(img)
font = ImageFont.truetype(font_path, 640)
glyph = "H"
l, t, r, b = d.textbbox((0, 0), glyph, font=font)
w, h = r - l, b - t
x = (S - w) / 2 - l
y = (S - h) / 2 - t - 50
d.text((x, y), glyph, font=font, fill=(215, 230, 246, 255))
# amber line under the glyph, like the menu selection line
line_w = int(w * 0.86)
ly = int(y + t + h + 70)
d.rectangle(((S - line_w) // 2, ly, (S + line_w) // 2, ly + 22), fill=(224, 151, 63, 255))
img.save(out_path)
for size in (256, 64, 32):
    img.resize((size, size), Image.LANCZOS).save(out_path.replace(".png", "_%d.png" % size))
print("ok", w, h)
