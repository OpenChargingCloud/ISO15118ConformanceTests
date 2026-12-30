#!/usr/bin/env python3
"""Which clock a -20 car stamps with, from the recorded frames of a session.

    opening.py <frames log> [...]

There is no decoder here: the header TimeStamp is read from its fixed place and has to be a present time or zero.
"""
import datetime, pathlib, sys

relay = pathlib.Path(__file__).resolve().parent / '../../2026-12-30-everest-2026.10.1-iso20-cert-install/scripts/relay.py'
r = {}; exec(compile(relay.read_text().split('\nroot = ')[0], str(relay), 'exec'), r)
bits, uint, encoded = r['bits'], r['uint'], r['encoded']
when = lambda us: datetime.datetime.fromtimestamp(us / 1e6, datetime.timezone.utc).strftime('%Y-%m-%d %H:%M:%S.%f')


def stamp(frame):
    """Always at the same bit: the EXI header, the message's code and a SessionID of eight octets come first."""
    b = bits(frame)
    v = 0 if b[92:100] == '00000000' else uint(b, 92)
    assert b[92:].startswith(encoded(v)) and (v == 0 or 1.7e15 < v < 1.9e15), v
    return v


for log in map(pathlib.Path, sys.argv[1:]):
    car, station = map(r['frames'], log.read_text().split('## station'))
    car, station = [f for n, f in car if not n.startswith('SupportedApp')], [f for n, f in station if not n.startswith('SupportedApp')]
    print(log.parts[-3])
    v, s = [stamp(f) for f in car], [stamp(f) for f in station]
    first, second, v = v[0], v[1], v[1:]
    print('   car, SessionSetupReq     ', first, '' if first == 0 else when(first))
    print('   station, SessionSetupRes ', s[0], when(s[0]))
    print('   car, its next message    ', second, when(second))
    gap = [(a - b) / 1000 for a, b in zip(v, s)]              # a request against the response before it
    print(f'   {len(v)} later messages of the car: each {min(gap):.1f} to {max(gap):.1f} ms after the station\'s last stamp; '
          f'increasing {all(a < b for a, b in zip(v, v[1:]))}')
