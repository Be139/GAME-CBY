# Fills tgt.cs for one run: tgt_prep.py SRC DST TAG WIDTH VIEWS [MODS]
# VIEWS: name|floorY|u,y,v|lu,ly,lv|fov|post separated by ';' in floor coordinates.
import sys, math
src, dst, tag, w, views = sys.argv[1:6]
mods = sys.argv[6] if len(sys.argv) > 6 else ''
ca, sa = math.cos(math.radians(21.4)), math.sin(math.radians(21.4))


def world(fy, s):
    u, y, v = map(float, s.split(','))
    return f"{-2312 + ca*u - sa*v:.3f},{float(fy) + y:.3f},{595.6 + sa*u + ca*v:.3f}"


out = []
for e in views.split(';'):
    if not e.strip():
        continue
    n, fy, c, l, fov, post = e.strip().split('|')
    out.append('|'.join([n, world(fy, c), world(fy, l), fov, post]))
s = open(src, encoding='utf-8').read()
s = s.replace('__VIEWS__', ';'.join(out)).replace('__TAG__', tag).replace('__W__', w).replace('__H__', str(int(w) * 9 // 16))
if mods:
    s = s.replace('//MODS', open(mods, encoding='utf-8').read())
open(dst, 'w', encoding='utf-8').write(s)
