#!/usr/bin/env bash
# Copy flows, frame logs, both sides' logs and the validator tokens of every arm into the run note.
set -u
R=/home/ahzf/everest/run/26101-d20iso2
OUT=$(cd "$(dirname "$0")/.." && pwd)
python3 "$OUT/scripts/sum-26101.py" > "$OUT/results.txt"
for d in "$R"/*/; do
  a=$(basename "$d")
  for l in "$d"our-evcc-*.log; do
    s=$(basename "$l" .log); s=${s##*-}
    f=$(ls "$d"rec-$s/*.flow.md 2>/dev/null | head -1);    [ -n "$f" ] && cp "$f" "$OUT/sessions/$a.s$s.flow.md"
    t=$(ls "$d"rec-$s/*.frames.log 2>/dev/null | head -1); [ -n "$t" ] && cp "$t" "$OUT/sessions/$a.s$s.frames.log"
  done
  sed 's/\x1b\[[0-9;]*m//g' "$d/their-side.log" | grep -vE "DEBUG|\[DEBG\]" > "$OUT/sessions/$a.their-side.log"
  [ -f "$d/tokens.jsonl" ] && cp "$d/tokens.jsonl" "$OUT/sessions/$a.tokens.jsonl"
done
du -sh "$OUT"
