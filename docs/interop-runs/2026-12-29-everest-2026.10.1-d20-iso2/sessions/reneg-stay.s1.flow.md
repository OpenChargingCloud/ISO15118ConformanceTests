# Session flow

36 request frame(s), 36 response frame(s).

No timings: the recorder keeps two octet streams and no clock, so the order within
each direction is real and the pairing below is by position.

| # | EV → station | station → EV | code |
|---|---|---|---|
| 0 | SupportedAppProtocolReq | SupportedAppProtocolRes | OK_SuccessfulNegotiation |
| 1 | SessionSetupReq | SessionSetupRes | OK_NewSessionEstablished |
| 2 | ServiceDiscoveryReq | ServiceDiscoveryRes | OK |
| 3 | PaymentServiceSelectionReq | PaymentServiceSelectionRes | OK |
| 4 | AuthorizationReq | AuthorizationRes | OK |
| 5 | AuthorizationReq | AuthorizationRes | OK |
| 6 | ChargeParameterDiscoveryReq | ChargeParameterDiscoveryRes | OK |
| 7 | CableCheckReq | CableCheckRes | OK |
| 8 | CableCheckReq | CableCheckRes | OK |
| 9 | CableCheckReq | CableCheckRes | OK |
| 10 | CableCheckReq | CableCheckRes | OK |
| 11 | CableCheckReq | CableCheckRes | OK |
| 12 | CableCheckReq | CableCheckRes | OK |
| 13 | CableCheckReq | CableCheckRes | OK |
| 14 | CableCheckReq | CableCheckRes | OK |
| 15 | CableCheckReq | CableCheckRes | OK |
| 16 | CableCheckReq | CableCheckRes | OK |
| 17 | PreChargeReq | PreChargeRes | OK |
| 18 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 19 | CurrentDemandReq | CurrentDemandRes | OK |
| 20 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 21 | ChargeParameterDiscoveryReq | ChargeParameterDiscoveryRes | OK |
| 22 | CableCheckReq | CableCheckRes | OK |
| 23 | CableCheckReq | CableCheckRes | OK |
| 24 | CableCheckReq | CableCheckRes | OK |
| 25 | CableCheckReq | CableCheckRes | OK |
| 26 | CableCheckReq | CableCheckRes | OK |
| 27 | CableCheckReq | CableCheckRes | OK |
| 28 | CableCheckReq | CableCheckRes | OK |
| 29 | PreChargeReq | PreChargeRes | OK |
| 30 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 31 | CurrentDemandReq | CurrentDemandRes | OK |
| 32 | CurrentDemandReq | CurrentDemandRes | OK |
| 33 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 34 | WeldingDetectionReq | WeldingDetectionRes | OK |
| 35 | SessionStopReq | SessionStopRes | OK |
