# Citing the standard

This repository does not contain the ISO 15118 requirement text and never will — it is ISO's copyright
and licensed per copy, the same reason `**/Schemas/` holds only a placeholder README and the build
fetches the schemas under ISO's Customer Licence Agreement.

Until 2026-08-08 that meant several findings ended in *"not decidable from here"*. Some of those are now
decided, because the documents exist **locally** in `onlyLocalDoNotCommit/` — ignored by
[`.gitignore`](../.gitignore), never staged, never pushed.

## The rule

**Clause identifiers and paraphrase go into `docs/`. ISO prose does not.**

A requirement ID such as `[V2G20-2545]` is an identifier — it is how the whole industry refers to these
obligations, and it carries no text. A one-line statement of what a requirement *obliges* is a fact about
the standard, and stating it is what every conformance document does. Copying the sentence is
redistribution. The line is not subtle; stay on the near side of it.

When a finding rests on a requirement, cite the ID and say what it obliges. A reader with the document
can check you in ten seconds; a reader without one still learns which obligation is at stake.

## What is available, and how much weight each carries

| Document | Status | Weight |
|---|---|---|
| ISO/FDIS 15118-20:2022 (E DIN EN ISO 15118-20:2022-03) | **Draft.** Final draft, comment period closed 2022-04-18 | High. FDIS→IS is normally editorial and requirement IDs are stable, but it **is** a draft and the published IS is ISO 15118-20:2022 |
| ISO/DIS 15118-2:2022 | **Draft** of a *revision*, ballot closed 2023-01-02 | **Read the caveat below** |
| EN ISO 15118-8:2020 | Published | Full, for what it covers — wireless physical and data link layers only |
| *ISO 15118 Manual*, Mültin, 2019 | Not a standard | Explanatory. Never a citation for a conformance claim |
| OCPP 2.1 Edition 2, Part 2 and Part 6 (2025-12-03, the current edition), 2.1 Edition 1, Part 2 (2025-01-23), and 2.0.1 Edition 3, Part 2 (2024-05-06) | Published by the OCA, kept outside this repository | Full for what the station owes its CSMS. Says nothing about what ISO 15118 obliges; where it describes an ISO message, ISO decides. The paraphrase rule applies to it too |

### The -2 caveat, which matters more than it looks

**Our `-2` stack implements ISO 15118-2:2014.** The schemas the codec is generated from are the 2014
ones. The document available here is the **2022 DIS revision** — a different document, in ballot, whose
requirements may not have survived into anything published.

So a `[V2G2-xxx]` citation from it is evidence about *the revision*, not necessarily about the standard
our code targets. Most requirement IDs are carried over unchanged from 2014 and the risk is low, but it
is not zero, and it must be stated whenever a `-2` finding leans on it. `-20` has no equivalent problem:
FDIS and IS are the same generation as the schemas we build against.

### And a handling note

Both ISO PDFs are **personalised**. The -20 draft carries a Beuth download watermark with the licensee's
name and customer number **on every page**; the Mültin manual carries a per-transaction line. A leaked
copy is attributable. That is the concrete reason `onlyLocalDoNotCommit/` is ignored rather than merely
untracked — and the reason extracted plain text belongs in a scratchpad outside the working tree, not
next to the sources.

## What has been decided from these documents

Each of these was an open question in [`open-work.md`](open-work.md) or a run note before 2026-08-08.

### ISO 15118-20 session resumption

- **The SECC must verify that a resume comes from the same EVCC.** `[V2G20-2545]` — a *shall*; the
  methodology is explicitly left to the CSO or SECC manufacturer. The accompanying notes state the threat
  in as many words: a second EV that reuses another's SessionID would inherit that EV's authorization,
  PnC or EIM alike.
- **8.3.4.1.4.3 is the standard's own worked example** of such a methodology, and it is exactly what
  EVerest implements: `SHA-512(SessionID ‖ SHA-512(vehicle leaf certificate))`, the certificate taken
  from the verified TLS handshake (`[V2G20-2630]`, `[V2G20-2550]`, `[V2G20-2633]`, `[V2G20-2554]`). Its
  requirements are *should*, not *shall* — the check is mandatory, this particular way of doing it is not.
  Note that both cross-references to this section (in `[V2G20-2545]` NOTE 6 and `[V2G20-2539]` NOTE 8)
  point at "8.3.4.1.1", which does not exist. A numbering slip in the draft; worth knowing before you go
  looking for it.
- **On a failed check the SECC starts a new session** with a fresh SessionID and
  `OK_NewSessionEstablished` (`[V2G20-2626]`, `[V2G20-2627]`). EVerest's silent fall-through to a new
  session is conformant, not sloppiness.
- **The EVCC has the mirror-image obligation** — verify it is still talking to the same SECC
  (`[V2G20-2539]`, a *shall*, methodology left to the OEM), and on failure **purge everything** associated
  with the paused session and terminate it (`[V2G20-2613]`, `[V2G20-2614]`). Likewise if the answer comes
  back `OK_NewSessionEstablished`: purge all data *including authorizations* and start over
  (`[V2G20-2615]`–`[V2G20-2617]`).
- **A resumed session opens at ChargeParameterDiscovery.** `[V2G20-1032]` names it as the allowed next
  request after the `SessionSetupRes`; `[V2G20-1843]` binds the EVCC to the sequence in `[V2G20-2097]`
  (AC), `[V2G20-2098]` (DC) and `[V2G20-5046]` (WPT), each of which requires the matching
  `*_ChargeParameterDiscoveryReq`. Authorization is not repeated because the previous session's
  authorization stays valid for the whole *service* session (`[V2G20-1844]`, `[V2G20-1847]`).
  Service discovery, detail and selection are not repeated either — `[V2G20-1032]` allows one next
  message, and it is not `ServiceDiscoveryReq`.

  A wart, since it will confuse the next reader: `[V2G20-2097]`/`[V2G20-2098]`/`[V2G20-5046]` are each
  worded as applying after a `SessionSetupRes` with ResponseCode `OK`, then qualified with "in case the
  EVCC resumes a previously paused session" — where the resume code is `OK_OldSessionJoined`. The
  qualifier and `[V2G20-1032]` leave no real ambiguity about which case is meant.

### ISO 15118-2 session resumption — deliberately different

Worth stating explicitly, because assuming otherwise is how our `-20` implementation went wrong.

- **No identity check.** `[V2G2-753]`/`[V2G2-754]` have the SECC compare the received SessionID against
  the stored one and nothing else. The binding obligation is **new in -20**.
- **The sequence is replayed, not skipped.** `[V2G2-740]` requires the EVCC to supply the same parameter
  values again in the resumed session, and `[V2G2-741]` requires the SECC to offer the previously selected
  payment option, the same `ChargeService`, and the previously selected `SAScheduleTuple` again — with its
  validity period reduced by the elapsed time. This is the opposite of `-20`'s jump to
  ChargeParameterDiscovery. Our station does so since 2026-12-29 (`Iso2ResumeTerms`).
- **Two values must be adjusted on resume:** `DepartureTime` reduced by the elapsed time (`[V2G2-742]`)
  and `EAmount` reduced by the energy already delivered (`[V2G2-743]`).

### What a `FAILED_*` response does to the session — the two differ

Looked up on 2026-08-09 to settle whether our two stations should be made to behave alike. They should
not: each already follows its own document, and the asymmetry that looked accidental is the standards'.

- **`-20`: fatal, both sides terminate.** §8.6 *Message sequencing and error handling* states it in the
  ResponseCode description — a `FAILED`/`FAILED_*` value is a fatal error, and SECC and EVCC terminate
  the communication session after sending or receiving it. Worth noting for anyone going to check:
  **that sentence carries no requirement ID of its own**; the neighbouring `[V2G20-734]`/`[V2G20-735]`
  follow it and say something else. It is plain normative text in the type description.
- **`-2`: nothing of the kind.** §8.8.2 *Basic Definitions for Error Handling* has the parallel
  description **without** the fatal/terminate sentence, and its requirements stop well short of it:
  `[V2G2-734]` on OK the EVCC processes the other parameters, `[V2G2-735]` on `FAILED` the EVCC ignores
  them, `[V2G2-736]` the SECC fills the mandatory fields with schema-conformant values regardless.
  `[V2G2-457]`–`[V2G2-465]` say *when* each code is sent, not what happens to the session afterwards.
  Nothing obliges either side to end it.

So `Secc20Base` ending the session on any failure is conformant, and `Secc2` keeping the phase — so a car
that corrects its tuple choice still charges — is permitted. Unifying them would make one side worse: the
`-20` direction contradicts §8.6 outright, and the `-2` direction removes a permitted behaviour for no
requirement. Recorded in both state machines rather than tidied.

Carries the **`-2` caveat** above: the text to hand is the 2022 DIS revision and our `-2` stack targets
ISO 15118-2:2014. The risk here is lower than usual — this is basic error-handling wording rather than a
changed obligation — but an argument from *absence* in a revision is weaker than one from presence, and
this is an argument from absence.

### The ISO 15118-20 TLS profile

Our profile (`libs/EVSimulatorApp/docs/pki-model.md`: TLS 1.3, pinned suites, secp521r1) had never met a
counterparty that generates secp521r1 material, which left an open worry that we were simply stricter
than the field. The standard settles which side is deviating:

