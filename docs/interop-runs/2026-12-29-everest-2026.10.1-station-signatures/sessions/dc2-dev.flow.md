# Session flow

6 request frame(s), 6 response frame(s).

No timings: the recorder keeps two octet streams and no clock, so the order within
each direction is real and the pairing below is by position.

| # | EV → station | station → EV | code |
|---|---|---|---|
| 0 | SupportedAppProtocolReq | SupportedAppProtocolRes | OK_SuccessfulNegotiation |
| 1 | SessionSetupReq | SessionSetupRes | OK_NewSessionEstablished |
| 2 | ServiceDiscoveryReq | ServiceDiscoveryRes | OK |
| 3 | ServiceDetailReq | ServiceDetailRes | OK |
| 4 | PaymentServiceSelectionReq | PaymentServiceSelectionRes | OK |
| 5 | CertificateInstallationReq | CertificateInstallationRes | OK |
