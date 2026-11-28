#!/usr/bin/env bash
# SDP security probe against OUR SECC (WWCP_ISO15118_SECC, build in ~/wsl-artifacts), plain and --tls.
set -u
OUT=/home/ahzf/sdp-ssh-probe/ours
P=/home/ahzf/sdp-ssh-probe/sdp-security-probe.py
mkdir -p "$OUT"
SECC=/home/ahzf/wsl-artifacts/bin/WWCP_ISO15118_SECC/release/WWCP_ISO15118_SECC.dll
ls -la --time-style=long-iso "$SECC"
for arm in plain tls; do
  if [ "$arm" = tls ]; then FLAGS="--sdp --interface eth0 --tls"; else FLAGS="--sdp --interface eth0"; fi
  echo "### arm $arm: $FLAGS"
  setsid timeout 60 /usr/bin/dotnet "$SECC" $FLAGS > "$OUT/secc-$arm.log" 2>&1 < /dev/null &
  PID=$!
  i=0; until ss -uln | grep -q ':15118 '; do sleep 1; i=$((i+1)); [ $i -gt 30 ] && { echo "FAIL: no SDP listener"; tail -20 "$OUT/secc-$arm.log"; break; }; done
  sleep 2
  python3 "$P" eth0 > "$OUT/probe-$arm.txt" 2>&1
  grep -v '^JSON' "$OUT/probe-$arm.txt"
  kill $PID 2>/dev/null; sleep 2
  echo "--- SECC log lines about SDP:"
  grep -aiE "sdp|security|malformed|rejected" "$OUT/secc-$arm.log" | head -20
done
