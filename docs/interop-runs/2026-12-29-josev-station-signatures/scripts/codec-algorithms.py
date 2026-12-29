"""Which algorithms Josev's EXI codec writes into a SignedInfo, for those it is given. Needs no session:

docker run --rm -v "$PWD/codec-algorithms.py:/run/x.py:ro" --entrypoint /venv/bin/python josev-src-secc:latest /run/x.py
"""
import json

from iso15118.shared.exificient_exi_codec import ExificientEXICodec

codec, xmldsig = ExificientEXICodec(), "http://www.w3.org/2000/09/xmldsig#"
exi = "http://www.w3.org/TR/canonical-exi/"
ecdsa, sha = "http://www.w3.org/2001/04/xmldsig-more#ecdsa-", "http://www.w3.org/2001/04/xmlenc#"

for method, digest in ((ecdsa + "sha256", sha + "sha256"), (ecdsa + "sha512", sha + "sha512"), ("urn:a", "urn:b")):
    octets = codec.encode(json.dumps({"SignedInfo": {
        "CanonicalizationMethod": {"Algorithm": exi},
        "SignatureMethod": {"Algorithm": method},
        "Reference": [{"URI": "#a", "Transforms": {"Transform": [{"Algorithm": exi}]},
                       "DigestMethod": {"Algorithm": digest}, "DigestValue": "AAAA"}]}}), xmldsig)
    back = json.loads(codec.decode(octets, xmldsig))["SignedInfo"]
    print(f"given {method.split('#')[-1]:13} {digest.split('#')[-1]:7} written "
          f"{back['SignatureMethod']['Algorithm'].split('#')[-1]:13} {back['Reference'][0]['DigestMethod']['Algorithm'].split('#')[-1]}")
