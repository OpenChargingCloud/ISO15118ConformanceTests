#!/usr/bin/env bash
# One REVERSE arm: their Ev15118 (everest-core 2026.10.1) against our station, in WSL. The rev-i2.sh of
# ../../2026-12-31-everest-2026.10.1-iso2-install-by-contract with one more knob: OURS=<tree>, another build of our station.
#   rev-tls.sh <arm> <config> <2|20> <ac|dc> [VAR=value ...]     the pairs are exported for our station
set -u
ARM=$1; CONF=$2; PROTO=$3; MODE=$4; shift 4
E=/home/ahzf/everest
D=$E/dist-26101
RUN=$E/run/26101-i2/$ARM
rm -rf "$RUN"; mkdir -p "$RUN"

bash $E/stop-rig2.sh > /dev/null
if ! pgrep -x mosquitto > /dev/null; then
  setsid /usr/sbin/mosquitto -p 1883 > "$RUN/mosquitto.log" 2>&1 < /dev/null &
  sleep 1
fi
ss -tln | grep -q ':1883 ' || { echo "FAIL: no broker on 1883"; exit 1; }
rm -rf /tmp/everest-logs; mkdir -p /tmp/everest-logs

echo "### arm $ARM  config $(basename "$CONF")  -$PROTO $MODE  $(date -Is)"
cd "${OURS:-/home/ahzf/i15118-ci20}" || exit 1
export V2G_INTEROP_LISTEN=55000 V2G_INTEROP_SDP=eth0 V2G_INTEROP_PROTOCOL=$PROTO V2G_INTEROP_MODE=$MODE V2G_INTEROP_RECORD=$RUN/rec
for kv in "$@"; do export "$kv"; done
setsid timeout 280 /usr/bin/dotnet test ISO15118ConformanceTests.Simulation/ISO15118ConformanceTests.Simulation.csproj -c Release \
  --no-build -l "console;verbosity=detailed" \
  --filter FullyQualifiedName~TheirPyEvJosev_AgainstOurSecc > "$RUN/our-secc.log" 2>&1 < /dev/null &
DT=$!
for i in $(seq 60); do ss -lnt | grep -q ':55000 ' && break; kill -0 $DT 2>/dev/null || break; sleep 1; done
ss -lnt | grep -q ':55000 ' || { echo "FAIL: our station never listened"; tail -20 "$RUN/our-secc.log"; exit 1; }

cd "$D" || exit 1
setsid ./bin/manager --config "$CONF" > "$RUN/their-side.raw" 2>&1 < /dev/null &
wait $DT; echo "dotnet test exit $?"
sleep 2
bash $E/stop-rig2.sh > /dev/null
sed 's/\x1b\[[0-9;]*m//g' "$RUN/their-side.raw" > "$RUN/their-side.log"; rm "$RUN/their-side.raw"
echo "--- our station"
grep -E "^\s*(Passed|Failed) |Contract provisioning|Plug & Charge|Metering receipts|Tariffs:|TLS:|Sequence error|Energy transfer|Error Message" "$RUN/our-secc.log" | sort -u | cut -c1-260
echo "--- their car"
grep -E "iso15118_car" "$RUN/their-side.log" | grep -iE "PnC|contract|Certificate|signature|FAILED|error|warn|stopp" | cut -c1-230 | head -14
