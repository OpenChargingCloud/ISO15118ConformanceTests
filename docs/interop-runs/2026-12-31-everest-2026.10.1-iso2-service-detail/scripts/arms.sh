#!/usr/bin/env bash
# The arms of this run, one after another: they share the broker, the SDP port and the contract store.
#   arms.sh [arm ...]     no argument = all
# Credentials, configs and the two drivers are those of ../../2026-12-31-everest-2026.10.1-iso2-install-by-contract:
# run its setup.sh first.
set -eu
E=/home/ahzf/everest
I=$(cd "$(dirname "$0")/../../2026-12-31-everest-2026.10.1-iso2-install-by-contract/scripts" && pwd)
P=$E/dist-26101/etc/everest/certs
C=$E/configs-26101-i2
T=$E/run/26101-i2/tls
S=$E/run/26101-i2/store
export SDPSEC=00

# the contract a car already has: theirs, so their stations take it
cat "$P/ca/mo/MO_SUB_CA2.pem" "$P/ca/mo/MO_SUB_CA1.pem" > "$T/subs.pem"
openssl pkcs12 -export -out "$T/mo.p12" -inkey "$P/client/mo/MO_LEAF.key" -passin "file:$P/client/mo/MO_LEAF_PASSWORD.txt" \
  -in "$P/client/mo/MO_LEAF.pem" -certfile "$T/subs.pem" -passout pass:123456
rm "$T/subs.pem"
EMAID=$(openssl x509 -in "$P/client/mo/MO_LEAF.pem" -noout -subject -nameopt multiline | sed -n 's/^ *commonName *= //p')
echo "the contract a car already has: $EMAID"

set +e
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$P/ca/v2g/V2G_ROOT_CA.pem"
INSTALL="V2G_INTEROP_PROVISION=install V2G_INTEROP_PROVISION_CERT=$T/oem.p12 V2G_INTEROP_PROVISION_PASS=123456"
UPDATE="V2G_INTEROP_PROVISION=update V2G_INTEROP_PROVISION_CERT=$T/mo.p12 V2G_INTEROP_PROVISION_PASS=123456 V2G_INTEROP_PROVISION_EMAID=$EMAID"
HAS="V2G_INTEROP_CONTRACT_CERT=$T/mo.p12 V2G_INTEROP_CONTRACT_PASS=123456"
ISSUER="V2G_INTEROP_PROVISION_ISSUER=$T/mo-ca.p12:123456"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# our car without a contract
want sd-install-d20 && BACKEND=1 bash $I/fwd-i2.sh sd-install-d20 $C/dc2-both-d20.yaml $TLS $INSTALL $ISSUER
want sd-install-v2g && BACKEND=1 bash $I/fwd-i2.sh sd-install-v2g $C/dc2-both-v2g.yaml $TLS $INSTALL $ISSUER
# our car with one, asking for its renewal: Evse15118D20 names both parameter sets, EvseV2G only the installation
want sd-update-d20  && BACKEND=1 bash $I/fwd-i2.sh sd-update-d20  $C/dc2-both-d20.yaml $TLS $UPDATE $HAS $ISSUER
want sd-update-v2g  && BACKEND=1 bash $I/fwd-i2.sh sd-update-v2g  $C/dc2-both-v2g.yaml $TLS $UPDATE $HAS $ISSUER
# their car at our station, whose rule changed as well
want sd-rev-install && { rm -rf "$S"; bash $I/rev-i2.sh sd-rev-install $C/car-install.yaml 2 dc \
  V2G_INTEROP_TLS_SERVER=$T/secc.p12:123456 V2G_INTEROP_PROVISION_SIGNER=$T/cps.p12:123456; }
echo "=== ARMS DONE $(date -Is)"
