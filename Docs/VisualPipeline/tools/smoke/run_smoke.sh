#!/usr/bin/env bash
# run_smoke.sh ROUTE OUT_DIR [player args...]
# Plays a smoke route in the development build (HearthSmokeRunner) and waits for the player to quit (1 h cap).
# OUT_DIR receives smoke.log (every step with the flow state, plus each warning/error the game logged),
# player.log and the screenshots named by the route's "shot" steps.
# Build first: Tools > Hearth > Build > Build Windows Development (Smoke Test).
# Examples:
#   bash Docs/VisualPipeline/tools/smoke/run_smoke.sh Docs/VisualPipeline/tools/smoke/full_route.txt Builds/Smoke/full -screen-fullscreen 0 -screen-width 1600 -screen-height 900
#   bash Docs/VisualPipeline/tools/smoke/run_smoke.sh Docs/VisualPipeline/tools/smoke/aspect_route.txt Builds/Smoke/4x3 -screen-fullscreen 0 -screen-width 1280 -screen-height 960
cd /d/UGit/GAME-CBY
EXE=Builds/HEARTH_Windows_Dev/HEARTH.exe
ROUTE="$1"; OUT="$2"; shift 2
[ -f "$EXE" ] || { echo "missing $EXE (make the development build first)"; exit 1; }
[ -f "$ROUTE" ] || { echo "missing route $ROUTE"; exit 1; }
mkdir -p "$OUT"
rm -f "$OUT"/*.png "$OUT/smoke.log" "$OUT/player.log"
W_ROUTE=$(cygpath -w "$(realpath "$ROUTE")")
W_OUT=$(cygpath -w "$(realpath "$OUT")")
start=$(date +%s)
timeout 3600 "$EXE" -hearth-smoke "$W_ROUTE" -hearth-smoke-out "$W_OUT" -logFile "$W_OUT\player.log" "$@"
code=$?
echo "exit=$code seconds=$(( $(date +%s) - start ))"
[ -f "$OUT/smoke.log" ] || { echo "no smoke.log: the runner did not start (see $OUT/player.log)"; exit 1; }
tail -3 "$OUT/smoke.log"
echo "game warnings/errors: $(grep -c '^  !' "$OUT/smoke.log")  timeouts: $(grep -c 'TIMEOUT' "$OUT/smoke.log")  missing targets: $(grep -c 'NOT FOUND\|NO METHOD\|UNKNOWN STEP\|EXCEPTION' "$OUT/smoke.log")  screenshots: $(ls "$OUT"/*.png 2>/dev/null | wc -l)"
