# Session flow

88 request frame(s), 88 response frame(s).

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
| 8 | ChargeParameterDiscoveryReq | ChargeParameterDiscoveryRes | OK |
| 9 | CableCheckReq | CableCheckRes | OK |
| 10 | PreChargeReq | PreChargeRes | OK |
| 11 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 12 | CurrentDemandReq | CurrentDemandRes | OK |
| 13 | MeteringReceiptReq | MeteringReceiptRes | OK |
| 14 | CurrentDemandReq | CurrentDemandRes | OK |
| 15 | CurrentDemandReq | CurrentDemandRes | OK |
| 16 | CurrentDemandReq | CurrentDemandRes | OK |
| 17 | CurrentDemandReq | CurrentDemandRes | OK |
| 18 | CurrentDemandReq | CurrentDemandRes | OK |
| 19 | CurrentDemandReq | CurrentDemandRes | OK |
| 20 | CurrentDemandReq | CurrentDemandRes | OK |
| 21 | CurrentDemandReq | CurrentDemandRes | OK |
| 22 | CurrentDemandReq | CurrentDemandRes | OK |
| 23 | CurrentDemandReq | CurrentDemandRes | OK |
| 24 | CurrentDemandReq | CurrentDemandRes | OK |
| 25 | CurrentDemandReq | CurrentDemandRes | OK |
| 26 | CurrentDemandReq | CurrentDemandRes | OK |
| 27 | CurrentDemandReq | CurrentDemandRes | OK |
| 28 | CurrentDemandReq | CurrentDemandRes | OK |
| 29 | CurrentDemandReq | CurrentDemandRes | OK |
| 30 | CurrentDemandReq | CurrentDemandRes | OK |
| 31 | CurrentDemandReq | CurrentDemandRes | OK |
| 32 | CurrentDemandReq | CurrentDemandRes | OK |
| 33 | CurrentDemandReq | CurrentDemandRes | OK |
| 34 | CurrentDemandReq | CurrentDemandRes | OK |
| 35 | CurrentDemandReq | CurrentDemandRes | OK |
| 36 | CurrentDemandReq | CurrentDemandRes | OK |
| 37 | CurrentDemandReq | CurrentDemandRes | OK |
| 38 | CurrentDemandReq | CurrentDemandRes | OK |
| 39 | CurrentDemandReq | CurrentDemandRes | OK |
| 40 | CurrentDemandReq | CurrentDemandRes | OK |
| 41 | CurrentDemandReq | CurrentDemandRes | OK |
| 42 | CurrentDemandReq | CurrentDemandRes | OK |
| 43 | CurrentDemandReq | CurrentDemandRes | OK |
| 44 | CurrentDemandReq | CurrentDemandRes | OK |
| 45 | CurrentDemandReq | CurrentDemandRes | OK |
| 46 | CurrentDemandReq | CurrentDemandRes | OK |
| 47 | CurrentDemandReq | CurrentDemandRes | OK |
| 48 | CurrentDemandReq | CurrentDemandRes | OK |
| 49 | CurrentDemandReq | CurrentDemandRes | OK |
| 50 | CurrentDemandReq | CurrentDemandRes | OK |
| 51 | CurrentDemandReq | CurrentDemandRes | OK |
| 52 | CurrentDemandReq | CurrentDemandRes | OK |
| 53 | CurrentDemandReq | CurrentDemandRes | OK |
| 54 | CurrentDemandReq | CurrentDemandRes | OK |
| 55 | CurrentDemandReq | CurrentDemandRes | OK |
| 56 | CurrentDemandReq | CurrentDemandRes | OK |
| 57 | CurrentDemandReq | CurrentDemandRes | OK |
| 58 | CurrentDemandReq | CurrentDemandRes | OK |
| 59 | CurrentDemandReq | CurrentDemandRes | OK |
| 60 | CurrentDemandReq | CurrentDemandRes | OK |
| 61 | CurrentDemandReq | CurrentDemandRes | OK |
| 62 | CurrentDemandReq | CurrentDemandRes | OK |
| 63 | CurrentDemandReq | CurrentDemandRes | OK |
| 64 | CurrentDemandReq | CurrentDemandRes | OK |
| 65 | CurrentDemandReq | CurrentDemandRes | OK |
| 66 | CurrentDemandReq | CurrentDemandRes | OK |
| 67 | CurrentDemandReq | CurrentDemandRes | OK |
| 68 | CurrentDemandReq | CurrentDemandRes | OK |
| 69 | CurrentDemandReq | CurrentDemandRes | OK |
| 70 | CurrentDemandReq | CurrentDemandRes | OK |
| 71 | CurrentDemandReq | CurrentDemandRes | OK |
| 72 | CurrentDemandReq | CurrentDemandRes | OK |
| 73 | CurrentDemandReq | CurrentDemandRes | OK |
| 74 | CurrentDemandReq | CurrentDemandRes | OK |
| 75 | CurrentDemandReq | CurrentDemandRes | OK |
| 76 | CurrentDemandReq | CurrentDemandRes | OK |
| 77 | CurrentDemandReq | CurrentDemandRes | OK |
| 78 | CurrentDemandReq | CurrentDemandRes | OK |
| 79 | CurrentDemandReq | CurrentDemandRes | OK |
| 80 | CurrentDemandReq | CurrentDemandRes | OK |
| 81 | CurrentDemandReq | CurrentDemandRes | OK |
| 82 | CurrentDemandReq | CurrentDemandRes | OK |
| 83 | CurrentDemandReq | CurrentDemandRes | OK |
| 84 | CurrentDemandReq | CurrentDemandRes | OK |
| 85 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 86 | WeldingDetectionReq | WeldingDetectionRes | OK |
| 87 | SessionStopReq | SessionStopRes | OK |
