# 2026-11-28 — What an SECC answers to an SDP security value it does not know

**Four SECCs stay silent, two answer with their own value, and one echoes the unknown value back,
pointing at a plain-TCP server.** The question comes from the concept paper
[ISO 15118 over SSH](https://github.com/OpenChargingTechnology/Whitepapers/blob/master/ISO15118-over-SSH/README.md),
section 4.1, which proposes `0x20` as a third value of the SDP security field and asks how the SECCs in
the field react to it before anyone ships it. ISO 15118 defines `0x00` (TLS) and `0x10` (no transport
security) and says nothing about other values.

| | |
|---|---|
| Counterparties | everest-core **2026.10.0** (`74845c57`, `dist-2610`): `EvseV2G`, `Evse15118D20` (libiso15118), `IsoMux`. Josev **`d645255`**. eVDriveFlow **`60249c3`** (image `edf-ev-unpatched`, TLS off by their own `SECURITY_PROTOCOL` switch). tux-evse **`fc51088`** (`afb-evse` responder; `iso15118-network-rs` `f1ab338`, built 2026-08-06) |
| Ours | `WWCP_ISO15118_SECC` as built in `~/wsl-artifacts` on 2026-11-27 20:26, plain and `--tls` |
| Still current? | checked against each upstream HEAD on 2026-11-28: EVerest `main` `7d0b4870` and Josev `main` `f36c2b0` carry the same SDP code as the trees run here; eVDriveFlow and the three tux-evse repositories have not moved since the builds |
| Probe | [`scripts/sdp-security-probe.py`](scripts/sdp-security-probe.py): SDP requests by **multicast** to `ff02::1` (unicast is known to stop libiso15118's loop, see `sdp-probe.sh` in the EVerest rig), one value at a time, 2 s per request, known values interleaved as liveness controls. Default sequence `00, 20, 00, 10, 20, ff, 01, 00, 20/transport 10, 00` |
| Where | WSL2 Debian. EVerest and ours on `eth0`; Josev and eVDriveFlow in a second container on their IPv6 bridge; tux-evse in netns `tuxev`, probed from `evse-veth` |
| Evidence | per counterparty the probe output (`probe*.txt`, with a JSON line of every answer) and the SECC's own log, in [`results/`](results/) |

## What they answer

| SECC | `0x20` | `0xFF`, `0x01` | the next valid request | why, in their source |
|---|---|---|---|---|
| **ours**, plain | `0x10`, port 15118 | `0x10` | answered | `SECC_SDPServer` answers every request with `OfferedSecurity`; the security octet is decoded without a range check |
| **ours**, `--tls` | `0x00`, port 15118 | `0x00` | answered | same; `0x10` itself is refused by `RejectNoTlsRequests` |
| EVerest `EvseV2G` | **silent**; `SDP requested unsupported security 0x20, announcing nothing` (ERRO) | silent | answered | `modules/EVSE/EvseV2G/sdp.cpp`, `default:` of the security switch |
| EVerest `Evse15118D20` | **silent**; `Sdp server received an invalid request (10 bytes), ignoring` (WARN) | silent | answered | `decode_sdp_request` rejects it in `is_known_security` (`lib/everest/iso15118/src/iso15118/v2gtp/sdp.cpp`) |
| EVerest `IsoMux` | **silent**; the same ERRO line as `EvseV2G` | silent | answered | `modules/EVSE/IsoMux/sdp.cpp`, the same switch |
| Josev | **silent**; `Invalid byte value for Security enum: 20`, then `InvalidSDPRequestError` with a traceback | silent | answered | `Security.from_byte` raises (`iso15118/shared/messages/sdp.py:40`), `process_incoming_udp_packet` logs and returns |
| eVDriveFlow | `0x10`, its TCP port | `0x10` | answered | `secc/udp_server.py:50`: `# TODO: add verification for payload`; a response built once at start-up is sent to every valid V2GTP header |
| tux-evse | **`0x20` echoed, port 61341**, which is its **plain-TCP** V2G server | **echoed** (`0xFF`, `0x01`), port 61341 | answered | `SdpRequest::get_security` `mem::transmute`s the octet into a two-variant enum; `async_sdp_cb` matches it as `NONE` (its log says `Respond sdp TCP:NONE`) and encodes the raw octet back |

Every one of them was still running after the sequence, and every one answered the valid requests
after the unknown ones, except where the time ran out (below).

With the transport field set to `0x10` (UDP) as well, `EvseV2G`, `Evse15118D20`, `IsoMux`, Josev and
tux-evse stay silent (`IsoMux`: `unsupported protocol 0x10`; tux-evse: `sdp-request-udp: currently not
supported`); ours and eVDriveFlow answer with TCP.

## The silence after 18 seconds is EVerest's setup timer, not the probe

In the first EVerest run `EvseV2G` and `Evse15118D20` stopped answering valid requests too, 18 s into
the sequence. The two control arms in [`results/everest-ctl/`](results/everest-ctl/) settle it:

- **Known values only** (`ctl`, twelve `0x00` requests): answers stop after the seventh, at the same
  point. Their log says `V2G communication setup timeout (18000ms) expired - signaling dlink_error to
  EvseManager [V2G2-723]` (`Evse15118D20`: `… expired before the V2G session was established`), then
  `D-LINK_ERROR`, PWM off, and every further request is discarded with `dlink not ready`.
- **`0x20` first** (`first`, `20, 00, 00` on a fresh station): the `0x20` goes unanswered, the next two
  `0x00` are answered normally. An unknown value leaves no state behind in either module.

`IsoMux` answered for the whole 40 s sequence and ran into no such timer in this run.

## What it means for SSH discovery

The three behaviours call for three things from an EVCC that asks for `0x20`:

1. **Silence** (EVerest, Josev). The EVCC must not wait for an answer to `0x20` as if it were the only
   request: the 18 s communication setup timer of `[V2G2-723]` runs from D-LINK ready, and every
   unanswered SDP round is spent from it. The cheapest form, which these results support, is to send
   `0x20` and **immediately after it** the request the EVCC would fall back to (`0x00`), and take the
   `0x20` answer if one arrives. Against `Evse15118D20` the order matters: it holds on to the first
   request it *accepted* and ignores a later one with another value (`Ignoring sdp request message
   because a session is already created and running`, first run), and an unknown value is not
   accepted, so `0x20` first and `0x00` second works, as the `first` arm shows.
2. **An answer with another value** (ours, eVDriveFlow). The EVCC proceeds as its fallback
   configuration says. Harmless.
3. **An echo** (tux-evse). An SDP answer that says `0x20` is **not** evidence of an SSH server. The
   EVCC connects, sends its SSH identification string and expects the server's `SSH-2.0-…` within a
   short time (RFC 4253, section 4.2: both sides send it at once). A V2GTP server sends nothing until it
   has read a V2GTP header, and the EVCC's identification string is none. No banner, or anything else
   than `SSH-2.0-`, means no SSH: the EVCC closes and continues with the answer to its `0x00` request.

The concept paper takes all three into its section 4.1.

## Side findings, not about SSH

- **tux-evse: undefined behaviour on an untrusted octet.** `mem::transmute` of the received security
  and transport octets into `#[repr(u8)]` enums with two variants is undefined behaviour in Rust for any
  other value. In this build the effect was the echo above; another compiler version may produce
  something else. A `TryFrom` with an error arm would answer nothing, as EVerest and Josev do.
- **tux-evse: a TLS endpoint on port 0.** The responder in its no-TLS configuration answers every
  `0x00` request with `0x00` and port **0** (`Respond sdp TCP:TLS:[…]:0`), instead of offering its plain
  endpoint or staying silent.
- **eVDriveFlow: the request is not read.** Its SDP server answers any datagram with a valid V2GTP
  header with the response built at start-up, whatever security or transport was asked for. In the
  Docker network it advertised its ULA (`fd00:e0f:5d9::2`) rather than a link-local address; whether it
  would choose differently on a real PLC interface was not tested.
- **Josev: a traceback per invalid datagram.** Every unknown value writes about ten lines of exception
  trace into its log, which a stream of malformed SDP requests turns into log volume at no cost to the
  sender.
- **Ours.** Answering every value with the configured one is the most useful behaviour for an EVCC
  that falls back, and it stays that way. With SSH, `SECC_SDPServer` would have to answer per request
  (paper, section 12); then a `0x20` request to a station without SSH should still get the TLS or plain
  answer it gets today, and never an echo.

## Commands

```
bash scripts/probe-ours.sh                  # our SECC, plain and --tls
bash scripts/probe-everest.sh               # EvseV2G, Evse15118D20, IsoMux via station-2610.sh (station + SIL car, no ISO EV on eth0)
bash scripts/probe-everest-ctl.sh           # the two control arms per module
bash scripts/build-docker-rigs.sh           # the transient Josev and eVDriveFlow images
bash scripts/probe-josev.sh                 # Josev SECC under compose, probe from a second container
bash scripts/probe-edf.sh                   # eVDriveFlow SECC (start_evse.py, stdin held open), probe from a second container
sudo bash scripts/probe-tux.sh              # tux-evse responder in netns tuxev, probe from evse-veth
```

All of them expect the probe at `~/sdp-ssh-probe/` and the counterparty rigs where the rig notes put
them.
