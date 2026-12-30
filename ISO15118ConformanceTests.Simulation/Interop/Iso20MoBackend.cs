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

using cloud.charging.open.protocols.ISO15118.EXI.Dispatch;
using cloud.charging.open.protocols.ISO15118.Session;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso20;
using cloud.charging.open.protocols.ISO15118_20.CommonMessages;
using cloud.charging.open.protocols.ISO15118_20.CommonMessages.Generated;

namespace ISO15118ConformanceTests.Simulation.Interop;

/// <summary>
/// The ISO 15118-20 half of <see cref="Iso2MoBackend"/>: issues a contract for the
/// <c>CertificateInstallationReq</c> a station forwarded.
/// </summary>
/// <remarks>
/// As in -2, our own station is the issuer, driven to the phase in which the request is expected. What
/// differs is how the station waits: in -20 it answers every request with <c>EVSEProcessing = Ongoing</c>
/// until the backend has delivered (<c>[V2G20-1972]</c>), and the car asks again (<c>[V2G20-1578]</c>).
/// </remarks>
internal static class Iso20MoBackend
{

    /// <summary>Issues the contract and returns the encoded answer with a one-line description.</summary>
    public static (Byte[] Exi, String Description) Answer(Byte[] requestExi)
    {

        var request   = CommonMessagesCodec.DecodeAny(requestExi, out _) as CertificateInstallationReq
                            ?? throw new InvalidOperationException(
                                   "the station forwarded something other than a -20 CertificateInstallationReq.");

        // The station checks that the answer is for its own session, so it has to carry that id.
        var sessionId = request.Header.SessionID;
        var secc      = new Secc20Dc(TimeSpan.FromSeconds(60), TimeProvider.System) { FixedSessionId = sessionId };

        MessageHeaderType Header() => new(sessionId, SeccTime.Microseconds(DateTimeOffset.UtcNow), null);

        secc.Handle(MessageSet.Iso20CommonMessages, new SessionSetupReq(Header(), "EVCC01"));
        secc.Handle(MessageSet.Iso20CommonMessages, new AuthorizationSetupReq(Header()));

        // As it arrived, header and all: the car's signature is in the header.
        var response = secc.Handle(MessageSet.Iso20CommonMessages, request).Response as CertificateInstallationRes
                           ?? throw new InvalidOperationException("our own station did not answer the request.");

        var buffer = new Byte[16384];
        if (!response.TryEncode(buffer, out var length))
            throw new InvalidOperationException("the provisioning response did not encode.");

        var verdict = secc.CertInstall;

        return (buffer.AsSpan(0, length).ToArray(),
                $"issued a -20 contract to {verdict?.OemSubject ?? "?"}; "
              + $"the car's own signature {(verdict is { DigestOk: true, SignatureOk: true } ? "verified" : "did NOT verify")}, "
              + $"answer wrapped for its key: {(verdict?.EncryptedForOem == true ? "yes" : "NO")}; "
              + $"{length} EXI bytes back");

    }

}
