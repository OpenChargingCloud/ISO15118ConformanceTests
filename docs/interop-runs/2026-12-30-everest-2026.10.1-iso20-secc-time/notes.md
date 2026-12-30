# Interop run — our `-20` car in the station's time

- **Date:** 2026-12-30
- **Question:** our car stamped every `-20` header with its own clock. The standard wants SECC time, and that begins with the
  station's `SessionSetupRes`. Two right clocks cannot show the difference. What does a real station get from a car whose
  clock is wrong, or was never set?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), station module `Evse15118D20`, and the **2026.02.1** station,
  which sends seconds. Both built from source, unmodified, in WSL.
- **Ours:** `WWCP_ISO15118`, `EVSimulatorApp` and this repository, each at its branch `iso20-secc-time`.

## Outcome

DC, Scheduled, EIM, mutual TLS 1.3. The car's clock is set with `V2G_INTEROP_CAR_CLOCK`, new here.

| Arm | The car's own clock | Stamp on `SessionSetupReq` | Every later stamp | Session |
|---|---|---|---|---|
| `clock-right` | right | the present | the station's time | ✅ complete |
| [`clock-ahead`](sessions/clock-ahead.our-car.log) | a day ahead | tomorrow | the station's time, so a day back once | ✅ complete |
| `clock-behind` | a year behind | a year ago | the station's time | ✅ complete |
| [`clock-unset`](sessions/clock-unset.our-car.log) | starts in 1970 | **0** | the station's time | ✅ complete |

[`opening.txt`](opening.txt) has the numbers, read from the recorded frames by [`opening.py`](scripts/opening.py). In each
session the stamps increase from the second message to the last (`[V2G20-1537]`). The one step back in `clock-ahead` lies
between the car's first two messages, where `[V2G20-1538]` allows it. The 2026.02.1 station was run again with a right clock
(`d20-2602` of [the run before](../2026-12-30-everest-2026.10.1-iso20-microseconds/notes.md)) and completes as well.

Where both clocks were right, the old behaviour ran through as well. It was not tried here with a wrong one.

## What changed in the car

C#, Kotlin and Swift alike:

- `SessionSetupReq` carries the car's best guess, or 0 if its clock is earlier than April 2022, when `-20` was published
  (`[V2G20-1535]`).
- From the `SessionSetupRes` the car takes the difference between the two clocks and adds it to its own from then on
  (`[V2G20-1534]` with its note 2, `[V2G20-1536]`). Its own clock is not touched, and `StationClock` still compares the two.
- A paused session hands the difference on. The resumed one opens in SECC time and does not go back, because
  `[V2G20-1538]` exempts only a newly established session. This is covered by tests, not by a live run.

## What the difference can be wrong by

The car runs behind by as long as the `SessionSetupRes` was under way. With EVerest that is noticeable: `Evse15118D20` stamps
a response when it builds it, and sends it no sooner than 100 ms after the one before (`MIN_RESPONSE_INTERVAL_MS`). So some of
our requests carry a stamp up to 89 ms *before* that of the response they follow. In the `eim` session of the run before,
where the car still used its own clock on the same machine, a response was stamped about 1 ms after the request it answers.
Now it is about 90 ms.

`[V2G20-1536]` names that response as the reference, so this stays. The first suspicion was the time our car needs to decode
its first message. Taking the arrival time before decoding changed nothing measurable, and that change was dropped.

## What is not covered

- A station that counts from its own start (`[V2G20-1532]`) is tested in process only. None of the stations here does it.
- A car whose clock was never set, at a station that stamps in seconds. `SeccTime` recognizes seconds by comparing with the
  car's own clock, so such a car takes the number for microseconds, and stamps in 1970. The station is the one that deviates.
- The Swift tests have not run. There is no Swift toolchain here; they run in the macOS CI.

## Running it again

As in [the run before](../2026-12-30-everest-2026.10.1-iso20-microseconds/notes.md#running-it-again), then:

```bash
scripts/arms.sh                                                                         # of this directory, about three minutes
python3 scripts/opening.py ~/everest/run/26101-ci20/clock-unset/rec-1/*.frames.log
```
