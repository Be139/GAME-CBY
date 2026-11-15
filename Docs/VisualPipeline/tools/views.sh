#!/bin/bash
# usage: views.sh "name|x,y,z|lx,ly,lz|fov|post;..."  (add @hires for 2560x1440 PNG, keepactors to keep characters)
OLD="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
LIST="$1"
/d/Tools/Python/python.exe -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('LIST',sys.argv[2]);open(sys.argv[3],'w',encoding='utf-8').write(s)" "$OLD/views.cs" "$LIST" "$OLD/_work/views_run.cs"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 300 -f json code execute -f "$OLD/_work/views_run.cs" 2>&1 | grep -E '"result": "|rror' | cut -c1-300
