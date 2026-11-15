"""Copies the new billboard images into the project, makes square versions (image fitted on a blurred, darkened copy of itself) and two slow looping clips with ffmpeg."""
import os
import shutil
import subprocess
import sys
from PIL import Image, ImageFilter, ImageEnhance

src = "E:/GAME-CBY_VisualBackup/generated/billboards"
dst = sys.argv[1]
ffmpeg = "E:/Apps/CodexTools/Video/ffmpeg/bin/ffmpeg.exe"
os.makedirs(dst, exist_ok=True)
for name in sorted(os.listdir(src)):
    p = f"{src}/{name}/ref/image_0.png"
    if os.path.exists(p):
        shutil.copyfile(p, f"{dst}/{name}.png")
# squares for the square billboards
for name in ("bb_product", "bb_sync", "bb_vertical"):
    im = Image.open(f"{dst}/{name}.png").convert("RGB")
    S = 1254
    back = im.resize((S, int(im.height * S / im.width))).crop((0, 0, S, S)).filter(ImageFilter.GaussianBlur(40))
    back = ImageEnhance.Brightness(back).enhance(0.45)
    fit = im.resize((int(im.width * S / im.height), S))
    back.paste(fit, ((S - fit.width) // 2, 0))
    back.save(f"{dst}/{name}_square.png")
# slow breathing push-in, 8 s seamless loop (period 240 frames at 30 fps)
for name, w, h in (("bb_quiet", 1536, 1024), ("bb_listen", 1024, 1536)):
    out = f"{dst}/{name}_loop.mp4"
    vf = (f"scale={w*2}:{h*2},zoompan=z='1.04+0.03*sin(2*PI*on/240)':x='iw/2-(iw/zoom/2)':y='ih/2-(ih/zoom/2)':d=1:s={w}x{h}:fps=30,"
          f"eq=brightness='0.025*sin(2*PI*n/120)':eval=frame,format=yuv420p")
    cmd = [ffmpeg, "-y", "-loglevel", "error", "-loop", "1", "-i", f"{dst}/{name}.png", "-vf", vf, "-frames:v", "240", "-c:v", "libx264", "-preset", "medium", "-crf", "20", "-movflags", "+faststart", out]
    r = subprocess.run(cmd, capture_output=True, text=True)
    print(name, "clip", "ok" if r.returncode == 0 and os.path.exists(out) else r.stderr[-300:])
print(sorted(os.listdir(dst)))
