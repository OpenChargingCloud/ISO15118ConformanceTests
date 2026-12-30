#!/usr/bin/env bash
# Our car at their 2026.10.1 station with a clock of its own that is wrong, and with one that was never set.
#   arms.sh [arm ...]     no argument = all, under a minute each
# Needs ../../2026-12-30-everest-2026.10.1-iso20-cert-install/scripts/setup.sh once.
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
CI=$HERE/../../2026-12-30-everest-2026.10.1-iso20-cert-install/scripts
C=$E/configs-26101-ci20/dc20-certinst.yaml
export SDPSEC=00 PROTO=20 MODE=dc
TLS="V2G_INTEROP_TLS=1 V2G_INTEROP_TLS_TRUST=$E/dist-26101/etc/everest/certs/ca/v2g/V2G_ROOT_CA.pem V2G_INTEROP_TLS_CLIENT=$E/run/26101-ci20/tls/vehicle.p12:123456"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

want clock-right && bash $CI/fwd-ci.sh clock-right $C $TLS
want clock-ahead && bash $CI/fwd-ci.sh clock-ahead $C $TLS V2G_INTEROP_CAR_CLOCK=86400
want clock-behind && bash $CI/fwd-ci.sh clock-behind $C $TLS V2G_INTEROP_CAR_CLOCK=-31536000
want clock-unset && bash $CI/fwd-ci.sh clock-unset $C $TLS V2G_INTEROP_CAR_CLOCK=unset
echo "=== ARMS DONE $(date -Is)"
