#!/usr/bin/env bash
# The forward arms, one manager start each.   fwd-pause-arms.sh [arm ...]   (no argument = all)
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
C=$E/configs-26101
P=$E/dist-26101/etc/everest/certs
F="bash $HERE/fwd-pause.sh"
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$P/ca/v2g/V2G_ROOT_CA.pem"
PNC="V2G_INTEROP_CONTRACT_CERT=$P/client/mo/MO_CERT_CHAIN.p12 V2G_INTEROP_CONTRACT_PASS=123456"
# EIM and Contract both on offer; the configs of the earlier run have one of them each
O=$E/configs-26101-pause; mkdir -p $O
for s in d20 v2g; do sed 's/payment_enable_eim: false/payment_enable_eim: true/' $C/dc2-pnc-$s.yaml > $O/dc2-both-$s.yaml; done
NOPNC="V2G_INTEROP_CONTRACT_CERT="
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

for s in d20 v2g; do
  # pause, wake with a toggle, resume
  want ac-$s        && MODE=ac $F ac-$s $C/ac2-$s.yaml
  want dc-$s        && $F dc-$s $C/dc2-$s.yaml
  want pnc-$s       && SDPSEC=00 $F pnc-$s $C/dc2-pnc-$s.yaml $TLS $PNC
  # the car just comes back, without a toggle
  want direct-$s    && WAKE=direct $F direct-$s $C/dc2-$s.yaml
  # controls: an id the station never gave, a session that was ended, a car that was unplugged
  want wrongid-$s   && ID=0123456789ABCDEF $F wrongid-$s $C/dc2-$s.yaml
  want ended-$s     && FIRST=terminate WAKE=replug $F ended-$s $C/dc2-$s.yaml
  want replug-$s    && WAKE=replug $F replug-$s $C/dc2-$s.yaml
  # EIM first, and a contract in the car when it comes back: which options does the station offer
  want eim-pnc-$s   && TOKEN=once SDPSEC=00 SECOND="$PNC" $F eim-pnc-$s $O/dc2-both-$s.yaml $TLS
  # the other way round: Contract first, no contract in the car when it comes back
  want pnc-eim-$s   && TOKEN=1 SDPSEC=00 SECOND="$NOPNC" $F pnc-eim-$s $O/dc2-both-$s.yaml $TLS $PNC
  # a contract session, resumed over plain TCP, where there is no contract
  want pnc-plain-$s && TOKEN=1 SDPSEC=00 SECSEC=10 SECOND="V2G_INTEROP_TLS=0 $NOPNC" $F pnc-plain-$s $O/dc2-both-$s.yaml $TLS $PNC
  # a contract car pauses and leaves; then twice a car that has never been here and pays by EIM
  want next-$s      && TOKEN=1 THIRD=1 WAKE=replug ID=zero SDPSEC=00 SECOND="$NOPNC" $F next-$s $O/dc2-both-$s.yaml $TLS $PNC
  want nextplain-$s && TOKEN=1 THIRD=1 WAKE=replug ID=zero SDPSEC=00 SECSEC=10 SECOND="V2G_INTEROP_TLS=0 $NOPNC" $F nextplain-$s $O/dc2-both-$s.yaml $TLS $PNC
  # its control: the contract car ends its session before it leaves
  want nextok-$s    && TOKEN=1 FIRST=terminate WAKE=replug ID=zero SDPSEC=00 SECOND="$NOPNC" $F nextok-$s $O/dc2-both-$s.yaml $TLS $PNC
  # longer than any timer of the first session
  want long-$s      && GAP=90 $F long-$s $C/dc2-$s.yaml
done
echo "=== ARMS DONE $(date -Is)"
