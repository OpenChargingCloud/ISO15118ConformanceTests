# The multi-protocol SAP offer against EVerest's IsoMux

**Matrix cell:** EVCC · ISO 15118-20 · Multi-protocol SAP offer · EVerest

Back to the [interop matrix](../../README.md).

---

> **On `Evse15118D20`, 2026.10.1 (2026-12-29):** one module serves both protocols and honours `Priority`: a
> car with `-2` first is served in `-2`. `-20` over TLS 1.2 has not
> been driven against it ([run](../interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/notes.md)).

> **On 2026.10.0 (2026-11-26/27): unchanged.**
> - The `-2`-only, `-20`-only and both-with-`-2`-first offers all complete ✅.
> - The last of these is still routed to **`-20`** (`AuthorizationSetupReq`, then `DC_ChargeLoop`), so
>   `Priority` is still not read.
> - Over TLS, a `-20`-only offer still fails the handshake, and a both-offer completes in `-20`.
>
> `IsoMux` ships deprecated in the release, earliest removal 2027.04.0
> ([forward run](../interop-runs/2026-11-26-everest-2026.10.0-forward/notes.md)).

`IsoMux` routes on *"mentions -20 anywhere"* and never reads SAP `Priority` — confirmed on the wire
against 2025.10.0, 2026.02.1, and a third time over TLS, with the same request and answer bytes every
time. `[V2G2-169]` and `[V2G20-169]` make selecting by the EV's ranking a *shall*, so it is a defect and
not only a surprise: the **twentieth filing**,
[`everest-isomux.md`](docs/reports/everest-isomux.md). Both modules behind
their mux already implement the rule.

`IsoMux` terminates TLS at the **-2 profile** — 1.2 with the suite ISO 15118-2 prescribes, pinned in
code it shares with `EvseV2G` — and only then routes on the SAP offer. So a dual-stack EV gets a complete
**-20 session over TLS 1.2**, and a -20 EV that pins its own profile gets alert 70. It also corrected a
mirror of that layering on our side. `[V2G20-2356]` forbids the station to select -20 there, and between
the two halves their -20 backend is unreachable by any conformant EV: the **nineteenth filing**,
[`everest-isomux.md`](docs/reports/everest-isomux.md). The offer that
showed it was ours and broke the mirror requirement `[V2G20-1237]` — [our own item](docs/open-work.md).
