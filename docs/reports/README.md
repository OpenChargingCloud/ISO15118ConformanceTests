# Findings written up for the counterparty they belong to

> **Which of the 49 are still live — counted 2026-11-27.** "Thirty-five sendable reports, forty-nine
> issues" below is file arithmetic. It does not subtract what upstream fixed. Sorted by the newest
> version of each counterparty:
>
> | | issues | which |
> |---|---:|---|
> | **live in the newest version** | **38** | **EVerest 2026.10.0, 17:**<br>• `isomux` §1, §2, §4<br>• client-auth §1, §2<br>• `metering-chain` (both)<br>• `d20-meter-info`, `d20-trust-anchor`, `d20-sequence-timeout`, `d20-eim-rejection`, `d20-ac-contactor-edge`<br>• `session-id-zero`, `certificate-update`<br>• `renegotiation-supply`, `ev15118-plaintext-iso20-offer`<br>• `loop-shutdown`'s mechanism<br>**SwitchEV / EVerest's Josev fork, 6.** **eVDriveFlow, 6.** **tux-evse, 6.** **V2Gdecoder, 2.** **libcbv2g A, 1.** |
> | half fixed, rewrite before sending | 1 | libcbv2g B |
> | live only in the 2026.02 line (backport asks) | 7 | **Fixed in 2026.10.0, live in 2026.02.2:** `session-log-responses`, `evse-security-ocsp-dropped`, `d20-ocsp-absent`, `d20-rng-entropy`, client-auth §3<br>**`PyEvJosev`, which 2026.10.0 removed:** `josev-iso20-evcc-charge-loop-pacing`, `pyevjosev-manifest-services` |
> | fixed everywhere | 3 | `paymentdetails-crash` (reported by someone else, fixed, now the advisory amendment), `isomux` §3, libcbv2g C |
>
> Sources:
> - **EVerest:** the release tag, and 16 of its 17 live findings reproduced on the wire on 2026-11-27
>   ([run](../interop-runs/2026-11-27-everest-2026.10.0-findings-live/notes.md); the plaintext offer
>   in [its own](../interop-runs/2026-11-27-everest-2026.10.0-notls/notes.md); `isomux` §4 in
>   [another](../interop-runs/2026-11-27-everest-2026.10.0-isomux4/notes.md)). Only `loop-shutdown`'s
>   mechanism was read in the tag rather than driven: `poll_once()` still catches `std::runtime_error`
>   alone and returns `false`, and the loop ends.
> - **The rest:** HEAD on 2026-11-27 against the 2026-11-04 re-sweep. Seven of the eight repositories
>   have not moved. `SwitchEV/iso15118` moved by three CI-only commits
>   (`.github/workflows/claude*.yml`), so all its findings stand.
> - **Not counted:** the two withdrawn EVerest reports that the release also fixed
>   (`d20-ac-namespace`, `iso20-ac-contactor-latch`).

