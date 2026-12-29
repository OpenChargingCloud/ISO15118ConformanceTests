# Draft report to EVerest (`EvseV2G`) — `CertificateUpdateRes` is sent from the union slot the previous response left behind

> **`EvseV2G` only.** `Evse15118D20` relays the update to the backend. Reproduced again on `EvseV2G`
> **2026.10.1**, 2026-12-29. One observation about the successor: with no backend behind it the request is
> never answered, because the waiting state has no timeout. [run](../interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/notes.md).

> **Reproduced on the wire against the 2026.10.0 release, 2026-11-27:** `CertificateUpdateRes = OK`
> with a `DHpublickey` that is not a P-256 point, as on 2026.02.1. [Run](../interop-runs/2026-11-27-everest-2026.10.0-findings-live/notes.md).

> **Live on `main` and in the newest release — the "fix" the re-sweep found does not fix it.**
> In **2026.02.2** `handle_iso_certificate_update` is still `// TODO: implement CertificateUpdate
> handling` with a bare `return V2G_EVENT_NO_EVENT`. On **`main`** the dispatch now sets
> `CertificateUpdateRes_isUsed = 1u` and calls `init_iso2_CertificateUpdateResType` before the same
> TODO handler — which the 2026-11-04 re-sweep read as the fix. It is not one. The generated init
> function is, in full, `CertificateUpdateResType->RetryCounter_isUsed = 0u;` (cbv2g
> `iso2_msgDefDatatypes.c:376-378`): it resets one optional flag and writes neither `ResponseCode` nor
> any of the five mandatory elements, and the per-message `init_iso2_BodyType` only clears the
> `*_isUsed` flags. So on `main` the response is still the previous message's bytes in the union slot,
> with the previous `ResponseCode` — exactly what this report says, and what it anticipated in so many
> words: *"none of the three inits touches its members"*. `main` added a fourth init that does not
> either. Corrected 2026-11-05 by the [reports audit](../interop-runs/2026-11-05-reports-audit/notes.md), whose upstream checker now
> tests the handler for a `ResponseCode` write instead of testing for the TODO. See the 
> [advisory cross-check](../interop-runs/2026-11-05-everest-advisory-cross-check/notes.md) and the
> [re-sweep](../interop-runs/2026-11-04-everest-main-resweep/notes.md).

Status: **draft, not sent** — and **observed on the wire as of 2026-08-16**, both halves. Post it under
your own name; see *Before sending*.

Evidence in this repository:
[`2026-08-11-everest-iso2-cert-update-audit`](../interop-runs/2026-08-11-everest-iso2-cert-update-audit/notes.md)
(the source reading) and
[`2026-08-16-everest-iso2-cert-update-live`](../interop-runs/2026-08-16-everest-iso2-cert-update-live/notes.md)
(the session).

---

**Title:** `handle_iso_certificate_update` is an empty `// TODO` that still answers — the response body
is a union member nothing ever writes, so `ResponseCode` is the preceding message's and the five other
mandatory elements are bytes of a different type (`[V2G2-556]`, `[V2G2-558]`, `[V2G2-736]`)

**Version:** everest-core **2026.02.1** (`b61bb12b8`), `modules/EVSE/EvseV2G/`.

## The defect

The handler:

```cpp
// modules/EVSE/EvseV2G/iso_server.cpp:1817-1820
static enum v2g_event handle_iso_certificate_update(struct v2g_connection* conn) {
    // TODO: implement CertificateUpdate handling
    return V2G_EVENT_NO_EVENT;
}
```

An unimplemented handler is a fair thing to have. What makes this a defect rather than a gap is that
**the caller sends anyway**:

```cpp
// modules/EVSE/EvseV2G/iso_server.cpp:2326-2332
} else if (exi_in->V2G_Message.Body.CertificateUpdateReq_isUsed) {
    dlog(DLOG_LEVEL_TRACE, "Handling CertificateUpdateReq");
    conn->ctx->current_v2g_msg = V2G_CERTIFICATE_UPDATE_MSG;

    exi_out->V2G_Message.Body.CertificateUpdateRes_isUsed = 1u;
    init_iso2_CertificateUpdateResType(&exi_out->V2G_Message.Body.CertificateUpdateRes);
    next_v2g_event = handle_iso_certificate_update(conn);   // [V2G2-556]
}
```

`V2G_EVENT_NO_EVENT` is `0` (`v2g.hpp:79`) — the ordinary carry-on value. The one return that would
suppress the answer is `V2G_EVENT_IGNORE_MSG`, and the tail of `iso_handle_request` tests for exactly
that before stamping the SessionID into the response. So the response goes out.

### What is in it

Four small facts, each one grep:

1. **`iso2_BodyType`'s message bodies are a `union`** — `iso2_msgDefDatatypes.h:2141-2178`, all 36 of
   them sharing one storage. `CertificateUpdateRes` is at `:2151`, `PaymentServiceSelectionRes` at
   `:2163`.
