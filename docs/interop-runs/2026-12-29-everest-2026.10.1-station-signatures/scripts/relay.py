"""Are the provisioning messages relayed unchanged?  relay.py <run root>"""
import base64, glob, re, sys

def frames(log, name):
    lines = open(log).read().splitlines()
    return [bytes.fromhex(lines[i + 1].strip()) for i, l in enumerate(lines) if re.match(r"\[\d+\] " + name, l)]

for arm, msg in (("install-d20", "CertificateInstallation"), ("update-d20", "CertificateUpdate"), ("install-v2g", "CertificateInstallation")):
    base = f"{sys.argv[1]}/{arm}"
    log = glob.glob(base + "/rec-1/*.frames.log")[0]
    for kind, file in (("Req", "request"), ("Res", "response")):
        ours = base64.b64decode(open(f"{base}/backend/{file}.b64").read())
        wire = frames(log, msg + kind)[0]
        body = wire[8:]
        same = body == ours
        tail = "" if same else f"; wire has {len(body) - len(ours):+d} bytes, extra {body[len(ours):].hex() if body.startswith(ours) else 'DIFFERENT'}"
        print(f"{arm:12} {kind}  backend {len(ours)}  wire {len(body)} (header says {int.from_bytes(wire[4:8], 'big')})  identical {same}{tail}")
    print("            PaymentServiceSelectionReq", frames(log, "PaymentServiceSelectionReq")[0][8:].hex())
