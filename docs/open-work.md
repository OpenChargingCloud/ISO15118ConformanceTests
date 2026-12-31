# What is open

> **EVerest: ten of the drafted reports went obsolete between 2026-08-16 and 2026-11-04.** They were
> fixed upstream while we held them unsent. Nothing in the matrix changes — a fix on `main` is not a
> scenario of ours turning green — but *"has a drafted report"* no longer means *"is waiting on
> them"* for those ten. The re-read: [`2026-11-04-everest-main-resweep`](interop-runs/2026-11-04-everest-main-resweep/notes.md).
>
> **Corrected the same week: exactly one of those ten is fixed in a release.** *Fixed* in that
> re-read meant *fixed on `main`*, which is the wrong axis for a finding someone has to act on. All ten
> were then checked in the 2026.02.2 tag: **eight are live in the newest release**
> (`d20-rng-entropy`, `certificate-update`, `session-log-responses`, `d20-ac-namespace`,
> `iso20-ac-contactor-latch`, both halves of the OCSP chain, and `d20-eim-rejection`), `loop-shutdown`
> is half fixed there, and
> `paymentdetails-crash` is the one that genuinely shipped — on the day it was checked. So the drafted
> EVerest set did not shrink by ten; it shrank by one. And on `main` itself two of the ten were never
> fixed: `d20-eim-rejection`, whose `else if (pnc)` gate is still in every tree, and
> `certificate-update`, where the init call read as the fix writes none of the response's
> mandatory members. Mechanically re-checked, three trees, in the
> [reports audit](interop-runs/2026-11-05-reports-audit/notes.md). **One** of the
> ten was meanwhile reported by someone else and closed with credit to them (`paymentdetails-crash`),
> and so was one of the two that were only half fixed (`isomux` issue 3). That is what holding a report
> costs, and it is measured rather than feared now. The cross-check, including the twenty-four reports
> against seventy-two published advisories: [`2026-11-05-everest-advisory-cross-check`](interop-runs/2026-11-05-everest-advisory-cross-check/notes.md)
>
> **The other five counterparties: almost nothing moved.** One fixed, one half fixed, eighteen live —
> and `EDF-Lab/eVDriveFlow` plus all three tux-evse repositories sit at the exact commits the reports
> pinned, eVDriveFlow's untouched since 2023-04-17. For those four, holding the reports cost nothing;
> what is owed is sending them. [`2026-11-04-counterparties-resweep`](interop-runs/2026-11-04-counterparties-resweep/notes.md).

The interop matrix in [`README.md`](../README.md) says what is **proven**. This says what is not, why,
and who it is waiting on. It is the inverse of the same table and nothing else — every entry here is a
matrix cell that is not `✅`.

## How to use it, and the mistake it exists to prevent

**Do not build a to-do list out of the `## Next` sections in `docs/interop-runs/`.** Those are
snapshots taken at the end of a run. A later run closes one without touching the earlier note, so a
list assembled from them is a list of what *was* open, ordered by when it was written down — which
reads exactly like a list of what is open now.

On 2026-08-08 that produced a survey claiming mutual TLS 1.3 against eVDriveFlow was the obvious next
thing to do. It had been done on 2026-08-07 and is `✅` in the matrix. Half the other "gaps" in that
survey were the same mistake: EVerest over TLS 1.3, IsoMux over TLS, the tux-evse reverse direction,
AC against a live station, MCS — all closed on 08-05 to 08-07, all still listed as open in a `Next`
section written before them.

So: **the matrix is the state, the run notes are the history, and this file is the derived to-do.**
When a cell turns `✅`, delete its entry here. If this file disagrees with the matrix, the matrix wins
and this file is stale.

## Blocked on the counterparty

Nothing here can be moved by work on our side. Every row has a filed or drafted report.

The two EVerest AC rows that used to carry that exception are **gone as of 2026-08-13**, and how they
went is worth one line here rather than only in the run notes: they were not a counterparty wall and
they were not "their EV-side hardware simulation, which is ours to build" either. Their `-20`
`PowerDelivery` waits for a contactor *event* inside a 3 s window and remembers nothing that arrived
before it; our harness raised the car's CP line at plug-in, so their own confirmation was produced
**4,948 s early** and discarded. Moving one MQTT publish into the window turned four months of
`FAILED_ContactorError` into five complete sessions, AC and AC_BPT, with a control that still fails
([`…-d20-ac-contactor-window`](interop-runs/2026-08-13-everest-d20-ac-contactor-window/notes.md)).
**The entry described the wall confidently and described it wrong** — which is the argument for this
file naming a mechanism rather than a verdict, and for re-reading one before quoting it.

