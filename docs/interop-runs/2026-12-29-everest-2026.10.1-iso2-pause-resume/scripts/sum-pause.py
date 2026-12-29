#!/usr/bin/env python3
"""One line per session of every pause/resume arm, from the '[-2]' facts our side read off the frames.

  sum-pause.py [run root]      default ~/everest/run/26101-pause
"""
import re, sys
from pathlib import Path

root = Path(sys.argv[1] if len(sys.argv) > 1 else Path.home() / "everest/run/26101-pause")


def facts(text):
    out = {}
    for name, value in re.findall(r"\[-2\] (\w+): (.*)", text):
        out.setdefault(name, []).append(value.strip())
    return out


def line(arm, n, f, verdict, first_id):
    one = lambda k: f.get(k, ["-"])[0]
    res = one("SessionSetupRes")
    code, _, sid = res.partition(", id ")
    asked = one("SessionSetupReq").replace("id ", "")
    asked = "zero" if set(asked) == {"0"} else "first" if asked == first_id else asked
    given = "-" if not sid else "first" if first_id and sid == first_id else "new"
    disc = one("ServiceDiscoveryRes")
    offer = re.search(r"payment \[(.*?)\]", disc)
    sel = one("PaymentServiceSelectionReq")
    cpd = one("ChargeParameterDiscoveryReq")
    print(f"{arm:14} {n}  asked {asked:16} {code:26} id {given:6} offered [{offer.group(1) if offer else '-'}] took {sel:16} "
          f"| {re.sub(r'^[^,]*, ', '', cpd)} | {re.sub(r'^OK, ', '', one('ChargeParameterDiscoveryRes'))} "
          f"| {one('SessionStopReq')}/{one('SessionStopRes')} | {verdict}")
    return sid


for d in sorted(p for p in root.iterdir() if p.is_dir()):
    verdict = lambda t: (re.search(r"^\s*(Passed|Failed) ", t, re.M) or [None, "no verdict"])[1]
    logs = sorted(d.glob("our-evcc-*.log"))
    if logs:
        first = None
        for n, log in enumerate(logs, 1):
            t = log.read_text(errors="replace")
            sid = line(d.name, n, facts(t), verdict(t), first)
            first = first or sid
        if len(logs) == 1:
            print(f"{d.name:14} 2  never started")
    elif (d / "our-secc.log").exists():
        t = (d / "our-secc.log").read_text(errors="replace")
        # detailed output is printed twice; the first copy ends at the verdict
        body = t.split("  Passed ", 1)[0].split("  Failed ", 1)[0]
        one, _, two = body.partition("Paused session ")
        sid = line(d.name, 1, facts(one), "paused" if two else verdict(t), None)
        if two:
            line(d.name, 2, facts(two), verdict(t), sid)
