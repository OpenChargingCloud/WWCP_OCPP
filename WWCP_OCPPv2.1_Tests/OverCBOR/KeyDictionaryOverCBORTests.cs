/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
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

#region Usings

using NUnit.Framework;
using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.OverCBOR
{

    /// <summary>
    /// Tests for the hybrid CBOR key dictionary (white paper "OCPP over CBOR and
    /// Metrological CBOR (mCBOR)", Decision D2): lossless hybrid compaction/expansion,
    /// preservation of tagged CBOR items (Tag 44252, Tag 1, Tag 4, Tag 18 COSE_Sign1),
    /// security checks against unknown or duplicate keys, COSE signature invariance,
    /// and live end-to-end WebSocket "ocpp2.1cbor" exchanges.
    /// </summary>
    [TestFixture]
    public class KeyDictionaryOverCBORTests
    {

        #region Dictionary_RoundtripsThroughJSONAndCBOR_WithDeterministicId()

        [Test]
        public void Dictionary_RoundtripsThroughJSONAndCBOR_WithDeterministicId()
        {

            var dict = CBORKeyDictionary.DefaultOCPP21;

            Assert.That(dict.Id,    Does.StartWith("sha256:"));
            Assert.That(dict.Id.Length, Is.EqualTo("sha256:".Length + 64));
            Assert.That(dict.Count, Is.GreaterThanOrEqualTo(60));

            // Hash mismatch in declared dictionaryId is rejected.
            var tampered = dict.ToJSON();
            tampered["dictionaryId"] = "sha256:" + new String('0', 64);
            Assert.That(CBORKeyDictionary.TryParse(tampered, out _, out var mismatchError), Is.False);
            Assert.That(mismatchError, Does.Contain("does not match"));

            Assert.That(CBORKeyDictionary.TryParse(dict.ToJSON(), out var fromJSON, out var jsonError), Is.True, jsonError);
            Assert.That(CBORKeyDictionary.TryParse(dict.ToCBOR(), out var fromCBOR, out var cborError), Is.True, cborError);

            Assert.Multiple(() => {
                Assert.That(fromJSON!.Id,    Is.EqualTo(dict.Id));
                Assert.That(fromJSON.Count,  Is.EqualTo(dict.Count));
                Assert.That(fromCBOR!.Id,    Is.EqualTo(dict.Id));
                Assert.That(fromCBOR.Count,  Is.EqualTo(dict.Count));
                Assert.That(fromJSON.IdToKey[0], Is.EqualTo("value"));
                Assert.That(fromCBOR.IdToKey[0], Is.EqualTo("value"));
            });

            // Duplicate id and duplicate key are refused.
            Assert.Throws<ArgumentException>(() => new CBORKeyDictionary([ new (0, "value"), new (0, "context") ]));
            Assert.Throws<ArgumentException>(() => new CBORKeyDictionary([ new (0, "value"), new (1, "value")   ]));
            Assert.Throws<ArgumentException>(() => new CBORKeyDictionary([ new (0, "")                          ]));

        }

        #endregion

        #region HybridCompaction_PreservesUnmappedKeysAndTaggedValues_AndSavesBytes()

        /// <summary>
        /// Compacting a real OCPP 2.1 MeterValuesRequest replaces schema keys with
        /// 1- and 2-byte integers, keeps unmapped customData keys as UTF-8 text strings,
        /// leaves Tag 44252 (including its internal uncertainty map) and Tag 1 timestamps
        /// byte-for-byte untouched, and expands back identically.
        /// </summary>
        [Test]
        public void HybridCompaction_PreservesUnmappedKeysAndTaggedValues_AndSavesBytes()
        {

            var dict = CBORKeyDictionary.DefaultOCPP21;

            var timestamp = new DateTimeOffset(2026, 11, 15, 12, 0, 0, TimeSpan.Zero);

            var customData = CustomData.Parse(JObject.Parse("""
                {
                    "vendorId":        "GraphDefined",
                    "myCustomCounter": 42,
                    "myNestedObject":  { "value": 99, "customFlag": true }
                }
                """));

            var request = new MeterValuesRequest(
                              Destination: SourceRouting.CSMS,
                              EVSEId:      EVSE_Id.Parse(1),
                              MeterValues: [
                                  new MeterValue(
                                      timestamp,
                                      [
                                          new SampledValue(1234.560m, ReadingContext.SamplePeriodic, Measurand.Energy_Active_Import_Register, UnitOfMeasure: UnitsOfMeasure.kWh()),
                                          new SampledValue(  11.04m,  ReadingContext.SamplePeriodic, Measurand.Power_Active_Import,           UnitOfMeasure: UnitsOfMeasure.kW()),
                                          new SampledValue(  16.0m,   ReadingContext.SamplePeriodic, Measurand.Current_Import, Phases.L1,     UnitOfMeasure: UnitsOfMeasure.Amperes()),
                                          new SampledValue( 230.4m,   ReadingContext.SamplePeriodic, Measurand.Voltage,        Phases.L1_N,   UnitOfMeasure: UnitsOfMeasure.Voltage())
                                      ]
                                  )
                              ],
                              CustomData:  customData
                          );

            var canonicalCBOR  = request.ToCBOR();
            var canonicalBytes = canonicalCBOR.ToByteArray();

            var compactedCBOR  = dict.Compact(canonicalCBOR);
            var compactedBytes = compactedCBOR.ToByteArray();

            Assert.Multiple(() => {

                // Significant wire savings on top of text-key mCBOR.
                Assert.That(compactedBytes.Length, Is.LessThan(canonicalBytes.Length));
                Assert.That(CBORKeyDictionary.ContainsCompactKeys(canonicalCBOR), Is.False);
                Assert.That(CBORKeyDictionary.ContainsCompactKeys(compactedCBOR), Is.True);

                // Hybrid check: customData is under compact key 22, vendorId under 55,
                // while unmapped "myCustomCounter" stays a UTF-8 text key!
                Assert.That(compactedCBOR.TryGetValue(CBORValue.FromUInt64(22), out var cdMap), Is.True);
                Assert.That(cdMap.TryGetValue(CBORValue.FromUInt64(55), out var vendor),        Is.True);
                Assert.That(vendor.TryGetText(out var vendorText) && vendorText == "GraphDefined", Is.True);
                Assert.That(cdMap.TryGetValue(CBORValue.FromText("myCustomCounter"), out var counter), Is.True);
                Assert.That(counter.TryGetUInt64(out var n) && n == 42, Is.True);

            });

            // Exact byte-for-byte restoration upon expansion.
            Assert.That(dict.TryExpand(CBORValue.Parse(compactedBytes), out var expandedCBOR, out var error), Is.True, error);
            Assert.That(expandedCBOR.ToByteArray(), Is.EqualTo(canonicalBytes));

            // Tagged MetrologicalValue with internal integer-keyed GUM uncertainty map stays untouched!
            var readingWithUncertainty = new MetrologicalValue(
                                             1234.567m,
                                             org.GraphDefined.Vanaheimr.MetrologicalCBOR.UnitOfMeasure.WattHour,
                                             SIPrefix.Kilo,
                                             new MeasurementUncertainty(12.3m, 2, 0.95, UncertaintyDistribution.Normal)
                                         ).ToCBOR();

            var wrapped = CBORValue.FromMap([ new KeyValuePair<CBORValue, CBORValue>(CBORValue.FromText("value"), readingWithUncertainty) ]);
            var wrappedCompact = dict.Compact(wrapped);
            Assert.That(wrappedCompact.TryGetValue(CBORValue.FromUInt64(0), out var innerValue), Is.True);
            Assert.That(innerValue.ToByteArray(), Is.EqualTo(readingWithUncertainty.ToByteArray()));

        }

        #endregion

        #region TryExpand_RejectsUnknownKeyId_AndDuplicateKeyCollision()

        [Test]
        public void TryExpand_RejectsUnknownKeyId_AndDuplicateKeyCollision()
        {

            var dict = CBORKeyDictionary.DefaultOCPP21;

            // Unknown integer key id 999.
            var withUnknown = CBORValue.FromMap([
                                  new KeyValuePair<CBORValue, CBORValue>(CBORValue.FromUInt64(999), CBORValue.FromUInt64(1))
                              ]);

            Assert.That(dict.TryExpand(withUnknown, out _, out var unknownError), Is.False);
            Assert.That(unknownError, Does.Contain("999"));

            // Crafted collision: BOTH integer key 0 ("value") AND literal text key "value" in the same map.
            var withCollision = CBORValue.FromMap([
                                    new KeyValuePair<CBORValue, CBORValue>(CBORValue.FromUInt64(0),       CBORValue.FromUInt64(1)),
                                    new KeyValuePair<CBORValue, CBORValue>(CBORValue.FromText("value"),   CBORValue.FromUInt64(2))
                                ]);

            Assert.That(dict.TryExpand(withCollision, out _, out var collisionError), Is.False);
            Assert.That(collisionError, Does.Contain("Duplicate key"));

        }

        #endregion

        #region COSESignature_SurvivesHybridDictionaryCompactionAndExpansion()

        /// <summary>
        /// A detached COSE_Sign1 (Tag 18) signs the canonical text-key mCBOR of a
        /// message. Compacting the message with a key dictionary leaves the Tag 18
        /// signature untouched, shrinks the wire payload, and verifies cleanly once
        /// expanded back to canonical mCBOR.
        /// </summary>
        [Test]
        public void COSESignature_SurvivesHybridDictionaryCompactionAndExpansion()
        {

            var dict       = CBORKeyDictionary.DefaultOCPP21;
            var keyPair    = ECCKeyPair.GenerateKeys()!;
            var dest       = SourceRouting.To(NetworkingNode_Id.Parse("cs01"));
            var requestId  = Request_Id.Parse("4711");

            var signer = new SignaturePolicy {
                             Formats       = SignatureFormats.COSE,
                             CBORPayloadOf = OCPPMessagesAsCBOR.SignedPayloadOf
                         };

            var verifier = new SignaturePolicy {
                               Formats       = SignatureFormats.COSE,
                               CBORPayloadOf = OCPPMessagesAsCBOR.SignedPayloadOf
                           }.AddVerificationRules([
                               new VerificationRule(ResetRequest.DefaultJSONLDContext, 1, VerificationRuleActions.VerifyAll, keyPair)
                           ]);

            var request = new ResetRequest(dest, ResetType.Immediate, RequestId: requestId);

            Assert.That(signer.SignRequestMessage(request, request.ToJSON(true), out var signError, keyPair.ToSignInfo1()),
                        Is.True, signError);

            Assert.That(OCPPMessagesAsCBOR.TryRequestToCBOR("Reset", request.ToJSON(false), requestId, dest, NetworkPath.Empty, out var canonicalCBOR, out _, out var toCborError),
                        Is.True, toCborError);

            var compactedCBOR = dict.Compact(canonicalCBOR);

            Assert.Multiple(() => {
                Assert.That(compactedCBOR.ToByteArray().Length, Is.LessThan(canonicalCBOR.ToByteArray().Length));
                // Key 23 is "signatures", holding the untouched Tag 18 COSE_Sign1.
                Assert.That(compactedCBOR.TryGetValue(CBORValue.FromUInt64(23), out var sigArray), Is.True);
                Assert.That(sigArray.AsArray()[0].HasTag(CBORTag.COSESign1), Is.True);
            });

            // Expand back and parse + verify COSE_Sign1 end-to-end.
            Assert.That(dict.TryExpand(CBORValue.Parse(compactedCBOR.ToByteArray()), out var expandedCBOR, out var expandError),
                        Is.True, expandError);

            Assert.That(OCPPMessagesAsCBOR.TryRequestToJSON("Reset", expandedCBOR, requestId, dest, NetworkPath.Empty, out var restoredJSON, out _, out var toJsonError),
                        Is.True, toJsonError);

            var received = ResetRequest.Parse(restoredJSON!, requestId, dest, NetworkPath.Empty);

            Assert.That(verifier.VerifyRequestMessage(received, received.ToJSON(true), out var verifyError, received.ToJSON(false)),
                        Is.True, verifyError);
            Assert.That(received.Signatures.Single().Status, Is.EqualTo(VerificationStatus.ValidSignature));

        }

        #endregion

    }


    /// <summary>
    /// Live end-to-end WebSocket "ocpp2.1cbor" tests with CBORKeyDictionary active on
    /// both Charging Station and CSMS (including COSE_Sign1 end-to-end verification).
    /// </summary>
    [TestFixture]
    public class LiveKeyDictionaryOverCBORTests : AChargingStationTests
    {

        protected override MessageEncodings Encoding         => MessageEncodings.CBOR;
        protected override SignatureFormats SignatureFormats => SignatureFormats.COSE;

        [Test]
        public async Task BootNotificationAndMeterValues_CrossWireWithCompactIntegerKeys()
        {

            OverCBOR.AgreedOnCBOR(chargingStation1);

            var dict = CBORKeyDictionary.DefaultOCPP21;

            chargingStation1!.OCPP.DefaultCBORKeyDictionary = dict;
            testCSMS1!.       OCPP.DefaultCBORKeyDictionary = dict;

            // 1. BootNotification over compacted CBOR.
            var bootResponse = await chargingStation1.OCPP.OUT.BootNotification(
                                         new BootNotificationRequest(
                                             Destination:     SourceRouting.CSMS,
                                             ChargingStation: new OCPPv2_1.ChargingStation(
                                                                  Model:      "SingleSocketCharger",
                                                                  VendorName: "GraphDefined"
                                                              ),
                                             Reason:          BootReason.PowerUp
                                         )
                                     );

            Assert.That(bootResponse.Status, Is.EqualTo(RegistrationStatus.Accepted));

            // 2. MeterValues with Tag 44252 readings and customData over compacted CBOR.
            var mvResponse = await chargingStation1.OCPP.OUT.MeterValues(
                                       new MeterValuesRequest(
                                           Destination: SourceRouting.CSMS,
                                           EVSEId:      EVSE_Id.Parse(1),
                                           MeterValues: [
                                               new MeterValue(
                                                   Timestamp.Now,
                                                   [
                                                       new SampledValue(1234.560m, ReadingContext.SamplePeriodic, Measurand.Energy_Active_Import_Register, UnitOfMeasure: UnitsOfMeasure.kWh()),
                                                       new SampledValue(  11.04m,  ReadingContext.SamplePeriodic, Measurand.Power_Active_Import,           UnitOfMeasure: UnitsOfMeasure.kW())
                                                   ]
                                               )
                                           ],
                                           CustomData:  CustomData.Parse(JObject.Parse("""{ "vendorId": "GraphDefined", "unmappedKey": "keptAsText" }"""))
                                       )
                                   );

            Assert.That(mvResponse.Result.ResultCode, Is.EqualTo(ResultCode.OK));

            // 3. Removing the CSMS dictionary while the station sends compact keys causes a clean FormationViolation!
            testCSMS1.OCPP.DefaultCBORKeyDictionary = null;

            var rejected = await chargingStation1.OCPP.OUT.BootNotification(
                                     new BootNotificationRequest(
                                         Destination:     SourceRouting.CSMS,
                                         ChargingStation: new OCPPv2_1.ChargingStation(
                                                              Model:      "SingleSocketCharger",
                                                              VendorName: "GraphDefined"
                                                          ),
                                         Reason:          BootReason.PowerUp
                                     )
                                 );

            Assert.That(rejected.Result.ResultCode, Is.EqualTo(ResultCode.FormationViolation));

        }

        [Test]
        public async Task NativeKeyDictionaryLifecycle_SetListGetReactivateAndRemove_OverLiveCBOR()
        {

            OverCBOR.AgreedOnCBOR(chargingStation1);

            var stationId = SourceRouting.To(chargingStation1!.Id);
            var expected  = CBORKeyDictionary.DefaultOCPP21;

            // 1. Initially empty, canonical text keys.
            var initialList = await testCSMS1!.OCPP.OUT.ListKeyDictionaries(new ListKeyDictionariesRequest(stationId));
            Assert.That(initialList.ActiveDictionaryId, Is.Null);
            Assert.That(initialList.Dictionaries,       Is.Empty);

            // 2. CSMS pushes SetKeyDictionary(keys) -> both sides sync automatically!
            var setRes = await testCSMS1.OCPP.OUT.SetKeyDictionary(
                             new SetKeyDictionaryRequest(stationId, expected.IdToKey)
                         );

            Assert.Multiple(() => {
                Assert.That(setRes.Status,       Is.EqualTo(GenericStatus.Accepted));
                Assert.That(setRes.DictionaryId, Is.EqualTo(expected.Id));
            });

            // 3. Exchange live traffic over the negotiated dictionary (with COSE_Sign1!).
            var bootRes = await chargingStation1.OCPP.OUT.BootNotification(
                              new BootNotificationRequest(
                                  Destination:     SourceRouting.CSMS,
                                  ChargingStation: new OCPPv2_1.ChargingStation("SingleSocketCharger", "GraphDefined"),
                                  Reason:          BootReason.PowerUp
                              )
                          );
            Assert.That(bootRes.Status, Is.EqualTo(RegistrationStatus.Accepted));

            var mvRes = await chargingStation1.OCPP.OUT.MeterValues(
                            new MeterValuesRequest(
                                Destination: SourceRouting.CSMS,
                                EVSEId:      EVSE_Id.Parse(1),
                                MeterValues: [
                                    new MeterValue(
                                        Timestamp.Now,
                                        [
                                            new SampledValue(1234.560m, ReadingContext.SamplePeriodic, Measurand.Energy_Active_Import_Register, UnitOfMeasure: UnitsOfMeasure.kWh()),
                                            new SampledValue(  11.04m,  ReadingContext.SamplePeriodic, Measurand.Power_Active_Import,           UnitOfMeasure: UnitsOfMeasure.kW())
                                        ]
                                    )
                                ]
                            )
                        );
            Assert.That(mvRes.Result.ResultCode, Is.EqualTo(ResultCode.OK));

            // 4. ListKeyDictionaries reports SHA-256 id + real live usage telemetry!
            var listAfterTraffic = await testCSMS1.OCPP.OUT.ListKeyDictionaries(new ListKeyDictionariesRequest(stationId));

            Assert.Multiple(() => {
                Assert.That(listAfterTraffic.ActiveDictionaryId, Is.EqualTo(expected.Id));
                Assert.That(listAfterTraffic.Dictionaries.Count(), Is.EqualTo(1));

                var info = listAfterTraffic.Dictionaries.Single();
                Assert.That(info.DictionaryId,      Is.EqualTo(expected.Id));
                Assert.That(info.KeyCount,          Is.EqualTo((UInt32) expected.Count));
                Assert.That(info.Active,            Is.True);
                Assert.That(info.MessagesCompacted, Is.GreaterThanOrEqualTo(2UL));
                Assert.That(info.BytesSaved,        Is.GreaterThan(0UL));
                Assert.That(info.LastUsedAt,        Is.Not.Null);
            });

            // 5. GetKeyDictionary(id) retrieves the full key map.
            var getRes = await testCSMS1.OCPP.OUT.GetKeyDictionary(new GetKeyDictionaryRequest(stationId, expected.Id));
            Assert.Multiple(() => {
                Assert.That(getRes.Status,          Is.EqualTo(GenericStatus.Accepted));
                Assert.That(getRes.Dictionary,      Is.Not.Null);
                Assert.That(getRes.Dictionary!.Id,  Is.EqualTo(expected.Id));
                Assert.That(getRes.Dictionary.Count, Is.EqualTo(expected.Count));
            });

            // 6. Deactivate without removing (reverts to text keys, stays cached).
            var deactivateRes = await testCSMS1.OCPP.OUT.SetKeyDictionary(new SetKeyDictionaryRequest(stationId));
            Assert.That(deactivateRes.Status,       Is.EqualTo(GenericStatus.Accepted));
            Assert.That(deactivateRes.DictionaryId, Is.Null);

            var listDeactivated = await testCSMS1.OCPP.OUT.ListKeyDictionaries(new ListKeyDictionariesRequest(stationId));
            Assert.That(listDeactivated.ActiveDictionaryId,          Is.Null);
            Assert.That(listDeactivated.Dictionaries.Single().Active, Is.False);

            // 7. Re-activate purely by SHA-256 id (no key table re-transmission!).
            var reactivateRes = await testCSMS1.OCPP.OUT.SetKeyDictionary(new SetKeyDictionaryRequest(stationId, DictionaryId: expected.Id));
            Assert.That(reactivateRes.Status,       Is.EqualTo(GenericStatus.Accepted));
            Assert.That(reactivateRes.DictionaryId, Is.EqualTo(expected.Id));

            // 8. RemoveKeyDictionary(id) deactivates & deletes from cache; subsequent GetKeyDictionary is NotFound.
            var removeRes = await testCSMS1.OCPP.OUT.RemoveKeyDictionary(new RemoveKeyDictionaryRequest(stationId, expected.Id));
            Assert.That(removeRes.Status, Is.EqualTo(GenericStatus.Accepted));

            var getAfterRemove = await testCSMS1.OCPP.OUT.GetKeyDictionary(new GetKeyDictionaryRequest(stationId, expected.Id));
            Assert.That(getAfterRemove.Status,                  Is.EqualTo(GenericStatus.Rejected));
            Assert.That(getAfterRemove.StatusInfo?.ReasonCode,  Is.EqualTo("NotFound"));

            var listAfterRemove = await testCSMS1.OCPP.OUT.ListKeyDictionaries(new ListKeyDictionariesRequest(stationId));
            Assert.That(listAfterRemove.ActiveDictionaryId, Is.Null);
            Assert.That(listAfterRemove.Dictionaries,       Is.Empty);

            // Plain text-key CBOR traffic continues working cleanly after removal.
            var finalBoot = await chargingStation1.OCPP.OUT.BootNotification(
                                new BootNotificationRequest(
                                    Destination:     SourceRouting.CSMS,
                                    ChargingStation: new OCPPv2_1.ChargingStation("SingleSocketCharger", "GraphDefined"),
                                    Reason:          BootReason.PowerUp
                                )
                            );
            Assert.That(finalBoot.Status, Is.EqualTo(RegistrationStatus.Accepted));

        }

    }

}
