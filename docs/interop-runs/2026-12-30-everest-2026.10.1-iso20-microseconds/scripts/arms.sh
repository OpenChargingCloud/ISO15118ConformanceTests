#!/usr/bin/env bash
# The arms of this run, one after another: they share the broker and the SDP port.
#   arms.sh [arm ...]     no argument = all, about five minutes
# Needs ../../2026-12-30-everest-2026.10.1-iso20-cert-install/scripts/setup.sh once, for eim and install.
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
RUNS=$HERE/../..
CI=$RUNS/2026-12-30-everest-2026.10.1-iso20-cert-install/scripts
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }

# our car at the station that stamps microseconds
want eim     && bash $CI/arms.sh eim
want install && bash $CI/arms.sh install
# our car at the station that stamps seconds, plain TCP
want d20-2602 && STATION=dist TOKEN=plugin PROTO=20 MODE=dc SDPSEC=10 bash $CI/fwd-ci.sh d20-2602 $E/configs-ours/config-d20-ours.yaml
# their car at our station
want dc20 && bash $HERE/rev-us.sh dc20 $RUNS/2026-11-06-everest-ev15118/config-dc20-reverse-ev15118.yaml 20 dc
want ac20 && bash $HERE/rev-us.sh ac20 $RUNS/2026-11-06-everest-ev15118/config-ac20-reverse-ev15118.yaml 20 ac
echo "=== ARMS DONE $(date -Is)"
