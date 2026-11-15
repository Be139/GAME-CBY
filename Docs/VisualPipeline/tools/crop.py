"""crop.py src dst x0 y0 x1 y1 [scale]"""
import sys
from PIL import Image
a = sys.argv
im = Image.open(a[1]).crop(tuple(int(v) for v in a[3:7]))
if len(a) > 7:
    s = float(a[7]); im = im.resize((int(im.width * s), int(im.height * s)), Image.LANCZOS)
im.convert("RGB").save(a[2], quality=90)
