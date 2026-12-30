#!/usr/bin/env python3
"""What the recorded frames of the arms show, beside what our contract service took and gave.

    relay.py <run root> [arm ...]

Per arm: the installation requests (how many, how many different, which octets change), whether the station
passed request and answer on unchanged, the clock both sides stamp, and the anchor of our power profile.
"""
import base64, pathlib, re, sys

STAMP = range(60, 110)          # bit offsets, behind the EXI and message header, at which TimeStamp can start


def frames(text):
    return [(m[1], bytes.fromhex(m[2])) for m in re.finditer(r'\] (\S+).*\n\s+([0-9a-f]+)', text)]


def bits(frame):
    return bin(int.from_bytes(b'\1' + frame[8:], 'big'))[3:]


def uint(b, i):
    v = s = 0
    while i + 8 <= len(b) and s < 70:
        o = int(b[i:i + 8], 2); v |= (o & 127) << s; s += 7; i += 8
        if not o & 128:
            return v
    return 0


def encoded(v):
    out = ''
    while True:
        o, v = v & 127, v >> 7
        out += format(o | (128 if v else 0), '08b')
        if not v:
            return out


def stamp(frame):
    """The header TimeStamp and its unit, found by value: a present time in microseconds, else in seconds."""
    b = bits(frame)
    for unit, f in (('us', 10**6), ('s', 1)):
        for i in STAMP:
            if 1.75e9 < uint(b, i) / f < 1.85e9:
                return uint(b, i), unit
    return None, '?'


root = pathlib.Path(sys.argv[1])
for arm in sys.argv[2:] or ['install', 'slow', 'refused', 'silent', 'wrong-key', 'install-before']:
    car, station = map(frames, next((root / arm).glob('rec-1/*.frames.log')).read_text().split('## station'))
    req = [f for n, f in car if n == 'CertificateInstallationReq']
    res = [f for n, f in station if n == 'CertificateInstallationRes']
    print(f'{arm}: {len(req)} request(s), {len(set(req))} different; octets that change: '
          f'{sorted({i for f in req for i in range(len(f)) if f[i] != req[0][i]})}; '
          f'answers of {sorted({len(f) - 8 for f in res})} octets, the last one {len(res[-1]) - 8}')
    for name, file, wire in (('request', 'request.b64', req[0]), ('answer', 'response.b64', res[-1])):
        p = root / arm / 'backend' / file
        print(f'   {name}: ' + (f'service {len(base64.b64decode(p.read_text()))}, wire {len(wire) - 8}, '
              f'identical {base64.b64decode(p.read_text()) == wire[8:]}' if p.exists() else 'nothing at the service'))
    print('   header TimeStamp: car', stamp(car[2][1]), ' station', stamp(station[2][1]))
    for n, f in car:
        if n == 'PowerDeliveryReq':
            hits = {w for _, s in station[1:] for t, u in [stamp(s)] if u == 'us'
                      for w in [t * 10**6 % 2**64] if encoded(w) in bits(f)}
            print('   anchor in our PowerDeliveryReq = station stamp x 10^6 mod 2^64:', hits or 'no')
            break
