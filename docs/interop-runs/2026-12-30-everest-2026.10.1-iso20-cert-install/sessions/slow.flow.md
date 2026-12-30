# Session flow

125 request frame(s), 125 response frame(s).

No timings: the recorder keeps two octet streams and no clock, so the order within
each direction is real and the pairing below is by position.

| # | EV → station | station → EV | code |
|---|---|---|---|
| 0 | SupportedAppProtocolReq | SupportedAppProtocolRes | OK_SuccessfulNegotiation |
| 1 | SessionSetupReq | SessionSetupRes | OK_NewSessionEstablished |
| 2 | AuthorizationSetupReq | AuthorizationSetupRes | OK |
| 3 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 4 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 5 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 6 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 7 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 8 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 9 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 10 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 11 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 12 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 13 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 14 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 15 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 16 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 17 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 18 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 19 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 20 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 21 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 22 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 23 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 24 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 25 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 26 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 27 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 28 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 29 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 30 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 31 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 32 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 33 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 34 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 35 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 36 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 37 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 38 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 39 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 40 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 41 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 42 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 43 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 44 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 45 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 46 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 47 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 48 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 49 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 50 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 51 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 52 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 53 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 54 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 55 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 56 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 57 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 58 | CertificateInstallationReq | CertificateInstallationRes | OK |
| 59 | AuthorizationReq | AuthorizationRes | OK |
| 60 | AuthorizationReq | AuthorizationRes | OK |
| 61 | AuthorizationReq | AuthorizationRes | OK |
| 62 | AuthorizationReq | AuthorizationRes | OK |
| 63 | AuthorizationReq | AuthorizationRes | OK |
| 64 | AuthorizationReq | AuthorizationRes | OK |
| 65 | AuthorizationReq | AuthorizationRes | OK |
| 66 | ServiceDiscoveryReq | ServiceDiscoveryRes | OK |
| 67 | ServiceDetailReq | ServiceDetailRes | OK |
| 68 | ServiceSelectionReq | ServiceSelectionRes | OK |
| 69 | DC_ChargeParameterDiscoveryReq | DC_ChargeParameterDiscoveryRes | OK |
| 70 | ScheduleExchangeReq | ScheduleExchangeRes | OK |
| 71 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 72 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 73 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 74 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 75 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 76 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 77 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 78 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 79 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 80 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 81 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 82 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 83 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 84 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 85 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 86 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 87 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 88 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 89 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 90 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 91 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 92 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 93 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 94 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 95 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 96 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 97 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 98 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 99 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 100 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 101 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 102 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 103 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 104 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 105 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 106 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 107 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 108 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 109 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 110 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 111 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 112 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 113 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 114 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 115 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 116 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 117 | DC_PreChargeReq | DC_PreChargeRes | OK |
| 118 | PowerDeliveryReq | PowerDeliveryRes | OK_PowerToleranceConfirmed |
| 119 | DC_ChargeLoopReq | DC_ChargeLoopRes | OK |
| 120 | DC_ChargeLoopReq | DC_ChargeLoopRes | OK |
| 121 | DC_ChargeLoopReq | DC_ChargeLoopRes | OK |
| 122 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 123 | DC_WeldingDetectionReq | DC_WeldingDetectionRes | OK |
| 124 | SessionStopReq | SessionStopRes | OK |

## Response codes other than OK

- `[118] PowerDeliveryRes` → **OK_PowerToleranceConfirmed**
