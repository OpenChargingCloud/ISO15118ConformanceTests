# A signed schedule consumed, and nothing that verifies it

**Matrix cell:** SECC · ISO 15118-20 · Signed tariffs · Josev

Back to the [interop matrix](../../README.md).

---

The one cell where `◐` is a missing **verifier**, not a missing session: their EV consumed our signed
`AbsolutePriceSchedule` and ran on it, but Josev's EVCC-side tariff check is a literal `# TODO`.

**2026-12-29:** half a verifier. Josev's codec was given the `SignedInfo` of our schedule and our ECDSA value
checked against what it wrote. It writes `sha256` for every algorithm, so a `-20` signature can never hold
there; with those two names put right in its octets, ours does. The digest of the schedule stays unchecked,
because the codec has no root element for that fragment.
[Run](../interop-runs/2026-12-29-josev-station-signatures/notes.md).
