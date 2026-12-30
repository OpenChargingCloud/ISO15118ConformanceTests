# Session flow

90 request frame(s), 90 response frame(s).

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
| 12 | CertificateInstallationReq | CertificateInstallationRes | WARNING_NoCertificateAvailable |
| 13 | AuthorizationReq | AuthorizationRes | OK |
| 14 | AuthorizationReq | AuthorizationRes | OK |
| 15 | AuthorizationReq | AuthorizationRes | OK |
| 16 | AuthorizationReq | AuthorizationRes | OK |
| 17 | AuthorizationReq | AuthorizationRes | OK |
| 18 | AuthorizationReq | AuthorizationRes | OK |
| 19 | ServiceDiscoveryReq | ServiceDiscoveryRes | OK |
| 20 | ServiceDetailReq | ServiceDetailRes | OK |
| 21 | ServiceSelectionReq | ServiceSelectionRes | OK |
| 22 | DC_ChargeParameterDiscoveryReq | DC_ChargeParameterDiscoveryRes | OK |
| 23 | ScheduleExchangeReq | ScheduleExchangeRes | OK |
| 24 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 25 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 26 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 27 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 28 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 29 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 30 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 31 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 32 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 33 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 34 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 35 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 36 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 37 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 38 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 39 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 40 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 41 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 42 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 43 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 44 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 45 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 46 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 47 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 48 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 49 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 50 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 51 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 52 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 53 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 54 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 55 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 56 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 57 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 58 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 59 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 60 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 61 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 62 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 63 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 64 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 65 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 66 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 67 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 68 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 69 | DC_CableCheckReq | DC_CableCheckRes | OK |
| 70 | DC_CableCheckReq | DC_CableCheckRes | OK |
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
| 82 | DC_PreChargeReq | DC_PreChargeRes | OK |
| 83 | PowerDeliveryReq | PowerDeliveryRes | OK_PowerToleranceConfirmed |
| 84 | DC_ChargeLoopReq | DC_ChargeLoopRes | OK |
| 85 | DC_ChargeLoopReq | DC_ChargeLoopRes | OK |
| 86 | DC_ChargeLoopReq | DC_ChargeLoopRes | OK |
| 87 | PowerDeliveryReq | PowerDeliveryRes | OK |
| 88 | DC_WeldingDetectionReq | DC_WeldingDetectionRes | OK |
| 89 | SessionStopReq | SessionStopRes | OK |

## Response codes other than OK

- `[12] CertificateInstallationRes` → **WARNING_NoCertificateAvailable**
- `[83] PowerDeliveryRes` → **OK_PowerToleranceConfirmed**
