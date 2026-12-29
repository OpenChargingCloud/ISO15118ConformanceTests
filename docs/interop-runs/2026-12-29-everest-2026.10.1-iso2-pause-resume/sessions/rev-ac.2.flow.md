# Session flow

83 request frame(s), 83 response frame(s).

No timings: the recorder keeps two octet streams and no clock, so the order within
each direction is real and the pairing below is by position.

| # | EV → station | station → EV | code |
|---|---|---|---|
| 0 | SupportedAppProtocolReq | SupportedAppProtocolRes | OK_SuccessfulNegotiation |
| 1 | SessionSetupReq | SessionSetupRes | OK_OldSessionJoined |
| 2 | ServiceDiscoveryReq | ServiceDiscoveryRes | OK |
| 3 | PaymentServiceSelectionReq | PaymentServiceSelectionRes | OK |
| 4 | AuthorizationReq | AuthorizationRes | OK |
| 5 | ChargeParameterDiscoveryReq | ChargeParameterDiscoveryRes | OK |
| 6 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 7 | ChargingStatusReq | ChargingStatusRes | OK |
| 8 | ChargingStatusReq | ChargingStatusRes | OK |
| 9 | ChargingStatusReq | ChargingStatusRes | OK |
| 10 | ChargingStatusReq | ChargingStatusRes | OK |
| 11 | ChargingStatusReq | ChargingStatusRes | OK |
| 12 | ChargingStatusReq | ChargingStatusRes | OK |
| 13 | ChargingStatusReq | ChargingStatusRes | OK |
| 14 | ChargingStatusReq | ChargingStatusRes | OK |
| 15 | ChargingStatusReq | ChargingStatusRes | OK |
| 16 | ChargingStatusReq | ChargingStatusRes | OK |
| 17 | ChargingStatusReq | ChargingStatusRes | OK |
| 18 | ChargingStatusReq | ChargingStatusRes | OK |
| 19 | ChargingStatusReq | ChargingStatusRes | OK |
| 20 | ChargingStatusReq | ChargingStatusRes | OK |
| 21 | ChargingStatusReq | ChargingStatusRes | OK |
| 22 | ChargingStatusReq | ChargingStatusRes | OK |
| 23 | ChargingStatusReq | ChargingStatusRes | OK |
| 24 | ChargingStatusReq | ChargingStatusRes | OK |
| 25 | ChargingStatusReq | ChargingStatusRes | OK |
| 26 | ChargingStatusReq | ChargingStatusRes | OK |
| 27 | ChargingStatusReq | ChargingStatusRes | OK |
| 28 | ChargingStatusReq | ChargingStatusRes | OK |
| 29 | ChargingStatusReq | ChargingStatusRes | OK |
| 30 | ChargingStatusReq | ChargingStatusRes | OK |
| 31 | ChargingStatusReq | ChargingStatusRes | OK |
| 32 | ChargingStatusReq | ChargingStatusRes | OK |
| 33 | ChargingStatusReq | ChargingStatusRes | OK |
| 34 | ChargingStatusReq | ChargingStatusRes | OK |
| 35 | ChargingStatusReq | ChargingStatusRes | OK |
| 36 | ChargingStatusReq | ChargingStatusRes | OK |
| 37 | ChargingStatusReq | ChargingStatusRes | OK |
| 38 | ChargingStatusReq | ChargingStatusRes | OK |
| 39 | ChargingStatusReq | ChargingStatusRes | OK |
| 40 | ChargingStatusReq | ChargingStatusRes | OK |
| 41 | ChargingStatusReq | ChargingStatusRes | OK |
| 42 | ChargingStatusReq | ChargingStatusRes | OK |
| 43 | ChargingStatusReq | ChargingStatusRes | OK |
| 44 | ChargingStatusReq | ChargingStatusRes | OK |
| 45 | ChargingStatusReq | ChargingStatusRes | OK |
| 46 | ChargingStatusReq | ChargingStatusRes | OK |
| 47 | ChargingStatusReq | ChargingStatusRes | OK |
| 48 | ChargingStatusReq | ChargingStatusRes | OK |
| 49 | ChargingStatusReq | ChargingStatusRes | OK |
| 50 | ChargingStatusReq | ChargingStatusRes | OK |
| 51 | ChargingStatusReq | ChargingStatusRes | OK |
| 52 | ChargingStatusReq | ChargingStatusRes | OK |
| 53 | ChargingStatusReq | ChargingStatusRes | OK |
| 54 | ChargingStatusReq | ChargingStatusRes | OK |
| 55 | ChargingStatusReq | ChargingStatusRes | OK |
| 56 | ChargingStatusReq | ChargingStatusRes | OK |
| 57 | ChargingStatusReq | ChargingStatusRes | OK |
| 58 | ChargingStatusReq | ChargingStatusRes | OK |
| 59 | ChargingStatusReq | ChargingStatusRes | OK |
| 60 | ChargingStatusReq | ChargingStatusRes | OK |
| 61 | ChargingStatusReq | ChargingStatusRes | OK |
| 62 | ChargingStatusReq | ChargingStatusRes | OK |
| 63 | ChargingStatusReq | ChargingStatusRes | OK |
| 64 | ChargingStatusReq | ChargingStatusRes | OK |
| 65 | ChargingStatusReq | ChargingStatusRes | OK |
| 66 | ChargingStatusReq | ChargingStatusRes | OK |
| 67 | ChargingStatusReq | ChargingStatusRes | OK |
| 68 | ChargingStatusReq | ChargingStatusRes | OK |
| 69 | ChargingStatusReq | ChargingStatusRes | OK |
| 70 | ChargingStatusReq | ChargingStatusRes | OK |
| 71 | ChargingStatusReq | ChargingStatusRes | OK |
| 72 | ChargingStatusReq | ChargingStatusRes | OK |
| 73 | ChargingStatusReq | ChargingStatusRes | OK |
| 74 | ChargingStatusReq | ChargingStatusRes | OK |
| 75 | ChargingStatusReq | ChargingStatusRes | OK |
| 76 | ChargingStatusReq | ChargingStatusRes | OK |
| 77 | ChargingStatusReq | ChargingStatusRes | OK |
| 78 | ChargingStatusReq | ChargingStatusRes | OK |
| 79 | ChargingStatusReq | ChargingStatusRes | OK |
| 80 | ChargingStatusReq | ChargingStatusRes | OK |
| 81 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 82 | SessionStopReq | SessionStopRes | OK |
