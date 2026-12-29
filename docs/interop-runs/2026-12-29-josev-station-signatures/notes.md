# Interop run — what our station signs, checked by Josev's code

- **Date:** 2026-12-29
- **Question:** since 2026-12-28 our station signs the `SignedInfo` in the schema of XMLDSig alone, in both
  protocols, and wraps contract keys with a corrected key derivation. Does code that is not ours agree?
- **Counterparty:** [`SwitchEV/iso15118`](https://github.com/SwitchEV/iso15118) at `d645255`, image
  `josev-src-secc:latest`, whose package holds their EVCC as well. `EXICodec.jar` SHA-256
  `fa12153a7aa2f625d424d1a3794a5c81e83747ae3ddb6fe1963569840ad126bc`.
- **Ours:** `WWCP_ISO15118` `052f736` with the eMAID of finding 1 corrected. The one arm with 18 characters
  ran before that correction.
- **Host:** Debian in WSL 2, SDP and TCP on `eth0`, .NET 11.0.101.

## Outcome

| Arm | Their code says | Session |
|---|---|---|
| [-2 CertificateInstallation](iso2-install.evcc.log), TLS | ✅ four digests, ECDSA and chain hold; the decrypted key is the contract's | complete, to `SessionStop` |
| the same, [signed as until 2026-12-28](iso2-install-older.evcc.log) (control) | ✅ refused: `Signature verification of CertificateInstallationRes failed` | ended by their car |
| the same, [eMAID of 18 characters](iso2-install-18-characters.evcc.log) | ⛔ `Incorrect padding`, the message is not decoded | ended by their car |
| [-2 signed SalesTariff](iso2-tariff.evcc.log), AC | ✅ holds with the signer's certificate, fails with a stranger's | complete, tuple 2 chosen |
| [-20 signed AbsolutePriceSchedule](iso20-tariff.evcc.log), AC | ◐ ECDSA holds once their codec's `sha256` is put right; digest unchecked | complete |
| [-20 CertificateInstallation](iso20-install.evcc.log), DC | ▢ decoded, signature not looked at, `NotImplementedError` | ended by their car |
| [forward: their -2 tariff](forward-mo-subca2.evcc.log), read by our car | ✅ digests and ECDSA hold; [with a stranger's key](forward-stranger.evcc.log) the ECDSA does not | complete, both |

**What this settles.** The signature form and the key derivation of `-2` are confirmed by an implementation
with its own reading of the standard. For `-20` neither is: the form is confirmed only as far as the ECDSA of
the tariff arm goes, and the key wrap has no witness outside this project.

## What is theirs and what is ours in these arms

- Their car runs unchanged. [`probe.py`](scripts/probe.py) starts it, prints what its checks return, and adds
  two of its own: whether the decrypted key fits the certificate (their car discards the key), and a call of
  their `verify_signature` on the tariffs (their car never makes one).
- Our `-2` station normally makes up a self-signed provisioning certificate. Their car follows the chain to
  its V2G root, so [`JosevSecc2.cs`](scripts/station/JosevSecc2.cs) hands the station the CPS certificate of
  Josev's PKI. The contract, the wrapped key and the signature are made by the station's own code.
- After the installation their car goes on with the contract it already had, since storing the new one is a
  stub on their side. So `PaymentDetails` says nothing about the contract we issued.
- The older form in the control is made by the harness. The station no longer produces it.

## Finding 1 — our dev eMAID was too long (ours, fixed)

The station issued its throwaway contracts under `DE-VAN-C00000001-6`: 18 characters where `eMAIDType` has 14
or 15. Our codec does not check the length and our own car took it, so nothing had noticed since the station
learned to issue contracts. Josev's JSON layer takes a `value` of more than 15 characters for Base64, and the
whole response fails with `Incorrect padding`.

It is `DEVANC00000001` now, without separators and without the optional check digit, and a test holds the
station to the length. The material of the update sessions had the same fault (`DE-VAN-C00000009-7`).

The codec still encodes and decodes strings of any length. That is as it was.

## Finding 2 — their codec cannot carry a -20 signature (theirs, [drafted](../../reports/josev-exicodec-signedinfo.md), not sent)

`EXICodec.jar` writes `ecdsa-sha256` and `sha256` into a standalone `SignedInfo` whatever it is given.
[`codec-algorithms.py`](scripts/codec-algorithms.py) shows it without a session
([output](codec-algorithms.log)): SHA-512 and even `urn:a` / `urn:b` come out as SHA-256. Decoding is right. A
`SignedInfo` inside a whole message is not affected, only one encoded on its own.

`-20` asks for SHA-512 with the P-521 key used here, so Josev's re-encoded `SignedInfo` differs from what was
signed, and their `verify_signature` cannot accept it. With the two algorithm names put right in its output,
our signature verifies over the remaining octets as their codec wrote them.

The digest of the `AbsolutePriceSchedule` could not be checked: their codec has no root element for it.

## Finding 3 — an earlier note said too much (ours, corrected)

The README and [`josev-cross-validation.md`](../../josev-cross-validation.md) called our `-20`
`CertificateInstallationRes` *verified* by Josev. It is decoded and put into their message model. Their
handler raises `NotImplementedError` before it looks at the signature. Their `-2` car, on the other hand, was
listed as having no provisioning at all, which is true of their station only.

## Running it again

In WSL, from [`scripts/`](scripts/), with Docker, OpenSSL, .NET and a clone of Josev in `~/josev-src`:

```bash
dotnet build ../../../../ISO15118ConformanceTests.slnx -c Release   # our two programs
./station/build.sh                                                  # the station of the -2 provisioning arms
./setup.sh                                                          # /tmp/josev-rerun: PKI, keys, programs
./run-all.sh                                                        # or: install2 | tariffs | install20 | forward
```

Both builds may as well be made on Windows. Things that cost time:

- **Josev's test certificates expire**, the SECC leaf after two months and the CPS leaf after three.
  `setup.sh` makes new ones in a copy and leaves the clone alone.
- **Their car waits two seconds** for the first answer. Started from `/mnt/d` our station missed that, and
  since it runs from the Linux file system it does not. That the slow start was the cause is likely, not shown.
- **Their process does not end** after a session that failed. `reverse.sh` goes by the end of our station.

Private keys of the test PKI stay in `/tmp/josev-rerun` and are not part of this record.
