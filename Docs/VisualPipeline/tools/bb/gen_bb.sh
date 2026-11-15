#!/usr/bin/env bash
# Usage: gen_bb.sh <id> <aspect> <prompt file> <reference images csv>. One billboard image from Meshy gpt-image-2, saved under the backup folder.
ID="$1"; AR="$2"; PF="$3"; REFS="$4"
WS="E:/GAME-CBY_VisualBackup/generated"; D="$WS/billboards/$ID"
M="npm.cmd exec --yes --package=meshy-cli@0.4.0 -- meshy"; PY=/d/Tools/Python/python.exe
mkdir -p "$D"; [ -s "$D/ref/image_0.png" ] && { echo "$ID exists"; exit 0; }
cd "D:/UGit/GAME-CBY/Docs/VisualPipeline/tools" || exit 1
P="$(cat "$PF")"
$M image-to-image create --ai-model gpt-image-2 --prompt "$P" --reference-image-urls "$REFS" --aspect-ratio "$AR" --async --output-schema v1 --format json --no-update-check > "$D/i.out" 2> "$D/i.err"
TID=$($PY -I -c "
import json,sys
s=open(sys.argv[1],encoding='utf-8',errors='replace').read()
j=json.loads(s[s.find('{'):]); print(j['result']['submission']['task_id'] if j.get('ok') else 'ERR')
" "$D/i.out" 2>/dev/null)
case "$TID" in ERR*|"") echo "$ID FAILED"; tail -3 "$D/i.err" | cut -c1-200; exit 1;; esac
$M image-to-image wait "$TID" --timeout 400 --output-schema v1 --format json --no-update-check > "$D/iw.out" 2> "$D/iw.err"
$M download --resource image-to-image --task-id "$TID" --kind image --output-dir "$D/ref" --workspace "$WS" --output-schema v1 --format json --no-update-check > "$D/id.out" 2>&1
[ -s "$D/ref/image_0.png" ] && echo "$ID done" || echo "$ID NO IMAGE"
