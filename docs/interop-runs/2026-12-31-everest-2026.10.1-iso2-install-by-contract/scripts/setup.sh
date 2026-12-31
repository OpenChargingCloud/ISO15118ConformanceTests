#!/usr/bin/env bash
# Credentials and configs for this run, all from the test PKI that everest-core 2026.10.1 installs.
#   setup.sh        writes ~/everest/run/26101-i2/tls and ~/everest/configs-26101-i2
set -eu
E=/home/ahzf/everest
P=$E/dist-26101/etc/everest/certs
RUN=$E/run/26101-i2
T=$RUN/tls
C=$E/configs-26101-i2
SRC=$(cd "$(dirname "$0")" && pwd)/../../2026-11-06-everest-ev15118
mkdir -p "$T" "$C"

p12() {   # <out> <leaf name with path> <sub-CA ...>
  local out=$1 leaf=$2; shift 2
  cat "$@" > "$T/subs.pem"
  openssl pkcs12 -export -out "$T/$out" -inkey "$leaf.key" -passin "file:${leaf}_PASSWORD.txt" -in "$leaf.pem" -certfile "$T/subs.pem" -passout pass:123456
  rm "$T/subs.pem"
}
p12 oem.p12  "$P/client/oem/OEM_LEAF"  "$P/ca/oem/OEM_SUB_CA2.pem" "$P/ca/oem/OEM_SUB_CA1.pem"    # our car asks with it
p12 secc.p12 "$P/client/cso/SECC_LEAF" "$P/ca/cso/CPO_SUB_CA2.pem" "$P/ca/cso/CPO_SUB_CA1.pem"    # our station's TLS
p12 cps.p12  "$P/client/cps/CPS_LEAF"  "$P/ca/cps/CPS_SUB_CA2.pem" "$P/ca/cps/CPS_SUB_CA1.pem"    # our station signs contracts with it
# the CA our contract service issues under: their stations judge the contract the car then pays with
cat "$P/ca/mo/MO_SUB_CA1.pem" > "$T/subs.pem"
openssl pkcs12 -export -out "$T/mo-ca.p12" -inkey "$P/client/mo/MO_SUB_CA2.key" -passin "file:$P/client/mo/MO_LEAF_PASSWORD.txt" -in "$P/ca/mo/MO_SUB_CA2.pem" -certfile "$T/subs.pem" -passout pass:123456
rm "$T/subs.pem"

# their stations with both payment options: the car has a choice
for m in v2g d20; do
  sed 's/payment_enable_eim: false/payment_enable_eim: true/' "$E/configs-26101/dc2-pnc-$m.yaml" > "$C/dc2-both-$m.yaml"
done
# and one that offers the contract, but does not issue any
sed 's/^\( *\)payment_enable_contract: true/&\n\1contract_certificate_installation_enabled: false/' "$C/dc2-both-d20.yaml" > "$C/dc2-noissue-d20.yaml"

# their car, which installs a contract although it may have one, and the same car afterwards
PNC="\1enable_pnc: true\n\1pnc_contract_store_dir: $RUN/store"
car() { sed -e 's/^\( *\)tls: .*/\1tls: require/' -e "s|^\( *\)supported_protocols: .*|&\n$2|" "$SRC/config-dc2-reverse-ev15118.yaml" > "$C/$1"; }
car car-install.yaml "$PNC\n\1pnc_force_cert_install: true"
car car-stored.yaml  "$PNC"
ls "$C"
grep -c 'payment_enable_eim: true' "$C"/dc2-*.yaml
