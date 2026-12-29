#!/usr/bin/env bash
# The arms of this run, one manager start each.   arms-26101.sh [arm ...]   (no argument = all)
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
C=$E/configs-26101
P=$E/dist-26101/etc/everest/certs
F="bash $HERE/fwd-26101.sh"
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$P/ca/v2g/V2G_ROOT_CA.pem"
PNC="V2G_INTEROP_CONTRACT_CERT=$P/client/mo/MO_CERT_CHAIN.p12 V2G_INTEROP_CONTRACT_PASS=123456"
PROV="V2G_INTEROP_PROVISION_PARAMSET=1 V2G_INTEROP_PROVISION_CERT=$P/client/mo/MO_CERT_CHAIN.p12 V2G_INTEROP_PROVISION_PASS=123456 V2G_INTEROP_PROVISION_EMAID=UKSWI123456791A"
BATTERY="V2G_INTEROP_BATTERY=kwh=60,soc=20,target=70,power=0,loops=200 V2G_INTEROP_CHARGE_INTERVAL=1000"

WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# EIM over plain TCP, each with the deprecated module on the same build as the control
want ac2          && MODE=ac SESSIONS=2 $F ac2 $C/ac2-d20.yaml
want ac2-v2g      && MODE=ac $F ac2-v2g $C/ac2-v2g.yaml
# the same with the car in state C before the session starts
want ac2-early    && MODE=ac CAR=early $F ac2-early $C/ac2-d20.yaml
want ac2-early-v2g && MODE=ac CAR=early $F ac2-early-v2g $C/ac2-v2g.yaml
want dc2-early    && CAR=early $F dc2-early $C/dc2-d20.yaml
want dc2-early-v2g && CAR=early $F dc2-early-v2g $C/dc2-v2g.yaml
want dc2          && SESSIONS=2 $F dc2 $C/dc2-d20.yaml
want dc2-v2g      && $F dc2-v2g $C/dc2-v2g.yaml
want dc2-charge   && $F dc2-charge $C/dc2-d20.yaml $BATTERY
# EIM over TLS 1.2
want ac2-tls      && MODE=ac SDPSEC=00 $F ac2-tls $C/ac2-d20.yaml $TLS
want dc2-tls      && SDPSEC=00 $F dc2-tls $C/dc2-d20.yaml $TLS
want dc2-tlsonly  && SDPSEC=00 $F dc2-tlsonly $C/dc2-d20-tlsonly.yaml $TLS
# one module offering both generations
want both-2       && $F both-2 $C/dc-d20-both.yaml
want both-20      && PROTO=20 $F both-20 $C/dc-d20-both.yaml
want both-2first  && PROTO=both $F both-2first $C/dc-d20-both.yaml V2G_INTEROP_SAP_FIRST=2
want both-2tls    && SDPSEC=00 $F both-2tls $C/dc-d20-both.yaml $TLS
# a car offering both over TLS, -20 first: which TLS version, and which protocol on it
want both-tls     && SDPSEC=00 PROTO=both $F both-tls $C/dc-d20-both.yaml $TLS
# Plug & Charge over TLS 1.2
want pnc2         && SDPSEC=00 SESSIONS=2 $F pnc2 $C/dc2-pnc-d20.yaml $TLS $PNC
want pnc2-v2g     && SDPSEC=00 $F pnc2-v2g $C/dc2-pnc-v2g.yaml $TLS $PNC
want pnc2-val     && SDPSEC=00 VALIDATOR="--status Accepted" $F pnc2-val $C/dc2-pnc-d20.yaml $TLS $PNC
want pnc2-revoked && SDPSEC=00 VALIDATOR="--status Invalid --certificate-status CertificateRevoked" $F pnc2-revoked $C/dc2-pnc-d20.yaml $TLS $PNC
want pnc2-charge  && SDPSEC=00 $F pnc2-charge $C/dc2-pnc-d20.yaml $TLS $PNC $BATTERY
# the open EvseV2G reports, asked of the successor
want sid-zero     && $F sid-zero $C/dc2-d20.yaml V2G_INTEROP_SESSIONID=zero
want sid-wrong    && $F sid-wrong $C/dc2-d20.yaml V2G_INTEROP_SESSIONID=0123456789abcdef
want sid-zero-v2g && $F sid-zero-v2g $C/dc2-v2g.yaml V2G_INTEROP_SESSIONID=zero
want reneg        && SESSIONS=2 $F reneg $C/dc2-d20.yaml V2G_INTEROP_RENEGOTIATE=1
want reneg-v2g    && SESSIONS=2 $F reneg-v2g $C/dc2-v2g.yaml V2G_INTEROP_RENEGOTIATE=1
# the same with a car that takes 500 ms per request, once through state B and once held in C
want reneg-slow     && RELAY=500 SESSIONS=2 $F reneg-slow $C/dc2-d20.yaml V2G_INTEROP_RENEGOTIATE=1
want reneg-slow-v2g && RELAY=500 SESSIONS=2 $F reneg-slow-v2g $C/dc2-v2g.yaml V2G_INTEROP_RENEGOTIATE=1
want reneg-stay     && RELAY=500 RENEG_CP=stay SESSIONS=2 $F reneg-stay $C/dc2-d20.yaml V2G_INTEROP_RENEGOTIATE=1
want reneg-stay-v2g && RELAY=500 RENEG_CP=stay SESSIONS=2 $F reneg-stay-v2g $C/dc2-v2g.yaml V2G_INTEROP_RENEGOTIATE=1
want receipt      && SDPSEC=00 SESSIONS=2 $F receipt $C/dc2-pnc-d20-receipt.yaml $TLS $PNC
want receipt-bad  && SDPSEC=00 $F receipt-bad $C/dc2-pnc-d20-receipt.yaml $TLS $PNC V2G_INTEROP_RECEIPT_TAMPER=1
want receipt-bad-v2g && SDPSEC=00 $F receipt-bad-v2g $C/dc2-pnc-v2g-receipt.yaml $TLS $PNC V2G_INTEROP_RECEIPT_TAMPER=1
want certupd      && SDPSEC=00 $F certupd $C/dc2-pnc-d20.yaml $TLS $PNC $PROV V2G_INTEROP_PROVISION=update
want certupd-v2g  && SDPSEC=00 $F certupd-v2g $C/dc2-pnc-v2g.yaml $TLS $PNC $PROV V2G_INTEROP_PROVISION=update
want reject2      && $F reject2 $C/dc2-d20-reject.yaml V2G_INTEROP_ONGOING=120
want reject20     && PROTO=20 $F reject20 $C/dc20-d20-reject.yaml V2G_INTEROP_ONGOING=120
echo "=== ARMS DONE $(date -Is)"
