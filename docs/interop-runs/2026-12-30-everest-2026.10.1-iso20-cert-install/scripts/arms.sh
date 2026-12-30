#!/usr/bin/env bash
# The arms of this run: our car asks for a -20 contract at their Evse15118D20, our service issues it.
#   arms.sh [arm ...]     no argument = all
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
C=$E/configs-26101-ci20/dc20-certinst.yaml
T=$E/run/26101-ci20/tls
F="bash $HERE/fwd-ci.sh"
export SDPSEC=00 PROTO=20 MODE=dc
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$E/dist-26101/etc/everest/certs/ca/v2g/V2G_ROOT_CA.pem V2G_INTEROP_TLS_CLIENT=$T/vehicle.p12:123456"
INSTALL="V2G_INTEROP_PROVISION=install V2G_INTEROP_PROVISION_CERT=$T/oem521.p12 V2G_INTEROP_PROVISION_PASS=123456"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# without asking for a contract: does the session run on this config at all
want eim       && $F eim $C $TLS
# the contract arrives as fast as our service can make it, and after five seconds
want install   && BACKEND=1 $F install $C $TLS $INSTALL
want slow      && BACKEND=1 DELAY=5 $F slow $C $TLS $INSTALL
# the backend refuses, and the backend never answers
want refused   && BACKEND=1 STATUS=Failed $F refused $C $TLS $INSTALL
want silent    && BACKEND=1 STATUS=silent $F silent $C $TLS $INSTALL
# signed with another key: does their station look at the signature
want wrong-key && BACKEND=1 $F wrong-key $C $TLS $INSTALL V2G_INTEROP_PROVISION_WRONG_KEY=1
echo "=== ARMS DONE $(date -Is)"