| | Counterparty | State | Waiting on |
|---|---|---|---|
| **Pause / Resume, -20** | Josev | ⛔ `EV→` | Their `-20` `SessionSetup` compares the resumed session ID against the *live* connection instead of the preserved context, which its `-20` states never fill — so `OK_OldSessionJoined` is unreachable. Six-line fix, mirroring their own working `-2` branch. Filed: [`josev-iso20-pause-resume.md`](reports/josev-iso20-pause-resume.md). |
| **DC Scheduled / Dynamic, -20** | eVDriveFlow | ◐ | `hasattr` used as a presence test on an `Optional[int]`, so our legally omitted `TargetSOC` overwrites theirs with `None`. Filed: [`evdriveflow-headless-session.md`](reports/evdriveflow-headless-session.md). **The forward half stopped needing a patched station on 2026-08-15** — see below — and the wall it now ends at is the same family a third time: `process_dc_charge_loop_request.py:114` dereferences the optional `DisplayParameters`, which our car legally omits, so their station raises on a request that is correct in every respect. Added to [`evdriveflow-service-discovery-filter.md`](reports/evdriveflow-service-discovery-filter.md) rather than filed separately. |
| **Renegotiation, -2** | EVerest | ⛔ `EV→` | **Re-run 2026-08-15 with the fix, and the wall moved; the deciding arm ran 2026-08-16 and it is theirs.** Their station accepts the renegotiated `CableCheckReq` — four `OK`s — where the pre-fix car still gets `FAILED_SequenceError`; the session then dies inside their `EvseManager`, whose `cable_check()` **verifies** the DC link is below 60 V rather than establishing it, and raises `MREC11CableCheckFault` → `Inoperative`, which costs the *following* sessions too (on 2026.02; **2026.10.0 clears it at the unplug and serves the next session**, 2026-11-27, [run](interop-runs/2026-11-27-everest-2026.10.0-findings-live/notes.md#evsemanager-renegotiation-supply-still-fails-no-longer-sticks)). `EVReady = false` changes nothing — nothing in that path reads it — and their `ChargeProgress = Renegotiate` publishes nothing where `Stop` publishes `current_demand_finished`, the event their manager binds to `powersupply_DC_off()`. **The forty-ninth filing**: [`everest-evsemanager-renegotiation-supply`](reports/everest-evsemanager-renegotiation-supply.md), [run](interop-runs/2026-08-16-everest-cablecheck-renegotiation/notes.md). <br>**On the successor module it is repaired** (`Evse15118D20`, 2026.10.1, 2026-12-29): 4 of 4 with a car that takes 500 ms per request, and still ⛔ 2 of 2 with ours at full speed, through a race in `EvseManager` ([run](interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/notes.md)). |
| ~~**Renegotiation, -2** (as filed)~~ | ~~EVerest~~ | ~~⛔ `EV→`~~ | **Withdrawn 2026-08-15: their station is right and ours is not.** The DC state table goes `ChargeParameterDiscovery` → *Wait for CableCheckReq* (`[V2G2-565]`, `[V2G2-582]`) with no renegotiation exception, so `FAILED_SequenceError` is the correct answer to a `PowerDeliveryReq` that skipped `CableCheck` and `PreCharge`. The report leaned on Annex I, whose diagrams are **AC**. [Withdrawn filing](reports/everest-evsev2g-renegotiation-cablecheck.md), reasoning in [`normative-basis.md`](normative-basis.md); the defect moves to *Ours to fix*, below. Nothing here is blocked on EVerest. |
| **TLS 1.2 unilateral, -2** | tux-evse | ⛔ pinned | Their configs offer neither suite ISO 15118-2 prescribes. Filed: [`tux-evse-tls.md`](reports/tux-evse-tls.md). |
| **CertificateInstallation, -20** | Josev · EVerest | ◐ | Both send a real signed request — SwitchEV's on 2026-07-22, EVerest's `PyEvJosev` on 2026-08-08 with its own OEM root. Our response is decoded and its model validated, its signature is not looked at, and then each ends at the same `NotImplementedError`: the fork inherited the gap. Nothing to file that the upstream code does not already say out loud. |

## `-2` on EVerest's successor module

`EvseV2G` and `IsoMux` are deprecated from 2026.10.0. `Evse15118D20` replaces both and was run in `-2` for
the first time on 2026-12-29, against 2026.10.1: AC, DC, TLS 1.2 and Plug & Charge all complete
([run](interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/notes.md)). Left open by that run:

- ~~**Certificate installation and update with our MO backend** behind this module.~~ **Done the same day**, both
  relayed byte for byte ([run](interop-runs/2026-12-29-everest-2026.10.1-station-signatures/notes.md)). Left of it: the `-20` installation, which the
  module relays too: ~~our backend answers `-2` only~~ **done 2026-12-30** ([run](interop-runs/2026-12-30-everest-2026.10.1-iso20-cert-install/notes.md)). It found our car taking the
  station's "not yet" for the contract, corrected in C#, Kotlin and Swift.
- ~~**Pause and resume in `-2`**, untried against either module.~~ **Done the same day**, both directions, 32 arms
  ([run](interop-runs/2026-12-29-everest-2026.10.1-iso2-pause-resume/notes.md)). This module resumes with EIM and with Plug & Charge. `EvseV2G` never
  authorizes a resumed Plug & Charge session, and a contract car that pauses and leaves locks out the next EIM car;
  `main` has removed that module, so both concern the release lines only and no report was drafted. What it found in
  us is in *Ours to fix*.
- **AC_DER:** no session layer on our side. What one would take is in
  [`ac-der-scoping.md`](ac-der-scoping.md); its second step needs a decision first.
- **DIN 70121:** the module offers it, our stack has no session layer for it, and none is planned here.

## Never verified by anything but us

The matrix marks these `◐` because a peer *consumed* what we sent. Nothing checked it. That is a
weaker claim than it looks and worth separating from "untested".

- **Signed tariffs, -20** (Josev) — their AC EVCC consumed our signed `AbsolutePriceSchedule`; nothing
  external verifies the signature as a whole. Since 2026-12-29 its ECDSA half is checked over the octets of
  Josev's codec, with the `sha256` it always writes put right by us
  ([run](interop-runs/2026-12-29-josev-station-signatures/notes.md)). **And as of 2026-08-11 nothing can**: the one remaining candidate,
  EVerest, sends no price schedule of its own and its EV is Josev's. See *Structural*, below. Its newer car,
  `Ev15118`, takes our signed tariffs in both protocols and does not look at the signature either
  ([run](interop-runs/2026-12-29-everest-2026.10.1-station-signatures/notes.md)).
- **Renegotiation, -20** (Josev) — their EV sends a real `SessionStopReq(ServiceRenegotiation)`
  [V2G20-1477] and then drops the link anyway — their `SessionStop` state sets `next_state = ServiceDiscovery`
  without building the request that state needs, and their framework raises on it. Filed:
  [`josev-iso20-renegotiation.md`](reports/josev-iso20-renegotiation.md).
- ~~**Plug & Charge, -2** (EVerest) — chain accepted and our signature verified, but their SIL has no
  contract-validating backend, so nothing decides whether the contract is *good*.~~
  **Closed 2026-08-13 by building the backend.** It was never a missing capability of theirs: EVerest
  delegates the contract decision to whoever is wired as `token_validator`, which in a real deployment
  is the CSMS through their OCPP module and in their SIL is `DummyTokenValidator` returning a constant
  from its own config file. So the hole was in *our* rig, and closing it needed no patch to theirs —
  [`contract-validator-arm.sh`](../tools/interop-everest/contract-validator-arm.sh) starts the station
  with that module withheld (`--standalone`) and answers on its topics over MQTT with their own
  `everestpy`, which is what their `everest-testing` `ProbeModule` does.
  <br>**Both halves are now measured** ([run](interop-runs/2026-08-13-everest-contract-validator/notes.md)).
  What their station hands over: one call per session carrying the eMAID off the leaf's CN, the
  three-certificate chain in PEM, and `connectors` added by `EvseManager`. What it does with an answer:
  `Accepted` carried a `-2` PnC session **past `Authorization` for the first time in this project**, on
  to `ChargeParameterDiscovery` and `CableCheck` — and on **2026-08-16 through it**: 81 charge-loop
  iterations, 30,16 kWh, 20 % → 70 %, in 96 s of wall clock, the first `-2` Plug & Charge session here
  that actually charged. The `CableCheck` wall was a rig fault of ours, not theirs and not PnC's — the
  SIL car plugged in before the manager, so `EvseManager` ended in `MREC11CableCheckFault` →
  `Inoperative` ([run](interop-runs/2026-08-16-everest-iso2-pnc-charge/notes.md)). `Invalid` +
  `certificate_status: CertificateRevoked`
  produced **`AuthorizationRes = FAILED_CertificateRevoked`**, which no configuration of their SIL can
  reach — `DummyTokenValidator` cannot set `certificate_status` at all, so `evse_managerImpl.cpp:386`
  fills in `value_or(Accepted)` and that branch is dead.
  <br>**And the reason every earlier PnC run dead-ended was one missing connection, not the missing
  backend.** `EvseManager` republishes the contract token through its own `token_provider`
  implementation, and only `config-sil-ocpp-pnc.yaml` and `config-sil-ocpp201-pnc.yaml` connect that to
  `auth`; everywhere else it is published to a variable nobody subscribed to and the session runs to
  `auth_timeout_pnc`. `PaymentDetailsRes` is `OK`, the signature verifies, and then 366 polls and
  `FAILED`, with no token in any log. Not a defect — their plain SIL configs are simply not PnC
  configs — but a fact about driving their harness, now in the
  [harness README](../tools/interop-everest/README.md).
  <br>**Still not verified by anything but us:** whether the *contract* is good. Nothing on either side
  of this checks that, and nothing can while the decider is a test double — the arm proves their
  station asks correctly and carries the verdict correctly, which is the whole of what a backend is
  answerable for. ~~One observation left deliberately unfiled: `iso15118CertificateHashData` came back
  **absent** on a chain that verified (`OcspCache::lookup: not in cache`), so a backend is handed no
  revocation material at all.~~ **Measured 2026-11-27, and the reading was wrong.** The chain had never
  verified: their `verify_contract_cert_chain` defaults to `false`, and no config here set it. The
  `OcspCache` line is the TLS handshake's, for their own chain. With the flag on, 2026.10.0 hands the
  backend three hash-data entries, one per certificate of the contract chain. So it never depended on
  [`everest-evse-security-ocsp-dropped`](reports/everest-evse-security-ocsp-dropped.md)
  ([run, finding 2](interop-runs/2026-11-27-everest-2026.10.0-iso2-pnc/notes.md)).
  <br>**The same run put `-2` PnC on the release.** The 2026-11-26 forward run had it stalled in
  `Authorization` and blamed the missing validator. It was the `token_provider` hop above, missing from
  that one config. With it: 2 of 2 against their own dummy, 30,16 kWh with ours, and
  `FAILED_CertificateRevoked` carried 2 of 2.
  <br>**The arm's second run turned into the forty-fifth filing.** Pointed at their `-20` station it
  found that a *rejected* verdict reaches `Evse15118D20` not at all — `EvseManager` forwards them for
  Plug & Charge only, and that module offers no PnC — so their station answers `Ongoing` for 180 s and
  then the wrong code, where `[V2G20-2230]` allows 1,5 s. The `-2` control run the same day is what
  makes it sendable: `EvseV2G` does the identical thing and is **right** to, because `[V2G2-854]`
  inverts the rule. [`everest-d20-eim-rejection`](reports/everest-d20-eim-rejection.md),
  [run](interop-runs/2026-08-13-everest-d20-eim-rejection/notes.md). ~~**Fixed upstream by
  2026-11-04**~~ **Not fixed — corrected 2026-11-06.** `handle_authorization_response` now sends the
  control event whatever the verdict, but `EvseManager`'s `} else if (pnc) {` gate, still present on
  `main` and in 2026.02.2, never calls it with an EIM verdict. The filing is live as written, and the
  180 s wait is still what an EV gets ([reports audit](interop-runs/2026-11-05-reports-audit/notes.md)).
  **On 2026.10.0 the wait is 55 s** (`TIMEOUT_ONGOING`), measured 2026-11-27; the gate is unchanged
  ([run](interop-runs/2026-11-27-everest-2026.10.0-findings-live/notes.md#d20-eim-rejection-the-tail-is-55-s-now)).
- **Metering confirmation, -20** (nobody) — not in the matrix because no counterparty has it: no
  independent stack signs or verifies a `MeteringConfirmationReq` today, so the signed fragment is the
  reference encoder's choice (cbV2G's `iso20_exiFragment`) and has not been met on the wire. **Recorded
  in the corpus on 2026-11-27** as `iso20-dc-pnc-meterconfirm`: our car and station, two confirmations
  on the `0x8102` side stream, each signed by the car over a reading the station's meter signed — the
  first recording with two signers in one message, which took a digest-aware comparison to replay
  (`SignedFrame.WithSignatureFrom`). **The ports answer it too since 2026-11-27**: the Kotlin and
  Swift cars sign and send the confirmation, and both replay the trace byte for byte with their own
  signatures verified against the corpus key; both also verify C#'s recorded confirmations, digest
  included, under their own encoders. The four bridges route `0x8102` and the event corpus carries
  the session. **And over TLS since 2026-11-27**: our station and car with the BouncyCastle backend,
  TLS 1.3 and P-521 mutual, a P-521 contract, two confirmations per session, every check `OK`, 2 of 2
  ([run](interop-runs/2026-11-27-iso20-dc-pnc-meterconfirm-tls/notes.md)). **Every chain to a root, the
  same evening**: a hierarchy from the stack's PKI builder with the three Annex C anchors. The car's TLS
  chain anchored at the OEM root, the contract at the MO root, and the station's TLS chain at the V2G
  root, with both confirmations `OK`, 3 of 3. A wrong root on the car's side ends the handshake
  (`bad_certificate`). A missing MO root on the station's side rejects the contract chain. The station
  still authorizes, by design, but since the same evening it refuses the first confirmation
  `FAILED_MeteringSignatureNotValid` under `--require-metering-confirmation`. Before WWCP_ISO15118#58
  (in *Ours to fix*), it answered both `OK`
  ([run](interop-runs/2026-11-27-iso20-dc-pnc-meterconfirm-tls-chain/notes.md)). Still ours alone, so
  still in this section.
  **The `-2` twin was recorded on 2026-11-27** as `iso2-ac-pnc-meter`. Our AC Contract session runs
  at a station with a signing meter. The `ChargingStatusRes` asking for a receipt carries the meter's
  `SigMeterReading`, and the car's signed `MeteringReceiptReq` echoes it. `SignedFrame` handles the
  `-2` receipt with the same digest-aware comparison as the `-20` confirmation. The limit check is
  now `OnlyTheMeteringMessagesAreSignedOverAMeterSignature`. `TheCarsReceiptSignsTheReadingItWasShown`
  checks the echo, both signatures, and that a swapped reading breaks the digest. The bridge event
  corpus carries the session. **The ports replay it too since 2026-11-27**
  ([EVSimulatorApp#49](https://github.com/OpenChargingCloud/EVSimulatorApp/pull/49), merged as `a331588`):
  the Kotlin and Swift cars run the trace with their own receipt signatures verified against the corpus
  key, and both read C#'s recorded receipt under their own decoder. The echoed `MeterInfo` matches the
  one shown, the meter signature verifies, and the digest holds and breaks on a swapped reading. Kotlin
  passes `port-gates.sh`; Swift passed in macOS CI, 270 tests and the three that name the trace among
  them. **And the case without a record since 2026-11-28**: `iso2-ac-pnc-norecord` asks for a second
  receipt with no `MeterInfo`, the shape EVerest 2026.10.0's one-shot flag produces. The C# car and
  both ports answer it over the last record the station sent (C# since `8e6fd3e`, the ports since the
  same change was ported), and `AReceiptAskedForWithoutARecordSignsTheLastOne` checks the record and
  that the session reaches `SessionStop`. It is recorded without a meter, see *Ours to fix*.
  **The metered shape since 2026-11-28 as well**: `iso2-ac-pnc-meter-norecord` is EVerest's case
  itself, a signing meter whose reading every other `ChargingStatusRes` carries, and one receipt
  request without it. The car's second receipt echoes the last reading, the meter's `SigMeterReading`
  included, and `AMeteredStationsBareReceiptRequestSignsTheLastReading` checks that echo and both
  signatures. Recording it showed what that shape means for the backend: the station books the
  withheld iteration too, so its OCPP record holds one signed reading the car never saw and never
  signed a receipt over. `TheBareReceiptRequestWithholdsOneReadingFromTheCarOnly` holds it to exactly
  that one; every other reading is the same 64 bytes on both sides. The Kotlin car replays the trace
  and verifies C#'s two receipts under its own encoder in `port-gates.sh`; the Swift twin of both
  checks runs only in macOS CI.
- **A vehicle that stops over the meter, -20** (nobody) — not in the matrix for the same reason: no
  counterparty sends a reason in `SessionStopReq` or reads one. **Built and recorded 2026-11-28.**
  With `--stop-on-meter-deviation 5`, our cars compare every station reading with their own count.
  Once one strays further than 5 % (never under 10 Wh), the car ends the charging after that iteration.
  In -20 it gives the reason in the one place ISO 15118-20 has for one: `EVTerminationCode`
  `urn:openchargingcloud:EVTerminationCode:MeteringDeviation` and the four figures in
  `EVTerminationExplanation`. No code is defined yet, so the URN is ours. A -2 car stops the same way and
  keeps the reason itself, because its `SessionStopReq` has no field for one.
  It keeps confirming what the station asks it to confirm (`[V2G20-1084]`).
  The station's fault switch is `--meter-scale`: the meter misreads by that factor and signs what it
  misread.
  - **Recorded as** `iso20-dc-eim-meter-deviation`: a meter reading 10 % high, 880 Wh against the car's
    800. The C#, Kotlin and Swift cars replay it byte for byte, the explanation text included, which is
    therefore the cross-language contract.
  - **The tests:** `TheVehicleThatStoppedOverTheMeterSaysSoInItsSessionStopReq` pins the text and checks
    that no other -20 trace gives a reason. With the stop removed, the stack tests and the Kotlin
    replay fail.
  - **Open:**
    - how a foreign station takes a reason it has no code for;
    - whether any station keeps it. OCPP 2.1's device model has `ConnectedEV.ChargingState`, described as
      the `EVTerminationCode` to signal an error condition, and no station we know fills it.

## Untested, and nothing is stopping us

The honest backlog. No counterparty defect in the way, no missing capability on our side that is known.

- ~~**`-20` Plug & Charge against EVerest 2026.10.0, forward.**~~ **Run 2026-11-27, ✅ 3 of 3** after
  three fixes of ours (*Ours to fix*, below). The expected validator wall did not appear: `-20` asks
  `DummyTokenValidator` through the same `token_provider` hop `-2` needs (corrected 2026-11-27: the `-2`
  config of that run lacked it, [`…-iso2-pnc`](interop-runs/2026-11-27-everest-2026.10.0-iso2-pnc/notes.md)).
  What it needed was a P-521 contract chain, since the release's own MO
  test PKI is P-256 and fails its station's `-20` profile check
  ([run, finding 4](interop-runs/2026-11-26-everest-2026.10.0-forward/notes.md#finding-4---20-plug--charge-three-defects-of-ours-and-a-test-pki-that-cannot-pass-its-own-check)).
- ~~**Energy that actually flows back, `-20` BPT.**~~ **Done 2026-11-28, the same day it was written**
  (WWCP_ISO15118#60, EVSimulatorApp#77, and the recorder in #180). In a bidirectional Dynamic session our DC station serves a
  negative current (`Secc20Dc.DischargeCurrent_A`), and our AC station asks with a negative
  `EVSETargetActivePower` (`Secc20Ac.DischargePowerW`), which all three cars follow from the next
  loop on (`[V2G20-1825]`). Negative is the direction from the vehicle (`[V2G20-1034]`, `[V2G20-1035]`).
  The meter's discharge register rides in `BPT_DischargedEnergyReadingWh` and is signed with the charged
  one under a second layout, `V2G-METER-2`, in C#, Kotlin, Swift, the app and the OCPP record. Two
  traces hold it, `iso20-dc-eim-bpt-discharge` and `iso20-ac-eim-bpt-discharge`, and in both every car's
  count equals charged minus discharged. Scheduled mode, where the EV names the setpoint, followed the
  same day in loopback (two entries down); a counterparty, the next entry.
- ~~**Discharge against EVerest, both directions.**~~ **Run 2026-11-28 against 2026.10.0, `-20` Dynamic**
  ([run](interop-runs/2026-11-28-everest-2026.10.0-discharge/notes.md)).
  - **DC goes both ways.** Their car took our −100 A for 692 loops. Their station, told to export by one
    negative `set_limit_watts` to their API module, settled at −25 A at 200 V, which is exactly the
    −5 000 W asked for, for 278 loops.
  - **AC forward goes too.** Their station asked for −5 000 W and our car followed from the next loop.
  - **AC reverse does not discharge.** Their SIL car reports a fixed +11 040 W whatever the target. Its
    simulator never reads the target, so it is not their protocol stack.
  - Every session reached `SessionStop` with every response `OK`. The run left one item of ours (*Ours to
    fix*, below) and two fixture changes: `V2G_INTEROP_DISCHARGE`, and the battery reaching the `-20` car.
  - Still not covered against anybody: Scheduled-mode discharge, and an AC car of theirs that follows a
    target.
- **Scheduled-mode discharge.** ~~Untested~~ **In the stack and in loopback since 2026-11-28
  (WWCP_ISO15118#64), and recorded and ported the same day; not yet against anybody.**
  - **What exists.** In a bidirectional Scheduled session our stations put a `DischargingSchedule` beside
    the charging one in the tuple (`[V2G20-1319]`): one hour at minus `Secc20Dc.DischargeCurrent_A` × 400 V
    or `Secc20Ac.DischargePowerW`, with a flat `PriceLevelSchedule` (`[V2G20-2176]`, `[V2G20-2168]`).
    Our C# cars give back inside it when `Evcc20Base.ScheduledDischargePowerW` says so, since in this
    mode the car chooses (`[V2G20-1547]`, `[V2G20-1559]`). The discharge is granted once, at
    `PowerDelivery`, as the smaller of what the car wants and the slot active then. The `EVPowerProfile`
    projects it as negative entries following the discharging schedule. DC asks for a negative
    `EVTargetCurrent`, AC reports a negative `EVPresentActivePower`, and both go to zero at an empty pack.
  - **A hole it closed.** `Secc20Dc` had served any negative Scheduled `EVTargetCurrent` as asked, BPT or
    not, at a station that had offered nothing. Now it serves one only inside an offered schedule, and
    as zero otherwise.
  - ~~**Open, ours:** a recorded trace.~~ **Recorded 2026-11-28** as `iso20-dc-eim-bpt-sched-discharge`
    and `iso20-ac-eim-bpt-sched-discharge`: the stations of the Dynamic discharge traces (100 A at
    400 V, 11 kW) offer −40 kW and −11 kW, and the car gives back 20 kW and 5 kW inside them. So the
    profile is negative, DC asks for −50 A in every loop, AC reports −5 kW, and the meter's discharge
    register rises and is signed over both registers. `InScheduledModeTheCarGivesBackInsideTheSchedule`
    holds the offer and the car's figures to the wire. The Kotlin and Swift cars give back the same
    way (`scheduledDischargePowerW`) and replay both traces byte for byte. Their count matches the
    station's registers at −999 Wh and −249 Wh. Without the discharge the replay diverges at
    `PowerDeliveryReq`, and with the setpoint port taken out at the first charge loop. The OCPP
    record and `Bridge.events.json` grow by these two sessions only, and every other trace is
    byte-unchanged. Swift runs only on macOS CI.
  - **Open, against a counterparty:** EVerest's station would have to offer a `DischargingSchedule`, and
    their SIL car would have to choose one. Neither has been looked at.


**Two rows opened on 2026-08-13 by closing something else, and one closed the same evening.** Until that
morning the `-20` AC cells were behind a wall, so nothing beyond them could be listed here at all; once
AC and AC_BPT ran
([`…-d20-ac-contactor-window`](interop-runs/2026-08-13-everest-d20-ac-contactor-window/notes.md)),
ordinary untested work appeared behind them:

| | Counterparty | Note |
|---|---|---|
| ~~**AC over TLS, -20**~~ | ~~EVerest~~ | **Run the same evening — AC 2/2 and AC_BPT 2/2 over mutual TLS 1.3**, their `Handshake complete!` and `Verify certificate result is okay`, contactor window unchanged at +832…1048 ms because the handshake is spent before `PowerDelivery`. That was the run that mattered: every AC session before it was plain TCP, which `[V2G20-1237]` and `[V2G20-2356]` both forbid, so the cells were green for a transport the standard does not allow. [`…-d20-ac-tls13`](interop-runs/2026-08-13-everest-d20-ac-tls13/notes.md). |
| ~~**A recorded reverse AC run**~~ | ~~EVerest~~ | **Run the same evening, and it was the most productive hour of the day.** Their EV discovered our station over SDP, negotiated `-20:AC` and charged — 56 exchanges, all `OK`, 44 charge loops to `SessionStop`. It found **a defect of ours** (the reverse fixture defaulted its SAP catalogue to DC, so every reverse `-20` run ever made announced DC-only) and **a measurement of theirs** (their EV paces the AC charge loop at ≈532 ms, against the 500 ms `[V2G20-1500]` allows a station to wait — 2 of 2 strict runs die on the first loop). [`…-d20-ac-reverse`](interop-runs/2026-08-13-everest-d20-ac-reverse/notes.md). |
| ~~**The EVCC half of Tables 216/217**~~ | ~~—~~ | **Decided 2026-08-13: the EVCC is bound, and to a *performance* criterion rather than an error one.** Table 216 gives `V2G_EVCC_Sequence_Performance_Time` one row — `AC_ChargeLoopReq`, **0,25 s** — and `[V2G20-1499]` makes implementing it a *shall*; Figure 212 draws that span from response-received to next-request-sent and its legend separates *Performance Time (Performance Criteria)* from *Timeout (Error Criteria)*, which is the SECC's 0,5 s. So their EV's ≈532 ms misses the car's own performance time by **2,1×**, and the abort belongs to the station, where `[V2G20-443]` does make it an error. Written up in [`normative-basis.md`](normative-basis.md), including the absence it turned up: there is no general clause starting the EVCC's sequence timer, only the SECC's. |
| ~~**`-2` AC over TLS 1.2**~~ | ~~EVerest~~ | **Run 2026-08-14 — four sessions, 13/13 `OK` each**, against `EvseV2G` with one line changed (`tls_security: force`). Their transport is conformant where it matters: TLS 1.2 with `TLS_ECDHE_ECDSA_WITH_AES_128_CBC_SHA256`, one of the two ISO 15118-2 prescribes, and they send their **whole chain** where `Evse15118D20` sends a bare leaf. `-2` TLS is unilateral, so it needed no vehicle credential and no PKI regeneration at all. It also found a defect **of ours** — see *Ours to fix*, closed the same hour. [`…-iso2-ac-tls12`](interop-runs/2026-08-14-everest-iso2-ac-tls12/notes.md). |
| ~~**Reverse over TLS**~~ | ~~EVerest~~ | **Run 2026-08-14, and the reason it had never run was ours.** `InteropEnvironment.ServerTlsOrNull` has existed since the tux-evse runs and the eVDriveFlow reverse fixture uses it; the EVerest one built a plain listener and advertised `tls: false` as a constant — so *"the reverse direction has never run over TLS"* was a statement about our harness that read like one about the counterparties. With two lines changed: their EV discovered our station over SDP with the TLS byte, handshook **mutual TLS 1.3**, presented an OEM vehicle certificate of its own, and charged — 56 exchanges, all `OK`, 43 charge loops. [`…-d20-ac-reverse-tls`](interop-runs/2026-08-14-everest-d20-ac-reverse-tls/notes.md). |

**That table is now empty**, which has not been true since it was written. What replaced it is one
observation the same run left behind, recorded as a candidate rather than a filing: **their `PyEvJosev`
asked for TLS in its SDP request, was answered `NoTLS`, and ran an ISO 15118-20 session over plain TCP** —
the requirement `[V2G20-1237]` puts `-20` in the TLS 1.3 row alone, and it is the same one our own EVCC
was fixed against on 2026-08-10. It is not filed because this run configured their car and then offered
it the downgrade; the arm that would settle it is a **station of theirs** answering `NoTLS` to a `-20` EV,
which is a different run and a cheap one.
<br>**Run 2026-11-27 against 2026.10.0, and it is theirs.** `PyEvJosev` is gone from the release, so the
EV is `Ev15118`, against their own `Evse15118D20` with `ENFORCE_NO_TLS`. With `tls: prefer` it asks for
TLS, gets `0x10`, connects over plain TCP and offers `-20:DC` first. Its offer is narrowed after a TLS
handshake and not on plain TCP. `require` refuses, and a TLS station gets TLS 1.3. The station warns;
the car does not. **The fiftieth filing**:
[`everest-ev15118-plaintext-iso20-offer`](reports/everest-ev15118-plaintext-iso20-offer.md),
[run](interop-runs/2026-11-27-everest-2026.10.0-notls/notes.md).

**The table emptied and then produced work that was not in it.** `AC_BPT` in reverse — carried only in
the 08-13 run note's `Next`, never in this file — ran the same afternoon and is the half of BPT no
forward run can produce: **their car chose our bidirectional service**, rather than answering a request
in which we had ranked it first
([`…-d20-ac-bpt-reverse`](interop-runs/2026-08-14-everest-d20-ac-bpt-reverse/notes.md)). It cost one
line in their config and one guard in ours, and it left an obvious next — **`DC_BPT` in reverse**, the
same one-line change against `Secc20Dc`'s `{ 2, 6 }` with the guard already covering it. **Run the same
hour**, and it is the first this week that cost no code at all: their EV picked service 6 and drove the
whole DC sequence, CableCheck and PreCharge and WeldingDetection included, plain and over mutual TLS 1.3
([`…-d20-dc-bpt-reverse`](interop-runs/2026-08-14-everest-d20-dc-bpt-reverse/notes.md)). Writing it here
rather than in a run note's `Next` is what made it get done, which is the argument for this file.

**`←SECC` in Dynamic control mode ran 2026-08-15**, with a Scheduled control arm that switches with the
offer — three sessions identical in every count, differing only in the mode
([`…-dc-dynamic-reverse`](interop-runs/2026-08-15-everest-d20-dc-dynamic-reverse/notes.md)). It needed a
property the station had never exposed, which is the **fourth** instance in three days of *a value our
own side already held that no caller could reach*. That pattern now has more instances than any
counterparty defect found in the same period, and it is worth treating as the thing to look for rather
than as a run of bad luck.

**Dynamic over AC ran the same day**, with its own Scheduled control — and it closed a loose end rather
than just filling a cell. The three arms are 56 exchanges each and differ only in composition, and lined
up with the two earlier AC reverse runs they give an invariant across five sessions: **`PowerDelivery`
before the loop plus charge loops = 45, every time**. The extra `PowerDeliveryReq` first noted on 08-14
and withdrawn the same day is readiness polling — our own `PowerOn` phase self-loops for it — never the
transport, and Dynamic only makes it larger
([`…-ac-dynamic-reverse`](interop-runs/2026-08-15-everest-d20-ac-dynamic-reverse/notes.md)).

**`AC_BPT` in Dynamic ran the same day**, completing all four AC charge-loop control-mode variants against
a live peer — and refuting the explanation the run before it had offered
([`…-ac-bpt-dynamic-reverse`](interop-runs/2026-08-15-everest-d20-ac-bpt-dynamic-reverse/notes.md)). Two
inferences withdrawn in two days from one three-line observation, both hedged when written, both refuted
by the next run rather than by re-reading. The invariant underneath never moved. **The rule worth keeping
is narrower than "hedge more":** an explanation offered for a difference between two runs is a hypothesis
about the next ten, and this file should treat it as one.

**The reverse `-2` run over TLS 1.2 closed the list on 2026-08-15**, and it was the least routine item on
it. Their car authorizes by **EIM over plain TCP and by Plug & Charge over TLS** — `-2`'s own *no
Contract without TLS* rule, applied by the car rather than by the station this project met it from in
August. It needed no PKI regeneration at all
([`…-iso2-ac-reverse-tls12`](interop-runs/2026-08-15-everest-iso2-ac-reverse-tls12/notes.md)).

**It also opened something that belongs here rather than in a run note.** Every inbound Plug & Charge
result in this matrix — both protocols, every reverse run — was recorded with the contract chain
**unvalidated**: `Secc2` and `Secc20Base` have carried a `ContractChainValidator` since they verified
signatures, and no interop run could set it, so what was checked was the signature against the leaf the
car presented. `V2G_INTEROP_CONTRACT_ROOTS` now reaches it and the `-2` run above is anchored at
EVerest's MO root, with a negative control.

**The `-20` EVerest cell was re-taken the same evening** — *chain trusted, anchored at `CN=MORootCA`*,
their EV's own `SubCertificates` walked to it, against a control at the V2G root that refuses the chain
while the signature still verifies
([`…-d20-reverse-pnc-chain`](interop-runs/2026-08-15-everest-d20-reverse-pnc-chain/notes.md)). It cost
one more line: `PnCAuthResult` had carried `Chain` all along and the `-20` report printed the three
signature checks without it — **the sixth instance in three days** of a value our own side already held
that no caller could reach.

**What was left of this was one other stack's PKI.** Josev's two `←SECC` Plug & Charge cells carried
exactly the claim the EVerest one carried this morning, and the matrix marked them `◐` rather than `✅`.
Closing them was the same single variable pointed at their own MO root. **Earlier recordings are not
retroactively upgraded** — what changed is that the claim can now match a run that validated the chain,
not that the old runs did.

**Both closed the same night**, `-2` over unilateral TLS 1.2 and `-20` over mutual TLS 1.3, each
with a control that refuses the chain while the signature still verifies
([`…-josev-reverse-pnc-chain`](interop-runs/2026-08-15-josev-reverse-pnc-chain/notes.md)). **That closes
the item outright: every inbound Plug & Charge result in the matrix is now anchored** — Josev's two,
EVerest's `-20`, and EVerest's `-2` from the same day. There is no fifth.

> **Withdrawn 2026-08-15, hours after it was written.** Both notes of that day, this section, and the
> matrix footnote said the eVDriveFlow `←SECC` PnC cell was the last one carrying the weaker claim. **It
> does not exist.** They implement no Plug & Charge — established by [source audit on
> 2026-08-11](interop-runs/2026-08-11-edf-pnc-source-audit/notes.md), recorded under *Structural* further
> down **this same file**, and shown in the matrix as `— they implement none` since. The error was not a
> stale claim overtaken by events; it was written already contradicted, four days late, by a document one
> screen away. Corrected in place rather than deleted, because *"the last one left"* is precisely the kind
> of sentence that gets believed on re-reading.

The Josev pair also cost nothing in code, and that is the finding rather than a
footnote: the station has had `--trust-roots` since 2026-08-08 and every Josev Plug & Charge run is dated
2026-07-22, so those cells were not blocked on anything — **the claim outlived the run that earned it by
six weeks, and nothing flagged it.** A capability the harness gains does not reach back through the
matrix, which is a second staleness mechanism beside *a value no caller could reach* and needs a
different guard: when a knob lands, the cells older than it are the ones to re-take.

The same run picked up an open question nobody asked for. Their car's **TLS client** credential is
validated for the first time (`--require-client-cert` had been running accept-any) and anchors at their
**OEM** root — right class per `[V2G20-2331]` and clause 7.3.1, and the inverse of what an EVerest
station did. But the leaf is `CN=OEMProvCert`, the provisioning certificate, where `[V2G20-2339]` puts a
vehicle certificate. **Not filed and not dismissed**: it needs their fork read beside upstream, and the
row in [`josev-cross-validation.md`](josev-cross-validation.md) says exactly that.

The item that closed took **three attempts, all of them ours**: a client chain one certificate short, a
set of leftover credentials that could not have fitted, and their one-shot SDP. Each is written up in
the run note rather than smoothed away, and two became [`tls-pki-setup.sh`](../tools/interop-everest/tls-pki-setup.sh)
and its restore twin, so the next TLS run starts from a script instead of from a run note.

**The eVDriveFlow forward direction stopped depending on a patched station the same day**, which is not
a matrix cell moving but is the caveat under one going away. Every `EV→` session against their SECC since
2026-08-01 had ended at the fifth message — they dereference the optional `SupportedServiceIDs` without
checking — and the one run that got past it did so by patching *their* code inside a throwaway container.
Our car now sends the element (`Evcc20Base.SupportedServiceIds`, `V2G_INTEROP_SERVICE_IDS=2,6`), which
Table 38 of `[V2G20-1248]` makes its option, and their **unmodified** station runs the whole DC sequence
to `PowerDelivery`. A workaround that lives in our car instead of in their tree is worth more than the
messages it buys: it is the difference between a result and a result with an asterisk
([`…-edf-session-id-460`](interop-runs/2026-08-15-edf-session-id-460/notes.md)).

**And it closed the last measurement box in `docs/reports/`.** Nothing in that directory now waits on a
run: `evdriveflow-session-id`'s *"run it against your station"* was the one still open, and their station
answered ten message types `OK` under a SessionID it never issued, `PowerDelivery` among them. What is
left there is thirty-four reports and forty-eight issues waiting on a **person**, and now with no
exception at all. The one that stood out — [`everest-evsev2g-certificate-update`](reports/everest-evsev2g-certificate-update.md)
— was called source-only *"because their advertisement gate offers parameter-set-ID 1 alone"*, a fact
about their catalogue rather than a run nobody had done. **That reading was half right and it cost five
days.** Their advertisement pairs the sets; their *state table* does not — the state after a Contract
selection admits `CertificateUpdateReq` whatever set was selected. A car naming the set they offer and
sending the other message reaches the handler, and on 2026-08-16 it did: `ResponseCode = OK` from an
empty `// TODO`, and a `DHpublickey` that is not a P-256 point
([run](interop-runs/2026-08-16-everest-iso2-cert-update-live/notes.md)). **Third time in two days that a
wall turned out to be our instrument** — after isomux §4 and the Plug & Charge `CableCheck`.

**The struck-through table below is the previous state**, kept because the shape of a day that empties a
backlog is that half of it turns out not to have been work.

| | Counterparty | Note |
|---|---|---|
| **Pause / Resume, -20** | EVerest | ~~▢~~ **run 2026-08-08 — and it is ours that failed.** Their station resumed on the first attempt (`OK_OldSessionJoined`, over mutual TLS with their minted vehicle credential); our EVCC then re-sent `AuthorizationSetupReq` and got `FAILED_SequenceError`, because a resumed `-20` session skips authorization and opens at `{AC,DC}_ChargeParameterDiscovery`. Moved to *our stack*, below. `-2` is `—` in the matrix, not `▢`. |
| ~~**Signed tariffs, -20**~~ | ~~EVerest~~ | **Closed 2026-08-11 by answering the condition: their station sends no price schedule at all, deliberately.** Moved to *Structural*, below. |
| **Renegotiation, -2 and -20** | EVerest | ~~▢ both~~ **`-2` run 2026-08-11 — and what it found was ours.** Their station accepts `PowerDeliveryReq(Renegotiate)` and the fresh `ChargeParameterDiscovery`, then refuses the `PowerDeliveryReq(Start)` that restarts the charge with `FAILED_SequenceError` — **correctly**, as of 2026-08-15: the DC state table admits only `CableCheckReq` there (`[V2G2-565]`, `[V2G2-582]`), and our car skips `CableCheck` and `PreCharge`. The filing is [withdrawn](reports/everest-evsev2g-renegotiation-cablecheck.md) — it read Annex I's **AC** sequence as a general one — and the defect is in *Ours to fix* ([run](interop-runs/2026-08-11-everest-iso2-renegotiation/notes.md), [reasoning](normative-basis.md)). **-20 run 2026-08-10** — their `PyEvJosev` EV took our station's `ServiceRenegotiation` notification, stopped the charge, ran welding detection and sent `SessionStopReq(ServiceRenegotiation)`; our SECC answered `OK` and stayed open, and their EV closed the connection. Same defect as Josev's, now seen in **DC** and against the fork `26f7988` ([run](interop-runs/2026-08-10-everest-iso20-renegotiation-reverse/notes.md), [filing](reports/josev-iso20-renegotiation.md)). **Both directions are now run; neither is `▢`.** |
| **Contract provisioning, -2** | EVerest · Josev | ~~▢~~ **✅ complete against EVerest 2026-08-11, in three sessions — the third closed the loop by standing in as the MO backend.** Their station has no issuer of its own: it publishes the EV's EXI and waits 4 500 ms. With [`Iso2MoBackend`](../ISO15118ConformanceTests.Simulation/Interop/Iso2MoBackend.cs) answering through their own MQTT, the `CertificateInstallationRes` came back **`OK`**, our EVCC verified the four-reference signature and unwrapped the contract key, and the session continued to `PaymentDetails` and `Authorization`. One deviation measured and **not** explained: the return frame carries our 1 458 EXI bytes **plus a trailing `0x00`**, declared in the V2GTP length — benign for a decoder, wrong on the wire. The cause was read on 2026-12-29: `EvseV2G` leaves the stream's `bit_count` where decoding the request left it, and the length function rounds up ([run](interop-runs/2026-12-29-everest-2026.10.1-station-signatures/notes.md)). The earlier two sessions: Their certificate service is advertised (ServiceID 2, `ContractCertificate`), our `CertificateInstallationReq` is accepted, and the EXI reaches their MQTT interface **byte-identical** — 802 bytes, SHA-256 match, twice. With no backend in their SIL they wait exactly 4 500 ms and fail the session. A control pair (EIM vs Contract) isolated the response code: `FAILED_SequenceError` in an EIM session, plain `FAILED` in a Contract one, because their state table admits the message only in the Contract branch — ~~an open question, not yet a finding~~ **decided 2026-12-31: they are right, `[V2G2-551]`, and our car was wrong** ([run](interop-runs/2026-08-11-everest-iso2-cert-install/notes.md)). It did **not** settle the `CertificateUpdate` filing: they advertise parameter-set-ID **1 only**, Update being an explicit `TODO`, so the selection gate answers before the stub can. Josev's station implements neither and answers `FAILED` correctly, so there is nothing to measure there. **Its car does implement Install, and that was missed until 2026-12-29:** it verifies our four references, the signature and the chain, and the key it decrypts is the contract's. The older signature form is refused ([run](interop-runs/2026-12-29-josev-station-signatures/notes.md)). **On 2026.10.1 it is complete in both directions (2026-12-29):** `Evse15118D20` relays Install *and* Update unchanged, and EVerest's own car `Ev15118` accepts a contract from our station, keeps it and charges with it in the next session ([run](interop-runs/2026-12-29-everest-2026.10.1-station-signatures/notes.md)). **Since 2026-12-31 our car needs no other contract for it:** it selects Contract, installs and pays with the new one in the same session, at both station modules ([run](interop-runs/2026-12-31-everest-2026.10.1-iso2-install-by-contract/notes.md)). |
| ~~**Plug & Charge, -20**~~ | ~~eVDriveFlow~~ | **Closed 2026-08-11 by answering the condition: they implement none.** Moved to *Structural*, below. |

## Ours to fix

- ~~**Our `-2` car installed a contract while paying externally, and our station let it.**~~ `[V2G2-551]` allows the
  request only in a session that pays by contract, so EVerest was right to refuse it on 2026-08-11
  ([the clauses](normative-basis.md#when-a--2-car-may-ask-for-a-contract--only-when-it-pays-by-contract)). **Fixed
  2026-12-31** in C#, Kotlin and Swift, with two recordings. The car selects Contract as soon as the station offers it
  with the certificate service, and pays with the contract it was just issued. The station lists the service only beside
  Contract, and refuses the request in any other session. Live at EVerest 2026.10.1, both station modules
  ([run](interop-runs/2026-12-31-everest-2026.10.1-iso2-install-by-contract/notes.md)).
- ~~**Three gaps beside it, found while reading.**~~ All fixed the same day.
  - ~~`[V2G2-422]`, `[V2G2-496]`: none of our three `-2` cars sent `ServiceDetailReq` before it selected the certificate
    service.~~ They do, and take the parameter set from the answer. If the station does not name the one they need, they
    pay with the contract they have, or externally. That matters at `EvseV2G`, which only installs: a car that wanted to
    renew was refused there and could not charge
    ([run](interop-runs/2026-12-31-everest-2026.10.1-iso2-service-detail/notes.md)).
  - ~~Our station took the request only if the car also selected the certificate service.~~ `[V2G2-551]` has no such
    condition, and our station has none any more, as long as it issues contracts.
  - ~~`[V2G2-632]` to `[V2G2-637]`: contract payment and the certificate service belong to TLS sessions, on both sides, and
    ours did not enforce it.~~ They do, in C#, Kotlin and Swift
    ([the clauses](normative-basis.md#a--2-contract-needs-tls--on-both-sides-whatever-the-other-one-does),
    [run](interop-runs/2026-12-31-everest-2026.10.1-iso2-contract-needs-tls/notes.md)). One case is left: a session paid
    externally that is paused over TLS can be rejoined over plain TCP at our station (`[V2G2-640]`).
- ~~**On a `-2` resume our station offers too much, and our car looks too little.**~~ **Fixed 2026-12-29**, the day
  it was found against EVerest
  ([run](interop-runs/2026-12-29-everest-2026.10.1-iso2-pause-resume/notes.md#three-gaps-of-ours-fixed-the-same-day)).
  - `Secc2` offered `Contract` and `ExternalPayment` again, and its schedule for the full 3600 s. It now offers what
    `[V2G2-741]` asks for: the option chosen before, and what is left of the schedule. The station has to be handed
    `PausedSession` for that; with the bare session id it does what it did.
  - `Evcc2` without a contract selected `ExternalPayment` even where only `Contract` was on offer. It now ends the
    session and names the offer. The Kotlin and Swift cars had the same line and follow; the Swift one is tested only
    in CI, on macOS.
- ~~**Our DC car discharges past empty, and counts what it never had.**~~ **Fixed 2026-11-28, two of
  three; the third was not ours.** Found the same day against EVerest's exporting station: a pack
  starting at 50 % of 60 kWh ended at `0.0 %`, `-38.86 kWh delivered`
  ([run](interop-runs/2026-11-28-everest-2026.10.0-discharge/notes.md#seen-on-our-side-not-changed-by-this-run)).
  - **The count.** `EvBattery.Add` now counts what the pack released, as the charging side counts what
    it took, so `DeliveredWh` never goes below what the pack held at the start. The Kotlin and Swift
    batteries had the same line and follow, although no discharging session reaches theirs yet.
  - **The stop.** Once the pack is empty, the `-20` cars state zero as every charge-loop discharge limit,
    DC and AC, Dynamic and Scheduled, and the AC car holds a negative target at 0 W instead of following
    it. Discovery still declares the hardware. Our stations already hold a discharge to the car's limits,
    so in loopback the station's discharge register now stops at exactly what the pack held
    (`Iso20DischargeTests`, WWCP_ISO15118#63).
  - **The voltage was their simulator, not our meter.** Their station reported **500 V** while charging
    and **200 V** while discharging. Those are exactly our loop's `EVMaximumVoltage` and
    `EVMinimumVoltage`, the two edges of the window our car declares, while our car states its pack at
    400 V. On a DC bus both ends see one voltage, and it is the pack's. Their power-supply simulator does
    not model one. So our car's 400 V × their current is the consistent figure, and the factor of two is
    the transparency comparison catching it. The meter is unchanged.

  The stop changes what a car sends once its pack is empty, and nothing before. No recorded trace drains
  a pack, so the corpus is unchanged.
- ~~**Our cars and stations send the `-20` discharge limits positive; `[V2G20-1213]` and EVerest send them
  negative.**~~ **Fixed 2026-11-28**: every discharge power and current our cars (C#, Kotlin, Swift) and
  stations (`Secc20Ac`, `Secc20Dc`, and MCS through it) put on the wire is now negative, in
  charge-parameter discovery and in every charge loop, Scheduled and Dynamic. Incoming limits are still
  read by magnitude, so Josev's and eVDriveFlow's positive ones keep working. The six `iso20-*-eim-bpt*`
  traces changed in exactly those frames (decoded, negated, re-encoded; every other byte and every
  meter signature is unchanged), and `Evcc20BidirectionalTests` holds both ends to the sign in all four
  BPT arms. With the old Kotlin car put back, its gate fails four trace replays. Found 2026-11-28
  ([run](interop-runs/2026-11-28-everest-2026.10.0-discharge-sign/notes.md),
  [requirement](normative-basis.md#the-sign-of-the--20-discharge-limits)).
- ~~**The car's transparency comparison in a bidirectional session.**~~ **Fixed 2026-11-28 in all
  four places.** `StationReading` paired the vehicle's own count with `ChargedEnergyReadingWh` alone, so
  in a discharge session it showed a difference of everything that went back. Now the reading carries
  the discharge register, and the vehicle's count is held to charged minus discharged:
  `StationReading.StationNetWh` in the stack (WWCP_ISO15118#61), `energyFor` in the app, which shows both
  registers (EVSimulatorApp#79), and EVCLI's log line, JSON and Charging page (EV#4, pinned by EVCLI
  `f2f0dd4` together with the stack). In both discharge sessions every reading agrees to the watt-hour;
  with the old figure put back, the stack tests and the app test fail. The app's backend check compares
  register against register, import with charged and export with discharged. The Kotlin and Swift cars
  have no such comparison.

- ~~**Our `-20` station's `--require-metering-confirmation` did not count the contract chain.**~~
  **Fixed 2026-11-27**: [WWCP_ISO15118#58](https://github.com/OpenChargingCloud/WWCP_ISO15118/pull/58)
  (`2917c0a`, merged as `0b050d3`), followed by EVSimulatorApp `664945b` and by this repository the same
  evening. Found that day with the MO root left out of `--trust-roots`: the station printed
  `chain REJECTED` for the contract, then granted authorization and answered both confirmations `OK`,
  because `ConfirmMetering` verified the signature against the contract leaf the car authorised with and
  never asked whether that leaf chained
  ([run](interop-runs/2026-11-27-iso20-dc-pnc-meterconfirm-tls-chain/notes.md#the-station-lacks-the-mo-root)).
  Each `MeteringConfirmationCheck` now carries the contract's chain verdict, and a confirmation holds
  only if that chain reached a configured root; without roots nothing changes, and `Auth` still grants
  by design. On the wire the same case is now refused `FAILED_MeteringSignatureNotValid` at the first
  confirmation ([after the fix](interop-runs/2026-11-27-iso20-dc-pnc-meterconfirm-tls-chain/notes.md#after-the-fix-the-untrusted-contract-is-refused)).
  The same change stops the EVCC printing `accepting ANY station certificate` when `--trust-roots` checks
  the station's chain.

- ~~**`Secc2.DemandReceiptWithoutMeterInfo` has no effect when a signing meter is installed.**~~
  **Fixed 2026-11-28**: a receipt request now decides whether its response carries a `MeterInfo`, so the
  record-less one carries none even at a metered station. Every other response still carries the
  meter's reading. `Iso2ReceiptRequestTests` in the stack holds it for AC and DC, with a control
  without the switch; with the old line put back, the two cases with the switch fail. No recorded
  trace changed: `iso2-ac-pnc-norecord` has no meter, and no other scenario sets the switch. The
  EVerest shape, a signing meter and a bare receipt request, is now recorded as
  `iso2-ac-pnc-meter-norecord`; with the old line put back, re-recording it fails. Found 2026-11-28
  while recording `iso2-ac-pnc-norecord`.
- ~~**The Kotlin and Swift `-2` cars still skip a receipt asked for without a new `MeterInfo`.**~~
  **Fixed 2026-11-28**: the C# change (`8e6fd3e`, next entry) ported to `Evcc2.kt` and `Evcc2.swift`:
  the last `MeterInfo` is kept and signed when a receipt request carries none, and an EIM session or a
  session without any record yet aborts with a stated reason. `iso2-ac-pnc-norecord` holds all three
  cars to it; with the old Kotlin behaviour put back, its replay fails at exchange 11, where the
  recording has the second signed receipt. Found 2026-11-27 while adding `iso2-ac-pnc-meter` to the
  ports.
- ~~**Our `-2` car skips the metering receipt when the station asks for one without a new `MeterInfo`.**~~
  **Fixed 2026-11-27**: stack `8e6fd3e`, merged as `a6259a4`, followed by EVSimulatorApp `8fccda1`
  and by this repository the same evening. Found the same
  day against EVerest 2026.10.0 with `ev_receipt_required` on. Their `CurrentDemandRes`
  carried `ReceiptRequired = true` and no `MeterInfo` (their flag is one-shot). `Evcc2.cs:467` signed a
  receipt only over a `MeterInfo` it was just given, so the car went on to `PowerDeliveryReq` and got
  `FAILED_SequenceError`. `[V2G2-790]` makes the receipt unconditional after `ReceiptRequired = TRUE`,
  so the car now signs the last `MeterInfo` it received, on both the DC and the AC branch. The same
  commit brings `TamperMeteringReceipt` (`V2G_INTEROP_RECEIPT_TAMPER=1`), which signs a receipt over the
  wrong bytes. Against the release, the fixed car runs to `SessionStop`, and three tampered receipts get
  `OK`. That put the coming-back half of
  [`everest-evsev2g-metering-chain`](reports/everest-evsev2g-metering-chain.md) on the wire
  ([run](interop-runs/2026-11-27-everest-2026.10.0-findings-live/notes.md#after-the-fix-the-receipt-arms-again)).
  Held offline since 2026-11-28 by two recorded sessions that the C#, Kotlin and Swift cars all replay:
  `iso2-ac-pnc-norecord` without a meter, and `iso2-ac-pnc-meter-norecord`, EVerest's shape with a
  signing meter (both in *Never verified by anything but us*, above).
- ~~**The Kotlin and Swift cars still sign `-20` in Josev's `ecdsa-sha256`, and still continue past a
  WARNING in `AuthorizationRes`.**~~ **Fixed 2026-11-27**, the same day as the C# car (below).
  `V2GSigner` now takes the hash from its caller, and both ports have an `XmlDsigSuite` with `Iso20` as
  the default. Both stop on the WARNING. The two signed `-20` corpus recordings, `iso20-dc-pnc` and
  `iso20-dc-eim-certinstall`, are unpinned and declare `ecdsa-sha512`. The TypeScript test and the app
  inspector, which verify those recordings, read the hash from the declared algorithm.
- ~~**Our `-20` car signed `ecdsa-sha256`, continued past an `AuthorizationRes` WARNING, and sent its
  sub-CAs in PKCS#12 bag order**~~. EVerest 2026.10.0 found all three, one after the other, on the first
  `-20` PnC run against a release. Their station was right each time: `[V2G20-2473]`, `[V2G20-1583]`,
  and Table B.9's pathLen per position. **Fixed 2026-11-27** in the C# car, stack branch
  `evcc20-xmldsig-sha512` (`195c4e1`): `XmlDsigSuite` (`Iso20` by default, `JosevSha256` for Josev),
  a stop on the WARNING, and `Credentials.OrderFromLeaf`. After the fix `-20` PnC runs 3 of 3
  ([run, finding 4](interop-runs/2026-11-26-everest-2026.10.0-forward/notes.md#finding-4---20-plug--charge-three-defects-of-ours-and-a-test-pki-that-cannot-pass-its-own-check)).

- ~~**Our `-20` EVCC anchored its `EVPowerProfile` at `TimeAnchor` 0, which is 1970**~~, and EVerest
  2026.10.0 refused every Scheduled `-20` session for it with `FAILED_EVPowerProfileInvalid`, 16 of 16
  ([run](interop-runs/2026-11-26-everest-2026.10.0-forward/notes.md)). The station was right
  (`[V2G20-1861]`, `[V2G20-1559]`, `[V2G20-1811]`). **Fixed 2026-11-27**:
  WWCP_ISO15118#53 (`ca864e5`) for the C# car, and EVSimulatorApp#43 (`7a80a0f`) for the Kotlin and
  Swift ports and the corpus. All three replay the same bytes, and Swift is green in macOS CI.
  The anchor is now the station's latest `TimeStamp` in µs, and the entries follow the offered schedule.
  After the fix 10 of 10 DC, MCS and IsoMux arms complete against the release.
  <br>**That was only half of it.** The release sends microseconds and the car read seconds, so the anchor overflowed in
  all 25 recorded sessions after the fix. It is in the present since 2026-12-30, with the next item.
- ~~**Our `-20` header `TimeStamp` is in seconds, and `[V2G20-1534]` wants microseconds.**~~ Found 2026-12-30
  ([run, finding 2](interop-runs/2026-12-30-everest-2026.10.1-iso20-cert-install/notes.md#finding-2--our--20-header-timestamp-is-in-seconds-and-belongs-in-microseconds-corrected)).
  Both our roles sent and read seconds, so consecutive messages often carried the same stamp, our car's `TimeAnchor`
  overflowed against a station that sends microseconds, and their car, which takes its clock from our station, went to 1970.
  **Fixed 2026-12-30** in the C# car and station, the Kotlin and Swift cars and the 23 `-20` recordings: microseconds,
  later with every message (`[V2G20-1537]`), and `MeterInfo.MeterTimestamp` with them. A station that still sends seconds
  (EVerest up to 2026.02, Josev, eVDriveFlow) is recognised by its value (`SeccTime`). Live in both directions against
  2026.10.1, and with our car at 2026.02.1
  ([run](interop-runs/2026-12-30-everest-2026.10.1-iso20-microseconds/notes.md)).
- ~~**Our `-20` car stamps with its own clock, not with SECC time.**~~ `[V2G20-1534]` wants SECC time in every header, and
  that begins with the station's `SessionSetupRes` (`[V2G20-1536]`). **Fixed 2026-12-30** in C#, Kotlin and Swift, branch
  `iso20-secc-time`: a best guess first, or zero if the clock was never set (`[V2G20-1535]`), and from the second message on
  the station's time, across a pause as well. Live at EVerest 2026.10.1 with a car a day ahead, a year behind and in 1970
  ([run](interop-runs/2026-12-30-everest-2026.10.1-iso20-secc-time/notes.md)).
- ~~**Our `-20` SECC offers its schedule at `TimeAnchor` 0 too**~~: `Secc20Base.ScheduleExchange`,
  3600 s at 100 W, anchored in 1970. It was the station-side half of the item above, and under
  `[V2G20-1811]` the corrected car could answer it only with a 0-W profile
  ([run, finding 2](interop-runs/2026-11-26-everest-2026.10.0-forward/notes.md#finding-2--our-own-secc-offers-its-schedule-at-timeanchor-0-too)).
  **Fixed 2026-11-27**: WWCP_ISO15118#54 (`2cbc62f`), and EVSimulatorApp#44 (`da8f293`) for the
  corpus. Every anchor is now the response's own `TimeStamp`, in the unit of its table: ms for the
  `PowerSchedule`, µs for the price schedules. Against it the car projects the slot's 100 W, and
  2026.10.0's `Ev15118` takes the offer in all three Scheduled reverse arms.
- ~~**`-20` AC against EVerest 2026.10.0 stops at `PowerDelivery(Stop)` with `FAILED_ContactorError`**~~,
  7 of 7 sessions. The release waits 1400 ms for the AC contactor to *open*, and the SIL car held CP at
  state C. **Resolved 2026-11-27, on the rig side.** `[V2G20-848]` makes CP state B the car's duty within
  250 ms of `PowerDeliveryReq(Stop)`, so the station was right to wait. A second `carsim-on-trigger.sh`
  on `Waiting for contactor is opened` with `pause;sleep 600` puts the SIL car in state B, and
  5 of 5 AC sessions complete
  ([run, finding 3](interop-runs/2026-11-26-everest-2026.10.0-forward/notes.md#finding-3---20-ac-now-waits-for-the-contactor-to-open-at-powerdeliverystop);
  recipe in [`tools/interop-everest/README.md`](../tools/interop-everest/README.md#arriving-inside-a-window--carsim-on-triggersh)).

- ~~**On the BouncyCastle backend our interop TLS validation never sees the peer's intermediates**, so a
  run whose trust store holds a **root alone** refuses every station — including one serving exactly the
  chain it was told to trust.~~ **Fixed 2026-08-16**, stack branch `bc-validate-peer-chain`, the same day
  it was found by the isomux §4 attempt, whose *control* failed
  ([run](interop-runs/2026-08-16-everest-isomux-trusted-ca-keys/notes.md)).
  <br>`BcTlsOptions.ValidatePeerChain` existed for this all along — *"the whole chain as the peer sent it,
  leaf first"* — and `TlsPlatform` set only `ValidatePeerLeaf`, invoking the callback with `chain: null`.
  Both directions now bridge onto the chain hook instead, and the peer's certificates arrive in
  `ChainPolicy.ExtraStore`, which is where `SslStream` puts them and where `TrustRoots.PeerIntermediates`
  reads them — **one callback, the same view on either backend**, which is the property that was missing
  rather than a second code path.
  <br>**The leaf hook is left unset on purpose**, and that is the part worth keeping: `ValidatePeer` runs
  both when both are set and requires both to pass, so a leaf-only copy of a chain-checking callback would
  refuse the handshake before the chain form ever ran — the exact failure being fixed, reintroduced by the
  obvious "keep both for safety".
  <br>**Third costume of the 2026-08-14 defect.** That day the *SslStream* interop callback was found
  discarding the peer chain and fixed by routing it through `TrustRoots.PeerIntermediates`; the same
  question — *where do the intermediates come from* — was never answered for the managed backend. All
  three times a wider bundle hid it and narrowing the anchor to one root exposed it. The rule was already
  in this file from 08-14 and was still not applied when the arms were designed, which is why the run that
  found it is also the run that lost a measurement to it.
  <br>**Eight tests, six of which fail when the fix is removed** — verified by reverting it, not asserted.
  Five in `WWCP_ISO15118_Session_Tests/Transport/TlsOptionsBridgeTests.cs` pin the bridge in both
  directions; `ChainValidationTests` gains the third layer of the same regression (the interop fixture's
  own callback, now carried onto the managed backend); and
  `Iso20BackendOptInLoopbackTests` runs it end to end — a car anchored at the V2G **root alone**, on this
  backend, completing a `-20` DC session against a station that sends its Sub-CAs, plus the control that
  keeps it honest: a station sending a bare leaf is still refused, which a fix that merely accepted
  everything would fail.
  <br>**And it unblocked the §4 measurement, which was taken the same day**: four arms, and the pair
  that decides it is *names root B / trusts B* → refused against *names root B / trusts A* → complete DC
  session. `IsoMux` receives the extension and serves its configured chain regardless
  ([re-run](interop-runs/2026-08-16-everest-isomux-section4/notes.md)).

- ~~**Our `-2` car's DC renegotiation skips `CableCheck` and `PreCharge`, and the state table requires
  them.**~~ **Fixed 2026-08-15**, stack branch `iso2-renegotiation-isolation`, both halves. `Evcc2` ran
  `PowerDelivery(Renegotiate)` → `ChargeParameterDiscovery` → `PowerDelivery(Start)` in **both** modes.
  In AC that is right; in DC the SECC state table goes from `Process ChargeParameterDiscoveryReq` to
  *Wait for CableCheckReq* (`[V2G2-565]`, `[V2G2-582]`) with no renegotiation exception, so our car sent
  a `PowerDeliveryReq` into a state that cannot admit it.
  <br>**Found by being wrong about somebody else.** EVerest's `EvseV2G` answered it
  `FAILED_SequenceError` on 2026-08-11 and that was filed as *their* defect; working the filing's own
  document gate on 2026-08-15 refuted it, and the report is
  [withdrawn](reports/everest-evsev2g-renegotiation-cablecheck.md). Their station was correct
  throughout. The reasoning and its four legs are in [`normative-basis.md`](normative-basis.md).
  <br>**Why no test of ours could have caught it**, which is the part worth keeping: `Secc2` accepted the
  short sequence, because both ends were built from the same reading — a loopback agreeing with itself,
  and the first time here that the disagreement came from a counterparty being *right*.
  <br>**The car half** is `Evcc2.RunDcIsolationSequence`, now called on the way in *and* after a
  renegotiation — one method instead of two inline blocks, because the return path is the same path.
  **The station half** is `Secc2.RenegotiationNeedsIsolationSequence` (default **true**): a renegotiated
  DC session goes to `CableCheck`, and a `PowerDeliveryReq` that skipped it gets `FAILED_SequenceError`
  — the answer EVerest gave us, now from our own station. `Secc2.IsolationSequences` counts them, since
  a phase that is never entered and a refusal that never happens look identical from outside.
  <br>Four tests in
  [`Iso2RenegotiationSequenceTests`](../ISO15118ConformanceTests.Simulation/StateMachines/Iso2RenegotiationSequenceTests.cs);
  **three of the four fail on the pre-fix code**, checked by putting both halves back, and the fourth
  pins that AC is untouched — the mistake the withdrawn report made, in the other direction.
  `Evcc2.RenegotiationSkipsIsolationSequence` reproduces the old car on purpose, which is how the
  station's refusal is shown to bite.
  <br>**No recorded session changed**, checked rather than assumed: no `Vectors/*.trace.json` contains a
  renegotiation at all, so the wire-semantics worry this entry was parked on turned out to be empty.

- ~~**Our `-2` car does not send `trusted_ca_keys`, and `[V2G2-651]` obliges every `-2` EV to.**~~
  **Built 2026-08-16**, stack branch `iso2-trusted-ca-keys`. `grep -rn trusted_ca_keys` used to match
  nothing in the stack; a *shall* on every `-2` EV was simply absent, and this project had filed
  [`everest-isomux`](reports/everest-isomux.md) §4 about a station that disables support for it while
  being unable to run the failing case for want of exactly this client.
  <br>**The extension is RFC 6066, TLS 1.2-era, and that decided the design.** `SslStream` cannot add a
  ClientHello extension on any platform, so the **BouncyCastle** backend — which existed for the `-20`
  TLS 1.3 profile Schannel cannot serve — grew a `-2` profile: TLS 1.2 and the two `-2` cipher suites
  (`BcTlsOptions.Iso2Profile`, read from `EnabledSslProtocols` rather than from a second switch that
  could disagree with it). A `-2` session that names roots on the SslStream path is now **refused** with
  a message naming the backend, rather than run without them: a requirement that silently does not
  happen is the failure mode this repository keeps finding in other people's code.
  <br>**Identifier type: `cert_sha1_hash`.** `[V2G2-651]` says only *"a list of V2G root certificates it
  possesses … as defined in IETF RFC 6066"* and leaves the choice among the four open; this is the one
  that names a certificate rather than a key or a subject, and it is the form EVerest's own server-side
  parser documents in its worked example. Their parser accepts all four, so the choice costs no interop —
  written down because a future disagreement about it will be about that line.
  <br>Three tests in
  [`BcTrustedCaKeysTests`](../ISO15118ConformanceTests.Simulation/E2E/BcTrustedCaKeysTests.cs) — the
  station reads two named roots back off a live TLS 1.2 handshake, one root, and none — **two of the
  three fail when the extension is removed**, checked by removing it; plus four in
  `TlsOptionsBridgeTests`, one of which is an *old* test updated rather than deleted, because the
  widening of the cipher-suite guard is exactly what it was written to catch.
  <br>**It also cost a real fix underneath**: `BcV2GTls.BuildSigner` built the TLS 1.3 `CertificateEntry`
  structure unconditionally, which a TLS 1.2 handshake answers with `internal_error(80)`. Its own comment
  had described the 1.3 half of that rule since the `-20` work — half a rule reads as a complete one.
  <br>**What this does *not* do:** our station records an arriving extension
  (`BcTlsOptions.OnTrustedCaKeys`) and serves the chain it was configured with regardless. `[V2G2-871]`'s
  selection duty is the station's, and nothing here implements it — said out loud so the callback is not
  read as compliance.
  <br>**It reached [`everest-isomux`](reports/everest-isomux.md) §4 the same evening, and did not settle
  it.** Their mux caps TLS at 1.2 and boots with `trusted_ca_keys support disabled`; a `-2` EV that sends
  the extension is exactly the client §4 said could not be built here, and it was built and pointed at
  them. **Both arms died at `bad_certificate(42)` — the control included, which is what said the fault
  was ours**: the managed backend was reachable for the first time in this project's history, and the
  chain-validation defect waiting there had never been exercised. Fixed the same day, first entry above,
  and **the re-run decided §4**: the car named root B on the wire and their station served the chain
  under root A ([attempt](interop-runs/2026-08-16-everest-isomux-trusted-ca-keys/notes.md),
  [re-run](interop-runs/2026-08-16-everest-isomux-section4/notes.md)).

- ~~**Our `-20` car has one timeout for every response it waits for, and `-20` does not — and it is
  checked too late to catch a station that never answers.**~~ **Fixed 2026-08-11**, stack branch
  `iso20-evcc-msg-timeout`, and it came out of *withdrawing* the item below rather than from a run.
  `Evcc20Base` took one `perMessageTimeout` and applied it to every exchange, where
  `V2G_EVCC_Msg_Timeout` is per message type: Table 215 gives 2 s for the ordinary ones, **5 s** for
  `CertificateInstallationReq` and `ServiceDetailReq`, and Tables 216/217/218 override the
  **charge-loop request to 0,5 s** (`[V2G20-1499]`, `[V2G20-1501]`, `[V2G20-5069]`). The exact car-side
  twin of the station defect fixed the same morning, and of
  [the one filed against EVerest](reports/everest-d20-sequence-timeout.md).
  <br>**The second half was the worse one, and it is the one the tests are really about.**
  `ExchangeRaw` awaited `ReadFrameAsync` with **no budget** and compared the elapsed time *afterwards*,
  so the timeout could only ever catch an answer that arrived **late**. A station that simply stopped
  answering held our car until the session-level token fired — minutes in a live run, and forever
  without one. The read now carries its own `CancelAfter`, the same fix the station side got that
  morning. `ChargeLoopMsgTimeout` and `SlowMsgTimeout` are init-only, so a test can put the flat
  behaviour back.
  <br>**It needed an instrument that did not exist**: a station that goes quiet *holding the socket
  open*. One that hangs up is an EOF, and an EOF ends the read whatever the timeout does — which is
  exactly why the old code looked healthy. `Secc20Base.GoSilentInChargeLoop` is the mirror of the EVCC
  knob built for the station's own timer, and it is usable against a **foreign** EV in an interop run,
  which is the point of building it in the stack rather than in a fixture. **No run of this suite had
  ever measured any EV's per-message timeout, ours included.**
  <br>Three tests in
  [`Iso20MsgTimeoutTests`](../ISO15118ConformanceTests.Simulation/E2E/Iso20MsgTimeoutTests.cs); the
  tight one fails **both** when the read budget is removed and when the charge-loop value is not applied
  — checked one at a time — the control pins that the car is ended by the peer's EOF rather than by its
  own timer, and the third pins that an ordinary session is untouched. Suite green at 1 403.
  <br>Requirement side settled first — see [`normative-basis.md`](normative-basis.md) for the four
  parameters of Tables 215–218 and which clock each belongs to.

- ~~**Our `-20` station has one sequence timeout for every message type, and `-20` does not.**~~
  **The charge-loop half is fixed 2026-08-11**, and the other half turned out not to exist (below).
  `Secc20Base` took a single `sequenceTimeout` and applied
  it in every phase — the same shape as [the defect filed against EVerest](reports/everest-d20-sequence-timeout.md):
  Table 215 gives 60 s for *all other messages*, and Tables 216/217 — obliged by `[V2G20-1500]` and
  `[V2G20-1502]` — override it to **0,5 s** after `AC_ChargeLoopRes`/`DC_ChargeLoopRes`, the phase in
  which the contactor is closed. Until now our own station flattened it to 60 s too.
  <br>**The fix and its test were one piece of work**, exactly as predicted. `Secc20Base` now tracks
  whether the last response it sent was a charge-loop response and arms the *next-request* wait — both
  the `RunAsync` read (the real enforcement against a silent EV) and the reactive `Handle` check — with
  `ChargeLoopSequenceTimeout` (init-only, default 0,5 s) instead of the baseline. Two loopback tests in
  [`Iso20ChargeLoopTimeoutTests`](../ISO15118ConformanceTests.Simulation/E2E/Iso20ChargeLoopTimeoutTests.cs)
  drive `Evcc20Base.GoSilentInChargeLoop` — the instrument built to measure *theirs* — against our own
  station: the tight one asserts the session ends in under a second and **fails when the default is put
  back to 60 s** (verified), the control pins the flat behaviour the fix removes.
  <br>~~**What is left, and it is smaller:** Table 217 gives the DC-only self-loop phases their own
  sub-60 s timeouts too — CableCheck and PreCharge at 1,5 s, WeldingDetection at 0,25 s.~~
  **Withdrawn 2026-08-11: there are no such timeouts, and this entry was the scrambled extract talking.**
  It had said so itself — *"their exact values were column-scrambled … only the charge-loop 0,5 s was
  confirmed cleanly"* — and re-reading the table settled it the other way. Tables 216/217/218 each carry
  **four** parameters, and `V2G_SECC_Sequence_Timeout` has **exactly one row in each**: the charge-loop
  *response*, 0,5 s, which is what `ChargeLoopSequenceTimeout` already implements. The 1,5 s and 0,25 s
  are `V2G_SECC_Msg_Performance_Time` — how fast the station must *answer* CableCheck, PreCharge and
  WeldingDetection — and the 2 s are `V2G_EVCC_Msg_Timeout`, the *car's* wait. **Our `-20` station is
  complete for this parameter.** The cause was `pdftotext -layout` flattening a stacked name cell, the
  identical illusion Table 108 produced in `-2` the same day; `-table` reads it correctly and the AC and
  WPT tables are the control. Written up in [`normative-basis.md`](normative-basis.md).
  <br>**The `-2` half needed nothing and still does.** Table 108 was re-extracted page by page on
  2026-08-11 — `pdftotext -layout` had flattened its five stacked parameter names into one column, and
  read that way the message list looks like a per-message sequence timeout. It is not: that list belongs
  to `V2G_SECC_Msg_Performance_Time` (`CurrentDemandRes` 0,025 s — how fast the SECC must *answer*), and
  `V2G_SECC_Sequence_Timeout` sits in the `(all messages)` row at **60 s**. So the charge-loop override
  is an addition of the newer document; our `-2` station's flat timeout is correct, and so is EVerest's.

- ~~**Neither of our stations implements `[V2G2-460]` / `[V2G20-460]`.**~~ **Both halves are fixed
  2026-08-11** — `-2` on stack branch `iso2-unknown-session`, `-20` on `iso20-unknown-session` the same
  day, and the `-20` one closed `[V2G20-459]` with it. Found while reading EVerest's `-2` station for the
  same rule: `FAILED_UnknownSession` appeared
  **nowhere** in our live code — only in the `old/` tree's enum — so a request whose header carried any
  SessionID at all was served as the session owner's. The requirement is one sentence and identical in
  both documents: any request except `SessionSetupReq` whose SessionID is not the stored one shall be
  answered `FAILED_UnknownSession`.
  <br>**Why no test of ours could have caught it**, which is the half worth keeping: our EVCC had no
  way to send a SessionID other than the one it was given, so a loopback session never put a wrong one
  in front of the station. Same shape as the MeterInfo gap on 2026-08-10 and the running-limit one
  before it — the third time this month that a question our car cannot ask hid an answer nobody checked.
  <br>**The car half** is `Evcc2.SendSessionId`, opt-in and defaulting to the real id, so every recorded
  session keeps its bytes. **The station half** answers with *the response that pairs with the request*
  — the same table `[V2G2-538]` already needed, split out of `SequenceError` into `Refuse(req, code)` —
  and **leaves the phase alone**, which is this station's documented `-2` policy for the whole `FAILED`
  family: nothing in `-2` obliges either side to end a session over a response code, so a car that
  echoes the right id next time charges. `Secc2.UnknownSessionAt` and `UnknownSessionRefusals` make it
  visible from a run, since a non-fatal refusal is otherwise invisible.
  <br>Four tests in
  [`Iso2UnknownSessionTests`](../ISO15118ConformanceTests.Simulation/StateMachines/Iso2UnknownSessionTests.cs);
  **three of the four fail** when the guard is neutered, which is how it was checked, and the fourth
  pins the unchanged default. Suite green at 1 374.
  <br>**It cost four test harnesses, and that is the interesting part.** `Secc2TariffTests`,
  `Secc2PnCTests`, `Secc2SignedMeterTests` and `Secc2TransitionTests` drive `Secc2.Handle` directly and
  built every header with `new byte[8]` — they had been modelling, for their whole existence, a car that
  sends the all-zero SessionID for the entire session. Exactly the peer the EVerest filing is about.
  They now read `secc.SessionId` back, as a real car does.
  <br>None of it blocked [the filing against EVerest](reports/everest-evsev2g-session-id-zero.md),
  since that probe is raw Python and owes our state machines nothing.
  [`…-iso2-session-id-zero`](interop-runs/2026-08-11-everest-iso2-session-id-zero/notes.md).

  **The `-20` half, the same day, and it was the bigger piece.** `Secc20Base` had no table of
  corresponding responses at all: its sequence guard *threw* rather than answering — the wildcard arm of
  the phase switch raised `SessionAborted` under a comment naming the code it would have sent — so the
  station killed the connection instead of answering, and `[V2G20-460]` had nothing to answer *with*.
  `Secc20Base.Refuse(set, request, Refusal)` is that table now: **twenty request types across the three
  generated message sets** (13 CommonMessages, 5 DC, 2 AC), each with its own `ResponseCode` enum, which
  is why the reason travels as an enum of ours and is mapped per set rather than passed as a code. The
  AC/DC half is delegated through `RefuseInEnergyTransferSet` — the same seam, for the same reason, as
  `HandleChargeLoop`. One table, two requirements: `[V2G20-459]` and `[V2G20-460]`.
  <br>**The refusal is terminal here and not in `-2`**, and that asymmetry is the standards' — §8.6
  against §8.8.2, already implemented by `Handle`'s `IsFailure` and now pinned by a test. Where the
  schema forces content that would otherwise be a promise, it is filled with empty material and never a
  real credential: a refused `CertificateInstallationRes` carries an empty chain, a refused
  `AuthorizationSetupRes` offers EIM and no `GenChallenge`.
  <br>**The worked example was theirs**, found on 2026-08-11 while reading their `-20` library for
  something else: EVerest's `d20/context_helper.cpp` is the same table in C++ —
  `handle_sequence_error<Response>(session)` templated over the response type, dispatched from one
  `send_sequence_error(req_type, ctx)` across all sixteen of their `-20` message types. Worth saying in a
  file that mostly runs the other way. It is also the `-20` twin of the `-2` defect **tux-evse's VW
  capture found in us** on 2026-08-06 and that was fixed the same day; the `-20` half never had been.
  <br>Six tests in
  [`Iso20UnknownSessionTests`](../ISO15118ConformanceTests.Simulation/StateMachines/Iso20UnknownSessionTests.cs);
  **four of the six fail** when the guard is neutered — two per requirement, checked one at a time — the
  fifth pins the unchanged default, and the sixth enumerates the request types out of the three
  assemblies and asserts every one is answered by the type that pairs with it. That last one exists
  because the failure mode of a hand-written table of twenty arms is a *missing* arm, which nothing else
  here would reach. Suite green at 1 400.
  <br>**And it cost the test harnesses again — nine call sites this time, and the same value.**
  `SessionContext.SessionId` starts as eight zero bytes, so every `-20` fixture driving `Handle` from its
  own context had been sending the **all-zero SessionID** in every request after `SessionSetupReq`, for
  its whole existence, against a station with no check to fail. Adding the check turned **32 passing
  tests red at once**, which is how it surfaced. That is the same value and the same shape as
  [the defect filed against EVerest's `-2` station](reports/everest-evsev2g-session-id-zero.md) — we were
  modelling the peer we filed about. The one-line fix now lives in
  [`Iso20Handshake`](../ISO15118ConformanceTests.Simulation/StateMachines/Iso20Handshake.cs); the EV
  keeping its own context, which was always right, just never adopted the id the station issued.
  `Secc20CertInstallTests` needed a different answer — it replays a **captured Josev frame** whose
  SessionID is inside the signed bytes, so the station is given that session instead.

- ~~**Our ISO 15118-20 EVCC could not ask to be told the meter reading.**~~ **Fixed 2026-08-10**, stack
  branch `iso20-meter-info`. `Evcc20Dc` and `Evcc20Ac` both passed the literal `false` for
  `MeterInfoRequested`, so `[V2G20-1081]` — the one mechanism the standard gives the *car* for asking —
  was unreachable from here, and therefore **no run of this suite had ever tested any station's
  `[V2G20-1082]`**, the duty to answer.
  <br>`Evcc20Base.RequestMeterInfo` is the switch, opt-in and defaulting to `false` so every recorded
  session and every vector keeps the bytes it was recorded with — the shape of `Battery` and
  `TransportSecurity.Unknown`. `Evcc20Base.MeterInfoResponses` counts what came back, and
  `Secc20Base.MeterInfoRequestedByEv` records what was asked, because the request field is otherwise
  invisible from both ends of a loopback. `V2G_INTEROP_METER=1` reaches it from a run.
  <br>Four tests in
  [`Iso20MeterInfoTests`](../ISO15118ConformanceTests.Simulation/E2E/Iso20MeterInfoTests.cs); **two of
  the four fail** when the plumbing is put back to the literal `false`, which is how it was checked, and
  the fixture says which two and why the other two exist.
  <br>**It found something the same hour.** EVerest's `Evse15118D20` reads the field, forwards it as a
  feedback signal and never sets `MeterInfo` on the response — measured with a control in which our
  request changed by one bit and their responses did not change at all
  ([`…-d20-meter-info`](interop-runs/2026-08-10-everest-d20-meter-info/notes.md),
  [the twenty-ninth filing](reports/everest-d20-meter-info.md)).
  <br>**The pattern is the point, and it is the third time this month**: a gap in our own car hid a gap
  in somebody else's station. A suite cannot find a station ignoring a question its own EV never asks.

- ~~**Our `-2` DC charge loop is open-loop: it never reads the limits the station revises in every
  `CurrentDemandRes`.**~~ **Fixed 2026-08-10**, stack branch `iso2-running-limits`, both halves — and
  then **downgraded from a conformance defect to a behavioural one** the same evening, when the
  requirement side was finally read. Found from their `EvseManager` warning *"EV ignores new EVSE max
  limits. Setting target current to new EVSE max limits"* — 47 times across our recorded EVerest runs.
  Decoded from
  [`frames.log`](interop-runs/2026-08-10-everest-session-log-lengths/frames.log) of the full charge the
  same day:

  | | |
  |---|---|
  | their `ChargeParameterDiscoveryRes` | `EVSEMaximumCurrentLimit` **200.0 A**, `EVSEMaximumPowerLimit` 150 000 W, `EVSEMaximumVoltageLimit` 900.0 V |
  | our `CurrentDemandReq` ×3 | `EVTargetCurrent` **120 A** at `EVTargetVoltage` 400 V — 48 kW |
  | their `CurrentDemandRes` ×3 | `EVSEMaximumCurrentLimit` **55.2 A** |

  **The first suspicion was wrong and is worth recording as wrong**: we do *not* exceed what they
  advertised at `ChargeParameterDiscovery` — 120 A against 200 A, 48 kW against 150 kW, comfortably
  inside. What we ignore is the limit they **revise downward in the charge loop**, which -2 lets the
  SECC do in every `CurrentDemandRes`. They dropped it to 55.2 A and we went on asking for 120 A, three
  times out of three, so their station clamped and warned each time.
  <br>The cause is one method: `Evcc2.CurrentDemand()` builds `EVTargetCurrent` from the constant
  `DcRequestedAmps`, and nothing anywhere in the `-2` EVCC reads `EVSEMaximumCurrentLimit`,
  `EVSEMaximumPowerLimit` or `EVSECurrentLimitAchieved` off a `CurrentDemandRes`.
  <br>**Why no test of ours could have caught it**, which is the part worth keeping: our own SECC sent
  `EVSEMaximumCurrentLimit: null` in every `CurrentDemandRes`, so a loopback session never presented a
  running limit to read. The fix therefore had two halves.
  <br>**The car half.** `Evcc2` keeps the station's current and power ceiling — seeded from the
  `DC_EVSEChargeParameter` of the discovery response, then replaced by whatever each `CurrentDemandRes`
  carries — and `DcTargetAmps` holds the setpoint inside both. `EVMaximumPowerLimit` states the same
  operating point, so the two fields cannot contradict each other once a ceiling moves. Floor rather
  than round: a car that rounds up asks for more than it was allowed. Each field is replaced only when a
  message actually carries one, so a station that states its ceiling once keeps it.
  <br>**The station half.** `Secc2.DcRunningMaxAmps` and `DcAdvertisedMaxAmps` let a station state a
  ceiling, serve under it, and report `EVSECurrentLimitAchieved` truthfully. **Both opt-in**, the same
  shape as `TransportSecurity.Unknown` in the `[V2G20-1237]` fix above: left unset the wire output is
  byte-for-byte what the session corpus records, so no vector needed regenerating. One inaccuracy is
  deliberately left alone and named at the property: the default path still reports
  `EVSECurrentLimitAchieved = false` while serving at its own `DcMaxAmps`, and correcting that would
  rewrite every recorded trace to settle a question no counterparty has asked.
  <br>Four tests in
  [`Iso2RunningLimitTests`](../ISO15118ConformanceTests.Simulation/StateMachines/Iso2RunningLimitTests.cs);
  **two of the four fail** when the clamp is removed, which is how it was checked. The other two pin the
  station half and the unchanged default, and the fixture says which is which. Suite green at 1 366.
  <br>**The requirement side, cited the same evening — and it cost the claim rather than confirming
  it.** There is **no obligation on the EV** to hold its target inside the station's stated maximum, in
  either document. `[V2G20-2188]` puts that duty on the **SECC** — it must not violate the communicated
  limits while chasing the setpoint — and its NOTE says outright that `EVTargetVoltage`/`EVTargetCurrent`
  are targets rather than upper limitations. `[V2G20-2654]` even provides for a station lowering its
  loop limits below what it announced, which is precisely EVerest's 200 A → 55.2 A. `-2` has neither an
  EV-side obligation nor a `[V2G20-2188]` equivalent; it defines the semantics and delegates the
  physical side to IEC 61851-23. Written up in
  [`normative-basis.md`](normative-basis.md).
  <br>So **our car did not violate anything.** What it did was ignore information a real car uses —
  their `EvseManager` clamps such a request under a comment calling it a *broken EV implementation* —
  and the fix stands on that ground rather than on a clause. The half that *does* have a requirement
  behind it is the station one: a station stating a ceiling and serving past it is the case
  `[V2G20-2188]` forbids, and ours now clamps to what it announces.

Both halves of our ISO 15118-20 pause/resume were built by analogy to `-2`, and the code comment in
`Secc20Base.SessionSetup` names the assumption out loud: *"same OldSessionJoined mechanic as -2"*.
**That assumption is wrong in both directions** — `-20` added an obligation `-2` does not have, and
dropped a behaviour `-2` requires. Settled against the requirement text on 2026-08-08; see
[`normative-basis.md`](normative-basis.md) for the clauses and for what may be cited from where.

- ~~**Our EVCC cannot resume an ISO 15118-20 session.**~~ **Fixed 2026-08-08**, app branch
  `iso20-resume-conformance`. `Evcc20Base` now opens a resumed session at `ChargeParameterDiscovery`,
  skipping authorization *and* service negotiation (`[V2G20-1032]`, `[V2G20-1843]` with
  `[V2G20-2097]`/`[V2G20-2098]`/`[V2G20-5046]`), and `Secc20Base` enforces the same sequence — which it
  could not do while it shared the bug. Three loopback tests in
  [`Iso20LoopbackTests`](../ISO15118ConformanceTests.Simulation/E2E/Iso20LoopbackTests.cs); the first was
  verified to fail when the EVCC branch is reverted.
- ~~**Our SECC accepts an ISO 15118-20 resume from any EVCC.**~~ **Fixed 2026-08-08**, same branch.
  `SessionBinding20` implements the standard's worked example — `SHA-512(SessionID ‖ SHA-512(vehicle
  leaf))` from the TLS handshake `[V2G20-2677]` requires anyway — and a failed check becomes a new
  session under a fresh id (`[V2G20-2626]`/`[V2G20-2627]`) rather than a distinguishable refusal. Fails
  closed: no certificate, no resume. The EVCC-side mirror `[V2G20-2539]` and the purge paths
  (`[V2G20-2615]`–`[V2G20-2617]`) went in with it; the car deliberately fails *open* where it cannot
  check, for the reason documented at `Evcc20Base.ResumeBinding`.
- ~~Re-run the EVerest pause/resume~~ **done** — both halves complete, and their own message log shows
  the five skipped messages
  ([re-run notes](interop-runs/2026-08-08-everest-pause-resume-tls-rerun/notes.md)). The matrix cell is
  `✅`. **One part of the fix remains unverified by anyone but us:** the session binding. This direction
  only consults *their* SECC's value, so ours was never compared against it; the cross-check needs their
  EVCC against our SECC, and their EVCC is Josev-derived, whose `-20` resume cannot reach
  `OK_OldSessionJoined` at all. Blocked on [our own filing](reports/josev-iso20-pause-resume.md) being
  acted on — which puts it in *Blocked on the counterparty*, above, in spirit if not in the table.
- ~~**Our TLS chain validation ignored what the peer sent.**~~ **Fixed 2026-08-09.** Both .NET call
  sites dropped the validation callback's `X509Chain` argument, whose `ChainPolicy.ExtraStore` carries
  the certificates the peer put on the wire, and validated the bare leaf — so a peer sending a complete
  chain was indistinguishable from one sending none. `TrustRoots.PeerIntermediates` now supplies them
  (the BouncyCastle path always did). **It cost a wrong finding about a counterparty**, corrected in
  the same run note; the lesson worth keeping is in there and not here.
  [`2026-08-09-edf-chain-validation`](interop-runs/2026-08-09-edf-chain-validation/notes.md);
  five tests in `ISO15118ConformanceTests.Simulation/Security/ChainValidationTests.cs`, the validator's
  first coverage of any kind.
  <br>~~**And the interop fixtures had a second copy of it, which that fix did not reach.**~~ **Fixed
  2026-08-14.** `InteropEnvironment.DevTlsOrNull` builds its own `X509Chain` rather than going through
  `V2GChainValidator`, and its callback was `(_, certificate, _, _)` — so every counterparty every TLS
  interop run has ever met was judged on its bare leaf, and the intermediates had to be spoon-fed in the
  trust bundle. **Nothing could detect that**, because a bundle of root + Sub-CAs passes either way; only
  a *root-only* anchor tells them apart, and no run had used one until the arm that was meant to confirm
  a paragraph about EVerest's chain. It was refused here and accepted by `openssl s_client -CAfile`
  against the same station minutes apart
  ([`…-iso2-ac-tls12`](interop-runs/2026-08-14-everest-iso2-ac-tls12/notes.md)). Now routed through
  `TrustRoots.PeerIntermediates` like the app's two peers, with a sixth test in the same file — **the one
  of the seven that fails when the fix is removed**, checked by removing it.
  <br>**No earlier run is invalidated**: a superset bundle validates the same chains, so every
  *"we verified their chain"* stands. It was a weaker claim than it read, in all of them.
- ~~**The EVerest reverse fixture could not run over TLS, and the matrix said the counterparties could
  not.**~~ **Fixed 2026-08-14.** `InteropEnvironment.ServerTlsOrNull` has existed since the tux-evse
  reverse runs — its own documentation calls it *"the only way that direction can run over TLS at
  all"* — and the eVDriveFlow reverse fixture uses it. `EverestInteropTests` built a plain
  `TcpV2GListener` and advertised SDP with `tls: false` **written as a constant**, so the entry that read
  *"the reverse direction has never run over TLS in any mode"* was a fact about our harness wearing a
  counterparty's clothes. Two lines: the listener takes the options, the SDP flag is derived from them.
  Their EV then handshook mutual TLS 1.3 on the first attempt
  ([`…-d20-ac-reverse-tls`](interop-runs/2026-08-14-everest-d20-ac-reverse-tls/notes.md)).
  <br>**Third instance in a week of the same shape** — *a capability we already held that no call site
  reached for* — after the reverse fixture's defaulted power mode (08-13) and the interop TLS callback's
  discarded peer chain (08-14, above). All three were invisible for the same reason: the wrong behaviour
  and the right one are indistinguishable until something narrows the input.
- ~~**Our EVCC offers ISO 15118-20 without regard to the TLS version underneath it.**~~ **Fixed
  2026-08-10**, app branch `iso20-transport-conformance`, and the SECC mirror with it. `[V2G20-1237]`
  forbids offering `-20` in the `SupportedAppProtocolReq` when the established connection is TLS 1.2 or
  lower, or plain TCP; `[V2G20-2356]` is the SECC's mirror and `[V2G20-1805]` states both at once, all
  three pointing at Table 5. On 2026-08-06 our multi-protocol offer went out over a TLS 1.2 connection
  with the `-20` entry still in it, and EVerest's `IsoMux` selected it — their half is
  [the nineteenth filing](reports/everest-isomux.md), ours was this line.
  <br>`SapHandshake` now takes a `TransportSecurity`, drops `-20` from an offer that may not carry it,
  aborts rather than sending an empty request when nothing else was offered, and on the station side
  will not select `-20` there however the car ranked it. Fourteen tests in
  `WWCP_ISO15118_Session_Tests/Sap/Iso20TransportTests.cs`; **six of them fail** when the rule is
  neutered, which is how it was checked.
  <br>**The plain-TCP half stayed reachable, deliberately.** `TransportSecurity.Unknown` — the default —
  stands the rule down, so every existing caller behaves exactly as before and most of this matrix goes
  on running `-20` over TCP on purpose. What changed is that the three places representing a real peer
  (`evcc`, `secc`, and the interop fixture that made the mistake) now work the transport out and **say
  so in the transcript** when they proceed anyway. The defect was never the plain-TCP run; it was that
  nothing said a word when the same offer went out over TLS 1.2 against a real station.
- ~~**Our `-20` service-catalogue check is narrower than the two requirements it satisfies.**~~
  **One fixed 2026-08-10, the other withdrawn as not a gap.** The refusals added on 2026-08-09
  (`Secc20Base.SvcDetailStep` / `SvcSelectionStep`) turned out to be obliged rather than merely sensible
  — `[V2G20-425]`/`[V2G20-464]` for `FAILED_ServiceIDInvalid`, `[V2G20-433]`/`[V2G20-467]` for
  `FAILED_ServiceSelectionInvalid`, with `[V2G20-1216]` as the EVCC's mirror.
  - **The parameter set is now checked.** `[V2G20-433]` speaks of a *`ServiceID`, `ParameterSetID`
    pair* the SECC never offered, and `Advertised(ushort)` compared the id alone. `Secc20Base` records
    every pair as its `ServiceDetailRes` goes out and holds the selection against that, which also
    refuses a service whose detail was never asked for — the ParameterSetIDs exist nowhere else, so a
    car naming one it was not given is naming a value it invented. Three tests in
    [`Secc20ServiceCatalogueTests`](../ISO15118ConformanceTests.Simulation/StateMachines/Secc20ServiceCatalogueTests.cs);
    all three fail when the pair check is removed.
  - **`FAILED_NoEnergyTransferServiceSelected` was not a gap.** `[V2G20-1618]` wants it where the
    selection names no energy transfer service at all, and **this station cannot receive that request**:
    the schema makes `SelectedEnergyTransferService` a mandatory single element, and the only way to
    name a non-energy-transfer service is a VAS id, while `SvcDiscovery` sends `VASList: null`. An id
    that is neither is unadvertised, which is `[V2G20-467]`'s case and already answered. Writing the
    branch would have been unreachable code that reads as coverage. Recorded at `SvcSelectionStep` with
    the condition that would make it live: this station advertising a value-added service.
  <br>Worth keeping the shape of this entry rather than deleting it. Both items came from *reading a
  requirement to correct a stale comment*, neither was ever produced on the wire, and one of the two
  evaporated on contact with the schema. That ratio is the argument for checking before writing code,
  not against reading requirements.
- ~~**Minor, in a `✅` cell:** on an ISO 15118-2 resume, `[V2G2-743]` requires `EAmount` to be reduced by
  the energy already delivered.~~ **Fixed 2026-08-10**, and it was not where this entry said it was.
  The state machine had already stopped sending a constant: since the energy-goal binding, `EAmount` is
  the pack's `EnergyNeededWh`, which shrinks as the pack charges. What was wrong was one line in the
  **CLI** — `Battery = BuildBattery(args)` ran per connection, so the resumed session met a *fresh* pack
  and asked for the full original amount again with the real one already part-charged. The car now keeps
  one pack across the pause, which is what a car does.
  <br>Behind that, the batteryless fallback really did send 22 kWh twice. `ResumableSession` carries a
  `DeliveredWh` and `Evcc2.AlreadyChargedWh` takes it off the literal — read **only** when there is no
  battery, since a carried pack already accounts for it and subtracting twice is the obvious way to get
  this wrong.
  <br>Three tests in
  [`Iso2ResumeEnergyTests`](../ISO15118ConformanceTests.Simulation/StateMachines/Iso2ResumeEnergyTests.cs),
  and **one of the three** fails when the fix is removed — said out loud in the fixture, because the
  other two pin an invariant that was already true and neither covers the CLI line that was the actual
  defect. `DepartureTime` is still omitted entirely, which leaves `[V2G2-742]` vacuous rather than
  violated, unchanged and deliberate.
  <br>Carries the `-2` document caveat in [`normative-basis.md`](normative-basis.md) — the text to hand
  is the 2022 DIS revision, while our stack targets ISO 15118-2:2014.

## Open questions about our own stack

Not gaps in coverage — things a counterparty's behaviour raised about us, which are not settled.

**None again since later on 2026-11-28.**

- ~~**The sign of the discharge *limits*.**~~ **Decided 2026-11-28, the same day it was raised: negative.**
  The entry left our positive limits unchanged because no reference encoder or counterparty said
  otherwise. EVerest 2026.10.0 does, on both sides: its EV sends every discharge limit negative, and its
  station sends its own negative by default. "EVerest accepted ours" said nothing, because their station
  reads the EV's limits by magnitude. The text agrees: `[V2G20-1213]` covers discharge parameters
  generally, the one exemption (`[V2G20-1415]`) is the discharged-energy register, and every comparison
  between limits is written on absolute values
  ([requirement](normative-basis.md#the-sign-of-the--20-discharge-limits),
  [run](interop-runs/2026-11-28-everest-2026.10.0-discharge-sign/notes.md)). Josev and eVDriveFlow send
  positive, so the field is split rather than agreed. Moved to *Ours to fix*, above.

**Before it, none.** The previous one was raised on 2026-11-06 by EVerest's next EV, `Ev15118` (PR #3031):
*should our `-2` station state the result of the isolation test it claims to have run?* It never had,
and that car stopped after `CableCheck` without one. Neither side was in defect: ISO 15118-2 makes
`EVSEIsolationStatus` optional and defers its handling to IEC 61851-23, which is not in
`onlyLocalDoNotCommit/`. It was **decided and done the same day**, in the wider of the two forms: `Valid`
in every `DC_EVSEStatus` from `CableCheck` on, nothing before. The `-2` DC reverse cell went from ◐ to ✅,
and three corpus traces moved with it
([decision](interop-runs/2026-11-06-everest-ev15118/notes.md#decided-the-same-day-our-station-says-what-it-found)).

The one raised on 2026-08-10, their `EvseManager` warning *"EV ignores new EVSE max limits"* (47 times
across our runs), was decoded from the recorded frames the same day and became a defect with an owner. It
is in *Ours to fix*, below. The one before it was the ISO 15118-20 vehicle-certificate binding. It was
open from the 2026-08-08 EVerest run until the requirement text settled it, and it is also below.

## Structural — will not close without someone else building something

- **The vehicle's metering receipt never reaches a backend, by OCPP's design.** Read on 2026-11-30 in
  the prose part of OCPP 2.1 Edition 2 (the current one), 2.1 Edition 1 and 2.0.1 Edition 3, which
  say the same
  ([what was decided](normative-basis.md#what-ocpp-does-with-the-receipt-it-keeps-it-at-the-station)).
  - **What the text says.** `J03.FR.04` tells the station not to pass the reading from a
    `MeteringReceiptReq` to the CSMS, and to report meter values by `J02` instead. Chapter M has the
    station verify the receipt itself, and then delete the contract chain when the transaction ends.
  - **What that costs.** The secondary actor that `[V2G2-904]` NOTE 1 presupposes has no OCPP path,
    and no message or schema field carries a receipt. For `-20` OCPP says nothing at all, in either
    2.1 edition. Yet `-20`'s own notes (`[V2G20-1808]`, `[V2G20-904]`) expect `SignedMeteringData`
    to reach an eMSP or another secondary actor. No OCPP test case covers a receipt either. So the
    vehicle's side of the three-way comparison in
    `EVSimulatorApp/docs/CONCEPT.md` §4.3 ends at the station. Only a proprietary carrier
    (`customData`, or `SignedMeterValue` with an `encodingMethod` of our own) gets it further, and then
    only if the CSMS also gets the original EXI bytes and the contract certificate.
  - **What it changes for the reports.** A station that does not forward the receipt
    ([`everest-evsev2g-metering-chain`](reports/everest-evsev2g-metering-chain.md), the empty publish
    function) follows OCPP. That cannot be a finding, and the report does not make it one.
  - **The one lever OCPP does give, and we do not model it.** `ISO15118Ctrlr.RequestMeteringReceipt`
    makes the station get a receipt before it sends a fiscal meter value. `J03.FR.04`'s note reads it
    as *every* value sent to the CSMS being acknowledged first. That is OCPP's own answer to
    `iso2-ac-pnc-meter-norecord`, where the station books one signed reading the vehicle never signed
    a receipt over. `OcppTransactionRecord` in `EVSimulatorApp.Ocpp` has no such switch, and it carries
    the meter's signatures only, never the vehicle's. That half is ours, and nothing stops it.
  - **What closes the rest:** a carrier defined by the OCA, or a convention past the CSMS (the Chargy
    paper's report path).
- **tux-evse, everything -20.** Their stack speaks ISO 15118-2 and DIN 70121. The whole `-20` column
  is `—` and stays that way.
- **eVDriveFlow, Plug & Charge.** Established 2026-08-11 rather than assumed: **they implement none.**
  No `CertificateInstallation` handler in either role's state machine, and the Plug & Charge vocabulary
  lives only in the xsdata-generated bindings, ISO's schema and the Sphinx output of both — plus two
  Table 214 timeout keys with no handler behind them. Their README's *Supported features* does not
  claim it and `PnC` appears nowhere in their documentation; both halves ship
  `authorization_services = [EIM]`. The bytes already in this repository agree, which is why it took no
  run: their `AuthorizationSetupRes` is 20 payload bytes against our PnC-offering 38, with nowhere for
  a `GenChallenge`.
  <br>This is what closing a `▢` by **answering its condition** looks like rather than by testing:
  the entry had said *"first establish whether they do contract certificates at all"*, and the answer
  moves the cell here instead of onto a to-do list. `CertificateInstallation` for this counterparty was
  already `—` for the same reason.
  <br>The audit also found a latent defect and deliberately did **not** file it: their SECC hardcodes
  the EIM authorization mode whatever the configurable `authorization_services` says, which
  `[V2G20-1219]` and `[V2G20-2568]` each forbid — but it is unreachable in the shipped configuration,
  they claim no PnC, and reaching it means configuring their station rather than observing it. It is a
  note on [the existing filing](reports/evdriveflow-authorization-setup.md), where the paired EVCC
  handler already is. [`…-edf-pnc-source-audit`](interop-runs/2026-08-11-edf-pnc-source-audit/notes.md).
- **A signed `-20` tariff verified by anybody but us.** (In `-2` Josev's `verify_signature` confirms ours since
  2026-12-29, [run](interop-runs/2026-12-29-josev-station-signatures/notes.md).) Our SECC signs an `AbsolutePriceSchedule` and our EVCC
  verifies one; the loopback covers both ends and nothing external does. After the 2026-08-11 audit the
  field of candidates is empty rather than merely unexplored: **EVerest's `-20` station emits no price
  schedule at all** — `create_default_scheduled_control_mode` says *"Providing no price schedule!"* and
  cites an `iso15118.elaad.io` agreement that `[V2G20-2176]`, a *shall*, *"is not required and should be
  ignored"*; the Dynamic branch sets only departure time and SOC. **Josev** consumes ours without
  checking (its EVCC-side tariff check is a literal `# TODO`), **eVDriveFlow** never gets that far, and
  **tux-evse** has no `-20`. So this cannot be moved by choosing a different counterparty, only by one of
  them implementing it.
  <br>Deliberately **not filed**: a deviation documented at the point of non-compliance and attributed to
  an industry agreement is a decision, not a defect. The data point is worth more than the verdict —
  a published `shall` that a major implementation treats as withdrawn — and it is a caution before this
  project cites `[V2G20-2176]` against anyone.
  [`…-d20-price-schedule-audit`](interop-runs/2026-08-11-everest-d20-price-schedule-audit/notes.md).

- **WPT and ACDP session state machines.** No independent stack implements them, so `▢ codec only` is
  the ceiling. What *did* change on 2026-08-08: the bytes are now judged by EXIficient rather than only
  by the generator that produced them, which is the strongest form available without a second stack.
- **The `-20` contract-key wrap.** Its *chain* stopped being self-checked on 2026-08-08 (EVerest's OEM
  root, above). The wrap itself — ephemeral secp521r1 ECDH → ConcatKDF-SHA512 → AES-256-GCM — is
  round-trip-tested by us and by nobody else, and cannot become otherwise here: both Josev forks send the
  request and neither implements the response, and their provisioning leaves are P-256, which cannot join
  the key agreement even if they did. Needs a car that finishes a `-20` installation, or another contract
  service; none is known. EVerest's station does relay it since 2026.10.0 and was run on 2026-12-30
  ([run](interop-runs/2026-12-30-everest-2026.10.1-iso20-cert-install/notes.md)): it verifies our car's request, and carries
  the answer without looking inside. That is a witness for the request, not for the wrap.
  <br>**What that costs was seen on 2026-12-28.** The KDF had no other info ([V2G20-2535]) and GCM no
  additional data ([V2G20-2492]), and three languages agreed on it for months. The `-2` wrap was wrong as
  well. A round trip through one's own code finds neither. `WWCP_ISO15118` now has values calculated with
  other software, from the same reading of the standard: that catches a slip, not a misreading. For `-2`
  Josev's car settled it on 2026-12-29: it opens our key with a derivation of its own.
  <br>**This is now the only part of the chain-and-certificate work with no external witness.** The
  BouncyCastle station path was listed here beside it until 2026-08-09, when it turned out to be a
  missing `--server-cert` rather than a structural limit
  ([`…-edf-bouncycastle-chain`](interop-runs/2026-08-09-edf-bouncycastle-chain/notes.md)). Worth the
  reminder that "structural" is a claim about the world and deserves the same scepticism as any other.
- **MCS and MCS_BPT beyond EVerest.** Only one counterparty implements them at all.
- **Multi-protocol SAP offer beyond EVerest.** Same.
- **A second `-20` AC station, forward.** Only EVerest has one today. The candidate is Chargetronic's
  [Imatra](https://github.com/Chargetronic/imatra.iso15118_server) (Apache-2.0, Go, v0.1.0 of
  2026-11-18), whose ROADMAP item 1 is `-20` AC with EIM and TLS 1.3. **The trigger to act is that
  release**, not before. Looked at on 2026-11-27:
  <br>**What it is.** A cloud SECC for residential AC. The device at the charger does CP, SLAC and
  TLS and tunnels V2G over MQTT. It answers the charging loop from request → response pairs the
  server pushes with a TTL, and falls back to PWM when they expire. Today: `-2` AC EIM, DIN 70121
  for the SoC read-out only, PWM. No DC, no PnC, no TLS in the server.
  <br>**Why not now.** The codec is libcbv2g, the same as EVerest, so nothing new for ours. The
  state machine is independent (Go, a pure `Step(state, msg)`), but it lands on `-2` AC EIM, the
  row we already cover best. The one new thing is the cached loop: our EVCC getting replayed answers
  and a limit that changes as a new pair. That is worth checking in the same run, not on its own.
  <br>**How to run it then.** The whole compose stack (Mosquitto, Valkey, Postgres, PKI) plus a bridge
  from V2GTP to their device protocol (`spec/asyncapi-device.yaml`). The cheapest bridge is the station
  from [`imatra.test_harness`](https://github.com/Chargetronic/imatra.test_harness), profile `own`,
  with our EVCC in place of its Josev container. That repository is **PolyForm Internal Use**: clone it
  locally for the run, never copy any of it here. Otherwise it offers us nothing. Its EV is an
  unmodified Josev 0.31.2, and its "conformance" checks their MQTT contracts, not ISO 15118. An own
  bridge built from the Apache-licensed spec is the alternative.

## Not in the matrix at all

- **Forty-nine issues across six projects** are drafted and unsent in [`reports/`](reports/README.md),
  in thirty-five sendable reports. **Thirty-eight of them are live in the newest version** of their
  counterparty, counted 2026-11-27. Seven more are live only in the 2026.02 line, one wants a rewrite,
  and three are fixed everywhere ([table](reports/README.md)). Each ends with a *Before sending* checklist whose unticked items are
  the parts only a person can do. This is the largest single block of finished work waiting on a human,
  and by a wide margin. *Ours to fix* is empty again: the one item the discharge run against EVerest
  left, our car's battery past empty, is fixed. *Open questions about our own stack* has none again. *Untested, nothing
  stopping us* holds only Scheduled-mode discharge. It is now in the stack, in loopback, in the
  corpus and in the ports, but not yet against a counterparty (counted 2026-11-28).
  <br>**The EVerest ones are now reproduced against the release, not only read in it.** On 2026-11-27
  every still-present finding that a session can reach was driven on the wire against 2026.10.0. That
  covers client-auth §1 and §2, trust-anchor, `isomux` §1 and §2, meter-info, sequence-timeout,
  eim-rejection, ac-contactor-edge, session-id-zero, certificate-update, and both halves of
  metering-chain. Every one reproduces. Two do so with different numbers, and their reports now say
  so. eim-rejection's tail is 55 s, not 180 s. renegotiation-supply still fails, but the release
  clears `Inoperative` at the unplug, so its lead sentence is a 2026.02 statement
  ([run](interop-runs/2026-11-27-everest-2026.10.0-findings-live/notes.md)).
  <br>**The forty-sixth was written on 2026-08-13** and came out of a question this file had been
  carrying: whether `EvseManager` re-reports a contactor it already knows is closed. It does not — the
  `-20` AC wait is edge-triggered against a level, so a contactor that closed a moment early can never
  be learned about ([`everest-d20-ac-contactor-edge`](reports/everest-d20-ac-contactor-edge.md)). It is
  the second half of the shape [`everest-d20-eim-rejection`](reports/everest-d20-eim-rejection.md) found,
  and [`sending-order.md`](reports/sending-order.md) now pairs them as dependency 5.
  <br>**The forty-seventh was written on 2026-08-14**, and it is the first filing here about a
  requirement that is not an error criterion. Their `PyEvJosev` paces the AC charge loop at ≈532 ms
  where Table 216 gives the EVCC **0,25 s** (`[V2G20-1499]`) and the SECC a 0,5 s error criterion
  (`[V2G20-1500]`, `[V2G20-443]`) — measured 2 of 2 against our own conformant timer, and written **as
  a performance deviation, not a violated timeout**, because Figure 212's legend sorts the two
  thresholds on that interval into different kinds and a report that blurs them is refutable in one
  sentence ([`josev-iso20-evcc-charge-loop-pacing`](reports/josev-iso20-evcc-charge-loop-pacing.md)).
  Both target trees were checked at HEAD the same day and are still on the revisions the reading was
  taken from, so it may honestly be one upstream issue that the fork inherits rather than two filings —
  which its checklist leaves as a decision. It pairs with
  [`everest-d20-sequence-timeout`](reports/everest-d20-sequence-timeout.md): that station's flattened
  60 s is exactly why nobody there has noticed this EV.
  <br>**What the writing added to the measurement**, and it is the part that would have been missed by
  filing on 08-13: the ≈532 ms is **not** a charge-loop pacing decision. The same log times the setup
  phase at ≈573–600 ms per exchange, so it is the session's per-message cost and the charge loop is
  merely the one phase whose budget is tight enough to notice. Where that cost goes was **not**
  localized, and the report says so in its own section rather than in a footnote.
  <br>**The forty-eighth was written on 2026-08-15**, and it is the easiest one here to accept: Josev's
  EVCC presents its **OEM provisioning** certificate as the TLS client credential, where `[V2G20-2339]`
  and `[V2G20-2342]` are two *shall*s for two credentials — and **their own downstream fork already
  carries the whole change**, so the ask is a port rather than a design
  ([`josev-iso20-vehicle-certificate`](reports/josev-iso20-vehicle-certificate.md)). It slots beside
  `josev-iso20-pki-curve` at 26/27: same file, same reviewer.
  <br>**It also corrected the fortieth.** Pointing the vehicle-versus-provisioning distinction at our own
  drafts showed that [`everest-d20-trust-anchor`](reports/everest-d20-trust-anchor.md) had called an OEM
  provisioning leaf *"the vehicle credential"* and concluded the station *"refuses vehicle
  certificates"* — but it loads the V2G root as well, and EVerest's own vehicle chain is V2G-rooted, so
  a real one verifies. The OEM-rooted half stands; the generalisation did not. **Nothing sent, so it
  cost only the re-read** — which is the strongest argument this file has for the queue being read as
  well as written ([audit](interop-runs/2026-08-15-josev-tls-vehicle-cert-audit/notes.md)).
  <br>**The one at number 1 is now finished, and it is the only one where waiting costs anything.**
  `everest-evsev2g-paymentdetails-crash` had carried *"put it on a running station"* since it was
  written; on 2026-08-15 it was put on one, twice — SIGABRT from a peer that presented no client
  certificate, five frames from TCP connect, with a control arm whose certificate merely *parses* and a
  liveness arm afterwards. The liveness arm changed the report: their manager does not restart the
  module, it answers *Terminating all modules* / *Exiting manager*, and the next connection is refused.
  **Every technical box on that filing is ticked**; what remains is a person choosing the disclosure
  route, which is the right thing to be blocked on for a pre-auth crash
  ([`…-paymentdetails-crash-live`](interop-runs/2026-08-15-everest-paymentdetails-crash-live/notes.md)).
  <br>**Number 3 followed the same night.** `everest-d20-sequence-timeout` had one open box — *does the
  AC path deserve its own measurement?* — and the answer was yes for a reason worth keeping: the
  constant is shared, so DC settled AC **by construction**, and by construction is not by measurement.
  Table 216 carries its own requirement id. Run: **60,0160 s** after their `AcChargeLoopRes` against
  60,0025 s after `DcChargeLoopRes`, agreeing to 14 ms, one control each
  ([run](interop-runs/2026-08-15-everest-d20-sequence-timeout-ac/notes.md)).
  <br>**Number 4 the same night, and it cost two fixes of ours to get there.**
  `josev-iso20-charge-loop-timeout` was source-only by its own first checklist line; it is now measured
  against their SECC — **60,061 s** (DC) and **60,060 s** (AC), with their log naming the value:
  *"Waited for 60.0 s"* ([run](interop-runs/2026-08-15-josev-charge-loop-timeout/notes.md)). The first
  silent arm produced a **complete, successful session**, because `JosevInteropTests` passed four of the
  eleven parameters its EVerest twin does and `silentInChargeLoop` was not among them — the seventh
  instance in a week of a value that existed and did not arrive, and the first where it was the
  *caller's* value rather than our own state machine's. Then the AC arm could not negotiate at all,
  because three of the four fixtures dropped the power mode before the SAP handshake and always offered
  the DC namespace. Both fixed. **Numbers 1 through 4 in the sending order now have nothing left in them
  but a person.**
  <br>**Number 5 followed, and its measurement changed who the report is for.**
  `josev-iso20-evcc-charge-loop-pacing` had one open technical box — *localize the ≈0,5 s, or say you did
  not* — and §4 named the py4j/JVM codec as the first suspect. Measured: the codec costs **≈30 ms per
  direction** in both roles, and **Josev's own EVCC turns the same AC charge loop around in 43 ms**
  against the same station in the identical scenario, twelve times faster than through EVerest's
  `PyEvJosev`. So the half second is not in the codec and not in the Josev EVCC, and **the filing is now
  addressed to EVerest** ([localization](interop-runs/2026-08-15-josev-evcc-pacing-localized/notes.md)).
  <br>It stops there on purpose. Splitting the remaining 480 ms needs Josev's INFO lines from inside
  their module, and `PyEvJosev` clears the root logger's handlers and never sets a level — one line
  would fix it, and enabling INFO adds per-message logging to exactly the quantity being measured.
  **The instrument that would finish the job is disabled by the thing under measurement**, and a
  contaminated number is worth less than that sentence.
  <br>**Numbers 6 through 13 turned out to be finished already** — every open box in them is a writing
  or posting decision — so the next one with work in it was **14**,
  `evdriveflow-session-id-entropy`, whose box offered a choice: *run it against your station if you want
  the number on the wire rather than in the source*. Taken, 24 consecutive sessions: **24 of 24
  SessionIDs eight ASCII digits, 24 distinct**, all inside `[0, 10⁸)`
  ([run](interop-runs/2026-08-15-edf-session-id-entropy/notes.md)). Twenty-four rather than one because
  the claim is about a range.
  <br>It needed **no EXI decoder**: the field sits at a one-bit offset, so a single bit shift turns the
  payload into readable digits — which is the shortfall wearing different clothes, and which means **the
  first data point had been sitting in this repository since 2026-08-01** in a frames log nobody had
  re-read. The extractor is checked in.
  <br>**Number 16, `everest-isomux` §4, is the first of these that could not be finished** — and the
  attempt is worth more than the box was. Its failing case wants *"two roots and an EV that sends
  `trusted_ca_keys`"*. The two-root half ran and is the arm §4 most needed: with a second V2G root and a
  valid SECC chain under each, the station boots with the **same two lines**, so the *"then configure a
  trust anchor"* rebuttal is closed by measurement. The EV half **cannot be run with any client here**,
  and the reason is §2 of the same report: `IsoMux` refuses TLS 1.3 at the ClientHello — three times,
  their own `unsupported protocol` — which is the only route `openssl -requestCAfile` speaks, while
  `trusted_ca_keys` is the TLS 1.2 extension of RFC 6066 that `openssl` cannot send and our EVCC does not
  implement. **§2 and §4 are coupled: while the cap stands, §4 is unobservable from outside**, which the
  report did not say and now does
  ([attempt](interop-runs/2026-08-15-everest-isomux-trusted-ca-keys-attempt/notes.md)).
  <br>It also leaves a real item for *our* side rather than theirs: `[V2G2-651]` obliges every `-2` EV to
  send `trusted_ca_keys`, and **ours does not**. Building it would close §4's box and fix a conformance
  gap of ours in the same change — which is the honest reason to do it, and why it is not smuggled in as
  a probe.
  <br>**Done the next day, and the coupling above was wrong** — worth keeping because of *how* it was
  wrong. `§2 and §4 are coupled` was a fact about our toolbox dressed as a fact about their module:
  `openssl -requestCAfile` speaks the TLS **1.3** extension, so the 1.2 cap blocked *that instrument*,
  not the measurement. A `-2` client sending RFC 6066 over TLS 1.2 walks straight through the cap, and
  once ours existed §4 was measured with §2 exactly where it stood. **When a counterparty's defect
  appears to be unobservable, check whether the obstacle is theirs or the tool's** — here it took one
  more instrument, not one more fix from them.
  <br>**Number 37 in the sending order was the last one with a measurement in it**, and it was taken the
  same evening. `evdriveflow-session-id` said `[V2G20-460]` is unimplemented in their SECC and had *"run
  it against your station"* as its first open line; run, their station answered **ten message types `OK`
  under a SessionID it never issued** — `PowerDelivery` among them, the request that closes the contactor
  — in sessions otherwise identical to the control message for message, with their own log printing the
  foreign id three lines above the answer that ignores it
  ([run](interop-runs/2026-08-15-edf-session-id-460/notes.md)). **With that, no report in `docs/reports/`
  is waiting on a run.**
  <br>Ten handlers rather than three because our car learned to send a legal `SupportedServiceIDs` filter,
  which is also what removed the *"we patched their station"* asterisk from the eVDriveFlow forward
  column, above. And the same run found **their optional-element defect a third time**, in the charge
  loop, hit by a car that had done everything right.
  <br>**A knob that is ignored is worse than a knob that is missing**, because the run still produces a
  number — so `InteropEnvironment` now records what it consults and every fixture ends by naming any
  `V2G_INTEROP_*` variable the run set and nothing read. It is a warning rather than a failure, and it
  is honest about its own limit: it catches *asked for and nobody looked*, not *looked at and dropped on
  the way*, which is exactly what the AC handshake bug was.
  <br>**Both halves of that were exercised hours later, and the guard scored one of two — exactly as its
  own documentation predicts.** The eVDriveFlow fixture had never passed `sendSessionId` on, which is
  *asked for and nobody looked*: the guard named the variable before the first arm ran. And
  `InteropSession.RunEvccAsync`'s `-2` branch had been dropping the same parameter since the day it was
  written — *looked at and dropped on the way*, invisible to the guard, found by reading the method while
  wiring the fixture. That one explains a loose end: it is why the EVerest `-2` measurement of 2026-08-11
  had to be taken with a raw Python probe rather than with this suite. In a run whose expected finding is
  *"the peer ignores this input"*, both would have produced a complete session and read as the finding.
  <br>**And its first live firing was a false alarm**, which is the failure mode a guard cannot afford:
  `V2G_INTEROP_RECORD` is read by `InteropRecording`, which went to `Environment` directly, so a run that
  wrote four artifacts was told the variable had been ignored. Three such call sites now go through the
  recording `Read`.
  <br>**[`reports/sending-order.md`](reports/sending-order.md)** now says in what order, and why: a
  crash first, then small measured fixes to buy the attention the hard ones need, the five orderings
  that would waste the work if reversed, and eVDriveFlow last as patches because nobody is there to
  answer an issue.
  <br>**The mechanical half of those checklists was cleared on 2026-08-11**
  ([audit](interop-runs/2026-08-11-reports-upstream-audit/notes.md),
  [tools](../tools/reports-audit/README.md)): all 189 `file:line` citations re-verified, and every
  finding re-tested against its project's current default branch. **189 was the count that day; it is
  242 now** — the forty-fifth report added its own, and configuring `TREE_TUX_NET` on 2026-08-13
  finally resolved the one that had been unresolved since the day it was written
  ([`tux-evse-spin`](reports/tux-evse-spin.md)'s central citation, which turned out to be correct). The
  standing state is **227 resolved, 15 ambiguous, 0 unresolved**; the ambiguous ones are basenames that
  exist in two trees and the reports name the tree in prose. Re-run it before the first filing goes out,
  not because it is due but because `main` moves. Five of the six counterparties have
  not committed since the drafts were written. everest-core has — and **three findings are now fixed
  there**, so two of them are retired and the third
  ([loop-shutdown](reports/everest-loop-shutdown.md)) is re-pitched and **rewritten**: its trigger is
  fixed, its structure — any throw out of `poll()` ending the accept loop — is not, and reading
  `main` for the rewrite turned up **eight sites that still reach it** plus a second fix of theirs
  carrying the comment `// FIXME (aw): we should not die here immediately`. They still show as defects in
  standalone `EVerest/libiso15118`, and **that repository is not maintained**; everest-core's
  `lib/everest/iso15118/` is the only tree that decides.
  Two more needed their argument rewritten and **were rewritten on 2026-08-11**:
  [ocsp-absent](reports/everest-d20-ocsp-absent.md) rested on three absences of which `main` has filled
  two, so the ask is now three ordered one-line changes rather than "implement OCSP";
  [client-auth](reports/everest-d20-client-auth.md) §1's TLS 1.2 path turns out to be deliberate,
  documented, and *correct in the library that serves both protocols* — the defect is a `-20`-only
  module opting into it, so the fix is one line at the call site. Neither measurement changed; both
  reports got smaller. **The rest of every checklist is judgement, and stays with a person.**
- ~~**The eighteenth needs one thing that is ours:** the contactor report has never been seen happen.~~
  **Done 2026-08-09**, hours after it was written: `ac_contactor_closed(false)` published on their own
  interface inside the 3 s window, `PowerDeliveryRes(OK)` ~95 ms later and three charge loops after
  that, 2 of 2, against a control that fails at 3.000 s
  ([run notes](interop-runs/2026-08-09-everest-ac-contactor-injection/notes.md)). It did **not** buy
  the two AC matrix cells, which was the hope — and the reason given here for four days was wrong.
  <br>**Bought on 2026-08-13, and not by more capability.** The injection was not "not the same
  capability as driving their EV-side hardware"; driving their EV-side hardware was never what was
  missing. Their contactor confirmation was already being produced — 4,948 s too early, in a state that
  does not read `ClosedContactor` — and the whole wall was that `libiso15118` remembers nothing that
  arrived before the 3 s window opened. Moving the car's CP command *into* the window bought both cells,
  five sessions, nothing injected
  ([run notes](interop-runs/2026-08-13-everest-d20-ac-contactor-window/notes.md)). The `cphold` control
  still walls, which is now the evidence rather than the obstacle.
- **A methodological item, from the EVerest MQTT run:** *"Run every future session twice, in every
  harness. One session is not a test of a station."* Not systematically applied.
- **An SDP security value nobody defines, asked of every SECC on 2026-11-28.** The question comes from
  the concept paper [ISO 15118 over SSH](https://github.com/OpenChargingTechnology/Whitepapers/blob/master/ISO15118-over-SSH/README.md),
  §4.1, which proposes `0x20` for SSH. Each SECC was sent `0x20`, `0xFF` and `0x01` by multicast, with
  known values between them as controls
  ([run](interop-runs/2026-11-28-sdp-unknown-security/notes.md)):
  - **Silent:** EVerest 2026.10.0 (`EvseV2G`, `Evse15118D20` and `IsoMux`) and Josev.
  - **Answers with its own value:** ours and eVDriveFlow.
  - **Echoes the value back:** tux-evse, pointing at its **plain-TCP** port.

  Every SECC survived and answered the valid request that followed. EVerest going silent after 18 s
  is its `[V2G2-723]` setup timer, proven by two control arms, and not the probe.
  <br>**What is open from it is not in the matrix, and none of it is a cell:**
  - **Four side findings that no report holds yet.** They are not drafted, and whether they become
    reports of their own or sections of existing ones is undecided:
    - tux-evse `mem::transmute`s the untrusted security and transport octets into two-variant enums.
      That is undefined behaviour, and in this build it produced the echo.
    - tux-evse, in its no-TLS configuration, answers `0x00` with a TLS endpoint on **port 0**.
    - eVDriveFlow does not read the request. It sends the response it built at start-up to any datagram
      with a valid V2GTP header. If it is drafted, it goes with the other eVDriveFlow ones as a patch,
      because nobody there answers an issue.
    - Josev writes a ten-line traceback for every invalid datagram. That is log volume any sender can
      cause, and it is the weakest of the four; it may not be worth filing at all.
  - **Untested, and it needs a PLC interface:** eVDriveFlow advertised its ULA in the Docker network
    instead of a link-local address. Whether it does the same on a real interface is not known.
  - **The EVCC rules the run produced live only in the paper.** They are: send `0x20` and the fallback
    request right after it; treat an answer of `0x20` as a claim; confirm SSH by the `SSH-2.0-` banner.
    No EVCC of ours implements them, and no SECC of ours offers SSH. That is concept work, not a gap
    in what we have shipped, and it gets its own entries here once the paper turns into an
    implementation.
- ~~**A candidate seventeenth filing, unwritten:** counterparty `iso-20` certificate scripts that emit
  secp256r1 material.~~ **Written 2026-08-08:**
  [`josev-iso20-pki-curve.md`](reports/josev-iso20-pki-curve.md). It turned out to be one script in two
  homes rather than a habit across counterparties — `create_certs.sh` in `SwitchEV/iso15118` and in
  EVerest's fork of it, whose `iso-20` branch selects the same `prime256v1` as `-2` under its own
  `# TODO Check correct version for ISO 15118-20`. Measured across all five branches of the generated
  set, and the report leads with the consequence rather than the table: `-20` contract provisioning
  cannot complete with that key material at all, the schema's key-wrap curve choice being `SECP521` or
  `X448` and nothing else
  ([measurement](interop-runs/2026-08-08-everest-oem-provisioning-chain/notes.md)). The requirement side
  — `[V2G20-2674]`, `[V2G20-2319]`, `[V2G20-2320]`, Tables 6 to 8 — is in
  [`normative-basis.md`](normative-basis.md), which is what made it filable at all.
- ~~**Kotlin and Swift parity** — Dynamic control mode and energy-transfer-mode selection exist in the C#
  EVCC and not in the ports.~~ **Closed 2026-11-28.** Checked that day, the entry was half stale: both
  ports had long had Dynamic control mode (held to `iso20-*-eim-dynamic`) and the `-2` choice of
  energy-transfer mode. What they lacked was the `-20` bidirectional service and the
  `SupportedServiceIDs` filter, both of which the C# car uses against EVerest and eVDriveFlow. Worse
  than missing: the ports' rankings already listed 5 and 6, so a station offering only a BPT service
  got it selected and then charge-only `CPD` and charge-loop types, the shape EVerest refuses
  `FAILED_WrongChargeParameter`. And their service choice walked the station's catalogue rather
  than their own ranking, the defect the C# car lost after the 2026-08-05 MCS_BPT run. Now both ports
  have `preferBidirectionalService` and `supportedServiceIds`, build the `BPT_*` types under a BPT
  service, and rank as C# does. Five new traces hold them: `iso20-dc-eim-bpt`, `iso20-ac-eim-bpt`,
  their `-dynamic` twins, and `iso20-dc-eim-filter`, each with a negative that diverges without the
  option.

## Where the codec stands, for contrast

Closed, and worth stating because it is the part that used to hold the open questions:

| | `-2` | `-20` |
|---|---:|---:|
| byte-exact through EXIficient | 183 of 186 | 345 of 353 |
| length differences, all measured | 2 | 8 |
| unreadable by an independent codec | 0 | 0 |
| unexplained | 1 — and it is [V2Gdecoder's](reports/v2gdecoder-fuzzy-grammar.md), not ours | **0** |
