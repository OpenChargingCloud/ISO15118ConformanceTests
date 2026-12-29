#!/usr/bin/env python3
"""One line per forward session: arm, session, verdict, exchanges, charge loops, last pair, non-OK codes."""
import glob, os, re
ROOT = "/home/ahzf/everest/run/26101-d20iso2"
LOOPS = ("CurrentDemandReq", "ChargingStatusReq", "DC_ChargeLoopReq", "AC_ChargeLoopReq")
for arm in sorted(os.listdir(ROOT)):
    for log in sorted(glob.glob(f"{ROOT}/{arm}/our-evcc-*.log")):
        s = re.search(r"our-evcc-(\d+)", log).group(1)
        text = open(log, errors="replace").read()
        verdict = "PASS" if re.search(r"^\s*Passed OurEvcc", text, re.M) else \
                  "FAIL" if re.search(r"^\s*Failed OurEvcc", text, re.M) else "??"
        rows = []
        for fm in glob.glob(f"{ROOT}/{arm}/rec-{s}/*.flow.md"):
            for line in open(fm, errors="replace"):
                m = re.match(r"\|\s*\d+\s*\|\s*(\S+)\s*\|\s*(\S*)\s*\|\s*(\S*)\s*\|", line)
                if m:
                    rows.append(m.groups())
        bad = sorted({f"{b}={c}" for _, b, c in rows if c and not c.startswith("OK")})
        last = f"{rows[-1][0]}/{rows[-1][2]}" if rows else "-"
        loops = sum(r[0].startswith(LOOPS) for r in rows)
        err = ""
        if verdict != "PASS":
            m = re.search(r"Error Message:\s*\n\s*(.{0,160})", text)
            err = m.group(1).strip() if m else ""
        print(f"{arm:16} s{s} {verdict:4} {len(rows):4} pairs {loops:4} loops  last {last:34} {', '.join(bad)} {err}".rstrip())
