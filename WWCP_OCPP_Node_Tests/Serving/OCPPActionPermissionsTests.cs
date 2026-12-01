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

using Newtonsoft.Json.Linq;

using NUnit.Framework;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node.Tests.Serving
{

    /// <summary>
    /// The catalogue of the actions of OCPP 2.1 and 1.6 the rights profiles of
    /// the logins are held against (round 2b of Node-Connections-Concept.md):
    /// every request in it, the support rights of a station meaning the same,
    /// and the entry that decides found as the signature policy finds it.
    /// </summary>
    public class OCPPActionPermissionsTests
    {

        #region (private static) RequestsOf(OneOfThem, ARequest)

        /// <summary>
        /// The actions of every request class of the assembly of the given one.
        /// </summary>
        private static IEnumerable<String> RequestsOf(Type  OneOfThem,
                                                      Type  ARequest)

            => OneOfThem.Assembly.GetTypes().
                   Where (type => type.IsClass && !type.IsAbstract && !type.IsGenericType &&
                                  type.Name.EndsWith("Request", StringComparison.Ordinal) &&
                                  IsARequest(type, ARequest)).
                   Select(type => type.Name[..^"Request".Length]).
                   Distinct();

        private static Boolean IsARequest(Type  Type,
                                          Type  ARequest)
        {

            for (var baseType = Type.BaseType; baseType is not null; baseType = baseType.BaseType)
                if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == ARequest)
                    return true;

            return false;

        }

        #endregion

        #region (private static) Deciding(Action, Payload)

        /// <summary>
        /// The entry that decides, as the signature policy finds it: the most
        /// specific one whose conditions all hold.
        /// </summary>
        private static ActionPermission? Deciding(String Action, JObject? Payload)

            => OCPPActionPermissions.All.
                   Where (permission => permission.Action == Action &&
                                        permission.Where.All(condition => condition.Matches(Payload))).
                   MaxBy (permission => permission.Where.Count);

        #endregion


        #region EveryRequest_IsInTheCatalogue()

        /// <summary>
        /// Every request of OCPP 2.1 and of OCPP 1.6 is in the catalogue: an
        /// action missing from it would be refused to every login but a full
        /// one, unseen.
        /// </summary>
        [Test]
        public void EveryRequest_IsInTheCatalogue()
        {

            var known    = OCPPActionPermissions.All.Select(permission => permission.Action).ToHashSet(StringComparer.Ordinal);

            var missing  = RequestsOf(typeof(OCPPv2_1.CSMS.ResetRequest), typeof(OCPPv2_1.ARequest<>)).
                               Concat(RequestsOf(typeof(OCPPv1_6.CS.ResetRequest), typeof(OCPPv1_6.ARequest<>))).
                               Where (action => !known.Contains(action)).
                               Distinct().
                               Order(StringComparer.Ordinal).
                               ToArray();

            Assert.That(missing, Is.Empty, $"Not in the catalogue: {String.Join(", ", missing)}");

        }

        #endregion

        #region EveryActionOfTheCatalogue_EndsInAnEntryWithoutConditions()

        /// <summary>
        /// Every action ends in an entry without conditions: a payload that is
        /// not read, or that none of the conditions fits, is decided all the
        /// same.
        /// </summary>
        [Test]
        public void EveryActionOfTheCatalogue_EndsInAnEntryWithoutConditions()
        {

            var withoutFallback = OCPPActionPermissions.All.
                                      GroupBy(permission => permission.Action).
                                      Where  (entries    => !entries.Any(entry => entry.Where.Count == 0)).
                                      Select (entries    => entries.Key).
                                      ToArray();

            Assert.That(withoutFallback, Is.Empty);

        }

        #endregion

        #region TheStationsSignerRoles_MeanTheSame()

        /// <summary>
        /// What a station asks of a signer, the catalogue asks of a login: the
        /// support rights of a local controller's login and of a station's role
        /// are the same.
        /// </summary>
        [Test]
        public void TheStationsSignerRoles_MeanTheSame()
        {

            foreach (var stations in ChargingStationActionPermissions.Default().
                                         Where(permission => permission.RefusedBecause is null &&
                                                             permission.Permissions.Count > 0))
            {

                var ours = OCPPActionPermissions.All.FirstOrDefault(permission => permission.Action == stations.Action &&
                                                                                  permission.Where.Count == stations.Where.Count &&
                                                                                  permission.Where.All(condition => stations.Where.Any(condition.SameAs)));

                Assert.That(ours,              Is.Not.Null,                             $"{stations.Action}: the station's entry is not in the catalogue.");
                Assert.That(ours!.Permissions, Is.EquivalentTo(stations.Permissions),  $"{stations.Action}: the catalogue asks otherwise.");

            }

        }

        #endregion

        #region TheEntryThatDecides_IsTheMostSpecific(...)

        /// <summary>
        /// The entry that decides is the most specific whose conditions hold:
        /// a reset once idle is the support's, any other reset the right that
        /// can do damage - of OCPP 1.6 as well -, a StatusNotification asked
        /// for is the support's, and a profile of a session, of either version,
        /// the session's.
        /// </summary>
        [TestCase("Reset",                  """{ "type": "OnIdle" }""",                                                          "reset:run")]
        [TestCase("Reset",                  """{ "type": "Immediate" }""",                                                       "reset-immediate:run")]
        [TestCase("Reset",                  """{ "type": "Soft" }""",                                                            "reset-immediate:run")]
        [TestCase("Reset",                  null,                                                                                "reset-immediate:run")]
        [TestCase("TriggerMessage",         """{ "requestedMessage": "StatusNotification" }""",                                  "state:run")]
        [TestCase("TriggerMessage",         """{ "requestedMessage": "Heartbeat" }""",                                           "node:run")]
        [TestCase("ExtendedTriggerMessage", """{ "requestedMessage": "SignChargePointCertificate" }""",                          "certificates:edit")]
        [TestCase("SetChargingProfile",     """{ "chargingProfile":    { "chargingProfilePurpose": "TxProfile" } }""",           "session:run")]
        [TestCase("SetChargingProfile",     """{ "csChargingProfiles": { "chargingProfilePurpose": "TxDefaultProfile" } }""",    "session:run")]
        [TestCase("SetChargingProfile",     """{ "csChargingProfiles": { "chargingProfilePurpose": "ChargePointMaxProfile" } }""","power:edit")]
        [TestCase("ClearChargingProfile",   """{ "chargingProfilePurpose": "TxProfile" }""",                                     "session:run")]
        [TestCase("UnlockConnector",        """{ "evseId": 1, "connectorId": 1 }""",                                             "unlock:run")]
        public void TheEntryThatDecides_IsTheMostSpecific(String   Action,
                                                          String?  Payload,
                                                          String   Needed)
        {

            var deciding = Deciding(Action, Payload is null ? null : JObject.Parse(Payload));

            Assert.That(deciding?.Permissions, Is.EqualTo(new[] { Needed }));

        }

        #endregion

        #region TheProfileOfAChargingProfileNotRead_NeedsBoth()

        [Test]
        public void TheProfileOfAChargingProfileNotRead_NeedsBoth()
        {

            Assert.That(Deciding("SetChargingProfile", null)?.Permissions, Is.EquivalentTo(new[] { "session:run", "power:edit" }));

        }

        #endregion

        #region ReadOnly_ReadsAndChangesNothing() / Support_ResetsUnlocksAndAsksForTheStatus()

        private static Boolean Covered(IReadOnlyList<String> Profile, ActionPermission Entry)

            => Entry.Permissions.All(needed => Profile.Any(held => SignerPermissions.Covers(held, needed)));

        /// <summary>
        /// Read only: Get*, Report*, Notify*, the status notifications and the
        /// log - and no Set*, no Reset, no RequestStart/StopTransaction.
        /// </summary>
        [Test]
        public void ReadOnly_ReadsAndChangesNothing()
        {

            var readOnly            = OCPPActionPermissions.ReadOnly.Inbound;

            // What a station says of a payment is the session's, not a report.
            var paymentsOfASession  = new[] { "NotifySettlement", "NotifyWebPaymentStarted", "NotifyWebPaymentFailed" };

            Assert.Multiple(() => {

                // Get15118EVCertificate gets an EV a certificate made: not read.
                foreach (var entry in OCPPActionPermissions.All.Where(entry => entry.Action.StartsWith("Get",    StringComparison.Ordinal) && entry.Action != "Get15118EVCertificate" ||
                                                                               entry.Action.StartsWith("Report", StringComparison.Ordinal) ||
                                                                               entry.Action.StartsWith("Notify", StringComparison.Ordinal) && !paymentsOfASession.Contains(entry.Action) ||
                                                                               entry.Action.EndsWith  ("StatusNotification", StringComparison.Ordinal)))
                    Assert.That(Covered(readOnly, entry), Is.True, $"{entry.Action} is not read.");

                foreach (var entry in OCPPActionPermissions.All.Where(entry => entry.Action.StartsWith("Set",    StringComparison.Ordinal) ||
                                                                               entry.Action is "Reset" or "RequestStartTransaction" or "RequestStopTransaction"
                                                                                            or "RemoteStartTransaction" or "RemoteStopTransaction"
                                                                                            or "TransactionEvent" or "UnlockConnector"))
                    Assert.That(Covered(readOnly, entry), Is.False, $"{entry.Action} is let through.");

                Assert.That(OCPPActionPermissions.ReadOnly.Outbound, Is.EqualTo(readOnly));

            });

        }

        /// <summary>
        /// Support: what reads, and reset, unlock and the status asked for - but
        /// no other trigger, nothing set and no session started.
        /// </summary>
        [Test]
        public void Support_ResetsUnlocksAndAsksForTheStatus()
        {

            var support = OCPPActionPermissions.Support.Inbound;

            Assert.Multiple(() => {
                Assert.That(Covered(support, Deciding("Reset",           JObject.Parse("""{ "type": "OnIdle" }"""))!),                       Is.True);
                Assert.That(Covered(support, Deciding("Reset",           JObject.Parse("""{ "type": "Immediate" }"""))!),                    Is.True);
                Assert.That(Covered(support, Deciding("UnlockConnector", null)!),                                                            Is.True);
                Assert.That(Covered(support, Deciding("TriggerMessage",  JObject.Parse("""{ "requestedMessage": "StatusNotification" }"""))!), Is.True);
                Assert.That(Covered(support, Deciding("GetVariables",    null)!),                                                            Is.True);
                Assert.That(Covered(support, Deciding("TriggerMessage",  JObject.Parse("""{ "requestedMessage": "Heartbeat" }"""))!),        Is.False);
                Assert.That(Covered(support, Deciding("SetVariables",    null)!),                                                            Is.False);
                Assert.That(Covered(support, Deciding("RequestStartTransaction", null)!),                                                    Is.False);
            });

        }

        #endregion

    }

}
