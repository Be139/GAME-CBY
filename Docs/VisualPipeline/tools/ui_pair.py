# Before/after sheets from ui_review renders: ui_pair.py PREFIX ROWS name... -> _work/ui_review/PREFIX_N.jpg  (left = NAME_o.jpg from the backup prefabs, right = NAME.jpg current)
import sys
from PIL import Image, ImageDraw
D = "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools/_work/ui_review/"
prefix, rows, names = sys.argv[1], int(sys.argv[2]), sys.argv[3:]
W, H = 960, 540
for k in range(0, len(names), rows):
    part = names[k:k + rows]
    S = Image.new("RGB", (W * 2 + 6, (H + 4) * len(part)), (255, 255, 255))
    d = ImageDraw.Draw(S)
    for i, n in enumerate(part):
        for j, suf in enumerate(("_o", "")):
            try:
                im = Image.open(D + n + suf + ".jpg").convert("RGB").resize((W, H), Image.LANCZOS)
            except Exception:
                continue
            S.paste(im, (j * (W + 6), i * (H + 4)))
            d.text((j * (W + 6) + 6, i * (H + 4) + 4), n + (" BEFORE" if j == 0 else " NOW"), fill=(255, 255, 0))
    S.save(D + f"{prefix}_{k // rows + 1}.jpg", quality=88)
print("pairs", (len(names) + rows - 1) // rows)