2. **`init_iso2_CertificateUpdateResType` clears one bit** — `iso2_msgDefDatatypes.c:418-420`, just
   `RetryCounter_isUsed = 0u`. It does not touch `ResponseCode` or the five other members.
3. **`init_iso2_exiDocument` is `(void) exiDoc;`**, and `init_iso2_BodyType` clears only the
   `_isUsed` bitfields — which live *outside* the union.
4. **Every `*ResType` begins with `iso2_responseCodeType ResponseCode`.** So the first bytes of that
   union are the previous response's response code.

Put together: nothing writes `CertificateUpdateRes`, so it reads as whatever the last response left
in the union. In any session that got as far as `CertificateUpdateReq` the previous response is
`PaymentServiceSelectionRes` — and a session that reached this point had `OK` there.

**So the station answers a contract-renewal request with the previous message's `OK`, and five
mandatory elements — `SAProvisioningCertificateChain`, `ContractSignatureCertChain`,
`ContractSignatureEncryptedPrivateKey`, `DHpublickey`, `eMAID` — reinterpreted from a differently
typed struct.**

> **Measured 2026-08-16, and it is exactly that.** A `-2` DC session over TLS 1.2 sent
> `CertificateUpdateReq`; the response carried **`ResponseCode = OK`**, and the receiving car threw on
> the next mandatory element it touched:
>
> ```
> | 4 | CertificateUpdateReq | CertificateUpdateRes | OK |
>
> CryptographicException: DHpublickey: expected a 65-byte uncompressed P-256 point.
> ```
>
> The timing is the second half of the evidence. In the same station, the **Installation** path logs
> `CertificateInstallation-phase started` and waits **4 500 ms** for a backend before answering. The
> Update path logs **no phase at all** and answers in **~134 ms** — the signature of a handler that
> returns without doing anything.
>
> Of the two outcomes the paragraph below names, this is the **first**: the response encodes, reaches a
> car, and claims success ([run](../interop-runs/2026-08-16-everest-iso2-cert-update-live/notes.md)).

### What it is *not*

**Not a memory disclosure**, and this report should say so before someone reads it as one.
`exi_basetypes_encoder_bytes` bounds-checks the length against the field's maximum
(`exi_basetypes_encoder.c:67-72`, `bytes_len > bytes_size → EXI_ERROR__BYTE_BUFFER_TOO_SMALL`), so a
stale length that is out of range fails the encode rather than copying past the field. Which of the
two happens — a garbage-but-encodable response, or an encode failure — depends on the bytes the
previous message left. **Measured 2026-08-16: it is the first**, at least from a
`PaymentServiceSelectionRes`. Both are wrong in the same way at the requirement level; the quiet one is
the one that happens, and a car is told `OK`.

## What the standard asks

- **`[V2G2-556]`** — a *shall*: a `CertificateUpdateReq` that arrives must actually be **acted on**,
  its contents handled rather than merely acknowledged. Your dispatch cites this identifier on the
  very line that calls the stub.
- **`[V2G2-557]`** — answer `ResponseCode = OK` **only where that handling succeeded**.
- **`[V2G2-558]`** — answer `ResponseCode = FAILED` **where it did not**. Between them the standard
  leaves exactly two lawful answers and makes which one depends on work that here never happens.
  Not processing at all is `[V2G2-558]`'s case, and the code emitted is the other one.
- **`[V2G2-736]`** — whatever the outcome, the SECC fills the response's mandatory fields with
  schema-conformant values. Five of the six are stale bytes of another type.

**A conformant EV is protected, and that bounds the severity.** `[V2G2-891]` has the EVCC verify the
`CertificateUpdateRes` signature over `ContractSignatureCertChain`,
`ContractSignatureEncryptedPrivateKey`, `DHpublickey` and `ContractID`, check that the signer chains
to a V2G root and carries `DC=CPS`, and **discard the message** if any of that fails. The response
here carries no `Signature` at all, so a car that checks in that order throws it away. A car that
reads `ResponseCode` first — which is the order the field appears in — sees `OK`.

## Suggested fix

Two lines, and the second is the one that matters:

```cpp
static enum v2g_event handle_iso_certificate_update(struct v2g_connection* conn) {
    auto* res = &conn->exi_out.iso2EXIDocument->V2G_Message.Body.CertificateUpdateRes;
    // not implemented: answer per [V2G2-558] and fill the mandatory elements per [V2G2-736]
    res->ResponseCode = iso2_responseCodeType_FAILED;
    …                                   // schema-conformant placeholders for the five elements
    return V2G_EVENT_SEND_AND_TERMINATE;
}
```

