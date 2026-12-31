# Session flow

60 request frame(s), 60 response frame(s).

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
| 6 | PaymentDetailsReq | PaymentDetailsRes | OK |
| 7 | AuthorizationReq | AuthorizationRes | OK |
| 8 | AuthorizationReq | AuthorizationRes | OK |
| 9 | AuthorizationReq | AuthorizationRes | OK |
| 10 | AuthorizationReq | AuthorizationRes | OK |
| 11 | ChargeParameterDiscoveryReq | ChargeParameterDiscoveryRes | OK |
| 12 | CableCheckReq | CableCheckRes | OK |
| 13 | CableCheckReq | CableCheckRes | OK |
| 14 | CableCheckReq | CableCheckRes | OK |
| 15 | CableCheckReq | CableCheckRes | OK |
| 16 | CableCheckReq | CableCheckRes | OK |
| 17 | CableCheckReq | CableCheckRes | OK |
| 18 | CableCheckReq | CableCheckRes | OK |
| 19 | CableCheckReq | CableCheckRes | OK |
| 20 | CableCheckReq | CableCheckRes | OK |
| 21 | CableCheckReq | CableCheckRes | OK |
| 22 | CableCheckReq | CableCheckRes | OK |
| 23 | CableCheckReq | CableCheckRes | OK |
| 24 | CableCheckReq | CableCheckRes | OK |
| 25 | CableCheckReq | CableCheckRes | OK |
| 26 | CableCheckReq | CableCheckRes | OK |
| 27 | CableCheckReq | CableCheckRes | OK |
| 28 | CableCheckReq | CableCheckRes | OK |
| 29 | CableCheckReq | CableCheckRes | OK |
| 30 | CableCheckReq | CableCheckRes | OK |
| 31 | CableCheckReq | CableCheckRes | OK |
| 32 | CableCheckReq | CableCheckRes | OK |
| 33 | CableCheckReq | CableCheckRes | OK |
| 34 | CableCheckReq | CableCheckRes | OK |
| 35 | CableCheckReq | CableCheckRes | OK |
| 36 | CableCheckReq | CableCheckRes | OK |
| 37 | CableCheckReq | CableCheckRes | OK |
| 38 | CableCheckReq | CableCheckRes | OK |
| 39 | CableCheckReq | CableCheckRes | OK |
| 40 | CableCheckReq | CableCheckRes | OK |
| 41 | CableCheckReq | CableCheckRes | OK |
| 42 | CableCheckReq | CableCheckRes | OK |
| 43 | CableCheckReq | CableCheckRes | OK |
| 44 | CableCheckReq | CableCheckRes | OK |
| 45 | CableCheckReq | CableCheckRes | OK |
| 46 | CableCheckReq | CableCheckRes | OK |
| 47 | CableCheckReq | CableCheckRes | OK |
| 48 | CableCheckReq | CableCheckRes | OK |
| 49 | CableCheckReq | CableCheckRes | OK |
| 50 | CableCheckReq | CableCheckRes | OK |
| 51 | CableCheckReq | CableCheckRes | OK |
| 52 | PreChargeReq | PreChargeRes | OK |
| 53 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 54 | CurrentDemandReq | CurrentDemandRes | OK |
| 55 | CurrentDemandReq | CurrentDemandRes | OK |
| 56 | CurrentDemandReq | CurrentDemandRes | OK |
| 57 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 58 | WeldingDetectionReq | WeldingDetectionRes | OK |
| 59 | SessionStopReq | SessionStopRes | OK |
