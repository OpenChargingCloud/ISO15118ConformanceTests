# Interop run — a `-2` car asks what the certificate service does before it selects it

- **Date:** 2026-12-31
- **Question:** our car now sends `ServiceDetailReq` first and takes the parameter set from the answer
  ([the clauses](../../normative-basis.md#when-a--2-car-may-ask-for-a-contract--only-when-it-pays-by-contract)). What do
  two stations name, and what does the car do where the set it needs is missing?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), built from source, in WSL. Station modules
  `Evse15118D20` and `EvseV2G`, car `Ev15118`, all unmodified. `-2` DC over TLS 1.2.
- **Ours:** car and station of `WWCP_ISO15118` `81eaca3` plus this change, this repository at `dd9624e` plus the harness
  change below.

## Outcome

**Our car at their station**

| Arm | Station | It names | Our car | Session |
|---|---|---|---|---|
| [`install-d20`](sessions/install-d20.flow.md), has no contract | `Evse15118D20` | 1, 2 | selects 1, installs | ✅ complete, 55 exchanges |
| [`install-v2g`](sessions/install-v2g.flow.md), has no contract | `EvseV2G` | 1 | selects 1, installs | ✅ complete, 60 exchanges |
| [`update-d20`](sessions/update-d20.flow.md), renews the one it has | `Evse15118D20` | 1, 2 | selects 2, renews, pays with the new one | ✅ complete, 51 exchanges |
| [`update-v2g`](sessions/update-v2g.flow.md), wants to renew | `EvseV2G` | 1 | leaves the service alone, pays with the old one | ✅ complete, 62 exchanges |

**Their car at our station:** [`rev-install`](sessions/rev-install.flow.md) installs and pays, complete, 192 exchanges.

**What this settles.** `update-v2g` is the arm that shows a difference. A car that takes set 2 for granted is refused there
with `FAILED_ServiceSelectionInvalid` and does not charge
([2026-08-16](../2026-08-16-everest-iso2-cert-update-live/notes.md)). It could have charged with the contract it had, and
now does. `update-d20` is the first renewal our car paid with in the same session at somebody else's station.

**What it does not.** Our station now also takes the request from a car that selected Contract and not the service. No car
here does that, so only our own tests cover it. And our own service issues the contracts, as in
[the run before](../2026-12-31-everest-2026.10.1-iso2-install-by-contract/notes.md).

## Harness change

- `V2G_INTEROP_PROVISION_ISSUER` applied to installations only. The first `update-d20` therefore got a self-signed renewal,
  and `Evse15118D20` refused it at `PaymentDetailsReq`, rightly. The contract service now issues renewals under the CA as
  well, and `Iso2MoBackendTests` covers both. The arm in the table is the repetition.
- The outcome line names the parameter sets the station offered, and says why nothing was asked.

## Running it again

After `setup.sh` of [the run before](../2026-12-31-everest-2026.10.1-iso2-install-by-contract/notes.md#running-it-again):

```bash
scripts/arms.sh      # all arms, under a minute each
```

[`sessions/`](sessions/) holds both sides' logs and the message flow of each arm. Not in the record: private keys, the
store their car wrote, and the raw frames.
