#!/usr/bin/env bash
# Controls for the EVerest SDP probe: (ctl) known values only, to see whether answers stop by time alone;
# (first) 0x20 as the very first request on a fresh station.
set -u
E=/home/ahzf/everest
OUT=/home/ahzf/sdp-ssh-probe/everest-ctl
P=/home/ahzf/sdp-ssh-probe/sdp-security-probe.py
ST=/home/ahzf/sdp-ssh-probe/station-2610.sh
mkdir -p "$OUT"
for arm in dc2 d20; do
  for kind in ctl first; do
    if [ "$kind" = ctl ]; then SEQ=00,00,00,00,00,00,00,00,00,00,00,00; else SEQ=20,00,00; fi
    CONF=$E/configs-2610/config-$arm-fwd2610.yaml
    RUN=$OUT/$arm-$kind
    rm -rf "$RUN"; mkdir -p "$RUN"
    echo "### arm $arm $kind: $SEQ"
    bash $ST "$RUN" "$CONF" || { echo "station failed"; bash $E/stop-rig2.sh > /dev/null; continue; }
    date +"probe starts %T.%N"
    python3 "$P" eth0 "$SEQ" > "$RUN/probe.txt" 2>&1
    grep -v '^JSON' "$RUN/probe.txt"
    echo "--- their log:"
    sed -e 's/\x1b\[[0-9;]*m//g' "$RUN/their-side.log" | grep -aiE "sdp|security 0x|invalid request|Set PWM|dlink|D-LINK|timeout" | tail -30
    bash $E/stop-rig2.sh > /dev/null
    pkill -f sil-car.sh 2>/dev/null
    sleep 3
  done
done
