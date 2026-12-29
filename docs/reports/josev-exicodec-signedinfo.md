# Draft report to Josev (`ecog-io/iso15118`) — `EXICodec.jar` rewrites a standalone `SignedInfo`

Status: **draft, not sent.** Measured on 2026-12-29 with the EXI codec of **`d645255`**. The codec and
`security.py` are the same files on `main` that day (`7a65f8c`). Post it under your own name; see *Before
sending* at the bottom.

**The project has moved.** `SwitchEV/iso15118` is `ecog-io/iso15118` now, and GitHub redirects the old name.
EVerest's fork carries the same jar and has been archived, so this goes to one place only.

Evidence in this repository:
[`2026-12-29-josev-station-signatures`](../interop-runs/2026-12-29-josev-station-signatures/notes.md), arm
`iso20-tariff` and finding 2. The table under *Why it matters* comes from
[`codec-python-only.py`](../interop-runs/2026-12-29-josev-station-signatures/scripts/codec-python-only.py).

---

**Title:** `EXICodec.jar` writes SHA-256 algorithm identifiers into every standalone `SignedInfo` and drops
`Reference/@Id` (same cause as #240)

**Version:** `main` @ `7a65f8c`. `EXICodec.jar` reports version 1.55, SHA-256
`fa12153a7aa2f625d424d1a3794a5c81e83747ae3ddb6fe1963569840ad126bc`.

## Observed

When a `SignedInfo` is encoded on its own, which is what `create_signature` and `verify_signature` do, the
codec keeps only `URI` and `DigestValue` of each `Reference`. It fills in everything else with constants:

```python
import json
from iso15118.shared.exificient_exi_codec import ExificientEXICodec

XMLDSIG = "http://www.w3.org/2000/09/xmldsig#"
C14N    = "http://www.w3.org/TR/canonical-exi/"
codec   = ExificientEXICodec()

given = {"SignedInfo": {
    "CanonicalizationMethod": {"Algorithm": C14N},
    "SignatureMethod": {"Algorithm": "http://www.w3.org/2001/04/xmldsig-more#ecdsa-sha512"},
    "Reference": [{
        "Id": "ref1",
        "URI": "#id1",
        "Transforms": {"Transform": [{"Algorithm": C14N}]},
        "DigestMethod": {"Algorithm": "http://www.w3.org/2001/04/xmlenc#sha512"},
        "DigestValue": "AAAA"}]}}

written = json.loads(codec.decode(codec.encode(json.dumps(given), XMLDSIG), XMLDSIG))

for name, info in (("given", given["SignedInfo"]), ("written", written["SignedInfo"])):
    ref = info["Reference"][0]
    print(f"{name:8}", info["SignatureMethod"]["Algorithm"].split("#")[1],
          ref["DigestMethod"]["Algorithm"].split("#")[1], "Id =", ref.get("Id"))
```

```
given    ecdsa-sha512 sha512 Id = ref1
written  ecdsa-sha256 sha256 Id = None
```

No error is raised. The canonicalization and transform algorithms are replaced in the same way. Two things are
**not** affected:

- decoding a standalone `SignedInfo`
- a `SignedInfo` inside the header of a whole `-2` or `-20` message, where every value survives

## Where it comes from

`com.siemens.ct.exi.main.cmd.SecurityPayloads` in the jar, as `javap -c` shows it:

- `GetURIDigestPairs` reads `URI` and `DigestValue` from each `Reference`, and nothing else.
- `GetSignedInfo` builds a new `SignedInfo` from those pairs. It sets `xmlenc#sha256`,
  `xmldsig-more#ecdsa-sha256` and `canonical-exi` from string constants.

This also explains #240: `Id` is not read, so it cannot be written.

## Why it matters

**ISO 15118-20 signatures.** With a secp521r1 key, `[V2G20-2473]` and `[V2G20-2475]` ask for `ecdsa-sha512` and
`sha512`. A received `SignedInfo` is encoded again before it is verified, and comes out with other octets than
the ones that were signed. We signed an `AbsolutePriceSchedule` that way and gave the received `SignedInfo` to
this codec: the ECDSA check fails over its output. It succeeds once the two algorithm names in that output are
changed to SHA-512, so nothing else differs.

**A change in Python alone would hide it.** `iso15118/shared/security.py` is fixed to SHA-256 as well, in
`create_signature` (`:813`, `:825`, `:833`), `verify_signature` (`:964`) and `create_digest` (`:1009`), and `r`
and `s` are taken as 32 bytes each (`:846`, `:955-956`). Its comments already say that `-20` is still to be
done. If only that part moves to SHA-512, which is what #419 set out to do, we get this with an unchanged
codec:

| `SignedInfo` says SHA-512, secp521r1 key | `verify` |
|---|---|
| signed by the same code | True |
| signed over the correct octets | **False** |

Two Josevs would accept each other, their tests would pass, and signatures from any other implementation would
be refused.

**ISO 15118-2.** SHA-256 is the only choice there, so the constants happen to be right. The dropped `Id`
still matters: `[V2G2-771]` lists what a signature must not contain, and `Id` on a `Reference` is not in that
list. A peer that sends one is refused although its signature is valid.

## Suggested fix

In `GetSignedInfo`, take the algorithms, the transforms and `Id` from the JSON instead of setting them. Whole
messages already go through the general JSON path correctly, so the special case for `SignedInfo` may not be
needed at all. We cannot tell from outside why it exists.

The source of the jar is not in the repository (#300 asks for it), so this is not something we can send as a
pull request.

A test that encodes and decodes a `SignedInfo` with SHA-512 and an `Id` would cover it. A test that signs and
verifies with the same code would not.

---

## Not part of this

- **Support for `-20` signatures in `security.py`.** It is known to be missing. This report is about what
  stands in its way.
- **A security problem.** Valid signatures are refused. We know of no invalid one that is accepted.

## Before sending

- [x] Run the script above with the codec of `d645255`; output as shown
- [x] Compare with `main`: `EXICodec.jar`, `security.py`, `exi_codec.py` and `exificient_exi_codec.py` have the
      same blob IDs at `7a65f8c` (2026-12-29)
- [x] Look for existing issues: #240 is the `Id` half and still open, nothing covers the algorithms
- [x] Look for published advisories in the project: none
- [ ] Repeat the comparison with `main` on the day of posting
- [ ] Decide where it goes: a new issue that names #240, with one line in #240 pointing to it, is what we
      suggest. #240 has been open since June 2023 and its title says nothing about algorithms
- [ ] `[V2G2-771]` was read in the 2022 DIS; check it in the 2014 edition
- [ ] Put it in your own words
