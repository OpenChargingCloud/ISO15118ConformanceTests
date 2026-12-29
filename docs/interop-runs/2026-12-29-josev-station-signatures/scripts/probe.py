"""Josev's own car, with what its checks conclude printed. Nothing in it is changed but for two additions.

- It throws the contract key away after decrypting it, so whether that key fits the certificate is compared here.
- It never looks at the signature of a tariff. Here its own EXI codec and, in -2, its own verify_signature do.
"""
from cryptography.hazmat.primitives import hashes
from cryptography.hazmat.primitives.asymmetric import ec
from cryptography.hazmat.primitives.asymmetric.utils import encode_dss_signature
from cryptography.hazmat.primitives.serialization import Encoding
from cryptography.x509 import load_der_x509_certificate, load_pem_x509_certificate

from iso15118.evcc import main
from iso15118.evcc.controller.simulator import SimEVController
from iso15118.evcc.states import iso15118_2_states as iso2
from iso15118.evcc.states import iso15118_20_states as iso20
from iso15118.shared import security
from iso15118.shared.exi_codec import EXI
from iso15118.shared.messages.enums import Namespace


def say(*what):
    print("PROBE", *what, flush=True)


verify_signature, verify_certs = iso2.verify_signature, security.verify_certs


def reported_signature(*args, **kwargs):
    result = verify_signature(*args, **kwargs)
    say("verify_signature:", result, "over", [r.uri for r in kwargs["signature"].signed_info.reference])
    return result


def reported_certs(*args, **kwargs):
    say("digests and ECDSA hold, now the certificate chain")
    return verify_certs(*args, **kwargs)


async def compared_key(self, certificate, private_key):
    public = load_der_x509_certificate(certificate).public_key().public_numbers()
    try:
        fits = ec.derive_private_key(int.from_bytes(private_key, "big"), ec.SECP256R1()).public_key().public_numbers() == public
    except ValueError as error:
        fits = error
    say("the decrypted key belongs to the contract certificate:", fits)


def certificate(name):
    return load_pem_x509_certificate(open(f"/run/josev/{name}.pem", "rb").read())


def tariff2(message):
    body = message.body.charge_parameter_discovery_res
    if not (body and body.sa_schedule_list and message.header.signature):
        return
    tariffs = [t.sales_tariff for t in body.sa_schedule_list.schedule_tuples if t.sales_tariff]
    signed = [(t.id, EXI().to_exi(t, Namespace.ISO_V2_MSG_DEF)) for t in tariffs]
    for signer in ("tariff2", "stranger"):
        say(f"verify_signature over the tariffs {[i for i, _ in signed]}, key of {signer}:",
            verify_signature(signature=message.header.signature, elements_to_sign=signed,
                             leaf_cert=certificate(signer).public_bytes(Encoding.DER)))


def tariff20(message):
    signature = message.header.signature
    if not signature:
        return
    octets = EXI().to_exi(signature.signed_info, Namespace.XML_DSIG)
    value = signature.signature_value.value
    half = len(value) // 2
    der = encode_dss_signature(int.from_bytes(value[:half], "big"), int.from_bytes(value[half:], "big"))

    # EXICodec.jar writes sha256 for whatever algorithm it is given (codec-algorithms.py), so the two names
    # are put right in its output. The digest value is random and 64 bytes: a third hit is not to be expected.
    bits = lambda data: "".join(f"{b:08b}" for b in data)
    found = bits(octets).count(bits(b"sha256"))
    fixed = bits(octets).replace(bits(b"sha256"), bits(b"sha512"))
    fixed = bytes(int(fixed[i:i + 8], 2) for i in range(0, len(fixed), 8))
    for label, data in (("as their codec writes the SignedInfo", octets), (f"with its {found} sha256 put right", fixed)):
        try:
            certificate("tariff20").public_key().verify(der, data, ec.ECDSA(hashes.SHA512()))
            say(f"ECDSA {label}: True")
        except Exception as error:
            say(f"ECDSA {label}: {type(error).__name__}")


def before(state, check):
    process = state.process_message

    async def checked(self, message, message_exi=None):
        try:
            check(message)
        except Exception as error:
            say("could not check:", type(error).__name__, str(error)[:200])
        return await process(self, message, message_exi)

    state.process_message = checked


iso2.verify_signature = reported_signature
security.verify_certs = reported_certs
SimEVController.store_contract_cert_and_priv_key = compared_key
before(iso2.ChargeParameterDiscovery, tariff2)
before(iso20.ScheduleExchange, tariff20)
main.run()
