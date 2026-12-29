#!/usr/bin/env bash
# Credentials and car configs for this run, all from the test PKI that everest-core 2026.10.1 installs.
#   setup.sh        writes ~/everest/run/26101-sign/tls and ~/everest/configs-26101-sign
set -eu
E=/home/ahzf/everest
P=$E/dist-26101/etc/everest/certs
RUN=$E/run/26101-sign
T=$RUN/tls
C=$E/configs-26101-sign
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
# what our car asks with in the forward arms
p12 oem.p12  "$P/client/oem/OEM_LEAF.pem"  "$P/client/oem/OEM_LEAF.key"  "$P/client/oem/OEM_LEAF_PASSWORD.txt"  "$P/ca/oem/OEM_SUB_CA2.pem" "$P/ca/oem/OEM_SUB_CA1.pem"
# -2 tariffs are signed by the mobility operator's Sub-CA 2
p12 mo-sub2.p12 "$P/ca/mo/MO_SUB_CA2.pem" "$P/client/mo/MO_SUB_CA2.key" "$P/client/mo/MO_LEAF_PASSWORD.txt" "$P/ca/mo/MO_SUB_CA1.pem"
# -20 asks for P-521, which their PKI does not have
[ -f "$T/tariff521.p12" ] || {
  openssl req -x509 -newkey ec -pkeyopt ec_paramgen_curve:secp521r1 -nodes -keyout "$T/t.key" -out "$T/t.pem" -days 30 -subj "/CN=Tariff signer P-521 (this run)" 2>/dev/null
  openssl pkcs12 -export -out "$T/tariff521.p12" -inkey "$T/t.key" -in "$T/t.pem" -passout pass:123456; rm "$T/t.key"; }
for f in secc cps oem mo-sub2 tariff521; do
  openssl pkcs12 -in "$T/$f.p12" -passin pass:123456 -nokeys 2>/dev/null | openssl x509 -noout -subject | sed "s/^/$f.p12: /"
done

car() {   # <out> <base> <text put behind the car's supported_protocols line>
  sed "s|^\( *\)supported_protocols: .*|&\n$3|" "$SRC/$2" > "$C/$1"
}
PNC="\1enable_pnc: true\n\1pnc_contract_store_dir: $RUN/store"
for m in ac dc; do
  if [ $m = ac ]; then B=config-ac2-tls-reverse-ev15118.yaml; else
    # the -2 DC config of November is a plaintext one
    B=dc2-tls.tmp.yaml; sed 's/^\( *\)tls: .*/\1tls: require/' "$SRC/config-dc2-reverse-ev15118.yaml" > "$C/$B"; fi
  [ $m = ac ] || SRC_SAVE=$SRC; [ $m = ac ] || SRC=$C
  car ${m}2-install.yaml $B "$PNC\n\1pnc_force_cert_install: true"
  car ${m}2-stored.yaml  $B "$PNC"
  [ $m = ac ] || { SRC=$SRC_SAVE; rm "$C/$B"; }
done
cp "$SRC/config-ac2-reverse-ev15118.yaml" "$C/ac2-plain.yaml"
cp "$SRC/config-ac20-reverse-ev15118.yaml" "$C/ac20-plain.yaml"
ls "$C"
sed -n '/iso15118_car:/,/evse_manager:/p' "$C/dc2-install.yaml"
