#!/usr/bin/env bash
# Car configs and TLS material for the reverse arms, from the test PKI that everest-core 2026.10.1 installs.
#   rev-setup.sh        writes ~/everest/run/26101-pause-tls and ~/everest/configs-26101-pause
# The car charges for six seconds, pauses, waits and starts again; then it stops for good. No B-C-B toggle:
# the pilot is the one of their own idle charge point, which knows of no pause and answers a toggle with state F.
# That charge point also gives up 18 s after the plug-in, for want of a session of its own, and sets state F for
# 4 s. The pause has to outlast that: with 8 s it was a race, which rev-pnc mostly lost.
# It is started with a departure in 3600 s and 20 kWh both times, as the simulation would do it.
set -eu
E=/home/ahzf/everest
P=$E/dist-26101/etc/everest/certs
T=$E/run/26101-pause-tls
C=$E/configs-26101-pause
SRC=$(cd "$(dirname "$0")" && pwd)/../../2026-11-06-everest-ev15118
mkdir -p "$T" "$C"
p12() {   # <out> <leaf pem> <key> <password file> [sub-CA ...]
  local out=$1 leaf=$2 key=$3 pw=$4; shift 4
  cat "$@" > "$T/subs.pem"
  openssl pkcs12 -export -out "$T/$out" -inkey "$key" -passin "file:$pw" -in "$leaf" -certfile "$T/subs.pem" -passout pass:123456
  rm "$T/subs.pem"
}
p12 secc.p12 "$P/client/cso/SECC_LEAF.pem" "$P/client/cso/SECC_LEAF.key" "$P/client/cso/SECC_LEAF_PASSWORD.txt" "$P/ca/cso/CPO_SUB_CA2.pem" "$P/ca/cso/CPO_SUB_CA1.pem"
p12 cps.p12  "$P/client/cps/CPS_LEAF.pem"  "$P/client/cps/CPS_LEAF.key"  "$P/client/cps/CPS_LEAF_PASSWORD.txt"  "$P/ca/cps/CPS_SUB_CA2.pem" "$P/ca/cps/CPS_SUB_CA1.pem"

chain() {  # <AC|DC>: one charge
  local power="iso_dc_power_on"; [ "$1" = AC ] && power="iso_draw_power_regulated 16,3"
  echo "iso_start_v2g_session $1 3600 20;iso_wait_pwr_ready;$power;sleep 6"
}
car() {   # <out> <base> <AC|DC> [sed expression ...]
  local out=$1 base=$2 m=$3; shift 3
  local cmds="sleep 3;iso_wait_slac_matched;$(chain $m);iso_pause_charging;iso_wait_v2g_session_stopped;sleep 20;$(chain $m);iso_stop_charging;iso_wait_v2g_session_stopped;sleep 2;unplug"
  sed "s|^\( *auto_exec_commands: \).*|\1$cmds|" "$SRC/$base" > "$C/$out"
  for e in "$@"; do sed -i "$e" "$C/$out"; done
}
car rev-ac.yaml  config-ac2-reverse-ev15118.yaml AC
car rev-dc.yaml  config-dc2-reverse-ev15118.yaml DC
# Plug & Charge over TLS: the car installs a contract in the first session and has to present it in the second
car rev-pnc.yaml config-dc2-reverse-ev15118.yaml DC 's/^\( *\)tls: .*/\1tls: require/' \
  "s|^\( *\)supported_protocols: .*|&\n\1enable_pnc: true\n\1pnc_contract_store_dir: $T/store\n\1pnc_force_cert_install: true|"
grep -H "auto_exec_commands" "$C"/rev-*.yaml | cut -c1-420
