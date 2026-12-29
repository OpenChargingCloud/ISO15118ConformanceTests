#include <cbv2g/common/exi_bitstream.h>
#include <cbv2g/iso_20/iso20_AC_DER_IEC_Datatypes.h>
#include <cbv2g/iso_20/iso20_AC_DER_IEC_Decoder.h>
#include <cbv2g/iso_20/iso20_AC_DER_IEC_Encoder.h>
#include <stdio.h>
#include <stdlib.h>
#include <string.h>
static struct iso20_ac_der_iec_exiDocument d, e;
int main(int c, char** v) {
  static uint8_t in[2048], out[2048]; size_t n = strlen(v[1]) / 2;
  for (size_t i = 0; i < n; i++) { unsigned x; sscanf(v[1] + 2 * i, "%2x", &x); in[i] = x; }
  exi_bitstream_t s; exi_bitstream_init(&s, in, n, 0, NULL);
  int rc = decode_iso20_ac_der_iec_exiDocument(&s, &d);
  printf("decode rc %d\n", rc);
  if (rc) return 1;
#define Q d.AC_ChargeParameterDiscoveryReq.DER_AC_CPDReqEnergyTransferMode
  printf("req used %d, DER member used %d\n", d.AC_ChargeParameterDiscoveryReq_isUsed, d.AC_ChargeParameterDiscoveryReq.DER_AC_CPDReqEnergyTransferMode_isUsed);
  printf("max charge %d, min charge %d, processing %d, max discharge %d, min discharge %d, total discharge %d (used %d)\n",
    Q.EVMaximumChargePower.Value, Q.EVMinimumChargePower.Value, Q.EVProcessing, Q.EVMaximumDischargePower.Value,
    Q.EVMinimumDischargePower.Value, Q.EVSessionTotalDischargeEnergyAvailable.Value, Q.EVSessionTotalDischargeEnergyAvailable_isUsed);
  exi_bitstream_t o; exi_bitstream_init(&o, out, sizeof out, 0, NULL);
  rc = encode_iso20_ac_der_iec_exiDocument(&o, &d);
  size_t m = exi_bitstream_get_length(&o);
  printf("encode rc %d, %zu bytes: ", rc, m); for (size_t i = 0; i < m; i++) printf("%02X", out[i]);
  printf("\nbyte-identical: %s\n", m == n && !memcmp(in, out, n) ? "yes" : "NO");
  return 0;
}
