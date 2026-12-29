#!/usr/bin/env bash
# One FORWARD pause/resume arm: our car against a station of everest-core 2026.10.1 (dist-26101), in WSL.
# Two sessions on one plug-in, unless WAKE=replug.
#
#   fwd-pause.sh <arm> <config> [VAR=value ...]      the pairs are exported for our car in both sessions
#
# Knobs: MODE=ac|dc   SDPSEC=10 (plain)|00 (TLS)   GAP=<s> between the sessions
#        FIRST=pause (default) | terminate     how the first session ends
#        WAKE=bcb (default)  three B-C-B toggles, then the station's PWM, then the car connects
#             direct         the car just connects again
#             replug         unplugged and plugged in again before it connects
#        ID=same (default) | <16 hex digits>   what the second session asks for
#             zero                             nothing: a car that has never been here
#        THIRD=1                               unplug, plug in and run the second session once more
#        TOKEN=1                               answer the station's request for EIM with a token over MQTT
#        TOKEN=once                            the same, in the first session only: the same token a second time
#                                              ends the transaction, and a resume asks again
#        SECOND="VAR=value ..."                exported for the second session only
#        SECSEC=10|00                          transport of the second session, default SDPSEC
set -u
ARM=$1; CONF=$2; shift 2
EXTRA=("$@")
E=/home/ahzf/everest
D=$E/dist-26101
CT=/home/ahzf/i15118-pause
RUN=$E/run/26101-pause/$ARM
MODE=${MODE:-dc}; SDPSEC=${SDPSEC:-10}; GAP=${GAP:-8}; FIRST=${FIRST:-pause}; WAKE=${WAKE:-bcb}; ID=${ID:-same}
SECOND=${SECOND:-}; SECSEC=${SECSEC:-$SDPSEC}; THIRD=${THIRD:-}; TOKEN=${TOKEN:-}
FOLLOW=$CT/docs/interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/scripts/car-follow.py
TOPIC=everest_external/nodered/1/carsim/cmd
rm -rf "$RUN"; mkdir -p "$RUN"
LOG=$RUN/their-side.log
# grep -c prints 0 and fails when there is no match
count() { grep -c "$1" "$LOG" || true; }
wait_more() {  # <pattern> <count before> <seconds>
  for _ in $(seq $(($3*2))); do [ "$(count "$1")" -gt "$2" ] && return 0; sleep 0.5; done; return 1; }

bash $E/stop-rig2.sh > /dev/null
if ! pgrep -x mosquitto > /dev/null; then
  setsid /usr/sbin/mosquitto -p 1883 > "$RUN/mosquitto.log" 2>&1 < /dev/null &
  sleep 1
fi
ss -tln | grep -q ':1883 ' || { echo "FAIL: no broker on 1883"; exit 1; }
rm -rf /tmp/everest-logs; mkdir -p /tmp/everest-logs
echo "### arm $ARM  $(basename "$CONF")  $MODE  sdp $SDPSEC/$SECSEC  first $FIRST  wake $WAKE  id $ID  gap ${GAP}s  second '$SECOND'  $(date -Is)"

cd "$D" || exit 1
trap "bash $E/stop-rig2.sh > /dev/null" EXIT
setsid ./bin/manager --config "$CONF" > "$LOG" 2>&1 < /dev/null &
sleep 1
for i in $(seq 90); do
  grep -qE "(evse_manager|connector_1)[^ ]* initialized" "$LOG" 2>/dev/null && break
  pgrep -x manager > /dev/null || { echo "FAIL: manager died at boot"; tail -15 "$LOG"; exit 1; }
  sleep 1
done
sleep 3
[ -n "$TOKEN" ] && { setsid bash $CT/tools/interop-everest/mqtt-authorize.sh > "$RUN/token.log" 2>&1 < /dev/null & TOK=$!
  trap "kill -- -$TOK 2>/dev/null; bash $E/stop-rig2.sh > /dev/null" EXIT; }

