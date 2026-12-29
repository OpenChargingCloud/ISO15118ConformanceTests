# Interop run — what our station signs, checked by EVerest 2026.10.1

- **Date:** 2026-12-29
- **Question:** since 2026-12-28 our station signs the `SignedInfo` in the schema of XMLDSig alone and wraps
  contract keys with a corrected key derivation. The live runs against EVerest are older than that.
  Does their code agree with what we send now?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), built from source, in WSL. Their car `Ev15118`,
  their stations `Evse15118D20` and `EvseV2G`.
- **Ours:** `WWCP_ISO15118` `2b8823c`, `EVSimulatorApp` `2d81001`, this repository at `614efb0` plus the
  harness changes below. That commit still pinned `052f736`, which differs only in the eMAID of our dev
  contracts; the suite has since moved to `2b8823c` as well.
- The same question put to Josev, on the same day:
  [`2026-12-29-josev-station-signatures`](../2026-12-29-josev-station-signatures/notes.md).

## Outcome

**Their car against our station** (reverse)

| Arm | Their code says | Session |
|---|---|---|
| [`dc2-install`](sessions/dc2-install.their-car.log), -2 DC, TLS 1.2 | ✅ chain, four digests and ECDSA hold; contract stored and used | complete, 192 exchanges |
| [`dc2-stored`](sessions/dc2-stored.their-car.log), the same car again | ✅ loads the stored contract and signs with it | complete, 189 exchanges |
| [`ac2-install`](sessions/ac2-install.their-car.log), -2 AC, TLS 1.2 | ✅ as above | complete, 249 exchanges |
| [`dc2-older`](sessions/dc2-older.their-car.log), signed as until 2026-12-28 (control) | ✅ refused: `CertificateInstallationRes signature verification failed` | ended by their car, nothing stored |
| [`dc2-dev`](sessions/dc2-dev.their-car.log), our self-signed provisioning identity (control) | ✅ refused: `SAProvisioningCertificate chain verification failed` | ended by their car, nothing stored |
| [`ac2-tariff`](sessions/ac2-tariff.their-car.log), signed `SalesTariff` | ▢ decoded, the signature is not looked at | complete, 246 exchanges |
| [`ac20-tariff`](sessions/ac20-tariff.their-car.log), -20 signed `AbsolutePriceSchedule` | ▢ decoded, the signature is not looked at | complete, 928 exchanges |

**Our car against their station, our contract service behind it** (forward, -2 DC, TLS 1.2)

| Arm | Station | Result |
|---|---|---|
| [`install-d20`](sessions/install-d20.our-car.log) | `Evse15118D20` | ✅ request and answer relayed byte for byte, contract key opened, session complete |
| [`update-d20`](sessions/update-d20.our-car.log), parameter set 2 | `Evse15118D20` | ✅ the same for `CertificateUpdate`, **the first one through any EVerest station** |
| [`install-v2g`](sessions/install-v2g.our-car.log) | `EvseV2G` | ✅ key opened, session complete · one stray byte, see below |
| [`pnc-d20`](sessions/pnc-d20.our-car.log), contract already in the car | `Evse15118D20` | ✅ session complete |

In the forward arms our own code issues the contract and our own code checks it. They show that the stations
carry it, not that it is right. That is what the reverse arms are for.

**What this settles.** The `-2` signature form and the `-2` key wrap have a second outside witness after
Josev, and a stronger one: this car keeps the key. It loads it only if it belongs to the certificate,
then signs `AuthorizationReq` and the metering receipt with it, and our station verified both. `openssl` finds
the stored key and the certificate we issued to be a pair ([`rev-arms.log`](rev-arms.log)).

Their codec is cbV2G, so the octets of the `SignedInfo` are cbV2G's. Which schema to encode it in, and how to
derive the key, are choices of their own code.

For `-20` nothing is settled. Their car says itself that it has no certificate installation there, and it does
not check tariffs in either protocol.

## What is theirs and what is ours in these arms

- Car and stations run unmodified. The certificates come from the test PKI their build installs.
- Our `-2` station normally makes up a self-signed provisioning certificate, which a car that follows the chain
  has to refuse (`dc2-dev`). The harness can now give it a real one:
  [`ProvisioningSecc2`](../../../ISO15118ConformanceTests.Simulation/Interop/ProvisioningSecc2.cs) swaps the
  signing key and the chain. Contract, wrapped key and digests stay the station's own.
- The older form in `dc2-older` is made by the harness. The station no longer produces it.
- The tariff signers: their `MO_SUB_CA2` for `-2`; for `-20` a P-521 key made for this run, since their PKI
  has none.
- Our station had no trust roots set, so it did not judge the contract chains it was shown.

## The stray byte of `EvseV2G`, explained

In August the relayed `CertificateInstallationRes` had one byte more than our backend sent, `0x00`, and the
cause was left unread ([run](../2026-08-11-everest-iso2-cert-install/notes.md)). It is there again, as `0x06`
([`relay.txt`](relay.txt)): 1445 bytes from the backend, 1446 on the wire and in the V2GTP length.

`handle_iso_certificate_installation` copies the answer into the send buffer itself and sets the stream's
`byte_pos`, but not its `bit_count`, which still stands where decoding the request left it.
`exi_bitstream_get_length` adds a byte whenever `bit_count` is not zero. So the header counts one byte too
many, and that byte is whatever the buffer held. An EXI decoder stops before it.

This is read in their source and fits the measurement; it was not proven by a patched build. `Evse15118D20`
does not have it. `EvseV2G` is deprecated, so no report was drafted.

## Harness changes

| Variable | What it does |
|---|---|
| `V2G_INTEROP_PROVISION_SIGNER` | `<pfx>[:password]`: our -2 station offers the certificate service and signs as this provisioning service. `dev`: with its own self-signed identity |
| `V2G_INTEROP_SIGN_OLDER=1` | with the above: the form used until 2026-12-28 |
| `V2G_INTEROP_TARIFF_SIGNER` | `<pfx>[:password]`: our station signs its tariffs, in both protocols |

`Iso2MoBackend` answers a `CertificateUpdateReq` as well as an installation.

## Running it again

In WSL, with the build of everest-core in `~/everest/dist-26101` and a copy of this repository, schemas
included, in `~/i15118-sign`:

```bash
cd ~/i15118-sign
dotnet build ISO15118ConformanceTests.Simulation -c Release --artifacts-path ~/wsl-artifacts-sign
scripts/setup.sh       # p12 files and car configs, from their PKI
scripts/rev-arms.sh    # their car, our station; about a minute per arm
scripts/fwd-arms.sh    # our car, their stations
python3 scripts/relay.py ~/everest/run/26101-sign   # backend against wire
```

The arms share one broker, the SDP port and the contract store, so they run one after another.

[`sessions/`](sessions/) holds both sides' logs and the message flow of each arm. The `frames-head` files are
the raw frames up to the start of charging, for the four arms whose signatures were judged or left alone.
Not in the record: private keys, and the store the car wrote.
