# Session flow

35 request frame(s), 35 response frame(s).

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
| 15 | PreChargeReq | PreChargeRes | OK |
| 16 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 17 | CurrentDemandReq | CurrentDemandRes | OK |
| 18 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 19 | ChargeParameterDiscoveryReq | ChargeParameterDiscoveryRes | OK |
| 20 | CableCheckReq | CableCheckRes | OK |
| 21 | CableCheckReq | CableCheckRes | OK |
| 22 | CableCheckReq | CableCheckRes | OK |
| 23 | CableCheckReq | CableCheckRes | OK |
| 24 | CableCheckReq | CableCheckRes | OK |
| 25 | CableCheckReq | CableCheckRes | OK |
| 26 | CableCheckReq | CableCheckRes | OK |
| 27 | CableCheckReq | CableCheckRes | OK |
| 28 | PreChargeReq | PreChargeRes | OK |
| 29 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 30 | CurrentDemandReq | CurrentDemandRes | OK |
| 31 | CurrentDemandReq | CurrentDemandRes | OK |
| 32 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 33 | WeldingDetectionReq | WeldingDetectionRes | OK |
| 34 | SessionStopReq | SessionStopRes | OK |
