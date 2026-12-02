#!/usr/bin/env bash
# play_flow.sh "step; step; ..." [MAX_WAIT_SECONDS]   Runs play_flow.cs in Play mode, waits for DONE/STOPPED and prints _work/play/flow.log.
# Steps: wait S | shot NAME | adv | skipintro | auto on|off | call TYPE METHOD [ARG] | obj GAMEOBJECT METHOD [ARG] | until TYPE MEMBER VALUE TIMEOUT
T="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
mkdir -p "$T/_work/play"
/d/Tools/Python/python.exe -I -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('SCRIPT_TOKEN',sys.argv[2]);open(sys.argv[3],'w',encoding='utf-8').write(s)" "$T/play_flow.cs" "$1" "$T/_work/play/_flow.cs"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 60 -f json code execute -f Docs/VisualPipeline/tools/_work/play/_flow.cs 2>&1 | grep -o '"result": "[^"]*"\|error[^"]\{0,300\}' | head -3
for i in $(seq 1 ${2:-300}); do sleep 2; if grep -q "^DONE\|^STOPPED" "$T/_work/play/flow.log" 2>/dev/null; then break; fi; done
cut -c1-260 "$T/_work/play/flow.log"
