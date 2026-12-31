# Interop run — a `-2` contract over plain TCP: our station no longer offers it, our car no longer uses it

- **Date:** 2026-12-31
- **Question:** `-2` ties payment by contract to TLS, on both sides
  ([the clauses](../../normative-basis.md#a--2-contract-needs-tls--on-both-sides-whatever-the-other-one-does)). Ours now
  enforce it. Does charging without TLS still work, does a contract over TLS, and what does a car get that insists?
- **Counterparty:** everest-core **2026.10.1** (`6ec45dd0b`), built from source, in WSL. Station modules
  `Evse15118D20` and `EvseV2G`, car `Ev15118`, all unmodified. `-2` DC, plain TCP and TLS 1.2.
- **Ours:** car and station of `WWCP_ISO15118` `f9ba22f` plus this change, this repository at `a0d01f3` plus the harness
  change below.

## Outcome

**Our car, which has a contract, at their stations, which take both ways of paying**

| Arm | Station | Transport | On offer | Our car pays | Session |
|---|---|---|---|---|---|
| [`plain-d20`](sessions/plain-d20.flow.md) | `Evse15118D20` | plain TCP | external | externally | ✅ complete, 48 exchanges |
| [`plain-v2g`](sessions/plain-v2g.flow.md) | `EvseV2G` | plain TCP | external | externally | ✅ complete, 56 exchanges |
| [`tls-d20`](sessions/tls-d20.flow.md) | `Evse15118D20` | TLS 1.2 | both | by contract | ✅ complete, 49 exchanges |
| [`tls-v2g`](sessions/tls-v2g.flow.md) | `EvseV2G` | TLS 1.2 | both | by contract | ✅ complete, 52 exchanges |

**Their car at our station**

| Arm | Transport | Their car | It pays | Session |
|---|---|---|---|---|
| [`rev-install`](sessions/rev-install.flow.md) | TLS 1.2 | has no contract yet | installs one, pays with it | ✅ complete, 192 exchanges |
| [`rev-tls`](sessions/rev-tls.flow.md) | TLS 1.2 | has that contract | by contract | ✅ complete, 190 exchanges |
| [`rev-plain`](sessions/rev-plain.flow.md) | plain TCP | the same, as shipped | externally | ✅ complete, 189 exchanges |
| [`rev-insist-before`](sessions/rev-insist-before.flow.md) | plain TCP | `allow_pnc_without_tls`, at our station **before** the rule | **by contract, in clear** | ⛔ complete, and not allowed |
| [`rev-insist`](sessions/rev-insist.flow.md) | plain TCP | the same car, at our station with the rule | externally | ✅ complete, 189 exchanges |

**What this settles.** The last two rows are the difference. Their car has a switch for presenting a contract without TLS,
which its own documentation calls a deviation. Our station used to go along: the contract certificate and the signature
over our challenge crossed the network readable. Now there is no contract on offer, and the car charges anyway.

**What it does not.** The two plain arms of our car would have looked the same before. Both of their stations withhold the
contract without TLS, so our car never had to refuse one. A station that offers it all the same is covered by our own
tests only, in C#, Kotlin and Swift.

## Harness change

The recorder sits between the socket and our side, and hides what the socket is. `InteropSession` therefore passes the
transport on, for all four counterparties. The recorded corpus is unchanged: its stations are told that they run over
TLS, because what they offer is what a station offers there.

## Running it again

After `setup.sh` of
[the run before](../2026-12-31-everest-2026.10.1-iso2-install-by-contract/notes.md#running-it-again):

```bash
BEFORE=<tree> scripts/arms.sh      # all arms, under a minute each
```

`BEFORE` is a built checkout of this repository at `a0d01f3`, for the one arm that shows the old behaviour.

[`sessions/`](sessions/) holds both sides' logs and the message flow of each arm. Not in the record: private keys, the
store their car wrote, and the raw frames.
