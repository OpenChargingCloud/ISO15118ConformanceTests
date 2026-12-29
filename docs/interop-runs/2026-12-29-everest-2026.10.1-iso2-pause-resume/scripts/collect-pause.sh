#!/usr/bin/env bash
# Copy flows, frame heads and both sides' logs of every arm into the run note, and write results.txt.
set -u
R=${RUNS:-/home/ahzf/everest/run/26101-pause}
HERE=$(cd "$(dirname "$0")" && pwd)
OUT=${1:-$(cd "$HERE/.." && pwd)}
rm -rf "$OUT/sessions"; mkdir -p "$OUT/sessions"
python3 "$HERE/sum-pause.py" "$R" > "$OUT/results.txt"
for d in "$R"/*/; do
  a=$(basename "$d"); S=$OUT/sessions
  for f in "$d"rec*/*.flow.md; do
    [ -e "$f" ] || continue
    case $f in */rec-[0-9]/*) n=${f%/*}; n=${n##*-};; *-resumed.*) n=2;; *) n=1;; esac
    cp "$f" "$S/$a.$n.flow.md"
    # the frames up to the start of charging; the loop after that says nothing about a resume
    head -n 30 "${f%.flow.md}.frames.log" > "$S/$a.$n.frames-head.log"
  done
  for f in "$d"our-*.log; do
    grep -vE "warning |^ +at |^\s*$" "$f" > "$S/$a.$(basename "$f")"
  done
  # their log without debug, the shutdown and the message-by-message echo
  grep -vE "DEBUG|DEBG|system scope bus|SIGTERM|signal=15|CAR ISO V2G|EVSE ISO V2G" "$d/their-side.log" > "$S/$a.their-side.log"
done
grep -rlE "PRIVATE KEY" "$OUT/sessions" && echo "PRIVATE KEY FOUND"
ls "$OUT/sessions" | wc -l; du -sh "$OUT"; ls -S -l "$OUT/sessions" | head -6
head -c 900 "$OUT/sessions/dc-d20.2.frames-head.log"; wc -c "$OUT"/sessions/*.frames-head.log | tail -1
