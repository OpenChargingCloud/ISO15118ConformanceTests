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

using NUnit.Framework;

using cloud.charging.open.protocols.ISO15118.Sap;
using cloud.charging.open.protocols.ISO15118.Session;
using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.Transport;

using ISO15118ConformanceTests.Simulation.Traces;

using IPPort = org.GraphDefined.Vanaheimr.Hermod.IPPort;

namespace ISO15118ConformanceTests.Simulation.Interop;

/// <summary>
/// The pause and resume knobs of the interop driver, offline: our car against our own station, through the
/// same calls the live fixtures make. The state machines have their own tests; this is about the values
/// getting from the driver to the wire, read back off the frames.
/// </summary>
[TestFixture]
public class Iso2PauseResumeTests
{

    [Test]
    public async Task APausedSession_IsRejoined_WithItsIdAndLessEnergy()
    {

        var first  = await RunAsync(pause: true,  resume: null, stationKeeps: null);
        var second = await RunAsync(pause: false, resume: (first.Station.SessionId!, 1000), stationKeeps: first.Station.PausedSession);

        Assert.Multiple(() =>
        {
            Assert.That(first.Station.PausedSession,  Is.Not.Null);
            Assert.That(first.Car.SessionSetupCode,   Is.EqualTo("OK_NewSessionEstablished"));
            Assert.That(first.Facts,                  Has.Member("SessionStopReq: Pause"));

            Assert.That(second.Car.SessionSetupCode,  Is.EqualTo("OK_OldSessionJoined"));
            Assert.That(second.Car.SessionId,         Is.EqualTo(first.Car.SessionId));
            Assert.That(second.Station.PausedSession, Is.Null);
            Assert.That(second.Facts,                 Has.Member($"SessionSetupReq: id {first.Car.SessionId}"));
            Assert.That(first.Facts,                  Has.Some.Contains("payment [Contract, ExternalPayment]"));
            Assert.That(second.Facts,                 Has.Some.Contains("payment [ExternalPayment]"));
            Assert.That(first.Facts,                  Has.Some.Contains("EAmount 22000 Wh"));
            Assert.That(second.Facts,                 Has.Some.Contains("EAmount 21000 Wh"));
        });

    }


    /// <summary>The control: the same request to a station that kept nothing. It completes too, which is why
    /// a live run has to report the code and the id.</summary>
    [Test]
    public async Task AForgottenSession_CompletesAsANewOne()
    {

        var asked   = Convert.FromHexString("0102030405060708");
        var session = await RunAsync(pause: false, resume: (asked, 0), stationKeeps: null);

        Assert.Multiple(() =>
        {
            Assert.That(session.Car.SessionSetupCode, Is.EqualTo("OK_NewSessionEstablished"));
            Assert.That(session.Car.SessionId,        Is.Not.EqualTo(Convert.ToHexString(asked)));
            Assert.That(session.Station.IsDone,       Is.True);
        });

    }


    [Test]
    public async Task AnIso20Session_RefusesBothKnobs()
    {

        Task Run(Boolean pause, (Byte[], Double)? resume)
            => InteropSession.RunEvccAsync(new MemoryStream(), ProtocolVariant.Iso15118_20, PowerMode.Dc,
                                           CancellationToken.None, pause: pause, resume: resume);

        await Assert.ThatAsync(() => Run(true,  null),             Throws.ArgumentException);
        await Assert.ThatAsync(() => Run(false, (new Byte[8], 0)), Throws.ArgumentException);

    }


    private static async Task<(InteropSession.EvccOutcome Car, InteropSession.SeccOutcome Station, IReadOnlyList<String> Facts)>

        RunAsync(Boolean pause, (Byte[], Double)? resume, ResumableSession? stationKeeps)

    {

        using var cts      = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        using var listener = new TcpV2GListener(new IPEndPoint(IPAddress.Loopback, 0));

        var station = Task.Run(async () =>
        {
            using var socket = await listener.AcceptAsync(cts.Token);
            await SapHandshake.RunSeccSideAsync(socket, ProtocolVariant.Iso15118_2, cts.Token, PowerMode.Ac);
            return await InteropSession.RunSeccAsync(socket, ProtocolVariant.Iso15118_2, PowerMode.Ac, cts.Token,
                                                     resume: stationKeeps,
                                                     // both options are on offer over TLS only ([V2G2-632])
                                                     transport: TransportSecurity.Tls12OrLower);
        }, cts.Token);

        using var car = await TcpV2GClient.ConnectAsync(IPAddress.Loopback.ToString(),
                                                        IPPort.Parse(listener.LocalEndpoint.Port), ct: cts.Token);
        var tap = new RecordingStream(car);

        await SapHandshake.RunEvccSideAsync(tap, ProtocolVariant.Iso15118_2, cts.Token, PowerMode.Ac);
        var outcome = await InteropSession.RunEvccAsync(tap, ProtocolVariant.Iso15118_2, PowerMode.Ac, cts.Token,
                                                        pause: pause, resume: resume);

        return (outcome, await station,
                Iso2SessionFacts.Of(InteropRecording.SplitAsFarAsPossible(tap.Sent).Frames,
                                    InteropRecording.SplitAsFarAsPossible(tap.Received).Frames));

    }

}
