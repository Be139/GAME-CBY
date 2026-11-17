#!/usr/bin/env bash
# Play-mode check helper: play.sh CMD [SHOT]   (see play_drive.cs).  Screenshot lands in _work/play/SHOT.png about a frame later.
T="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
sed -e "s|CMD_TOKEN|$1|" -e "s|SHOT_TOKEN|${2:-last}|" "$T/play_drive.cs" > "$T/_work/play/_run.cs"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 60 -f json code execute -f Docs/VisualPipeline/tools/_work/play/_run.cs 2>&1 | grep -o '"result": "[^"]*"\|"error": "[^"]*"\|HTTP error[^"]*' | cut -c1-1500
