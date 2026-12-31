#!/usr/bin/env bash
# One FORWARD arm against everest-core 2026.10.1 (dist-26101), our EVCC from ~/i15118-ci20, in WSL.
# The one of ../../2026-12-30-everest-2026.10.1-iso20-cert-install with another run folder and one more knob, OURS.
#
#   fwd-i2.sh <arm> <config> [VAR=value ...]      VAR=value pairs are exported for our EVCC
#
# Knobs: PROTO=2|20|both  MODE=ac|dc  SESSIONS=n  SDPSEC=10 (plain)|00 (TLS)
#        CAR=follow   (default) car-follow.py moves the control pilot with the V2G messages
#        RELAY=<ms>   slow-relay.py holds back every request of the car by this much (plain TCP)
#        RENEG_CP=stay  the car keeps state C through the renegotiation instead of going to B and back
#        CAR=early    state C from the plug-in on, before the V2G session exists
#        BACKEND=1    our contract service answers what the station publishes (mo-backend-bridge.sh)
#                     and with it DELAY=<s>, STATUS=Failed or STATUS=silent for that bridge
#        OURS=<dll>   an older build of our car, by its test assembly
#        STATION=dist   another build of theirs, by its folder in ~/everest
#        TOKEN=plugin   their config authorizes at the plug-in; a second token would take that back
#        VALIDATOR="--status Accepted [...]"   contract-validator.py answers instead of their dummy
set -u
ARM=$1; CONF=$2; shift 2
EXTRA=("$@")
E=/home/ahzf/everest
D=$E/${STATION:-dist-26101}
REPO=$(cd "$(dirname "$0")/../../../.." && pwd)
RUN=$E/run/26101-i2/$ARM
OURS=${OURS:-ISO15118ConformanceTests.Simulation/ISO15118ConformanceTests.Simulation.csproj -c Release --no-build}
PROTO=${PROTO:-2}; MODE=${MODE:-dc}; SESSIONS=${SESSIONS:-1}; SDPSEC=${SDPSEC:-10}
CAR=${CAR:-follow}; HERE=$REPO/docs/interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/scripts; VALIDATOR=${VALIDATOR:-}
rm -rf "$RUN"; mkdir -p "$RUN"
LOG=$RUN/their-side.log

bash $E/stop-rig2.sh > /dev/null
if ! pgrep -x mosquitto > /dev/null; then
  setsid /usr/sbin/mosquitto -p 1883 > "$RUN/mosquitto.log" 2>&1 < /dev/null &
  sleep 1
fi
ss -tln | grep -q ':1883 ' || { echo "FAIL: no broker on 1883"; exit 1; }
rm -rf /tmp/everest-logs; mkdir -p /tmp/everest-logs

echo "### arm $ARM  config $(basename "$CONF")  -$PROTO $MODE  sessions $SESSIONS  sdp $SDPSEC  car $CAR  validator '${VALIDATOR:-dummy}'"
$D/bin/manager --version | grep -o "(everest-framework[^)]*)"
date -Is

cd "$D" || exit 1
if [ -n "$VALIDATOR" ]; then
  setsid ./bin/manager --config "$CONF" --standalone token_validator > "$LOG" 2>&1 < /dev/null &
  for _ in $(seq 60); do grep -q "waiting for standalone modules" "$LOG" 2>/dev/null && break; sleep 1; done
  # shellcheck disable=SC2086
  DIST=$D setsid python3 $REPO/tools/interop-everest/contract-validator.py --config "$CONF" \
      --log "$RUN/tokens.jsonl" $VALIDATOR > "$RUN/validator.log" 2>&1 < /dev/null &
else
  setsid ./bin/manager --config "$CONF" > "$LOG" 2>&1 < /dev/null &
fi
i=0
while [ $i -lt 90 ]; do
  grep -qE "(evse_manager|connector_1)[^ ]* initialized" "$LOG" 2>/dev/null && break
  pgrep -x manager > /dev/null || { echo "FAIL: manager died at boot"; grep -iE "error|fail|abort" "$LOG" | head -15; exit 1; }
  sleep 1; i=$((i+1))
done
grep -qE "(evse_manager|connector_1)[^ ]* initialized" "$LOG" || { echo "FAIL: station never initialized"; tail -15 "$LOG"; exit 1; }
sleep 4
echo "station up after ${i}s"

