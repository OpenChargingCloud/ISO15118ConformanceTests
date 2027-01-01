/*
 * Copyright (c) 2021-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of ISO15118ConformanceTests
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

using System.Reflection;
using System.Security.Cryptography.X509Certificates;

using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;
using cloud.charging.open.protocols.ISO15118_2;
using cloud.charging.open.protocols.ISO15118_2.Generated;

namespace cloud.charging.open.protocols.ISO15118.SECC;

/// <summary>
/// Our -2 station with the provisioning identity of Josev's PKI (<c>CPS_P12</c>) in place of the self-signed
/// one it makes up. Josev's car follows the chain to its V2G root, so with ours it would end there.
/// </summary>
/// <remarks>
/// The contract, the wrapped key and the signature are made by <see cref="Secc2"/> itself, which is the point
/// of the run: its private key and certificate are set through reflection, and <c>IssueContract</c> is its own.
/// Only the Sub-CAs are added to the answer afterwards. The signature does not cover them.
/// <c>SIGN=older</c> signs once more as the station did until 2026-12-28, over the grammar of the message set.
/// </remarks>
internal sealed class JosevSecc2(PowerMode mode, TimeSpan timeout, TimeProvider clock) : Secc2(mode, timeout, clock)
{

    protected override (CertificateInstallationResType Response, SignatureType Signature) IssueContract(
        CertificateInstallationReqType request, X509Certificate2? receiverCertificate)
    {

        var identity = X509CertificateLoader.LoadPkcs12CollectionFromFile(Environment.GetEnvironmentVariable("CPS_P12")!, "12345");
        var leaf     = identity.Single(certificate => certificate.HasPrivateKey);
        var key      = leaf.GetECDsaPrivateKey()!;

        Set("_provisioningKey",  key);
        Set("_provisioningCert", leaf);

        var (response, signature) = base.IssueContract(request, receiverCertificate);

        response = response with
        {
            SAProvisioningCertificateChain = new CertificateChainType(
                Id: null, leaf.RawData,
                new SubCertificatesType(identity.Where(certificate => !certificate.HasPrivateKey)
                                                .Select(certificate => certificate.RawData).ToArray()))
        };

        var older = Environment.GetEnvironmentVariable("SIGN") == "older";
        if (older)
            signature = V2GSignature.BuildSignature(signature.SignedInfo, V2GSignature.Sign(signature.SignedInfo, key));

        Console.WriteLine($"-2 CertificateInstallation: {CertInstall!.ReceiverSubject}, its signature {(CertInstall.SignatureOk ? "OK" : "FAIL")}; " +
                          $"answered with {response.EMAID.Value}, signed in the {(older ? "older form" : "form of the standard")}.");

        return (response, signature);

    }

    private void Set(string field, object value)
        => typeof(Secc2).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)!.SetValue(this, value);

}
