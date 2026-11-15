#!/bin/bash
# One portfolio shot: shot.sh NAME MODE floorY "u,y,v" "lu,ly,lv" FOV
#   MODE: plain | hud_corridor | hud_home | hud_choice | companion_status_subtitle | companion_hold ...  (+actors keeps characters)
# Writes shots/NAME_scene.png (+ _uiB/_uiW when MODE has UI), then shots/NAME.png composited, and appends the camera point to shots/points.tsv.
D="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
NAME="$1"; MODE="$2"; FY="$3"; C="$4"; L="$5"; FOV="$6"
/d/Tools/Python/python.exe - "$C" "$L" "$FY" "$D/shot_ui.cs" "$MODE" "$NAME" "$FOV" "$D/_work/shot_ui_run.cs" "$D/_work/shots/points.tsv" <<'EOF'
import math, sys
ca, sa = math.cos(math.radians(21.4)), math.sin(math.radians(21.4))
c, l, fy, src, mode, name, fov, dst, tsv = sys.argv[1:10]
def W(s):
    u, y, v = map(float, s.split(','))
    return f"{-2312 + ca*u - sa*v:.3f},{float(fy) + y:.3f},{595.6 + sa*u + ca*v:.3f}"
cw, lw = W(c), W(l)
s = open(src, encoding='utf-8').read()
s = s.replace('"MODE"', f'"{mode}"').replace('"OUT"', f'"{name}"').replace('"CAM"', f'"{cw}"').replace('"LOOK"', f'"{lw}"').replace('FOV;', f'{fov}f;')
open(dst, 'w', encoding='utf-8').write(s)
with open(tsv, 'a', encoding='utf-8') as f:
    f.write("\t".join([name, mode, fy, c, l, fov, cw, lw]) + "\n")
EOF
SP="${SUB_SPEAKER:-Noah}"; SB="${SUB_BODY:-Hello? Are you there?}"; /d/Tools/Python/python.exe -c "import sys;p=sys.argv[1];s=open(p,encoding='utf-8').read().replace('SUBTITLE_SPEAKER',sys.argv[2]).replace('SUBTITLE_BODY',sys.argv[3]).replace('TOGGLES',sys.argv[4]);open(p,'w',encoding='utf-8').write(s)" "$D/_work/shot_ui_run.cs" "$SP" "$SB" "${SHOT_TOGGLES:-}"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 300 -f json code execute -f "$D/_work/shot_ui_run.cs" 2>&1 | grep -E '"result": "|Line [0-9]+' | cut -c1-200
/d/Tools/Python/python.exe "$D/comp.py" "$D/_work/shots" "$NAME"