`V2G_EVENT_SEND_AND_TERMINATE` is what your other refusal paths use, and it matches `[V2G2-539]`.
Whether to answer `FAILED` or to let the sequence guard produce `FAILED_SequenceError` is a
reasonable design choice — what is not is emitting the union's previous occupant.

**And the shape is bounded, so the fix is one function.** The risky pattern is *dispatch sets
`*_isUsed = 1`, calls a handler, handler returns without assigning `ResponseCode`*. We swept **all
seventeen** `handle_iso_*` handlers in `iso_server.cpp` for it:

| | assignments of `ResponseCode` | body |
|---|---:|---:|
| `handle_iso_payment_details` | 13 | 179 lines |
| `handle_iso_power_delivery` | 11 | 175 |
| `handle_iso_authorization` | 10 | 85 |
| …twelve more, between 2 and 9 | | |
| **`handle_iso_certificate_update`** | **0** | **3** |

Sixteen of seventeen always set it. There is exactly one outlier and this report is about it — worth
saying, because "an unset field somewhere in a union" reads like a class of problem, and it is not.

## Context: three ISO 15118-2 stacks

| stack | `-2` `CertificateUpdateReq` |
|---|---|
| Josev (SwitchEV) | **not implemented either — and answered correctly.** `secc/failed_responses.py:488-495` holds a prepared `CertificateUpdateRes(response_code=FAILED, …)` with every mandatory element filled with a schema-conformant placeholder. That is `[V2G2-558]` and `[V2G2-736]` in nine lines |
| **EVerest `EvseV2G`** | **empty `// TODO`, answer inherited from the union** |
| *(ours)* | implemented as of 2026-08-11, both `Install` and `Update` |

Josev is the useful row: **the fix here is not "implement contract renewal"** — nobody is asking for
that — it is "answer the way you already answer everything else you cannot do".

---

## Before sending

- [x] **Put it on the wire — done 2026-08-16, and the gate turned out to be ours.** Their
      `ServiceDiscoveryRes` advertises the certificate service with **parameter-set-ID 1 only** —
      `const int16_t cert_parameter_set_id[] = {1}; // parameter-set-ID 1: "Installation" service.
      TODO: Support of the "Update" service (parameter-set-ID 2)`
      (`EvseV2G/charger/ISO15118_chargerImpl.cpp:227-228`; written as `:226` until the 2026-11-05 citation audit) — so a
      **conformant** car, which pairs *Update → set 2*,
      is answered `FAILED_ServiceSelectionInvalid` and never reaches the handler. Ours was one.
      <br>**Their own state table does not pair them.** The state after `SelectedPaymentOption =
      Contract` is `WAIT_FOR_PAYMENTDETAILS_CERTINST_CERTUPD` (`iso_server.cpp:942-943`; written as `:948` until the 2026-11-05 citation audit, which is the *ExternalPayment* branch) and its mask admits
      `V2G_CERTIFICATE_UPDATE_MSG` beside `V2G_CERTIFICATE_INSTALLATION_MSG` (`iso_server.hpp:87`, `:112`);
      the state is chosen by the payment option and the dispatch keys on `CertificateUpdateReq_isUsed`
      alone. Selecting the set they offer and sending the other message reaches the handler
      ([run](../interop-runs/2026-08-16-everest-iso2-cert-update-live/notes.md)).
      <br>**Say plainly in the issue that the probing car is off-profile there.** It names set 1 and sends
      an Update, which no conformant EV does; what the handler then does is still theirs and would happen
      to any car the moment set 2 is advertised. A report that hides the deviation is refutable in one
      sentence, and this one does not.
      <br>**Keep the severity note**: the handler is not merely unimplemented, it is **unreachable in the
      shipped advertisement**, so no field EV meets it today. That belongs in the issue — before a
      maintainer finds it and concludes the report was written without trying.
- [x] **Check that the message is reachable at all.** Your dispatch handles `CertificateUpdateReq`
      explicitly and cites `[V2G2-556]`; it is not dead code behind a config flag.
- [x] **Separate what is claimed from what is not.** Not a memory disclosure — the generated encoder
      bounds-checks lengths, and the report says so rather than leaving it to be assumed.
- [x] **Say where the requirement is not exotic.** Josev does not implement the feature either and
      still answers correctly, in nine lines.
- [x] **Re-read the citations against the tree before posting — done 2026-08-11.** All ten verified
      against the built 2026.02.1 source in the sweep over all 189 `file:line` references in this
      directory, and the defect is **still present on everest-core `main`** (`ebcd36d`): the handler
      is still `// TODO: implement CertificateUpdate handling` returning `V2G_EVENT_NO_EVENT`.
- [ ] **Ask, do not assert, about the intended answer.** `FAILED` versus letting the sequence guard
      produce `FAILED_SequenceError` is theirs to choose; the report offers the first and says so.
- [ ] **Post under your own name, in your own words.**
