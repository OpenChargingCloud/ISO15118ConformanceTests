# Session flow

4 request frame(s), 4 response frame(s).

No timings: the recorder keeps two octet streams and no clock, so the order within
each direction is real and the pairing below is by position.

| # | EV → station | station → EV | code |
|---|---|---|---|
| 0 | SupportedAppProtocolReq | SupportedAppProtocolRes | OK_SuccessfulNegotiation |
| 1 | SessionSetupReq | SessionSetupRes | OK_NewSessionEstablished |
| 2 | AuthorizationSetupReq | AuthorizationSetupRes | OK |
| 3 | CertificateInstallationReq | CertificateInstallationRes | FAILED_SignatureError |

## Response codes other than OK

- `[3] CertificateInstallationRes` → **FAILED_SignatureError**
