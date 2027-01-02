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

using cloud.charging.open.protocols.ISO15118.EXI.Dispatch;
using cloud.charging.open.protocols.ISO15118_2.Generated;

namespace ISO15118ConformanceTests.Simulation.Interop;

/// <summary>
/// The fields an ISO 15118-2 resume is about, read off a recorded session: which id was asked for and
/// which was given (<c>[V2G2-740]</c>, <c>[V2G2-754]</c>), what the station offered and what the car took
/// (<c>[V2G2-741]</c>), and the energy, departure time and schedule that should have shrunk meanwhile
/// (<c>[V2G2-741]</c>…<c>[V2G2-743]</c>).
/// </summary>
/// <remarks>A resumed session completes whether or not any of this is right, so none of it shows in a
/// message sequence. The facts are listed and not judged: the reader compares two sessions.</remarks>
internal static class Iso2SessionFacts
{

    public static IReadOnlyList<String> Of(IReadOnlyList<Byte[]> evToStation, IReadOnlyList<Byte[]> stationToEv)
    {

        var facts = new List<String>();

        // Frame 0 is the SupportedAppProtocol handshake in both directions.
        foreach (var message in evToStation.Skip(1).Select(Decode).OfType<V2G_Message>())
            switch (message.Body.BodyElement)
            {

                case SessionSetupReqType:
                    facts.Add($"SessionSetupReq: id {Convert.ToHexString(message.Header.SessionID)}");
                    break;

                case PaymentServiceSelectionReqType selection:
                    facts.Add($"PaymentServiceSelectionReq: {selection.SelectedPaymentOption}");
                    break;

                case ChargeParameterDiscoveryReqType discovery:
                    facts.Add($"ChargeParameterDiscoveryReq: {discovery.RequestedEnergyTransferMode}, " +
                              $"DepartureTime {discovery.EVChargeParameter.DepartureTime?.ToString() ?? "absent"}, " +
                              discovery.EVChargeParameter switch
                              {
                                  AC_EVChargeParameterType ac => $"EAmount {Value(ac.EAmount)}",
                                  DC_EVChargeParameterType dc => $"EVEnergyRequest {Value(dc.EVEnergyRequest)}, SOC {dc.DC_EVStatus.EVRESSSOC} %",
                                  _                           => "no energy field",
                              });
                    break;

                case PowerDeliveryReqType delivery:
                    facts.Add($"PowerDeliveryReq: {delivery.ChargeProgress}, SAScheduleTupleID {delivery.SAScheduleTupleID}");
                    break;

                case SessionStopReqType stop:
                    facts.Add($"SessionStopReq: {stop.ChargingSession}");
                    break;

            }

        foreach (var message in stationToEv.Skip(1).Select(Decode).OfType<V2G_Message>())
            switch (message.Body.BodyElement)
            {

                case SessionSetupResType setup:
                    facts.Add($"SessionSetupRes: {setup.ResponseCode}, id {Convert.ToHexString(message.Header.SessionID)}");
                    break;

                case ServiceDiscoveryResType discovery:
                    facts.Add($"ServiceDiscoveryRes: {discovery.ResponseCode}, payment " +
                              $"[{String.Join(", ", discovery.PaymentOptionList.PaymentOption)}], energy " +
                              $"[{String.Join(", ", discovery.ChargeService.SupportedEnergyTransferMode.EnergyTransferMode)}]");
                    break;

                case ChargeParameterDiscoveryResType { SASchedules: SAScheduleListType schedules } parameters:
                    facts.Add($"ChargeParameterDiscoveryRes: {parameters.ResponseCode}, " +
                              String.Join("; ", schedules.SAScheduleTuple.Select(Tuple)));
                    break;

                case SessionStopResType stop:
                    facts.Add($"SessionStopRes: {stop.ResponseCode}");
                    break;

            }

        // A poll repeats itself; the first of each run of equals says it.
        return facts.Where((fact, i) => i == 0 || fact != facts[i - 1]).ToList();

    }


    private static String Tuple(SAScheduleTupleType tuple)
        => $"tuple {tuple.SAScheduleTupleID}: " + String.Join(", ", tuple.PMaxSchedule.PMaxScheduleEntry.Select(entry =>
               $"{Value(entry.PMax)} from " + (entry.TimeInterval is RelativeTimeIntervalType interval
                                                   ? $"{interval.Start} s" + (interval.Duration is { } duration ? $" for {duration} s" : "")
                                                   : "?")));

    private static String Value(PhysicalValueType? value)
        => value is null
               ? "absent"
               : FormattableString.Invariant($"{value.Value * Math.Pow(10, value.Multiplier):0.###} {value.Unit}");

    // 'object', not 'Object': the -2 schema has an xmldsig type of that name.
    private static object? Decode(Byte[] frame)
        => V2GTPDispatcher.TryDecode(frame, out _, out var message, out _) ? message : null;

}
