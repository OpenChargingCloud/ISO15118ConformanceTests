# Session flow

6 request frame(s), 6 response frame(s).

No timings: the recorder keeps two octet streams and no clock, so the order within
each direction is real and the pairing below is by position.

| # | EV → station | station → EV | code |
|---|---|---|---|
| 0 | SupportedAppProtocolReq | SupportedAppProtocolRes | OK_SuccessfulNegotiation |
| 1 | SessionSetupReq | SessionSetupRes | OK_NewSessionEstablished |
| 2 | ServiceDiscoveryReq | ServiceDiscoveryRes | OK |
| 3 | PaymentServiceSelectionReq | PaymentServiceSelectionRes | OK |
| 4 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 5 | PaymentDetailsReq | PaymentDetailsRes | FAILED |

## Response codes other than OK

- `[5] PaymentDetailsRes` → **FAILED**
