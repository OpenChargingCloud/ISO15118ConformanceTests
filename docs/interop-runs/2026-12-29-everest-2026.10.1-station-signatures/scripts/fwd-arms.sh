#!/usr/bin/env bash
# The forward arms of this run: our car gets its contract from our service through their station.
#   fwd-arms.sh [arm ...]     no argument = all
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
C=$E/configs-26101
P=$E/dist-26101/etc/everest/certs
T=$E/run/26101-sign/tls
F="bash $HERE/fwd-sign.sh"
export SDPSEC=00
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$P/ca/v2g/V2G_ROOT_CA.pem"
PNC="V2G_INTEROP_CONTRACT_CERT=$P/client/mo/MO_CERT_CHAIN.p12 V2G_INTEROP_CONTRACT_PASS=123456"
INSTALL="V2G_INTEROP_PROVISION=install V2G_INTEROP_PROVISION_CERT=$T/oem.p12 V2G_INTEROP_PROVISION_PASS=123456"
# an update is wrapped for the contract it replaces; Evse15118D20 offers parameter set 2 for it, EvseV2G does not
UPDATE="V2G_INTEROP_PROVISION=update V2G_INTEROP_PROVISION_CERT=$P/client/mo/MO_CERT_CHAIN.p12 V2G_INTEROP_PROVISION_PASS=123456 V2G_INTEROP_PROVISION_EMAID=UKSWI123456791A"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

want install-d20 && BACKEND=1 $F install-d20 $C/dc2-pnc-d20.yaml $TLS $PNC $INSTALL
want update-d20  && BACKEND=1 $F update-d20  $C/dc2-pnc-d20.yaml $TLS $PNC $UPDATE
want install-v2g && BACKEND=1 $F install-v2g $C/dc2-pnc-v2g.yaml $TLS $PNC $INSTALL
# Plug & Charge with a contract the car has already, on the new stack
want pnc-d20     && $F pnc-d20 $C/dc2-pnc-d20.yaml $TLS $PNC
echo "=== ARMS DONE $(date -Is)"
