#!/usr/bin/env python3
"""Derive the arm configs from the committed 2026.10.0 forward configs: the EvseV2G charger block is
replaced by Evse15118D20 with ISO 15118-2 switched on, and nothing else changes.

  make-configs.py <docs/interop-runs> <out dir>
"""
import re, sys
from pathlib import Path

runs, out = Path(sys.argv[1]), Path(sys.argv[2])
out.mkdir(parents=True, exist_ok=True)
FWD = runs / "2026-11-26-everest-2026.10.0-forward/configs"
PNC = runs / "2026-11-27-everest-2026.10.0-iso2-pnc/configs"
BLOCK = re.compile(r"^  iso15118_charger:\n(?:(?:    .*)?\n)+?(?=  \S)", re.M)


def d20(iso2=True, iso20=False, tls="ACCEPT_CLIENT_OFFER", **extra):
    cfg = {"device": "eth0", "tls_negotiation_strategy": tls, "enforce_tls_1_3": "false",
           "supported_ISO15118_2": str(iso2).lower(), "supported_ISO15118_20": str(iso20).lower(),
           "supported_DIN70121": "false", **extra}
    if iso20:  # off by default in the module, and our -20 car charges Scheduled
        cfg |= {"supported_scheduled_mode": "true", "supported_dynamic_mode": "true"}
    body = "".join(f"      {k}: {v}\n" for k, v in cfg.items())
    return ("  iso15118_charger:\n    module: Evse15118D20\n    config_module:\n" + body +
            "    connections:\n      security:\n      - module_id: evse_security\n        implementation_id: main\n")


def write(name, src, block, *subs):
    text = src.read_text(encoding="utf-8")
    if block:
        text, n = BLOCK.subn(block, text)
        assert n == 1, (name, n)
    for old, new in subs:
        assert text.count(old) == 1, (name, old, text.count(old))
        text = text.replace(old, new)
    (out / name).write_text(f"# 2026-12-29, everest 2026.10.1: derived from {src.name} by make-configs.py.\n" + text,
                            encoding="utf-8", newline="\n")


AC, DC, HOP = FWD / "config-ac2-fwd2610.yaml", FWD / "config-dc2-fwd2610.yaml", PNC / "config-dc2-pnc-hop-fwd2610.yaml"
REJECT = ("validation_result: Accepted", "validation_result: Invalid")
RECEIPT = ("      charge_mode: DC\n", "      charge_mode: DC\n      ev_receipt_required: true\n")

write("ac2-d20.yaml", AC, d20())
write("dc2-d20.yaml", DC, d20())
write("dc2-d20-tlsonly.yaml", DC, d20(tls="ENFORCE_TLS"))
write("dc-d20-both.yaml", DC, d20(iso20=True))
write("dc2-d20-reject.yaml", DC, d20(auth_timeout_eim=30), REJECT)
write("dc20-d20-reject.yaml", DC, d20(iso2=False, iso20=True, auth_timeout_eim=30), REJECT)
write("dc2-pnc-d20.yaml", HOP, d20())
write("dc2-pnc-d20-receipt.yaml", HOP, d20(), RECEIPT)
# control arms: the deprecated module on the same 2026.10.1 build
write("ac2-v2g.yaml", AC, None)
write("dc2-v2g.yaml", DC, None)
write("dc2-pnc-v2g.yaml", HOP, None)
write("dc2-pnc-v2g-receipt.yaml", HOP, None, RECEIPT)
print("\n".join(sorted(p.name for p in out.glob("*.yaml"))))