- **Cipher suites**, Table 6: `TLS_AES_256_GCM_SHA384` and `TLS_CHACHA20_POLY1305_SHA256` — both *shall*
  be supported by SECC (`[V2G20-2458]`) and EVCC (`[V2G20-2459]`), offered in table order
  (`[V2G20-1856]`, `[V2G20-1858]`). **`TLS_AES_128_GCM_SHA256` is absent** — TLS 1.3's own
  mandatory-to-implement suite is not in the -20 profile.
- **Named groups**, Table 7: `secp521r1` and `x448`, both *shall* (`[V2G20-1634]`, `[V2G20-1637]`).
  Neither `x25519` nor `secp256r1` appears.
- **Signature algorithms**, Table 8: `ecdsa_secp521r1_sha512` and `ed448`.
- **Certificate keys**: secp521r1 with ECDSA (`[V2G20-2674]`), and Ed448/EdDSA additionally
  (`[V2G20-2319]`), with a configurable mechanism to switch between them (`[V2G20-2320]`).

So the profile is the standard's, not ours. A counterparty whose `iso-20` certificate script emits
secp256r1 material is the one outside the profile — which reframes an open worry as a finding about
somebody else's test PKI. **Filed 2026-08-08:**
[`reports/josev-iso20-pki-curve.md`](reports/josev-iso20-pki-curve.md), and it is the clearest case this
section has produced of why the documents were worth having. The finding is not "we read Table 7
differently from you": their generator's `-20` branch carries its own
`# TODO Check correct version for ISO 15118-20` beside `EC_CURVE=prime256v1`, so the citation is not
what decides the point — it is what let the report say which value belongs there instead.

### Which TLS version may carry ISO 15118-20 — and which may not

Looked up on 2026-08-09 to settle a run from 2026-08-06 that the notes had closed as *"a layering
question"*: EVerest's `IsoMux` serves TLS 1.2 only and then routes on the `SupportedAppProtocolReq`, so
a dual-stack EV completed a whole `-20` session on TLS 1.2. It is decided, and the standard says it
three times.

- **The SECC must not select it.** `[V2G20-2356]` — a *shall not*: the station may not choose `-20` out
  of the `SupportedAppProtocolReq` when the connection carrying it is plain TCP, or TLS at 1.2 or below.
- **The EVCC must not offer it.** `[V2G20-1237]`, the mirror: over the same set of connections the car
  may not put `-20` into the offer at all.
- **And both at once, from the SDP direction.** `[V2G20-1805]`: where the TLS connection `7.7.3` calls
  for was not established, `-20` is neither offered by the EVCC nor chosen by the SECC.
- **Table 5** is what all three point at. It pairs TLS versions with the protocols they may carry, and
  `-20` appears in the 1.3 row only.
- **Serving TLS 1.2 is not itself a defect.** `[V2G20-2359]` permits it explicitly for backwards
  compatibility, and `[V2G20-2062]`–`[V2G20-2066]` describe the dual-version ClientHello a
  backward-compatible EVCC sends and how the SECC settles the version. What is forbidden is carrying
  `-20` on the result.
- **A conformant `-20` EVCC always offers 1.3.** `[V2G20-2365]` — include `0x0304` in
  `supported_versions` — with `[V2G20-1264]` requiring mutual TLS 1.3 of every `-20` entity.

**Filed 2026-08-09:**
[`reports/everest-isomux.md`](reports/everest-isomux.md) — and the
same lookup produced an item of **ours**, because the offer that reached their mux was our EVCC's and
`[V2G20-1237]` is the half addressed to us ([`open-work.md`](open-work.md)). Worth recording as a
pattern this section keeps producing: reading the requirement to decide whether a counterparty is wrong
is also the cheapest way to find out that we are.

### The SECC follows the EV's protocol ranking

A *shall*, and **both documents carry it under the same number in their own series**:

- **`[V2G2-169]`** and **`[V2G20-169]`** — from its own list of supported protocols, the SECC selects
  the one the EVCC ranked highest, and the response names that entry's SchemaID.
- **`[V2G2-167]`** and **`[V2G20-167]`** define the field: `1` highest, `20` lowest, at most 20 entries.

So the station's own capability is a filter and the EV's `Priority` is the ranking applied inside it.
A station that routes on *"does this EV mention `-20` at all"* and never reads `Priority` — which
EVerest's `IsoMux` does, confirmed on the wire three times across two releases — is not merely
surprising, it is on the wrong side of a requirement. The run notes had said *"whether that is a defect
depends on a requirement we have not checked"* since 2026-08-03; this is the check. **Filed 2026-08-09:**
[`reports/everest-isomux.md`](reports/everest-isomux.md).

Worth keeping for the method rather than the result. The `-2` half carries the **`-2` caveat** above,
and here it was worth doing something about rather than only declaring — three things, each
independent:

1. `[V2G20-169]` is in the `-20` FDIS, which needs no caveat and binds the same station.
2. The 2019 *ISO 15118 Manual*, written against ISO 15118-2:**2014**, describes the same rule in its
   walk-through of the handshake. The manual is never a citation for a conformance claim; **this** is
   what it is good for — deciding whether a requirement in the revision to hand predates it.
3. `-20`'s own worked example in `8.2.4` shows the SECC answering the SchemaID of the priority-1 entry
   where array order and priority order deliberately differ.

An argument that would have rested on one draft revision rests on three places instead, one of them
contemporaneous with the edition actually being implemented.

### OCSP stapling in the TLS handshake — required by both protocols

Chased on 2026-08-10, when a warning in EVerest's own boot log turned out to mean that no EVerest
station staples an OCSP response at all
([`2026-08-10-everest-ocsp-stapling`](interop-runs/2026-08-10-everest-ocsp-stapling/notes.md)).
The question the run had to settle was whether stapling is *required* or merely available. It is
required, in both protocols, and one of them makes the request mandatory too.

**ISO 15118-2**, with the `-2` caveat above — these identifiers are read from the 2022 DIS revision:

- **`[V2G2-871]`** — a SECC outside a private environment owes the EV its certificate and a chain up to
  a root, and — once the EV has asked for OCSP data — **one OCSP response per certificate it puts into
  the handshake**, in the IETF RFC 6961 form, i.e. the `status_request_v2` extension.
- **`[V2G2-872]`** — the carve-out: a SECC in a *private* environment shall not send one, and sends its
  private root instead.
- **`[V2G2-873]`** — what a conformant EVCC does when it asked and received none: for a chain linked to
  a **V2G root** it shall **close the connection**; for a single self-signed leaf that is already one
  of its own roots it ignores the omission.
- **`[V2G2-875]`** — the EVCC shall verify the chain *and the OCSP responses*, and abort the TLS setup
  if any of that verification fails.
- **`[V2G2-649]`**, **`[V2G2-876]`** — the SECC should refresh the cached response at least weekly, and
  a Sub-CA response's validity is bounded.

**ISO 15118-20**, which needs no caveat:

- **`[V2G20-2372]`** — the EVCC **shall** include the `status_request` extension in its `ClientHello`,
  with **`[V2G20-2373]`** a zero-length `responder_id_list`. So under `-20` the question is always
  asked; there is no configuration in which it is not.
- **`[V2G20-2388]`** — because the EV asked, a *public* SECC owes **one OCSP response per certificate**
  of the chain it presents in the `ServerHello`; **`[V2G20-2391]`** places the same duty on a *private*
  SECC that supports PnC.
- **`[V2G20-2389]`/`[V2G20-2390]`** and **`[V2G20-2392]`/`[V2G20-2393]`** — the OCSP signer chains
  follow the certificate profiles matching whichever curve set was negotiated.
- **`[V2G20-1021]`** — the validity of the response the SECC provides is limited to one week.
- **`[V2G20-2327]`**, **`[V2G20-2330]`**, **`[V2G20-2332]`**, **`[V2G20-2334]`** — the OCSP signer
  certificate profiles, per credential family.

The pair worth carrying away is `[V2G20-2372]` with `[V2G2-873]`: one makes the request unconditional,
the other makes silence a reason to hang up. A station that never staples is therefore not merely
missing an optional hardening step.

**Read further on 2026-08-10, and it cost part of that claim.** The sentence above used to end *"it is
unreachable over TLS for an EV that enforces either"*, and the `-20` half of that is wrong:

- **`[V2G20-2411]`** — where the public SECC did not staple, the EVCC **may** contact the OCSP responder
  listed in the certificate itself. A `may`, so a `-20` EV is *not* obliged to abandon the session the
  way `[V2G2-873]` obliges a `-2` EV to.
- **`[V2G20-1240]`** keeps the check itself mandatory — the EVCC **shall** verify revocation status via
  an OCSP response — and **`[V2G20-2409]`**, **`[V2G20-2413]`**–**`[V2G20-2415]`** say what a failed
  verification costs: the whole chain is treated as having failed validation.
- **`[V2G20-2398]`** is the exemption on the station side: a **private** SECC **not supporting PnC** may
  ignore `status_request` altogether. `[V2G20-2388]` (public) and `[V2G20-2391]` (private with PnC) are
  where the duty actually bites, so *which kind of station this is* has to be settled before a missing
  staple is called a defect.

