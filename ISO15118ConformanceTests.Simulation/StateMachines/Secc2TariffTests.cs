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

using System.Security.Cryptography;

using NUnit.Framework;

using cloud.charging.open.protocols.ISO15118_2;
using cloud.charging.open.protocols.ISO15118_2.Generated;
using cloud.charging.open.protocols.ISO15118.StateMachines;
using cloud.charging.open.protocols.ISO15118.StateMachines.Iso2;

namespace ISO15118ConformanceTests.Simulation.StateMachines
{
    /// <summary>
    /// The -2 smart-charging SECC path, direct (no socket): with a <c>TariffSignKey</c> the SASchedule
    /// offer becomes two tuples whose SalesTariffs are digitally signed into ONE response-header signature
    /// (§7.9.2.5, one reference per tariff), and the <c>PowerDeliveryReq(Start)</c> is validated — unknown
    /// tuple id → <c>FAILED_TariffSelectionInvalid</c>, ChargingProfile above PMax →
    /// <c>FAILED_ChargingProfileInvalid</c> ([V2G2-761]), both without advancing the phase.
    /// The honest validation ledger (live 2026-07-22, docs/interop-runs/2026-07-22-tariff): a Josev EVCC
    /// consumed our signed two-tuple offer, chose the cheaper tuple, and sent a PMax-shaped profile our
    /// validation accepted; and our EVCC live-verified a REAL MO-Sub-CA2-signed Josev SalesTariff. What
    /// has NO external checker is a tariff signed by US — Josev's EVCC carries tariff verification only as
    /// a code TODO. Since 2026-12-28 it has the form Josev's own has, that of [V2G2-1020]; before that it
    /// was signed over the grammar of the message set, and these tests were the only ones to like it.
    /// </summary>
    [TestFixture]
    public class Secc2TariffTests
    {
        // A real car echoes the SessionID the station assigned; before SessionSetup that id is still the
        // all-zero one, which is what a SessionSetupReq carries. Reading it off the station is what
        // makes these harnesses conformant peers rather than [V2G2-460] violators.
        private static V2G_Message Msg(Secc2 secc, BodyBaseType body) =>
            new(new MessageHeaderType(secc.SessionId, Notification: null, Signature: null), new BodyType(body));

        /// <summary>EIM session up to (and including) ChargeParameterDiscovery; returns the full response
        /// message — the tariff signature sits in its header.</summary>
        private static V2G_Message RunToChargeParams(Secc2 secc)
        {
            secc.Handle(Msg(secc, new SessionSetupReqType(new byte[] { 1, 2, 3, 4, 5, 6 })));
            secc.Handle(Msg(secc, new ServiceDiscoveryReqType(null, null)));
            secc.Handle(Msg(secc, new PaymentServiceSelectionReqType(PaymentOption.ExternalPayment,
                new SelectedServiceListType(new[] { new SelectedServiceType(1, null) }))));
            secc.Handle(Msg(secc, new AuthorizationReqType(null, null)));
            return secc.Handle(Msg(secc, new ChargeParameterDiscoveryReqType(null, EnergyTransferMode.AC_three_phase_core,
                new AC_EVChargeParameterType(null, PhysicalValue.Of(22_000, UnitSymbol.Wh),
                    new PhysicalValueType(0, UnitSymbol.V, 400), new PhysicalValueType(0, UnitSymbol.A, 32),
                    new PhysicalValueType(0, UnitSymbol.A, 6)))));
        }

