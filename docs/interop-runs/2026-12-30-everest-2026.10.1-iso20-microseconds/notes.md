# Interop run — the `-20` clock in microseconds

- **Date:** 2026-12-30
- **Question:** since today our car and our station write and read the `TimeStamp` of every `-20` message header in
  microseconds ([finding 2 of the run before](../2026-12-30-everest-2026.10.1-iso20-cert-install/notes.md#finding-2--our--20-header-timestamp-is-in-seconds-and-belongs-in-microseconds-corrected)).
  Does a foreign station and a foreign car agree with that clock, and is our car's power profile anchored in the
  present at last?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), station module `Evse15118D20` and car module `Ev15118`,
  and the older **2026.02.1** station, which still sends seconds. Both built from source, unmodified, in WSL.
- **Ours:** `WWCP_ISO15118`, `EVSimulatorApp` and this repository, each at its branch `iso20-timestamp-microseconds`.

## Outcome

| Arm | Who | Their clock | Session | Anchor in `PowerDeliveryReq` |
|---|---|---|---|---|
| [`eim`](sessions/eim.our-car.log) | our car, their 2026.10.1 station, DC, mutual TLS 1.3 | microseconds | ✅ complete | ✅ the present, to the second |
| [`install`](sessions/install.our-car.log) | the same, with a contract installed on the way | microseconds | ✅ complete | ✅ |
| [`d20-2602`](sessions/d20-2602.our-car.log) | our car, their 2026.02.1 station, DC, plain TCP | **seconds** | ✅ complete | ✅ |
| [`dc20`](sessions/dc20.our-station.log) | their 2026.10.1 car, our station, DC | microseconds | ✅ complete, 710 exchanges | ✅ theirs: the present |
| [`ac20`](sessions/ac20.our-station.log) | their 2026.10.1 car, our station, AC | microseconds | ✅ complete, 936 exchanges | ✅ theirs: the present |

All sessions are Scheduled mode. [`stamps.txt`](stamps.txt) has the numbers, read from the recorded frames by
[`stamps.py`](scripts/stamps.py). Every stamp of ours is later than the one before (`[V2G20-1537]`).

## Finding 1 — what "accepted since 2026-11-27" was worth

Our car's anchor was corrected on 2026-11-27, and the arms of the
[2026.10.0 run](../2026-11-26-everest-2026.10.0-forward/notes.md) completed after it. The recorded frames of those arms say
something else. In **all 25** recorded sessions with that correction the anchor had overflowed 64 bits, because the car took
the station's microseconds for seconds. The station let it pass, since it compares a profile only with the offered
slots it overlaps. So the refusal was gone, and the check it came from had nothing to look at.

`eim` and `install` are the first sessions in which their station had a profile of ours to check, and accepts it.

## Finding 2 — our station had sent their car to 1970

Their car takes its clock from the `TimeStamp` of our `SessionSetupRes`, as `[V2G20-1536]` has it. We sent
seconds, so from the second message on it stamped 1 January 1970, 00:29:55, and anchored its power profile there. That is in
the recordings of the reverse arms of 2026-11-27 (`stamps.txt`, "before"). Those sessions completed too: our station does
not check a profile against the schedule it offered. Now their car stays in the present.

## A stamp that is not the station's

In `install` one stamp of the station is earlier than the one before. It is in the final
`CertificateInstallationRes`, and it is ours: the contract service writes that message, header included, and the station
passes it on unchanged. By then the station has sent further `Ongoing` answers with later stamps. Whoever orders messages by
their `TimeStamp` has to expect this from a `-20` installation that goes through a backend.

## What is still not as the standard has it

Our car stamps with its own clock for the whole session. `[V2G20-1534]` wants SECC time, which begins with the
station's `SessionSetupRes`. With both clocks right the difference is not visible, and it was not here. A station that
counts from its own start (`[V2G20-1532]`) would see it. **Corrected the same day**
([run](../2026-12-30-everest-2026.10.1-iso20-secc-time/notes.md)).

## Running it again

In WSL, with their builds in `~/everest/dist-26101` and `~/everest/dist`, and a copy of this repository, schemas
included, in `~/i15118-ci20`:

```bash
cd ~/i15118-ci20
dotnet build ISO15118ConformanceTests.Simulation -c Release
docs/interop-runs/2026-12-30-everest-2026.10.1-iso20-cert-install/scripts/setup.sh    # once
scripts/arms.sh                                                                      # of this directory, about five minutes
python3 scripts/stamps.py ~/everest/run/26101-ci20/eim/rec-1/*.frames.log            # or any other frames log
```

The 2026.02 configuration authorizes at the plug-in. A second token takes that back, and the session then ends in a failed
cable check; hence `TOKEN=plugin` in that arm.
