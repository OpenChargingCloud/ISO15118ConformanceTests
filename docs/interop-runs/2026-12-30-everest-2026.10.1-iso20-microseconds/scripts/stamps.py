#!/usr/bin/env python3
"""The clock in the recorded frames of -20 sessions: every header TimeStamp, and the car's profile anchor.

    stamps.py <frames log> [...]

There is no decoder here. A TimeStamp is found by value: a present time in microseconds, or a number that is a
present time in seconds. The anchor is found by its exact bits, or as a number close to the car's own stamp.
"""
import datetime, pathlib, sys

relay = pathlib.Path(__file__).resolve().parent / '../../2026-12-30-everest-2026.10.1-iso20-cert-install/scripts/relay.py'
r = {}; exec(compile(relay.read_text().split('\nroot = ')[0], str(relay), 'exec'), r)     # its functions, not its report
encoded, uint = r['encoded'], r['uint']
when = lambda us: datetime.datetime.fromtimestamp(us / 1e6, datetime.timezone.utc).strftime('%Y-%m-%d %H:%M:%S.%f')

for log in map(pathlib.Path, sys.argv[1:]):
    car, station = map(r['frames'], log.read_text().split('## station'))
    print('/'.join(log.parts[-4:-1]))
    for who, side in (('car', car), ('station', station)):
        stamps = [r['stamp'](f) for n, f in side if not n.startswith('SupportedApp')]      # that one has no header
        v = [s for s, _ in stamps]
        assert None not in v, (who, v.index(None))
        # the first message of a car is its own guess, before it knows the station's clock
        print(f'   {who:8}{len(v)} messages; second one {v[1]}, as microseconds {when(v[1])}; '
              f'{sum(a < b for a, b in zip(v[1:], v[2:]))} of the {len(v) - 2} after it are later than the one before')
    k = next(i for i, (n, _) in enumerate(car) if n == 'PowerDeliveryReq')
    b, own, (last, unit) = r['bits'](car[k][1]), r['stamp'](car[k][1])[0], r['stamp'](station[k - 1][1])
    whole = (last if unit == 's' else last // 10**6) * 10**6
    near  = [v for i in range(110, len(b) - 40) for v in [uint(b, i)] if abs(v - own) < 10**6 and encoded(v) in b[110:]]
    print('   anchor  ' + (f"{whole} = {when(whole)}, the station's last stamp in whole seconds" if encoded(whole) in b else
                           f'{last * 10**6 % 2**64}, the last stamp x 10^6 cut to 64 bits' if encoded(last * 10**6 % 2**64) in b else
                           f'{near[0]} = {when(near[0])}, from the clock the car stamps with' if near else 'not found'))
