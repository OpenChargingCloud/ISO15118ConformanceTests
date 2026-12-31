# Interop run — a `-2` car installs a contract and pays with it

- **Date:** 2026-12-31
- **Question:** our car used to select external payment and ask for a contract all the same. EVerest refused that on
  [2026-08-11](../2026-08-11-everest-iso2-cert-install/notes.md), and whether rightly was left open. It was right
  ([the clauses](../../normative-basis.md#when-a--2-car-may-ask-for-a-contract--only-when-it-pays-by-contract)). Does the
  corrected car get its contract, and can it pay with it in the same session?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), built from source, in WSL. Station modules
  `Evse15118D20` and `EvseV2G`, car `Ev15118`, all unmodified. `-2` DC over TLS 1.2.
- **Ours:** car and station of `WWCP_ISO15118` `10b5850` plus the correction, `EVSimulatorApp` `bff53ed` with the new
  recordings, this repository at `661322d` plus the harness change below. The car of `before` is the build of
  2026-12-29 (`WWCP_ISO15118` `2b8823c`).

## Outcome

**Our car at their station.** The car has no contract. The station offers both payment options.

| Arm | Station | Car selects | `CertificateInstallationRes` | Session |
|---|---|---|---|---|
| [`before`](sessions/before.our-car.log), the old car (control) | `Evse15118D20` | external payment | `FAILED_SequenceError` | ❌ ended there |
| [`install-d20`](sessions/install-d20.our-car.log) | `Evse15118D20` | contract | `OK` | ✅ paid with the new contract, complete, 55 exchanges |
| [`install-v2g`](sessions/install-v2g.our-car.log) | `EvseV2G` | contract | `OK` | ✅ the same, 54 exchanges |
| [`self-signed`](sessions/self-signed.our-car.log), a contract of no operator they know | `Evse15118D20` | contract | `OK` | ✅ refused: `PaymentDetailsRes` `FAILED`, their log says why |
| [`noissue`](sessions/noissue.our-car.log), the station issues none | `Evse15118D20` | external payment | not asked | ✅ complete, 48 exchanges |

**Their car at our station**, which now lists the service only beside Contract and goes on to `PaymentDetailsReq`

| Arm | Session |
|---|---|
| [`rev-install`](sessions/rev-install.their-car.log), installs and pays | ✅ complete, 192 exchanges |
| [`rev-stored`](sessions/rev-stored.their-car.log), the same car with the contract it kept | ✅ complete, 189 exchanges |

**What this settles.** The order of `[V2G2-551]` and `[V2G2-554]` holds in both directions against somebody else's code.
`Evse15118D20` also judges the contract our car presents: `self-signed` shows that it follows the chain. In
`install-d20` it accepted chain and signature, so the car passed on what it was issued, Sub-CAs included, and signed with
the key it had unwrapped.

**What it does not.** Our own service issues the contract. Their stations relay it without looking at it. That our answer
is right is what [their car checked](../2026-12-29-everest-2026.10.1-station-signatures/notes.md), and again in
`rev-install`. `EvseV2G` is not known to have judged the chain: `verify_contract_cert_chain` is off by default there.

## Seen beside it

- Their car sends `ServiceDetailReq` for the certificate service before it selects it (`rev-install`, exchange 3), as
  `[V2G2-422]` asks. Ours does not, and neither station objects. In [open work](../../open-work.md).
- Until this run our contract service itself selected external payment to get our station to issue. With the station
  corrected it would have failed, and no offline test covered it. `Iso2MoBackendTests` does now.

## Harness change

`V2G_INTEROP_PROVISION_ISSUER=<pfx>[:password]`: the mobility operator's CA the `-2` contract service issues under. Before,
its contracts were self-signed. Nobody noticed, because no car had paid with one at a station that looks.

## Running it again

In WSL, with the build of everest-core in `~/everest/dist-26101` and a copy of this repository, schemas
included, in `~/i15118-ci20`:

```bash
cd ~/i15118-ci20
dotnet build ISO15118ConformanceTests.Simulation -c Release
scripts/setup.sh     # p12 files and configs, from their PKI
scripts/arms.sh      # all arms, under a minute each; "before" needs an older build in OLD=<dll>
```

[`sessions/`](sessions/) holds both sides' logs and the message flow of each arm. Not in the record: private keys, the
store their car wrote, and the raw frames.