So the honest `-20` severity is: the mandatory revocation check is pushed onto an EV that may have no
route to a responder — which is what stapling exists to avoid — rather than a handshake that fails.
`-2` keeps the stronger form. **Filed 2026-08-10:**
[`reports/everest-d20-ocsp-absent.md`](reports/everest-d20-ocsp-absent.md), for the `-20` module that
has no OCSP code at all, separately from
[`reports/everest-evse-security-ocsp-dropped.md`](reports/everest-evse-security-ocsp-dropped.md), whose
`-2` consequence is the hard one.

Worth keeping as method, and it is the second time this file has done it: reading one clause further
than the finding needed turned a confident sentence into a qualified one. The finding survived; the
claim about what it costs did not.

### The DC charge-loop limits — and who has to respect them

Chased on 2026-08-10 to settle a debt this file was carrying: an EVerest station lowered its stated
current limit from 200 A to 55.2 A mid-session while our `-2` EVCC went on asking for 120 A, and the
entry in [`open-work.md`](open-work.md) recorded the requirement side as *not cited yet*. It is cited
now, and it **changes the verdict** rather than confirming it.

**No requirement in either document obliges the EV to hold its target inside the station's stated
maximum.** The `-20` text says the opposite, in as many words as a standard uses:

- **`[V2G20-2188]`** — while trying to reach an `EVTargetVoltage` or `EVTargetCurrent` setpoint, **the
  SECC** shall not initiate any EVSE behaviour that would violate the communicated applicable limits.
  The duty is the station's.
- Its **NOTE 1** removes the remaining doubt: those two elements are to be read as *targets* and not as
  a replacement for upper limitation, and the limits live in other elements. A setpoint above the
  ceiling is a setpoint the station is required to serve *up to the ceiling*, not a violation by the car.
- **`[V2G20-2183]`–`[V2G20-2187]`** frame the same division: the EV names one of the two setpoints and
  keeps it logically consistent with what it reports; the SECC adjusts the output towards it as rapidly
  as it can.
- **`[V2G20-2654]`** — a station's DC loop limits shall be **less than or equal to** what it stated in
  the `DC_ChargeParameterDiscovery` pair (`[V2G20-2655]` is the minimum-value mirror). So an EVSE that
  drops from 200 A to 55.2 A mid-session is doing exactly what the standard provides for.

**ISO 15118-2 has no EV-side obligation either, and no `[V2G20-2188]` equivalent.** What it has is the
element semantics — `[V2G2-258]` and `[V2G2-260]` bind Tables 55 and 56 for `CurrentDemandReq`/`Res`,
`[V2G2-373]` binds Table 101 for `DC_EVSEChargeParameter` — where `EVTargetCurrent` is *the current the
EV requests* and `EVSEMaximumCurrentLimit` is *what the EVSE can deliver*. The physical side is
delegated to IEC 61851-23, which `-2` references for the EVSE's output and, in `[V2G2-644]`, for
overcurrent protection. The `-2` DC-specific requirements at 8.7.4.4 are about CP states and nothing
else. Carries the `-2` document caveat above.

**What this leaves standing, and what it retires.** It retires the description of our own EVCC as
having violated something: it had not. What stands is that our car ignored information a real one uses
— EVerest's `EvseManager` clamps such a request under a comment naming it a *broken EV implementation*
— and that the fix's **station** half is the one with a requirement behind it: a station that states a
ceiling and then serves past it is the case `[V2G20-2188]` forbids, and ours now clamps to what it
announces.

Worth keeping for the method. The citation was owed for one afternoon and paid the same day, and
paying it cost a claim rather than confirming one. That is the second time in three days that reading
the requirement text moved a finding — the other was `[V2G20-1618]`, withdrawn as unimplementable —
and both times the direction was *away* from a defect we had asserted.

### `trusted_ca_keys`, and the selection duty it carries

Read on 2026-08-10 to decide whether `IsoMux` booting with *"trusted_ca_keys support disabled"* is a
defect or a shrug. It is a defect, and the chain of `-2` requirements is short and unambiguous. Carries
the `-2` document caveat above.

- **`[V2G2-651]`** — the EVCC **shall** put a `trusted_ca_keys` extension (IETF RFC 6066) in its client
  hello, listing the V2G root certificates it holds. Unconditional: every conformant EV asks.
- **`[V2G2-871]`** — a station outside a private environment owes the EV a chain up to a root, and that
  root **shall be one the EV named**. This is the duty the extension exists to discharge.
- **`[V2G2-923]`** — the escape hatch, and it is narrow: only where the station *cannot* match may it
  present a chain to some other root.
- **`[V2G2-924]`** with **`[V2G2-875]`** — an EV handed a chain that does not trace to a root it trusts
  shall treat it as unvalidated unless it validates out of band, and abandon the TLS setup. So the
  station's failure to select is the EV's reason to leave.
- **`[V2G2-878]`** — up to ten concurrently valid V2G root certificates per root CA. The multi-root
  case the extension addresses is expressly provided for, not exotic.

The practical reading, which is what made the finding filable: with a single root a station that
ignores the extension is indistinguishable from one that honours it, because there is nothing to
choose. The requirement bites exactly where an operator holds two — mid-rotation, or serving two roots
— and that is the configuration nobody tests.

**Measured on 2026-08-16**, which is why that paragraph is no longer only a reading: with two roots
installed on EVerest's `IsoMux` and a valid SECC chain under each, a car naming root B in
`trusted_ca_keys` was served the chain under root **A** — the ClientHello and the served certificates
both off the wire ([run](interop-runs/2026-08-16-everest-isomux-section4/notes.md)). The discriminator
is the pair *names B / trusts B* → refused against *names B / trusts A* → complete session, and it needs
the two-root configuration to exist at all.

**Implemented on our side 2026-08-16**, after fifteen months in which this section described a duty our
own car did not discharge. What the requirement leaves open, and how it was closed:

- **Identifier type.** `[V2G2-651]` names RFC 6066 and stops there; RFC 6066 offers four
  (`pre_agreed`, `key_sha1_hash`, `x509_name`, `cert_sha1_hash`). Our EV sends **`cert_sha1_hash`**, one
  per root — the type that names a *certificate*, which is what the requirement's own words ask for,
  and the form EVerest's server-side parser documents in its worked example. Their parser accepts all
  four, so nothing rides on it; it is recorded because the next disagreement about this will be about
  that choice.
- **Which TLS stack can carry it.** Not `SslStream`, on any platform — it exposes no way to add a
  ClientHello extension. So this is the second requirement (after the `-20` P-521/Ed448 profile) that
  forces the managed BouncyCastle backend, and the first that forces it for `-2`.
- **What our *station* does with one.** Records it, and serves the chain it was configured with.
  `[V2G2-871]`'s selection duty is not implemented here and this file should not be read as claiming
  otherwise.

### `-20` does **not** use `trusted_ca_keys` — it uses `certificate_authorities`, in both directions

Read on 2026-08-12 to settle a question left open by the
[`main`-station OCSP run](interop-runs/2026-08-12-everest-main-ocsp-warning/notes.md), where
`Evse15118D20` was observed logging *"trusted_ca_keys support disabled"* once per TLS session. **Is a
`-20` SECC obliged to support it?**

**No.** `trusted_ca_keys` does not appear anywhere in ISO 15118-20. RFC 6066 is referenced by `-20` for
exactly two things: the OCSP `status_request` handling, and **`[V2G20-2446]`**, maximum fragment length
negotiation. The chain-selection duty that `[V2G2-651]` discharges through `trusted_ca_keys` in `-2` is
discharged in `-20` through RFC 8446's `certificate_authorities` — TLS 1.3's own mechanism, which is
why the older one is not needed.

So the observation is **not applicable** as a `-20` conformance finding, and the note on it in
[`everest-isomux.md`](reports/everest-isomux.md) §4 is right to have left it open rather than filed.

**But the duty itself is not gone — it changed extension**, and `-20` states it symmetrically:

*EV → SECC, so the station knows what the EV can verify:*

- **`[V2G20-1006]`** — an EVCC not in CPM4PE **shall** send every V2G root and PE private root it holds
  via a `certificate_authorities` extension in the `ClientHello`. Unconditional, like `[V2G2-651]`.
- **`[V2G20-2368]`** — the DistinguishedName composition for that list.

*SECC → EV, the selection duty:*

- **`[V2G20-1007]`** — a public SECC **shall** send a chain up to a root **the EVCC indicated**.
- **`[V2G20-2379]`** — when the EV's list is non-empty, the public SECC **shall** use the received
  DistinguishedNames to choose a chain originating from one of them.
- **`[V2G20-2378]`** — only when the EV's list is **empty** may it choose freely.
- **`[V2G20-2382]`**, **`[V2G20-2383]`**, **`[V2G20-2384]`** — the same three for a private SECC not in
  CPM4PE; **`[V2G20-2385]`** is the CPM4PE exception.

*SECC → EV, the other direction, which is a different duty:*

