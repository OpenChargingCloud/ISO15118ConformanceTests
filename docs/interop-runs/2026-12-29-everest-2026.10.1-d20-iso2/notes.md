# 2026-12-29 — ISO 15118-2 on `Evse15118D20`, EVerest 2026.10.1

**The successor module speaks `-2` to our car end to end:** AC and DC with EIM, both over TLS 1.2, and
Plug & Charge with a full 30,16 kWh charge. Until today every `-2` result against EVerest was against
`EvseV2G` or `IsoMux`, which are deprecated from 2026.10.0 and gone from `main`.

**Most of the findings against those two modules are not carried over.** Two are: the meter's own
signature is still dropped, and a DC renegotiation can still fail, now only against a fast car. One
finding is new: a car that is already charging on basic signalling when it opens the `-2` session gets
`FAILED_ContactorError`, and `EvseV2G` charges the same car.

| | |
|---|---|
| Counterparty | everest-core **2026.10.1** (`6ec45dd0b`, 2026-12-04), built from source into `dist-26101`, in WSL |
| Module | `Evse15118D20` with `supported_ISO15118_2: true`, `supported_DIN70121: false`; control: `EvseV2G` from the same build |
| Direction | forward, our EVCC → their station |
| Our side | ISO15118ConformanceTests `8d2568c`, submodules as pinned |
| Harness | [`fwd-26101.sh`](scripts/fwd-26101.sh), one manager per arm: [`arms-26101.sh`](scripts/arms-26101.sh). Configs derived by [`make-configs.py`](scripts/make-configs.py) |
| Per session | [`results.txt`](results.txt), flows, frame logs and their log in [`sessions/`](sessions/) |

Codec note: this module sits on cbV2G, as `EvseV2G` does. These are results about behaviour, not an
independent judgement of our bytes.

## The arms

| arm | station | what | result |
|---|---|---|---|
| `ac2` | D20 | AC EIM | **2 of 2**, 13 pairs |
| `ac2-v2g` | V2G | control | 1 of 1 |
| `dc2` | D20 | DC EIM | **2 of 2**, 45 and 46 pairs |
| `dc2-v2g` | V2G | control | 1 of 1 |
| `dc2-charge` | D20 | DC EIM to 70 % | **81 loops, 30,16 kWh** |
| `ac2-tls`, `dc2-tls` | D20 | over TLS 1.2 | 1 of 1 each, `TLS_ECDHE_ECDSA_WITH_AES_128_CBC_SHA256` |
| `dc2-tlsonly` | D20 | `tls_negotiation_strategy: ENFORCE_TLS` | 1 of 1 |
| `both-2`, `both-2tls` | D20 | `-2` car, station offers `-2` and `-20` | 1 of 1 each |
| `both-20` | D20 | `-20` car, same station | 1 of 1, 74 pairs |
| `both-tls` | D20 | car offers both over TLS, `-20` first | no session: TLS 1.3 asks for a client certificate and this car had none. The station is right |
| `both-2first` | D20 | car offers both, `-2` at priority 1 | **served in `-2`** |
| `pnc2` | D20 | Plug & Charge, TLS 1.2 | **2 of 2** |
| `pnc2-v2g` | V2G | control | 1 of 1 |
| `pnc2-charge` | D20 | Plug & Charge to 70 % | **81 loops, 30,16 kWh** |
| `pnc2-val` | D20 | our validator, `Accepted` | 1 of 1; eMAID and a three-certificate chain handed over |
| `pnc2-revoked` | D20 | our validator, `CertificateRevoked` | `FAILED_CertificateRevoked` |
| `sid-zero` / `sid-zero-v2g` | D20 / V2G | SessionID of eight zero bytes | **`FAILED_UnknownSession`** / served to `SessionStop` |
| `sid-wrong` | D20 | wrong SessionID | `FAILED_UnknownSession` |
| `receipt` | D20 | signed metering receipt | 2 of 2, one receipt per session |
| `receipt-bad` / `receipt-bad-v2g` | D20 / V2G | receipt signed over other bytes | **`FAILED_MeteringSignatureNotValid`** / three accepted |
| `certupd` / `certupd-v2g` | D20 / V2G | `CertificateUpdateReq`, no backend | no answer for 180 s / `OK` with an unusable `DHpublickey` |
| `reject2` | D20 | EIM rejected, `-2` | `FAILED` after 30,2 s (`auth_timeout_eim: 30`) |
| `reject20` | D20 | EIM rejected, `-20` | `WARNING_EIMAuthorizationFailure` after 55,0 s |
| `ac2-early` / `ac2-early-v2g` | D20 / V2G | car in state C before the session | **`FAILED_ContactorError`, 2 of 2** / charges, 2 of 2 |
| `dc2-early` / `dc2-early-v2g` | D20 / V2G | the same in DC | `CableCheckRes = FAILED` / charges; the car is at fault, see below |
| `reneg` / `reneg-v2g` | D20 / V2G | DC renegotiation, our car at full speed | fails, 2 of 2 / fails, 2 of 2 |
| `reneg-slow` / `reneg-slow-v2g` | D20 / V2G | the same, 500 ms per request, through state B | **completes, 2 of 2** / fails, 2 of 2 |
| `reneg-stay` / `reneg-stay-v2g` | D20 / V2G | the same, held in state C | **completes, 2 of 2** / fails, 2 of 2 |

