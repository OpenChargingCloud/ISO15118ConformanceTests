#!/usr/bin/env bash
# Everything the arms of this run need, in one directory of its own: a fresh Josev test PKI, the PKCS#12
# files made from it, two tariff signers, a stranger, the car configurations and both of our programs.
#
#   setup.sh [path-to-josev-clone]        (default: ~/josev-src)      RUN=/tmp/josev-rerun
#
# The clone is only read. Its own certificates run out after two and three months (SECC and CPS leaf), so
# they are made anew with its create_certs.sh, in a copy.
set -euo pipefail
here="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"; repo="$(cd "$here/../../../.." && pwd)"
josev="${1:-$HOME/josev-src}"; run="${RUN:-/tmp/josev-rerun}"; pw=12345
mkdir -p "$run/logs"; rm -rf "$run/pki"; cp -r "$josev/iso15118/shared/pki" "$run/pki"
( cd "$run/pki" && ./create_certs.sh -v iso-2 ) > "$run/logs/create_certs.log" 2>&1
certs="$run/pki/iso15118_2/certs"; keys="$run/pki/iso15118_2/private_keys"

cat "$certs/cpoSubCA2Cert.pem" "$certs/cpoSubCA1Cert.pem" > "$run/cpo.pem"
cat "$certs/cpsSubCA2Cert.pem" "$certs/cpsSubCA1Cert.pem" > "$run/cps.pem"
for x in "seccLeaf cpo secc" "cpsLeaf cps cps"; do set -- $x
  openssl pkcs12 -export -legacy -inkey "$keys/$1.key" -passin "pass:$pw" -in "$certs/$1Cert.pem" \
          -certfile "$run/$2.pem" -passout "pass:$pw" -out "$run/$3.p12"
done
openssl pkcs12 -export -legacy -nokeys -in "$certs/moSubCA2Cert.pem" -passout "pass:$pw" -out "$run/mo-subca2.p12"

for x in "tariff2 prime256v1 sha256" "tariff20 secp521r1 sha512" "stranger prime256v1 sha256"; do set -- $x
  openssl req -x509 -newkey ec -pkeyopt "ec_paramgen_curve:$2" "-$3" -nodes -days 30 -subj "/CN=$1" \
          -keyout "$run/$1.key" -out "$run/$1.pem" 2>/dev/null
  openssl pkcs12 -export -inkey "$run/$1.key" -in "$run/$1.pem" -passout "pass:$pw" -out "$run/$1.p12"
done

examples="$josev/iso15118/shared/examples/evcc"
sed 's/"isCertInstallNeeded": false/"isCertInstallNeeded": true/' "$examples/iso15118_2/evcc_config_pnc_ac.json" > "$run/ac2-certinstall.json"
sed 's/"isCertInstallNeeded": false/"isCertInstallNeeded": true/' "$examples/iso15118_20/evcc_config_dc.json"    > "$run/dc20-certinstall.json"
cp "$examples/iso15118_2/evcc_config_eim_ac.json" "$run/ac2.json"
cp "$examples/iso15118_20/evcc_config_ac.json"    "$run/ac20.json"

# Off a Windows drive our programs take more than the two seconds their car waits for the first answer.
stack="$repo/libs/EVSimulatorApp/libs/WWCP_ISO15118"
rm -rf "$run/station" "$run/secc" "$run/evcc"
cp -r "$here/station/bin/Release/net11.0"              "$run/station"
cp -r "$stack/WWCP_ISO15118_SECC/bin/Release/net11.0"  "$run/secc"
cp -r "$stack/WWCP_ISO15118_EVCC/bin/Release/net11.0"  "$run/evcc"
openssl verify -CAfile "$certs/v2gRootCACert.pem" -untrusted "$run/cps.pem" "$certs/cpsLeafCert.pem"
