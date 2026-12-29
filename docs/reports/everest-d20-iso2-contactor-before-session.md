# Draft report to EVerest (`Evse15118D20`) — a `-2` AC car already charging on basic signalling gets `FAILED_ContactorError`

Status: **draft, not sent.** Measured on the wire against the **2026.10.1** release (`6ec45dd0b`), built
from source, on 2026-12-29, 2 of 2 sessions, with `EvseV2G` from the same build as the control, 2 of 2.
Post it under your own name; see *Before sending* at the bottom.

Evidence in this repository:
[`2026-12-29-everest-2026.10.1-d20-iso2`](../interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/notes.md),
arms `ac2-early` and `ac2-early-v2g`.

This is the `-2` neighbour of [`everest-d20-ac-contactor-edge`](everest-d20-ac-contactor-edge.md). The
outcome is the same and the cause is not: there the `-20` state waits for an event and ignores the
level, here the `-2` engine keeps the level correctly and is never told it. **One fix does not cover the
other.**

---

**Title:** `Evse15118D20`: a contactor that closed before the V2G session exists is unknown to the ISO
15118-2 engine, so `PowerDeliveryReq(Start)` ends in `FAILED_ContactorError` (regression from `EvseV2G`)

**Version:** everest-core **2026.10.1**, `Evse15118D20` with `supported_ISO15118_2: true`, AC, EIM, plain
TCP, SIL.

## Observed

The car is authorized by RFID, sees the nominal duty cycle, goes to state C and is being supplied before
it opens the V2G connection. The two stations then get the same messages:

| | `Evse15118D20` | `EvseV2G` |
|---|---|---|
| `Set PWM On (53.3%)` | 01:19:09.936 | 01:19:53.696 |
| `Event PowerOn` | 01:19:12.643 | 01:19:55.955 |
| TCP connection | 01:19:18.371 | 01:20:01.600 |
| `PowerDeliveryReq(Start)` | 01:19:19.287 | 01:20:02.571 |
| `PowerDeliveryRes` | 01:19:23.867, **`FAILED_ContactorError`** | 01:20:02.662, `OK` |
| session | ends there, 8 exchanges | charges, `SessionStop`, 13 exchanges |

The contactor had been closed for 6,6 s when the wait for it began. The module logs *"PowerDelivery
contactor timeout reached, terminating session"* after 4,5 s.

With the car going to state C only at `PowerDeliveryReq(Start)`, the same module completes, 2 of 2.

## Where it comes from

- `EvseManager` reports the contactor when it changes, through `call_contactor_closed`
  (`modules/EVSE/EvseManager/EvseManager.cpp:1316`, `:1326`, `:1333`). It does not repeat it.
- `TbdController::send_control_event` hands an event to the session **if there is one** and otherwise
  drops it (`lib/everest/iso15118/src/iso15118/tbd_controller.cpp:388-398`).
- A comment in the handshake engine says the module *"re-reports the ones that matter to the protocol
  engine once the session runs"* (`lib/everest/iso15118/src/iso15118/session/sap_engine.cpp:114-115`).
  Nothing in the module does so for the contactor or the control pilot.
- A session is created with the TCP connection, and its state starts as
  `bool contactor_closed{false}` (`lib/everest/iso15118/include/iso15118/d2/evse_status.hpp:30`).
- `AcPowerDelivery` therefore finds the contactor open, asks for it to be closed and waits 4,5 s for a
  change that has already happened (`lib/everest/iso15118/src/iso15118/d2/state/power_delivery.cpp:232`).

`EvseV2G` keeps the flag in the module's context rather than in the session
(`modules/EVSE/EvseV2G/charger/ISO15118_chargerImpl.cpp:311`), so it survives from before the connection.

The control-pilot state takes the same path (`current_cp_state{CpState::A}`, `evse_status.hpp:38`). For DC
that is harmless with a conformant car, which goes to state C only after `ChargeParameterDiscoveryRes`
(`[V2G2-912]`).

## Why it matters

ISO 15118-2 describes this sequence as allowed for AC: clause 8.7.4.3 notes that where both sides support
basic charging before high-level communication, state C may come earlier and the contactor may already be
closed by then. That is a note, not a requirement, and it is the ordinary way a PWM-first AC session
upgrades to `-2`. Since `EvseV2G` and `IsoMux` are deprecated in favour of this module, a station that
migrates starts refusing cars it used to charge.

## Suggested fix

Keep the last reported contactor and CP state in `TbdController`, next to `unplugged_requested`, and pass
them to each new session. Alternatively `EvseManager` could report both again when a session starts.

## Before sending

- [x] Reproduced on a release, with a control on the same build
- [x] Checked that a car which waits for `PowerDeliveryReq(Start)` succeeds
- [ ] Check the 2014 wording of the note in 8.7.4.3; what was read here is the 2022 DIS
- [ ] Re-read `main` for a fix since 2026-12-04
- [ ] Look for an existing issue in `EVerest/EVerest`
- [ ] Put it in your own words
