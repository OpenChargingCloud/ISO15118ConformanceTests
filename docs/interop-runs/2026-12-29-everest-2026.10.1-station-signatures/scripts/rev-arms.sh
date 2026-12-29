#!/usr/bin/env bash
# The reverse arms of this run, one after another: they share the broker, the SDP port and the contract store.
#   rev-arms.sh [arm ...]     no argument = all
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
C=$E/configs-26101-sign
R=$E/run/26101-sign
T=$R/tls
S=$R/store
TLS=V2G_INTEROP_TLS_SERVER=$T/secc.p12:123456
CPS=V2G_INTEROP_PROVISION_SIGNER=$T/cps.p12:123456
A="bash $HERE/rev-26101.sh"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# openssl's word on what the car stored: the key it decrypted against the certificate we issued
stored() {
  echo "--- store after $1"
  [ -f "$S/CONTRACT_CHAIN.pem" ] || { echo "empty"; return; }
  openssl x509 -in "$S/CONTRACT_CHAIN.pem" -noout -subject -serial
  echo "eMAID $(cat "$S/EMAID.txt")"
  [ "$(openssl x509 -in "$S/CONTRACT_CHAIN.pem" -noout -pubkey)" = "$(openssl pkey -in "$S/CONTRACT_LEAF.key" -pubout)" ] \
    && echo "stored key belongs to the certificate" || echo "stored key does NOT belong to the certificate"
}

want dc2-install && { rm -rf "$S"; $A dc2-install $C/dc2-install.yaml 2 dc $TLS $CPS; stored dc2-install; }
# the same car again, now with the contract it kept; the station still offers to install one
want dc2-stored  && { $A dc2-stored $C/dc2-stored.yaml 2 dc $TLS $CPS; stored dc2-stored; }
want ac2-install && { rm -rf "$S"; $A ac2-install $C/ac2-install.yaml 2 ac $TLS $CPS; stored ac2-install; }
# controls: signed as until 2026-12-28, and signed by the identity our station makes up
want dc2-older   && { rm -rf "$S"; $A dc2-older $C/dc2-install.yaml 2 dc $TLS $CPS V2G_INTEROP_SIGN_OLDER=1; stored dc2-older; }
want dc2-dev     && { rm -rf "$S"; $A dc2-dev $C/dc2-install.yaml 2 dc $TLS V2G_INTEROP_PROVISION_SIGNER=dev; stored dc2-dev; }
# signed tariffs
want ac2-tariff   && $A ac2-tariff $C/ac2-plain.yaml 2 ac V2G_INTEROP_TARIFF_SIGNER=$T/mo-sub2.p12:123456
want ac20-tariff  && $A ac20-tariff $C/ac20-plain.yaml 20 ac V2G_INTEROP_TARIFF_SIGNER=$T/tariff521.p12:123456
echo "=== ARMS DONE $(date -Is)"
