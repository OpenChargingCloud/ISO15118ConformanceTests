/*
 * Copyright (c) 2021-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

using cloud.charging.open.protocols.ISO15118.Sap;
using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;
using cloud.charging.open.protocols.ISO15118.Transport;
using cloud.charging.open.protocols.ISO15118_2;
using cloud.charging.open.protocols.ISO15118_2.Generated;

using ISO15118ConformanceTests.Simulation.Timing;

using IPPort = org.GraphDefined.Vanaheimr.Hermod.IPPort;

namespace ISO15118ConformanceTests.Simulation.Interop;

/// <summary>
/// The -2 contract service of the interop runs, checked without a run: a station that asks it for the
/// contract, the way EVerest's does, and our car in front of that station.
/// </summary>
/// <remarks>
/// It drives a <see cref="Secc2"/> of ours to the point where a contract is issued. When that station
/// stopped issuing contracts to a car that pays externally (2026-12-31), the service broke, and no offline
/// test said so.
/// </remarks>
[TestFixture]
public class Iso2MoBackendTests
{

    private String directory = default!;

    [SetUp]
    public void MakeADirectory()
        => directory = Path.Combine(Path.GetTempPath(), $"v2g-mo-backend-{Guid.NewGuid():N}");

    [TearDown]
    public void RemoveIt()
    {
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    /// <summary>A station that has its contracts from the service behind <paramref name="exchange"/>.</summary>
    private sealed class RelayingStation(String exchange) : Secc2(PowerMode.Dc, TimeSpan.FromSeconds(60), TimeProvider.System)
    {

        public Int32 PresentedSubCertificates { get; private set; }

        public override V2G_Message Handle(V2G_Message request)
        {

            if (request.Body.BodyElement is PaymentDetailsReqType details)
                PresentedSubCertificates = details.ContractSignatureCertChain.SubCertificates?.Certificate.Count() ?? 0;

            var own = base.Handle(request);
            if (request.Body.BodyElement is not (CertificateInstallationReqType or CertificateUpdateReqType))
                return own;

            var buffer = new Byte[8192];
            Assert.That(Iso2Codec.TryEncode(request, buffer, out var length), Is.True);

            var requestPath = Path.Combine(exchange, Iso2MoBackend.RequestFile);
            File.WriteAllText(requestPath + ".tmp", Convert.ToBase64String(buffer.AsSpan(0, length)));
            File.Move(requestPath + ".tmp", requestPath);

            var responsePath = Path.Combine(exchange, Iso2MoBackend.ResponseFile);
            Assert.That(SpinWait.SpinUntil(() => File.Exists(responsePath), TimeSpan.FromSeconds(10)), Is.True,
                        "the contract service did not answer");

            return (V2G_Message) Iso2Codec.DecodeAny(Convert.FromBase64String(File.ReadAllText(responsePath)), out _);

        }

    }

    [Test]
    public async Task ACarPaysWithTheContractTheServiceIssued([Values] Boolean UnderAnOperatorsCA, [Values] Iso2CertificateAction Action)
    {

        using var caKey   = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var caRequest     = new CertificateRequest("CN=MO Sub-CA 2 (test)", caKey, HashAlgorithmName.SHA256);
        caRequest.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, critical: true));
        caRequest.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(caRequest.PublicKey, critical: false));
        using var ca      = caRequest.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));

        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var key     = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var opening = ECDiffieHellman.Create(key.ExportParameters(true));
        var renewal       = Action == Iso2CertificateAction.Update;
        using var own     = new CertificateRequest(renewal ? "CN=DEVANC00000009" : "CN=WMIV1234567890ABCDEX", key, HashAlgorithmName.SHA256).
                                CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));

        var service = Iso2MoBackend.RunOnceAsync(directory, timeout.Token, issuer: UnderAnOperatorsCA ? [ca] : null);
        // stands for TLS: -2 pays by contract over nothing else ([V2G2-632], [V2G2-633])
        var station = new RelayingStation(directory) { Transport = TransportSecurity.Tls12OrLower, OfferCertificateService = true };

        using var listener = new TcpV2GListener(new IPEndPoint(IPAddress.Loopback, 0));
        var running = Task.Run(async () => {
            using var stationEnd = await listener.AcceptAsync(timeout.Token);
            await station.RunAsync(stationEnd, timeout.Token);
        }, timeout.Token);

        using var vehicleEnd = await TcpV2GClient.ConnectAsync(
                                   IPAddress.Loopback.ToString(), IPPort.Parse(listener.LocalEndpoint.Port), ct: timeout.Token);
        var vehicle = new Evcc2(vehicleEnd, PowerMode.Dc, TimeProvider.System, new ImmediateAsyncDelay(), LoopbackTimeouts.PerMessage)
                      {
                          Transport          = TransportSecurity.Tls12OrLower,
                          CertInstallRequest = new Iso2CertInstallOptions(own.RawData, key, opening, Action, renewal ? "DEVANC00000009" : null)
                      };

        await vehicle.RunAsync(timeout.Token);
        await running;

        var issued = await service;

        using var contract = X509CertificateLoader.LoadCertificate(vehicle.InstalledContractCertificate!);

        Assert.Multiple(() => {
            Assert.That(contract.Issuer,                    Is.EqualTo(UnderAnOperatorsCA ? ca.Subject : contract.Subject));
            Assert.That(station.PresentedSubCertificates,   Is.EqualTo(UnderAnOperatorsCA ? 1 : 0), "and the car passes on what came with it");
            Assert.That(issued,                             Does.Contain("signature verified").And.Contain("wrapped for its key: yes"));
            Assert.That(vehicle.InstalledContractSignatureOk, Is.True);
            Assert.That(vehicle.InstalledEmaid,             Is.EqualTo(renewal ? "DEVANC00000009" : "DEVANC00000001"));
            Assert.That(vehicle.AuthorizationMode,          Is.EqualTo("pnc-signed"));
            Assert.That(station.PnCAuth?.SignatureOk,       Is.True, "signed with the key of the contract the service issued");
        });

        vehicle.InstalledContractKey!.Dispose();

    }

}
