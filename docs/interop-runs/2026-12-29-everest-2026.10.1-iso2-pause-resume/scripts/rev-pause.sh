#!/usr/bin/env bash
# One REVERSE pause/resume arm: their Ev15118 (everest-core 2026.10.1) against our station, in WSL.
#   rev-pause.sh <arm> <config> <ac|dc> [VAR=value ...]     the pairs are exported for our station
set -u
ARM=$1; CONF=$2; MODE=$3; shift 3
E=/home/ahzf/everest
D=$E/dist-26101
RUN=$E/run/26101-pause/$ARM
rm -rf "$RUN"; mkdir -p "$RUN"
bash $E/stop-rig2.sh > /dev/null
if ! pgrep -x mosquitto > /dev/null; then
  setsid /usr/sbin/mosquitto -p 1883 > "$RUN/mosquitto.log" 2>&1 < /dev/null &
  sleep 1
fi
ss -tln | grep -q ':1883 ' || { echo "FAIL: no broker on 1883"; exit 1; }
trap "bash $E/stop-rig2.sh > /dev/null" EXIT

echo "### arm $ARM  $(basename "$CONF")  $MODE  $*  $(date -Is)"
cd /home/ahzf/i15118-pause || exit 1
export V2G_INTEROP_LISTEN=55000 V2G_INTEROP_SDP=eth0 V2G_INTEROP_PROTOCOL=2 V2G_INTEROP_MODE=$MODE V2G_INTEROP_RECORD=$RUN/rec V2G_INTEROP_PAUSE=1
for kv in "$@"; do export "$kv"; done
setsid timeout 150 /usr/bin/dotnet test ISO15118ConformanceTests.Simulation/ISO15118ConformanceTests.Simulation.csproj -c Release \
  --no-build --artifacts-path /home/ahzf/wsl-artifacts-pause -l "console;verbosity=detailed" \
  --filter FullyQualifiedName~TheirPyEvJosev_AgainstOurSecc > "$RUN/our-secc.log" 2>&1 < /dev/null &
DT=$!
for _ in $(seq 60); do ss -lnt | grep -q ':55000 ' && break; kill -0 $DT 2>/dev/null || break; sleep 1; done
ss -lnt | grep -q ':55000 ' || { echo "FAIL: our station never listened"; tail -20 "$RUN/our-secc.log"; exit 1; }

cd "$D" || exit 1
setsid ./bin/manager --config "$CONF" > "$RUN/their-side.log" 2>&1 < /dev/null &
wait $DT; echo "dotnet test exit $?"
sleep 2
bash $E/stop-rig2.sh > /dev/null
sed -i 's/\x1b\[[0-9;]*m//g' "$RUN/their-side.log"
echo "--- our station"
grep -E "^\s*(Passed|Failed) |\[-2\]|Paused session|Plug & Charge|Contract|Metering receipts|Sequence error|Error Message|^\s*Expected|But was|Exception" "$RUN/our-secc.log" \
  | sed 's/^ *//' | awk '!s[$0]++' | cut -c1-240 | head -44
echo "--- their car"
grep -E "iso15118_car|ev_manager" "$RUN/their-side.log" | grep -iE "pause|resum|session|contract|FAILED|error|warn|stop" | grep -viE "DEBG|DEBUG" | cut -c1-220 | head -24
