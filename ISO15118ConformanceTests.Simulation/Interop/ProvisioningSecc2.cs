/*
 * Copyright (c) 2021-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP ISO/IEC 15118 <https://github.com/OpenChargingCloud/WWCP_ISO15118>
 *
 * Licensed under the Affero GPL license, Version 3.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.gnu.org/licenses/agpl.html
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;
using cloud.charging.open.protocols.ISO15118_2;
using cloud.charging.open.protocols.ISO15118_2.Generated;

namespace ISO15118ConformanceTests.Simulation.Interop;

/// <summary>
/// Our -2 station issuing contracts as a provisioning service of somebody else's PKI, for a car that follows
/// the signer's chain to its V2G root. <see cref="Secc2"/> alone signs with a certificate it makes up.
/// </summary>
/// <remarks>
/// The contract, the wrapped key and the four digests are <see cref="Secc2"/>'s own, and the signature is made
/// by the function it uses itself. Only the signing key is another one, and with it the
/// <c>SAProvisioningCertificateChain</c>, which the signature does not cover.
/// </remarks>
/// <param name="signer">The provisioning leaf with its key, and its Sub-CAs. Empty: the station's own identity.</param>
/// <param name="olderForm">Sign over the grammar of the message set, as our station did until 2026-12-28.</param>
internal sealed class ProvisioningSecc2(PowerMode mode, TimeSpan timeout, TimeProvider clock,
                                        X509Certificate2Collection signer, Boolean olderForm)
    : Secc2(mode, timeout, clock)
{

    protected override (CertificateInstallationResType Response, SignatureType Signature) IssueContract(
        CertificateInstallationReqType request, X509Certificate2? receiverCertificate)
    {

        var (response, signature) = base.IssueContract(request, receiverCertificate);

        var leaf = signer.FirstOrDefault(certificate => certificate.HasPrivateKey);
        if (leaf is not null)
        {

            using var key = leaf.GetECDsaPrivateKey()
                                ?? throw new InvalidOperationException("the provisioning key is not ECDSA.");

            response  = response with
                        {
                            SAProvisioningCertificateChain = new CertificateChainType(
                                Id: null, leaf.RawData,
                                new SubCertificatesType(signer.Where (certificate => !certificate.HasPrivateKey)
                                                              .Select(certificate => certificate.RawData).ToArray()))
                        };

            signature = olderForm
                            ? V2GSignature.BuildSignature(signature.SignedInfo, V2GSignature.Sign(signature.SignedInfo, key))
                            : XmlDsigInterop2.Sign(signature.SignedInfo, key);

        }

        TestContext.Out.WriteLine(
            $"Contract provisioning (inbound, -2): {CertInstall?.ReceiverSubject}, " +
            $"digest {(CertInstall?.DigestOk == true ? "OK" : "FAIL")}, " +
            $"signature {(CertInstall?.SignatureOk == true ? "OK" : "FAIL")}, grammar={CertInstall?.SignatureGrammar}; " +
            $"issued {response.EMAID.Value}, signed by {leaf?.Subject ?? "our own dev identity"} " +
            $"in the {(olderForm && leaf is not null ? "older form" : "form of the standard")}.");

        return (response, signature);

    }

}