for s in $(seq 1 "$SESSIONS"); do
  echo "---------------- session $s"
  dlink_before=$(grep -c "D-LINK_READY (true)" "$LOG")
  pkill -f sil-car.sh 2>/dev/null; pkill -f car-follow.py 2>/dev/null; sleep 1
  CP_AT_PLUGIN=$([ "$CAR" = early ] && echo 1 || echo 0) setsid bash $E/sil-car.sh > "$RUN/car-$s.log" 2>&1 < /dev/null &
  i=0
  while [ $i -lt 45 ]; do
    [ "$(grep -c "D-LINK_READY (true)" "$LOG")" -gt "$dlink_before" ] && break
    sleep 1; i=$((i+1))
  done
  [ "$(grep -c "D-LINK_READY (true)" "$LOG")" -le "$dlink_before" ] && { echo "FAIL: no data link after plug-in"; continue; }
  echo "data link ready after ${i}s"
  [ "$CAR" = follow ] && { setsid python3 $HERE/car-follow.py "$LOG" "$MODE" > "$RUN/follow-$s.log" 2>&1 < /dev/null & }

  EP=""
  for t in $(seq 8); do
    R=$(SECURITY=$SDPSEC bash $E/sdp-probe.sh eth0 2>&1) && { EP=${R%% *}; break; }
    echo "probe $t: $R"; sleep 1
  done
  [ -z "$EP" ] && { echo "FAIL: no endpoint"; continue; }
  echo "endpoint $R"
  if [ -n "${RELAY:-}" ]; then
    setsid python3 $HERE/slow-relay.py "$EP" 50999 "$RELAY" > "$RUN/relay-$s.log" 2>&1 < /dev/null &
    sleep 1; EP="[::1]:50999"; echo "car goes through the relay, ${RELAY} ms per request"
  fi

  # the token comes when the car has chosen EIM, not at the plug-in
  pkill -f mqtt-authorize.sh 2>/dev/null
  [ "${TOKEN:-}" = plugin ] || setsid sh $REPO/tools/interop-everest/mqtt-authorize.sh > "$RUN/authorize-$s.log" 2>&1 < /dev/null &

  if [ -n "${BACKEND:-}" ]; then
    # their build's own mosquitto tools where it has them, the system's otherwise
    B=$D; [ -x "$D/bin/mosquitto_sub" ] || B=/usr
    DIST=$B setsid bash $REPO/tools/interop-everest/mo-backend-bridge.sh "$RUN/backend" > "$RUN/bridge-$s.log" 2>&1 < /dev/null &
    sleep 1
  fi

  (
    cd /home/ahzf/i15118-ci20 || exit 1
    [ -n "${BACKEND:-}" ] && export V2G_INTEROP_PROVISION_BACKEND=$RUN/backend
    export V2G_INTEROP_SECC="$EP" V2G_INTEROP_PROTOCOL=$PROTO V2G_INTEROP_MODE=$MODE V2G_INTEROP_RECORD=$RUN/rec-$s
    for kv in "${EXTRA[@]}"; do export "$kv"; done
    # shellcheck disable=SC2086
    timeout 120 /usr/bin/dotnet test $OURS -l "console;verbosity=detailed" \
      --filter "FullyQualifiedName~EverestInteropTests.OurEvcc" > "$RUN/our-evcc-$s.log" 2>&1 < /dev/null
    echo "dotnet test exit $?"
  )
  cat "$RUN/follow-$s.log" 2>/dev/null
  grep -E "^\s*(Passed|Failed) |Error Message|Authorization|Battery|negotiated|FAILED_|SessionStop|exchanges|rovisioning|contract:|MO backend|Exception" "$RUN/our-evcc-$s.log" | cut -c1-220 | head -14
  sleep 3
done

sleep 2
pkill -f car-follow.py 2>/dev/null; pkill -f mqtt-authorize.sh 2>/dev/null; pkill -f mo-backend-bridge.sh 2>/dev/null
echo "manager alive at end: $(pgrep -x manager | wc -l)"
bash $E/stop-rig2.sh > /dev/null
cp -r /tmp/everest-logs "$RUN/session-logs" 2>/dev/null
[ -n "$VALIDATOR" ] && { echo "### validator"; grep -E " #[0-9]+ " "$RUN/validator.log"; }
echo "### their side"
sed 's/\x1b\[[0-9;]*m//g' "$LOG" | grep -iE "FAILED|error|segfault|Shutdown|Selected|Authoriz|Handshake|contactor|MREC|WARN" \
  | grep -viE "debug|shutdown \[|state transition|error_history|ErrorHistory" | tail -14 | cut -c1-230
