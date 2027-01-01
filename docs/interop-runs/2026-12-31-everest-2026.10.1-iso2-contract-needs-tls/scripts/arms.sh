#!/usr/bin/env bash
# The arms of this run, one after another: they share the broker, the SDP port and the contract store.
#   arms.sh [arm ...]     no argument = all
#   BEFORE=<tree>  a build of this repository from before the rule, for the arm rev-plain-before
# Credentials, configs and the forward driver are those of ../../2026-12-31-everest-2026.10.1-iso2-install-by-contract:
# run its setup.sh first.
set -eu
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
I=$(cd "$HERE/../../2026-12-31-everest-2026.10.1-iso2-install-by-contract/scripts" && pwd)
P=$E/dist-26101/etc/everest/certs
C=$E/configs-26101-i2
T=$E/run/26101-i2/tls
S=$E/run/26101-i2/store
BEFORE=${BEFORE:-/home/ahzf/i15118-ci20-before}

# the contract our car has: theirs, so their stations take it
cat "$P/ca/mo/MO_SUB_CA2.pem" "$P/ca/mo/MO_SUB_CA1.pem" > "$T/subs.pem"
openssl pkcs12 -export -out "$T/mo.p12" -inkey "$P/client/mo/MO_LEAF.key" -passin "file:$P/client/mo/MO_LEAF_PASSWORD.txt" \
  -in "$P/client/mo/MO_LEAF.pem" -certfile "$T/subs.pem" -passout pass:123456
rm "$T/subs.pem"

# their car with the contract it installed, on plain TCP: as they ship it, and told to pay by contract all the same
sed 's/^\( *\)tls: require/\1tls: "off"/' "$C/car-stored.yaml" > "$C/car-plain.yaml"
sed 's/^\( *\)tls: "off"/&\n\1allow_pnc_without_tls: true/' "$C/car-plain.yaml" > "$C/car-insists.yaml"
grep -c 'allow_pnc_without_tls: true' "$C/car-insists.yaml"

set +e
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$P/ca/v2g/V2G_ROOT_CA.pem"
HAS="V2G_INTEROP_CONTRACT_CERT=$T/mo.p12 V2G_INTEROP_CONTRACT_PASS=123456"
SECC="V2G_INTEROP_TLS_SERVER=$T/secc.p12:123456"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# our car with a contract at their stations, which take both: over plain TCP, then over TLS
for st in d20 v2g; do
  want tls-plain-$st && SDPSEC=10 bash $I/fwd-i2.sh tls-plain-$st $C/dc2-both-$st.yaml $HAS
  want tls-tls-$st   && SDPSEC=00 bash $I/fwd-i2.sh tls-tls-$st   $C/dc2-both-$st.yaml $TLS $HAS
done
# their car at our station: it installs a contract over TLS, and pays with it there
want tls-rev-install && { rm -rf "$S"; bash $HERE/rev-tls.sh tls-rev-install $C/car-install.yaml 2 dc $SECC V2G_INTEROP_PROVISION_SIGNER=$T/cps.p12:123456; }
want tls-rev-tls     && bash $HERE/rev-tls.sh tls-rev-tls $C/car-stored.yaml 2 dc $SECC
# the same car on plain TCP: as shipped, then insisting on the contract, at our station before and after the rule
want tls-rev-plain         && bash $HERE/rev-tls.sh tls-rev-plain $C/car-plain.yaml 2 dc
want tls-rev-insist-before && OURS=$BEFORE bash $HERE/rev-tls.sh tls-rev-insist-before $C/car-insists.yaml 2 dc
want tls-rev-insist        && bash $HERE/rev-tls.sh tls-rev-insist $C/car-insists.yaml 2 dc
echo "=== ARMS DONE $(date -Is)"
