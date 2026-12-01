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
            ActionPermission.Needs("NotifyWebPaymentFailed",            "session:run"),
            ActionPermission.Needs("BatterySwap",                       "session:run"),
            ActionPermission.Needs("VATNumberValidation",               "session:run"),
            ActionPermission.Needs("NotifyDERAlarm",                    "power:read"),
            ActionPermission.Needs("NotifyDERStartStop",                "power:read"),
            ActionPermission.Needs("ReportDERControl",                  "power:read"),
            ActionPermission.Needs("OpenPeriodicEventStream",           "monitoring:read"),
            ActionPermission.Needs("ClosePeriodicEventStream",          "monitoring:read"),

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
            ActionPermission.Needs("GetPeriodicEventStreams",           "monitoring:read"),
            ActionPermission.Needs("GetCertificateChainStatus",         "certificates:read"),
            ActionPermission.Needs("GetSignerRoles",                    "signatures:read"),
            ActionPermission.Needs("GetSignaturePolicy",                "signatures:read"),
            ActionPermission.Needs("CustomerInformation",               "customers:read"),
            ActionPermission.Needs("GetFile",                           "files:read"),
            ActionPermission.Needs("ListDirectory",                     "files:read"),
            ActionPermission.Needs("GetExecutingEnvironment",           "diagnostics:read"),
            ActionPermission.Needs("GetPWMValue",                       "diagnostics:read"),
            ActionPermission.Needs("QueryDNS",                          "diagnostics:read"),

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
            ActionPermission.Needs("OpenSSHTunnel",                     "ssh:run"),
            ActionPermission.Needs("DataTransfer",                      "node:run"),
            ActionPermission.Needs("BinaryDataTransfer",                "node:run"),
            ActionPermission.Needs("SecureDataTransfer",                "node:run"),
            ActionPermission.Needs("MessageTransfer",                   "node:run"),
            ActionPermission.Needs("AFRRSignal",                        "power:run"),

            #endregion

            #region What is asked of a station: edit

            ActionPermission.Needs("SetVariables",                      "variables:edit"),
            ActionPermission.Needs("ChangeConfiguration",               "variables:edit"),
            ActionPermission.Needs("SetVariableMonitoring",             "monitoring:edit"),
            ActionPermission.Needs("ClearVariableMonitoring",           "monitoring:edit"),
            ActionPermission.Needs("SetMonitoringBase",                 "monitoring:edit"),
            ActionPermission.Needs("SetMonitoringLevel",                "monitoring:edit"),
            ActionPermission.Needs("ChangeAvailability",                "availability:edit"),
            ActionPermission.Needs("SetNetworkProfile",                 "connections:edit"),
            ActionPermission.Needs("SendLocalList",                     "authorization:edit"),
            ActionPermission.Needs("ClearCache",                        "authorization:edit"),
            ActionPermission.Needs("InstallCertificate",                "certificates:edit"),
            ActionPermission.Needs("DeleteCertificate",                 "certificates:edit"),
            ActionPermission.Needs("CertificateSigned",                 "certificates:edit"),
            ActionPermission.Needs("InstallSSHKey",                     "ssh:edit"),
            ActionPermission.Needs("DeleteSSHKey",                      "ssh:edit"),
            ActionPermission.Needs("SSHKeySigned",                      "ssh:edit"),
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
            // power; one whose purpose is not read needs both.
            ActionPermission.Needs("SetChargingProfile",                "session:run",          FieldCondition.In   (Purpose21,         ofASession21)),
            ActionPermission.Needs("SetChargingProfile",                "power:edit",           FieldCondition.In   (Purpose21,         ofTheStation21)),
            ActionPermission.Needs("SetChargingProfile",                "session:run",          FieldCondition.In   (Purpose16,         ofASession16)),
            ActionPermission.Needs("SetChargingProfile",                "power:edit",           FieldCondition.Equal(Purpose16,         "ChargePointMaxProfile")),
            new ActionPermission  ("SetChargingProfile",                [ "session:run", "power:edit" ]),
            ActionPermission.Needs("ClearChargingProfile",              "session:run",          FieldCondition.In   (CriteriaPurpose21, ofASession21)),
            ActionPermission.Needs("ClearChargingProfile",              "power:edit",           FieldCondition.Equal(CriteriaPurpose21, "ChargingStationMaxProfile")),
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

    }

}
