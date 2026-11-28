#!/usr/bin/env bash
# SDP security probe against everest-core 2026.10.0 (dist-2610): EvseV2G (-2/DIN), Evse15118D20, IsoMux.
# Station + SIL car (CP state C, no ISO EV on eth0) via station-2610.sh, then the probe on eth0.
set -u
E=/home/ahzf/everest
OUT=/home/ahzf/sdp-ssh-probe/everest
P=/home/ahzf/sdp-ssh-probe/sdp-security-probe.py
ST=/home/ahzf/sdp-ssh-probe/station-2610.sh
mkdir -p "$OUT"
git -C $E/core-2610 log -1 --format='core-2610 at %H  %ci  %s'
for arm in dc2 d20 mux; do
  CONF=$E/configs-2610/config-$arm-fwd2610.yaml
  RUN=$OUT/$arm
  rm -rf "$RUN"; mkdir -p "$RUN"
  echo "### arm $arm: $CONF"
  grep -nE "module: (EvseV2G|Evse15118D20|IsoMux)" "$CONF"
  bash $ST "$RUN" "$CONF" || { echo "station failed"; bash $E/stop-rig2.sh > /dev/null; continue; }
  python3 "$P" eth0 > "$RUN/probe.txt" 2>&1
  grep -v '^JSON' "$RUN/probe.txt"
  echo "--- their log about SDP:"
  sed -e 's/\x1b\[[0-9;]*m//g' "$RUN/their-side.log" | grep -aiE "sdp|security 0x|invalid request|Shutdown loop" | grep -viE "dlink" | head -30
  echo "--- manager alive: $(pgrep -c -x manager)"
  bash $E/stop-rig2.sh > /dev/null
  pkill -f sil-car.sh 2>/dev/null
  sleep 3
done
