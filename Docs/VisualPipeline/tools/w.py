"""Floor coords to world: w.py name u,y,v lu,ly,lv fov post [floorY]  -> one views.sh entry"""
import math, sys
ca, sa = math.cos(math.radians(21.4)), math.sin(math.radians(21.4))
def W(u, y, v, fy):
    return (-2312 + ca * u - sa * v, fy + y, 595.6 + sa * u + ca * v)
out = []
args = sys.argv[1:]
for i in range(0, len(args), 6):
    name, a, b, fov, post, fy = args[i:i + 6]
    p = W(*map(float, a.split(',')), float(fy)); q = W(*map(float, b.split(',')), float(fy))
    out.append(f"{name}|{p[0]:.2f},{p[1]:.2f},{p[2]:.2f}|{q[0]:.2f},{q[1]:.2f},{q[2]:.2f}|{fov}|{post}")
print(";".join(out))
