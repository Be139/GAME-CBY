#!/usr/bin/env bash
# bake_1201.sh <texels per unit> <indirect/environment samples>: CPU bake of all finished spaces (GPU OpenCL on this machine fails since the
# CUDA 13 driver: "max allocation 1.50 GB too small for the BVH stack buffer"). Waits for the bake, restores the scene state, prints the result.
cd /d/UGit/GAME-CBY
U=./Tools/Dev/unity-mcp.sh
SP="D:/UGit/GAME-CBY/Docs/VisualPipeline/tools"
LOG="$SP/_work/bake_1201.log"; : > "$LOG"
sed -e "s/LM_RES/${1:-20}f/; s/LM_SAMPLES/${2:-256}/g" "$SP/bake_1201_start.cs" > "$SP/_work/bake_1201_start_run.cs"
$U -t 180 -f json code execute -f "$SP/_work/bake_1201_start_run.cs" 2>&1 | grep -E '"result": "|"error"|rror' | cut -c1-220 | tee -a "$LOG"
START=$(date +%s)
echo 'return (UnityEditor.Lightmapping.isRunning ? "RUN " : "IDLE ") + UnityEditor.Lightmapping.buildProgress.ToString("0.00");' > "$SP/_work/bake_poll.cs"
LAST=""
while true; do
  sleep 60
  R=$($U -t 40 -f json code execute -f "$SP/_work/bake_poll.cs" 2>&1 | grep -E '"result": "' | cut -d'"' -f4)
  E=$(( $(date +%s) - START ))
  case "$R" in
    IDLE*) echo "bake ended after ${E}s" | tee -a "$LOG"; break;;
    RUN*) P="${R:0:7}"; [ "$P" != "$LAST" ] && echo "t=${E}s $R" >> "$LOG"; LAST="$P";;
    *) echo "t=${E}s no answer" >> "$LOG";;
  esac
  [ "$E" -gt 21600 ] && { echo "TIMEOUT" | tee -a "$LOG"; break; }
done
sleep 5
$U -t 280 -f json code execute -f "$SP/vp_bake_finish.cs" 2>&1 | grep -E '"result": "|rror' | cut -c1-300 | tee -a "$LOG"
sleep 20
for i in 1 2 3 4 5 6; do R=$($U -t 40 -f json code execute -f "$SP/state_check.cs" 2>&1 | grep -E '"result": "' | cut -c1-300); [ -n "$R" ] && { echo "$R" | tee -a "$LOG"; break; }; sleep 15; done
echo "bake_state bytes: $(wc -c < "$SP/_work/bake_state.txt")" | tee -a "$LOG"