        [Test]
        public void TariffOffer_TwoTuples_OneHeaderSignature_DigestsAndEcdsaVerify()
        {
            using var tariffKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var secc = new Secc2(PowerMode.Ac, TimeSpan.FromSeconds(60), TimeProvider.System) { TariffSignKey = tariffKey };

            var reply = RunToChargeParams(secc);
            var cpd = (ChargeParameterDiscoveryResType)reply.Body.BodyElement!;
            var offer = (SAScheduleListType)cpd.SASchedules!;

            Assert.That(offer.SAScheduleTuple, Has.Count.EqualTo(2));
            Assert.That(reply.Header.Signature, Is.Not.Null, "the tariff signature rides in the response header");

            var sig = reply.Header.Signature!;
            Assert.That(sig.SignedInfo.Reference, Has.Count.EqualTo(2), "one reference per SalesTariff");

            Assert.Multiple(() =>
            {
                // Each reference digest must match its tariff's re-encoded EXI fragment …
                foreach (var tuple in offer.SAScheduleTuple)
                {
                    var tariff = tuple.SalesTariff!;
                    var reference = sig.SignedInfo.Reference.Single(r => r.URI == "#" + tariff.Id);
                    var buf = new byte[2048];
                    Assert.That(Iso2Codec.EncodeFragment_SalesTariff(tariff, buf, out int n), Is.True);
                    Assert.That(V2GSignature.VerifyReference(reference, buf.AsSpan(0, n)), Is.True,
                        $"digest of {tariff.Id} must match");
                }
                // … and the signature must be over the SignedInfo as the schema of XMLDSig alone encodes it
                // ([V2G2-1020]), and not over the encoding of the message set.
                Assert.That(XmlDsigInterop2.VerifyStandaloneXmldsig(sig.SignedInfo, sig.SignatureValue.Value, tariffKey), Is.True);
                Assert.That(V2GSignature.Verify(sig.SignedInfo, sig.SignatureValue.Value, tariffKey), Is.False);
            });
        }

        [Test]
        public void PowerDelivery_UnknownTupleId_FailsTariffSelection_ThenValidChoicePasses()
        {
            using var tariffKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var secc = new Secc2(PowerMode.Ac, TimeSpan.FromSeconds(60), TimeProvider.System) { TariffSignKey = tariffKey };
            RunToChargeParams(secc);

            var bad = (PowerDeliveryResType)secc.Handle(
                Msg(secc, new PowerDeliveryReqType(ChargeProgress.Start, SAScheduleTupleID: 9, null, null))).Body.BodyElement!;
            Assert.That(bad.ResponseCode, Is.EqualTo(ResponseCode.FAILED_TariffSelectionInvalid));
            Assert.That(secc.ChargingProfileCheck!.TupleIdOk, Is.False);

            // The phase did not advance — a corrected choice still works.
            var good = (PowerDeliveryResType)secc.Handle(
                Msg(secc, new PowerDeliveryReqType(ChargeProgress.Start, SAScheduleTupleID: 2, null, null))).Body.BodyElement!;
            Assert.That(good.ResponseCode, Is.EqualTo(ResponseCode.OK));
            Assert.That(secc.ChargingProfileCheck!.TupleIdOk, Is.True);
        }

        [Test]
        public void PowerDelivery_ProfileAbovePMax_FailsChargingProfile_ThenShapedProfilePasses()
        {
            using var tariffKey = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var secc = new Secc2(PowerMode.Ac, TimeSpan.FromSeconds(60), TimeProvider.System) { TariffSignKey = tariffKey };
            var offer = (SAScheduleListType) ((ChargeParameterDiscoveryResType)
                            RunToChargeParams(secc).Body.BodyElement!).SASchedules!;

            // Tuple 2 caps the first 30 min at 7,360 W — 11 kW at t=0 violates it.
            var greedy = new ChargingProfileType(new[]
            {
                new ProfileEntryType(0, PhysicalValue.Of(11_000, UnitSymbol.W), null),
            });
            var bad = (PowerDeliveryResType)secc.Handle(
                Msg(secc, new PowerDeliveryReqType(ChargeProgress.Start, 2, greedy, null))).Body.BodyElement!;
            Assert.That(bad.ResponseCode, Is.EqualTo(ResponseCode.FAILED_ChargingProfileInvalid));
            Assert.That(secc.ChargingProfileCheck!.WithinPMax, Is.False);

            // A profile shaped to the PMax steps is accepted — and the steps are read back off the offer
            // rather than retyped, which is the whole lesson of the figures they carry. 7,400 and 22,000
            // stood here as literals until 2026-08-09; the second was a [V2G2-761] refusal waiting for a
            // car that asks for its physical 22,080 W, and a test spelling out the same rounded numbers as
            // the station could never have noticed.
            var steps = PMaxSteps(offer, tupleId: 2);
            Assert.That(steps, Is.EqualTo(new[] { 7_360m, 22_080m }),
                        "the offered PMax steps are 32 A on one phase and on three, at the 230 V the same "
                      + "response advertises — not the round numbers they resemble");

            var shaped = new ChargingProfileType(new[]
            {
                new ProfileEntryType(0,    PhysicalValue.Of(steps[0], UnitSymbol.W), null),
                new ProfileEntryType(1800, PhysicalValue.Of(steps[1], UnitSymbol.W), null),
            });
            var good = (PowerDeliveryResType)secc.Handle(
                Msg(secc, new PowerDeliveryReqType(ChargeProgress.Start, 2, shaped, null))).Body.BodyElement!;
            Assert.That(good.ResponseCode, Is.EqualTo(ResponseCode.OK));
            Assert.That(secc.ChargingProfileCheck!.WithinPMax, Is.True);
        }