## Finding 1 — new: a contactor closed before the session is unknown to the `-2` engine

In `ac2-early` the car is authorized by RFID, sees the nominal duty cycle, goes to state C and is being
supplied 5,7 s before it connects. `PowerDeliveryReq(Start)` then waits 4,5 s for the contactor to close
and ends in `FAILED_ContactorError`. `EvseV2G` answers the same request `OK`.

`EvseManager` reports the contactor once, on the change. `TbdController::send_control_event` drops the
report because no session exists yet, and the session starts with `contactor_closed{false}`. A comment in
`session/sap_engine.cpp:114` says the module re-reports the events that matter; for this one it does not. ISO 15118-2
describes this order as possible for AC (note in 8.7.4.3, read in the 2022 DIS).

Drafted as [`everest-d20-iso2-contactor-before-session`](../../reports/everest-d20-iso2-contactor-before-session.md).

**The DC arm is not a finding.** `Evse15118D20` answers `CableCheckReq` with `FAILED` for the same
reason, but `[V2G2-912]` has the car change to state C after `ChargeParameterDiscoveryRes`, and this arm
does so before. `EvseV2G` ignores the control pilot altogether, which is why it never showed.

## Finding 2 — the DC renegotiation is repaired, with a race left

[`renegotiation-supply`](../../reports/everest-evsemanager-renegotiation-supply.md) said that
`ChargeProgress = Renegotiate` reaches `EvseManager` as nothing, so the supply stays on and the cable
check waits for a voltage drop nobody commanded. This module signals `CHARGE_LOOP_FINISHED` and
`DC_RENEGOTIATION_STARTED`. The supply is switched off, and the session goes through `CableCheck` and
`PreCharge` back into the loop: 4 of 4 with a car that takes 500 ms per request.

**Our own car at full speed still fails, 2 of 2.** It sends `CableCheckReq` about 100 ms after
`PowerDeliveryRes`. The cable check starts while the charger state machine is still in `Charging`, and
`cable_check_should_exit()` treats every state other than `PrepareCharging` as a stopping session. In
`reneg` session 2: cable check started and cancelled at 25.556, renegotiation handled at 25.603, state
`PrepareCharging` at 25.647. The result is the old one: `MREC11CableCheckFault` and `Inoperative`.
`cable_check_wait_for_prepare_charging()` already waits out `WaitingForAuthentication` for exactly this
kind of fast car; `Charging` during a renegotiation is missing from it.

How many real cars are that fast is not something this run can say. A car that opens its own contactors
between the two messages is slower. So this is worth a sentence in the report, not a report.

## Finding 3 — what became of the reports against `EvseV2G` and `IsoMux`

