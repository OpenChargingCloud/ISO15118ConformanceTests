"""What Josev would get from moving security.py to SHA-512 and secp521r1 with EXICodec.jar as it is. No session:

docker run --rm -v "$PWD/codec-python-only.py:/run/x.py:ro" --entrypoint /venv/bin/python josev-src-secc:latest /run/x.py
"""
from cryptography.exceptions import InvalidSignature
from cryptography.hazmat.primitives import hashes
from cryptography.hazmat.primitives.asymmetric import ec

from iso15118.shared.exi_codec import EXI
from iso15118.shared.exificient_exi_codec import ExificientEXICodec
from iso15118.shared.messages.enums import Namespace
from iso15118.shared.messages.xmldsig import (CanonicalizationMethod, DigestMethod, Reference, SignatureMethod,
                                              SignedInfo, Transform, Transforms)
from iso15118.shared.settings import SettingKey, shared_settings

shared_settings[SettingKey.MESSAGE_LOG_JSON] = shared_settings[SettingKey.MESSAGE_LOG_EXI] = False
EXI().set_exi_codec(ExificientEXICodec())

exi, key, ecdsa = "http://www.w3.org/TR/canonical-exi/", ec.generate_private_key(ec.SECP521R1()), ec.ECDSA(hashes.SHA512())
signed_info = SignedInfo(
    canonicalization_method=CanonicalizationMethod(algorithm=exi),
    signature_method=SignatureMethod(algorithm="http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha512"),
    reference=[Reference(uri="#id1", transforms=Transforms(transform=[Transform(algorithm=exi)]),
                         digest_method=DigestMethod(algorithm="http://www.w3.org/2001/04/xmlenc#sha512"),
                         digest_value=bytes(range(64)))])

encoded = bytes(EXI().to_exi(signed_info, Namespace.XML_DSIG))

# The octets it should have written: the same, with the two algorithm names as they were given.
bits = lambda data: "".join(f"{b:08b}" for b in data)
right = bits(encoded).replace(bits(b"sha256"), bits(b"sha512"))
right = bytes(int(right[i:i + 8], 2) for i in range(0, len(right), 8))
back = EXI().get_exi_codec().decode(right, Namespace.XML_DSIG)
assert back.count("sha512") == 2 and "sha256" not in back

for label, octets in (("signed by the same code", encoded), ("signed over the correct octets", right)):
    try:
        key.public_key().verify(key.sign(octets, ecdsa), bytes(EXI().to_exi(signed_info, Namespace.XML_DSIG)), ecdsa)
        print(f"{label}: True")
    except InvalidSignature:
        print(f"{label}: False")
