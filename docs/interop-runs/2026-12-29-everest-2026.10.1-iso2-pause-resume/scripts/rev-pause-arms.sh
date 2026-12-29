#!/usr/bin/env bash
# The reverse arms, one manager start each.   rev-pause-arms.sh [arm ...]   (no argument = all)
set -u
E=/home/ahzf/everest
HERE=$(cd "$(dirname "$0")" && pwd)
bash "$HERE/rev-setup.sh"
C=$E/configs-26101-pause
T=$E/run/26101-pause-tls
A="bash $HERE/rev-pause.sh"
TLS="V2G_INTEROP_TLS_SERVER=$T/secc.p12:123456 V2G_INTEROP_PROVISION_SIGNER=$T/cps.p12:123456"
WANTED=" $* "
want() { [ "$WANTED" = "  " ] || [[ "$WANTED" == *" $1 "* ]]; }
want rev-ac        && $A rev-ac $C/rev-ac.yaml ac
want rev-dc        && $A rev-dc $C/rev-dc.yaml dc
want rev-pnc       && { rm -rf "$T/store"; $A rev-pnc $C/rev-pnc.yaml dc $TLS; }
# the control: our station has forgotten the session
want rev-forget    && $A rev-forget $C/rev-dc.yaml dc V2G_INTEROP_PAUSE=forget
echo "=== ARMS DONE $(date -Is)"