> **EVerest's `Evse15118D20` as the `-2` station, 2026-12-29 (2026.10.1).** `EvseV2G` and `IsoMux` are
> being retired, so every report against them was asked of the successor. Not carried over: `session-id-zero`,
> `certificate-update`, `isomux` §1 and §4, `session-log-responses`, the incoming half of `metering-chain`.
> Still live there: the outgoing half of `metering-chain`. `renegotiation-supply` is repaired except for a
> race. **One new finding**, the fifty-first: `d20-iso2-contactor-before-session`. The table above counts
> 2026.10.0 and does not include it. [run](../interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/notes.md).
>
> **Seen the same day, not drafted:** two defects of `EvseV2G` with paused sessions. `main` removed the module on
> 2026-12-02, so they concern the release lines only. [run](../interop-runs/2026-12-29-everest-2026.10.1-iso2-pause-resume/notes.md#two-defects-in-evsev2g).

> **Josev has moved, 2026-12-29.** `SwitchEV/iso15118` is now `ecog-io/iso15118`, and EVerest's fork
> `ext-switchev-iso15118` is archived, so a report that was to go to both has one address left. **One new
> finding**, the fifty-second: `josev-exicodec-signedinfo`. The older Josev reports have not been read again
> against today's `main` (`7a65f8c`), which changed several of the state files they cite.

> **EVerest re-swept 2026-11-04 — ten of these are obsolete.** Every EVerest report was re-read
> against `everest-core` `main` (`5d83027`): ten are **fixed upstream and must not be sent**, two are
> fixed in part, seven are still live, and one stays withdrawn. Each says which at its own top; the
> measurement is in
> [`2026-11-04-everest-main-resweep`](../interop-runs/2026-11-04-everest-main-resweep/notes.md).
> **The other five were re-swept the same day** and almost nothing moved: of their twenty reports,
> **one is fixed** (libcbv2g issue C), **one is half fixed** (issue B) and **eighteen are live** —
> `EDF-Lab/eVDriveFlow`, and all three tux-evse repositories, are at the exact commits the reports
> pinned. [`2026-11-04-counterparties-resweep`](../interop-runs/2026-11-04-counterparties-resweep/notes.md).

Everything this suite found *in somebody else's stack*, drafted as a report they could act on. All of
them are **drafts, not sent** — and for EVerest, ten are now drafts that never will be: they are
written to be posted by a person, under their own name, in
their own words — every one ends with a *Before sending* checklist whose unticked items are the parts
only a human can do.

Each report follows the same shape, and the shape is the point: what was run and against which commit,
the observed behaviour with their own logs rather than our summary of them, where in *their* source it
appears to come from, why we think it is worth fixing, and a suggested fix offered rather than
asserted. Where we worked around something to keep going, the workaround is named — including when it
was our own configuration we bent.

**What "draft, not sent" at the top of each file means, exactly:** not filed with the project — no
issue, no pull request, no security advisory. It does **not** mean the counterparty has never heard of
the finding. This repository is public, so every file here has been readable since August; and for
EVerest, individual findings have been raised directly and on the record in the Open Charge Alliance's
Cyber Security Task Group, which minutes and records its sessions. Both of those happened, and neither
produced a fix that references us or an acknowledgement we could point at — which is the evidence for
the rule above rather than an argument against it. A report counts when it is in the project's own
intake.

**One check belongs in that shape and was missing from all of it until 2026-11-05: the counterparty's
own advisory database.** Before a report is written, held, re-read or sent, ask whether the defect, or
the check it is about, already has a GHSA or a CVE — `gh api repos/<org>/<repo>/security-advisories
--paginate` carries the summary, the severity, the credited reporter, the affected ranges and the
patched versions, so it is one call. For EVerest that returns **72** published advisories, including a
whole Quarkslab audit sponsored by OSTIF, and until that date nothing in `docs/` referenced a single
one of them. It changes three things about a report: whether it is new at all (two of ours were
reported by other people while we held them), what document it should be (`session-id-zero` is the
regression left by the fix for CVE-2025-68140 — an advisory, not a bug report), and which arguments
the counterparty has already accepted or already refused in public (they fixed a 32-bit `mt19937`
seed as a High in `EvseSlac`; they declined to change the `terminate_connection_on_failed_response`
default and said so in CVE-2025-68139). The second check it implies is just as cheap and was missing
too: read the **release** tree, not only `main` — a fix on `main` is not a fix anyone can install, and
the 2026.02 maintenance line did not get most of them.

**In what order to send them: [`sending-order.md`](sending-order.md).** The table below is how you find
a report; that file is how you work through them — thirty-five sendable reports carrying forty-nine
issues across six projects (the fiftieth filing, placed there on 2026-11-27, made it thirty-five), plus the one advisory amendment that is not a report, with the rules that produced the order, the hard dependencies, and the one anti-dependency
that would blur two findings into one. Those counts are the August figures and are **not** adjusted
for the 2026-11-04 EVerest re-sweep; the OCSP dependency, which was the sharpest of the five, is now
void because both halves are fixed.

## What is here

| Report | To | Issues | One line |
|---|---|---|---|
| [`evdriveflow-headless-session.md`](evdriveflow-headless-session.md) | EDF Lab (eVDriveFlow) | **1**, **2**, plus two secondary | The documented no-GUI path cannot complete a session, for two independent reasons: EOF on stdin reads as "Enter pressed", and `hasattr` on an xsdata `Optional` field nulls the EV's own target SOC |
| [`evdriveflow-authorization-setup.md`](evdriveflow-authorization-setup.md) | EDF Lab (eVDriveFlow) | **4** | A station offering PnC alongside EIM — which `[V2G20-2566]` explicitly permits — raises `NotImplementedError` in their EV: the loop has no `break`, so any offered service it does not implement ends the session wherever it sits in the list. What looked like a second defect behind it was issue 1 (the `stdin` wall), and saying so is half the report |
| [`evdriveflow-session-id.md`](evdriveflow-session-id.md) | EDF Lab (eVDriveFlow) | **5** | Their `-20` SECC **never reads the incoming SessionID**: fifteen `process_*_request.py` handlers write their own id into the response header and none compares, so `[V2G20-460]` is unimplemented and any request at all is served as the session owner's. Two of the four `-20`/`-2` stacks audited get it right, one has a narrow defect, this one has none of it. **On their station 2026-08-15, and it went further than the checklist expected**: with `DEADBEEFDEADBEEF` and with eight zero bytes, **ten message types answered `OK`** — `AuthorizationSetup` through **`PowerDelivery`**, the request that closes the contactor — in sessions identical to the control message for message, with their own debug log printing the foreign id three lines above the answer that ignores it. The same probe is **refused** by EVerest's `-20` station, which is what rules out the instrument; the source grep was re-run **inside the container that answered**. Ten of the thirteen handlers the rule applies to — and reaching ten rather than three took teaching our own EV to send a legal `SupportedServiceIDs` filter, since their *other* defect ends every unfiltered session at the fifth message |
| [`evdriveflow-session-id-entropy.md`](evdriveflow-session-id-entropy.md) | EDF Lab (eVDriveFlow) | **6** | `generate_random_session_id()` draws `secrets.randbelow(10⁸)` and zero-pads it to eight ASCII digits, so the 64-bit `SessionID` never leaves a 10⁸-wide corner of its field: **26,6 bits of entropy where `[V2G20-2621]` requires 58**, and a repeat expected after ~10 000 sessions. The generator is right and the range is not, which is the whole report. Their own docstring cites the requirement and says it *might have security issues* — so the news is the number and the one-line fix (`secrets.token_bytes(8)`). Says out loud that it buys nothing until issue **5** is fixed: a value nobody compares does not have to be hard to guess. **On the wire 2026-08-15**, 24 consecutive sessions against their own station: **24 of 24 eight ASCII digits, 24 distinct**, all inside `[0, 10⁸)` — and read out of `SessionSetupRes` with **no EXI decoder**, because the field sits at a one-bit offset and a single bit shift makes the digits legible as text. That a SessionID can be read out of a hex dump is the shortfall wearing different clothes |
| [`evdriveflow-service-discovery-filter.md`](evdriveflow-service-discovery-filter.md) | EDF Lab (eVDriveFlow) | **3** | `SupportedServiceIDs` is optional — omitting it means *"list everything"* — and their station dereferences it unconditionally, so **every EV that does not pre-filter** dies at the fifth message. In the same three lines, a filter naming neither of their two services leaves the mandatory `EnergyTransferServiceList` unset behind an `OK`. Both are the `Optional`-is-`None` family the report counts: seven `hasattr` sites in four files, on both sides. **Two additions 2026-08-15.** Sending the element shows what the wall is in front of: their station then runs the whole DC sequence to `PowerDelivery`, all `OK` — so this is a working station with one line between it and every conformant car. And the identical unguarded read is in the **charge loop** (`process_dc_charge_loop_request.py:114`, the optional `DisplayParameters`), where it is hit by a session that has done everything right — same pattern, second file, first time observed |
| [`tux-evse-tls.md`](tux-evse-tls.md) | IoT.bzh (tux-evse) | **A**, **B** | Over TLS the EVCC signs every `AuthorizationReq` (so no shipped scenario runs over TLS at all), and the pinned cipher profile contains neither suite ISO 15118-2 prescribes |
| [`tux-evse-spin.md`](tux-evse-spin.md) | IoT.bzh (tux-evse) | **C**, **D** | One connection that pauses or closes sends the binder into a 200,000-line-per-second log loop — and SIGTERM stops the logging without ending the process |
| [`tux-evse-capture-fidelity.md`](tux-evse-capture-fidelity.md) | IoT.bzh (tux-evse) | **E**, **F** | A replayed capture never puts the car's real protocol offer on the wire — their converter parses it and drops it — and the closing SDP verb is hardcoded to the wrong API in DIN scenarios |
| [`everest-evsev2g-session-log-responses.md`](everest-evsev2g-session-log-responses.md) | EVerest | one | `session_logging` publishes every **response** sized by `conn->payload_len`, which still holds the preceding *request's* length — the record is taken before `v2g_outgoing_v2gtp()` writes the response header — so a logged response is truncated, or padded with stale buffer, under the correct message name. Measured against their own published stream on **2026.02.1**: a complete DC charge, 43 requests byte-exact and 43 of 43 responses carrying the request's length — and 42 of them the version byte `0x00`, so the record is not a V2GTP frame at all |
| [`everest-evse-security-ocsp-dropped.md`](everest-evse-security-ocsp-dropped.md) | EVerest | one | `to_everest(CertificateInfo)` copies six of seven members and forgets `ocsp`, so the OCSP data libevse-security collected for the chain never reaches the TLS server: it caches nothing, and **no EVerest station ever staples an OCSP response**. `[V2G2-871]` and `[V2G20-2388]` require it, `[V2G20-2372]` makes the EV always ask, and `[V2G2-873]` makes a conformant EV close the connection when nothing comes back. Measured off their own MQTT reply — no EV, no session |
| [`everest-isomux.md`](everest-isomux.md) | EVerest (`IsoMux`) | **four**, one per section | Four defects in the one module that fronts both protocols, merged into one report on 2026-08-10 because they are one module and — for three of them — one shape, *a decision taken on information the module does not have or does not read*: the backend is chosen on the **first** `-20` entry and never on `Priority` (`[V2G2-169]`); TLS is capped at 1.2 and `-20` is routed onto it anyway, so the `-20` backend is reachable **only** by a non-conformant EV (`[V2G20-2356]`); a failed V2GTP header read is logged and then ignored, so the routing decision is taken from a buffer that was never filled; and the TLS server boots with **`trusted_ca_keys support disabled`**, the extension `[V2G2-651]` obliges every EV to send. Both backends behind the mux implement the first correctly. **§4 measured further 2026-08-15**: a **second V2G root with a valid chain under it** changes nothing — the two boot lines are identical, so *"then configure a trust anchor"* is closed. **And §4 is decided 2026-08-16, in four arms with the ClientHello on tape**: naming root **B** while trusting only B is refused, naming root **B** while trusting only **A** completes a full DC session, and a control brackets both. The capture shows the car naming one authority (`cert_sha1_hash` of `CN=V2GRootCA-B`) and the mux answering with a chain that verifies under root **A** and fails under B, while `CN=SECCCert-B` sat installed and valid. **The extension arrives and changes nothing** — consequence measured, not inferred from the boot line. It took building `[V2G2-651]` on our side first: §2's TLS 1.2 cap made `openssl -requestCAfile` useless (that is the TLS 1.3 extension), so the client had to be one that speaks RFC 6066 over TLS 1.2, and **that also dissolved the §2/§4 coupling this row used to assert** |
| [`everest-d20-ac-namespace.md`](everest-d20-ac-namespace.md) | EVerest (libiso15118) | one | A DC-only `Evse15118D20` answers **`OK_SuccessfulNegotiation`** to an offer containing nothing but `urn:iso:std:iso:15118:-20:**AC**` — both namespaces go into the same priority map with no reference to what the station serves. `[V2G20-169]` makes the station's own capability a filter *before* the ranking; this implements the ranking and skips the filter. The session then spends session setup, an authorization and a token before dying at `ServiceDiscovery` on services 2 and 6. **The sibling of `everest-isomux.md` §1, from the other side** |
| [`everest-d20-meter-info.md`](everest-d20-meter-info.md) | EVerest (libiso15118) | one | Their `-20` charge loop reads `MeterInfoRequested` off the request and forwards it as a feedback signal, then never sets `meter_info` on the response — one `TODO` between the two. Measured over a complete 70-exchange DC session with a control: **our request changed by one bit (`0x81`→`0xa1`), their responses were byte-identical between the two runs**, so the answer does not depend on the question. `[V2G20-1082]` makes it a *shall* once asked; with the element never set, `[V2G20-1083]`'s `MeteringConfirmation` and `[V2G20-1919]`'s kWh receipt have no way to start, so the `-20` signed-metering path is unreachable rather than partial. **The first of these that needed a capability of ours first**: our EVCC hardcoded the ask to `false` until the same morning |
| [`everest-d20-trust-anchor.md`](everest-d20-trust-anchor.md) | EVerest (libiso15118 · libevse-security) | one | The `-20` station loads the **MO** root as a trust anchor for the EV's TLS client certificate and never an **OEM** root, so with their own unmodified PKI a **vehicle** certificate gets `certificate verify failed` and a **contract** certificate gets `Verify certificate result is okay` followed by their own line **`Vehicle Cert is available`** — which then becomes the `[V2G20-2677]` resume binding. `[V2G20-2331]` anchors vehicle certificates at an OEM (or V2G) root; `[V2G20-2401]` names exactly those two in `certificate_authorities`; clause 7.3.1 puts contract certificates at the application layer. **Not fixable in the `-20` module alone**: `CaCertificateType` has no `OEM` value to ask with |
| [`everest-d20-ocsp-absent.md`](everest-d20-ocsp-absent.md) | EVerest (libiso15118) | one | `openssl s_client -status` against their `-20` station gets **`OCSP response: no response sent`** on both TLS versions. **Re-argued 2026-08-11**: at `2026.02.1` the reason was that `libiso15118` had no OCSP code at all — three absences, each sufficient. On `main` two of the three are filled, because the `-20` TLS layer was rebased onto `lib/everest/tls`, which has the `OcspCache` and the `status_request` callback, and `ChainConfig` now carries `ocsp_response_files`. The measurement is unchanged and the ask is now **three one-line changes in three files that only work in a given order** — `to_everest` copying `ocsp`, `include_ocsp = true`, and passing the list instead of `{}` — with a table saying what each one alone achieves: nothing. Their own `<n> certificates != <n> OCSP responses` warning fires once per TLS **session setup** — **measured on a `main` build, 2 of 2**, on their stock `-20` SIL config, so the shortest route into the issue is their own log rather than our reading. Two corrections on the way there, both from tracing the call graph: it is not at process start, and an SDP request alone is not enough either, because the station answers *"Ignoring SDP request because dlink is not ready"* before the connection factory runs `[V2G20-2372]` makes every `-20` EV ask, `[V2G20-2388]` obliges a public SECC to answer, `[V2G20-2398]` is the exemption to ask about. Controlled against `IsoMux`, whose own `OcspCache::lookup` ran on the same request |
| [`everest-d20-client-auth.md`](everest-d20-client-auth.md) + [`everest-d20-client-auth/`](everest-d20-client-auth/README.md) | EVerest (libiso15118) | **§1**, **§2**, **§3** — split into three postable issues 2026-08-12 | Their `-20` station switches client-certificate verification on **from the `supported_versions` list in the `ClientHello`**: offer TLS 1.3 and it demands a vehicle certificate; offer TLS 1.2 alone and it sends no `CertificateRequest` — and then answers `supportedAppProtocolReq(-20:DC)` with `OK_SuccessfulNegotiation` and mints a session id, so an anonymous peer reaches `AuthorizationSetup`. Two `openssl s_client` calls reproduce it. **Re-argued 2026-08-11 and §1 got smaller**: on `main` the mechanism sits in `lib/everest/tls` behind `verify_client_on_tls13`, with the reasoning written out — and it is **correct there**, because that library serves `-2` and `-20` from one code path. The defect is that a `-20`-only module opts into ISO 15118-2's leniency (`out.verify_client = false`), so the fix is **one line at the call site** and costs no conformant interop, `[V2G20-1237]` putting a conformant `-20` EV on TLS 1.3 anyway. The assumption is never checked downstream either — the station that declined to authenticate the peer *because it looked like `-2`* then serves it `-20`. §2 is unchanged at the new location: no `certificate_authorities` (`[V2G20-2401]`), OpenSSL's signature-algorithm defaults rather than Table 8 (`[V2G20-1667]`), a named group outside Table 7 (`[V2G20-2460]`) — while the Table 6 cipher suites are set exactly right. It now names the **two things that look like `certificate_authorities` and are not**, peer-side chain selection and RFC 6066 `trusted_ca_keys`. **§3, added and measured 2026-08-12**, is that peer side: `[V2G20-1006]` obliges every EV to send its roots and `[V2G20-1007]`/`[V2G20-2379]` oblige the SECC to answer with a chain rooted in one of them — and `lib/everest/tls` reads the extension nowhere, fixing the chain at `cfg.chains[0]`. **Two roots installed with a valid chain under each: the EV asks for root A, the station serves root B — and serves the same chain when asked for B and when asked for nothing.** Three arms, byte-identical, with their own log naming the single leaf it chose before any `ClientHello` existed. It came out of asking whether a `-20` station owes `trusted_ca_keys` at all. It does not |
| [`everest-loop-shutdown.md`](everest-loop-shutdown.md) | EVerest | one | An exception from **any** `PollManager` callback ends `Evse15118D20`'s V2G loop for the life of the process: the SDP socket stays bound and unread, the charger answers nothing, and the module and manager both stay alive — so no supervisor built on process liveness can see it. **Re-pitched 2026-08-11.** It used to lead with a failed TLS handshake; that trigger is fixed on `main`, and so is a malformed SDP datagram, next to their own `// FIXME (aw): we should not die here immediately` — which is the whole argument in their words. The mechanism is untouched and **eight throw sites still reach it**, one of them seventeen lines from that `FIXME`. The consequence is measured on 2026.02.1; that it survives on `main` is a source reading, and the report says which is which in every section |
| [`everest-d20-sequence-timeout.md`](everest-d20-sequence-timeout.md) | EVerest (`libiso15118`) | one | `V2G_SECC_Sequence_Timeout` is a single 60 s constant armed from one call site, so a silent EV holds the **charge loop** — contactor closed — for a minute where Tables 216/217 give the SECC **0,5 s** (`[V2G20-1500]`, `[V2G20-1502]`). Measured against a normal-charge control **on both paths**, each from their own log: **60,0025 s** after `DcChargeLoopRes` (2026-08-11) and **60,0160 s** after `AcChargeLoopRes` (2026-08-15), agreeing to 14 ms as one shared constant should. The AC arm was run so that Table 216's row is a measurement rather than an inference from Table 217's. The arming, disarming and session-stop around it are all correct — one value, not a broken design. Their log line names a third number again (40 s, the EV's row of Table 215), identically on both paths |
| [`everest-d20-eim-rejection.md`](everest-d20-eim-rejection.md) | EVerest (`EvseManager` + `libiso15118`) | one | **A rejected EIM authorization is never reported to the `-20` stack.** `EvseManager` forwards verdicts to the HLC behind `} else if (pnc) {`, and `Evse15118D20` offers no PnC at all — so no verdict of any kind reaches it. Their `Auth` module logs `REJECTED` and their station keeps answering `AuthorizationRes = OK, EVSEProcessing = Ongoing`: **1 800 times, then `FAILED` at ≈180 s** (on 2026.10.0: ≈550 times, 54,9 s — the release cut the timer to 55 s, 2026-11-27), where `[V2G20-2230]` allows **1,5 s** and `[V2G20-2219]` names `WARNING_EIMAuthorizationFailure` — a branch their own `-20` library **has, and cites the requirement in**, unreachable because nothing sends the control event. Same shape as `IsoMux`: the layer that is right sits under the layer that decides. **What makes it sendable is the `-2` control**, run on the same station the same day: `EvseV2G` does the identical thing and is *correct* doing it, because `[V2G2-854]` requires `Ongoing_WaitingForCustomerInteraction` when no **positive** EIM information is available and `[V2G2-845]` has the EV keep asking — so the comment in `EvseManager` is ISO 15118-2's rule, correctly stated, applied to a protocol that changed it, and the obvious fix regresses `-2`. Four arms with a positive control; needed a new knob (`V2G_INTEROP_ONGOING`) because our own car's 60 s patience is shorter than all three of their timers and the first pass measured us instead of them |
| [`everest-d20-iso2-contactor-before-session.md`](everest-d20-iso2-contactor-before-session.md) | EVerest (`Evse15118D20`) | one | **A `-2` AC car already charging on basic signalling gets `FAILED_ContactorError`.** `EvseManager` reports the contactor once, on the change; `TbdController` drops the report when no session exists yet; the session starts with `contactor_closed{false}` and waits 4,5 s for a change that is past. `EvseV2G` from the same build charges the same car. Measured 2 of 2 against 2026.10.1 with that control, 2026-12-29. |
| [`everest-evsev2g-paymentdetails-crash.md`](everest-evsev2g-paymentdetails-crash.md) | EVerest (`EvseV2G`) | one | **A malformed contract certificate in `PaymentDetailsReq` crashes the V2G module.** `handle_iso_payment_details` parses the cert at `iso_server.cpp:982`, **uses** it at `:990` (`getEmaidFromContractCert`), and only checks the parse result at `:1006`. On unparseable DER the parse returns a **null** `certificate_ptr`, so line 990 runs `certificate_subject(nullptr)` — which opens `assert(cert != nullptr)` and then `X509_get_subject_name(cert)`: **SIGABRT** in a debug build (their CMake default), **SIGSEGV** in release. Reachable **pre-authentication** — `-2` TLS is unilateral and the crash is during parsing, before any signature check. **Reproduced on a running 2026.02.1 station on 2026-08-15, twice**, from a peer that presented no client certificate: SIGABRT at `openssl_util.cpp:775`, five frames from TCP connect. With a **control** whose certificate is well-formed and untrusted (answered `OK`, station alive) and a **liveness** arm afterwards, which corrected the consequence: the manager does **not** restart the module, it answers with *Terminating all modules* / *Exiting manager* and the next connection is refused. **Not** a controllable write — availability, not code execution — and **no ISO clause**, it stands on the crash. Josev and ours both **survive** the same bytes, differently. One reordered check fixes it. **Every technical box is now ticked**; what is left is a person choosing the disclosure route |
| [`everest-evsev2g-paymentdetails-advisory-amendment.md`](everest-evsev2g-paymentdetails-advisory-amendment.md) | EVerest (advisory **GHSA-qg7p-grpm-cg3f**) | one, in three parts | **Not a finding of its own — an amendment to a published advisory of theirs.** The crash in the row above was reported independently by `Mehrrun`, fixed by their PR #3047 and released in **2026.02.2** on 2026-11-05, and scored *medium, CVSS:3.1 6.5* — which is the arithmetic **ceiling** for an availability-only finding at `AV:A`/`S:U`, so the number is not the complaint. The **description** is: *"a null dereference that stops charging"* understates three measured runs in which the module's abort takes `manager`, `api` and every other module with it and the next connection is **refused**. Three asks, in descending order of how much is ours to ask: fix that sentence; add the **CVSS 4.0** vector the advisory lacks, with `R:U` for *recovery needs a human*; and reconsider `S:U` (`S:C` would be **7.4**), with the counter-argument from their own batch — `GHSA-4c89-v794-gr7v`, *"crashes entire charging station"*, is also `S:U` — stated for them rather than left to be found. **A fourth ask is gone since 2026-11-27**: it said the advisory's other patched version, 2026.10.0, did not exist, and the release on 2026-11-25 made the row true — read in the tag and probed on the wire. Carries the `main` arm too, which is in their favour: their fix answers `FAILED_CertChainError` on the wire, which neither Josev nor we do for unparseable DER. **No credit claimed.** The open box is the **channel**: no public comment box for a non-collaborator on a published advisory, and no global-Advisory-Database entry yet (the REST endpoint 404s), so their security policy is the default route |
| [`everest-evsev2g-certificate-update.md`](everest-evsev2g-certificate-update.md) | EVerest (`EvseV2G`) | one | `handle_iso_certificate_update` is `// TODO: implement CertificateUpdate handling` and `return V2G_EVENT_NO_EVENT` — the ordinary carry-on value, not `IGNORE_MSG` — so the dispatch **sends the response anyway**. `iso2_BodyType`'s bodies are a **union**, none of the three inits touches its members, and every `*ResType` starts with `ResponseCode`: the answer to a contract-renewal request is therefore the **previous message's** response code, `OK` in any session that got that far, with all five other mandatory elements stale bytes of another type. `[V2G2-556]` makes acting on the request a *shall*, `[V2G2-558]` makes `FAILED` the owed answer, `[V2G2-736]` the schema-conformant fill. Explicitly **not** a memory disclosure — the encoder bounds-checks lengths. **Measured 2026-08-16**: the response came back `ResponseCode = OK` and the receiving car threw on `DHpublickey: expected a 65-byte uncompressed P-256 point`, so of the two outcomes the report named it is the quiet one — it encodes, reaches a car, and claims success. Their Installation path logs a phase and waits 4 500 ms; the Update path logs none and answers in ~134 ms. Reaching it needed a car naming **their** advertised parameter set while sending the other message, which their state table admits and their advertisement does not — an off-profile probe, and the report says so. Bounded by a sweep of **all seventeen** handlers: sixteen assign `ResponseCode` between 2 and 13 times, this one never. Josev does not implement the feature either and answers `FAILED` correctly in nine lines |
| [`everest-evsemanager-renegotiation-supply.md`](everest-evsemanager-renegotiation-supply.md) | EVerest (`EvseManager` + `EvseV2G`) | one | **A DC renegotiation leaves the charger `Inoperative`.** `ChargeProgress = Stop` publishes `current_demand_finished`, which `EvseManager` binds to `powersupply_DC_off()`; `ChargeProgress = Renegotiate` sets a flag `EvseV2G` reads itself and publishes **nothing**, and `grep -rn "enegotiat"` over `modules/EVSE/EvseManager/` matches nothing at all. So the supply keeps serving, and `cable_check()` — which **verifies** the link is below 60 V rather than establishing it — times out on the `CableCheck` their own state machine correctly requires next: `MREC11CableCheckFault` → `Inoperative` → the station stops serving **the following** sessions until restarted. (2026.02.1; **2026.10.0 clears it at the unplug** and serves the next session, 2026-11-27.) Measured twice, and the second arm exists to rule us out: re-run with `EVReady = false`, byte-identical outcome, because nothing in that path reads the field. **The third instance of one shape** — the layer that is right sits under the layer that decides, after the EIM verdict and the contactor level. Explicitly the correction of a withdrawn neighbour: [`everest-evsev2g-renegotiation-cablecheck`](everest-evsev2g-renegotiation-cablecheck.md) blamed the state machine and was wrong; this report exists because fixing **our** car let the session get one phase further |
| [`everest-ev15118-plaintext-iso20-offer.md`](everest-ev15118-plaintext-iso20-offer.md) | EVerest (`Ev15118` / libiso15118 EV) | one | **With `tls: prefer`, a `NoTLS` answer leaves ISO 15118-20 in a plaintext offer.** Their EV asks for TLS in SDP, their own `Evse15118D20` answers `0x10`, and the EV connects over plain TCP with `-20:DC` first in its `SupportedAppProtocolReq` — `[V2G20-1805]`, `[V2G20-1237]`. `runs_over` narrows the offer after a TLS 1.2 or 1.3 handshake and keeps every protocol when there was none. The station warns about the session; the car does not. Measured 2026-11-27 with both peers theirs and two controls ([run](../interop-runs/2026-11-27-everest-2026.10.0-notls/notes.md)); unchanged on `main`. The fiftieth filing, not yet placed in [`sending-order.md`](sending-order.md) |
| ~~[`everest-evsev2g-renegotiation-cablecheck.md`](everest-evsev2g-renegotiation-cablecheck.md)~~ **WITHDRAWN 2026-08-15** | ~~EVerest (`EvseV2G`)~~ | ~~one~~ | **Their station was right.** The DC SECC state table goes `ChargeParameterDiscovery` → *Wait for CableCheckReq* (`[V2G2-565]`, `[V2G2-582]`) with no renegotiation exception, so `FAILED_SequenceError` is the correct answer to a `PowerDeliveryReq` that skipped `CableCheck` and `PreCharge` — and it is **our** car that skips them. The report leaned on Annex I, whose two diagrams carry `ChargingStatusReq/Res` and are therefore **AC**, where there is no CableCheck to skip. Withdrawn by working its own unticked gate (*"check the 2014 wording before posting"*) rather than by anything new arriving. The text below is the original: **A DC renegotiation is accepted and then cannot restart.** `PowerDeliveryReq(Renegotiate)` and the fresh `ChargeParameterDiscovery` are both answered `OK`; the `PowerDeliveryReq(Start)` that resumes the charge — the message `[V2G2-842]` names as the *next following* one — gets `FAILED_SequenceError`. `handle_iso_charge_parameter_discovery` puts a DC session into `WAIT_FOR_CABLECHECK`, whose mask admits `CableCheck` and `SessionStop` only, so their station wants the isolation test re-run. **Annex I's own sequence** goes `Renegotiate → ChargeParameterDiscovery → PowerDelivery → charging loop`, and the NOTE at `[V2G2-680]` says the contactor stays closed throughout — CableCheck is the test performed *before* it closes. The branch that would have accepted the restart already exists next door, gated on a pause flag. Measured on the wire against their stock DC SIL, no PKI and no TLS. **Carries the `-2` document caveat harder than most**: every quotation is from the 2022 DIS and the checklist says to re-read the 2014 wording first |
| [`everest-evsev2g-metering-chain.md`](everest-evsev2g-metering-chain.md) | EVerest (`EvseV2G`) | **two** | The ISO 15118-2 signed-metering path is open at both ends. **Out:** `handle_update_meter_info` reads `powermeter.energy_Wh_import.total` and never the `energy_Wh_import_signed` sibling on the same argument — there is nowhere to put it, and `SigMeterReading` occurs nowhere in the module — so `MeterInfo` reaches the wire with **two of its five elements**, against `[V2G2-902]`'s *shall* that it be the meter's own output and nothing else. **Back:** the EV's signed `MeteringReceiptReq` (`[V2G2-903]`, a *shall* on every PnC car) hits `publish_iso_metering_receipt_req`, an empty `// TODO`, and `ResponseCode = OK` unconditionally; `check_iso2_signature` has one call site in the module and it is the `AuthorizationReq`. Not verifying is permitted — `[V2G2-904]` is a **may** — but its NOTE 1's secondary actor is the alternative that `may` presupposes, and nothing is forwarded either. Measured off their own recorded frames with an independent codec |
| [`everest-d20-rng-entropy.md`](everest-d20-rng-entropy.md) | EVerest (libiso15118) | one | Four sites fill a security-relevant array from `std::mt19937` seeded with **one 32-bit** `random_device` draw, so the 64-bit `SessionID` and the 128-bit PnC `GenChallenge` both carry at most **32 bits** — against `[V2G20-2621]`'s 58 and `[V2G20-698]`'s 120, with `[V2G20-835]` requiring a cryptographically secure generator in the first place (and `[V2G2-835]`/`[V2G2-698]` saying the same under the same numbers). Measured twice: **49 of 49 SessionIDs their station had issued across twenty earlier interop runs were recovered from the 2³² seed space**, and a 16-byte challenge repeats 8 times in 262 144 draws where a `/dev/urandom` control repeats 0 — predicted 8, observed 8. Their own `EvseV2G` reads `/dev/urandom` for the same two values in `-2` and DIN |
| [`everest-evsev2g-session-id-zero.md`](everest-evsev2g-session-id-zero.md) | EVerest (`EvseV2G`) | one | Their `-2` station's `[V2G2-460]` check carries a `received_session_id != 0` conjunct, so a mid-session request with a SessionID of **eight zero bytes is served as the session owner** — and zero is the value ISO reserves for *"I have no session"*, and the value their own `v2g_session_id_from_exi` leaves behind when a peer echoes nothing. Three arms with a control on both sides: a flipped bit is refused, zero is not, and the responses to zero and to the correct id differ in no byte. Their DIN twin, their `-20` implementation and their own DIN test all get it right — the test with a **non-zero** id, which is why it survived |
| [`everest-iso20-ac-contactor-latch.md`](everest-iso20-ac-contactor-latch.md) | EVerest (libiso15118) | one | The `-20` AC `PowerDelivery` state assigns a **pointer** to its `bool ac_connector_closed`, so a board-support module reporting the contactor **open** latches it closed, cancels the timeout that would have refused, and answers `PowerDeliveryRes(OK)` — the mechanism by [`tools/everest-contactor-probe/`](../../tools/everest-contactor-probe/README.md), the behaviour [against their running station](../interop-runs/2026-08-09-everest-ac-contactor-injection/notes.md), 2 of 2 with a control |
| [`everest-d20-ac-contactor-edge.md`](everest-d20-ac-contactor-edge.md) | EVerest (libiso15118 · `EvseManager`) | one | **The `-20` AC contactor wait can only be satisfied by an event arriving during the wait.** `ac_connector_closed` is a per-entry `bool` written only by a `ClosedContactor` received while `PowerDelivery` is active, and `EvseManager` sends that event on a **Control-Pilot edge** only — `CarPluggedIn`, `PowerOn`, `PowerOff`. It holds the level in `contactor_open`, never re-reports it, and the request the state machine does send (`AC_CLOSE_CONTACTOR`) merely sets `hlc_allow_close_contactor`, which changes nothing when the contactor is already closed. So a contactor that closed a moment early cannot be learned about: the charger refuses to charge because it already can. **Measured with a positive control**, one variable — `PowerOn` at **−4,948 s** gives `FAILED_ContactorError` at 3,047 s, `PowerOn` at **+783…1005 ms** gives `OK` and a complete session, five times. Their `-2` twin is immune twice over: `EvseV2G` checks the current state *before* waiting and then re-tests a latched value in the wait. **Not the withdrawn latch report** — different lines, survives its fix, and on `main` the gate has widened to `is_ac_der_iec_charger()`. Deliberately makes **no** severity claim: whether a real EV at nominal PWM reaches state C that early is a question about their BSP |
| [`josev-iso20-pki-curve.md`](josev-iso20-pki-curve.md) | EVerest (`ext-switchev-iso15118`) **and** SwitchEV (iso15118) | one, filed twice | `create_certs.sh` branches on `-v iso-2\|iso-20` and the `-20` branch selects the same `prime256v1` as `-2`, under its own `TODO` — so `-20` contract provisioning cannot complete at all, the schema's key-wrap curve choice being secp521r1 or x448 and nothing else |
| [`josev-iso20-renegotiation.md`](josev-iso20-renegotiation.md) | SwitchEV (iso15118) **and** EVerest (`ext-switchev-iso15118`) | **§1**, **§2** | Their `-20` EVCC sends a correct `SessionStopReq(ServiceRenegotiation)`, our station answers `OK` without ending the session — and their EVCC then kills the link, because the renegotiation branch of `SessionStop.process_message` sets `next_state = ServiceDiscovery` and is **the only one of 28 transitions in the file that never calls `create_next_message(...)`**. Their own framework says so: *"Field `next_v2gtp_msg` is None but must be set because next state is not Terminate"*. §2 is upstream-only — `DCWeldingDetection` hardcodes `ChargingSession.TERMINATE`, so a DC/MCS EV cannot even ask — and **EVerest's fork has already fixed it**, which is worth telling upstream |
| [`josev-iso20-charge-loop-timeout.md`](josev-iso20-charge-loop-timeout.md) | SwitchEV (iso15118) | one | `V2G_SECC_SEQUENCE_TIMEOUT_{AC,DC,WPT}_CL = 0.5` are transcribed from Tables 216/217 into their own timeouts file and **referenced nowhere**; both charge-loop states hand on the 60 s baseline instead, so a silent EV holds the loop — contactor closed — for a minute where `[V2G20-1500]`/`[V2G20-1502]` give 0,5 s. Two lines to fix, and the constants already exist. **Measured on their SECC 2026-08-15**, four arms: **60,061 s** after `DC_ChargeLoopRes` and **60,060 s** after `AC_ChargeLoopRes`, with **their own log naming the value** — *"Waited for 60.0 s"*, printed from `DCChargeLoop` and `ACChargeLoop`. Both modes run because the fix is two lines and neither should rest on the other. The identical behaviour was measured against EVerest's implementation, so two independent `-20` stacks flatten the same override and all four intervals land within 60 ms. **Running it cost two harness fixes of ours first** — the fixture passed four of eleven parameters, so the first silent arm produced a complete session, and it dropped the power mode before the SAP handshake, so AC could not negotiate at all |
| [`josev-iso20-evcc-charge-loop-pacing.md`](josev-iso20-evcc-charge-loop-pacing.md) | EVerest (`PyEvJosev`) — **re-aimed 2026-08-15**, it was addressed to SwitchEV | one | The other side of the same table, and the only filing here about a **performance** criterion. Their `-20` EVCC turns the AC charge loop around in **≈532 ms** where Table 216 gives the EVCC **0,25 s** (`[V2G20-1499]`) — measured against our station's own conformant 0,5 s timer, which arms after our response is written and so measures exactly Figure 212's span: **2 of 2 strict runs die on the *first* charge loop**, and relaxing the timer to 20 s gives 44 pairs at ≈532 ms each from their own log. `V2G_EVCC_SEQUENCE_PERFORMANCE_TIME` is **not in `timeouts.py` at all** — a different shape from the SECC constant next door that exists and is unreferenced. **Written carefully as a deviation, not a violated timeout**: Figure 212's legend sorts the EVCC's threshold as *performance* and the SECC's as *error*, and there is no `[V2G20-443]`-shaped clause aimed at the car — the consequence lands at the station, where an EV above 0,5 s simply cannot charge. Not a charge-loop pacing decision either: the setup phase costs ≈573–600 ms per exchange, so it is the session's per-message cost. **Localized 2026-08-15, and it changed the addressee.** Not the codec — their own three log lines split each exchange into decode ≈30 ms, handling ≈1 ms, encode ≈30 ms, across four sessions and both roles, so the py4j round-trip §4 suspected first is an order of magnitude short. Not the EVCC — **Josev's own container turns the same charge loop around in 43 ms** in the identical scenario, twelve times faster than through `PyEvJosev`. The remaining 480 ms is not localized further, because their module clears the root logger and never sets a level, so the split cannot be taken inside it without a patch that changes what is measured — and the report hands over that sentence rather than a contaminated figure. Only visible because a conformant station was on the other end — their own `-20` station and this EVCC's own SECC both wait 60 s |
| [`josev-iso20-vehicle-certificate.md`](josev-iso20-vehicle-certificate.md) | SwitchEV (iso15118) | one | Their EVCC presents the **OEM provisioning** certificate as its TLS client credential, because the stack has no vehicle certificate: `grep -c VEHICLE shared/security.py` → **0**, nothing matches `vehicle_cert`/`VEHICLE_LEAF` under `iso15118/`, and `create_certs.sh` mints no branch — while the same leaf is also the `OEMProvisioningCert` of `CertificateInstallationReq`. `[V2G20-2339]` and `[V2G20-2342]` are two *shall*s for two credentials, clause 7.3.1 separates them, and `[V2G20-2598]` puts the **EVCCID** in the vehicle certificate's Common Name — where the measured leaf reads `CN=OEMProvCert`, carries two RDNs that requirement excludes, and has no `ExtendedKeyUsage` where Annex B.8 puts `id-kp-clientAuth`. **Nothing observably breaks** — our station completed a full DC session on it — and the report leads with that; the cost is `[V2G20-2677]`, which binds pause/resume to whatever the handshake presented. **The fix is a diff that exists**: their own downstream fork `26f7988` carries the whole `VEHICLE_*` path set and mints `CN=WMIV1234567890ABCDEX, O=Pionix` under the V2G root. A second half in the same function: `:171` verifies against the OEM root alone, where `[V2G20-2331]` also permits a V2G-rooted vehicle chain |
| [`josev-iso20-pause-resume.md`](josev-iso20-pause-resume.md) | SwitchEV (iso15118) | one | Pause/resume works in ISO 15118-2 and cannot work in -20: the `-20` `SessionSetup` compares the resumed session ID against the *live* connection instead of the preserved context, which its states never fill — so `OK_OldSessionJoined` is unreachable and every resume degrades to a new session |
| [`josev-exicodec-signedinfo.md`](josev-exicodec-signedinfo.md) | Josev (`ecog-io/iso15118`, formerly SwitchEV) | one | `EXICodec.jar` keeps only `URI` and `DigestValue` when it encodes a `SignedInfo` on its own and fills in the rest with SHA-256 constants. A `-20` signature made with SHA-512 can therefore not be verified, and a `Reference/@Id` is lost, which is their open issue #240. Switching only their Python to SHA-512 would make two Josevs agree with each other and with nobody else. |
| [`pyevjosev-manifest-services.md`](pyevjosev-manifest-services.md) | EVerest | one | `PyEvJosev`'s manifest under-documents `supported_d20_energy_services`, so a valid MCS configuration looks impossible — and an unrecognised entry is dropped in silence |
| [`v2gdecoder-fuzzy-grammar.md`](v2gdecoder-fuzzy-grammar.md) | FlUxIuS (V2Gdecoder) | **A**, **B** | A frame valid under two grammars is decoded by whichever sits first in the array, silently — and their DIN grammar rejects a real `ChargeParameterDiscoveryRes`, which the same fallback then answers for |
| [`libcbv2g-grammar-deviations.md`](libcbv2g-grammar-deviations.md) + [`libcbv2g/`](libcbv2g/) | EVerest (libcbv2g / cbexigen) | **A**, **B**, **C** | The document element codes are ordered by **type name** rather than element qname — five of the eight generated document grammars deviate from EXI §8.5.1, and in ACDP two messages swap identity so one decodes cleanly as the other; the WPT mid-sequence particle grammar returns success while **silently dropping** a set field; and every `minOccurs="2"` repeating particle gets a loop state with no exit, so three WPT types cannot be encoded at all — reproduced by [`tools/cbv2g-defect-probe/`](../../tools/cbv2g-defect-probe/README.md), and bounded by [`tools/cbv2g-grammar-sweep/`](../../tools/cbv2g-grammar-sweep/README.md) over all 4 792 generated states |

**Forty-nine filings written across six projects — three of them withdrawn**, and four of the rest have
to be sent **twice**.
`create_certs.sh` lives in `SwitchEV/iso15118` and in EVerest's fork of it, byte-identical in the
relevant block and 100 lines apart everywhere else, so one merge will not reach the other tree. The
contactor one is the same trap in a tidier form: `power_delivery.cpp` is byte-identical — 5663 bytes,
same SHA-256 — in `EVerest/everest-core` at `lib/everest/iso15118/` and in standalone
`EVerest/libiso15118`, and which of the two is generated from the other could not be told from outside.
The **forty-seventh** is the mildest version of the same problem and the only one where both trees were
**verified at HEAD on the day of writing**: `SwitchEV/iso15118` is still `d645255c` and
`EVerest/ext-switchev-iso15118` still `26f79889`, `timeouts.py` is identical in the two, and nothing in
the finding is fork-specific — so unlike the other three it may honestly be one upstream issue that the
fork inherits. Its checklist makes that a decision rather than an assumption.

The **eighteenth** went out of that pattern and came back into it within a day. It was written from a
source reading plus a probe, with *"this was not observed on the wire"* as the first item on its checklist;
the reproduction landed the same afternoon — 2 of 2 against their stock SIL, with a control that fails
the way it should — and the item is ticked. Worth recording because the intermediate state was the
right one to be in: the defect was not a matter of opinion even then, but a report that had blurred
"we read your source" into "we observed your station" would have been the fastest way to have a real
finding dismissed.

The **nineteenth** is the first one in this directory that has to say *our own peer was wrong too*. The
run that produced it needed an EV to offer ISO 15118-20 on a TLS 1.2 connection, which `[V2G20-1237]`
forbids — so the session that shows their station selecting `-20` there is a session our EVCC should
never have offered. The report says so before it says anything else, and then gives the two reasons it
does not think that weakens the finding: the SECC's obligation is written separately from the EVCC's
precisely for the case where the car gets it wrong, and the argument that actually matters — that no
*conformant* `-20` car can reach the multiplexer's `-20` backend at all — does not use that session.
It is also the first filing that exists **because the documents arrived**. The run is from 2026-08-06
and the notes closed it as *"a layering question, and a bigger conversation than this"* — deliberately
unfiled, on the grounds that we did not hold the requirement text. That changed on 2026-08-08
([`normative-basis.md`](../normative-basis.md)), and two observations parked as questions turned out to
be a `shall not` and, next door in the same function, a `shall`.

The **twentieth** is that second one: `IsoMux` never reads SAP `Priority`. It had been written down
three times and filed none, under a note that said the requirement had not been checked — the check now
comes back `[V2G2-169]`, and `[V2G20-169]` beside it, which happens to be the one case in this
directory where the `-2` document caveat could be answered rather than merely declared: three
independent places say it, one of them written against the 2014 edition.

The two are separate **filings** on purpose even though the same `if` decides both — sections of one
report since the merge, but two issues to post — and that pair is the clearest illustration of why this
directory splits things. They are different defects — one is *"do not
route `-20` here"*, the other *"route the entry the car ranked first"* — with different fixes, different
severities (one makes a backend unreachable, the other is a conformance point that costs no interop),
and different answers available to a maintainer: the first might reasonably be *"the mux is not meant
for that"*, the second cannot be, because the two modules behind the mux both implement the rule
already. Filed together, one reply would have covered both and the weaker answer would have decided it.

[`everest-d20-client-auth.md`](everest-d20-client-auth.md) applies that rule to a report written as one
piece from the start: two numbered sections, and the checklist says to file two issues. §1 — the station
decides whether to authenticate the EV from what the EV *offered* — has a reasonable answer available
(*"the TLS 1.2 path exists so the same process can serve ISO 15118-2"*), and if §2 were part of the same
issue that answer would close it too. §2 has none: the `certificate_authorities` extension, the Table 8
signature algorithms and the Table 7 named groups are missing whatever the verify mode ends up being.
One reading of one function, one patch a maintainer would plausibly write — and still two issues,
because that is where a reply lands.

It is now **three**, and on 2026-08-12 they were actually split, into
[`everest-d20-client-auth/`](everest-d20-client-auth/README.md): three self-contained postable texts,
each naming the other two, with the full report demoted to the *account* — how each finding was
reached, on which build, and what we got wrong on the way. **That separation is the point.** An issue
is not the place to show your work, and a maintainer reading three pages of our reasoning is a
maintainer who has not yet reached the patch. The directory's README also carries something the
reports had not needed before: a suggested **posting order**, 1-3-2, which is about being heard rather
than about severity — that order is 3-1-2, and it says so.

The letters and numbers are per counterparty and exist to
keep separate filings separate: IoT.bzh's A and B are the TLS pair, C and D the loop and the signal
handler, E and F what a converted capture loses — six issues, not one, and a fix for any of them does
not touch the others. EDF's 1 and 2 are likewise independent, and fixing 1 is what reveals 2; their 3
is in a different file again and is the one that needs no misbehaviour from the other side at all.
Their 4 is the one that had to be *un*-split: it was drafted as two, because the session also died
behind it, and the second half turned out to be issue 1 — the `stdin` wall — seen from the far side.
Half of that report is now the paragraph saying so, which is the only thing that stops it reading as a
duplicate.
V2Gdecoder's A and B are the same shape again: independent, and the first is what makes the second
expensive to find. libcbv2g's are three different grammars in the same generator, and its C is the one
finding in this directory that is not a difference of opinion at all — three types that no caller can
encode.

The libcbv2g report is the only one where **we changed our own stack because of what we found**: this
project reproduced both of those grammars deliberately, for byte-compatibility with the reference
encoder, and stopped on 2026-08-08. The report says so, which is why its A is written as a question
rather than a verdict — if there is a rationale for the sort key we cannot see, we would change back.

It is also the only one that has since been **bounded**. All three came out of round-tripping our own
corpus, which limits them to the grammars our vectors walk; on 2026-08-11 the generated C was read
instead, all 4 792 states of it
([run notes](../interop-runs/2026-08-11-libcbv2g-grammar-sweep/notes.md)). That found no fourth defect —
261 content models hold — and it corrected A: the ordering is a sort by type name reaching five document
grammars, not a grouping of shared types confined to ACDP. A filing that says how far the search went is
worth more than one that does not, and this is the first here that can.

The **two entropy reports** are the first pair here that no message could have produced. Every other
finding in this directory is visible in something a peer sent or failed to send; `[V2G20-2621]` and
`[V2G20-698]` are requirements about *how many bits are inside* a field whose width, position and
schema validity are all correct. Four `-20` stacks were audited, all four emit a legal SessionID every
session, and two of them carry a third of the entropy the standard asks for. No corpus, no reference
codec and no loopback test can see that — which is worth saying out loud in a repository whose usual
oracle is bytes.

They are also the pair that best shows what keeping old artifacts buys. The EVerest one is a
*measurement* rather than a source reading only because twenty earlier runs had recorded 49 SessionIDs
their station issued, for entirely unrelated reasons; recovering all 49 from a 32-bit seed space made
a claim about their binary out of what would otherwise have been a claim about their code
([run notes](../interop-runs/2026-08-11-everest-d20-rng-entropy/notes.md)). The eVDriveFlow one had no
such luck and says so on its first line.

And they are split for the usual reason, sharpened: same requirement, two projects, two entirely
different causes — a correct generator used over a 10⁸ range, and a full range filled by a generator
that is not cryptographic. A single report saying *"use a CSPRNG"* would have been **wrong about
eVDriveFlow's code**, which already does.

The **forty-seventh** is the first filing here about a requirement that is not an error criterion, and
that is why it is dated a day later than the measurement it rests on. ISO 15118-20 puts two thresholds on the same
interval — the car's turnaround between a response and the next request — and Figure 212's legend sorts
them into different kinds: *performance* for the EVCC, *error* for the SECC. The obvious report,
*"your EV violates a 0,25 s timeout"*, is wrong in one word and closable in one sentence, and the number
in it would have been right. So the measurement sat in the run notes under an explicit *"the filing waits
on this"* until [`normative-basis.md`](../normative-basis.md) had read Tables 216–218 and Figure 212 on
2026-08-13, and the report now leads with the distinction rather than defending it at the bottom.

It is also the clearest case in this directory of **two implementations hiding one defect from each
other**. Their `-20` station waits 60 s where the table says 0,5 s
([`everest-d20-sequence-timeout`](everest-d20-sequence-timeout.md)); their EV takes 0,53 s where the same
table gives it 0,25 s. Ship those two together — which is exactly what EVerest's SIL does — and neither
is observable. It took a station that enforces its own half, and that station enforced it against *us*
first: the strict arm's abort is our timer, added on 2026-08-11 after measuring theirs, meeting a peer
for the first time.

## What is deliberately not here

Observations we could not raise honestly. Three kinds recur:

- **Design properties, not defects.** tux-evse's responder answers only the car in its recording; that
  is what a replayer is. Those are written as questions in an *Also seen* section, or left out.
- **Things we caused.** Where a run needed us to deviate — unpinning our cipher list, relaxing an
  `expect` block, editing a value inside a throwaway container — the deviation is recorded in the run
  notes and the finding is only reported if it survives without it.
- **Our own faults.** Those go the other way: into the app, as a fix and a regression test. Three of
  them came out of these runs (a sequence guard that closed the socket instead of answering, a
  hardcoded 2020 timestamp, an AC schedule rounded 40 W below what a real charge point offers). The
  interop matrix in the top-level [`README.md`](../../README.md) marks which counterparty found each.

## The 2026-08-11 sweep, and what it caught

The two mechanical checklist items — *do the citations still point where they say* and *has upstream
fixed it since* — were run across all thirty-two drafts at once for the first time, with
[`tools/reports-audit/`](../../tools/reports-audit/README.md). Full account in the
[audit notes](../interop-runs/2026-08-11-reports-upstream-audit/notes.md).

**That "thirty-two" is the file count on 2026-08-11 and is not the "thirty-four" above.** There are
**thirty-nine** files in this directory now — the forty-fifth to forty-ninth filings were written on
08-12, 08-13, 08-14, 08-15 and 08-16, the thirty-eighth file is the advisory amendment of
2026-11-05, which is not a filing of a finding at all, and the fiftieth filing is
[`everest-ev15118-plaintext-iso20-offer`](everest-ev15118-plaintext-iso20-offer.md) of 2026-11-27 — of
which **three are withdrawn** and thirty-five are sendable reports. The arithmetic is written out here so
nobody has to rediscover it: 39 files − 3 withdrawn − 1 amendment = 35 sendable reports, carrying 49
issues. (On 2026-08-11 the file count and the sendable count were both thirty-two, which was
a coincidence and is no longer one.)

**The third withdrawal is a different kind from the first two, and the difference is the point.** Those
two were retired because everest-core fixed them independently — evidence that the findings were real.
This one was retired because **it was never right**: their station implements ISO 15118-2's DC state
table and our reading of Annex I did not survive being checked. Nobody moved; a checklist item that had
been sitting unticked since 2026-08-11 was worked, and it took the report with it. That is the strongest
argument these checklists have — and it is also the shape of the warning, since the item said *"this
project cannot"* about a check that turned out to be available all along.

**The citations held: 189 of 189.** Five of the six counterparties have not committed since the drafts
were written — eVDriveFlow's `main` is now **three years and four months** old — so for those, pinned
commit and HEAD are the same thing and there is nothing to re-read.

**everest-core has moved, and three findings here are fixed on its `main`:** the contactor latch (a
missing `*`), the accept-loop shutdown (the handshake now closes instead of throwing — a *better* fix
than the one drafted, covering the whole class), and the `-20` AC namespace (`[V2G20-169]`'s
capability filter, implemented, with a log line that reads like somebody working from the same clause).

**Nobody was told about any of them** — these are drafts, and none has been sent. So that is not
evidence that filing would have helped; they got there without us. It is evidence that the findings
were **real**: three written here from a source reading and a probe, and in each case the maintainers
independently reached the same conclusion and changed the code. It is the strongest external check
this directory has had on its own judgement, and it carries to the twelve still open, which were
produced the same way.

**So two of the three are simply retired**, and the third — [`everest-loop-shutdown`](everest-loop-shutdown.md)
— was re-pitched rather than dropped, and **rewritten on 2026-08-11**. Its *trigger* is fixed on `main`,
its *structure* is not: `TbdController::loop()` still ends the accept loop permanently on any throw out
of `poll()`, and reading `main` for the rewrite turned up **eight sites that still reach it** — SDP
read failures, both `accept()` paths, the handshake `default:` arm, and six in the
`TlsKeyLoggingServer` constructor, which runs inside the accept path behind a config flag.

The rewrite is the better issue, and not because it is longer. Leading with the TLS handshake would
have been answered *"fixed on main"* on day one. Leading with the loop lets the report cite **two**
fixes they made independently — the handshake, and a malformed SDP datagram — as agreement rather than
as correction, and one of those sits under their own comment, `// FIXME (aw): we should not die here
immediately`. That is this project's argument in a maintainer's words, already in the file, seventeen
lines below a call that still does the thing it warns against.

**One wrong turn, worth keeping visible.** The audit first concluded that all three should be filed
against standalone `EVerest/libiso15118`, which still shows every defect — the contactor draft's own
open item asks exactly that question, since the file was byte-identical in both trees. **That was
wrong: the standalone repository is not maintained.** everest-core's `lib/everest/iso15118/` is the
live tree; the mirror's agreement is an artefact of nobody touching it since 2025-11-25, and there is
nobody there to accept a cherry-pick. The evidence was internally consistent and pointed the wrong
way — a git remote that answers and returns the file you asked for looks exactly like a maintained
one. Only knowing the project could tell.

The divergence is also **per file**, not wholesale: [`everest-d20-rng-entropy`](everest-d20-rng-entropy.md)
makes the same byte-identical claim about `authorization_setup.cpp` and there it still holds —
`std::mt19937 generator(rd())` is unchanged in everest-core `main`, which is the tree that decides.
That one files once, against everest-core, and its *"file in the right tree, or both"* item is
answered.

Two more were caught mid-argument rather than mid-fact, and **both were rewritten on 2026-08-11**.
Neither measurement changed; both reports got *smaller*, which is the point worth noticing.

[`everest-d20-ocsp-absent`](everest-d20-ocsp-absent.md) rested on three absences and `main` has filled
two of them. The ask went from *"implement OCSP"* to three one-line changes in three files — and since
no one or two of them produce a staple, the **order** is now the report, in a table.

[`everest-d20-client-auth`](everest-d20-client-auth.md) §1 asked in its own checklist whether the
TLS 1.2 path was deliberate. It is — and the answer moved the defect rather than weakening it. The
mechanism now sits in `lib/everest/tls` behind `verify_client_on_tls13`, where it is **correct**: that
library serves `-2` and `-20` from one code path and must not demand a client certificate on a `-2`
connection. What is wrong is a `-20`-only module opting into it. So the fix is one line at the call
site instead of a change to shared TLS code, and the draft's original suggestion — change the version
test in the library — would have broken `EvseV2G`. The report says so.

That is the general lesson from this pair: *checking whether a finding is still true* and *checking
whether its argument is still the right one* are different questions, and only the first is mechanical.

The remaining twelve EVerest findings are unchanged on `main`, verbatim.

**What this is worth as a habit:** a marker broad enough to survive a refactor is worse than no check
at all, because it reports *unchanged* for code that has been rewritten around it. The AC-namespace fix
was nearly missed that way — the line the report quotes survives its own fix untouched, and only the
`if` wrapped around it is new. That is in the tool's README as the reason its markers are narrow.

## Before any of these goes out

The checklists are not decoration. The recurring items:

- **Reproduce it yourself** — every report has this ticked, and each says with what: their binder and
  their scenario, their EV and their PKI, their manifest and their config. A finding that needs our
  stack on the other end to appear is a weaker finding, and where that is the case it says so.
- **Re-read the citations before sending**, against the tree rather than against the draft. Every
  `file.cpp:line` in these reports was checked on 2026-08-07 and again on **2026-08-11**, all 189 of
  them; a line number that has drifted is the fastest way to have a real finding dismissed.
- **Check whether it is already fixed.** Filing a closed bug is the other fast way. `main` is not the
  tag you measured against, and the two libiso15118 trees are not each other.
- **File separately what will be fixed separately.** Filing two issues together invites one answer.
- **Ask before asserting** where the thing may be a decision rather than an oversight.
- **Offer patches only if they want them.** Every suggested fix here has at least two reasonable
  shapes, and which one belongs in their tree is theirs to choose.
- **Post under your own name.** These are drafts for a person to send, not messages from a test suite.