| report | on `Evse15118D20` 2026.10.1 | how known |
|---|---|---|
| `session-id-zero` | **not carried over** | wire, with control |
| `metering-chain`, incoming half | **not carried over**, a bad signature is refused | wire, with control |
| `metering-chain`, outgoing half | **still live**: `MeterID` and `MeterReading` only, no `SigMeterReading` | wire, decoded by V2Gdecoder |
| `certificate-update` | **not carried over**: relayed to the backend like an installation. Without an answer from there it stays silent, see below | wire, with control |
| `renegotiation-supply` | **repaired**, with the race of finding 2 | wire, with control |
| `isomux` §1, `Priority` not read | **not carried over**: `-2` first is served in `-2` | wire |
| `isomux` §2, `-20` over TLS 1.2 | **open**: the SAP code asks only whether TLS is active, not which version (`session/sap_engine.cpp`) | source, not driven |
| `isomux` §4, chain choice by `trusted_ca_keys` | not carried over: one trust anchor per chain | source |
| `session-log-responses` | not carried over: the real response size is recorded | source |
| `paymentdetails` crash | not carried over: a null check follows the parse | source |

On the 2026.10 line every one of them stays as it was, since `EvseV2G` and `IsoMux` still ship.

**`CertificateUpdate` without a backend gets no answer at all.** The request is parked until the module
delivers a response (`d2/state/identification.cpp`), and the state has no timeout of its own. Our car
gave up after 180 s. A backend that reports a failure ends the session without a response either (read,
not driven). `EvseV2G` answered at once, and wrongly. An OCPP backend that answers in time hides this.

## Finding 4 — the rejected EIM authorization

`EvseManager` still keeps an EIM rejection to itself (`evse_managerImpl.cpp:466`,
`} else if (pnc) {`), so [`eim-rejection`](../../reports/everest-d20-eim-rejection.md) stays live. What
changed is the end of the wait in `-20`: after 55,0 s the station now answers
`WARNING_EIMAuthorizationFailure` with `Finished`, where 2026.10.0 answered `FAILED`. The code is right
now and the time is not: `[V2G20-2230]` allows 1,5 s. In `-2` the station answers `Ongoing` until
`auth_timeout_eim`, default 300 s, which `[V2G2-854]` permits.

## DIN 70121 and AC_DER

- **DIN 70121** is offered by the module (`supported_DIN70121`, default off): DC only, never over TLS,
  lowest SAP priority, EVSEID from `evse_id_din`. Read in the source. Our stack has no DIN session layer,
  so nothing was run.
- **AC_DER:** [`docs/ac-der-scoping.md`](../../ac-der-scoping.md). EVerest's source supplies the service
  ids, namespaces and payload types we were missing, as EVerest reads them. One IEC
  `ChargeParameterDiscoveryReq` of ours was decoded by cbV2G and re-encoded to the same 39 bytes
  ([`der-cbv2g.c`](scripts/der-cbv2g.c)).

## The rig, and what went wrong in it

- **The control pilot now matters.** `EvseV2G` ignores it; `Evse15118D20` checks state C before
  `CableCheck` and state B before `WeldingDetection`, 1,5 s each. The old harness raised state C at the
  plug-in and never lowered it, so the first AC and DC sessions failed and the fault was ours.
  [`car-follow.py`](scripts/car-follow.py) moves the pilot with the messages.
- `EvseV2G` logs a request only together with its response. The first `ac2-v2g` therefore closed the
  contactor 3 s late and failed; the car now also follows the station's own request for the contactor.
- `supported_scheduled_mode` is off by default. The first `both-20` failed at `ScheduleExchange` for it,
  as in August.
- [`slow-relay.py`](scripts/slow-relay.py) delays the car's requests, plain TCP only.
- `Contactor not reported open within 3000 ms` appears at every DC stop: their simulated contactor opens
  with state B, which our car signals after `PowerDeliveryRes` as `[V2G2-913]` says. The station waits its
  3 s and carries on.

`results.txt` and `sessions/` hold the last run of each arm.
