#!/usr/bin/env bash
# The arms of this run, one after the other: they share a port and an SDP responder.   setup.sh comes first.
#   run-all.sh [install2|tariffs|install20|forward]...      (default: all four)
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; export RUN="${RUN:-/tmp/josev-rerun}"; logs="$RUN/logs"
image="${JOSEV_IMAGE:-josev-src-secc:latest}"; pki=iso15118/shared/pki/iso15118_2; pw=12345
tls="--tls --server-cert $RUN/secc.p12 --server-cert-pass $pw"
for part in "${@:-install2 tariffs install20 forward}"; do for arm in $part; do case $arm in
  install2)
    export CPS_P12="$RUN/cps.p12"
    SIGN=standard "$here/reverse.sh" iso2-install       ac2-certinstall.json "$RUN/station/station.dll" --protocol 2 --mode ac $tls
    SIGN=older    "$here/reverse.sh" iso2-install-older ac2-certinstall.json "$RUN/station/station.dll" --protocol 2 --mode ac $tls ;;
  tariffs)
    "$here/reverse.sh" iso2-tariff  ac2.json  "$RUN/secc/WWCP_ISO15118_SECC.dll" --protocol 2  --mode ac --tariff-cert "$RUN/tariff2.p12"  --tariff-cert-pass $pw
    "$here/reverse.sh" iso20-tariff ac20.json "$RUN/secc/WWCP_ISO15118_SECC.dll" --protocol 20 --mode ac --tariff-cert "$RUN/tariff20.p12" --tariff-cert-pass $pw ;;
  install20)
    "$here/reverse.sh" iso20-install dc20-certinstall.json "$RUN/secc/WWCP_ISO15118_SECC.dll" --protocol 20 --mode dc ;;
  forward)
    docker run -d --rm --name jr-redis --network host redis:6.2.6-alpine >/dev/null
    docker run -d --name jr-secc --network host -e NETWORK_INTERFACE=eth0 -e SECC_ENFORCE_TLS=False -e REDIS_HOST=localhost -e REDIS_PORT=6379 \
      -e LOG_LEVEL=INFO -v "$RUN/pki/iso15118_2:/venv/lib/python3.10/site-packages/$pki:ro" -v "$RUN/pki/iso15118_2:/usr/src/app/$pki:ro" "$image" >/dev/null
    sleep 8
    for key in mo-subca2 stranger; do
      timeout 40 dotnet "$RUN/evcc/WWCP_ISO15118_EVCC.dll" --sdp --interface eth0 --protocol 2 --mode ac \
        --tariff-cert "$RUN/$key.p12" --tariff-cert-pass $pw > "$logs/forward-$key.evcc.log" 2>&1
      echo "=== forward-$key"; grep -E 'Tariff|✓|✗' "$logs/forward-$key.evcc.log" | sed 's/^/  ours   /'; sleep 6
    done
    docker logs jr-secc > "$logs/forward.secc.log" 2>&1; docker rm -f jr-secc jr-redis >/dev/null 2>&1 ;;
esac; done; done
