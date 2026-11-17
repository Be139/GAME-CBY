# play_sheet.py OUT.jpg COLS name... : contact sheet of _work/play/NAME.png screenshots, each scaled to 960 wide with its name.
import sys
from PIL import Image, ImageDraw
D = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/play/"
out, cols, names = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
ims = []
for n in names:
    try: im = Image.open(D + n + ".png").convert("RGB")
    except Exception: im = Image.new("RGB", (960, 540), (40, 0, 0))
    w = 960; im = im.resize((w, int(im.height * w / im.width)), Image.LANCZOS); ImageDraw.Draw(im).text((8, 6), n, fill=(255, 255, 0)); ims.append(im)
h = max(i.height for i in ims); rows = (len(ims) + cols - 1) // cols
S = Image.new("RGB", (cols * 964, rows * (h + 4)), (255, 255, 255))
for k, im in enumerate(ims): S.paste(im, ((k % cols) * 964, (k // cols) * (h + 4)))
S.save(D + out, quality=88); print("sheet", out, S.size)
