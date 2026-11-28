#!/usr/bin/env bash
# SDP security probe against Josev's SECC (d645255), in its own compose network; the probe runs in a
# second container on the same IPv6 bridge, from the SECC image's own Python.
set -u
OUT=/home/ahzf/sdp-ssh-probe/josev
P=/home/ahzf/sdp-ssh-probe/sdp-security-probe.py
mkdir -p "$OUT"
cd /home/ahzf/josev-src || exit 1
git log -1 --format='josev at %H %ci'
docker compose -f docker-compose.yml -f docker-compose.dev.yml down > /dev/null 2>&1
docker compose -f docker-compose.yml -f docker-compose.dev.yml up -d secc 2>&1 | tail -3
i=0; until docker compose logs secc 2>&1 | grep -qiE "UDP server|SDP|udp"; do sleep 1; i=$((i+1)); [ $i -gt 40 ] && break; done
sleep 3
NET=$(docker inspect -f '{{range $k,$v := .NetworkSettings.Networks}}{{$k}}{{end}}' josev-src-secc-1)
IMG=$(docker inspect -f '{{.Config.Image}}' josev-src-secc-1)
echo "network $NET, image $IMG"
docker run --rm --network "$NET" -v /home/ahzf/sdp-ssh-probe:/p "$IMG" python3 /p/sdp-security-probe.py eth0 > "$OUT/probe.txt" 2>&1
grep -v '^JSON' "$OUT/probe.txt"
echo "--- secc alive: $(docker inspect -f '{{.State.Status}}' josev-src-secc-1)"
docker compose logs --no-color secc > "$OUT/secc.log" 2>&1
echo "--- their log about SDP:"
grep -aiE "sdp|secur|invalid" "$OUT/secc.log" | cut -c1-220 | head -40
docker compose -f docker-compose.yml -f docker-compose.dev.yml down > /dev/null 2>&1