- **`[V2G20-2401]`**/**`[V2G20-2402]`** — the SECC **shall** send its own V2G and/or OEM roots in the
  `certificate_authorities` extension of its `CertificateRequest`, with **`[V2G20-2403]`** fixing the
  RDN fields and their order and **`[V2G20-2404]`** permitting an empty list only when it holds none.
  That is [`everest-d20-client-auth.md`](reports/everest-d20-client-auth.md) §2's first item.

**The practical reading is the same as for `-2` and worth repeating**: with a single root, a station
that never reads the extension is indistinguishable from one that honours it, because there is nothing
to choose. `[V2G20-2379]` bites where an operator holds two — mid-rotation, or serving two roots — and
that is the configuration nobody tests. What is different from `-2` is that the requirement is *split
across two extensions in two directions*, so a stack can implement the half it happens to have
inherited and look compliant from either end alone.

### `[V2G20-169]` has two halves, and they are usually implemented one at a time

Already cited on 2026-08-09 for the `IsoMux` routing finding; re-read on 2026-08-10 because a second
EVerest module failed the *other* half of it, and the pair is worth stating once.

- **`[V2G20-169]`** (and its `-2` twin `[V2G2-169]`) — the SECC selects, **from the protocols it
  supports itself**, the one the EVCC ranked highest, and names that entry's SchemaID.
  - **The filter**: *from the protocols it supports itself.* A station may not answer with a protocol
    it cannot serve.
  - **The ranking**: *the one the EVCC ranked highest.* Among what survives the filter, `Priority`
    decides.
- **`[V2G20-167]`** / **`[V2G2-167]`** — define the field: `1` highest, `20` lowest, at most 20 entries.

Two EVerest modules, each implementing exactly one half, found a day apart:

| Module | Filter | Ranking |
|---|---|---|
| `IsoMux` | applied (it does serve both `-2` and `-20`) — but the routing reads only *"is `-20` mentioned"* | **not read** |
| `Evse15118D20` | **not applied** — `-20:AC` and `-20:DC` go into one map whatever the station serves | applied, and its comment cites `[V2G20-167]` |

Worth keeping because of what it says about reading a requirement: *"select the highest-ranked one you
support"* is one sentence and two obligations, and an implementation can satisfy the half it noticed
while failing the half it did not. Both halves have to be checked separately, and in this case each was
found by a different kind of evidence — the ranking one by a byte-identical response across three runs,
the filter one by an offer no conformant station could accept.

The `-20` AC and DC namespaces are separate `ProtocolNamespace` values because they select different
**message sets**, so the answer is a commitment to a schema rather than a preference — which is why the
filter half is not cosmetic.

### Who has to ask for the vehicle certificate, and what else the `CertificateRequest` carries

Looked up on 2026-08-10, when an EVerest `-20` station turned out to demand a client certificate from an
EV that offered TLS 1.3 and to demand nothing from an EV that offered only TLS 1.2
([`…-d20-client-auth`](interop-runs/2026-08-10-everest-d20-client-auth/notes.md)). The question to settle
was whether mutual authentication in `-20` is a property of TLS 1.3 — in which case a TLS 1.2 connection
simply is not a `-20` connection and the station is merely lax — or a duty on the SECC in its own right.
It is the latter, and it is unconditional.

- **`[V2G20-2400]`** — the SECC **shall** request the EVCC's certificate via the `CertificateRequest`
  message. No TLS-version qualifier, no public/private split, no PnC condition. NOTE 23 beside it says
  what it buys: a session in which each side verifies the other.
- **`[V2G20-1264]`** — mutual authentication with TLS 1.3 shall be supported by every V2G entity. This
  is the *support* obligation; `[V2G20-2400]` is the *behaviour* one, and only the second is violated by
  a station that quietly skips the request.
- **`[V2G20-2356]`** stays the reason the `-20` answer on such a connection is separately wrong, with
  **`[V2G20-2359]`** the reason the TLS 1.2 *listener* is not: serving 1.2 for backwards compatibility is
  explicitly permitted, carrying `-20` on the result is not.

And the request has required contents, which is the part that is easy to miss:

- **`[V2G20-2401]`** (public SECC) / **`[V2G20-2402]`** (private, not in CPM4PE) — send the V2G and/or
  OEM root CA certificates the SECC holds, in the `certificate_authorities` extension.
  **`[V2G20-2403]`** fixes which RDNs each `DistinguishedName` carries and in what order.
  **`[V2G20-2404]`** is the only exemption and it is narrow: an *empty* authorities element, when the
  SECC holds no roots at all. **`[V2G20-2405]`** is the CPM4PE case, **`[V2G20-2406]`**/**`[V2G20-2407]`**
  say what must *not* be in it (`oid_filters`, `status_request`).
