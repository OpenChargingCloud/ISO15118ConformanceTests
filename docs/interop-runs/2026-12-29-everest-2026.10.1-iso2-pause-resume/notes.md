# Interop run — pause and resume in ISO 15118-2, against EVerest 2026.10.1

- **Date:** 2026-12-29
- **Question:** a car pauses a `-2` session, sleeps, comes back with the old session ID. Does the other side
  take it back, and does it keep what was agreed before? Neither EVerest station had been asked, nor their car.
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), built from source, in WSL: the stations
  `Evse15118D20` and `EvseV2G`, the car `Ev15118`.
- **Ours:** `WWCP_ISO15118` `2b8823c`, `EVSimulatorApp` `91ecfcd`, this repository at `2c4902d` plus the
  harness changes below.
- One line per session, read off the frames: [`results.txt`](results.txt).

## Outcome

**Our car against their stations.** The first session charges and ends with `SessionStopReq(Pause)`. The table
says what the second one got. DC and plain TCP unless noted.

| Arm | Second session | `Evse15118D20` | `EvseV2G` |
|---|---|---|---|
| `ac`, `dc` | after three B-C-B toggles, old ID | ✅ joined, charges, ends | ✅ joined, charges, ends |
| `direct` | the same without a toggle | ✅ joined | ✅ joined |
| `long` | the same after 90 s | ✅ joined | ✅ joined |
| `eim-pnc`, TLS | paid by EIM, has a contract now | ✅ joined, offers `ExternalPayment` only | ✅ the same |
| `pnc`, TLS | Plug & Charge again | ✅ joined, charges, ends | ⛔ joined, then never authorized |
| `pnc-eim`, TLS | paid by contract, has none now | ✅ joined, offers `Contract` only, refuses EIM | ✅ the same |
| `pnc-plain` | paid by contract over TLS, returns over TCP | ◐ joined, waits for EIM until we give up | ◐ joined, `FAILED_ChallengeInvalid` |
| `wrongid` (control) | an ID the station never gave | ✅ new session | ✅ new session |
| `ended` (control) | the ID of a session that was terminated | ✅ new session | ✅ new session |
| `replug` | old ID, but unplugged in between | ✅ new session | ◐ joins the old one |
| `next`, TLS | a contract car paused and left; two EIM cars follow, ID zero | ✅ both charge | ⛔ both refused |
| `nextplain` | the same, the EIM cars over TCP | ✅ both charge | ⛔ both refused |
| `nextok`, TLS (control) | as `next`, but the contract car terminated | ✅ charges | ✅ charges |

**Their car against our station**

| Arm | Result |
|---|---|
| `rev-ac`, `rev-dc` | ✅ their car returns with the old ID, we answer `OK_OldSessionJoined`, it charges and terminates |
| `rev-pnc`, TLS | ✅ the same with the contract we installed in the first session |
| `rev-forget` (control: our station forgot the session) | ✅ we answer with a new ID, their car takes it and charges |

**What this settles.** Pause and resume in `-2` works in both directions, AC and DC, with EIM; with Plug & Charge
against `Evse15118D20` and against their car. `EvseV2G` does not resume a Plug & Charge session.

## Two defects in `EvseV2G`

