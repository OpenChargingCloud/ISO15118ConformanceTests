# AC_DER: what a session layer would take

Written 2026-12-29 against EVerest **2026.10.1**. A scoping note only: nothing here is implemented, and
no AC_DER session has been run. The codec side is documented in the app's
[`ac-der.md`](../libs/EVSimulatorApp/docs/ac-der.md).

## What changed since July

`ac-der.md` (2026-07-25) stops at the codec for two reasons. Both have moved.

**1. "The payload type and namespace live in the amendment text, which we do not have."** We still do
not have the text. But EVerest has implemented both annexes on both sides, and its source states how it
reads them (`lib/everest/iso15118`, tag 2026.10.1):

| | IEC (Annex L) | SAE (Annex M) | where |
|---|---|---|---|
| service id | 10 | 11 | `message/common_types.hpp:109` |
| SAP namespace | `urn:iso:std:iso:15118:-20:AC-DER-IEC` | `…:AC-DER-SAE` | `session/protocol.hpp:25` |
| V2GTP payload type | `0x8010` | `0x8011` | `v2gtp/sdp.hpp:33` |
| messages under that type | the AC `ChargeParameterDiscovery` and `ChargeLoop` pairs | the same two pairs | `message/payload_type.hpp:42` |

`ac-der.md` considered AC's own `0x8003` plausible and refused to guess. That was the right call: by
EVerest's reading it would have been wrong. **One implementation's reading is not the standard**, though.
MCS set the precedent for how to use it (`EnergyTransferService.cs` takes ids 8 and 9 from the same
source and says so), and buying Amendment 1 settles it.

**2. "No encode-side byte oracle: cbexigen crashes on the schema."** EVerest ships generated cbV2G
codecs for both flavours (`lib/everest/cbv2g/…/iso20_AC_DER_IEC_*`, `…_SAE_*`), so encode-side byte
comparison is possible for both. **One message checked, 2026-12-29:** cbV2G decodes the
`AC_ChargeParameterDiscoveryReq` of our `Iso15118_20AcDerTests` with every DER value intact and
re-encodes it to the same 39 bytes
([`der-cbv2g.c`](interop-runs/2026-12-29-everest-2026.10.1-d20-iso2/scripts/der-cbv2g.c)). The response,
both charge-loop messages and all of SAE are unchecked.

```
8010040000000000000000080E2CFAA0630800F855220019080400441391000642200282700440
```

## What EVerest offers to test against

- **Station:** `Evse15118D20`, with `iso15118_der_flavor: IEC` or `SAE` on `EvseManager` (default `NONE`)
  and `set_der_available` asserted over MQTT. Their SIL configs are `config-sil-ac-d20-der-iec.yaml` and
  `config-sil-ac-d20-der-sae.yaml`.
- **Car:** `Ev15118` has EV-side states for both flavours and `der_*` switches for the IEC functions.
- So both directions have a counterparty. Neither checks the other independently: they share one library.

## The work, in the order that reduces risk

1. **Byte vectors first.** Compare our IEC and SAE codecs with the shipped cbV2G ones, on the two
   message pairs. This needs no protocol decision, and a mismatch would change everything after it.
   SAE's `DER_*` members have never been constructed in our tests.
2. **IEC, EVCC side.** SAP entry, the payload type, service 10 and its `DERControlFunctions` parameter,
   and the DER members in place of the plain AC ones. The message order is AC's, so `Evcc20Ac` is the
   base. Its transfer-mode and control-mode choices branch on `IsBidirectional`; DER is a third case.
3. **IEC, SECC side.** The same in `Secc20Ac`, plus a source for the control curves. A fixed test curve
   is enough to run a session.
4. **SAE last.** It is a different protocol, not a second flavour: the station dictates a grid code, the
   car acknowledges it, and `ChargeParameterDiscovery` may return to service selection. EVerest needs
   466 lines for the conversion alone.

**Before step 2, a decision for a person:** implement on EVerest's reading and label it as such, or buy
the amendment first. The sign of discharge limits is a known trap in this area, and only the text
settles it ([normative basis](normative-basis.md)).

The language ports would need new vectors and their own DER types. They are not part of this estimate.
