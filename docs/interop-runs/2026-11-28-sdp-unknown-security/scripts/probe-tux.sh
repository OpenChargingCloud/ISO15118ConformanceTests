#!/usr/bin/env bash
# SDP security probe against tux-evse's EVSE responder (afb-evse, HEAD build), run as root:
# responder in netns tuxev on evcc-veth (SDP :15118), probe from the host on evse-veth.
set -u
OUT=/home/ahzf/sdp-ssh-probe/tux
P=/home/ahzf/sdp-ssh-probe/sdp-security-probe.py
R=/home/ahzf/tux-evse/run
mkdir -p "$OUT"; chown -R ahzf:ahzf "$OUT"
bash $R/netns.sh
git -C /home/ahzf/tux-evse/iso15118-simulator-rs log -1 --format='iso15118-simulator-rs at %H %ci'
ls -la --time-style=long-iso /home/ahzf/tux-evse/cargo/release/libafb_evse.so 2>/dev/null || ls /home/ahzf/tux-evse/cargo/release/*.so | head
pkill -9 -x afb-evse 2>/dev/null; sleep 1
ip netns exec tuxev timeout -k 5 50 bash $R/run-responder.sh $R/audi-stock-autorun.json 45 "$OUT/responder.log" &
i=0; until ip netns exec tuxev ss -uln | grep -q ':15118 '; do sleep 1; i=$((i+1)); [ $i -gt 20 ] && { echo "FAIL: no SDP listener in netns"; tail -30 "$OUT/responder.log"; break; }; done
ip netns exec tuxev ss -uln | grep 15118
sleep 1
python3 "$P" evse-veth > "$OUT/probe.txt" 2>&1
grep -v '^JSON' "$OUT/probe.txt"
echo "--- responder alive: $(pgrep -c -x afb-evse)"
echo "--- their log about SDP:"
grep -aiE "sdp|secur" "$OUT/responder.log" | head -40
pkill -9 -x afb-evse 2>/dev/null
echo "--- log size: $(stat -c %s "$OUT/responder.log")"