- **`[V2G20-1667]`** — the SECC shall include the signature algorithms in **Table 8**'s order, and
  **`[V2G20-1668]`** makes Table 8 its preference when choosing among the EV's.
  **`[V2G20-2460]`** is the same rule for named groups against **Table 7**, and **`[V2G20-2461]`** ties
  the two together. Both sit beside **`[V2G20-2458]`**/**`[V2G20-1856]`**, the Table 6 cipher-suite pair
  already recorded above under *The ISO 15118-20 TLS profile*.

### Who asks for the meter reading, and who owes it

Looked up on 2026-08-10, when it turned out our own `-20` EVCC had hardcoded the field that asks. The
mechanism is small and the consequences are not: it is the entry point to the whole `-20` metering path.

- **`[V2G20-1081]`** — if the EVCC wants the `MeterInfo` element, it sets `MeterInfoRequested` to TRUE
  in `ChargeLoopReq`. The EV's only mechanism, in either message set.
- **`[V2G20-1082]`** — *if `[V2G20-1081]` applies*, the SECC **shall** respond with the `ChargeLoopRes`
  including `MeterInfo`. Conditional on the ask; unconditional once asked.
- **`[V2G20-1833]`** — and without any ask: an EVSE *equipped with metering technology* and supporting
  the capability shall provide initial `MeterInfo` in the **very first** charge-loop response. Note the
  two antecedents — hardware and capability — either of which a station may honestly not meet.
- **`[V2G20-902]`** — what the element means: energy charged during the current service session.
- **`[V2G20-1083]`** — the SECC's own use for it: to trigger a `MeteringConfirmationReq/Res` it must
  include `MeterInfo` and set `EVSENotification` to `MeteringConfirmation`.
- **`[V2G20-1919]`** — a receipt based on kWh measurements carries the associated `MeterInfo`.

**The chain is what matters.** No `MeterInfo` means no `MeteringConfirmation` to trigger and no receipt
to base on kWh, so a station that never sets the element has not partially implemented `-20` metering —
it has made the path unreachable. That is the difference between an omitted field and a missing
capability, and it is worth checking for whenever a response element looks merely optional.

**Filed 2026-08-10:** [`reports/everest-d20-meter-info.md`](reports/everest-d20-meter-info.md) — and it
is the clearest case yet of the pattern this file keeps producing in the other direction. Reading
`[V2G20-1081]` to judge a counterparty is what showed that **our own EVCC could not perform it**: both
`-20` charge loops passed the literal `false`, so no run of ours had ever asked anyone, and no
counterparty's `[V2G20-1082]` had ever been tested. The car half went in the same day
([`open-work.md`](open-work.md)); the station was measured with it an hour later.

### The ISO 15118-2 signed metering receipt — one `shall`, one `may`, and the difference matters

Read on 2026-08-11 to decide whether EVerest's `EvseV2G` accepting a `MeteringReceiptReq` without
looking at its signature is a defect
([`…-iso2-metering-receipt`](interop-runs/2026-08-11-everest-iso2-metering-receipt/notes.md)). **It is
not**, and the finding had to be relocated rather than dropped — which is why this entry exists.

- **`[V2G2-902]`** — **shall**. The `MeterInfo` element the SECC sends in `ChargingStatusRes` shall
  *unconditionally* be the meter's own output and nothing else, carrying the raw reading in a form a
  machine can generally read. This is the outbound half and it is the requirement with teeth.
- **`[V2G2-903]`** — **shall**, on the EVCC: sign the `MeteringReceiptReq` body with the private key
  of the contract certificate sent in `PaymentDetailsReq` this session. So every conformant PnC car
  does the work whether or not anyone reads the result.
- **`[V2G2-904]`** — **may**, on the SECC/SA: verify that signature using the contract certificate
  from `PaymentDetailsReq`; if verification fails the receipt shall be regarded as invalid. **Its
  NOTE 1 is the load-bearing part**: the SECC may submit the contract certificate together with the
  signed receipt to a *secondary actor*, so that actor can re-verify later. That is the alternative
  the `may` presupposes — the permission to skip verification exists because someone else can do it,
  not because nobody need.
- **`[V2G2-481]`** — the `FAILED_MeteringSignatureNotValid` code, for a signature the SECC cannot
  validate *or* a reading that does not match the one sent in `ChargingStatusRes` — qualified by *and
  the SECC requires that the signature is valid*, so a station that does not require it is exempt from
  this too.
- The clause's own prose bounds what the signature means: it confirms the EVCC *received* the
  `MeterInfo` record, `SessionID` and `SAScheduleTupleID`, and expressly **does not** assert that the
  energy amount is correct for billing. NOTE 2 says the EVCC may be unable to verify `SigMeterReading`
  at all. So this is an acknowledgement mechanism, not an audit one — worth knowing before overstating
  what a missing receipt costs.

**The schema, since the requirement is about which fields are present.** `MeterInfoType` is `MeterID`
(mandatory), `MeterReading`, `SigMeterReading`, `MeterStatus`, `TMeter` (all optional);
`sigMeterReadingType` is `xs:base64Binary` with `maxLength` 64. Four optional children mean a decoder
that prints what is present never says a word about what is absent — which is how a station shipping
two of five went unremarked across every recorded session in this repository until someone went
looking for the field by name.

**Method, and it is the useful part.** The first draft of that finding led with *"the station does not
verify the receipt"*, which `[V2G2-904]` permits outright; it would have been answered in one line.
Reading two clauses further found `[V2G2-902]` — a plain `shall` about the **other** direction, whose
fix is a field the handler already holds. Fourth time this month that reading one clause further
changed a claim, and the second time it **rescued** one rather than retiring it. The other two
(`[V2G20-2188]`, `[V2G20-1618]`) both cost a finding.

Carries the **`-2` document caveat** above: these identifiers are read from the 2022 DIS revision.
The risk is the usual low one — they sit in ranges that predate it — but `[V2G2-902]`'s wording is
what the filing rests on, so it is worth re-reading against a 2014 copy before the report goes out.

### What OCPP does with the receipt: it keeps it at the station

Read on 2026-11-30, to answer whether a station can hand the vehicle's `MeteringReceiptReq` to its
CSMS. The JSON schemas had already said there is no field for it. The prose was the open half, and
it turned out to be a decision, not an omission. 2.1 Edition 2, the current one, 2.1 Edition 1 and
2.0.1 Edition 3 agree on every point below. Edition 2 was read the same day and changes nothing
here. The page numbers are given for all three as Ed2 / Ed1 / 2.0.1.

- **`J03.FR.04`** (pp. 313 / 311 / 239) — **SHOULD NOT**. The station should not pass the
  reading from the vehicle's `MeteringReceiptReq` to the CSMS in a `TransactionEventRequest`
  (`Updated`). It should send its transaction meter values by use case `J02` instead. The note
  beside it keeps the receipt useful as a gate: a station may make every fiscal meter value it sends
  to the CSMS wait for the vehicle's acknowledgement. `J03` itself (Ed1 p. 310) draws the sequence
  as receipt in, plain `TransactionEventRequest` out, and points to ISO 15118-1 use case F1 for the
  rest.
- **`ISO15118Ctrlr.RequestMeteringReceipt`** (pp. 780 / 766–767 / 481) — an optional, writable
  boolean that turns the gate on: the station requests a receipt before it sends a fiscal meter value.
- **Chapter M, introduction** (pp. 433 / 426–427 / 311) — informative prose, no requirement ID.
  The station verifies the receipt's signature itself, offline, with the contract chain from
  `PaymentDetailsReq` and an MO root the CSO installed. It keeps that chain only while the
  transaction is active, and deletes it afterwards.
- **`-20` is absent, in both 2.1 editions.** `MeteringConfirmationReq`, `SignedMeteringData` and
  `MeterSignature` do not appear in Part 2. `J03` uses `-2` messages only. The guidance in Chapter M
  is built on the `-2` signature table and takes the chain from `PaymentDetailsReq`. `-20` has no such
  message, because its contract certificate comes with `AuthorizationReq`. So the guidance does not
  even fit `-20`.
- **No test case.** Part 6 of Edition 2 covers no metering receipt, for either part.

**What this decides.** The secondary actor of `[V2G2-904]` NOTE 1 has no path in OCPP. ISO lets the
station skip verification because someone else can re-verify later. OCPP does not take the receipt
there, and once the chain is deleted the station cannot re-verify it either. So the vehicle's
signature ends at the station, by design. A station that does not forward it is conformant, and no
report of ours may count that against it. `J03.FR.04` is about the *reading* in the receipt (do not
bill the echoed value). It does not forbid carrying the receipt in `customData`, so a proprietary
carrier is no violation. Nothing standard reads it, though. Recorded as structural in
[`open-work.md`](open-work.md).

**For `-20` it decides nothing, and that is the sharper gap.** `-20` expects the confirmation to
travel further than `-2` did. NOTE 1 to `[V2G20-1808]` says any eMSP might use `SignedMeteringData`
for billing. NOTE 3 to `[V2G20-904]` has the station pass it on, with the contract certificate (or
its ID and issuing CA), to a secondary actor. OCPP neither forbids nor allows that for `-20`. It does
not mention the confirmation, so there is no path, no gate and no verification guidance. Whether
`RequestMeteringReceipt` covers the `-20` confirmation is not said either. Its wording is generic,
but every passage around it is `-2`.

**And what it settles for a bare receipt request.** With `RequestMeteringReceipt` on, the shape
recorded as `iso2-ac-pnc-meter-norecord` cannot happen at the OCPP side. There the station asks for a
receipt without a new `MeterInfo`, and the vehicle signs the previous reading. The withheld reading
is never acknowledged, so the gate holds it back from the CSMS. Today the station books it anyway.
This is a station setting, not an ISO duty, so it leaves `[V2G2-790]` and `[V2G2-408]` as they were.

### Which credential the EV puts in the TLS handshake, and which root certifies it

Looked up on 2026-08-10, when an EVerest `-20` station refused a **vehicle** certificate from its own
test PKI and accepted a **contract** certificate from the same tree, logging the second as
*"Vehicle Cert is available"*
([`…-d20-trust-anchor`](interop-runs/2026-08-10-everest-d20-trust-anchor/notes.md)). The question was
whether the two are interchangeable at the TLS layer. They are not, and the document separates them in
its own overview before any requirement does.

- **`[V2G20-2339]`** — the EVCC shall hold a **vehicle certificate**, and it is what establishes the TLS
  session. **`[V2G20-2260]`** says the same thing for the 802.1X/RADIUS path.
- **`[V2G20-2331]`** — a vehicle certificate's chain is anchored at an **OEM root CA**, with a **V2G
  root CA** as the permitted alternative. Those two, and no others.
- **`[V2G20-2401]`/`[V2G20-2402]`** — accordingly, the anchors an SECC advertises in
  `certificate_authorities` are its **V2G root and/or OEM root** certificates. **MO appears in
  neither.**
- **Clause 7.3.1** draws the whole map in one paragraph: SECC certificates authenticate the *station* at
  the TLS layer; **contract** certificates authenticate at the **application** layer; V2G roots certify
  SECC and contract certificates; and **OEM roots with vehicle certificates are the pair the SECC uses
  at the TLS layer to authenticate the EVCC**. OEM *provisioning* certificates are named separately
  again, for installing and updating contract certificates.
- **`[V2G20-2677]`** is why a wrong anchor propagates: the pause/resume binding is computed over the
  **vehicle** certificate from the handshake, so whatever the station accepted there becomes the
  identity a resumed session is bound to.

The distinction to carry away: **a contract certificate says *who pays*, a vehicle certificate says
*which car*.** A station that accepts the first where the second belongs is not merely permissive — it
is answering a different question from the one the handshake asks. **Filed 2026-08-10:**
[`reports/everest-d20-trust-anchor.md`](reports/everest-d20-trust-anchor.md) — **and corrected on
2026-08-15**, see below.

### The third credential in that family, read on 2026-08-15

The section above separates *contract* from *vehicle*. It stopped one credential short, and a Josev
audit needed the missing one: the **OEM provisioning certificate** is neither.

- **`[V2G20-2342]`** — the EVCC **shall** contain one OEM provisioning certificate, whose stated purpose
  is contract certificate installation via the EVSE. That is a different obligation from
  **`[V2G20-2339]`**'s vehicle certificate, which is what establishes the TLS session.
- **Clause 7.3.1** names them in that order and for those two purposes, one sentence apart.
- **`[V2G20-2331]`** and **`[V2G20-2333]`** give both classes the *same* two permitted anchors, OEM root
  or V2G root. **So the anchor cannot distinguish them** — which is why a run that prints only *"chain
  valid, anchored at `CN=OEMRootCA`"* has not yet established which credential it received.
- **`[V2G20-2598]`** is what does distinguish them: a vehicle certificate's subject carries the
  **EVCCID** as Common Name and the OEM as Organization, and no further RDNs. A leaf whose CN names a
  role rather than a vehicle is not one.
- **Annex B.7 vs B.8** are separate profiles, and B.8 is the one carrying `ExtendedKeyUsage` with
  `id-kp-clientAuth`.

Two things followed from reading this properly. Josev presents the provisioning certificate as its TLS
client credential and has no vehicle certificate in code or PKI — filed,
[`reports/josev-iso20-vehicle-certificate.md`](reports/josev-iso20-vehicle-certificate.md). And the
EVerest filing above had made the same conflation in its own test setup, calling an OEM provisioning
leaf *"the vehicle credential"* and generalising from it; the correction is in that report's own header
and the audit is [`…-josev-tls-vehicle-cert-audit`](interop-runs/2026-08-15-josev-tls-vehicle-cert-audit/notes.md).
**A distinction is only as sharp as the third case you test it on.**

And a note on where such a defect can live: this one is not fixable in the `-20` stack alone.
everest-core's `CaCertificateType` has `V2G`, `MO`, `CSMS`, `MF` and no `OEM`, so the correct anchor
cannot be *requested*. When a requirement names a credential class an implementation's type system does
not have, the nearest available value is what gets used — and it will look deliberate in the code.

### Random numbers: one *shall* about the generator, and two numbers about the values

Read on 2026-08-11, when EVerest's `-20` library turned out to draw both its SessionID and its Plug
& Charge challenge from a Mersenne Twister seeded with 32 bits
([`…-d20-rng-entropy`](interop-runs/2026-08-11-everest-d20-rng-entropy/notes.md)). The question to
settle was whether `-20` says anything about *how* a random value is produced, or only about how wide
the field is. It says a great deal, in a *Random number generation* subclause of its own under §7.3,
and it is the most quantitative requirement text this file has had to record.

- **`[V2G20-835]`** — a *shall*, and unconditional: wherever this document requires a random number, a
  **state-of-the-art cryptographically secure** RNG is to be used. Its NOTE declines to prescribe one
  (the choice does not affect interoperability) and names NIST SP 800-90 A and BSI AIS 20/31 as
  examples of established standards.
- **`[V2G20-2607]`** — the value used to re-seed or initialise a DRBG shall itself carry the minimum
  entropy the particular function requires, and both the entropy input and the seed shall be kept
  secret.
- **`[V2G20-2608]`** — a value generated under `[V2G20-835]` shall be kept secret and used **only
  once**. This is the clause a birthday collision violates, and it is what makes "how many values can
  this generator produce" a conformance question rather than a hygiene one.
- The surrounding non-normative text spells out the failure mode explicitly: a DRBG's output is only
  as good as its seed, not every DRBG is cryptographically secure, and where a function states no
  minimum entropy of its own, **116 bits** should be assumed for any random number it uses.

And the two values this project has had reason to look at:

| value | width | minimum entropy | where |
|---|---|---|---|
| `SessionID` | 64 bits | **58 bits** | `[V2G20-2621]`, beside `[V2G20-2106]` (generate a new one, non-zero) |
| PnC `GenChallenge` | 128 bits — `[V2G20-697]`, `[V2G20-2110]` | **120 bits** | `[V2G20-698]`, with `[V2G20-2108]` pointing at 7.3.7 |

**Why the pair is worth carrying together.** The width is in the schema and any codec gets it right;
the entropy is in a requirement and nothing on the wire reveals it. Two of the four `-20` stacks
audited that day put the right number of bytes in the right field and far too few bits inside them —
EVerest's `-20` library at ≤ 32 bits from a non-cryptographic generator, eVDriveFlow's station at
26,6 bits from a correct one used over a 10⁸ range. **A conformance suite that only reads messages
cannot see either.** That is the general lesson: an entropy requirement is invisible to every oracle
that works from bytes, and is only reachable by reading the generator or by collecting enough values
to count collisions.

`[V2G20-2545]` — the resume binding already recorded above — is the reason a weak SessionID is not
automatically a hijack: a `-20` station that verifies the resume against the vehicle certificate does
not rely on the identifier being unguessable. It is also the reason the requirement exists, since a
station that skips that check does.

Filed 2026-08-11: [`reports/everest-d20-rng-entropy.md`](reports/everest-d20-rng-entropy.md) and
[`reports/evdriveflow-session-id-entropy.md`](reports/evdriveflow-session-id-entropy.md).

**ISO 15118-2 carries most of this already, under the same numbers** — which the first draft of this
section got wrong, and the correction is worth keeping because it changes what may be said to whom.
Checked in the 2022 DIS revision to hand, §7.9.2.4.4:

- **`[V2G2-835]`** — the *same* clause, same identifier in the `-2` series, same unconditional *shall*
  on a state-of-the-art cryptographically secure RNG, with the same NIST SP 800-90 A / BSI AIS 20/31
  NOTE. Like `[V2G2-169]`/`[V2G20-169]`, this is one rule wearing one number in two documents.
- **`[V2G2-697]`/`[V2G2-698]`** — `GenChallenge` exactly 128 bits, entropy at least 120 bits. Again
  the same identifiers as the `-20` pair, and **`[V2G2-825]`/`[V2G2-826]`** state it a second time for
  the `PaymentDetailsRes` challenge.

What `-20` **adds** is the rest of the table: `[V2G20-2621]`'s 58-bit floor for the SessionID — `-2`
has only `[V2G2-750]`, generate a new one different from zero, with no entropy requirement at all —
together with `[V2G20-2607]`, `[V2G20-2608]` and the 116-bit default for anything unspecified.

So a `-2` or DIN module **is** bound by the generator rule and by the challenge's 120 bits, and is
**not** bound by any SessionID entropy minimum. Worth having straight before pointing an entropy
finding at one. Carries the `-2` document caveat above, though the risk is low here: these
identifiers sit in the 600–800 range that predates the revision, and the `-20` document carries
`[V2G20-835]` and `[V2G20-698]` verbatim.

### The ISO 15118-20 TLS profile is four lists, not one

Suites (Table 6), named groups (Table 7), signature algorithms (Table 8), and the trust anchors named in
the `CertificateRequest` (`[V2G20-2401]`). The station measured on 2026-08-10 implements the first
exactly and leaves the other three at its TLS library's defaults — which is worth recording as a
**shape** rather than a one-off. A profile expressed as several tables in several subclauses gets
implemented at the table someone read; the tables are not adjacent in the document either. When judging
an implementation against Table 6, check for the other three before concluding the profile is applied.

All `-20` identifiers, so no document caveat. **Filed 2026-08-10:**
[`reports/everest-d20-client-auth.md`](reports/everest-d20-client-auth.md), as two issues.

### `[V2G20-2176]` — a *shall* that the field treats as withdrawn

The SECC shall provide either an `AbsolutePriceSchedule` or a `PriceLevelSchedule` as part of the
`ChargingScheduleType`. Plain, unconditional, and **EVerest deliberately does not comply** — with the
reason written at the point of non-compliance:

> `// Providing no price schedule!`
> `// NOTE: Agreement on iso15118.elaad.io: [V2G20-2176] is not required and should be ignored.`

(`lib/everest/iso15118/src/iso15118/d20/state/schedule_exchange.cpp`, 2026.02.1.)

**Recorded here as a caution rather than a finding.** This project cannot check the elaad agreement, and
it does not need to: what matters is that a requirement can be present in the published text and absent
from the interoperability consensus, and that an implementation ignoring one is not automatically
non-conformant in any sense worth reporting. Before citing `[V2G20-2176]` against anybody — or reading
another stack's silence on price schedules as a defect — this is the counter-example.

It is also the first entry in this file that runs the other way. Everything above answers *"is this
implementation wrong?"*; this one answers *"is this requirement live?"*, and the honest answer is that
the document alone does not say.
[`…-d20-price-schedule-audit`](interop-runs/2026-08-11-everest-d20-price-schedule-audit/notes.md).

### The four timing parameters of Tables 215–218, and the trap in reading them

Settled 2026-08-11, and it **withdrew an open item rather than confirming one**. Tables 216 (AC), 217
(DC) and 218 (WPT) each carry the same four parameters, and only one of them is the SECC's wait for the
next request:

| parameter | whose clock | what it bounds |
|---|---|---|
| `V2G_EVCC_Msg_Timeout(MessageType)` | EVCC | how long the **car waits for a response** |
| `V2G_SECC_Msg_Performance_Time(MessageType)` | SECC | how fast the **station must answer** |
| `V2G_EVCC_Sequence_Performance_Time` | EVCC | the car's sequence timer |
| `V2G_SECC_Sequence_Timeout` | SECC | how long the **station waits for the next request** |

`V2G_SECC_Sequence_Timeout` has **exactly one row in each of the three tables** — the charge-loop
*response*, at 0,5 s — over Table 215's `(all other messages)` baseline of 60 s. There are **no**
DC-specific sequence timeouts for CableCheck, PreCharge or WeldingDetection. Obliged by `[V2G20-1500]`
(AC), `[V2G20-1502]` (DC) and `[V2G20-5070]` (WPT); the EVCC halves are `[V2G20-1499]`, `[V2G20-1501]`
and `[V2G20-5069]`.

**The trap, and it is the second time this month.** In these tables one parameter name spans a stacked
group of message-type rows. `pdftotext -layout` flattens that into one row per line and leaves the
values trailing at the bottom of the block, which reads as though `V2G_SECC_Sequence_Timeout` had four
DC rows at 1,5 / 1,5 / 0,25 / 0,5. It does not: those numbers are
`V2G_SECC_Msg_Performance_Time`'s — CableCheck, PreCharge and WeldingDetection at 1,5 s, the charge loop
at 0,25 s. Table 108 of `-2` produced the identical illusion on 2026-08-11 and cost the same hour.
**`pdftotext -table` gets these right where `-layout` does not**, and the AC and WPT tables are the
control: they carry the same four parameters, and reading all three the same way makes the DC one
unambiguous. Extract with `-table`, and treat any table whose value count exceeds its row count as
unread.

### The EVCC is bound by those tables too — but to a *performance* criterion, not an error one

Settled 2026-08-13, because a measurement needed it: EVerest's `PyEvJosev` paces the AC charge loop at
**≈532 ms** ([`…-d20-ac-reverse`](interop-runs/2026-08-13-everest-d20-ac-reverse/notes.md)), and the
question was whether anything binds the *car* or only the station's timeout.

**Both, and the document says which is which in a figure legend.** Figure 212 draws one span between
request-response pair *n−1* and pair *n* — from `A-Data.confirmation` (the response arriving) to
`A-Data.request` (the next request going out) — and puts **two** thresholds on it, the EVCC's
`V2G_EVCC_Sequence_Performance_Time` and the SECC's `V2G_SECC_Sequence_Timeout`. Its legend sorts the
two into different kinds: one is a *performance* threshold, the other an *error* threshold, and the
figure labels which is which.

| threshold | kind, per the legend | who | AC charge loop |
|---|---|---|---|
| `V2G_EVCC_Sequence_Performance_Time` | performance criterion | EVCC | **0,25 s**, Table 216, obliged by `[V2G20-1499]` |
| `V2G_SECC_Sequence_Timeout` | error criterion | SECC | **0,5 s**, Table 216, obliged by `[V2G20-1500]` |

So the EV **is** bound: Table 216 gives `V2G_EVCC_Sequence_Performance_Time` a single row,
`AC_ChargeLoopReq` at 0,25 s, and `[V2G20-1499]` makes implementing the EVCC-specific performance times
a *shall*. Table 217's DC row is the same value for `DC_ChargeLoopReq`, and Table 218's for WPT —
three tables, one number.

**Two things follow, and keeping them apart is the whole point.**

1. **Missing the EVCC performance time is a conformance deviation, not an abort.** The document sorts it
   with the performance thresholds, and there is no clause of the `[V2G20-443]` shape — stop the session —
   pointed at the car's sequence timer. A report that says a slow EV "violates a timeout" has read the
   figure legend backwards.
2. **The consequence lands on the station, and there it *is* an error criterion.** `[V2G20-443]` has the
   SECC stop the V2G communication session when its sequence timer reaches the timeout with no request
   received. So an EV pacing above 0,5 s cannot charge on a conformant station — which needs no reading
   of the EVCC clause at all, and is the half that was already certain before this section existed.

**What the document does not give**, and it is worth recording as an absence rather than glossing it:
there is **no general clause that starts the EVCC's sequence timer**. `[V2G20-441]` does exactly that for
the SECC — reset on sending a response, monitor, abort at the timeout — and the EVCC block beside it
(`[V2G20-436]`–`[V2G20-440]`) covers only `V2G_EVCC_Msg_Timeout`, the wait for a *response*. The EVCC
sequence timer is invoked instead by individual state-machine requirements, and for the charge loop the
explicit ones are the standby transitions — `[V2G20-2113]`, `[V2G20-1391]`, `[V2G20-1393]`. Figure 212
and `[V2G20-1499]` are what carry the general case, which is enough to cite and not enough to pretend the
symmetry is written out.

Extracted with `pdftotext -table` per the trap above; Table 217 is the control, since its stacked groups
are visible there and Table 216's one-row-per-parameter shape is not an artefact of flattening.

All `-20` identifiers, so no document caveat. **Filed 2026-08-14:**
[`reports/josev-iso20-evcc-charge-loop-pacing.md`](reports/josev-iso20-evcc-charge-loop-pacing.md), which
leads with the performance/error distinction rather than defending it at the bottom — that ordering is
this section's only real consequence for how the report reads.

### A failed EIM authorization is `Finished`, not `Ongoing`

Settled 2026-08-13, against a measurement that found their station doing the other thing 602 times in a
row ([`…-d20-eim-rejection`](interop-runs/2026-08-13-everest-d20-eim-rejection/notes.md)).

- **`[V2G20-2219]`** — `AuthorizationRes` shall carry the ResponseCode
  `WARNING_EIMAuthorizationFailure` if EIM authorization fails **for any reason**, expressly including
  the customer cancelling it.
- **`[V2G20-2230]`** — after an `AuthorizationReq` with `SelectedAuthorizationService = EIM`, when
  authorization has failed for any reason, the SECC shall answer with `EVSEProcessing = Finished` and
  that ResponseCode, **within `V2G_SECC_Msg_Performance_Time`** — Table 215 gives **1,5 s** for
  `AuthorizationReq`. It then enumerates the next allowed requests, and **another `AuthorizationReq` is
  among them**.

That last clause is the whole of it, and it disposes of the obvious counter-argument. An implementation
that keeps answering `Ongoing` after a rejection is usually protecting a real case — the user may swipe
again, and a session ended on the first bad badge is a bad charger. ISO 15118-20 has already provided
for that case: report the failure as `Finished`, and let the EV ask again. **`Ongoing` after a decided
failure is not a conservative reading of `[V2G20-2230]`, it is the state the requirement excludes** —
`Ongoing` means *no answer yet*, and there is an answer.

**And `-2` asks for the opposite — checked the same day, because assuming the twin would have been
wrong.** ISO 15118-2 has no `WARNING_EIMAuthorizationFailure` at all, and:

- **`[V2G2-854]`** — EIM selected and **no positive EIM information available** → the SECC shall set
  `EVSEProcessing = Ongoing_WaitingForCustomerInteraction`. A rejected token is that case.
- **`[V2G2-856]`** — only *positive* authorization information makes it `Finished`.
- **`[V2G2-845]`** — and the EV shall **resend** `AuthorizationReq` for as long as that lasts.

So under `-2` a station that keeps answering `Ongoing` after a rejection is doing what it is told, and
nothing obliges it to report the negative result; when it gives up is its own policy. **The rule
changed between the protocols**, and that is the shape of the EVerest finding: a shared module applying
`-2`'s rule to both stacks. Anything written about one of these two clauses has to name the other, or a
fix aimed at `-20` will be applied to `-2` and break it.

### A DC renegotiation returns through CableCheck and PreCharge — and reading this withdrew a filing

Settled 2026-08-15, working the one unticked gate on
[`everest-evsev2g-renegotiation-cablecheck`](reports/everest-evsev2g-renegotiation-cablecheck.md). The
filing said their station was wrong to expect `CableCheck` after a renegotiation. **It is not**, and four
independent legs say so — the first two from the same document the report was written from:

- **The SECC state table for DC.** `Process ChargeParameterDiscoveryReq` is followed by *Wait for
  CableCheckReq*, carrying `[V2G2-565]` and `[V2G2-582]`, and the table has **no renegotiation
  exception** — the only other place a `ChargeParameterDiscoveryReq` is admitted again is after welding
  detection, which is the pause path. `EvseV2G`'s own comment at that state cites `[V2G-582]`.
- **Annex I is AC.** Both its sequence diagrams carry `ChargingStatusReq/Res` — the AC charge loop; DC's
  is `CurrentDemandReq/Res`. They show no CableCheck because AC has none to show. An informative example
  was read as a general one, and its mode was never checked.
- **`[V2G2-842]` constrains a value, not an order.** It obliges the EVCC to set `ChargeProgress = Start`
  in the *next* `PowerDeliveryReq` after a renegotiation. Messages between the renegotiation and that
  `PowerDeliveryReq` are not what it is about.
- **The contactor NOTE is somewhere else.** *"the contactor stays closed"* is NOTE 1 in the Control-Pilot
  block beside `[V2G2-847]`–`[V2G2-849]`, not at `[V2G2-680]`, whose NOTE is about an EV declining an
  SECC-initiated renegotiation.

**And the 2014 edition, which is what everybody's `-2` actually targets:** the *ISO 15118 Manual* (2019)
describes DC renegotiation as exchanging `CableCheck` and `PreCharge` between `ChargeParameterDiscovery`
and `PowerDelivery`, notes that this normally opens the contactor and interrupts the energy flow, and
names skipping them as something the **second edition** was expected to address. The manual is
explanatory and never a citation for a conformance claim — but the direction matters: it is used here to
**withdraw** a claim of ours, not to support one, and it agrees with the revision's own state table.

So the sequence is the same in both editions as far as this project can see, and the second-edition
change the manual anticipated is not in the DIS state table either.

**What it costs us.** `Evcc2` renegotiates as `PowerDelivery(Renegotiate)` → `ChargeParameterDiscovery`
→ `PowerDelivery(Start)` in **both** modes; in DC that skips two message pairs the state table requires.
Our own SECC accepts it, so the loopback agrees with itself. In *Ours to fix* in
[`open-work.md`](open-work.md).

### `SupportedServiceIDs` is the EV's option, and the filtering duty is narrower than it looks

Read on 2026-08-15, before writing the code rather than after, because the obvious assumption — *a
station that is sent a filter owes a filtered answer* — would have made a conformance item out of our
own station and was wrong.

- **`[V2G20-1248]`**, Table 38 (`ServiceDiscoveryReq`): `SupportedServiceIDs` is **optional**, described
  as a list the EV *can* use to filter what the SECC will offer, and **omitting it means the EV wants
  every service the station provides**. So both an EV that sends one and an EV that does not are within
  the requirement, and an EV that sends one is not making a demand.
- **`[V2G20-1249]`**, Table 39 (`ServiceDiscoveryRes`): the sentence about the returned list being
  filtered against `SupportedServiceIDs` sits on **`VASList`** — the value-added services — and **not**
  on `EnergyTransferServiceList`, which is described only as the services the EVSE supports.

Two consequences worth having written down. **Our station is not obliged to narrow its energy-transfer
catalogue** when a filter arrives, and it does not; it sends no `VASList` at all, so the one place the
filtering sentence lands does not arise. And **a station that dereferences the element without checking
is wrong for the ordinary case, not the exotic one** — omission is the default the table names, which is
why eVDriveFlow's unguarded read ends every session by a car that has not opted in
([`evdriveflow-service-discovery-filter`](reports/evdriveflow-service-discovery-filter.md)).

The element is reachable from here since the same day (`Evcc20Base.SupportedServiceIds`,
`V2G_INTEROP_SERVICE_IDS`), and what our station made of one is recorded rather than acted on —
`Secc20Base.SupportedServiceIdsRequestedByEv`, four tests in `Iso20ServiceFilterTests`.

### When a `-2` car may ask for a contract — only when it pays by contract

Read on 2026-12-31. The [run of 2026-08-11](interop-runs/2026-08-11-everest-iso2-cert-install/notes.md) had left it open:
EVerest's station refused our car's `CertificateInstallationReq` with `FAILED_SequenceError` after the car had selected
external payment. **They were right, and our car and our station were both wrong.**

- **`[V2G2-551]`**: what may follow `PaymentServiceSelectionRes` depends on the option. Plug and Charge:
  `PaymentDetailsReq`, `CertificateInstallationReq` or `CertificateUpdateReq`. EIM: `AuthorizationReq`, nothing else.
- **`[V2G2-500]`, `[V2G2-501]`** for the car and **`[V2G2-554]`, `[V2G2-557]`** for the station: after the installation or
  the update comes `PaymentDetailsReq`. So the new contract is presented in the same session.
- **`[V2G2-538]`, `[V2G2-539]`**: any other request is answered `FAILED_SequenceError`, and the session ends.
- **`[V2G2-891]`, `[V2G2-896]`**: a car discards an issued contract whose signature does not hold.

A car without a contract is the one that needs one, and it does not need EIM to get it. It selects Contract, installs, and
pays with what it was given. `-20` is different: there the installation comes before the choice of payment, so a car may
install and pay externally.

**Before it selects the service, the car asks what it does.**

- **`[V2G2-422]`, `[V2G2-489]`**: a car that intends to use a service of the `ServiceList` sends `ServiceDetailReq` first.
- **`[V2G2-428]`**: for the certificate service the answer names parameter set 1, installation, and 2, update.
- **`[V2G2-432]`, `[V2G2-433]`**: the car selects a pair of service and parameter set it was given before; any other the
  station refuses with `FAILED_ServiceSelectionInvalid`.
- **`[V2G2-496]`, `[V2G2-497]`**: the request follows if the answer says that this station installs, or updates.

So the set comes from the answer. Our cars took 1 and 2 for granted until 2026-12-31. If the set they need is not named,
they now leave the service alone and pay with the contract they have, or externally.

**The station does not hold the car to it.** `[V2G2-551]` lets the request follow any selection of Contract, whether the
certificate service was selected or not. EVerest's `Evse15118D20` reads it that way too, and its source names the
ISO 15118-4 test case that expects it. Our station does the same since 2026-12-31, if it issues contracts at all.
It still accepts a selection without a previous `ServiceDetailReq`, against the letter of `[V2G2-433]`. Our own cars sent
none until that day, and refusing them would gain nobody anything.

([paying by contract](interop-runs/2026-12-31-everest-2026.10.1-iso2-install-by-contract/notes.md),
[asking first](interop-runs/2026-12-31-everest-2026.10.1-iso2-service-detail/notes.md))

### A `-2` contract needs TLS — on both sides, whatever the other one does

Read on 2026-12-31, clause 7.3.4.

- **`[V2G2-632]`, `[V2G2-633]`**: without TLS the station offers external payment only, and the car accepts nothing else.
- **`[V2G2-634]`, `[V2G2-635]`**: without TLS neither side uses the Plug and Charge message sets. The certificate service
  goes with them: installation and update are only possible after the car has selected Contract
  ([above](#when-a--2-car-may-ask-for-a-contract--only-when-it-pays-by-contract)).
- **`[V2G2-636]`, `[V2G2-637]`**: value-added services likewise. Neither of our sides has any.
- **`[V2G2-639]`, `[V2G2-640]`**: without TLS the way of paying does not change, and leaving TLS ends the session.

The car's half stands by itself. A station that offers a contract over plain TCP does not make it allowed.

These IDs come from the revision, and [the caveat](#the--2-caveat-which-matters-more-than-it-looks) applies. The 2019
manual, which was written against the 2014 edition, says the same in two places: Plug and Charge needs a TLS channel, and
without one neither it nor the certificate installation works. So the rule is on by default in our stack.

**What our sides do.** They ask the stream: a socket is plain TCP, an `SslStream` is TLS. Any other stream says nothing,
and then the rule is not applied. Whoever wraps the stream, as our recorder does, states the transport. The Kotlin and
Swift cars are told by their caller.

**What is left.** `[V2G2-640]` for a session paid externally: pausing it over TLS and rejoining it over plain TCP is
possible at our station. For a contract it is not, there the station opens a new session.

([run](interop-runs/2026-12-31-everest-2026.10.1-iso2-contract-needs-tls/notes.md))

### The `-20` clock: whose time, in which unit, and who sets it

- **`[V2G20-1534]`**: the `TimeStamp` of every message header is SECC time in **microseconds**. `MeterInfo.MeterTimestamp`
  is microseconds as well, by its table. `-2` has seconds in `EVSETimeStamp` and `TMeter`, and so had we in `-20` until
  2026-12-30.
- **`[V2G20-1536]`**: the station's `SessionSetupRes` sets the reference. **`[V2G20-1535]`**: the `SessionSetupReq` before it
  carries the car's best guess, or zero if it has none.
- **`[V2G20-1537]`**: each side's stamps increase with every message. **`[V2G20-1538]`** exempts the car's first two, because
  its clock may be set back in between.
- **`[V2G20-1532]`**: SECC time need not be UTC. A station may count from its own start, so a small number is not an error
  by itself. **`[V2G20-1533]`**: SECC time never decides whether a certificate has expired.
- **`[V2G20-1529]`**: every other time and anchor is SECC time too, but each table has its own unit. `PowerSchedule` counts in
  milliseconds, the price schedules and `EVPowerProfile` in microseconds, the entries' durations in seconds.

What the field does: EVerest sends microseconds since 2026.10.0. EVerest 2026.02, Josev and eVDriveFlow send seconds.
([run](interop-runs/2026-12-30-everest-2026.10.1-iso20-microseconds/notes.md)) A station may stamp a response well before it
sends it, EVerest up to 100 ms. The car then runs behind SECC time by that much, for the whole session.
([run](interop-runs/2026-12-30-everest-2026.10.1-iso20-secc-time/notes.md))

### The sign of the `-20` discharge limits

Read on 2026-11-28 in the FDIS, because our cars and stations send `EVMaximumDischargePower` and its
siblings as positive magnitudes and the question was whether that is a convention or a defect. **It is a
defect.** The text points one way throughout, and EVerest's 2026.10.0 EV and station send these limits
negative ([run](interop-runs/2026-11-28-everest-2026.10.0-discharge-sign/notes.md)).

- **`[V2G20-1034]` / `[V2G20-1035]`**, the common rules for physical values: for W, Wh and A, positive
  means transfer from the EVSE to the EV, and negative values define transfer from the EV to the EVSE.
  These rules are stated for all applications and are not limited to measured flows.
- **`[V2G20-1213]`**, in the AC BPT clause and extended there to DC BPT (8.3.5.5.7): parameters used for
  discharging are to be set negative, parameters used for charging positive. It names parameters
  generally, not only targets or present values, so the `EV…Discharge…` and `EVSE…Discharge…` limits fall
  under it.
- **`[V2G20-1415]`** is the one stated exception: `DischargedEnergyReadingWh` is always positive. A
  register needed an explicit exemption, so the rule was meant to reach discharge values generally. No
  such exemption exists for the limits.
- **The comparisons between limits are all written on absolute values**: `[V2G20-1810]` and
  `[V2G20-1812]` (AC loop against CPD), `[V2G20-2198]`, `[V2G20-2199]`, `[V2G20-2654]` and `[V2G20-2655]`
  (DC loop against CPD, EV and EVSE), `[V2G20-1813]` (maximum above minimum), and `[V2G20-1829]` (ramp
  limitation against the maximum charge or discharge power). They would need no absolute value if the
  discharge limits were magnitudes already.
- A note to the `PowerScheduleEntryType` says, by `[V2G20-1035]`, that all power values in a
  `DischargingSchedule` are negative or zero. The same reasoning applied to schedules.

**What is not checked here**: EVerest's code cites Table 94 of **Amendment 1** as bounding every EV
discharge power and current at ≤ 0. The FDIS's Table 94 lists units only, and the amendment is not in
`onlyLocalDoNotCommit/`. If their reading is right, the amendment states outright what the FDIS implies.

**Reading incoming limits**: nothing in the text tells a receiver to reject a positive discharge limit,
and Josev and eVDriveFlow send them positive. EVerest's station reads them by magnitude. That is the
tolerant reading for ours too.
