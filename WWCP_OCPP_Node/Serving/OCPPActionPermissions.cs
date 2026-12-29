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

using System.Collections.Frozen;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.Node.Logins;
using cloud.charging.open.protocols.WWCP.Node.Connections;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// What every action of OCPP 2.1 and OCPP 1.6 needs of a login, as
    /// "resource:operation" (read, edit, run): the catalogue the station port
    /// declares, against which the rights profile of a login is held - for
    /// what it asks of the node and for what the node sends it
    /// (Node-Connections-Concept.md, section 3.4, round 2b).
    /// </summary>
    /// <remarks>
    /// <para>
    /// The permissions are the ones of the signer roles of a charging station
    /// (ChargingStationActionPermissions): "reset:run" for a reset once idle,
    /// "reset-immediate:run" for every other, "unlock:run", "state:run" for a
    /// StatusNotification asked for - the rights of the operator's telephone
    /// support -, so that a support login of a local controller and the
    /// support role of a station mean the same.
    /// </para>
    /// <para>
    /// The first entry of an action whose conditions all hold decides; for a
    /// payload that is not read, only an entry without conditions. One name,
    /// one meaning: where OCPP 1.6 and 2.1 name an action alike it is one
    /// entry, with the conditions of either version where their fields differ.
    /// What a station reports - Get*, Report*, Notify*, the status
    /// notifications, the heartbeat - is read; what changes something is
    /// edit; what makes something happen is run.
    /// </para>
    /// </remarks>
    public static class OCPPActionPermissions
    {

        #region Data

        private const String Purpose21          = "chargingProfile.chargingProfilePurpose";
        private const String CriteriaPurpose21  = "chargingProfileCriteria.chargingProfilePurpose";
        private const String Purpose16          = "csChargingProfiles.chargingProfilePurpose";
        private const String ClearPurpose16     = "chargingProfilePurpose";
        private const String RequestedMessage   = "requestedMessage";

        /// <summary>
        /// The purpose of a charging profile of the site's energy management,
        /// and the qualifier of the variant of SetChargingProfile and
        /// ClearChargingProfile that sets and clears it.
        /// </summary>
        public const String ExternalConstraints = "ChargingStationExternalConstraints";

        /// <summary>
        /// The vendor a DataTransfer is of - OCPP 2.1 and 1.6 alike name it
        /// "vendorId" -, or null where it names none.
        /// </summary>
        private static String? VendorIdOf(JObject? Payload)
            => Payload?["vendorId"] is JValue { Type: JTokenType.String } vendorId ? vendorId.Value as String : null;

        /// <summary>
        /// The variant of a SetVariables that sets the peers of the node alone:
        /// "SetVariables:OCPPPeerController" - every entry of it of that
        /// component ("CSMS Migration with EVQI Transport Extensions", section 3.3).
        /// </summary>
        private static String? PeersAloneOf(JObject? Payload)

            => Payload?["setVariableData"] is JArray { Count: > 0 } settings &&
               settings.All(setting => String.Equals(TextAt(setting?["component"]?["name"]), PeersComponent, StringComparison.Ordinal))
                   ? PeersComponent
                   : null;

        /// <summary>
        /// The same for a ChangeConfiguration of OCPP 1.6: one of the keys of the
        /// peers, "ChangeConfiguration:MultiHoming".
        /// </summary>
        private static String? PeerKeyOf(JObject? Payload)

            => TextAt(Payload?["key"]) is String key && key.StartsWith("MultiHoming.", StringComparison.OrdinalIgnoreCase)
                   ? "MultiHoming"
                   : null;

        /// <summary>
        /// The component of the peers of a node in the Device Model.
        /// </summary>
        public const String PeersComponent = "OCPPPeerController";

        private static readonly String[] ofASession21   = [ "TxProfile", "TxDefaultProfile", "PriorityCharging" ];
        private static readonly String[] ofTheStation21 = [ "ChargingStationMaxProfile", "LocalGeneration" ];
        private static readonly String[] ofASession16   = [ "TxProfile", "TxDefaultProfile" ];

        // As the signer roles of a station list them: OCPP 1.6 triggers its
        // certificate by ExtendedTriggerMessage alone.
        private static readonly String[] signCertificates21 = [
                                                                  "SignChargingStationCertificate",
                                                                  "SignV2GCertificate",
                                                                  "SignV2G20Certificate",
                                                                  "SignCombinedCertificate"
                                                              ];

        #endregion


        #region All

        /// <summary>
        /// Every action of OCPP 2.1 and OCPP 1.6 and what it needs.
        /// </summary>
        public static IReadOnlyList<ActionPermission> All { get; } = [

            #region What a station reports: read

            ActionPermission.Needs("BootNotification",                  "station:read"),
            ActionPermission.Needs("Heartbeat",                         "station:read"),
            ActionPermission.Needs("StatusNotification",                "state:read"),
            ActionPermission.Needs("SecurityEventNotification",         "security:read"),
            ActionPermission.Needs("NotifyEvent",                       "monitoring:read"),
            ActionPermission.Needs("NotifyMonitoringReport",            "monitoring:read"),
            ActionPermission.Needs("NotifyReport",                      "variables:read"),
            ActionPermission.Needs("NotifyCustomerInformation",         "customers:read"),
            ActionPermission.Needs("NotifyDisplayMessages",             "display:read"),
            ActionPermission.Needs("NotifyChargingLimit",               "power:read"),
            ActionPermission.Needs("ClearedChargingLimit",              "power:read"),
            ActionPermission.Needs("NotifyEVChargingNeeds",             "power:read"),
            ActionPermission.Needs("NotifyEVChargingSchedule",          "power:read"),
            ActionPermission.Needs("NotifyAllowedEnergyTransfer",       "power:read"),
            ActionPermission.Needs("NotifyPriorityCharging",            "power:read"),
            ActionPermission.Needs("ReportChargingProfiles",            "power:read"),
            ActionPermission.Needs("PullDynamicScheduleUpdate",         "power:read"),
            ActionPermission.Needs("NotifyCRL",                         "certificates:read"),
            ActionPermission.Needs("NotifyNetworkTopology",             "connections:read"),
            ActionPermission.Needs("NotifyNetworkTimeResult",           "nts:read"),
            ActionPermission.Needs("NotifyConnectionTestResult",        "connections:read"),
            ActionPermission.Needs("NotifyDNSPushTestResult",           "diagnostics:read"),
            ActionPermission.Needs("ReservationStatusUpdate",           "session:read"),
            ActionPermission.Needs("FirmwareStatusNotification",        "firmware:read"),
            ActionPermission.Needs("PublishFirmwareStatusNotification", "firmware:read"),
            ActionPermission.Needs("SignedFirmwareStatusNotification",  "firmware:read"),
            ActionPermission.Needs("LogStatusNotification",             "log:read"),
            ActionPermission.Needs("DiagnosticsStatusNotification",     "log:read"),

            #endregion

            #region What a station does in a session, and asks for it: run

            ActionPermission.Needs("Authorize",                         "session:run"),
            ActionPermission.Needs("TransactionEvent",                  "session:run"),
            ActionPermission.Needs("StartTransaction",                  "session:run"),
            ActionPermission.Needs("StopTransaction",                   "session:run"),
            ActionPermission.Needs("MeterValues",                       "session:run"),
            ActionPermission.Needs("NotifySettlement",                  "session:run"),
            ActionPermission.Needs("NotifyWebPaymentStarted",           "session:run"),
            ActionPermission.Needs("CostUpdated",                       "session:run"),
            ActionPermission.Needs("Get15118EVCertificate",             "certificates:run"),
            ActionPermission.Needs("GetCertificateStatus",              "certificates:read"),
            ActionPermission.Needs("GetCRL",                            "certificates:read"),
            ActionPermission.Needs("SignCertificate",                   "certificates:edit"),
            ActionPermission.Needs("SignSSHKey",                        "ssh:edit"),
            ActionPermission.Needs("NTSKE",                             "nts:run"),
            ActionPermission.Needs("ResolveDNS",                        "dns:run"),
            ActionPermission.Needs("SubscribeDNS",                      "dns:run"),
            ActionPermission.Needs("PushDNS",                           "dns:run"),
            ActionPermission.Needs("NotifyWebPaymentFailed",            "session:run"),
            ActionPermission.Needs("BatterySwap",                       "session:run"),
            ActionPermission.Needs("VatNumberValidation",               "session:run"),
            ActionPermission.Needs("NotifyDERAlarm",                    "power:read"),
            ActionPermission.Needs("NotifyDERStartStop",                "power:read"),
            ActionPermission.Needs("ReportDERControl",                  "power:read"),
            ActionPermission.Needs("OpenPeriodicEventStream",           "monitoring:read"),
            ActionPermission.Needs("ClosePeriodicEventStream",          "monitoring:read"),
            ActionPermission.Needs("NotifyPeriodicEventStream",         "monitoring:read"),

            #endregion

            #region What is asked of a station: read

            ActionPermission.Needs("GetVariables",                      "variables:read"),
            ActionPermission.Needs("GetBaseReport",                     "variables:read"),
            ActionPermission.Needs("GetReport",                         "variables:read"),
            ActionPermission.Needs("GetConfiguration",                  "variables:read"),
            ActionPermission.Needs("GetMonitoringReport",               "monitoring:read"),
            ActionPermission.Needs("GetLog",                            "log:read"),
            ActionPermission.Needs("GetDiagnostics",                    "log:read"),
            ActionPermission.Needs("GetLocalListVersion",               "authorization:read"),
            ActionPermission.Needs("GetCompositeSchedule",              "power:read"),
            ActionPermission.Needs("GetChargingProfiles",               "power:read"),
            ActionPermission.Needs("GetTransactionStatus",              "session:read"),
            ActionPermission.Needs("GetDisplayMessages",                "display:read"),
            ActionPermission.Needs("GetInstalledCertificateIds",        "certificates:read"),
            ActionPermission.Needs("GetInstalledSSHKeys",               "ssh:read"),
            ActionPermission.Needs("GetTariffs",                        "tariffs:read"),
            ActionPermission.Needs("GetDefaultChargingTariff",          "tariffs:read"),
            ActionPermission.Needs("GetUserChargingTariff",             "tariffs:read"),
            ActionPermission.Needs("GetDERControl",                     "power:read"),
            ActionPermission.Needs("GetPeriodicEventStream",            "monitoring:read"),
            ActionPermission.Needs("GetCertificateChainStatus",         "certificates:read"),
            ActionPermission.Needs("GetSignerRoles",                    "signatures:read"),
            ActionPermission.Needs("GetSignaturePolicy",                "signatures:read"),
            ActionPermission.Needs("CustomerInformation",               "customers:read"),
            ActionPermission.Needs("GetFile",                           "files:read"),
            ActionPermission.Needs("ListDirectory",                     "files:read"),
            ActionPermission.Needs("GetExecutingEnvironment",           "diagnostics:read"),
            ActionPermission.Needs("GetPWMValue",                       "diagnostics:read"),
            ActionPermission.Needs("QueryDNS",                          "diagnostics:read"),
            // DNS Push in Operation, section 5.5: the inventory and the test of a
            // subscription are diagnostic requests, as QueryDNS.
            ActionPermission.Needs("GetDNSSubscriptions",               "diagnostics:read"),
            ActionPermission.Needs("TestDNSPush",                       "diagnostics:read"),
            // QueryModbus (SecureModbus/QueryModbus.md): a read of a meter's
            // registers (functions 3 and 4) is a diagnostic read; a write, and
            // any other function, which the station refuses anyway, runs one.
            ActionPermission.Needs("QueryModbus",                       "diagnostics:read",     FieldCondition.In   ("function", "3", "4")),
            ActionPermission.Needs("QueryModbus",                       "diagnostics:run"),
            ActionPermission.Needs("GetConnections",                    "connections:read"),

            #endregion

            #region What is asked of a station: run - the support rights each of its own

            ActionPermission.Needs("Reset",                             "reset:run",            FieldCondition.Equal("type", "OnIdle")),
            ActionPermission.Needs("Reset",                             "reset-immediate:run"),

            ActionPermission.Needs("TriggerMessage",                    "state:run",            FieldCondition.Equal(RequestedMessage, "StatusNotification")),
            ActionPermission.Needs("TriggerMessage",                    "certificates:edit",    FieldCondition.In   (RequestedMessage, signCertificates21)),
            ActionPermission.Needs("TriggerMessage",                    "node:run"),
            ActionPermission.Needs("ExtendedTriggerMessage",            "state:run",            FieldCondition.Equal(RequestedMessage, "StatusNotification")),
            ActionPermission.Needs("ExtendedTriggerMessage",            "certificates:edit",    FieldCondition.Equal(RequestedMessage, "SignChargePointCertificate")),
            ActionPermission.Needs("ExtendedTriggerMessage",            "node:run"),

            ActionPermission.Needs("UnlockConnector",                   "unlock:run"),

            ActionPermission.Needs("RequestStartTransaction",           "session:run"),
            ActionPermission.Needs("RequestStopTransaction",            "session:run"),
            ActionPermission.Needs("RemoteStartTransaction",            "session:run"),
            ActionPermission.Needs("RemoteStopTransaction",             "session:run"),
            ActionPermission.Needs("ReserveNow",                        "session:run"),
            ActionPermission.Needs("CancelReservation",                 "session:run"),
            ActionPermission.Needs("ChangeTransactionTariff",           "session:run"),
            ActionPermission.Needs("SetTransactionChargingTariff",      "session:run"),
            ActionPermission.Needs("RequestBatterySwap",                "session:run"),
            ActionPermission.Needs("UsePriorityCharging",               "session:run"),
            ActionPermission.Needs("UpdateDynamicSchedule",             "session:run"),

            ActionPermission.Needs("SyncNetworkTime",                   "nts:run"),
            ActionPermission.Needs("TestTimeServer",                    "nts:run"),
            ActionPermission.Needs("TestConnection",                    "connections:run"),
            ActionPermission.Needs("CloseConnection",                   "connections:run"),
            ActionPermission.Needs("OpenSSHTunnel",                     "ssh:run"),
            // A variant for every vendor: "DataTransfer:com.vendor" names
            // the DataTransfer of that vendorId alone, "DataTransfer" every
            // one (Node-Connections-Concept.md, section 3.6.5, point 4).
            ActionPermission.Needs("DataTransfer",                      "node:run").QualifiedBy(VendorIdOf),
            ActionPermission.Needs("BinaryDataTransfer",                "node:run"),
            ActionPermission.Needs("SecureDataTransfer",                "node:run"),
            ActionPermission.Needs("MessageTransfer",                   "node:run"),
            ActionPermission.Needs("AFRRSignal",                        "power:run"),

            #endregion

            #region What is asked of a station: edit

            // A variant for the peers of the node: what a successor writes to
            // take over ("SetVariables:OCPPPeerController",
            // "ChangeConfiguration:MultiHoming"); which of their variables it may
            // write, the Device Model of the peers decides.
            ActionPermission.Needs("SetVariables",                      "variables:edit").QualifiedBy(PeersAloneOf),
            ActionPermission.Needs("ChangeConfiguration",               "variables:edit").QualifiedBy(PeerKeyOf),
            ActionPermission.Needs("SetVariableMonitoring",             "monitoring:edit"),
            ActionPermission.Needs("ClearVariableMonitoring",           "monitoring:edit"),
            ActionPermission.Needs("SetMonitoringBase",                 "monitoring:edit"),
            ActionPermission.Needs("SetMonitoringLevel",                "monitoring:edit"),
            ActionPermission.Needs("ChangeAvailability",                "availability:edit"),
            ActionPermission.Needs("SetNetworkProfile",                 "connections:edit"),
            ActionPermission.Needs("SetKeyDictionary",                  "connections:edit"),
            ActionPermission.Needs("RemoveKeyDictionary",               "connections:edit"),
            ActionPermission.Needs("ListKeyDictionaries",               "connections:read"),
            ActionPermission.Needs("GetKeyDictionary",                  "connections:read"),
            ActionPermission.Needs("SendLocalList",                     "authorization:edit"),
            ActionPermission.Needs("ClearCache",                        "authorization:edit"),
            ActionPermission.Needs("InstallCertificate",                "certificates:edit"),
            ActionPermission.Needs("DeleteCertificate",                 "certificates:edit"),
            ActionPermission.Needs("CertificateSigned",                 "certificates:edit"),
            ActionPermission.Needs("EnrollCertificate",                 "certificates:edit"),
            ActionPermission.Needs("InstallSSHKey",                     "ssh:edit"),
            ActionPermission.Needs("DeleteSSHKey",                      "ssh:edit"),
            ActionPermission.Needs("SSHKeySigned",                      "ssh:edit"),
            ActionPermission.Needs("SetTicketIssuers",                  "tickets:edit"),
            ActionPermission.Needs("SetTicketStatus",                   "tickets:edit"),
            ActionPermission.Needs("SetDisplayMessage",                 "display:edit"),
            ActionPermission.Needs("ClearDisplayMessage",               "display:edit"),
            ActionPermission.Needs("SetDefaultTariff",                  "tariffs:edit"),
            ActionPermission.Needs("ClearTariffs",                      "tariffs:edit"),
            ActionPermission.Needs("SetDefaultChargingTariff",          "tariffs:edit"),
            ActionPermission.Needs("RemoveDefaultChargingTariff",       "tariffs:edit"),
            ActionPermission.Needs("SetDefaultE2EChargingTariff",       "tariffs:edit"),
            ActionPermission.Needs("SetUserChargingTariff",             "tariffs:edit"),
            ActionPermission.Needs("SetDERControl",                     "power:edit"),
            ActionPermission.Needs("ClearDERControl",                   "power:edit"),
            ActionPermission.Needs("AdjustPeriodicEventStream",         "monitoring:edit"),
            ActionPermission.Needs("UpdateFirmware",                    "firmware:edit"),
            ActionPermission.Needs("SignedUpdateFirmware",              "firmware:edit"),
            ActionPermission.Needs("PublishFirmware",                   "firmware:edit"),
            ActionPermission.Needs("UnpublishFirmware",                 "firmware:edit"),
            ActionPermission.Needs("AddSignerRole",                     "signatures:edit"),
            ActionPermission.Needs("UpdateSignerRole",                  "signatures:edit"),
            ActionPermission.Needs("DeleteSignerRole",                  "signatures:edit"),
            ActionPermission.Needs("SetSignaturePolicy",                "signatures:edit"),
            ActionPermission.Needs("SendFile",                          "files:edit"),
            ActionPermission.Needs("DeleteFile",                        "files:edit"),

            // The purpose decides, as for the signer roles of a station: a
            // profile of a session is the session's, one of the station its
            // power; one whose purpose is not read needs both. The external
            // constraints of the site - an energy manager's - are a variant of
            // their own, which a rights profile names by its qualifier
            // ("SetChargingProfile:ChargingStationExternalConstraints").
            ActionPermission.Needs("SetChargingProfile",                "session:run",          FieldCondition.In   (Purpose21,         ofASession21)),
            ActionPermission.Needs("SetChargingProfile",                "power:edit",           FieldCondition.In   (Purpose21,         ofTheStation21)),
            ActionPermission.Needs("SetChargingProfile",                "power:edit",           FieldCondition.Equal(Purpose21,         ExternalConstraints)).Qualified(ExternalConstraints),
            ActionPermission.Needs("SetChargingProfile",                "session:run",          FieldCondition.In   (Purpose16,         ofASession16)),
            ActionPermission.Needs("SetChargingProfile",                "power:edit",           FieldCondition.Equal(Purpose16,         "ChargePointMaxProfile")),
            new ActionPermission  ("SetChargingProfile",                [ "session:run", "power:edit" ]),
            ActionPermission.Needs("ClearChargingProfile",              "session:run",          FieldCondition.In   (CriteriaPurpose21, ofASession21)),
            ActionPermission.Needs("ClearChargingProfile",              "power:edit",           FieldCondition.Equal(CriteriaPurpose21, "ChargingStationMaxProfile")),
            ActionPermission.Needs("ClearChargingProfile",              "power:edit",           FieldCondition.Equal(CriteriaPurpose21, ExternalConstraints)).Qualified(ExternalConstraints),
            ActionPermission.Needs("ClearChargingProfile",              "session:run",          FieldCondition.In   (ClearPurpose16,    ofASession16)),
            ActionPermission.Needs("ClearChargingProfile",              "power:edit",           FieldCondition.Equal(ClearPurpose16,    "ChargePointMaxProfile")),
            new ActionPermission  ("ClearChargingProfile",              [ "session:run", "power:edit" ]),

            #endregion

            #region Advanced diagnostics of a test station: run

            ActionPermission.Needs("AdjustTimeScale",                   "diagnostics:run"),
            ActionPermission.Needs("TimeTravel",                        "diagnostics:run"),
            ActionPermission.Needs("AttachCable",                       "diagnostics:run"),
            ActionPermission.Needs("SetCPVoltage",                      "diagnostics:run"),
            ActionPermission.Needs("SetCEVoltage",                      "diagnostics:run"),
            ActionPermission.Needs("SetIDVoltage",                      "diagnostics:run"),
            ActionPermission.Needs("SetErrorState",                     "diagnostics:run"),
            ActionPermission.Needs("SwipeRFIDCard",                     "diagnostics:run")

            #endregion

        ];

        #endregion

        #region Presets

        /// <summary>
        /// "readOnly": what reads, both ways - Get*, Report*, Notify*, the status
        /// notifications and the log -, and nothing that changes or makes
        /// something happen: no Set*, no Reset, no RequestStart/StopTransaction.
        /// </summary>
        public static RightsProfile ReadOnly { get; }

            = new ("readOnly",
                   "Read only",
                   ConnectionUse.OCPP,
                   [ "*:read" ],
                   [ "*:read" ],
                   I18NString.Create("Reads what the stations report and what is asked of them, and changes nothing."));

        /// <summary>
        /// "support": what reads, and the rights of the operator's telephone
        /// support, each of its own as a station has them - a reset once idle,
        /// a reset at once, unlocking a connector and asking a station for its
        /// status.
        /// </summary>
        public static RightsProfile Support { get; }

            = new ("support",
                   "Support",
                   ConnectionUse.OCPP,
                   [ "*:read", "reset:run", "reset-immediate:run", "unlock:run", "state:run" ],
                   [ "*:read", "reset:run", "reset-immediate:run", "unlock:run", "state:run" ],
                   I18NString.Create("What reads, and what the operator's telephone support does: reset, unlock and ask for the status."));

        /// <summary>
        /// The rights profiles the station port brings, written into the file
        /// of its logins once: <see cref="ReadOnly"/> and <see cref="Support"/>
        /// - beside "full", which every protocol has.
        /// </summary>
        public static IReadOnlyList<RightsProfile> Presets { get; }
            = [ ReadOnly, Support ];

        #endregion

        #region Presets of the peer roles

        // What a station reports of itself, whoever it is connected to: a
        // peer is told who the station is, and hears its heartbeat.
        private const String ItsBootAndHeartbeat = "station:read";

        // A transaction as the copies of it go: the station's messages of a
        // session - without Authorize, which goes to the owner alone.
        private static readonly String[] copiesOfTransactions = [
                                                                    "TransactionEvent",
                                                                    "StartTransaction",
                                                                    "StopTransaction",
                                                                    "MeterValues"
                                                                ];

        /// <summary>
        /// "peer.primary": the back end in charge - everything both ways, as
        /// far as its connection role lets it (EVQITransport section 6).
        /// </summary>
        public static RightsProfile PeerPrimary { get; }

            = new ("peer.primary",
                   "Primary",
                   ConnectionUse.OCPP,
                   [ RightsProfile.Everything ],
                   [ RightsProfile.Everything ],
                   I18NString.Create("The back end in charge of the station: everything, both ways."));

        /// <summary>
        /// "peer.successor": the back end taking over - what the station
        /// reports, as copies, but no Authorize; it reads, triggers what is
        /// answered to itself, asks for the log, and installs client
        /// certificates and CSMS root CAs (EVQITransport section 11.3.4).
        /// </summary>
        /// <remarks>
        /// Whether a certificate or a root CA is the successor's own is not
        /// asked (Achim, 2026-12-02): who may install them may install any,
        /// and breaks its own connection if it installs the wrong one. What is
        /// triggered is answered to the one that asked, by the station's
        /// routing.
        /// </remarks>
        public static RightsProfile PeerSuccessor { get; }

            = new ("peer.successor",
                   "Successor",
                   ConnectionUse.OCPP,
                   [ "*:read", "TriggerMessage", "ExtendedTriggerMessage", "CertificateSigned", "InstallCertificate",
                     // To take over and to end the old connection ("CSMS Migration with
                     // EVQI Transport Extensions", section 3.3, decided by Achim 2026-12-02).
                     "SetVariables:" + PeersComponent, "ChangeConfiguration:MultiHoming", "TestConnection", "CloseConnection", "GetConnections" ],
                   [ "*:read", .. copiesOfTransactions, "SignCertificate" ],
                   I18NString.Create("The back end taking over: what the station reports as copies, reading, and its own certificates.")) {

                // What it said before the CSMS migration: a station that wrote it
                // then, and did not change it, is given the one above in its place.
                Replaces = [
                    new ([ "*:read", "TriggerMessage", "ExtendedTriggerMessage", "CertificateSigned", "InstallCertificate" ],
                         [ "*:read", .. copiesOfTransactions, "SignCertificate" ])
                ]

            };

        /// <summary>
        /// "peer.observer": a back end that watches - status, security events,
        /// monitoring and the transactions as copies - and asks nothing.
        /// </summary>
        public static RightsProfile PeerObserver { get; }

            = new ("peer.observer",
                   "Observer",
                   ConnectionUse.OCPP,
                   [ ],
                   [ ItsBootAndHeartbeat, "state:read", "security:read", "monitoring:read", .. copiesOfTransactions ],
                   I18NString.Create("A back end that watches the station: status, security events, monitoring and the transactions, and asks nothing."));

        /// <summary>
        /// "peer.energyManager": the limits of the site - the status and the
        /// meter values of the station, its own external-constraint profiles
        /// and the composite schedule.
        /// </summary>
        /// <remarks>
        /// "SetChargingProfile:ChargingStationExternalConstraints" grants the
        /// variant of the catalogue of that qualifier alone: an energy manager
        /// sets and clears the external constraints of the site, and no
        /// profile of a session or of the station.
        /// </remarks>
        public static RightsProfile PeerEnergyManager { get; }

            = new ("peer.energyManager",
                   "Energy manager",
                   ConnectionUse.OCPP,
                   [ "SetChargingProfile:ChargingStationExternalConstraints", "ClearChargingProfile:ChargingStationExternalConstraints", "GetCompositeSchedule" ],
                   [ ItsBootAndHeartbeat, "state:read", "MeterValues", "power:read" ],
                   I18NString.Create("The energy management of the site: status and meter values, its own external limits and the composite schedule."));

        /// <summary>
        /// "peer.service": a back end dialled on demand for diagnostics - the
        /// log, the base report and variables - and told nothing but what it
        /// asked for.
        /// </summary>
        public static RightsProfile PeerService { get; }

            = new ("peer.service",
                   "Service",
                   ConnectionUse.OCPP,
                   [ "GetLog", "GetDiagnostics", "GetBaseReport", "GetVariables", "GetConfiguration" ],
                   [ ItsBootAndHeartbeat, "LogStatusNotification", "DiagnosticsStatusNotification", "NotifyReport" ],
                   I18NString.Create("A service back end dialled on demand: the log, the base report and variables."));

        /// <summary>
        /// The presets of the roles of a peer (EVQITransport section 11.3.3,
        /// Node-Connections-Concept.md section 3.6.2): one per role, but Custom,
        /// which takes the lists of its own.
        /// </summary>
        public static IReadOnlyList<RightsProfile> PeerPresets { get; }
            = [ PeerPrimary, PeerSuccessor, PeerObserver, PeerEnergyManager, PeerService ];

        /// <summary>
        /// The rights profiles OCPP brings for the peers of a node, written
        /// into its peers.json once: the presets of the roles, and
        /// <see cref="ReadOnly"/> and <see cref="Support"/>, so that a back end
        /// dialled out to may be held to the same profile as a login let in.
        /// </summary>
        public static IReadOnlyList<RightsProfile> ForPeers { get; }
            = [ .. PeerPresets, .. Presets ];

        #endregion

        #region WhyPrimaryOnly(Action, Payload)

        // What only the primary does to a station, whatever a list says
        // (EVQITransport sections 11.3.3 and 11.4.4, Node-Connections-Concept.md
        // section 3.6.3): its availability, its resets, its firmware, its
        // network, its certificates and the trust in others.
        private static readonly FrozenSet<String> thePrimarysAlone = new [] {
            "ChangeAvailability",
            "Reset",
            "UpdateFirmware",
            "SignedUpdateFirmware",
            "PublishFirmware",
            "UnpublishFirmware",
            "SetNetworkProfile",
            "DeleteCertificate",
            "AddSignerRole",
            "UpdateSignerRole",
            "DeleteSignerRole",
            "SetSignaturePolicy",
            "InstallSSHKey",
            "DeleteSSHKey",
            "SetTicketIssuers",
            "SetTicketStatus"
        }.ToFrozenSet(StringComparer.Ordinal);

        /// <summary>
        /// The actions only the primary asks of a station, whatever they carry:
        /// a rights profile of a secondary that names one, or holds a
        /// permission that covers one, is refused when it is saved. What is
        /// the primary's only for some of what it carries - InstallCertificate,
        /// SetVariables, ChangeConfiguration - is not here, but in
        /// <see cref="WhyPrimaryOnly"/>.
        /// </summary>
        public static IReadOnlyCollection<String> PrimaryOnlyActions
            => thePrimarysAlone;

        // The root CA of a CSMS: the one kind of certificate a secondary installs.
        private static readonly HashSet<String> rootsOfACSMS = new (StringComparer.Ordinal) {
            "CSMSRootCertificate",           // OCPP 2.1
            "CentralSystemRootCertificate"   // OCPP 1.6
        };

        // The settings of a station's security: OCPP 2.1 by component, and by
        // component and variable; OCPP 1.6 by key.
        private static readonly HashSet<String> securityComponents21 = new (StringComparer.OrdinalIgnoreCase) {
            "SecurityCtrlr"
        };

        private static readonly HashSet<(String Component, String Variable)> securityVariables21 = [
            ("OCPPCommCtrlr", "NetworkConfigurationPriority"),
            ("OCPPCommCtrlr", "NetworkProfileConnectionAttempts")
        ];

        private static readonly HashSet<String> securityKeys16 = new (StringComparer.OrdinalIgnoreCase) {
            "SecurityProfile",
            "AuthorizationKey",
            "AdditionalRootCertificateCheck",
            "CpoName"
        };

        private static String? TextAt(JToken? Token)
            => Token is JValue { Type: JTokenType.String } value ? value.Value as String : null;

        /// <summary>
        /// Why the given request is the primary's alone - whatever the rights
        /// of a secondary say -, or null where a secondary may be allowed it.
        /// </summary>
        /// <remarks>
        /// Asked of what a peer asks of this node, before its rights: a
        /// secondary never resets a station, changes its availability, its
        /// firmware, its network or its security, nor the trust in others. The
        /// one exception is a CSMS root certificate, which a successor installs
        /// - any one, its own or not (Achim, 2026-12-02). A
        /// SetVariables or ChangeConfiguration whose payload is not read is the
        /// primary's: what it sets can not be told.
        /// </remarks>
        /// <param name="Action">The action, as on the wire.</param>
        /// <param name="Payload">What it carries; null where it is not JSON.</param>
        public static String? WhyPrimaryOnly(String    Action,
                                             JObject?  Payload)
        {

            if (thePrimarysAlone.Contains(Action))
                return $"{Action} is the primary's alone.";

            switch (Action)
            {

                case "InstallCertificate":
                    return TextAt(Payload?["certificateType"]) is String type && rootsOfACSMS.Contains(type)
                               ? null
                               : "InstallCertificate is the primary's alone, but for the root certificate of a CSMS.";

                case "SetVariables":
                    if (Payload?["setVariableData"] is not JArray settings)
                        return "SetVariables is the primary's alone where what it sets is not read.";

                    foreach (var setting in settings)
                    {

                        var component = TextAt(setting?["component"]?["name"]);
                        var variable  = TextAt(setting?["variable"]?["name"]);

                        if (component is null || variable is null)
                            return "SetVariables is the primary's alone where what it sets is not read.";

                        if (securityComponents21.Contains(component) ||
                            securityVariables21.Any(security => String.Equals(security.Component, component, StringComparison.OrdinalIgnoreCase) &&
                                                                String.Equals(security.Variable,  variable,  StringComparison.OrdinalIgnoreCase)))
                            return $"SetVariables of {component}.{variable} is the primary's alone: it is of the station's security.";

                    }

                    return null;

                case "ChangeConfiguration":
                    if (TextAt(Payload?["key"]) is not String key)
                        return "ChangeConfiguration is the primary's alone where what it sets is not read.";

                    return securityKeys16.Contains(key)
                               ? $"ChangeConfiguration of {key} is the primary's alone: it is of the station's security."
                               : null;

            }

            return null;

        }

        #endregion

    }

}
