#!/usr/bin/env bash
# atmos_1201.sh: writes the 2026-12-01 atmosphere layer (values from atmos_1201_values.cs, setup in atmos_1201.cs) and saves the scene.
T="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
mkdir -p "$T/_work"
cat "$T/atmos_1201_values.cs" "$T/atmos_1201.cs" > "$T/_work/atmos_1201_run.cs"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 300 -f json code execute -f "$T/_work/atmos_1201_run.cs" > "$T/_work/atmos_1201_run.json" 2>&1
PYTHONIOENCODING=utf-8 /d/Tools/Python/python.exe "$T/show.py" "$T/_work/atmos_1201_run.json" 2>&1 | cut -c1-300 | head -60
