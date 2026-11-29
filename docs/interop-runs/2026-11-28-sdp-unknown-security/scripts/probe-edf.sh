#!/usr/bin/env bash
# SDP security probe against eVDriveFlow's SECC (60249c3, image edf-ev-unpatched: their code, TLS off
# via their own SECURITY_PROTOCOL switch). SECC in one container, probe in a second, one IPv6 bridge.
set -u
OUT=/home/ahzf/sdp-ssh-probe/edf
mkdir -p "$OUT"
git -C /home/ahzf/edf/eVDriveFlow log -1 --format='eVDriveFlow at %H %ci'
docker rm -f edf-secc-probe > /dev/null 2>&1
docker network rm edfsdp > /dev/null 2>&1
docker network create --ipv6 --subnet fd00:e0f:5d9::/64 edfsdp > /dev/null
docker run -d --name edf-secc-probe --network edfsdp edf-ev-unpatched sleep infinity > /dev/null
docker exec edf-secc-probe grep -n "SECURITY_PROTOCOL = " /app/shared/global_values.py
# stdin held open, as their EV needs it (2026-08-06-edf-stdin-wall)
docker exec -d edf-secc-probe sh -c "mkfifo -m 600 /tmp/kb 2>/dev/null; (sleep 600 > /tmp/kb &) ; cd /app/secc && python3 start_evse.py < /tmp/kb > /tmp/secc.log 2>&1"
i=0; until docker exec edf-secc-probe grep -q "Waiting for discovery request" /tmp/secc.log 2>/dev/null; do sleep 1; i=$((i+1)); [ $i -gt 60 ] && { echo "FAIL: no SDP server"; docker exec edf-secc-probe tail -30 /tmp/secc.log; break; }; done
echo "SDP server up after ${i}s"
sleep 1
docker run --rm --network edfsdp -v /home/ahzf/sdp-ssh-probe:/p edf-ev-unpatched python3 /p/sdp-security-probe.py eth0 > "$OUT/probe.txt" 2>&1
grep -v '^JSON' "$OUT/probe.txt"
docker exec edf-secc-probe cat /tmp/secc.log > "$OUT/secc.log" 2>&1
echo "--- secc process alive: $(docker exec edf-secc-probe pgrep -c -f start_evse.py)"
echo "--- their log about SDP:"
grep -aiE "request|response|valid|discovery|sdp" "$OUT/secc.log" | cut -c1-200 | head -40
docker rm -f edf-secc-probe > /dev/null 2>&1
docker network rm edfsdp > /dev/null 2>&1
