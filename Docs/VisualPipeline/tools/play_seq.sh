#!/usr/bin/env bash
# play_seq.sh "step; step; ..." [MAX_WAIT_SECONDS]   Runs a step list in Play mode (see play_seq.cs), waits for it to finish and prints the log.
T="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
/d/Tools/Python/python.exe -c "import sys;s=open(sys.argv[1],encoding='utf-8').read().replace('SCRIPT_TOKEN',sys.argv[2]);open(sys.argv[3],'w',encoding='utf-8').write(s)" "$T/play_seq.cs" "$1" "$T/_work/play/_seq.cs"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 60 -f json code execute -f Docs/VisualPipeline/tools/_work/play/_seq.cs 2>&1 | grep -o '"result": "[^"]*"\|error[^"]\{0,200\}' | head -2
for i in $(seq 1 ${2:-120}); do sleep 2; if grep -q "^DONE\|^STOPPED" "$T/_work/play/seq.log" 2>/dev/null; then break; fi; done
cut -c1-220 "$T/_work/play/seq.log"