Both concern the release lines only. `EvseV2G` is deprecated since 2026.10.0, and `main` removed it on 2026-12-02
(everest-core#3516). No report was drafted.

**A paused Plug & Charge session cannot be resumed** (`pnc-v2g`, 2 of 2 runs). The station joins the session,
offers `Contract`, accepts the certificate, then answers `AuthorizationReq` with `Ongoing` for 55 s and at last
with `FAILED`. [Flow](sessions/pnc-v2g.2.flow.md).

- The cause is in `EvseManager`. On `require_auth_pnc` it checks whether the charge is authorized already, which
  it is after a pause. It then clears its two waiting flags and tells the station nothing
  (`EvseManager.cpp:1158`). The branch for EIM, a few lines up, does send the answer.
- `Evse15118D20` has the same `EvseManager` behind it and resumes, because it remembers the authorization itself
  (`d2/state/authorization.cpp:107`).
- This is read in the source and fits the runs. It was not proven with a patched build.

**A contract car that pauses and leaves locks out the next EIM cars** (`next-v2g`, `nextplain-v2g`, 4 of 4
sessions). The new car sends the zero ID and gets a new session ID, but the old car's choice still holds:

- Over TLS the station offers `Contract` only, and refuses `ExternalPayment` with
  `FAILED_PaymentSelectionInvalid`. [Flow](sessions/next-v2g.2.flow.md).
- Over TCP it offers `ExternalPayment`, accepts it, then asks for the contract's challenge:
  `FAILED_ChallengeInvalid`. [Flow](sessions/nextplain-v2g.2.flow.md).

The station keeps a flag for the pause and clears it only at a `SessionStopReq`, not when the car is unplugged
(`iso_server.cpp:2495`, `v2g_ctx.cpp:216`). The refused sessions never get that far, so the second EIM car
fares like the first. How long it lasts beyond that was not tried. `nextok-v2g` shows that the pause is what
makes the difference. `replug-v2g` has the same cause.

## Observed, and not counted as defects

- **The schedule starts afresh.** On resume both stations offer tuple 1 for 86400 s again. `[V2G2-741]` wants the
  period shortened by the time that has passed. In `Evse15118D20` it follows the car's `DepartureTime` where
  there is one, and our car sends none.
- **`pnc-plain`** asks for something the standard does not foresee: over TCP there is no contract to go on with.
  `Evse15118D20` asks for EIM instead, but its `Auth` module turns the new token away
  (`NO_CONNECTOR_AVAILABLE`), since the transaction of the first session is still running.

## Three gaps of ours, fixed the same day

None of them stopped a session in the runs above.

- **Our station offered `Contract` and `ExternalPayment` on every resume.** `[V2G2-741]` allows only the option
  chosen before. Seen in all three resumed reverse arms; both EVerest stations do this right.
- **Our station offered 3600 s again** instead of what is left of them, `[V2G2-741]`.
- **Our car took `ExternalPayment` without looking whether it is on offer** when it has no contract
  (`Evcc2.cs`). Seen in `pnc-eim` and `next-v2g`: the station's refusal is right, the car should have stopped.

Run again with the fixes, second session of each arm ([`after-fix/results.txt`](after-fix/results.txt)):

| Arm | Offered on resume | Schedule | Result |
|---|---|---|---|
| `rev-ac`, `rev-dc` | `ExternalPayment` | 3571 s | ✅ charges, ends |
| `rev-pnc`, TLS, 3 of 3 runs | `Contract` | 3568 to 3571 s | ✅ charges, ends |
| `rev-forget` (control) | both, as to any new car | 3600 s | ✅ charges, ends |
| `pnc-eim-d20` | `Contract` | — | ✅ our car stops after `ServiceDiscoveryRes` and says why |
| `eim-pnc-d20` (control) | `ExternalPayment` | 86400 s, theirs | ✅ charges, ends |

What our car does right on resume: same ID, same payment option, and in AC an `EAmount` reduced by what it has
charged (22000 Wh, then 21000 Wh; `[V2G2-743]`).

## Three faults of the rig, found on the way

- **The B-C-B toggle belongs to the forward arms only.** In the reverse arms the pilot is that of EVerest's own
  idle charge point, which knows of no pause. It answered the toggle with state F, and their car then waited in
  `CableCheck` for state C until its own 40 s limit. Without the toggle `rev-dc` completes.
- **The same token twice ends a transaction.** The first run of `eim-pnc` sent it again on resume, and the
  station stopped charging in `CableCheck`, as it should. With `TOKEN=once` both stations complete.

- **The pause of the reverse arms was too short.** EVerest's idle charge point gives up 18 s after the plug-in and
  then holds the pilot in state F for about 4 s. With a pause of 8 s their car came back at that very moment, and
  whenever F came first it waited in `CableCheck` until its 40 s limit. `rev-pnc` passed above by 0.3 s; repeated,
  it failed 4 of 4 times with the fixed station and 2 of 3 times with the old one. With 20 s it passes 3 of 3.

The arms affected were repeated. `sessions/` holds the repeated runs for the first two faults, and `after-fix/`
those with the longer pause.

## Limits

- One valid run per arm, except `pnc-v2g` (two). `dc-d20` was repeated as well: in its first run our car started
  too late, because another job was loading the machine.
- Their car is told by its simulator to start again with 3600 s and 20 kWh. That it does not reduce them
  (`[V2G2-742]`, `[V2G2-743]`) says nothing about the car.
- "Charges" is the simulated hardware of EVerest.

## Harness changes

| Variable | What it does |
|---|---|
| `V2G_INTEROP_PAUSE=1` | our car ends with `Pause`; our station waits for the car to come back and records that session as well |
| `V2G_INTEROP_PAUSE=forget` | our station takes the second connection without knowing the session |
| `V2G_INTEROP_RESUME` | `<16 hex>[,<Wh>]`: our car asks for this session ID, having charged that much before |

Both fixtures now print what the frames say about a session, on lines that start with `[-2]`
([`Iso2SessionFacts`](../../../ISO15118ConformanceTests.Simulation/Interop/Iso2SessionFacts.cs)). Three offline
tests cover the pieces
([`Iso2PauseResumeTests`](../../../ISO15118ConformanceTests.Simulation/Interop/Iso2PauseResumeTests.cs)).

## Running it again

In WSL, with everest-core in `~/everest/dist-26101`, the configs of the
[`Evse15118D20` run](../2026-12-29-everest-2026.10.1-d20-iso2/notes.md) and a copy of this repository, schemas
included, in `~/i15118-pause`:

```bash
cd ~/i15118-pause
dotnet build ISO15118ConformanceTests.Simulation -c Release --artifacts-path ~/wsl-artifacts-pause
scripts/fwd-pause-arms.sh        # our car; about 80 s per arm and station, or name the arms you want
scripts/rev-pause-arms.sh        # their car; about 50 s per arm
scripts/collect-pause.sh         # logs, flows and results.txt
```

The arms share one broker, the SDP port and the simulator, so they run one after another. Keep the machine idle
meanwhile: a late car runs into the station's setup timeout.

[`sessions/`](sessions/) holds, per arm, both sides' logs, the message flow and the first frames of each session
(`.1`, `.2`, `.3`). Not in the record: private keys.
