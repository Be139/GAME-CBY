#!/usr/bin/env bash
# Target-look preview: tgt.sh TAG WIDTH "<views>" [mods.cs]
#   views: name|floorY|u,y,v|lu,ly,lv|fov|post(0/1) separated by ';' (floor coordinates, see the shot points doc)
#   mods.cs: C# statements using the helpers in tgt.cs (Bloom, Vig, Grade, Fog, Sun, TL, Card, Shaft, LScale, Show); omitted = current look
# Writes _work/target/out/NAME_TAG.jpg. Nothing in the scene is saved.
SP="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
mkdir -p "$SP/_work/target/out"
/d/Tools/Python/python.exe -I "$SP/tgt_prep.py" "$SP/tgt.cs" "$SP/_work/target/tgt_run.cs" "$1" "$2" "$3" "${4:-}"
cd /d/UGit/GAME-CBY && ./Tools/Dev/unity-mcp.sh -t 300 -f json code execute -f "$SP/_work/target/tgt_run.cs" 2>&1 | grep -E '"result": "|"error"|Line [0-9]+|error CS' | cut -c1-500
