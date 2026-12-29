#!/usr/bin/env bash
# One session: Josev's car against a station of ours.
#
#   reverse.sh <name> <car configuration> <our program> <its options...>
#
# Their car is the EVCC of the same package as their SECC image, started through probe.py. Only containers
# and processes started here are stopped again. Nothing is killed by name pattern, since other people's
# work may be running on the same host.
name=$1; config=$2; program=$3; shift 3
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; run="${RUN:-/tmp/josev-rerun}"; logs="$run/logs"
image="${JOSEV_IMAGE:-josev-src-secc:latest}"; pki=iso15118/shared/pki/iso15118_2
trap 'kill $station 2>/dev/null; docker rm -f jr-evcc jr-redis >/dev/null 2>&1' EXIT

docker run -d --rm --name jr-redis --network host redis:6.2.6-alpine >/dev/null
dotnet "$program" --listen 55000 "$@" --sdp --interface eth0 > "$logs/$name.secc.log" 2>&1 & station=$!
for i in $(seq 40); do grep -qi advertising "$logs/$name.secc.log" && break; sleep .5; done

docker run -d --name jr-evcc --network host -e NETWORK_INTERFACE=eth0 -e SECC_ENFORCE_TLS=False \
  -e EVCC_CONFIG_PATH="/run/josev/$config" -e REDIS_HOST=localhost -e REDIS_PORT=6379 \
  -e LOG_LEVEL=INFO -e MESSAGE_LOG_JSON=True \
  -v "$run:/run/josev:ro" -v "$here/probe.py:/run/probe.py:ro" \
  -v "$run/pki/iso15118_2:/venv/lib/python3.10/site-packages/$pki:ro" -v "$run/pki/iso15118_2:/usr/src/app/$pki:ro" \
  --entrypoint /venv/bin/python "$image" /run/probe.py >/dev/null

# Their process does not end by itself after a session that failed, so the station's end is what counts.
for i in $(seq 110); do kill -0 $station 2>/dev/null || break
  [ "$(docker inspect -f '{{.State.Running}}' jr-evcc)" = true ] || break; sleep .5; done
sleep 1; docker logs jr-evcc > "$logs/$name.evcc.log" 2>&1

echo "=== $name"
grep -E 'CertificateInstallation|Plug & Charge|SmartCharging|MeteringReceipt|✓|✗' "$logs/$name.secc.log" | sed 's/^/  ours   /'
grep -E '^PROBE|Reason:' "$logs/$name.evcc.log" | sed -E 's/^.*(Reason: )/\1/; s/^/  theirs /'
echo "  sent   $(grep -oE 'Sent [A-Za-z]+Req' "$logs/$name.evcc.log" | sed 's/Sent //' | uniq -c | awk '{printf "%s%s ", $2, ($1>1 ? "×"$1 : "")}')"
