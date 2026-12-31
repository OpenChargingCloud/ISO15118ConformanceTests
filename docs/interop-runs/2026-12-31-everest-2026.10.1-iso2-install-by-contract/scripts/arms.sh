#!/usr/bin/env bash
# The arms of this run, one after another: they share the broker, the SDP port and the contract store.
#   arms.sh [arm ...]     no argument = all
#   OLD=<dll>  the test assembly of a build from before the correction, for the arm "before"
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
C=$E/configs-26101-i2
T=$E/run/26101-i2/tls
S=$E/run/26101-i2/store
F="bash $HERE/fwd-i2.sh"
R="bash $HERE/rev-i2.sh"
OLD=${OLD:-/home/ahzf/wsl-artifacts-d20/bin/ISO15118ConformanceTests.Simulation/release/ISO15118ConformanceTests.Simulation.dll}
export SDPSEC=00
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$E/dist-26101/etc/everest/certs/ca/v2g/V2G_ROOT_CA.pem"
INSTALL="V2G_INTEROP_PROVISION=install V2G_INTEROP_PROVISION_CERT=$T/oem.p12 V2G_INTEROP_PROVISION_PASS=123456"
ISSUER="V2G_INTEROP_PROVISION_ISSUER=$T/mo-ca.p12:123456"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# our car, which has no contract; their stations offer both payment options
want before      && BACKEND=1 OURS=$OLD $F before      $C/dc2-both-d20.yaml $TLS $INSTALL
want install-d20 && BACKEND=1 $F install-d20 $C/dc2-both-d20.yaml $TLS $INSTALL $ISSUER
want install-v2g && BACKEND=1 $F install-v2g $C/dc2-both-v2g.yaml $TLS $INSTALL $ISSUER
# the same with a contract of no operator they know: does their station look at what was just installed
want self-signed && BACKEND=1 $F self-signed $C/dc2-both-d20.yaml $TLS $INSTALL
# a station that takes contracts and issues none: nothing to ask for, the car pays externally
want noissue     && $F noissue $C/dc2-noissue-d20.yaml $TLS $INSTALL
# their car at our station, whose rule this run also changed: first without a contract, then with the one it got
SECC="V2G_INTEROP_TLS_SERVER=$T/secc.p12:123456 V2G_INTEROP_PROVISION_SIGNER=$T/cps.p12:123456"
want rev-install && { rm -rf "$S"; $R rev-install $C/car-install.yaml 2 dc $SECC; }
want rev-stored  && $R rev-stored $C/car-stored.yaml 2 dc $SECC
echo "=== ARMS DONE $(date -Is)"
