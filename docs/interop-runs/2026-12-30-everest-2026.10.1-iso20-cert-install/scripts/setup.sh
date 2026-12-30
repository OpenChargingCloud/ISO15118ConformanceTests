#!/usr/bin/env bash
# Credentials and station configs for this run; nothing of theirs is modified.
#   setup.sh        writes ~/everest/run/26101-ci20/tls and ~/everest/configs-26101-ci20
# -20 wraps the new contract key for a P-521 OEM key, and their test PKI is P-256 throughout, so the OEM
# hierarchy is made here. The station checks its validity and the car's signature, not where it comes from.
set -eu
E=/home/ahzf/everest
P=$E/dist-26101/etc/everest/certs
T=$E/run/26101-ci20/tls
C=$E/configs-26101-ci20
rm -rf "$T"; mkdir -p "$T" "$C"; cd "$T"

key()  { openssl ecparam -name secp521r1 -genkey -noout -out "$1.key"; }
sign() { # <name> <issuer> <subject> <extensions>
  openssl req -new -key "$1.key" -sha512 -subj "$3" -out "$1.csr"
  openssl x509 -req -in "$1.csr" -CA "$2.pem" -CAkey "$2.key" -CAcreateserial -sha512 -days 20 -extfile <(printf "$4") -out "$1.pem" 2>/dev/null
}
CA="keyUsage=critical,keyCertSign,cRLSign\nsubjectKeyIdentifier=hash\nauthorityKeyIdentifier=keyid\n"
for k in root sub1 sub2 leaf other; do key $k; done
openssl req -new -x509 -key root.key -sha512 -days 30 -subj "/CN=OEM521 Root (this run)" -out root.pem
sign sub1 root "/CN=OEM521 Sub-CA1 (this run)" "basicConstraints=critical,CA:TRUE,pathlen:1\n$CA"
sign sub2 sub1 "/CN=OEM521 Sub-CA2 (this run)" "basicConstraints=critical,CA:TRUE,pathlen:0\n$CA"
sign leaf sub2 "/CN=WMIV1234567890ABCDEX" "basicConstraints=critical,CA:FALSE\nkeyUsage=critical,digitalSignature,keyAgreement\nsubjectKeyIdentifier=hash\nauthorityKeyIdentifier=keyid\n"
openssl verify -CAfile root.pem -untrusted <(cat sub2.pem sub1.pem) leaf.pem
cat sub2.pem sub1.pem > subs.pem
openssl pkcs12 -export -inkey leaf.key -in leaf.pem -certfile subs.pem -passout pass:123456 -out oem521.p12
rm -f *.csr *.srl root.key sub1.key sub2.key leaf.key other.key

# the car's own TLS certificate, from their PKI
cat "$P/ca/vehicle/VEHICLE_SUB_CA2.pem" "$P/ca/vehicle/VEHICLE_SUB_CA1.pem" > vsubs.pem
openssl pkcs12 -export -out vehicle.p12 -inkey "$P/client/vehicle/VEHICLE_LEAF.key" \
  -passin "file:$P/client/vehicle/VEHICLE_LEAF_PASSWORD.txt" -in "$P/client/vehicle/VEHICLE_LEAF.pem" -certfile vsubs.pem -passout pass:123456
rm vsubs.pem

# One module offering -20 over TLS 1.3, both payment options, and the certificate installation.
# connector_id 2 keeps their dummy token provider from authorizing the session at the plug-in: EvseManager then
# offers neither the contract nor the installation any more. fwd-ci.sh authorizes when the station asks.
sed -e 's/^\( *\)supported_ISO15118_2: true/\1supported_ISO15118_2: false/' \
    -e 's/^\( *\)enforce_tls_1_3: false/\1enforce_tls_1_3: true/' \
    -e 's/^\( *\)tls_negotiation_strategy: .*/\1tls_negotiation_strategy: ENFORCE_TLS/' \
    -e 's/^\( *\)token: TOKEN1/&\n\1connector_id: 2/' \
    -e 's/^\( *\)charge_mode: DC/&\n\1payment_enable_contract: true\n\1contract_certificate_installation_enabled: true/' \
    "$E/configs-26101/dc-d20-both.yaml" > "$C/dc20-certinst.yaml"
sed 's/contract_certificate_installation_enabled: true/contract_certificate_installation_enabled: false/' "$C/dc20-certinst.yaml" > "$C/dc20-nocertinst.yaml"
diff "$E/configs-26101/dc-d20-both.yaml" "$C/dc20-certinst.yaml" || true
ls "$T"
