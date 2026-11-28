#!/usr/bin/env python3
"""SDP security-field probe: what does an SECC answer to a security value it does not know?

Sends SDP requests (V2GTP 0x9000) by multicast to ff02::1 on one interface, as a real EVCC does
(unicast SDP is known to shut down libiso15118's loop), one security value at a time, and records
every SDP response that arrives within the timeout. Known values (0x00, 0x10) are interleaved as
liveness controls, so a silent answer to 0x20 can be told apart from a dead or busy station.

    sdp-security-probe.py <iface> [sequence] [timeout-s]
    sequence: comma separated hex bytes "security[:transport]", default
              00,20,00,10,20,ff,01,00,20:10,00
Prints one line per request and a JSON summary at the end.
"""
import json, socket, struct, sys, time

iface = sys.argv[1]
seq = (sys.argv[2] if len(sys.argv) > 2 else "00,20,00,10,20,ff,01,00,20:10,00").split(",")
timeout = float(sys.argv[3]) if len(sys.argv) > 3 else 2.0
ifindex = socket.if_nametoindex(iface)

def request(sec, tr):
    return bytes([0x01, 0xFE]) + struct.pack(">HI", 0x9000, 2) + bytes([sec, tr])

def decode(data):
    d = {"hex": data.hex()}
    if len(data) >= 8:
        ver, inv, ptype, length = data[0], data[1], *struct.unpack(">HI", data[2:8])
        d.update(version=f"{ver:02x}", inverse=f"{inv:02x}", payloadType=f"0x{ptype:04x}", length=length)
        if ptype == 0x9001 and len(data) >= 28:
            d["address"] = socket.inet_ntop(socket.AF_INET6, data[8:24])
            d["port"] = struct.unpack(">H", data[24:26])[0]
            d["security"] = f"0x{data[26]:02x}"
            d["transport"] = f"0x{data[27]:02x}"
    return d

results = []
for item in seq:
    parts = item.split(":")
    sec = int(parts[0], 16)
    tr = int(parts[1], 16) if len(parts) > 1 else 0x00
    s = socket.socket(socket.AF_INET6, socket.SOCK_DGRAM)
    s.setsockopt(socket.IPPROTO_IPV6, socket.IPV6_MULTICAST_IF, ifindex)
    s.setsockopt(socket.IPPROTO_IPV6, socket.IPV6_MULTICAST_HOPS, 1)
    s.setsockopt(socket.IPPROTO_IPV6, socket.IPV6_MULTICAST_LOOP, 1)
    s.bind(("::", 0, 0, ifindex))
    s.settimeout(0.2)
    t0 = time.monotonic()
    s.sendto(request(sec, tr), ("ff02::1", 15118, 0, ifindex))
    answers = []
    while time.monotonic() - t0 < timeout:
        try:
            data, addr = s.recvfrom(2048)
        except socket.timeout:
            continue
        a = decode(data)
        a["from"] = addr[0]
        a["afterMs"] = round((time.monotonic() - t0) * 1000)
        answers.append(a)
    s.close()
    r = {"requestSecurity": f"0x{sec:02x}", "requestTransport": f"0x{tr:02x}", "answers": answers}
    results.append(r)
    if answers:
        for a in answers:
            print(f"req sec=0x{sec:02x} tr=0x{tr:02x} -> after {a['afterMs']} ms from {a['from']}: "
                  f"sec={a.get('security')} tr={a.get('transport')} [{a.get('address')}]:{a.get('port')}  ({a['hex']})")
    else:
        print(f"req sec=0x{sec:02x} tr=0x{tr:02x} -> no answer within {timeout:.1f} s")
    sys.stdout.flush()
    time.sleep(0.5)

print("JSON " + json.dumps({"iface": iface, "timeoutS": timeout, "results": results}))
