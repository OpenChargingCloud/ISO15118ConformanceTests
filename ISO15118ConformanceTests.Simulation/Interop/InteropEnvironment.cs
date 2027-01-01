/*
 * Copyright (c) 2021-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP ISO/IEC 15118 <https://github.com/OpenChargingCloud/WWCP_ISO15118>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using NUnit.Framework;

using cloud.charging.open.protocols.ISO15118.Sap;
using cloud.charging.open.protocols.ISO15118.Security;
using cloud.charging.open.protocols.ISO15118.SharedCC;
using cloud.charging.open.protocols.ISO15118.Simulation;
using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso20;
using cloud.charging.open.protocols.ISO15118.Transport;

namespace ISO15118ConformanceTests.Simulation.Interop;

/// <summary>
/// How an interop fixture learns where the peer is: one vocabulary of environment variables, shared by
/// every counterparty, because the fixtures differ in who is on the other end and in nothing else.
/// </summary>
/// <remarks>
/// <list type="table">
///   <item><term><c>V2G_INTEROP_SECC</c></term><description><c>host:port</c> or <c>[ipv6%zone]:port</c> —
///         their station, for a run in which we are the car.</description></item>
///   <item><term><c>V2G_INTEROP_LISTEN</c></term><description>a port — our station, for a run in which
///         they are the car.</description></item>
///   <item><term><c>V2G_INTEROP_SDP</c></term><description>an interface name — advertise that station over
///         SDP as well, for a car that discovers rather than connects (see
///         <see cref="InteropSdp"/>). The other half of <c>V2G_INTEROP_LISTEN</c>, and the reason a
///         reverse run can now be recorded.</description></item>
///   <item><term><c>V2G_INTEROP_PROTOCOL</c></term><description><c>2</c> (default), <c>20</c>, or
///   <c>both</c> — one handshake offering -20 at priority 1 and -2 at priority 2, running whichever
///   the station picks (EVCC side; see <see cref="OfferBothProtocols"/>).</description></item>
///   <item><term><c>V2G_INTEROP_MODE</c></term><description><c>ac</c> (default), <c>dc</c>, or
///         <c>mcs</c> — the Megawatt Charging System, which is the DC session under a different service
///         catalogue and implies -20 (see <see cref="Mcs"/>).</description></item>
///   <item><term><c>V2G_INTEROP_BPT_FIRST</c></term><description><c>1</c> to rank the bidirectional
///         service ahead of the unidirectional one in the EVCC's request — 5/6/9 rather than 1/2/8 (see
///         <see cref="BptFirst"/>; formerly <c>V2G_INTEROP_MCS_FIRST=9</c>, still honoured).</description></item>
///   <item><term><c>V2G_INTEROP_TLS</c></term><description><c>1</c> to run TLS, accepting any server
///         certificate. Development only.</description></item>
///   <item><term><c>V2G_INTEROP_TLS_TRUST</c></term><description>a PEM trust anchor — validate their
///         chain against it instead of accepting anything.</description></item>
///   <item><term><c>V2G_INTEROP_TLS_CLIENT</c></term><description><c>&lt;pfx&gt;[:password]</c> — our TLS
///         client certificate, which a -20 station requires.</description></item>
///   <item><term><c>V2G_INTEROP_TLS_SERVER</c></term><description><c>&lt;pfx&gt;[:password]</c> — the
///         certificate <i>our station</i> presents in a reverse run, and the only way that direction can run
///         over TLS at all (see <see cref="ServerTlsOrNull"/>). <c>V2G_INTEROP_TLS_REQUIRE_CLIENT=1</c>
///         additionally demands the car's.</description></item>
///   <item><term><c>V2G_INTEROP_PROVISION_SIGNER</c></term><description><c>&lt;pfx&gt;[:password]</c> —
///         our -2 station offers the certificate service and signs the contracts it issues as this
///         provisioning service (see <see cref="ProvisioningSignerOrNull"/>). <c>dev</c> leaves it the
///         self-signed identity it makes up. <c>V2G_INTEROP_SIGN_OLDER=1</c> signs in the form used until
///         2026-12-28.</description></item>
///   <item><term><c>V2G_INTEROP_PROVISION_ISSUER</c></term><description><c>&lt;pfx&gt;[:password]</c> — the
///         mobility operator's CA our -2 contract service issues contracts under, see
///         <see cref="ContractIssuerOrNull"/>.</description></item>
///   <item><term><c>V2G_INTEROP_TARIFF_SIGNER</c></term><description><c>&lt;pfx&gt;[:password]</c> — our
///         station signs its tariffs with this key: P-256 for -2, P-521 for -20.</description></item>
///   <item><term><c>V2G_INTEROP_NO_PNC</c></term><description><c>1</c> to advertise EIM only (-20).</description></item>
///   <item><term><c>V2G_INTEROP_DISCHARGE</c></term><description>a magnitude — our station discharges
///         their car in a -20 BPT Dynamic session, amperes for DC and watts for AC (see
///         <see cref="Discharge"/>).</description></item>
///   <item><term><c>V2G_INTEROP_RECORD</c></term><description>a directory for the artifacts — see
///         <see cref="InteropRecording"/>. Unset means a run that leaves nothing behind.</description></item>
/// </list>
/// </remarks>
internal static class InteropEnvironment
{

    /// <summary>Every <c>V2G_INTEROP_*</c> name this class has actually looked at during the run.</summary>
    private static readonly HashSet<String> Consulted = new(StringComparer.Ordinal);

    /// <summary>
    /// The one place a variable is read, so that <see cref="ReportUnconsulted"/> can tell a run that was
    /// configured from a run that was configured and ignored.
    /// </summary>
    /// <remarks>
    /// <b>Internal rather than private since 2026-08-15.</b> Three <c>V2G_INTEROP_*</c> variables are read
    /// by classes next door — <c>V2G_INTEROP_RECORD</c> and <c>V2G_INTEROP_SCENARIO</c> in
    /// <see cref="InteropRecording"/>, <c>V2G_INTEROP_SDP</c> in <see cref="InteropSdp"/> — and while they
    /// went to <c>Environment</c> directly, the guard called them ignored. It did exactly that on its first
    /// live firing, in a run that had recorded four artifacts. A guard that cries wolf is worse than no
    /// guard, because the next real warning is the one nobody reads.
    /// </remarks>
    internal static String? Read(String name)
    {
        lock (Consulted) Consulted.Add(name);
        return Environment.GetEnvironmentVariable(name);
    }

    /// <summary>
    /// Names every <c>V2G_INTEROP_*</c> variable that is set in the environment and that nothing in this
    /// run consulted.
    /// </summary>
    /// <remarks>
    /// <para>
    /// This exists because of a run that produced a clean, complete, entirely wrong result. On
    /// 2026-08-15 a silent-charge-loop measurement was taken against Josev with
    /// <c>V2G_INTEROP_SILENT=90</c> set — and <c>JosevInteropTests</c> reached four of the eleven
    /// parameters its EVerest twin passes, so the car never went silent. The session completed
    /// normally, both sides logged a textbook charge, and the only honest reading of that outcome would
    /// have been *"their station does not time out"* — the opposite of what was true.
    /// </para>
    /// <para>
    /// **A knob that is ignored is worse than a knob that is missing**, because the run still produces a
    /// number. Six earlier instances of this shape were a value our own side already held that no caller
    /// could reach; this seventh one is a value the caller passed and one call site dropped. The guard is
    /// general on purpose: it does not know what any fixture intends, only that something was asked for
    /// and nobody looked.
    /// </para>
    /// <para>
    /// Deliberately a report and not a failure. A variable left over in a shell from the previous run is
    /// ordinary, and a run that aborts on it would be worse than the problem — but a run whose log does
    /// not mention it is how this class survives.
    /// </para>
    /// </remarks>
    public static IReadOnlyList<String> ReportUnconsulted()
    {
        var ignored = new List<String>();

        foreach (System.Collections.DictionaryEntry entry in Environment.GetEnvironmentVariables())
        {
            if (entry.Key is not String name || !name.StartsWith("V2G_INTEROP_", StringComparison.Ordinal))
                continue;
            if (String.IsNullOrEmpty(entry.Value as String))
                continue;

            bool consulted;
            lock (Consulted) consulted = Consulted.Contains(name);
            if (!consulted)
                ignored.Add(name);
        }

        ignored.Sort(StringComparer.Ordinal);
        return ignored;
    }

    /// <summary>
    /// Prints <see cref="ReportUnconsulted"/> into the run's own output. Every interop fixture calls this
    /// once, at the end, whatever the session did.
    /// </summary>
    public static void WarnIfIgnored()
    {
        var ignored = ReportUnconsulted();
        if (ignored.Count == 0)
            return;

        TestContext.Out.WriteLine(
            $"WARNING: set for this run and read by nothing — {String.Join(", ", ignored)}. " +
             "Whatever they were meant to change did not change, so do not write the run up as though " +
             "they had. Either the fixture does not pass them on, or the name is misspelled.");
    }

    /// <summary>
    /// Their station's endpoint, parsed and checked before anything opens a socket.
    /// </summary>
    /// <remarks>
    /// <see cref="V2GEndpoint"/> rather than a split at the last colon, because an ISO 15118 station is
    /// reached at a link-local address with a zone — <c>[fe80::ac52:27ff:fef3:d0d7%evcc-veth]:64109</c> is
    /// the form these simulators' own documentation uses — and a zone naming an interface this machine
    /// does not have is discarded by the platform without a word. The resulting connection failure looks
    /// exactly like "their station is not listening", which is the most expensive possible way to be told
    /// that the veth pair has not been created yet.
    /// </remarks>
    public static V2GEndpoint SeccEndpointOrIgnore(String hint)
    {

        var value = Read("V2G_INTEROP_SECC");

        if (String.IsNullOrWhiteSpace(value))
            Assert.Ignore($"set V2G_INTEROP_SECC=host:port to run this — {hint}");

        return V2GEndpoint.Parse(value!, "V2G_INTEROP_SECC");

    }


    public static Int32 ListenPortOrIgnore(String hint)
    {

        var value = Read("V2G_INTEROP_LISTEN");

        if (String.IsNullOrWhiteSpace(value))
            Assert.Ignore($"set V2G_INTEROP_LISTEN=port to run this — {hint}");

        return Int32.TryParse(value, out var port) && port is > 0 and <= 65535
                   ? port
                   : throw new ArgumentException($"V2G_INTEROP_LISTEN must be a TCP port, got '{value}'.");

    }


    /// <summary>-20 only: whether our station should offer the Dynamic control-mode parameter set first.
    /// <c>V2G_INTEROP_DYNAMIC=1</c>.</summary>
    public static Boolean PreferDynamic()
        => Read("V2G_INTEROP_DYNAMIC") == "1";


    /// <summary>-20 only: our <b>station</b> moves energy back out of their car, in amperes for DC
    /// (<see cref="Secc20Dc.DischargeCurrent_A"/>) and in watts for AC (<see cref="Secc20Ac.DischargePowerW"/>).
    /// <c>V2G_INTEROP_DISCHARGE=&lt;magnitude&gt;</c>, positive; unset, the station only charges.</summary>
    /// <remarks>
    /// <para>
    /// A reverse-run knob, and one that only acts in a bidirectional <b>Dynamic</b> session: there the
    /// station sets the operating point, so it serves a negative <c>EVSEPresentCurrent</c> (DC) or asks
    /// with a negative <c>EVSETargetActivePower</c> (AC), each held inside the car's own maximum
    /// discharge limit, taken by its size. In Scheduled mode the car names the setpoint and this changes
    /// nothing, so a run that means to discharge also wants <c>V2G_INTEROP_DYNAMIC=1</c> and a car
    /// that picks a BPT service.
    /// </para>
    /// <para>
    /// Added 2026-11-28 for the first discharge against a foreign car. The station half had existed
    /// since that morning and was reachable only from the stack's own tests.
    /// </para>
    /// </remarks>
    public static Double? Discharge()
        => Double.TryParse(Read("V2G_INTEROP_DISCHARGE"), System.Globalization.NumberStyles.Float,
                           System.Globalization.CultureInfo.InvariantCulture, out var magnitude) && magnitude > 0
               ? magnitude
               : null;


    /// <summary>Our <b>station</b> asks the EV to renegotiate, once, mid-charge — `[V2G2-841]` for -2,
    /// `[V2G20-1477]` for -20. <c>V2G_INTEROP_RENEG=1</c>.</summary>
    /// <remarks>
    /// A reverse-run knob: it only means anything when their EV is on the other end. The station side has
    /// existed since 2026-07-22 but only the CLI could reach it, and the CLI writes no artifacts — so the
    /// one live renegotiation against a foreign EV is a pair of console logs rather than a recorded
    /// session. This makes such a run recordable like every other.
    /// </remarks>
    public static Boolean RequestRenegotiation()
        => Read("V2G_INTEROP_RENEG") == "1";


    /// <summary>-20 only: our EV sets <c>MeterInfoRequested</c> in every charge-loop request.
    /// <c>V2G_INTEROP_METER=1</c>.</summary>
    /// <remarks>
    /// `[V2G20-1081]` is the EV's mechanism and `[V2G20-1082]` the station's duty to answer it, and until
    /// 2026-08-10 this EVCC hardcoded the field <c>false</c> — so no run of ours had ever asked, and no
    /// counterparty's answer had ever been checked. Off by default so every recorded session keeps the
    /// bytes it was recorded with.
    /// </remarks>
    public static Boolean RequestMeterInfo()
        => Read("V2G_INTEROP_METER") == "1";


    /// <summary>Both protocols: our EV puts this SessionID in every request after SessionSetup, so a
    /// station's `[V2G2-460]` / `[V2G20-460]` duty to refuse a foreign one is reachable.
    /// <c>V2G_INTEROP_SESSIONID=&lt;hex|zero&gt;</c>.</summary>
    /// <remarks>
    /// <c>zero</c> is the value worth trying first: ISO reserves the all-zero id for *"I have no session"*,
    /// and it is the one EVerest's `-2` station was measured serving as the session owner's. Unset by
    /// default, so every recorded session keeps the id it echoed.
    /// <para>
    /// It said <i>-20 only</i> until 2026-08-15, and that was a statement about
    /// <see cref="InteropSession.RunEvccAsync"/> rather than about the knob: <c>Evcc2.SendSessionId</c> has
    /// existed as long as its `-20` twin, and the `-2` branch of that method simply did not set it.
    /// </para>
    /// <para>
    /// <b>A value that cannot be used is refused rather than dropped.</b> Returning <c>null</c> for a
    /// malformed id would send the <i>real</i> one, which is the arm's control — so a typo would have
    /// produced a complete session and read as *"their station accepts anything"*, which is precisely the
    /// finding such a run is usually written to support. The guard in <see cref="WarnIfIgnored"/> cannot
    /// see this one: the variable <i>was</i> consulted.
    /// </para>
    /// </remarks>
    public static Byte[]? SendSessionId()
    {

        var raw = Read("V2G_INTEROP_SESSIONID");

        if (String.IsNullOrWhiteSpace(raw))                          return null;
        if (raw.Equals("zero", StringComparison.OrdinalIgnoreCase))  return new Byte[8];

        var hex = raw.Replace("0x", "", StringComparison.OrdinalIgnoreCase).Trim();

        if (hex.Length != 16 || !hex.All(Uri.IsHexDigit))
            throw new ArgumentException(
                $"V2G_INTEROP_SESSIONID is '{raw}', which is neither 'zero' nor 16 hex digits (8 bytes, the "
              + "width of the SessionID field). Refused rather than ignored: ignoring it would have sent the "
              + "session's real id, and a run that meant to send a foreign one would have measured nothing.");

        return Convert.FromHexString(hex);

    }


    /// <summary>-20 only: the <c>SupportedServiceIDs</c> filter our EV puts in <c>ServiceDiscoveryReq</c>.
    /// <c>V2G_INTEROP_SERVICE_IDS=2,6</c>; unset omits the element, which asks for everything.</summary>
    /// <remarks>
    /// Both settings are conformant — the element is optional and naming ids is what it is for. It exists
    /// because one station cannot be asked the ordinary question: eVDriveFlow's
    /// <c>process_service_discovery_request.py</c> dereferences the optional element unconditionally, so
    /// every forward session this project has driven against their SECC has ended at the fifth message
    /// (<c>docs/reports/evdriveflow-service-discovery-filter.md</c>). Naming <b>6</b> is what gets past it,
    /// their check being <c>if 6 in payload.supported_service_ids.service_id</c>.
    /// </remarks>
    public static IReadOnlyList<UInt16>? SupportedServiceIds()
    {

        var raw = Read("V2G_INTEROP_SERVICE_IDS");

        if (String.IsNullOrWhiteSpace(raw))
            return null;

        var ids = raw.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                     .Select(x => UInt16.TryParse(x, out var id) ? id : (UInt16?) null)
                     .ToList();

        // Refused rather than dropped, for the reason SendSessionId is: a filter that silently became
        // "list everything" would run a session that looks exactly like the one this variable was set
        // to avoid.
        if (ids.Count is 0 or > 16 || ids.Any(id => id is null))
            throw new ArgumentException(
                $"V2G_INTEROP_SERVICE_IDS is '{raw}', which is not 1..16 comma-separated service ids "
              + "(Table 204: AC=1, DC=2, WPT=3, DC_ACDP=4, AC_BPT=5, DC_BPT=6, DC_ACDP_BPT=7, MCS=8, "
              + "MCS_BPT=9).");

        return ids.Select(id => id!.Value).ToList();

    }


    /// <summary>-20 only: after one charge-loop iteration our EV stops sending and holds the connection
    /// open for this many seconds, to see when the station gives up. <c>V2G_INTEROP_SILENT=&lt;seconds&gt;</c>.</summary>
    /// <remarks>
    /// This is how <c>V2G_SECC_Sequence_Timeout</c> is measured at all: a car that hangs up is an EOF and
    /// says nothing about a timer. `[V2G20-1500]`/`[V2G20-1502]` give the SECC <b>0,5 s</b> in the charge
    /// loop (Tables 216/217) against the 60 s of Table 215 elsewhere, so a budget of ~90 s tells the two
    /// apart with room to spare. Unset by default, since a run that sets it does not charge.
    /// <para>This doc block sat above <see cref="SendSessionId"/> until 2026-08-15 — two
    /// <c>&lt;summary&gt;</c> elements on one method, the compiler taking the second and this one
    /// documenting nothing. The same slip the stack's own <c>Evcc20Base.SendSessionId</c> records.</para>
    /// </remarks>
    public static TimeSpan? SilentInChargeLoop()
        => Int32.TryParse(Read("V2G_INTEROP_SILENT"), out var s) && s > 0
               ? TimeSpan.FromSeconds(s)
               : null;


    /// <summary>
    /// <c>V2G_INTEROP_ONGOING=&lt;seconds&gt;</c> — how long our car keeps polling a phase that answers
    /// <c>EVSEProcessing = Ongoing</c>. Both protocols; default 60 s.
    /// </summary>
    /// <remarks>
    /// For measuring a station's *own* long timers, which are routinely longer than any car should wait:
    /// EvseV2G's <c>auth_timeout_eim</c> defaults to <b>300 s</b> and its <c>auth_timeout_pnc</c> to 55 s,
    /// and libiso15118's <c>TIMEOUT_EIM_ONGOING</c> is <b>180 s</b>. A run that leaves the default in place
    /// measures our patience rather than their timer, and the two are easy to confuse in a frame log —
    /// both end in "the station stopped being asked".
    /// <para>Raising it is not a claim that a car may wait that long. It is the instrument being taken
    /// out of the way of the thing being measured; a conformance statement about our car's patience is a
    /// different test.</para>
    /// See <c>docs/interop-runs/2026-08-13-everest-d20-eim-rejection/</c>.
    /// </remarks>
    public static TimeSpan? OngoingTimeout()
        => Int32.TryParse(Read("V2G_INTEROP_ONGOING"), out var s) && s > 0
               ? TimeSpan.FromSeconds(s)
               : null;


    /// <summary>
    /// <c>V2G_INTEROP_CHARGELOOP=&lt;milliseconds&gt;</c> — what our <c>-20</c> station waits for the next
    /// request after a charge-loop response. Unset leaves <see cref="Secc20Base"/>'s own <b>500 ms</b>,
    /// which is what Tables 216/217 require (<c>[V2G20-1500]</c>, <c>[V2G20-1502]</c>).
    /// </summary>
    /// <remarks>
    /// The mirror image of <see cref="OngoingTimeout"/>, and it exists for the same reason: a run that
    /// stops on <i>our</i> timer has measured us. The `-20` AC reverse run on 2026-08-13 ended at
    /// <c>SECC sequence timeout: EV silent for &gt; 500 ms in the charge loop</c> after eleven clean
    /// exchanges — which says our station enforced the requirement and says nothing whatever about how
    /// fast their EV actually is. Raising this reads the peer's real pacing off the wire; the 500 ms
    /// default is the conformance statement and stays the default.
    /// <para>Raising it is not a claim that a station may wait that long, and a run that used it cannot
    /// be quoted as a passing charge-loop conformance result.</para>
    /// </remarks>
    public static TimeSpan? ChargeLoopTimeout()
        => Int32.TryParse(Read("V2G_INTEROP_CHARGELOOP"), out var ms) && ms > 0
               ? TimeSpan.FromMilliseconds(ms)
               : null;


    /// <summary>
    /// <c>V2G_INTEROP_CHARGE_INTERVAL=&lt;milliseconds&gt;</c> — what <b>our car</b> waits between
    /// charge-loop iterations. Unset leaves the state machine's own 50 ms, which is what every recorded
    /// run was taken at.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>Not <see cref="ChargeLoopTimeout"/>, and the two are one letter apart in the worst way.</b>
    /// <c>V2G_INTEROP_CHARGELOOP</c> is how long our <i>station</i> will wait for a peer's next request;
    /// this is how long our <i>car</i> pauses before sending its own. One is a timeout we enforce, the
    /// other is pacing we produce.
    /// </para>
    /// <para>
    /// <b>What it is for: pulling the two clocks apart.</b> One charge-loop iteration stands for a minute
    /// of simulated charging, so a physically sensible charge is tens of iterations and is over in about
    /// a second of wall clock at 50 ms. A session somebody wants to watch against a live station — or to
    /// leave running long enough for a counterparty's own timers to act — needs a real interval, and
    /// <see cref="Battery"/> beside it decides how many iterations there are.
    /// </para>
    /// <para>
    /// Seconds are ordinary here: ISO 15118-2 gives the SECC <c>V2G_SECC_SequenceTimeout</c> = 60 s. A
    /// value approaching that is measuring the station's timeout, which is a different run.
    /// </para>
    /// </remarks>
    public static TimeSpan? ChargeLoopInterval()
        => Int32.TryParse(Read("V2G_INTEROP_CHARGE_INTERVAL"), out var ms) && ms > 0
               ? TimeSpan.FromMilliseconds(ms)
               : null;


    /// <summary>
    /// <c>V2G_INTEROP_BATTERY=kwh=60,soc=20,target=80,power=24</c> — a battery filling up, so the charge
    /// loop runs until the car is done instead of the fixed three iterations. Unset (the default) keeps
    /// every recorded run's shape.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The keys are <see cref="EvBattery"/>'s own, in the CLI's units:
    /// <c>kwh</c> (capacity, default 60), <c>soc</c> (start %, default 20), <c>target</c> (target SoC %),
    /// <c>energy</c> (kWh to deliver), <c>power</c> (kW the car asks for; 0 = whatever the station
    /// offers), <c>minutes</c> (simulated charging-time limit), <c>minsoc</c> (what the driver needs —
    /// reported, never a stop condition) and <c>taper</c> (the constant-current knee, default 80 %).
    /// Naming none of the goals charges to full.
    /// </para>
    /// <para>
    /// <b>An unreadable key throws rather than being ignored</b> — the same rule as the TLS backend knob,
    /// and for the same reason: a run that silently kept the three-iteration default while the operator
    /// believed a battery was configured produces a session that looks complete and measured something
    /// else.
    /// </para>
    /// <para>
    /// <b>The pack fills from what was metered, not from what was asked for</b> (see <c>EvBattery</c>), and
    /// in `-2` DC the meter samples the car's own request because the standard gives a DC vehicle no
    /// measured-inlet field. So a station that derates is visible as a slower charge only through the
    /// limits it declares and our car reads back.
    /// </para>
    /// </remarks>
    public static EvBattery? Battery()
    {

        var spec = Read("V2G_INTEROP_BATTERY");
        if (String.IsNullOrWhiteSpace(spec))
            return null;

        double? capacity = null, startSoC = null, targetSoC = null, energyKWh = null,
                powerKW  = null, minutes  = null, minimumSoC = null, taper     = null;
        int?    maxLoops = null;

        foreach (var entry in spec.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var parts = entry.Split('=', 2);
            if (parts.Length != 2 || !Double.TryParse(parts[1].Trim(),
                                                      System.Globalization.NumberStyles.Float,
                                                      System.Globalization.CultureInfo.InvariantCulture,
                                                      out var value))
                throw new ArgumentException(
                    $"V2G_INTEROP_BATTERY: '{entry}' is not a key=number pair.");

            switch (parts[0].Trim().ToLowerInvariant())
            {
                case "kwh":      capacity   = value; break;
                case "soc":      startSoC   = value; break;
                case "target":   targetSoC  = value; break;
                case "energy":   energyKWh  = value; break;
                case "power":    powerKW    = value; break;
                case "minutes":  minutes    = value; break;
                case "minsoc":   minimumSoC = value; break;
                case "taper":    taper      = value; break;
                case "loops":    maxLoops   = (int) value; break;
                default:
                    throw new ArgumentException(
                        $"V2G_INTEROP_BATTERY: '{parts[0].Trim()}' is not a battery key. Expected one of "
                      + "kwh, soc, target, energy, power, minutes, minsoc, taper, loops.");
            }
        }

        return new EvBattery(capacity ?? EvBattery.DefaultCapacityKWh, startSoC ?? 20.0)
               {
                   // No goal named: full. The others are limits on top of it, whichever comes first —
                   // the same rule the EVCC CLI's BuildBattery applies, so a run and a hand-driven car
                   // configured alike behave alike.
                   TargetSoC       = targetSoC ?? (energyKWh is null && minutes is null ? 100.0 : null),
                   TargetEnergyWh  = energyKWh * 1000.0,
                   MaxDuration     = minutes is { } m ? TimeSpan.FromMinutes(m) : null,
                   MinimumSoC      = minimumSoC,
                   RequestedPowerW = (powerKW ?? 0) * 1000.0,
                   TaperFromSoC    = taper ?? 80.0,

                   // Lower than EvBattery's own 5 000, and deliberately: that ceiling is a runaway guard
                   // for a car driven by hand, where an hour of charging is the point. Here the loop is
                   // pointed at somebody else's station, and a goal that turns out to be unreachable —
                   // a supply that delivers nothing, a target above capacity — should end the arm in
                   // minutes rather than occupy their rig. It is not silent when it bites: `Describe`
                   // reports `LoopLimit` and says the goal was not reached.
                   MaxIterations   = maxLoops ?? DefaultInteropIterations,
               };

    }

    /// <summary>The iteration ceiling a battery-driven interop run gets when it names none — ten minutes
    /// at one second apart. See <see cref="Battery"/> for why it is not <c>EvBattery</c>'s own.</summary>
    public const int DefaultInteropIterations = 600;


    /// <summary>
    /// <c>V2G_INTEROP_PROVISION_PARAMSET=&lt;n&gt;</c> — the parameter-set ID our car names when it selects
    /// the certificate service, overriding the conformant pairing (Installation 1, Update 2). Unset (the
    /// default) keeps the pairing, which is what every recorded run used.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>An off-profile probe with a specific target.</b> EVerest's <c>EvseV2G</c> advertises the
    /// certificate service with **set 1 alone** — Update is an explicit <c>TODO</c> — so a car pairing
    /// <i>Update → 2</i> is answered <c>FAILED_ServiceSelectionInvalid</c> and their
    /// <c>handle_iso_certificate_update</c> is never called. Their own state after a Contract selection is
    /// named <c>WAIT_FOR_PAYMENTDETAILS_CERTINST_CERTUPD</c> and admits the message whatever set was
    /// selected, so <c>V2G_INTEROP_PROVISION=update</c> with this at <c>1</c> reaches the handler their
    /// dispatch says should handle it.
    /// </para>
    /// <para>
    /// <b>Say it in the run note and in the report.</b> The car is deliberately non-conformant while this
    /// is set; what the station does next is still the station's. A filing that leaves that out invites
    /// the one-sentence rebuttal it deserves.
    /// </para>
    /// </remarks>
    public static short? CertificateParameterSetId()
        => Int16.TryParse(Read("V2G_INTEROP_PROVISION_PARAMSET"), out var id) && id > 0
               ? id
               : null;

    /// <summary>
    /// <c>V2G_INTEROP_CAR_CLOCK=-86400</c> — our <c>-20</c> car's own clock is that many seconds off;
    /// <c>unset</c> starts it at 1970, as in a car that was never told the time. Without it the car has this
    /// machine's clock.
    /// </summary>
    /// <remarks>
    /// Two right clocks cannot show whether a car stamps in its own time or in the station's
    /// ([V2G20-1534]). Only the state machine gets this clock; TLS keeps the real one.
    /// </remarks>
    public static TimeProvider CarClock()
        => Read("V2G_INTEROP_CAR_CLOCK") switch
           {
               null or ""                                    => TimeProvider.System,
               "unset"                                       => new ShiftedClock(DateTimeOffset.UnixEpoch - DateTimeOffset.UtcNow),
               var text when Int64.TryParse(text, out var s) => new ShiftedClock(TimeSpan.FromSeconds(s)),
               var text                                      => throw new ArgumentException($"V2G_INTEROP_CAR_CLOCK={text}: seconds, or 'unset'.")
           };

    private sealed class ShiftedClock(TimeSpan by) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() + by;
    }

    /// <summary>
    /// How long the whole session may take, derived rather than guessed: a battery-driven charge loop runs
    /// until the car is done, and at a real <see cref="ChargeLoopInterval"/> that is minutes, not the
    /// 180 s an ordinary run gets.
    /// </summary>
    /// <remarks>
    /// The bound is the battery's own iteration ceiling times the interval, plus the ordinary budget for
    /// everything around the loop. Computed, so a run cannot end on <i>our</i> clock while the operator
    /// believes it ended on the car's goal — the same failure <see cref="OngoingTimeout"/> exists to avoid,
    /// one layer out. Null when no battery is configured, leaving the caller's own default.
    /// </remarks>
    public static TimeSpan? ChargeSessionBudget()
    {
        if (Battery() is not { } battery)
            return null;

        var interval = ChargeLoopInterval() ?? TimeSpan.FromMilliseconds(50);
        return battery.MaxIterations * interval + TimeSpan.FromSeconds(180);
    }


    /// <summary>
    /// -20 only: <c>V2G_INTEROP_NO_PNC=1</c> makes our station advertise EIM only.
    /// </summary>
    /// <remarks>
    /// For a counterparty whose EV cannot ignore an authorization service it does not support. Both
    /// offers are legal; see <c>Secc20Base.OfferPlugAndCharge</c> and
    /// <c>docs/interop-runs/2026-08-01-edf-iso20-dc-dynamic-reverse/</c>.
    /// </remarks>
    public static Boolean OfferPlugAndCharge()
        => Read("V2G_INTEROP_NO_PNC") != "1";


    /// <summary>
    /// Whether this run is a <b>Megawatt Charging System</b> session — <c>V2G_INTEROP_MODE=mcs</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>MCS is not a third power mode</b>, which is why it is a predicate beside
    /// <see cref="ProtocolAndMode"/> rather than a third <see cref="PowerMode"/>. It is the DC message set
    /// — <c>DC_ChargeParameterDiscovery</c> → <c>CableCheck</c> → <c>PreCharge</c> → <c>ChargeLoop</c> →
    /// <c>WeldingDetection</c>, unchanged — advertised under energy-transfer service ids <b>8 (MCS)</b> and
    /// <b>9 (MCS_BPT)</b> instead of DC's 2 / 6, with a megawatt envelope. So the mode stays
    /// <see cref="PowerMode.Dc"/> and only the state machines change, to <c>Evcc20Mcs</c> /
    /// <c>Secc20Mcs</c> — thin subclasses of the DC ones that differ in the catalogue and the limits.
    /// </para>
    /// <para>
    /// <b>What a live run of this is worth.</b> Our service ids and connector values were read off
    /// EVerest's <c>libiso15118</c> and never met a counterpart — <c>docs/roadmap.md</c> carries MCS as
    /// "implemented, untested against a live counterpart", and <c>Secc20McsTests</c> is our own two sides
    /// agreeing with each other. everest-core <b>2026.02.1</b> is the first release to ship
    /// <c>config/config-sil-mcs.yaml</c>, so the numbers can finally be put on a wire somebody else reads.
    /// </para>
    /// </remarks>
    public static Boolean Mcs()
        => Read("V2G_INTEROP_MODE") == "mcs";


    /// <summary>
    /// Ask for the <b>bidirectional</b> entry of whichever catalogue this run uses — AC_BPT (5) ahead of
    /// AC (1), DC_BPT (6) ahead of DC (2), MCS_BPT (9) ahead of MCS (8). <c>V2G_INTEROP_BPT_FIRST=1</c>.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The counterpart of <see cref="BothOffers"/> one negotiation later, and for the same reason: a
    /// station that advertises both services never has to reveal what it does with the second one while
    /// our EVCC keeps taking the first. EVerest's <c>EvseManager</c> adds the <c>*_BPT</c> entry whenever
    /// the power supply reports itself bidirectional, and their <c>DCSupplySimulator</c> defaults to
    /// exactly that — so their whole SIL has been advertising a service nothing here ever selected.
    /// </para>
    /// <para>
    /// <b>In a reverse run it means the other thing, and that is deliberate.</b> There is no EVCC of ours
    /// to rank anything, so the ranking half is inert and what is left is the claim: <i>this session
    /// negotiated a bidirectional service</i>, which the reverse fixture then asserts against the id their
    /// EV actually selected out of our catalogue. Without it, a car configured for AC_BPT that takes plain
    /// AC out of <c>Secc20Ac</c>'s <c>{ 1, 5 }</c> charges to <c>SessionStop</c> exactly as happily and the
    /// run is filed as the wrong one.
    /// </para>
    /// <para>
    /// <b>It used to be spelt <c>V2G_INTEROP_MCS_FIRST=9</c> and could only do MCS</b>, which is why the
    /// run notes up to 2026-08-06 say that. The old spelling is still honoured — a run note records what
    /// was actually typed, and rewriting those to a variable that did not exist at the time would make the
    /// record say something that never happened. The generalisation is the app's
    /// <c>Evcc20Base.PreferBidirectionalService</c>; there is no probe subclass any more.
    /// </para>
    /// </remarks>
    public static Boolean BptFirst()
        => Read("V2G_INTEROP_BPT_FIRST") == "1" ||
           Read("V2G_INTEROP_MCS_FIRST") == "9";


    public static (ProtocolVariant Protocol, PowerMode Mode) ProtocolAndMode()
    {

        var requested = Read("V2G_INTEROP_PROTOCOL");

        // MCS settles the protocol by construction: service ids 8 / 9 exist only in the -20 catalogue, and
        // a "both" offer that a mux routes to its -2 backend would leave the session with nothing to ask
        // for. Refused rather than quietly outranked, because the failure this arm exists to rule out is
        // exactly a run that degrades to plain DC and still gets filed as an MCS result.
        if (Mcs())
            return requested is null or "" or "20"
                       ? (ProtocolVariant.Iso15118_20, PowerMode.Dc)
                       : throw new ArgumentException(
                             $"V2G_INTEROP_MODE=mcs is an ISO 15118-20 session, so V2G_INTEROP_PROTOCOL="
                           + $"'{requested}' cannot be honoured — unset it, or set it to 20.");

        return (requested switch
                {
                    // "both" resolves to -20 here because that is the offer's priority-1 entry — the
                    // protocol everything decided *before* the handshake (TLS profile, recording name)
                    // should assume; the handshake itself then settles what actually runs.
                    "20" or "both" => ProtocolVariant.Iso15118_20,
                    _              => ProtocolVariant.Iso15118_2,
                },
                Read("V2G_INTEROP_MODE") == "dc"
                    ? PowerMode.Dc
                    : PowerMode.Ac);

    }


    /// <summary>
    /// <c>V2G_INTEROP_PROTOCOL=both</c>: offer -20 at priority 1 and -2 at priority 2 in <b>one</b>
    /// SupportedAppProtocol handshake and run whichever the station picks — the case a multiplexing
    /// station (EVerest's <c>IsoMux</c>) exists for, and the one thing the 2026-08-03 run against it
    /// could not exercise while our EVCC offered exactly the protocol it was constructed for.
    /// </summary>
    public static Boolean OfferBothProtocols()
        => Read("V2G_INTEROP_PROTOCOL") == "both";


    /// <summary>
    /// The two-entry offer, in the order <c>V2G_INTEROP_SAP_FIRST</c> asks for: <c>20</c> (default) or
    /// <c>2</c> at priority 1.
    /// </summary>
    /// <remarks>
    /// The reversal is the experiment, not a preference. A station that routes a -20-first offer to its
    /// -20 backend has done something consistent with <i>two</i> different rules — "follow the EV's
    /// ranking" and "take the first -20 you can find" — and only an offer that ranks -2 above -20 tells
    /// the two apart. EVerest's <c>IsoMux</c> answers that question by doing the latter
    /// (<c>docs/interop-runs/2026-08-03-everest-isomux-both/</c>).
    /// </remarks>
    /// <summary>
    /// Plug &amp; Charge credentials for the EVCC side: <c>V2G_INTEROP_CONTRACT_CERT</c> is a PKCS#12
    /// holding the contract leaf with its private key plus the MO sub-CAs,
    /// <c>V2G_INTEROP_CONTRACT_PASS</c> its password. Unset (the default) authorizes via EIM.
    /// <c>V2G_INTEROP_XMLDSIG=josev</c> makes a -20 signature declare <c>ecdsa-sha256</c> instead of -20's
    /// own <c>ecdsa-sha512</c>; the Josev fixture sets that itself.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Same shape as the CLI's <c>--contract-cert</c>: the certificate that carries a private key is
    /// the leaf, every other one goes into <c>SubCertificates</c>, the leaf's issuer first.
    /// </para>
    /// <para>
    /// <b>The credential is the counterparty's, deliberately.</b> A station verifies a contract
    /// signature against a chain it trusts, so a self-made one would be refused for a reason that says
    /// nothing about our signing. EVerest ships a complete MO hierarchy in its own test PKI
    /// (<c>tests/ocpp_tests/test_sets/everest-aux/certs/client/mo/</c>) whose root their
    /// <c>EvseSecurity</c> already trusts — so the run needs no key generation at all, only their
    /// throwaway material handed back to them.
    /// </para>
    /// </remarks>
    public static PncEvccOptions? ContractCredentialsOrNull()
    {

        var path = Read("V2G_INTEROP_CONTRACT_CERT");
        if (String.IsNullOrEmpty(path))
            return null;

        var collection = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                             path, Read("V2G_INTEROP_CONTRACT_PASS"),
                             X509KeyStorageFlags.Exportable);

        var leaf = collection.FirstOrDefault(c => c.HasPrivateKey)
                       ?? throw new InvalidOperationException(
                              $"V2G_INTEROP_CONTRACT_CERT: no certificate in '{path}' carries a private key.");
        var key  = leaf.GetECDsaPrivateKey()
                       ?? throw new InvalidOperationException(
                              "V2G_INTEROP_CONTRACT_CERT: the contract leaf's private key is not ECDSA.");

        // Chain order, not bag order: see Credentials.OrderFromLeaf.
        var subCertificates = Credentials.OrderFromLeaf(leaf, collection.Where(c => !c.HasPrivateKey))
                                         .Select(c => c.RawData).ToArray();

        var suite = Read("V2G_INTEROP_XMLDSIG") switch
        {
            null or "" or "iso20" => XmlDsigSuite.Iso20,
            "josev"               => XmlDsigSuite.JosevSha256,
            var v => throw new InvalidOperationException($"V2G_INTEROP_XMLDSIG expects iso20 or josev, got '{v}'."),
        };

        TestContext.Out.WriteLine($"PnC: contract {leaf.Subject} (+{subCertificates.Length} sub-CA(s)), " +
                                  $"{key.KeySize}-bit EC, -20 signatures as {suite}.");

        return new PncEvccOptions(leaf.RawData, subCertificates, key, suite);

    }


    /// <summary>
    /// Contract provisioning for the EVCC side, in both protocols; -20 has no update.
    /// <c>V2G_INTEROP_PROVISION</c> is
    /// <c>install</c> or <c>update</c>; <c>V2G_INTEROP_PROVISION_CERT</c> a PKCS#12 holding the
    /// credential that plays the part — the <b>OEM provisioning</b> certificate for an installation, the
    /// <b>expiring contract</b> for an update — with its private key, and
    /// <c>V2G_INTEROP_PROVISION_PASS</c> its password. An update also needs
    /// <c>V2G_INTEROP_PROVISION_EMAID</c>, which the message carries. Unset (the default) skips
    /// provisioning entirely.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This is why no counterparty's `-2` provisioning path had ever been exercised here.</b> The
    /// capability landed in <c>Evcc2.CertInstallRequest</c> on 2026-08-11, and until this switch existed
    /// there was no way to reach it from an interop run — the fixtures threaded
    /// <see cref="ContractCredentialsOrNull"/> and nothing else. Same shape as
    /// <c>Evcc20Base.RequestMeterInfo</c> and <c>SendSessionId</c> before it: a question our car could
    /// technically ask, that no run could tell it to.
    /// </para>
    /// <para>
    /// The key must be <b>P-256</b>. That is not our choice: `-2`'s key transport wraps the issued
    /// contract key for the curve the requesting credential carries, and the schema's field sizes admit
    /// only that one. EVerest's own test PKI ships suitable material.
    /// </para>
    /// </remarks>
    /// <summary>
    /// <c>V2G_INTEROP_RENEGOTIATE=1</c> makes our ISO 15118-2 car trigger one renegotiation of its own
    /// mid-charge — <c>PowerDeliveryReq(Renegotiate)</c>, a fresh ChargeParameterDiscovery, then
    /// <c>PowerDelivery(Start)</c> and on with the loop (`[V2G2-841]`).
    /// </summary>
    /// <remarks>
    /// The car reacts to a station-initiated <c>EVSENotification.ReNegotiation</c> whether or not this is
    /// set; what the switch adds is the <em>EV-initiated</em> direction, which no station will ask for.
    /// <see cref="Evcc2.Renegotiate"/> has existed since the `-2` state machine did and, like the
    /// provisioning switch beside it, was unreachable from an interop run until this line — the fourth
    /// capability this month that our car had and no run could use.
    /// </remarks>
    public static Boolean Renegotiate()
        => Read("V2G_INTEROP_RENEGOTIATE") == "1";


    /// <summary>
    /// <c>V2G_INTEROP_PAUSE=1</c>, ISO 15118-2 only. Forward: our car ends with <c>SessionStopReq(Pause)</c>
    /// and prints the session id a later run resumes with. Reverse: this run expects <i>their</i> car to
    /// pause, and our station then takes a second connection and offers to rejoin. <c>forget</c> instead of
    /// <c>1</c> is the control for that: our station takes the second connection and no longer knows the
    /// session, so the car has to live with a new one (<c>[V2G2-756]</c>).
    /// </summary>
    public static Boolean Pause()
        => Read("V2G_INTEROP_PAUSE") is "1" or "forget";

    /// <summary>The <c>forget</c> half of <see cref="Pause"/>.</summary>
    public static Boolean ForgetPaused()
        => Read("V2G_INTEROP_PAUSE") == "forget";


    /// <summary>
    /// <c>V2G_INTEROP_RESUME=&lt;16 hex digits&gt;[,&lt;Wh already charged&gt;]</c>, ISO 15118-2 only: our car
    /// opens with this session id instead of zero (<c>[V2G2-740]</c>), and asks for that much less energy
    /// (<c>[V2G2-743]</c>). Null opens a new session.
    /// </summary>
    public static (Byte[] SessionId, Double AlreadyChargedWh)? Resume()
    {

        var raw = Read("V2G_INTEROP_RESUME");
        if (String.IsNullOrWhiteSpace(raw))
            return null;

        var parts = raw.Split(',');
        var hex   = parts[0].Trim();
        var wh    = 0d;

        // Refused rather than ignored: a resume that quietly became a new session completes just as well.
        if (hex.Length != 16 || !hex.All(Uri.IsHexDigit) || parts.Length > 2 ||
            (parts.Length == 2 && !Double.TryParse(parts[1], System.Globalization.CultureInfo.InvariantCulture, out wh)))
            throw new ArgumentException($"V2G_INTEROP_RESUME is '{raw}'; expected 16 hex digits, optionally "
                                      + "followed by a comma and the watt-hours already charged.");

        return (Convert.FromHexString(hex), wh);

    }


    /// <summary>-2 DC only: renegotiate the way our car did until 2026-08-15 — straight from the new
    /// <c>ChargeParameterDiscovery</c> to <c>PowerDelivery(Start)</c>, skipping <c>CableCheck</c> and
    /// <c>PreCharge</c>. <c>V2G_INTEROP_RENEG_SKIP_ISOLATION=1</c>.</summary>
    /// <remarks>
    /// The pre-fix car, on purpose, so that a run can show the difference is the sequence rather than the
    /// station: pointed at EVerest's <c>EvseV2G</c> it reproduces the <c>FAILED_SequenceError</c> of
    /// 2026-08-11 on demand, beside a conformant arm against the same binary and config. A control taken
    /// four days apart is a weaker control than one taken four minutes apart.
    /// </remarks>
    public static Boolean RenegotiationSkipsIsolation()
        => Read("V2G_INTEROP_RENEG_SKIP_ISOLATION") == "1";


    /// <summary>-2 DC only: our car declares <c>EVReady = false</c> in the isolation sequence's
    /// <c>DC_EVStatus</c>. <c>V2G_INTEROP_ISOLATION_NOT_READY=1</c>.</summary>
    /// <remarks>
    /// For the arm left open by the 2026-08-15 renegotiation re-run: EVerest's station accepted the
    /// renegotiated <c>CableCheckReq</c> and then failed its own cable check, which waits for the DC link
    /// to fall below 60 V — while our car was announcing that it was ready to charge. Whether their
    /// supply ramps down once the car says otherwise is what this measures. Off by default; see
    /// <c>Evcc2.IsolationDeclaresNotReady</c> for why it is an instrument rather than a fix.
    /// </remarks>
    public static Boolean IsolationDeclaresNotReady()
        => Read("V2G_INTEROP_ISOLATION_NOT_READY") == "1";


    /// <summary>-2 Plug &amp; Charge only: our car signs every <c>MeteringReceiptReq</c> over a
    /// <c>MeterReading</c> one higher than the one it sends. <c>V2G_INTEROP_RECEIPT_TAMPER=1</c>.</summary>
    /// <remarks>
    /// `[V2G2-904]` lets a station verify receipts, and a validly signed receipt is answered <c>OK</c>
    /// whether it is checked or not. A receipt whose digest does not match its body tells the two apart.
    /// Built for the incoming half of <c>docs/reports/everest-evsev2g-metering-chain.md</c>; see
    /// <c>Evcc2.TamperMeteringReceipt</c>. A run that sets it is measuring a station's check, not charging.
    /// </remarks>
    public static Boolean TamperMeteringReceipt()
        => Read("V2G_INTEROP_RECEIPT_TAMPER") == "1";


    /// <summary>
    /// The provisioning service our ISO 15118-2 station signs its contracts as in a reverse run:
    /// <c>V2G_INTEROP_PROVISION_SIGNER=&lt;pfx&gt;[:password]</c>, leaf with key plus its Sub-CAs. Setting it
    /// is also what makes the station offer the certificate service. Null leaves that service out.
    /// </summary>
    /// <remarks>
    /// A car that checks the answer follows this chain to its V2G root, so the material has to come from the
    /// car's own PKI. <c>dev</c> keeps the self-signed identity <see cref="Secc2"/> makes up, which such a car
    /// has to refuse.
    /// </remarks>
    public static X509Certificate2Collection? ProvisioningSignerOrNull()
        => Read("V2G_INTEROP_PROVISION_SIGNER") switch
           {
               null or ""  => null,
               "dev"       => [],
               var spec    => LoadIdentity(spec, "V2G_INTEROP_PROVISION_SIGNER"),
           };


    /// <summary>
    /// The mobility operator's CA under which our -2 contract service (<see cref="Iso2MoBackend"/>) issues:
    /// <c>V2G_INTEROP_PROVISION_ISSUER=&lt;pfx&gt;[:password]</c>, the CA with its key plus the CAs above it.
    /// Null: its contracts are self-signed.
    /// </summary>
    /// <remarks>
    /// Since 2026-12-31 our car pays with the contract it was issued in the same session. A station that
    /// judges the contract chain, as EVerest's <c>Evse15118D20</c> does, has to refuse a self-signed one.
    /// </remarks>
    public static X509Certificate2Collection? ContractIssuerOrNull()
        => Read("V2G_INTEROP_PROVISION_ISSUER") is { Length: > 0 } spec
               ? LoadIdentity(spec, "V2G_INTEROP_PROVISION_ISSUER")
               : null;


    /// <summary>-2 only: our station signs an issued contract as it did until 2026-12-28, over the grammar of
    /// the message set. A control: a car that follows [V2G2-1020] has to refuse it.
    /// <c>V2G_INTEROP_SIGN_OLDER=1</c>.</summary>
    public static Boolean SignsOlderForm()
        => Read("V2G_INTEROP_SIGN_OLDER") == "1";


    /// <summary>The key our station signs its tariffs with in a reverse run, or null for a plain schedule:
    /// <c>V2G_INTEROP_TARIFF_SIGNER=&lt;pfx&gt;[:password]</c>.</summary>
    public static ECDsa? TariffSignKeyOrNull()
    {

        var spec = Read("V2G_INTEROP_TARIFF_SIGNER");
        if (String.IsNullOrWhiteSpace(spec))
            return null;

        var leaf = LoadIdentity(spec, "V2G_INTEROP_TARIFF_SIGNER").First(c => c.HasPrivateKey);
        var key  = leaf.GetECDsaPrivateKey()
                       ?? throw new ArgumentException("V2G_INTEROP_TARIFF_SIGNER: the private key is not ECDSA.");

        TestContext.Out.WriteLine($"Tariffs: signed with {leaf.Subject}, {key.KeySize}-bit EC.");
        return key;

    }


    private static X509Certificate2Collection LoadIdentity(String spec, String variable)
    {

        var separator = spec.LastIndexOf(':');
        var (path, password) = separator > 1
                                   ? (spec[..separator], spec[(separator + 1)..])
                                   : (spec, (String?) null);

        var contents = X509CertificateLoader.LoadPkcs12CollectionFromFile(path, password, X509KeyStorageFlags.Exportable);

        return contents.Any(c => c.HasPrivateKey)
                   ? contents
                   : throw new ArgumentException($"{variable}: no certificate in '{path}' carries a private key.");

    }


    public static Iso2CertInstallOptions? CertificateProvisioningOrNull()
    {

        var action = Read("V2G_INTEROP_PROVISION");
        if (String.IsNullOrEmpty(action))
            return null;

        var which = action.ToLowerInvariant() switch
        {
            "install" => Iso2CertificateAction.Install,
            "update"  => Iso2CertificateAction.Update,
            _         => throw new InvalidOperationException(
                             $"V2G_INTEROP_PROVISION: expected 'install' or 'update', got '{action}'."),
        };

        var path = Read("V2G_INTEROP_PROVISION_CERT")
                       ?? throw new InvalidOperationException(
                              "V2G_INTEROP_PROVISION is set but V2G_INTEROP_PROVISION_CERT is not: the run "
                            + "needs the credential to sign the request with.");

        var collection = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                             path, Read("V2G_INTEROP_PROVISION_PASS"),
                             X509KeyStorageFlags.Exportable);

        var leaf = collection.FirstOrDefault(c => c.HasPrivateKey)
                       ?? throw new InvalidOperationException(
                              $"V2G_INTEROP_PROVISION_CERT: no certificate in '{path}' carries a private key.");

        var signKey = leaf.GetECDsaPrivateKey()
                          ?? throw new InvalidOperationException(
                                 "V2G_INTEROP_PROVISION_CERT: the private key is not ECDSA.");

        // The same key twice, in the two shapes the exchange needs it: ECDSA to sign the request, ECDH to
        // unwrap the answer. -2 wraps the issued contract key for the key that asked, which is what makes
        // an update need no other proof of identity.
        var agreement = leaf.GetECDiffieHellmanPrivateKey()
                            ?? throw new InvalidOperationException(
                                   "V2G_INTEROP_PROVISION_CERT: the private key cannot do ECDH.");

        var transportKeySize = ProtocolAndMode().Protocol == ProtocolVariant.Iso15118_20 ? 521 : 256;
        if (signKey.KeySize != transportKeySize)
            TestContext.Out.WriteLine(
                $"WARNING: the provisioning key is {signKey.KeySize}-bit; key transport in this protocol is P-{transportKeySize} only, "
              + "so the response will not be decryptable. Recording the run anyway — the refusal or the "
              + "failure is the measurement.");

        // Chain order, not bag order: see Credentials.OrderFromLeaf.
        var subCertificates = Credentials.OrderFromLeaf(leaf, collection.Where(c => !c.HasPrivateKey))
                                         .Select(c => c.RawData).ToArray();

        TestContext.Out.WriteLine(
            $"Provisioning: {which} with {leaf.Subject} (+{subCertificates.Length} sub-CA(s)), "
          + $"{signKey.KeySize}-bit EC.");

        // For a station's check of the request's signature: the certificate stays, the key does not belong to it.
        if (Read("V2G_INTEROP_PROVISION_WRONG_KEY") == "1")
        {
            signKey = ECDsa.Create(signKey.ExportParameters(false).Curve);
            TestContext.Out.WriteLine("Provisioning: signing with a key the certificate does not belong to.");
        }

        return new Iso2CertInstallOptions(
                   leaf.RawData, signKey, agreement, which,
                   Read("V2G_INTEROP_PROVISION_EMAID"),
                   subCertificates.Length > 0 ? subCertificates : null);

    }


    public static SapOffer[] BothOffers(PowerMode mode)
        => Read("V2G_INTEROP_SAP_FIRST") == "2"
               ? [new SapOffer(ProtocolVariant.Iso15118_2,  mode), new SapOffer(ProtocolVariant.Iso15118_20, mode)]
               : [new SapOffer(ProtocolVariant.Iso15118_20, mode), new SapOffer(ProtocolVariant.Iso15118_2,  mode)];


    /// <summary>The names the trace corpus uses, so a recorded interop session is filed like any other.
    /// A both-protocol offer is filed as <c>both</c>: the offer is the fact of the run, whichever way
    /// the station decides. An MCS session is filed as <c>mcs</c> rather than <c>dc</c> even though its
    /// messages are DC's — the catalogue it negotiated is the whole content of the run, and a capture
    /// filed under <c>dc</c> would keep the bytes and lose the reason they were recorded.</summary>
    public static (String Protocol, String Mode) ProtocolAndModeNames()
    {
        var (protocol, mode) = ProtocolAndMode();
        return (OfferBothProtocols() ? "both"
                    : protocol == ProtocolVariant.Iso15118_20 ? "iso15118-20" : "iso15118-2",
                Mcs() ? "mcs" : mode == PowerMode.Dc ? "dc" : "ac");
    }


    /// <summary>
    /// TLS for a probe against a third-party station whose version we do not control.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <c>V2G_INTEROP_TLS=1</c> alone is the permissive probe: any server certificate is accepted and both
    /// 1.2 and 1.3 are offered. That is enough to answer "does a TLS session run at all" and is
    /// deliberately <b>not</b> a conformance path — Josev serves TLS 1.2 unilateral by default and the Rust
    /// simulators bring their own profile.
    /// </para>
    /// <para>
    /// Two variables make it mean more, and a -20 station will need both:
    /// </para>
    /// <list type="bullet">
    ///   <item><c>V2G_INTEROP_TLS_TRUST=&lt;pem&gt;</c> — validate the station's chain against this trust
    ///         anchor instead of accepting it. With it the run proves our EVCC verifies a foreign SECC
    ///         chain; without it, it proves only that bytes flowed.</item>
    ///   <item><c>V2G_INTEROP_TLS_CLIENT=&lt;pfx&gt;[:password]</c> — the TLS client certificate for mutual
    ///         TLS. ISO 15118-20 needs one: EVerest's <c>Evse15118D20</c> switches to
    ///         <c>SSL_VERIFY_FAIL_IF_NO_PEER_CERT</c> the moment the client offers TLS 1.3, and a handshake
    ///         without a client certificate is refused there.</item>
    /// </list>
    /// <para>
    /// Both take file paths rather than material, and nothing here creates a key: the certificates for a
    /// third-party station belong to that station's PKI and are the operator's to provide.
    /// </para>
    /// </remarks>
    public static TlsOptions? DevTlsOrNull(ProtocolVariant protocol)
    {

        if (Read("V2G_INTEROP_TLS") != "1")
            return null;

        var trustPath  = Read("V2G_INTEROP_TLS_TRUST");
        var clientSpec = Read("V2G_INTEROP_TLS_CLIENT");

        RemoteCertificateValidationCallback validation = (_, _, _, _) => true;   // dev default

        if (!String.IsNullOrWhiteSpace(trustPath))
        {
            // A PEM *bundle*, not a single anchor: self-signed certificates in it become trust roots, the
            // rest become intermediates we are willing to supply ourselves. That second half is needed
            // because a station may send only its leaf — EVerest's Evse15118D20 does, so a chain to the V2G
            // root cannot be built from what arrives on the wire (openssl agrees: "unable to get local
            // issuer certificate"). Supplying them here keeps the run going and is recorded as a finding
            // rather than hidden: in the field the SECC is the one that has to send its chain.
            var bundle        = new X509Certificate2Collection();
            bundle.ImportFromPemFile(trustPath);
            var roots         = new X509Certificate2Collection();
            var intermediates = new X509Certificate2Collection();
            foreach (var certificate in bundle)
                (IsSelfSigned(certificate) ? roots : intermediates).Add(certificate);

            validation = (_, certificate, peerChain, _) =>
            {
                if (certificate is null)
                    return false;

                using var chain = new X509Chain();
                chain.ChainPolicy.TrustMode      = X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                chain.ChainPolicy.CustomTrustStore.AddRange(roots);
                chain.ChainPolicy.ExtraStore.AddRange(intermediates);

                // …and what the station actually put on the wire beyond its leaf. Dropping this argument
                // is the trap TrustRoots.PeerIntermediates exists for: without it a station that sends
                // its Sub-CAs is judged as though it had sent none, so the bundle above has to carry
                // them and the run cannot tell the two kinds of station apart. The app's two runnable
                // peers were fixed on 2026-08-09; this copy was missed, and only a run whose bundle
                // holds the *root alone* can see it — on 2026-08-14 EVerest's EvseV2G, which does send
                // all three certificates, was refused here and accepted by `openssl s_client -CAfile`
                // against the same station in the same minute.
                foreach (var peerCertificate in TrustRoots.PeerIntermediates(peerChain) ?? [])
                    chain.ChainPolicy.ExtraStore.Add(X509CertificateLoader.LoadCertificate(peerCertificate));

                return chain.Build(new X509Certificate2(certificate));
            };
        }

        X509Certificate2?           clientCertificate = null;
        X509Certificate2Collection? clientChain       = null;
        if (!String.IsNullOrWhiteSpace(clientSpec))
        {
            var separator = clientSpec.LastIndexOf(':');
            var (path, password) = separator > 1
                                       ? (clientSpec[..separator], clientSpec[(separator + 1)..])
                                       : (clientSpec, (String?) null);

            // Everything in the PKCS#12: the one entry with a private key is the leaf, the rest are the
            // intermediates to send with it. Without them a station that holds only the root cannot build
            // the chain — the same trap as the server side, from the other end.
            // Exportable, because our -20 transport hands the key to the BouncyCastle TLS backend (the
            // profile needs secp521r1 and a pinned suite list, which SslStream will not give us). Without
            // the flag macOS parks the key in the keychain and the run dies with a clear but late error.
            var contents      = X509CertificateLoader.LoadPkcs12CollectionFromFile(
                                    path, password, X509KeyStorageFlags.Exportable);
            clientCertificate = contents.FirstOrDefault(c => c.HasPrivateKey)
                                    ?? throw new ArgumentException(
                                           $"V2G_INTEROP_TLS_CLIENT: no private key in '{path}'.");
            clientChain       = new X509Certificate2Collection(
                                    contents.Where(c => !ReferenceEquals(c, clientCertificate)).ToArray());
        }

        // -2 only: the V2G roots this car names in RFC 6066's trusted_ca_keys ([V2G2-651]). A PEM bundle,
        // and only its self-signed entries — naming an intermediate is not what the requirement asks for.
        // Setting it forces the BouncyCastle backend below, because SslStream cannot send the extension.
        var trustedCaKeys = (IReadOnlyList<X509Certificate2>?) null;
        var rootsPath     = Read("V2G_INTEROP_TRUSTED_CA_KEYS");

        if (!String.IsNullOrWhiteSpace(rootsPath))
        {
            var bundle = new X509Certificate2Collection();
            bundle.ImportFromPemFile(rootsPath);

            trustedCaKeys = bundle.Where(IsSelfSigned).ToList();

            if (trustedCaKeys.Count == 0)
                throw new ArgumentException(
                    $"V2G_INTEROP_TRUSTED_CA_KEYS: '{rootsPath}' holds no self-signed certificate, so there "
                  + "is no V2G root to name. Point it at the root bundle, not at a chain.");
        }

        return new TlsOptions
        {
            ServerCertificateValidation = validation,
            ClientCertificate           = clientCertificate,
            ClientCertificateChain      = clientChain,
            TrustedCaKeys               = trustedCaKeys,

            // Named roots force the managed backend: SslStream cannot put trusted_ca_keys in the
            // ClientHello on any platform, and TcpV2GClient refuses the session rather than dropping the
            // extension. Left at Auto otherwise, so no existing run changes backend by accident.
            Backend                     = trustedCaKeys is not null
                                              ? TlsBackend.BouncyCastle
                                              : TlsBackend.Auto,
            // Pinned by protocol, as docs/pki-model.md pins it: -2 to TLS 1.2, -20 to TLS 1.3. This used to
            // offer both to both, which is the permissive choice TlsOptions itself warns about — and it cost
            // a run: EVerest's Evse15118D20 under `enforce_tls_1_3` refuses a ClientHello that still allows
            // 1.2 ("tls_early_post_process_client_hello: unsupported protocol"), which arrives on our side as
            // an opaque "bad protocol version". A station being strict about its own profile is not a defect.
            //
            // A *both-protocol* offer is the one case where pinning cannot be right, and a live run is how
            // that surfaced. TLS is settled before SupportedAppProtocol runs — the handshake happens inside
            // it — so "which protocol will this session speak" has no answer yet at the moment the profile
            // has to be chosen. ProtocolAndMode resolves "both" to -20 because that is the offer's
            // priority-1 entry, which is right for naming a recording and wrong for pinning a ClientHello:
            // against EVerest's IsoMux, a TLS-1.3-only hello is refused outright with alert 70, because
            // their multiplexer terminates TLS at the -2 profile (TLS 1.2 only, verified with openssl) no
            // matter which backend it later routes to. So a both-offer offers both, exactly as it does one
            // layer up, and lets the station settle it — see 2026-08-06-everest-isomux-tls.
            EnabledSslProtocols         = OfferBothProtocols()
                                              ? SslProtocols.Tls12 | SslProtocols.Tls13
                                              : protocol == ProtocolVariant.Iso15118_20
                                                    ? SslProtocols.Tls13
                                                    : SslProtocols.Tls12,
            // …and the suites with it, because pki-model.md treats version, suites, signature algorithms
            // and curve as one unit. Pinning them here makes the run assert the profile instead of
            // inheriting it from whichever backend happened to be chosen.
            CipherSuites                = OfferBothProtocols()
                                              ? [.. TlsProfiles.Iso20CipherSuites, .. TlsProfiles.Iso2CipherSuites]
                                              : protocol == ProtocolVariant.Iso15118_20
                                                    ? TlsProfiles.Iso20CipherSuites
                                                    : TlsProfiles.Iso2CipherSuites,
        };

    }


    /// <summary>
    /// The <b>station</b> side of TLS, for a reverse run: <c>V2G_INTEROP_TLS_SERVER=&lt;pfx&gt;[:password]</c>
    /// is the certificate our SECC presents to their car. Null (the default) leaves the listener plaintext.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The counterpart of <see cref="DevTlsOrNull"/>, and it arrived much later for a reason worth stating:
    /// a forward run can accept any certificate the peer offers, so TLS costs one environment variable. In
    /// reverse, <i>we</i> are the one being trusted, and a car checks the chain against its own anchors —
    /// so there is no permissive dev shortcut, and the only material that can work is the counterparty's
    /// own. This takes a path rather than generating anything: their PKI is theirs to issue.
    /// </para>
    /// <para>
    /// For tux-evse that is <c>mkcerts.sh</c>'s <c>_server.pem</c> / <c>_server_key.pem</c> bundled into a
    /// PKCS#12 — the very certificate their own EVSE binding serves, so their EVCC trusts it by
    /// construction rather than by our arrangement.
    /// </para>
    /// <para>
    /// <b>Mutual TLS is offered, not demanded</b>, unless <c>V2G_INTEROP_TLS_REQUIRE_CLIENT=1</c>: their
    /// EVCC config carries a client chain, but a station that <i>insists</i> on one turns "their car does
    /// not send it" into a failed handshake, which reads as a TLS defect rather than as the finding it is.
    /// When required, any client certificate is accepted — this proves the car <i>presented</i> one, which
    /// is the question; validating it against their root is a separate claim and would need their trust
    /// store, not ours.
    /// </para>
    /// </remarks>
    public static TlsOptions? ServerTlsOrNull(ProtocolVariant protocol)
    {

        var spec = Read("V2G_INTEROP_TLS_SERVER");
        if (String.IsNullOrWhiteSpace(spec))
            return null;

        var separator = spec.LastIndexOf(':');
        var (path, password) = separator > 1
                                   ? (spec[..separator], spec[(separator + 1)..])
                                   : (spec, (String?) null);

        var contents = X509CertificateLoader.LoadPkcs12CollectionFromFile(path, password,
                                                                          X509KeyStorageFlags.Exportable);
        var leaf     = contents.FirstOrDefault(c => c.HasPrivateKey)
                           ?? throw new ArgumentException(
                                  $"V2G_INTEROP_TLS_SERVER: no certificate in '{path}' carries a private key.");
        var chain    = new X509Certificate2Collection(
                           contents.Where(c => !ReferenceEquals(c, leaf)).ToArray());

        var requireClient = Read("V2G_INTEROP_TLS_REQUIRE_CLIENT") == "1";

        TestContext.Out.WriteLine(
            $"TLS (station): presenting {leaf.Subject} (+{chain.Count} chain certificate(s)), " +
            $"{(protocol == ProtocolVariant.Iso15118_20 ? "TLS 1.3" : "TLS 1.2")}" +
            (requireClient ? ", requiring a client certificate (accept-any)" : ""));

        // Accept-any, and say whose certificate arrived — the peer's identity is the evidence a mutual
        // handshake produces, and reading it here rather than off the SslStream is what makes it
        // backend-independent: the BouncyCastle path hands the peer's DER to exactly this callback and
        // has no SslStream to interrogate afterwards.
        RemoteCertificateValidationCallback? acceptAnyClient = null;
        if (requireClient)
            acceptAnyClient = (_, certificate, _, _) =>
            {
                try
                {
                    TestContext.Progress.WriteLine(
                        $"TLS: their client certificate is {certificate?.Subject ?? "(none)"}.");
                }
                catch
                { }
                return true;
            };

        return new TlsOptions
        {
            ServerCertificate           = leaf,
            ServerCertificateChain      = chain.Count > 0 ? chain : null,
            RequireClientCertificate    = requireClient,
            ClientCertificateValidation = acceptAnyClient,
            // Pinned by protocol exactly as the client side is, and for the same reason: the profile is
            // the protocol's, not the peer's. Their GnuTLS priority string (SECURE128 minus the ancient
            // versions) spans 1.2 and 1.3, so it is our pin that decides which one a -2 session speaks.
            EnabledSslProtocols         = protocol == ProtocolVariant.Iso15118_20
                                              ? SslProtocols.Tls13
                                              : SslProtocols.Tls12,
            CipherSuites                = UnpinCipherSuites()
                                              ? null
                                              : protocol == ProtocolVariant.Iso15118_20
                                                    ? TlsProfiles.Iso20CipherSuites
                                                    : TlsProfiles.Iso2CipherSuites,
        };

    }


    /// <summary>
    /// <c>V2G_INTEROP_CONTRACT_ROOTS=&lt;pem|dir&gt;</c> — the MO roots <b>our station</b> holds a peer's
    /// Plug &amp; Charge contract chain against. Unset (the default) leaves the chain unvalidated.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Both `-2` and `-20` stations have carried a <c>ContractChainValidator</c> for as long as they have
    /// verified signatures, and no interop run could reach it — so every inbound Plug &amp; Charge result
    /// this project has recorded says <i>the signature verified against the leaf the car presented</i> and
    /// nothing about who issued that leaf. <see cref="ChainResult.NotConfigured"/> keeps the two apart on
    /// purpose, and the run notes print it, but "not checked" is a weaker claim than it reads.
    /// </para>
    /// <para>
    /// The anchor is the counterparty's, like every other credential in a reverse run: EVerest's own
    /// <c>ca/mo/MO_ROOT_CA.pem</c> is what their car's contract chains to. Added 2026-08-15, when the
    /// first reverse `-2` session met a car that switches to Contract as soon as the transport is TLS.
    /// </para>
    /// </remarks>
    public static V2GChainValidator? ContractRootsOrNull()
    {
        var path = Read("V2G_INTEROP_CONTRACT_ROOTS");
        return String.IsNullOrWhiteSpace(path)
                   ? null
                   : TrustRoots.Load(path!, "V2G_INTEROP_CONTRACT_ROOTS");
    }


    /// <summary>
    /// <c>V2G_INTEROP_TLS_SUITES=platform</c>: negotiate whatever the platform and the peer agree on
    /// instead of the protocol's pinned suite list.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A deliberate deviation, spelled as one, because the unpinned state is exactly what
    /// <c>TlsOptions.CipherSuites</c> warns about — and it exists because a run met the case the warning
    /// does not cover: a counterparty whose profile contains <b>none</b> of the standard's suites.
    /// </para>
    /// <para>
    /// tux-evse ship <c>SECURE128:-VERS-SSL3.0:-VERS-TLS1.0:-ARCFOUR-128:+PSK:+DHE-PSK</c> in both their
    /// EVCC and EVSE configs. For ECDHE/ECDSA that GnuTLS list offers AES-GCM, AES-CCM and ChaCha20 —
    /// and neither <c>TLS_ECDHE_ECDSA_WITH_AES_128_CBC_SHA256</c> nor
    /// <c>TLS_ECDH_ECDSA_WITH_AES_128_CBC_SHA256</c>, which are the two ISO 15118-2 prescribes. Pinned to
    /// the profile, our station and their car share no suite at all and the handshake ends in
    /// <c>no shared cipher</c> — which is the finding, not a setup mistake. Unpinning is how the run gets
    /// past TLS to test everything above it; the conformance claim about suites is then simply not made.
    /// </para>
    /// </remarks>
    public static Boolean UnpinCipherSuites()
        => Read("V2G_INTEROP_TLS_SUITES") == "platform";


    private static Boolean IsSelfSigned(X509Certificate2 certificate)
        => certificate.SubjectName.RawData.AsSpan().SequenceEqual(certificate.IssuerName.RawData);


    /// <summary>
    /// Writes what the handshake actually settled on into the run output, and — where an ISO 15118-20
    /// offer is about to go out over a connection that may not carry it — says that too.
    /// </summary>
    /// <remarks>
    /// <para>
    /// <b>This line is the fix.</b> On 2026-08-06 this fixture offered both protocols over a connection
    /// that had negotiated TLS 1.2, EVerest's <c>IsoMux</c> selected the <c>-20</c> entry, and 60 exchanges
    /// later the run was written up as a success. `[V2G20-1237]` forbids the car to offer `-20` there and
    /// `[V2G20-2356]` forbids the station to select it; the station's half is filed
    /// (<c>docs/reports/everest-isomux.md</c>, §2) and the car's was ours. Nothing in the
    /// transcript said so, which is why it took two days and the arrival of the requirement text to notice.
    /// </para>
    /// <para>
    /// It <b>reports and proceeds</b> rather than refusing, and returns <see cref="TransportSecurity.Unknown"/>
    /// to stand the rule down in the handshake. Most of this matrix runs <c>-20</c> over plain TCP on
    /// purpose and a fixture that refused would delete it — the defect was never the plain-TCP run, it was
    /// the silence. The two runnable peers (<c>evcc</c>, <c>secc</c>) do the same thing for the same reason.
    /// </para>
    /// </remarks>
    public static TransportSecurity ReportTransport(Stream socket, ProtocolVariant protocol, Boolean offersIso20 = false)
    {

        // Named by role, not by side. `RemoteCertificate` is the server's in a forward run and the *car's*
        // in a reverse one, so a fixed wording labels a vehicle certificate "server" — which is what this
        // line did on 2026-08-14, the first time it ever ran on the station side of a TLS session.
        if (socket is SslStream { IsAuthenticated: true } ssl)
            TestContext.Out.WriteLine(
                $"TLS: {ssl.SslProtocol}, {ssl.NegotiatedCipherSuite}" +
                (ssl.RemoteCertificate is { } peer
                     ? $", {(ssl.IsServer ? "their car" : "their station")} {peer.Subject}"
                     : "") +
                (ssl.LocalCertificate is { } own
                     ? $", we presented {own.Subject}" + (ssl.IsServer ? "" : " (mutual)")
                     : ""));

        var transport = Iso20Transport.Of(socket);

        if ((protocol == ProtocolVariant.Iso15118_20 || offersIso20) && !Iso20Transport.MayCarryIso20(transport))
        {
            TestContext.Out.WriteLine(
                $"SAP: ISO 15118-20 on {Iso20Transport.Describe(transport)} — [V2G20-1237] (car) and "
              + "[V2G20-2356] (station) both forbid it, Table 5 puts -20 in the TLS 1.3 row alone. "
              + "This run does it anyway, deliberately; the claim it supports is not a conformance claim.");
            return TransportSecurity.Unknown;
        }

        return transport;

    }

}
