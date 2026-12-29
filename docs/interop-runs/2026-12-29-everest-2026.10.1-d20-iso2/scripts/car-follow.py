#!/usr/bin/env python3
"""Move the SIL car's control pilot the way an ISO 15118-2 car would, cued by the station's session log.

  car-follow.py <their-side.log> ac|dc

DC: state C once ChargeParameterDiscoveryRes is out ([V2G2-916]..[V2G2-918] want it for CableCheck).
AC: state C at the PowerDeliveryReq that starts the charge.
    EvseV2G logs a request only together with its response, so the station's own request for the
    contactor, which it logs at once, is a second cue for the same moment.
Both: state B again at the PowerDeliveryRes that follows a charge loop (stop or DC renegotiation).
"""
import os, re, subprocess, sys, time

log, mode = sys.argv[1], sys.argv[2]
TOPIC = "everest_external/nodered/1/carsim/cmd/modify_charging_session"
state, looped = "B", False
stay = os.environ.get("RENEG_CP") == "stay"  # hold state C through the first stop of the loop


def cp(new, why):
    global state
    if state == new:
        return
    state = new
    subprocess.run(["mosquitto_pub", "-t", TOPIC, "-m",
                    "draw_power_fixed 0,0;sleep 600" if new == "C" else "pause;sleep 600"], check=False)
    print(f"{time.strftime('%H:%M:%S')} -> CP {new}  ({why})", flush=True)


with open(log, errors="replace") as f:
    f.seek(0, 2)
    buf = ""
    while True:
        chunk = f.readline()
        if not chunk:
            time.sleep(0.01)
            continue
        buf += chunk
        if not buf.endswith("\n"):
            continue
        line, buf = re.sub(r"\x1b\[[0-9;]*m", "", buf), ""
        if mode == "ac" and "AC HLC Close contactor" in line and not looped:
            cp("C", "AC HLC Close contactor")
        if "ISO V2G " not in line:
            continue
        msg = line.split("ISO V2G ", 1)[1].split()[0]
        if msg in ("CurrentDemandReq", "ChargingStatusReq", "DcChargeLoopReq", "AcChargeLoopReq", "DC_ChargeLoopReq", "AC_ChargeLoopReq"):
            looped = True
        elif mode == "dc" and "ChargeParameterDiscoveryRes" in msg:
            looped = False
            cp("C", msg)
        elif mode == "ac" and msg == "PowerDeliveryReq" and not looped:
            cp("C", msg)
        elif msg == "PowerDeliveryRes" and looped:
            looped = False
            if stay:
                stay = False
                print(f"{time.strftime('%H:%M:%S')} -> CP stays C  ({msg}, renegotiation)", flush=True)
                continue
            cp("B", msg)
