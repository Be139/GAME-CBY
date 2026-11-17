#!/usr/bin/env bash
# UI review sheet: ui_review.sh SHEET.jpg COLS "name|kind|arg;..."   (kinds: slide, comp, insp, term; see ui_review.cs)
SP="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
/d/Tools/Python/python.exe "$SP/ui_review.py" "$1" "$2" "$3" prep
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 300 -f json code execute -f Docs/VisualPipeline/tools/_work/ui_review_run.cs 2>&1 | grep -o '"result": "[^"]*"\|error[^"]\{0,200\}' | head -2
/d/Tools/Python/python.exe "$SP/ui_review.py" "$1" "$2" "$3"
