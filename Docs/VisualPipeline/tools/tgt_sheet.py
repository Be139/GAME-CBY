# Contact sheet of preview renders: tgt_sheet.py OUT.jpg COLS TILEW name1 name2 ...  (files in _work/target/out, without .jpg)
import sys
from PIL import Image, ImageDraw
d = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/target/out"
out, cols, tw = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
names = sys.argv[4:]
th = tw * 9 // 16
rows = (len(names) + cols - 1) // cols
S = Image.new('RGB', (tw * cols, th * rows))
for i, n in enumerate(names):
    im = Image.open(f'{d}/{n}.jpg').convert('RGB').resize((tw, th), Image.LANCZOS)
    dr = ImageDraw.Draw(im)
    dr.rectangle((0, 0, 7 * len(n) + 6, 14), fill=(0, 0, 0))
    dr.text((3, 1), n, fill=(255, 255, 0))
    S.paste(im, ((i % cols) * tw, (i // cols) * th))
S.save(f'{d}/{out}', quality=88)
print(out)
