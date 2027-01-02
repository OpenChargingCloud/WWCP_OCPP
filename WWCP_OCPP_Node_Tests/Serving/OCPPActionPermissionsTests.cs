/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using cloud.charging.open.protocols.WWCP.Node.Logins;
using cloud.charging.open.protocols.WWCP.Node.Connections;
using cloud.charging.open.protocols.WWCP.Node.Serving;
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
        /// The actions whose request classes are not named after them, by the
        /// names of the classes without their suffix: a login asks for an
        /// action by the name it has on the wire.
        /// </summary>
        private static readonly Dictionary<String, String> ActionNames = new (StringComparer.Ordinal) {
            { "VATNumberValidation",      "VatNumberValidation"    },
            { "GetPeriodicEventStreams",  "GetPeriodicEventStream" }
        };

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
                   Select(name => ActionNames.GetValueOrDefault(name, name)).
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

        #region AChargePointsTicketMessages_AskWhatTheCatalogueAsks(Action)

        /// <summary>
        /// SetTicketIssuers and SetTicketStatus, messages of their own in OCPP 1.6
        /// as well, need of a signer of an OCPP 1.6 charge point what the catalogue
        /// asks of a login: "tickets:edit".
        /// </summary>
        [TestCase("SetTicketIssuers")]
        [TestCase("SetTicketStatus")]
        public void AChargePointsTicketMessages_AskWhatTheCatalogueAsks(String Action)
        {

            var chargePoints  = OCPPv1_6.CP.ChargePointActionPermissions.Default().
                                    FirstOrDefault(permission => permission.Action == Action);

            var ours          = OCPPActionPermissions.All.
                                    FirstOrDefault(permission => permission.Action == Action);

            Assert.That(chargePoints,               Is.Not.Null, $"{Action} is not in the charge point's table.");
            Assert.That(ours,                       Is.Not.Null, $"{Action} is not in the catalogue.");
            Assert.That(chargePoints!.Permissions,  Is.EquivalentTo(ours!.Permissions));
            Assert.That(chargePoints. Permissions,  Is.EquivalentTo(new[] { "tickets:edit" }));

        }

        #endregion

        #region AChargePointsChangeTransactionTariff_AsksWhatTheCatalogueAsks()

        /// <summary>
        /// ChangeTransactionTariff, a message of its own in OCPP 1.6 as well, needs
        /// of a signer of an OCPP 1.6 charge point what the catalogue asks of a
        /// login: "session:run".
        /// </summary>
        [Test]
        public void AChargePointsChangeTransactionTariff_AsksWhatTheCatalogueAsks()
        {

            var chargePoints  = OCPPv1_6.CP.ChargePointActionPermissions.Default().
                                    FirstOrDefault(permission => permission.Action == "ChangeTransactionTariff");

            var ours          = OCPPActionPermissions.All.
                                    FirstOrDefault(permission => permission.Action == "ChangeTransactionTariff");

            Assert.That(chargePoints,               Is.Not.Null, "ChangeTransactionTariff is not in the charge point's table.");
            Assert.That(ours,                       Is.Not.Null, "ChangeTransactionTariff is not in the catalogue.");
            Assert.That(chargePoints!.Permissions,  Is.EquivalentTo(ours!.Permissions));
            Assert.That(chargePoints. Permissions,  Is.EquivalentTo(new[] { "session:run" }));

        }

        #endregion

        #region AChargePointsSetDefaultTariff_AsksWhatTheCatalogueAsks()

        /// <summary>
        /// SetDefaultTariff, a message of its own in OCPP 1.6 as well, needs of a
        /// signer of an OCPP 1.6 charge point what the catalogue asks of a login:
        /// "tariffs:edit".
        /// </summary>
        [Test]
        public void AChargePointsSetDefaultTariff_AsksWhatTheCatalogueAsks()
        {

            var chargePoints  = OCPPv1_6.CP.ChargePointActionPermissions.Default().
                                    FirstOrDefault(permission => permission.Action == "SetDefaultTariff");

            var ours          = OCPPActionPermissions.All.
                                    FirstOrDefault(permission => permission.Action == "SetDefaultTariff");

            Assert.That(chargePoints,               Is.Not.Null, "SetDefaultTariff is not in the charge point's table.");
            Assert.That(ours,                       Is.Not.Null, "SetDefaultTariff is not in the catalogue.");
            Assert.That(chargePoints!.Permissions,  Is.EquivalentTo(ours!.Permissions));
            Assert.That(chargePoints. Permissions,  Is.EquivalentTo(new[] { "tariffs:edit" }));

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
        [TestCase("QueryModbus",            """{ "evseId": 1, "function": 3, "address": 40000, "count": 2 }""",                  "diagnostics:read")]
        [TestCase("QueryModbus",            """{ "evse": 1, "function": 4, "address": 30000, "count": 2 }""",                    "diagnostics:read")]
        [TestCase("QueryModbus",            """{ "evseId": 1, "function": 6, "address": 40094, "values": [ 1 ] }""",             "diagnostics:run")]
        [TestCase("QueryModbus",            """{ "evseId": 1, "function": 16, "address": 40094, "values": [ 1 ] }""",            "diagnostics:run")]
        [TestCase("QueryModbus",            """{ "evseId": 1, "function": 5, "address": 0 }""",                                  "diagnostics:run")]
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

        #region Presets of the peer roles

        private static String? Asks (RightsProfile Profile, String Action, String? Payload = null)
            => Profile.WhyNot(OCPPActionPermissions.All, Action, Payload is null ? null : JObject.Parse(Payload), MessageDirection.In);

        private static String? IsTold(RightsProfile Profile, String Action, String? Payload = null)
            => Profile.WhyNot(OCPPActionPermissions.All, Action, Payload is null ? null : JObject.Parse(Payload), MessageDirection.Out);

        /// <summary>
        /// One preset per role of a peer but Custom, by the ids
        /// Node-Connections-Concept.md section 3.6.2 gives them - and the
        /// primary's is everything.
        /// </summary>
        [Test]
        public void ThePeerPresets_AreOnePerRole()
        {

            Assert.Multiple(() => {

                Assert.That(OCPPActionPermissions.PeerPresets.Select(preset => preset.Id),
                            Is.EqualTo(new[] { "peer.primary", "peer.successor", "peer.observer", "peer.energyManager", "peer.service" }));

                Assert.That(OCPPActionPermissions.PeerPresets.Select(preset => preset.Protocol).Distinct(),
                            Is.EqualTo(new[] { ConnectionUse.OCPP }));

                Assert.That(Asks  (OCPPActionPermissions.PeerPrimary, "Reset", """{ "type": "Immediate" }"""), Is.Null);
                Assert.That(IsTold(OCPPActionPermissions.PeerPrimary, "Authorize"),                             Is.Null);

                // Not among the login's presets: written to no logins file.
                Assert.That(OCPPActionPermissions.Presets.Intersect(OCPPActionPermissions.PeerPresets), Is.Empty);

            });

        }

        /// <summary>
        /// A successor is told what the station reports, as copies - but asked
        /// for no Authorize, which goes to the owner -, reads, and installs its
        /// own; it sets nothing and resets nothing.
        /// </summary>
        [Test]
        public void ASuccessor_IsToldWhatIsReported_ButNoAuthorize()
        {

            var successor = OCPPActionPermissions.PeerSuccessor;

            Assert.Multiple(() => {
                Assert.That(IsTold(successor, "StatusNotification"),        Is.Null);
                Assert.That(IsTold(successor, "SecurityEventNotification"), Is.Null);
                Assert.That(IsTold(successor, "TransactionEvent"),          Is.Null);
                Assert.That(IsTold(successor, "StartTransaction"),          Is.Null);
                Assert.That(IsTold(successor, "SignCertificate"),           Is.Null);
                Assert.That(IsTold(successor, "Authorize"),                 Is.Not.Null);
                Assert.That(Asks  (successor, "GetVariables"),              Is.Null);
                Assert.That(Asks  (successor, "GetLog"),                    Is.Null);
                Assert.That(Asks  (successor, "TriggerMessage", """{ "requestedMessage": "Heartbeat" }"""), Is.Null);
                Assert.That(Asks  (successor, "InstallCertificate", """{ "certificateType": "CSMSRootCertificate" }"""), Is.Null);
                Assert.That(Asks  (successor, "SetVariables"),              Is.Not.Null);
                Assert.That(Asks  (successor, "RequestStartTransaction"),   Is.Not.Null);
            });

        }

        /// <summary>
        /// An observer is told status, security events and the transactions -
        /// no Authorize - and may ask nothing, not even to read.
        /// </summary>
        [Test]
        public void AnObserver_IsToldAndAsksNothing()
        {

            var observer = OCPPActionPermissions.PeerObserver;

            Assert.Multiple(() => {
                Assert.That(IsTold(observer, "BootNotification"),          Is.Null);
                Assert.That(IsTold(observer, "StatusNotification"),        Is.Null);
                Assert.That(IsTold(observer, "SecurityEventNotification"), Is.Null);
                Assert.That(IsTold(observer, "MeterValues"),               Is.Null);
                Assert.That(IsTold(observer, "Authorize"),                 Is.Not.Null);
                Assert.That(IsTold(observer, "SignCertificate"),           Is.Not.Null);
                Assert.That(Asks  (observer, "GetVariables"),              Is.Not.Null);
                Assert.That(Asks  (observer, "TriggerMessage", """{ "requestedMessage": "StatusNotification" }"""), Is.Not.Null);
            });

        }

        /// <summary>
        /// An energy manager is told status and meter values, asks for the
        /// composite schedule, and sets and clears the external constraints of
        /// the site - and no profile of a session or of the station.
        /// </summary>
        [Test]
        public void AnEnergyManager_SetsTheExternalConstraints_AndNoOtherProfile()
        {

            var energyManager = OCPPActionPermissions.PeerEnergyManager;

            Assert.Multiple(() => {
                Assert.That(IsTold(energyManager, "MeterValues"),          Is.Null);
                Assert.That(IsTold(energyManager, "StatusNotification"),   Is.Null);
                Assert.That(IsTold(energyManager, "NotifyChargingLimit"),  Is.Null);
                Assert.That(IsTold(energyManager, "TransactionEvent"),     Is.Not.Null);
                Assert.That(Asks  (energyManager, "GetCompositeSchedule"), Is.Null);
                Assert.That(Asks  (energyManager, "SetChargingProfile",   """{ "chargingProfile": { "chargingProfilePurpose": "ChargingStationExternalConstraints" } }"""), Is.Null);
                Assert.That(Asks  (energyManager, "ClearChargingProfile", """{ "chargingProfileCriteria": { "chargingProfilePurpose": "ChargingStationExternalConstraints" } }"""), Is.Null);
                Assert.That(Asks  (energyManager, "SetChargingProfile",   """{ "chargingProfile": { "chargingProfilePurpose": "TxProfile" } }"""), Is.Not.Null);
                Assert.That(Asks  (energyManager, "SetChargingProfile",   """{ "chargingProfile": { "chargingProfilePurpose": "ChargingStationMaxProfile" } }"""), Is.Not.Null);
                Assert.That(Asks  (energyManager, "ClearChargingProfile", """{ "chargingProfileCriteria": { "chargingProfilePurpose": "TxProfile" } }"""), Is.Not.Null);
                Assert.That(Asks  (energyManager, "SetChargingProfile"),   Is.Not.Null, "a profile whose purpose is not read");
            });

        }

        /// <summary>
        /// A successor writes the peers of the station to take over - a
        /// SetVariables of OCPPPeerController alone, a ChangeConfiguration of a
        /// MultiHoming key - and nothing else of the Device Model; it lists,
        /// tests and closes connections ("CSMS Migration with EVQI Transport
        /// Extensions", section 3.3).
        /// </summary>
        [Test]
        public void ASuccessor_WritesThePeersAlone_AndListsTestsAndClosesConnections()
        {

            var successor = OCPPActionPermissions.PeerSuccessor;

            Assert.Multiple(() => {
                Assert.That(Asks(successor, "SetVariables",        """{ "setVariableData": [ { "component": { "name": "OCPPPeerController", "instance": "csms-old" }, "variable": { "name": "ConnectionMode" }, "attributeValue": "OnDemand" } ] }"""), Is.Null);
                Assert.That(Asks(successor, "SetVariables",        """{ "setVariableData": [ { "component": { "name": "OCPPCommCtrlr" }, "variable": { "name": "HeartbeatInterval" }, "attributeValue": "60" } ] }"""), Is.Not.Null);
                Assert.That(Asks(successor, "SetVariables",        """{ "setVariableData": [ { "component": { "name": "OCPPPeerController", "instance": "csms-old" }, "variable": { "name": "ConnectionMode" }, "attributeValue": "OnDemand" }, { "component": { "name": "OCPPCommCtrlr" }, "variable": { "name": "HeartbeatInterval" }, "attributeValue": "60" } ] }"""), Is.Not.Null, "a peer and something else in one request");
                Assert.That(Asks(successor, "SetVariables"),       Is.Not.Null, "a SetVariables that is not read");
                Assert.That(Asks(successor, "ChangeConfiguration", """{ "key": "MultiHoming.csms-old.ConnectionMode", "value": "OnDemand" }"""), Is.Null);
                Assert.That(Asks(successor, "ChangeConfiguration", """{ "key": "HeartbeatInterval", "value": "60" }"""), Is.Not.Null);
                Assert.That(Asks(successor, "GetConnections"),     Is.Null);
                Assert.That(Asks(successor, "TestConnection"),     Is.Null);
                Assert.That(Asks(successor, "CloseConnection"),    Is.Null);
                Assert.That(Asks(OCPPActionPermissions.PeerObserver, "CloseConnection"), Is.Not.Null);
            });

        }

        /// <summary>
        /// A station that wrote peer.successor before the CSMS migration, and
        /// did not change it, is given what a successor needs to take over at
        /// its next start; one that changed it keeps what it made of it.
        /// </summary>
        [Test]
        public void ASuccessorPresetWrittenBeforeTheMigration_IsBroughtUpToDate_UnlessChanged()
        {

            var earlier  = OCPPActionPermissions.PeerSuccessor.Replaces.Single();
            var before   = OCPPActionPermissions.PeerSuccessor with { Inbound = earlier.Inbound, Outbound = earlier.Outbound, Replaces = [] };

            var directory = Path.Combine(Path.GetTempPath(), $"successorPreset-{Guid.NewGuid():N}");

            try
            {

                var unchanged  = new ConnectionStore(Path.Combine(directory, "unchanged"), Rules: OCPPConnecting.Rules);
                var changed    = new ConnectionStore(Path.Combine(directory, "changed"),   Rules: OCPPConnecting.Rules);

                Assert.That(unchanged.WritePeerPresets([ before ]), Is.Null);
                Assert.That(changed.  WritePeerPresets([ before ]), Is.Null);
                Assert.That(changed.TryAddOrUpdatePeerRightsProfile(before with { Inbound = [ "*:read" ] }, out var error), Is.True, error);

                Assert.That(Asks(before, "CloseConnection"), Is.Not.Null, "the successor of before the migration closes connections");

                // The next start: the presets as OCPP brings them now.
                var unchangedAgain  = new ConnectionStore(unchanged.Path, Rules: OCPPConnecting.Rules);
                var changedAgain    = new ConnectionStore(changed.Path,   Rules: OCPPConnecting.Rules);

                Assert.That(unchangedAgain.WritePeerPresets(OCPPActionPermissions.PeerPresets), Is.Null);
                Assert.That(changedAgain.  WritePeerPresets(OCPPActionPermissions.PeerPresets), Is.Null);

                Assert.Multiple(() => {
                    Assert.That(unchangedAgain.GetPeerRightsProfile(ConnectionUse.OCPP, "peer.successor")!.Inbound,
                                Is.EquivalentTo(OCPPActionPermissions.PeerSuccessor.Inbound));
                    Assert.That(Asks(unchangedAgain.GetPeerRightsProfile(ConnectionUse.OCPP, "peer.successor")!, "CloseConnection"),
                                Is.Null);
                    Assert.That(changedAgain.GetPeerRightsProfile(ConnectionUse.OCPP, "peer.successor")!.Inbound,
                                Is.EqualTo(new[] { "*:read" }));
                });

            }
            finally
            {
                try { Directory.Delete(directory, true); } catch { }
            }

        }

        /// <summary>
        /// A DataTransfer is a variant per vendor: "DataTransfer:com.vendor"
        /// allows the vendorId "com.vendor" alone, both ways, and is known to
        /// the catalogue; "DataTransfer" allows every vendor
        /// (Node-Connections-Concept.md, section 3.6.5, point 4).
        /// </summary>
        [Test]
        public void ADataTransfer_IsAllowedByItsVendor()
        {

            var ofOneVendor  = new RightsProfile("oneVendor", "One vendor", ConnectionUse.OCPP,
                                                 [ "DataTransfer:com.vendor" ], [ "DataTransfer:com.vendor" ]);

            var ofEvery      = new RightsProfile("everyVendor", "Every vendor", ConnectionUse.OCPP,
                                                 [ "DataTransfer" ], [ "DataTransfer" ]);

            Assert.Multiple(() => {
                Assert.That(ofOneVendor.WhyNotKnownTo(OCPPActionPermissions.All),                                            Is.Null);
                Assert.That(Asks  (ofOneVendor, "DataTransfer", """{ "vendorId": "com.vendor" }"""),                         Is.Null);
                Assert.That(IsTold(ofOneVendor, "DataTransfer", """{ "vendorId": "com.vendor", "messageId": "x" }"""),       Is.Null);
                Assert.That(Asks  (ofOneVendor, "DataTransfer", """{ "vendorId": "org.other" }"""),                          Does.Contain("DataTransfer:org.other"));
                Assert.That(IsTold(ofOneVendor, "DataTransfer", """{ "vendorId": "org.other" }"""),                          Is.Not.Null);
                Assert.That(Asks  (ofOneVendor, "DataTransfer", "{ }"),                                                       Is.Not.Null, "a DataTransfer of no vendor");
                Assert.That(Asks  (ofEvery,     "DataTransfer", """{ "vendorId": "org.other" }"""),                          Is.Null);
            });

        }

        /// <summary>
        /// Every preset of a peer names only what the catalogue knows - its
        /// variants too -, so that none is refused when peers.json is written.
        /// </summary>
        [Test]
        public void ThePeerPresets_NameOnlyWhatTheCatalogueKnows()
        {

            Assert.Multiple(() => {
                foreach (var preset in OCPPActionPermissions.PeerPresets.Concat(OCPPActionPermissions.Presets))
                    Assert.That(preset.WhyNotKnownTo(OCPPActionPermissions.All), Is.Null, preset.Id);
            });

        }

        /// <summary>
        /// A service back end asks for the log, the base report and variables,
        /// and is told of the log and the report it asked for - nothing of the
        /// station's status.
        /// </summary>
        [Test]
        public void AService_AsksForDiagnostics_AndIsToldOnlyOfThem()
        {

            var service = OCPPActionPermissions.PeerService;

            Assert.Multiple(() => {
                Assert.That(Asks  (service, "GetLog"),                 Is.Null);
                Assert.That(Asks  (service, "GetBaseReport"),          Is.Null);
                Assert.That(Asks  (service, "GetVariables"),           Is.Null);
                Assert.That(Asks  (service, "SetVariables"),           Is.Not.Null);
                Assert.That(Asks  (service, "Reset", """{ "type": "OnIdle" }"""), Is.Not.Null);
                Assert.That(IsTold(service, "LogStatusNotification"),  Is.Null);
                Assert.That(IsTold(service, "NotifyReport"),           Is.Null);
                Assert.That(IsTold(service, "StatusNotification"),     Is.Not.Null);
                Assert.That(IsTold(service, "TransactionEvent"),       Is.Not.Null);
            });

        }

        #endregion

        #region WhyPrimaryOnly

        /// <summary>
        /// A reset, the availability, the firmware, the network and the trust
        /// in others are the primary's alone; reading is not.
        /// </summary>
        [Test]
        public void WhatOnlyThePrimaryDoes_IsSaidWhy()
        {

            Assert.Multiple(() => {

                foreach (var action in new[] { "Reset", "ChangeAvailability", "UpdateFirmware", "SignedUpdateFirmware", "SetNetworkProfile",
                                               "DeleteCertificate", "AddSignerRole", "SetSignaturePolicy", "InstallSSHKey",
                                               "SetTicketIssuers", "SetTicketStatus" })
                    Assert.That(OCPPActionPermissions.WhyPrimaryOnly(action, null), Does.Contain(action), action);

                foreach (var action in new[] { "GetVariables", "GetLog", "TriggerMessage", "GetCompositeSchedule", "SetChargingProfile", "CertificateSigned" })
                    Assert.That(OCPPActionPermissions.WhyPrimaryOnly(action, null), Is.Null, action);

            });

        }

        /// <summary>
        /// A certificate is installed by the primary alone - but for the root
        /// certificate of a CSMS, in OCPP 2.1 and 1.6, which a successor
        /// installs as its own.
        /// </summary>
        [Test]
        public void ACSMSRootCertificate_IsNotThePrimarysAlone()
        {

            Assert.Multiple(() => {
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("InstallCertificate", JObject.Parse("""{ "certificateType": "CSMSRootCertificate" }""")),          Is.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("InstallCertificate", JObject.Parse("""{ "certificateType": "CentralSystemRootCertificate" }""")), Is.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("InstallCertificate", JObject.Parse("""{ "certificateType": "ManufacturerRootCertificate" }""")),  Is.Not.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("InstallCertificate", JObject.Parse("""{ "certificateType": 1 }""")),                              Is.Not.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("InstallCertificate", null),                                                                      Is.Not.Null);
            });

        }

        /// <summary>
        /// A setting of the station's security is the primary's - in OCPP 2.1
        /// by component and variable, in 1.6 by key -; any other is not, and
        /// one whose payload is not read is.
        /// </summary>
        [Test]
        public void ASecuritySetting_IsThePrimarysAlone()
        {

            static String? Sets(String Component, String Variable)
                => OCPPActionPermissions.WhyPrimaryOnly("SetVariables", JObject.Parse($$"""{ "setVariableData": [ { "attributeValue": "1", "component": { "name": "{{Component}}" }, "variable": { "name": "{{Variable}}" } } ] }"""));

            Assert.Multiple(() => {

                Assert.That(Sets("SecurityCtrlr",   "BasicAuthPassword"),            Is.Not.Null);
                Assert.That(Sets("OCPPCommCtrlr",   "NetworkConfigurationPriority"), Is.Not.Null);
                Assert.That(Sets("OCPPCommCtrlr",   "HeartbeatInterval"),            Is.Null);
                Assert.That(Sets("SampledDataCtrlr","TxUpdatedInterval"),            Is.Null);

                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("SetVariables", JObject.Parse("""{ "setVariableData": [ { "attributeValue": "1" } ] }""")), Is.Not.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("SetVariables", null),                                                                    Is.Not.Null);

                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("ChangeConfiguration", JObject.Parse("""{ "key": "SecurityProfile", "value": "2" }""")),    Is.Not.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("ChangeConfiguration", JObject.Parse("""{ "key": "HeartbeatInterval", "value": "60" }""")), Is.Null);
                Assert.That(OCPPActionPermissions.WhyPrimaryOnly("ChangeConfiguration", null),                                                              Is.Not.Null);

            });

        }

        /// <summary>
        /// No preset of a secondary names what is the primary's alone by
        /// itself: the hard rule and the presets say the same.
        /// </summary>
        [Test]
        public void NoPresetOfASecondary_AllowsWhatIsThePrimarysAlone()
        {

            Assert.Multiple(() => {

                foreach (var preset in OCPPActionPermissions.PeerPresets.Where(preset => preset != OCPPActionPermissions.PeerPrimary))
                    foreach (var entry in OCPPActionPermissions.All.Where(entry => OCPPActionPermissions.WhyPrimaryOnly(entry.Action, null) is not null &&
                                                                                   entry.Action is not "InstallCertificate" and not "SetVariables" and not "ChangeConfiguration"))
                        Assert.That(Covered(preset.Inbound, entry), Is.False, $"{preset.Id} allows {entry.Action}.");

            });

        }

        #endregion

    }

}