        /// <summary>The PMax values of one offered tuple, in order — what an EV shapes its profile to.</summary>
        private static decimal[] PMaxSteps(SAScheduleListType offer, byte tupleId)
            => offer.SAScheduleTuple.Single(t => t.SAScheduleTupleID == tupleId)
                    .PMaxSchedule.PMaxScheduleEntry.Select(e => e.PMax.ToDecimal()).ToArray();

        [Test]
        public void NoTariffKey_KeepsPlainSingleTupleOffer_Unsigned()
        {
            var secc = new Secc2(PowerMode.Ac, TimeSpan.FromSeconds(60), TimeProvider.System);
            var reply = RunToChargeParams(secc);
            var offer = (SAScheduleListType)((ChargeParameterDiscoveryResType)reply.Body.BodyElement!).SASchedules!;

            Assert.Multiple(() =>
            {
                Assert.That(offer.SAScheduleTuple, Has.Count.EqualTo(1));
                Assert.That(offer.SAScheduleTuple[0].SalesTariff, Is.Null);
                Assert.That(reply.Header.Signature, Is.Null);
            });
        }


        /// <summary>
        /// The plain offer covers what an ordinary European charge point delivers, so a real car's
        /// ChargingProfile is accepted rather than refused just short of the target.
        /// </summary>
        /// <remarks>
        /// <para>
        /// A regression test for a real finding, and for the least dramatic kind of interop failure
        /// there is. The offer used to be a round 11,000 W; both sides of a captured Porsche Taycan 4S
        /// ask for 11,040 W — 3 × 230 V × 16 A — and [V2G2-761] refused the whole profile over 40 W,
        /// at <c>PowerDelivery</c>, the last message before charging would have begun
        /// (2026-08-07, <c>docs/interop-runs/2026-08-07-tux-porsche-ac</c>).
        /// </para>
        /// <para>
        /// Both halves matter. The first is the finding; the second keeps the enforcement honest,
        /// because an offer raised far enough to accept anything would make the check decorative.
        /// </para>
        /// </remarks>
        [Test]
        public void PlainOffer_AcceptsARealThreePhase16AProfile_AndStillRefusesOneWattMore()
        {
            var secc = new Secc2(PowerMode.Ac, TimeSpan.FromSeconds(60), TimeProvider.System);
            var reply = RunToChargeParams(secc);
            var offer = (SAScheduleListType)((ChargeParameterDiscoveryResType)reply.Body.BodyElement!).SASchedules!;

            Assert.That(offer.SAScheduleTuple[0].PMaxSchedule.PMaxScheduleEntry[0].PMax.ToDecimal(),
                        Is.EqualTo(11_040m),
                        "3 x 230 V x 16 A — the number a car recorded at a real charge point asks for");

            // One watt above the offer is still refused, or the check would mean nothing. Refused
            // first because a refusal does not advance the phase — an accepted one does.
            var greedy = new ChargingProfileType(new[]
            {
                new ProfileEntryType(0, PhysicalValue.Of(11_041, UnitSymbol.W), null),
            });
            var refused = (PowerDeliveryResType)secc.Handle(
                Msg(secc, new PowerDeliveryReqType(ChargeProgress.Start, 1, greedy, null))).Body.BodyElement!;

            Assert.That(refused.ResponseCode, Is.EqualTo(ResponseCode.FAILED_ChargingProfileInvalid));

            var real = new ChargingProfileType(new[]
            {
                new ProfileEntryType(0, PhysicalValue.Of(11_040, UnitSymbol.W), null),
            });
            var accepted = (PowerDeliveryResType)secc.Handle(
                Msg(secc, new PowerDeliveryReqType(ChargeProgress.Start, 1, real, null))).Body.BodyElement!;

            Assert.Multiple(() =>
            {
                Assert.That(accepted.ResponseCode, Is.EqualTo(ResponseCode.OK));
                Assert.That(secc.ChargingProfileCheck!.WithinPMax, Is.True);
            });
        }
    }
}
