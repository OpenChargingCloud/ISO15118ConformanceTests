# Interop run — a `-20` contract through EVerest's station

- **Date:** 2026-12-30
- **Question:** `Evse15118D20` relays a `-20` `CertificateInstallationReq` to a backend and brings the answer
  back. Does our car get its contract that way?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), built from source, in WSL. Station module
  `Evse15118D20`, unmodified, `-20` only, mutual TLS 1.3.
- **Ours:** the car, and the contract service behind the station. `WWCP_ISO15118` `b213d8a` plus the correction
  below, `EVSimulatorApp` `55add01`, this repository at `99c742b` plus the harness changes below.

## Outcome

| Arm | Contract service | Requests | Last answer | Session |
|---|---|---|---|---|
| [`eim`](sessions/eim.our-car.log), nothing asked for (control) | — | — | — | ✅ complete |
| [`install-before`](sessions/install-before.our-car.log), our car as it was | issues at once | 1 | `OK`, `Ongoing` | ❌ our car breaks off: `ASN1 corrupted data` |
| [`install`](sessions/install.our-car.log) | issues at once | 8 in 0.7 s | `OK` | ✅ contract key opened, complete |
| [`slow`](sessions/slow.our-car.log) | issues after 5 s | 56 in 5.5 s | `OK` | ✅ contract key opened, complete |
| [`refused`](sessions/refused.our-car.log) | refuses | 10 in 1.0 s | `WARNING_NoCertificateAvailable` | ✅ no contract, complete with EIM |
| [`silent`](sessions/silent.our-car.log) | never answers | 551 in 55 s | `WARNING_NoCertificateAvailable` | ✅ no contract, complete with EIM |
| [`wrong-key`](sessions/wrong-key.our-car.log), request signed with a foreign key | not reached | 1 | `FAILED_SignatureError` | ✅ refused by their station |

Request (2125 octets) and answer (2037) pass their station unchanged ([`relay.txt`](relay.txt)).

**What this settles.** Their station verifies the signature of our car's request with its own code: it forwards
the good one and refuses the foreign key. That is an outside witness for the request.

**What it does not.** Our own code issues the contract and our own code opens it. Their station carries the answer
without looking at the signature or the wrapped key. The `-20` key wrap still has no outside witness.

## Finding 1 — our car took the first answer for the last. Corrected

A station has to ask its backend first. Until the contract is there it answers `OK` with `EVSEProcessing`
`Ongoing` and filler in the mandatory fields (`[V2G20-1972]`), and the car repeats its request
(`[V2G20-1578]`). Our car did not look at `EVSEProcessing` and tried to verify and unwrap the filler. No
test showed it, because our own station always has the contract at once.

It now asks again until the answer is final, within `V2G_EVCC_Ongoing_Timeout` (60 s). Body and signature stay the
same, only the `TimeStamp` in the header moves on. A `WARNING` that is final means there is no contract, and the
session goes on to authorization (`[V2G20-1580]`). Before, that would have been the same crash.

- C#: `Evcc20Base` with five tests. Against the old behaviour four of them fail, three with the very
  `ASN1 corrupted data` of the live run. The fifth guards something that was right already.
- Kotlin and Swift had the same gap and the same correction, three tests each. The TypeScript port has no
  such car.

The program `WWCP_ISO15118_EVCC` now says what the station answered, after how many requests.

## Finding 2 — our `-20` header `TimeStamp` is in seconds and belongs in microseconds. Open

Table and `[V2G20-1534]` want the `TimeStamp` of every message header in microseconds of SECC time. EVerest has sent it
that way since 2026.10.0 (2026.02 sent seconds). Our car and our station send and read **seconds**. This has two effects:

- **What we send.** All requests within one second carry the same stamp: the 551 requests of `silent` have 56
  different ones. `[V2G20-1537]` wants it to increase with every message. Their station does not complain.
- **What we read.** Our car takes their microseconds for seconds. It multiplies them by 10⁶ for the `TimeAnchor` of its
  `EVPowerProfile`, and the product overflows 64 bits. On the wire is `9304241752650493248`, about the year
  296 800 ([`relay.txt`](relay.txt)). All four completed arms show it. The session's clock comparison (`StationClock`)
  goes wrong as well: it counts every such stamp as unreadable.

Their station accepts that profile. It compares each entry with the offered slots it overlaps, and this one overlaps
none. So the "accepted since our car anchors in SECC time" of the
[2026.10.0 run](../2026-11-26-everest-2026.10.0-forward/notes.md) needs a second look: the build is the first that
stamps microseconds. That run was not re-examined here.

Not corrected here. It changes what is on the wire in every `-20` message, and with it the recorded corpus and
all ports, so it is a piece of work of its own ([`open-work.md`](../../open-work.md)).

## What their station needs to offer the installation

`contract_certificate_installation_enabled` and `payment_enable_contract` are not enough. Their
`DummyTokenProvider` authorizes at the plug-in, and `EvseManager` then offers neither contract nor installation,
because the session is paid for. The config here points that token at a connector that does not exist, and
`mqtt-authorize.sh` authorizes when the station asks for it.

Their station checks the validity period of the car's certificate chain, not where it comes from. That is the contract
service's part, and in these arms ours had no OEM root to check against.

`-20` wraps the contract key for a P-521 certificate. Their test PKI has none, so
[`setup.sh`](scripts/setup.sh) makes the OEM hierarchy.

## Harness changes

| What | |
|---|---|
| `Iso20MoBackend` | the contract service for `-20`, beside `Iso2MoBackend`. `V2G_INTEROP_PROTOCOL=20` selects it |
| `V2G_INTEROP_PROVISION_WRONG_KEY=1` | sign the request with a key the certificate does not belong to |
| `mo-backend-bridge.sh` | `DELAY=<s>` holds the answer back, `STATUS=Failed` refuses, `STATUS=silent` never answers |

## Running it again

In WSL, with the build of everest-core in `~/everest/dist-26101` and a copy of this repository, schemas
included, in `~/i15118-ci20`:

```bash
cd ~/i15118-ci20
dotnet build ISO15118ConformanceTests.Simulation -c Release --artifacts-path ~/wsl-artifacts-ci20
scripts/setup.sh      # OEM hierarchy, the car's TLS certificate, station configs
scripts/arms.sh       # all arms but install-before; under a minute each, silent a minute and a half
python3 scripts/relay.py ~/everest/run/26101-ci20
```

[`sessions/`](sessions/) holds both sides' logs and the message flow of each arm; in their logs long repetitions are
shortened. Not in the record: private keys, and the raw frames.