plug() {
  local before; before=$(count "D-LINK_READY (true)")
  pkill -f sil-car.sh 2>/dev/null
  setsid bash $E/sil-car.sh > "$RUN/car-$1.log" 2>&1 < /dev/null &
  wait_more "D-LINK_READY (true)" "$before" 45 || { echo "FAIL: no data link after plug-in"; return 1; }
}
session() {  # <n> <sdp security> [VAR=value ...]
  local n=$1 sec=$2 ep="" r; shift 2
  pkill -f car-follow.py 2>/dev/null
  setsid python3 "$FOLLOW" "$LOG" "$MODE" > "$RUN/follow-$n.log" 2>&1 < /dev/null &
  for t in $(seq 6); do r=$(SECURITY=$sec bash $E/sdp-probe.sh eth0 2>&1) && { ep=${r%% *}; break; }; sleep 1; done
  [ -z "$ep" ] && { echo "session $n: no SDP answer after $t probes: $r"; return 1; }
  echo "session $n: endpoint $r (probe $t)"
  (
    cd $CT || exit 1
    export V2G_INTEROP_SECC="$ep" V2G_INTEROP_PROTOCOL=2 V2G_INTEROP_MODE=$MODE V2G_INTEROP_RECORD=$RUN/rec-$n
    for kv in "$@"; do export "$kv"; done
    timeout 150 /usr/bin/dotnet test ISO15118ConformanceTests.Simulation/ISO15118ConformanceTests.Simulation.csproj -c Release \
      --no-build --artifacts-path /home/ahzf/wsl-artifacts-pause -l "console;verbosity=detailed" \
      --filter "FullyQualifiedName~EverestInteropTests.OurEvcc" > "$RUN/our-evcc-$n.log" 2>&1 < /dev/null
    echo "session $n: dotnet test exit $?"
  )
  grep -E "^\s*(Passed|Failed) |Error Message|^\s*Expected|Authorization:|SessionSetup:|\[-2\]|FAILED_|Exception" "$RUN/our-evcc-$n.log" | sed 's/^ *//' | awk '!s[$0]++' | cut -c1-230 | head -24
}

plug 1 || { bash $E/stop-rig2.sh > /dev/null; exit 1; }
[ "$FIRST" = pause ] && session 1 "$SDPSEC" V2G_INTEROP_PAUSE=1 "${EXTRA[@]}" || session 1 "$SDPSEC" "${EXTRA[@]}"
SID=$(grep -oE "session [0-9A-F]{16}" "$RUN/our-evcc-1.log" | head -1 | cut -d' ' -f2)
[ -z "$SID" ] && echo "no session id from session 1"
[ "$ID" = same ] || SID=$ID
[ "$TOKEN" = once ] && kill -- -$TOK
echo "---- $GAP s, then $WAKE"
sleep "$GAP"
case $WAKE in
  replug) plug 2;;
  bcb)
    before=$(count "Set PWM On")
    mosquitto_pub -t $TOPIC/modify_charging_session -m "iso_start_bcb_toggle 3;sleep 600"
    wait_more "Set PWM On" "$before" 20 && echo "PWM on again after the toggle" || echo "no PWM within 20 s of the toggle";;
esac
echo "$(date +%T) second session asks for $SID"
RESUME=V2G_INTEROP_RESUME=$SID,1000; [ "$ID" = zero ] && RESUME=V2G_INTEROP_RESUME=
# shellcheck disable=SC2086
session 2 "$SECSEC" "${EXTRA[@]}" $SECOND "$RESUME"
if [ -n "$THIRD" ]; then
  sleep 3; plug 3
  # shellcheck disable=SC2086
  session 3 "$SECSEC" "${EXTRA[@]}" $SECOND "$RESUME"
fi
sleep 3
pkill -f car-follow.py 2>/dev/null
echo "manager alive at end: $(pgrep -x manager | wc -l)"
bash $E/stop-rig2.sh > /dev/null
sed -i 's/\x1b\[[0-9;]*m//g' "$LOG"
cp -r /tmp/everest-logs "$RUN/session-logs" 2>/dev/null
echo "### their side"
grep -iE "pause|resum|SessionID|session.id|Session_id|D-LINK|Set PWM|BCB|FAILED|warn|error|Transaction|plug|authoriz" "$LOG" \
  | grep -viE "debug|DEBG|error_history|ErrorHistory|plug_type|shutdown \[|system scope bus|DEPRECATED|deprecated|authorization_type" | cut -c1-200 | sed -n "/PLUG-IN\|Plug In/,\$p" | head -40
