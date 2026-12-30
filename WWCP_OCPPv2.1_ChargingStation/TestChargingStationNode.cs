/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Security.Cryptography;
using System.Collections.ObjectModel;
using System.Collections.Concurrent;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.WebSockets;

using cloud.charging.open.protocols.OCPP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using CertificateAnswer       = cloud.charging.open.protocols.OCPP.CertificateAnswer;
using CertificateAnswerStatus = cloud.charging.open.protocols.OCPP.CertificateAnswerStatus;
using CertificateHashes       = cloud.charging.open.protocols.OCPP.CertificateHashes;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// A charging station node for testing.
    /// </summary>
    public partial class TestChargingStationNode : AChargingStationNode,
                                                   IChargingStationNode,
                                                   IQueryDNSNode,
                                                   IDNSPushTestNode,
                                                   IQueryModbusNode,
                                                   IOpenSSHTunnelNode,
                                                   IEnrollCertificateNode,
                                                   IFileTransferNode
    {

        #region Data

        /// <summary>
        /// The reports accepted by GetBaseReport or GetReport, until their response is sent:
        /// the NotifyReport requests follow it. Keyed by the request itself.
        /// </summary>
        private readonly ConcurrentDictionary<Object, IReadOnlyList<ReportData>> pendingReports = new (ReferenceEqualityComparer.Instance);

        /// <summary>
        /// The monitoring reports accepted by GetMonitoringReport, until their
        /// response is sent: the NotifyMonitoringReport requests follow it.
        /// </summary>
        private readonly ConcurrentDictionary<Object, IReadOnlyList<MonitoringData>> pendingMonitoringReports = new (ReferenceEqualityComparer.Instance);

        #endregion

        #region Properties

        /// <summary>
        /// Answers a TriggerMessage of CustomTrigger - "SignSSHKey" of the white
        /// paper "OCPP-over-SSH", say - or null to leave it NotImplemented.
        /// </summary>
        public Func<CSMS.TriggerMessageRequest, Task<CS.TriggerMessageResponse?>>?  OnCustomTrigger  { get; set; }

        /// <summary>
        /// Answers a CertificateSigned - the owner of this node keeps the key the
        /// certificate was asked for, and decides whether it is the one - or
        /// null to leave it to this node, which keeps no key and only looks
        /// whether a certificate was sent.
        /// </summary>
        public Func<CSMS.CertificateSignedRequest, CancellationToken, Task<CS.CertificateSignedResponse?>>?  OnCertificateSignedByOwner  { get; set; }

        /// <summary>
        /// Answers a Reset - the owner of this node knows what a restart is, and
        /// whether something is charging that it waits for - or null to leave
        /// it to this node, which accepts it and does nothing.
        /// </summary>
        public Func<CSMS.ResetRequest, CancellationToken, Task<CS.ResetResponse?>>?  OnResetByOwner  { get; set; }

        /// <summary>
        /// Answers an UnlockConnector - the owner of this node knows what is
        /// plugged in where, and whether somebody is charging there - or null
        /// to leave it to this node and the locks of its simulated connectors.
        /// </summary>
        public Func<CSMS.UnlockConnectorRequest, CancellationToken, Task<CS.UnlockConnectorResponse?>>?  OnUnlockConnectorByOwner  { get; set; }

        /// <summary>
        /// Answers a ChangeAvailability - the owner of this node knows what is in
        /// service, and whether it can change that - or null to leave it to this
        /// node, which changes what it has, once no transaction is in the way.
        /// </summary>
        public Func<CSMS.ChangeAvailabilityRequest, CancellationToken, Task<CS.ChangeAvailabilityResponse?>>?  OnChangeAvailabilityByOwner  { get; set; }

        /// <summary>
        /// Answers a GetTransactionStatus - the owner of this node has the
        /// transactions, and the messages about them that still wait - or null to
        /// leave it to this node, which knows the EVSEs it pretends to charge on.
        /// </summary>
        public Func<CSMS.GetTransactionStatusRequest, CancellationToken, Task<CS.GetTransactionStatusResponse?>>?  OnGetTransactionStatusByOwner  { get; set; }

        /// <summary>
        /// Answers a NotifyWebPaymentStarted - the owner of this node shows
        /// that somebody is paying at an EVSE, and lets nobody else start
        /// there meanwhile - or null to leave it to this node, which only
        /// says it heard.
        /// </summary>
        public Func<CSMS.NotifyWebPaymentStartedRequest, CancellationToken, Task<CS.NotifyWebPaymentStartedResponse?>>?  OnNotifyWebPaymentStartedByOwner  { get; set; }

        /// <summary>
        /// Answers a NotifyWebPaymentFailed, the DataTransfer that says a web
        /// payment came to nothing - the owner of this node gives the EVSE
        /// free again - or null to leave it to this node and its answer to
        /// any other DataTransfer.
        /// </summary>
        public Func<CSMS.NotifyWebPaymentFailedRequest, CancellationToken, Task<DataTransferResponse?>>?  OnNotifyWebPaymentFailedByOwner  { get; set; }

        /// <summary>
        /// Answers a RequestStartTransaction - the owner of this node has the
        /// sessions and the transactions, and starts one of its own - or null
        /// to leave it to this node, which pretends to charge on its EVSEs.
        /// </summary>
        /// <remarks>
        /// The TxCtrlr and the AlignedDataCtrlr of this node would say nothing about the transactions
        /// and the energy meters of its owner, and are taken away with this. So are its authorization cache, its local authorization list
        /// and their components, as nobody is authorized by them any more, and what it says about
        /// its EVSEs and their connectors: how they stand is for its owner to say then.
        /// </remarks>
        public Func<CSMS.RequestStartTransactionRequest, CancellationToken, Task<CS.RequestStartTransactionResponse?>>?  OnRequestStartTransactionByOwner
        {
            get;
            set
            {

                field = value;

                var isThere = GetComponentConfigs(nameof(TxCtrlr)).Contains(Transactions.Settings);

                if (value is not null && isThere)
                {
                    RemoveComponent(nameof(TxCtrlr));
                    RemoveComponent(nameof(AlignedDataCtrlr));
                    RemoveComponent(nameof(SmartChargingCtrlr));
                }

                else if (value is null && !isThere)
                {
                    AddComponent(Transactions.Settings);
                    AddComponent(Transactions.AlignedSettings);
                    AddComponent(SmartCharging.Settings);
                }

                if (value is not null)
                {
                    Authorization. RemoveComponents();
                    Infrastructure.RemoveComponents();
                }
                else
                {
                    Authorization. AddComponents();
                    Infrastructure.AddComponents();
                }

            }
        }

        /// <summary>
        /// Answers a RequestStopTransaction - the owner of this node knows
        /// which of its transactions that is, and ends it - or null to leave
        /// it to this node and the EVSEs it pretends to charge on.
        /// </summary>
        public Func<CSMS.RequestStopTransactionRequest, CancellationToken, Task<CS.RequestStopTransactionResponse?>>?  OnRequestStopTransactionByOwner  { get; set; }

        /// <summary>
        /// Answers a SetDefaultTariff - the owner of this node keeps the tariff
        /// of each EVSE, and shows its price - or null to leave it to this
        /// node, which takes a tariff for the EVSEs 0 to 2 and keeps nothing.
        /// </summary>
        public Func<CSMS.SetDefaultTariffRequest, CancellationToken, Task<CS.SetDefaultTariffResponse?>>?  OnSetDefaultTariffByOwner  { get; set; }

        /// <summary>
        /// Answers a ClearTariffs - the owner of this node takes the tariffs it
        /// keeps away, and its display no longer shows their price - or null
        /// to leave it to this node, which keeps none, and answers that it
        /// cleared one.
        /// </summary>
        public Func<CSMS.ClearTariffsRequest, CancellationToken, Task<CS.ClearTariffsResponse?>>?  OnClearTariffsByOwner  { get; set; }

        /// <summary>
        /// Answers a GetTariffs - the owner of this node says which tariffs it
        /// keeps, and at which EVSEs they are in force - or null to leave it to
        /// this node, which makes some up.
        /// </summary>
        public Func<CSMS.GetTariffsRequest, CancellationToken, Task<CS.GetTariffsResponse?>>?  OnGetTariffsByOwner  { get; set; }

        /// <summary>
        /// Answers a ChangeTransactionTariff - the owner of this node runs the
        /// transaction, and charges it by the tariff given from now on - or
        /// null to leave it to this node, which accepts any.
        /// </summary>
        public Func<CSMS.ChangeTransactionTariffRequest, CancellationToken, Task<CS.ChangeTransactionTariffResponse?>>?  OnChangeTransactionTariffByOwner  { get; set; }

        /// <summary>
        /// Answers a TriggerMessage before this node does - the owner of this
        /// node knows how its EVSEs stand, and whom it registered with - or
        /// null to leave it to this node and to the owner's other answers.
        /// </summary>
        public Func<CSMS.TriggerMessageRequest, CancellationToken, Task<CS.TriggerMessageResponse?>>?  OnTriggerMessageByOwner  { get; set; }

        /// <summary>
        /// Answers a TriggerMessage of SignChargingStationCertificate,
        /// SignV2GCertificate, SignV2G20Certificate, SignCombinedCertificate or
        /// SignChargingTicketCertificate (white paper "Charging Tickets", section
        /// 10.5) - the owner of this node makes the key and sends the SignCertificate -
        /// or null to leave it to this node, which accepts the first and sends
        /// nothing.
        /// </summary>
        public Func<CSMS.TriggerMessageRequest, Task<CS.TriggerMessageResponse?>>?  OnSignCertificateTrigger  { get; set; }

        /// <summary>
        /// The largest number of report data in one NotifyReport request;
        /// a longer report is sent in several parts.
        /// </summary>
        public UInt16 ReportDataPerNotifyReport { get; set; } = 100;

        /// <summary>
        /// What answers a QueryDNS request: the name resolution of whatever this
        /// station runs in. Without one, a QueryDNS is answered Rejected with
        /// "Disabled", since nothing here resolves names that could be asked.
        /// </summary>
        public OnQueryDNSDelegate? QueryDNSProcessor { get; set; }

        /// <summary>
        /// What answers a GetDNSSubscriptions request: the DNS Push client of whatever
        /// this charging station runs in. Without one, it is answered Rejected with "Disabled".
        /// </summary>
        public OnGetDNSSubscriptionsDelegate? GetDNSSubscriptionsProcessor { get; set; }

        /// <summary>
        /// What answers a TestDNSPush request, and runs the test. Without one, it is
        /// answered Rejected with "Disabled".
        /// </summary>
        public OnTestDNSPushDelegate? TestDNSPushProcessor { get; set; }

        /// <summary>
        /// What answers a QueryModbus request: the meters of whatever this
        /// charging station runs in. Without one, a QueryModbus is answered Rejected
        /// with "NoMeter", since nothing here reads a meter that could be asked.
        /// </summary>
        public OnQueryModbusDelegate? QueryModbusProcessor { get; set; }

        /// <summary>
        /// What answers an OpenSSHTunnel request: whatever connects this station
        /// to the URL of the request and serves its SSH there. Without one, an
        /// OpenSSHTunnel is answered Rejected with "NotSupported", since nothing
        /// here would connect.
        /// </summary>
        public OnOpenSSHTunnelDelegate? OpenSSHTunnelProcessor { get; set; }

        /// <summary>
        /// What answers an EnrollCertificate request: whoever holds the keys of
        /// what this charging station runs in. Without one, an EnrollCertificate is
        /// answered Rejected with "UnknownCertificateType", since nothing here
        /// would make a key.
        /// </summary>
        public OnEnrollCertificateDelegate? EnrollCertificateProcessor { get; set; }

        /// <summary>
        /// What answers a GetLog request: whoever moves the files of the WWCP
        /// node this station runs in. Without one, this station uploads its own
        /// log: see <see cref="LogUploads"/>.
        /// </summary>
        public OnGetLogDelegate? GetLogProcessor { get; set; }

        /// <summary>
        /// What answers an UpdateFirmware request: whoever moves the files of
        /// the WWCP node this station runs in. Without one, an UpdateFirmware
        /// is answered as it always was here: Accepted, and nothing is fetched.
        /// </summary>
        public OnUpdateFirmwareDelegate? UpdateFirmwareProcessor { get; set; }

        /// <summary>
        /// Tell the CSMS how the upload of a log goes.
        /// </summary>
        public Task SendLogStatus(UploadLogStatus    Status,
                                  Int32?             LogRequestId,
                                  SourceRouting?     Destination         = null,
                                  CancellationToken  CancellationToken   = default)

        {

            lastLogStatus = (Status, LogRequestId);

            return this.SendLogStatusNotification(Status, LogRequestId, Destination: Destination, CancellationToken: CancellationToken);

        }

        private (UploadLogStatus Status, Int32? RequestId)? lastLogStatus;

        /// <summary>
        /// Tell the CSMS how the download of a firmware image goes.
        /// </summary>
        public Task SendFirmwareStatus(FirmwareStatus     Status,
                                       Int32?             UpdateFirmwareRequestId,
                                       SourceRouting?     Destination         = null,
                                       CancellationToken  CancellationToken   = default)

        {

            lastFirmwareStatus = (Status, UpdateFirmwareRequestId);

            return this.SendFirmwareStatusNotification(Status, UpdateFirmwareRequestId, Destination: Destination, CancellationToken: CancellationToken);

        }

        private (FirmwareStatus Status, Int32? RequestId)? lastFirmwareStatus;

        #endregion


        #region (internal) Memory / RememberIn(Directory) / (protected override) ReservationsChanged()

        /// <summary>
        /// What this node still knows when its process starts the next time, or null for nothing.
        /// </summary>
        internal ChargingStationMemory?      Memory           { get; private set; }

        /// <summary>
        /// Know again what was known the last time, and remember from now on what happens: see
        /// <see cref="ChargingStationMemory"/>. This includes what the CSMS has not been told yet.
        /// </summary>
        /// <param name="Directory">Where to keep this. No other node may use it.</param>
        public async Task RememberIn(String Directory)
        {

            if (Memory is not null || Connectivity.IsOnline)
                throw new InvalidOperationException("A charging station remembers what it knew before it connects, and does so once!");

            OfflineQueue        = new MessageQueue(
                                      Path.Combine(Directory, "events.jsonl"),
                                      Clock:  Clock.SteadyClock()
                                  );

            Transactions.Queue  = new MessageQueue(
                                      Path.Combine(Directory, "transactions.jsonl"),
                                      ChargingStationTransactions.MaxMessages,
                                      Clock:  Clock.SteadyClock()
                                  );

            var memory          = new ChargingStationMemory(this, Directory);

            await memory.Restore();

            Memory              = memory;

        }

        /// <inheritdoc/>
        protected override void ReservationsChanged()
            => Memory?.Save();

        #endregion

        #region Simulator / Connectivity / Transactions / Availability / Authorization / (internal) IsAccepted

        /// <summary>
        /// The hardware of this node: cables, EVs, identification tokens and the power switch.
        /// </summary>
        public ChargingStationSimulator      Simulator        { get; }

        /// <summary>
        /// Whether this node is online, and what it tells its CSMS once it is again.
        /// </summary>
        public ChargingStationConnectivity   Connectivity     { get; }

        /// <summary>
        /// The transactions of this node, where its owner does not start them.
        /// </summary>
        public ChargingStationTransactions   Transactions     { get; }

        /// <summary>
        /// What of this node is in service.
        /// </summary>
        public ChargingStationAvailability   Availability     { get; }

        /// <summary>
        /// Who may charge at this node: its authorization cache and its local authorization list.
        /// </summary>
        public ChargingStationAuthorization  Authorization    { get; }

        /// <summary>
        /// What this node says about itself, its EVSEs and their connectors in its device model.
        /// </summary>
        public ChargingInfrastructure        Infrastructure   { get; }

        /// <summary>
        /// The charging profiles of this node, and what they allow at its EVSEs.
        /// </summary>
        public ChargingStationSmartCharging  SmartCharging    { get; }

        private static readonly Result NoSmartCharging = Result.FromErrorResponse(
                                                             ResultCode.NotSupported,
                                                             "This charging station has no smart charging!"
                                                         );

        /// <summary>
        /// Whether the CSMS has accepted this node, or was never asked to: only then it may send
        /// something by itself (B01.FR.08, B02.FR.02, B03.FR.02).
        /// </summary>
        internal Boolean IsAccepted

            => !Simulator.IsBooting &&
               (LastRegistrationStatus is not RegistrationStatus status ||
                status == RegistrationStatus.Accepted);

        #endregion

        #region (private) AfterTheResponse(Request, Send) / ResponseSent(Request, SentMessageResult)

        /// <summary>
        /// What to send once the response to a request is out.
        /// </summary>
        private readonly ConcurrentDictionary<Object, Func<Task>> afterTheResponse = new (ReferenceEqualityComparer.Instance);

        /// <summary>
        /// Send something once the response to the given request is out, and not before.
        /// </summary>
        private void AfterTheResponse(Object      Request,
                                      Func<Task>  Send)

            => afterTheResponse[Request] = Send;

        /// <summary>
        /// The response to the given request is out: send what waited for it.
        /// </summary>
        private Task ResponseSent(Object              Request,
                                  SentMessageResults  SentMessageResult)
        {

            if (afterTheResponse.TryRemove(Request, out var send) &&
                SentMessageResult == SentMessageResults.Success)
            {

                // Not awaited here: this runs while the response is being sent, and the
                // answers to what is sent now come in over that same connection.
                _ = Task.Run(async () => {
                    try
                    {
                        await send();
                    }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"What follows the response to a {Request.GetType().Name}");
                    }
                });

            }

            return Task.CompletedTask;

        }

        #endregion

        #region (private) IsOngoing(TransactionId, CancellationToken)

        /// <summary>
        /// Whether the given transaction is under way here: as this node knows it,
        /// or as its owner says. Null where the owner has transactions of its own,
        /// but does not tell this node about them.
        /// </summary>
        private async Task<Boolean?> IsOngoing(Transaction_Id     TransactionId,
                                               CancellationToken  CancellationToken)
        {

            if (evses.Values.Any(evse => evse.IsCharging && evse.TransactionId == TransactionId))
                return true;

            if (OnGetTransactionStatusByOwner is Func<CSMS.GetTransactionStatusRequest, CancellationToken, Task<CS.GetTransactionStatusResponse?>> owner &&
                await owner(new CSMS.GetTransactionStatusRequest(SourceRouting.To(Id), TransactionId), CancellationToken) is CS.GetTransactionStatusResponse answered)
                return answered.OngoingIndicator;

            return OnRequestStartTransactionByOwner is null
                       ? false
                       : null;

        }

        #endregion

        #region (internal) StatusOf(EVSE, Connector) / SendStatusOf(EVSEId) / SendStatus(...) / ForgetToldStatus() / SendUntoldStatus()

        /// <summary>
        /// The status of its connectors as the CSMS knows them.
        /// </summary>
        private readonly System.Collections.Concurrent.ConcurrentDictionary<(EVSE_Id, Connector_Id), ConnectorStatus>  toldStatus = [];


        /// <summary>
        /// The status of a connector. All connectors of an EVSE are reserved where the EVSE
        /// is (H01.FR.23), and stay so when a cable is plugged in, until whom it is reserved
        /// for is there as well (G01.FR.06, G01.FR.09).
        /// </summary>
        internal ConnectorStatus StatusOf(ChargingStationEVSE       EVSE,
                                          ChargingStationConnector  Connector)
        {

            // Whoever sets a status knows better.
            if (EVSE.Status != ConnectorStatus.Available)
                return EVSE.Status;

            if (Connector.Fault.HasValue)
                return ConnectorStatus.Faulted;

            if (Availability.IsUnavailable(EVSE, Connector))
                return ConnectorStatus.Unavailable;

            if (Connector.IsPluggedIn && (!EVSE.IsReserved || EVSE.AuthorizedIdToken is not null))
                return ConnectorStatus.Occupied;

            return EVSE.IsReserved
                       ? ConnectorStatus.Reserved
                       : ConnectorStatus.Available;

        }

        /// <summary>
        /// Tell the CSMS the status of every connector of the given EVSE.
        /// </summary>
        internal async Task SendStatusOf(EVSE_Id EVSEId)
        {

            if (evses.TryGetValue(EVSEId, out var evse))
                foreach (var connector in evse.Connectors.OrderBy(connector => connector.Id))
                    await SendStatus(evse, connector, StatusOf(evse, connector));

            await TellOfMonitors();

        }

        /// <summary>
        /// Tell the CSMS the status of a connector.
        /// </summary>
        internal async Task SendStatus(ChargingStationEVSE       EVSE,
                                       ChargingStationConnector  Connector,
                                       ConnectorStatus           Status)
        {

            var response = await this.SendStatusNotification(
                                     EVSEId:              EVSE.Id,
                                     ConnectorId:         Connector.Id,
                                     Timestamp:           Now,
                                     Status:              Status,
                                     CancellationToken:   Connectivity.WhileConnected
                                 );

            if (response.Result.ResultCode == ResultCode.OK)
                toldStatus[(EVSE.Id, Connector.Id)] = Status;

        }

        /// <summary>
        /// Whatever the CSMS was told about the status of the connectors is no longer relied on.
        /// </summary>
        internal void ForgetToldStatus()
            => toldStatus.Clear();

        /// <summary>
        /// Tell the CSMS the status of every connector it does not know (B04.FR.01, B04.FR.02).
        /// </summary>
        internal async Task SendUntoldStatus()
        {
            foreach (var evse in EVSEs.OrderBy(evse => evse.Id))
                foreach (var connector in evse.Connectors.OrderBy(connector => connector.Id))
                {

                    var status = StatusOf(evse, connector);

                    if (!toldStatus.TryGetValue((evse.Id, connector.Id), out var told) || told != status)
                        await SendStatus(evse, connector, status);

                }
        }

        #endregion

        #region (private) SendPendingReport(Request, ReportRequestId, Destination, SentMessageResult)

        /// <summary>
        /// Send the report accepted for the given request, now that its response is out.
        /// </summary>
        /// <param name="Request">The GetBaseReport or GetReport request.</param>
        /// <param name="ReportRequestId">The request id the NotifyReport requests refer to.</param>
        /// <param name="Destination">Whom to send the report to.</param>
        /// <param name="SentMessageResult">How sending the response went.</param>
        private void SendPendingReport(Object              Request,
                                       Int32               ReportRequestId,
                                       SourceRouting       Destination,
                                       SentMessageResults  SentMessageResult)
        {

            if (!pendingReports.TryRemove(Request, out var reportData) ||
                SentMessageResult != SentMessageResults.Success)
            {
                return;
            }

            // Not awaited here: this runs while the response is being sent, and the
            // answers to the NotifyReport requests come in over that same connection.
            _ = Task.Run(async () => {

                try
                {

                    var generatedAt = Now;

                    await DeviceModel.SendReportAsync(
                              reportData,
                              ReportDataPerNotifyReport,
                              (sequenceNumber, part, toBeContinued) => this.NotifyReport(
                                                                           NotifyReportRequestId:   ReportRequestId,
                                                                           SequenceNumber:          sequenceNumber,
                                                                           GeneratedAt:             generatedAt,
                                                                           ReportData:              part,
                                                                           ToBeContinued:           toBeContinued,
                                                                           Destination:             Destination
                                                                       )
                          );

                }
                catch (Exception e)
                {
                    DebugX.LogException(e, $"NotifyReport {ReportRequestId}");
                }

            });

        }

        #endregion

        #region (private) SendPendingMonitoringReport(Request, ReportRequestId, Destination, SentMessageResult)

        /// <summary>
        /// Send the monitoring report accepted for the given request, now that
        /// its response is out: in parts of at most ReportDataPerNotifyReport
        /// monitored variables, as a report is sent.
        /// </summary>
        private void SendPendingMonitoringReport(Object              Request,
                                                 Int32               ReportRequestId,
                                                 SourceRouting       Destination,
                                                 SentMessageResults  SentMessageResult)
        {

            if (!pendingMonitoringReports.TryRemove(Request, out var monitoringData) ||
                SentMessageResult != SentMessageResults.Success)
            {
                return;
            }

            _ = Task.Run(async () => {

                try
                {

                    var generatedAt  = Now;
                    var parts        = monitoringData.Chunk(Math.Max((UInt16) 1, ReportDataPerNotifyReport)).ToList();

                    for (var sequenceNumber = 0; sequenceNumber < parts.Count; sequenceNumber++)
                        await this.NotifyMonitoringReport(
                                  NotifyMonitoringReportRequestId:   ReportRequestId,
                                  SequenceNumber:                    (UInt32) sequenceNumber,
                                  GeneratedAt:                       generatedAt,
                                  MonitoringData:                    parts[sequenceNumber],
                                  ToBeContinued:                     sequenceNumber < parts.Count - 1,
                                  Destination:                       Destination
                              );

                }
                catch (Exception e)
                {
                    DebugX.LogException(e, $"NotifyMonitoringReport {ReportRequestId}");
                }

            });

        }

        #endregion

        #region (private static) SenderOf(Path) / StatusInfoOf(Answer)

        /// <summary>
        /// Who sent a request, as a certificate source writes it down: the node
        /// it came from, or "CSMS" where its path does not say.
        /// </summary>
        private static String SenderOf(NetworkPath Path)

            => Path is { Length: > 0 }
                   ? Path.Source.ToString()
                   : "CSMS";

        /// <summary>
        /// Why a certificate source said no, as the response says it - nothing
        /// where it said yes, or did not say why.
        /// </summary>
        private static StatusInfo? StatusInfoOf(CertificateAnswer Answer)

            => Answer.ReasonCode is not null
                   ? new StatusInfo(Answer.ReasonCode, Answer.AdditionalInfo)
                   : null;

        #endregion


        #region Constructor(s)

        /// <summary>
        /// Create a new networking node for testing.
        /// </summary>
        /// <param name="Id">The unique identification of this networking node.</param>
        public TestChargingStationNode(NetworkingNode_Id       Id,
                                       String                  VendorName,
                                       String                  Model,
                                       I18NString?             Description                    = null,
                                       String?                 SerialNumber                   = null,
                                       String?                 FirmwareVersion                = null,
                                       Modem?                  Modem                          = null,

                                       IEnumerable<EVSESpec>?  EVSEs                          = null,
                                       OCPP.IEnergyMeter?      UplinkEnergyMeter              = null,

                                       TimeSpan?               DefaultRequestTimeout          = null,

                                       SignaturePolicy?        SignaturePolicy                = null,
                                       SignaturePolicy?        ForwardingSignaturePolicy      = null,

                                       Boolean                 HTTPAPI_Disabled               = false,
                                       IPPort?                 HTTPAPI_Port                   = null,
                                       String?                 HTTPAPI_ServerName             = null,
                                       String?                 HTTPAPI_ServiceName            = null,
                                       EMailAddress?           HTTPAPI_RobotEMailAddress      = null,
                                       String?                 HTTPAPI_RobotGPGPassphrase     = null,
                                       Boolean                 HTTPAPI_EventLoggingDisabled   = false,

                                       OCPP_WebAPI?            WebAPI                         = null,
                                       Boolean                 WebAPI_Disabled                = false,
                                       HTTPPath?               WebAPI_Path                    = null,

                                       WebSocketServer?        ControlWebSocketServer         = null,

                                       Boolean                 DisableSendHeartbeats          = false,
                                       TimeSpan?               SendHeartbeatsEvery            = null,

                                       Boolean                 DisableMaintenanceTasks        = false,
                                       TimeSpan?               MaintenanceEvery               = null,

                                       CustomData?             CustomData                     = null,
                                       IDNSClient?             DNSClient                      = null,

                                       TimeProvider?           Clock                          = null)

            : base(Id,
                   VendorName,
                   Model,
                   Description,
                   SerialNumber,
                   FirmwareVersion,
                   Modem,

                   EVSEs,
                   UplinkEnergyMeter,

                   DefaultRequestTimeout,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   HTTPAPI_Disabled,
                   HTTPAPI_Port,
                   HTTPAPI_ServerName,
                   HTTPAPI_ServiceName,
                   HTTPAPI_RobotEMailAddress,
                   HTTPAPI_RobotGPGPassphrase,
                   HTTPAPI_EventLoggingDisabled,

                   WebAPI,
                   WebAPI_Disabled,
                   WebAPI_Path,

                   ControlWebSocketServer,

                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,

                   DisableMaintenanceTasks,
                   MaintenanceEvery,

                   CustomData,
                   DNSClient,
                   Clock)

        #endregion

        {

            this.Simulator      = new ChargingStationSimulator    (this);
            this.Connectivity   = new ChargingStationConnectivity (this);
            this.Transactions   = new ChargingStationTransactions (this);
            this.Availability   = new ChargingStationAvailability (this);
            this.Authorization  = new ChargingStationAuthorization(this);
            this.Infrastructure = new ChargingInfrastructure      (this);
            this.SmartCharging  = new ChargingStationSmartCharging(this);
            this.EventStreams   = new ChargingStationEventStreams (this);
            this.DERControls    = new ChargingStationDERControls  (this);

            FollowTheClock();

            // The file server may well be the CSMS (N01.FR.15).
            this.LogUploads     = new LogUploads(
                                      this.Clock,
                                      () => CertificateSources.
                                                Installed([ InstallCertificateUse.CSMSRootCertificate.ToString() ]).
                                                Select   (installed => installed.Certificate)
                                  );

            NoteDownWhatIsSaid();

            this.MonitoringSettings = new MonitoringCtrlr(
                                          new MonitoringCtrlr.ItemsPerMessageClass { SetVariableMonitoring = 100,   ClearVariableMonitoring = 100   },
                                          new MonitoringCtrlr.BytesPerMessageClass { SetVariableMonitoring = 65535, ClearVariableMonitoring = 65535 },
                                          Enabled:                 true,
                                          Available:               true,
                                          OfflineQueuingSeverity:  Severities.Debug.AsNumber(),
                                          Monitors:                () => VariableMonitors
                                      ) {
                                          MaxPeriodicEventStreams = 10
                                      };

            AddComponent(Transactions.Settings);
            AddComponent(Transactions.AlignedSettings);
            AddComponent(MonitoringSettings);
            AddComponent(SmartCharging.Settings);
            Authorization. AddComponents();
            Infrastructure.AddComponents();

            NetworkConfigurations = new NetworkConfigurations(this);
            NetworkConfigurations.KeepHere();

            #region The policy table (white paper "Signed OCPP Messages and Signer Roles", chapter 5)

            // What this node's signature policy needs to hold a signer against the policy
            // table. Nothing of it is looked at while the mode of the policy is "Off".
            OCPP.SignaturePolicy.IncomingDirection  ??= "CSMS->CS";

            // The roles of a test node are its user roles, and only the admin may do anything:
            // a real station asks its node's role model instead.
            OCPP.SignaturePolicy.PermissionsOfRole  ??= role => role == ChargingStationSettings.UserRoles.Admin.ToString()
                                                                    ? [ "*:read", "*:edit", "*:run" ]
                                                                    : [];

            // What a role may do is what its role assignment says of it, where it says
            // less than the node does (section 6.2). A role nobody may do anything as is
            // none of this node's.
            var permissionsOfTheNode                  = OCPP.SignaturePolicy.PermissionsOfRole;

            SignerRoles.OwnerRole                     = ChargingStationSettings.UserRoles.Admin.ToString();
            SignerRoles.PermissionsOfRole             = role => permissionsOfTheNode(role).ToArray() is { Length: > 0 } permissions
                                                                    ? permissions
                                                                    : null;

            OCPP.SignaturePolicy.PermissionsOfRole    = role => SignerRoles.PermissionsOf(role);

            if (!OCPP.SignaturePolicy.ActionPermissions.Any())
                OCPP.SignaturePolicy.AddActionPermissions(ChargingStationActionPermissions.Default(
                                                              TakesItsFirstOwner: () => SignerRoles.AllowFirstOwnerByNetwork && !SignerRoles.HasOwner
                                                          ));

            foreach (var action in ChargingStationActionPermissions.ActionsDecidedPerEntry)
                OCPP.SignaturePolicy.ActionsDecidedPerEntry.Add(action);

            #endregion


            this.OnQRCodeChanged += (timestamp, chargingStation, evseId, qrCodeURL, remainingTime, endTime, ct) => {
                DebugX.Log($"New QR-Code URL for EVSE '{chargingStation.Id}/{evseId}': {qrCodeURL} ({(UInt32) remainingTime.TotalSeconds} sec.)");
                return Task.CompletedTask;
            };


            //Directory.CreateDirectory(Path.Combine(AppContext.BaseDirectory, "HTTPSSEs"));


            #region Certificates

            #region OnCertificateSigned

            OCPP.IN.OnCertificateSigned += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming CertificateSigned request{(request.CertificateType.HasValue ? $"(certificate type: {request.CertificateType.Value})" : "")}!");

                // The owner has the key it was asked for, and says whether this
                // is its certificate. Without an owner nothing is kept.
                if (OnCertificateSignedByOwner is Func<CSMS.CertificateSignedRequest, CancellationToken, Task<CS.CertificateSignedResponse?>> owner &&
                    await owner(request, ct) is CS.CertificateSignedResponse answered)
                {
                    return answered;
                }

                if (Certificates is not null)
                    return Certificates.Take(request, send => AfterTheResponse(request, send));

                return new CertificateSignedResponse(
                           Request:      request,
                           Status:       request.CertificateChain.FirstOrDefault()?.Parsed is not null
                                             ? CertificateSignedStatus.Accepted
                                             : CertificateSignedStatus.Rejected,
                           StatusInfo:   null,
                           CustomData:   null
                       );

            };

            OCPP.OUT.OnCertificateSignedResponseSent += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         response,
                                                         runtime,
                                                         sentMessageResult,
                                                         ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnInstallCertificate

            OCPP.IN.OnInstallCertificate += async (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming InstallCertificate request (certificate type: {request.CertificateType}!");

                // Only an accepted certificate is kept: a rejected one must not
                // replace the one installed before it, which is up to the source.
                var answer = Certificates is not null

                                 ? await Certificates.Kept.InstallAsync(
                                       request.CertificateType.ToString(),
                                       request.CertificateGroup?.ToString(),
                                       request.Certificate,
                                       SenderOf(request.NetworkPath),
                                       ct
                                   )

                                 : await CertificateSources.InstallAsync(
                                       request.CertificateType.ToString(),
                                       request.CertificateGroup?.ToString(),
                                       request.Certificate,
                                       SenderOf(request.NetworkPath),
                                       ct
                                   );

                return new InstallCertificateResponse(
                           Request:      request,
                           Status:       answer.Status switch {
                                             CertificateAnswerStatus.Accepted  => InstallCertificateStatus.Accepted,
                                             CertificateAnswerStatus.Rejected  => InstallCertificateStatus.Rejected,
                                             _                                      => InstallCertificateStatus.Failed
                                         },
                           StatusInfo:   StatusInfoOf(answer),
                           CustomData:   null
                       );

            };

            #endregion

            #region OnGetInstalledCertificateIds

            OCPP.IN.OnGetInstalledCertificateIds += (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetInstalledCertificateIds request for certificate types: {request.CertificateTypes.Select(certificateType => certificateType).AggregateWith(", ")}!");

                // Of every type of its own where none is named - the OCPP 1.6
                // name of a type is no type of OCPP 2.x -, each with its own type,
                // named by the hashes OCPP names a certificate by, and with what
                // it is for here as the "context" of its customData.
                var certificateHashDataChain = CertificateSources.Installed(request.CertificateTypes.Select(certificateType => certificateType.ToString())).
                                                                  Select   (installed => {
                                                                                var hashes   = CertificateHashes.Of(installed.Certificate);
                                                                                var context  = CertificateSources.ContextOf(installed.CertificateType, installed.Certificate);
                                                                                return new CertificateHashDataChain(
                                                                                           new CertificateHashData(
                                                                                               HashAlgorithm:         HashAlgorithm.Parse(hashes.HashAlgorithm),
                                                                                               IssuerNameHash:        hashes.IssuerNameHash,
                                                                                               IssuerPublicKeyHash:   hashes.IssuerKeyHash,
                                                                                               SerialNumber:          hashes.SerialNumber,
                                                                                               CustomData:            null
                                                                                           ),
                                                                                           GetCertificateIdUse.Parse(installed.CertificateType),
                                                                                           CustomData: context is null
                                                                                                           ? null
                                                                                                           : new CustomData(Vendor_Id.GraphDefined,
                                                                                                                            new JObject(new JProperty("context", context)))
                                                                                       );
                                                                            }).
                                                                  Concat   (Certificates is not null &&
                                                                            (!request.CertificateTypes.Any() || request.CertificateTypes.Contains(GetCertificateIdUse.V2GCertificateChain))
                                                                                ? Certificates.V2GChains()
                                                                                : []).
                                                                  ToArray();

                return Task.FromResult(
                           new GetInstalledCertificateIdsResponse(
                               Request:                    request,
                               Status:                     certificateHashDataChain.Length > 0
                                                               ? GetInstalledCertificateStatus.Accepted
                                                               : GetInstalledCertificateStatus.NotFound,
                               CertificateHashDataChain:   certificateHashDataChain,
                               StatusInfo:                 null,
                               CustomData:                 null
                           )
                       );

            };

            #endregion

            #region OnDeleteCertificate

            OCPP.IN.OnDeleteCertificate += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming DeleteCertificate request!");

                var hashes = new CertificateHashes(
                                 request.CertificateHashData.HashAlgorithm.ToString(),
                                 request.CertificateHashData.IssuerNameHash,
                                 request.CertificateHashData.IssuerPublicKeyHash,
                                 request.CertificateHashData.SerialNumber
                             );

                var answer = Certificates?.Delete(hashes) ??
                             await CertificateSources.DeleteAsync(
                                       hashes,
                                       SenderOf(request.NetworkPath),
                                       ct,
                                       // Nothing asked over the connection of the request.
                                       AnsweringOver: request.NetworkPath is { Length: > 0 } path ? path.Last : null
                                   );

                if (answer.Status == CertificateAnswerStatus.Accepted)
                    Certificates?.Kept.Save();

                return new DeleteCertificateResponse(
                           Request:      request,
                           Status:       answer.Status switch {
                                             CertificateAnswerStatus.Accepted  => DeleteCertificateStatus.Accepted,
                                             CertificateAnswerStatus.NotFound  => DeleteCertificateStatus.NotFound,
                                             _                                      => DeleteCertificateStatus.Failed
                                         },
                           StatusInfo:   StatusInfoOf(answer),
                           CustomData:   null
                       );

            };

            #endregion

            #region OnNotifyCRL

            OCPP.IN.OnNotifyCRL += (timestamp,
                                    sender,
                                    connection,
                                    request,
                                    ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming NotifyCRL request!");

                // NotifyCRLRequestId
                // Availability
                // Location

                return Task.FromResult(
                           new NotifyCRLResponse(
                               Request:      request,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion

            #region Charging

            #region ChargingProfiles

            #region OnSetChargingProfile

            OCPP.IN.OnSetChargingProfile += (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetChargingProfile for '{request.EVSEId}'!");

                // Without smart charging this is answered with a CALLERROR (K01.FR.29).
                if (!SmartCharging.IsEnabled)
                    return Task.FromResult(
                               new SetChargingProfileResponse(
                                   request,
                                   ChargingProfileStatus.Rejected,
                                   Result:  NoSmartCharging
                               )
                           );

                if (SmartCharging.Set(request.EVSEId, request.ChargingProfile) is StatusInfo reason)
                    return Task.FromResult(
                               new SetChargingProfileResponse(
                                   request,
                                   ChargingProfileStatus.Rejected,
                                   reason
                               )
                           );

                AfterTheResponse(request, SmartCharging.ApplyAndTell);

                return Task.FromResult(
                           new SetChargingProfileResponse(
                               request,
                               ChargingProfileStatus.Accepted
                           )
                       );

            };

            OCPP.OUT.OnSetChargingProfileResponseSent += (timestamp,
                                                        sender,
                                                        connection,
                                                        request,
                                                        response,
                                                        runtime,
                                                        sentMessageResult,
                                                        ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetChargingProfiles

            OCPP.IN.OnGetChargingProfiles += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetChargingProfiles request ({request.GetChargingProfilesRequestId}) for '{request.EVSEId}'!");

                var reports = SmartCharging.Find(request.EVSEId, request.ChargingProfile);

                if (reports.Count > 0)
                    AfterTheResponse(request, async () => {
                        for (var i = 0; i < reports.Count; i++)
                            await this.ReportChargingProfiles(
                                      ReportChargingProfilesRequestId:   (Int32) request.GetChargingProfilesRequestId,
                                      ChargingLimitSource:               reports[i].Source,
                                      EVSEId:                            reports[i].EVSEId,
                                      ChargingProfiles:                  reports[i].Profiles,
                                      ToBeContinued:                     i < reports.Count - 1
                                  );
                    });

                // "NoProfiles" where nothing is reported: a CSMS told "Accepted"
                // waits for a ReportChargingProfiles (use case K09).
                return Task.FromResult(
                           new GetChargingProfilesResponse(
                               request,
                               reports.Count > 0
                                   ? GetChargingProfileStatus.Accepted
                                   : GetChargingProfileStatus.NoProfiles
                           )
                       );

            };

            OCPP.OUT.OnGetChargingProfilesResponseSent += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         response,
                                                         runtime,
                                                         sentMessageResult,
                                                         ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnClearChargingProfile

            OCPP.IN.OnClearChargingProfile += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming ClearChargingProfile request for charging profile identification '{request.ChargingProfileId}'!");

                // By its id, or by whatever else is given, all of it together.
                var hasCleared = request.ChargingProfileId.HasValue
                                     ? SmartCharging.Clear(request.ChargingProfileId.Value)
                                     : request.ChargingProfileCriteria is not null &&
                                       SmartCharging.Clear(request.ChargingProfileCriteria);

                if (hasCleared)
                    AfterTheResponse(request, SmartCharging.ApplyAndTell);

                return Task.FromResult(
                           new ClearChargingProfileResponse(
                               Request:      request,
                               Status:       hasCleared
                                                 ? ClearChargingProfileStatus.Accepted
                                                 : ClearChargingProfileStatus.Unknown,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnClearChargingProfileResponseSent += (timestamp,
                                                          sender,
                                                          connection,
                                                          request,
                                                          response,
                                                          runtime,
                                                          sentMessageResult,
                                                          ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #endregion

            #region Tariffs

            #region OnChangeTransactionTariff

            OCPP.IN.OnChangeTransactionTariff +=
                async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it runs the
                // transaction, and charges it.
                if (OnChangeTransactionTariffByOwner is Func<CSMS.ChangeTransactionTariffRequest, CancellationToken, Task<CS.ChangeTransactionTariffResponse?>> owner &&
                    await owner(request, ct) is CS.ChangeTransactionTariffResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming ChangeTransactionTariff '{request.Tariff}' for transaction '{request.TransactionId}'!");

                return new ChangeTransactionTariffResponse(
                               Request:      request,
                               Status:       //transactions.ContainsKey(request.TransactionId)
                                             //    ? TariffStatus.Accepted
                                             //    : TariffStatus.Rejected,
                                             TariffChangeStatus.Accepted,
                               StatusInfo:   null,
                               CustomData:   null
                           );

            };

            #endregion

            #region OnClearTariffs

            OCPP.IN.OnClearTariffs +=
                async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it keeps the
                // tariffs, and shows what they cost.
                if (OnClearTariffsByOwner is Func<CSMS.ClearTariffsRequest, CancellationToken, Task<CS.ClearTariffsResponse?>> owner &&
                    await owner(request, ct) is CS.ClearTariffsResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming ClearTariffs '{request}'!");

                return new ClearTariffsResponse(
                           Request:               request,
                           ClearTariffsResults:   [
                                                      new ClearTariffsResult(
                                                          TariffId:    Tariff_Id.New(),
                                                          Status:      TariffClearStatus.Accepted,
                                                          StatusInfo:  null
                                                      )
                                                  ],
                           CustomData:            null
                           );

            };

            #endregion

            #region OnGetTariffs

            OCPP.IN.OnGetTariffs +=
                async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it knows the
                // tariffs it keeps.
                if (OnGetTariffsByOwner is Func<CSMS.GetTariffsRequest, CancellationToken, Task<CS.GetTariffsResponse?>> owner &&
                    await owner(request, ct) is CS.GetTariffsResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming GetTariffs '{request}'!");

                return new GetTariffsResponse(
                           Request:             request,
                           Status:              TariffGetStatus.Accepted,
                           TariffAssignments:   [
                                                    new TariffAssignment(
                                                        TariffId:    Tariff_Id.New(),
                                                        TariffKind:  TariffKind.DefaultTariff,
                                                        EVSEIds:     [ EVSE_Id.Parse(1), EVSE_Id.Parse(2)],
                                                        IdTokens:    [ IdToken.NewRandomRFID4().Value, IdToken.NewRandomRFID7().Value ]
                                                    )
                                                ],
                           StatusInfo:          null,
                           CustomData:          null
                           );

            };

            #endregion

            #region OnSetDefaultTariff

            OCPP.IN.OnSetDefaultTariff +=
                async (timestamp, sender, connection, request, ct) => {

                // The owner's to answer, where it has an answer: it keeps the
                // tariffs, and shows what they cost.
                if (OnSetDefaultTariffByOwner is Func<CSMS.SetDefaultTariffRequest, CancellationToken, Task<CS.SetDefaultTariffResponse?>> owner &&
                    await owner(request, ct) is CS.SetDefaultTariffResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming DefaultTariff '{request.Tariff}' for {(request.EVSEId.Value == 0 ? "all EVSEs" : $"for EVSE '{request.EVSEId}'")}!");

                return new SetDefaultTariffResponse(
                           Request:      request,
                           Status:       request.EVSEId.Value <= 2
                                             ? TariffSetStatus.Accepted
                                             : TariffSetStatus.Rejected,
                           StatusInfo:   null,
                           CustomData:   null
                       );

            };

            #endregion

            #endregion

            #region Transactions

            #region OnCancelReservation

            OCPP.IN.OnCancelReservation += (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            ct) => {

                var evseId   = Reservations.FirstOrDefault(reservation => reservation.Id == request.ReservationId)?.EVSEId;
                var success  = CancelReservation(request.ReservationId);

                // How the EVSEs stand is the owner's to tell, where there is one.
                if (success && evseId.HasValue && OnTriggerMessageByOwner is null)
                    AfterTheResponse(request, () => SendStatusOf(evseId.Value));

                DebugX.Log($"Charging station '{Id}': Incoming CancelReservation request for reservation id '{request.ReservationId}': {(success ? "accepted" : "rejected")}!");

                // ReservationId

                return Task.FromResult(
                           new CancelReservationResponse(
                               Request:      request,
                               Status:       success
                                                 ? CancelReservationStatus.Accepted
                                                 : CancelReservationStatus.Rejected,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnCancelReservationResponseSent += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         response,
                                                         runtime,
                                                         sentMessageResult,
                                                         ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetTransactionStatus

            OCPP.IN.OnGetTransactionStatus += async (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     ct) => {

                // The owner's to answer, where it has an answer: the transactions
                // are its own.
                if (OnGetTransactionStatusByOwner is Func<CSMS.GetTransactionStatusRequest, CancellationToken, Task<CS.GetTransactionStatusResponse?>> owner &&
                    await owner(request, ct) is CS.GetTransactionStatusResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming GetTransactionStatus for '{request.TransactionId}'!");

                // TransactionId

                // Ongoing where a transaction was asked for and is charging here, not
                // ongoing where this node knows none like it, and nothing said of it
                // where none was asked for (use case E14).
                return new GetTransactionStatusResponse(
                           request,
                           MessagesInQueue:    Transactions.MessagesInQueue(request.TransactionId),
                           OngoingIndicator:   request.TransactionId.HasValue
                                                   ? evses.Values.Any(evse => evse.IsCharging && evse.TransactionId == request.TransactionId)
                                                   : null
                       );

            };

            #endregion

            #region OnNotifyWebPaymentStarted

            OCPP.IN.OnNotifyWebPaymentStarted += async (timestamp,
                                                        sender,
                                                        connection,
                                                        request,
                                                        ct) => {

                // The owner's to answer, where it has an answer: this node
                // has no display to show a payment on.
                if (OnNotifyWebPaymentStartedByOwner is Func<CSMS.NotifyWebPaymentStartedRequest, CancellationToken, Task<CS.NotifyWebPaymentStartedResponse?>> owner &&
                    await owner(request, ct) is CS.NotifyWebPaymentStartedResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming NotifyWebPaymentStarted request (EVSE id: {request.EVSEId}, timeout: '{request.Timeout.TotalSeconds} secs)!");

                return new NotifyWebPaymentStartedResponse(
                           Request:     request,
                           CustomData:  null
                       );

            };

            #endregion

            #region OnRequestStartTransaction

            OCPP.IN.OnRequestStartTransaction += async (timestamp,
                                                        sender,
                                                        connection,
                                                        request,
                                                        ct) => {

                // The owner's to answer, where it has an answer: its sessions
                // are the ones that charge, not the EVSEs this node pretends on.
                if (OnRequestStartTransactionByOwner is Func<CSMS.RequestStartTransactionRequest, CancellationToken, Task<CS.RequestStartTransactionResponse?>> owner &&
                    await owner(request, ct) is CS.RequestStartTransactionResponse answered)
                    return answered;

                // B02.FR.05
                if (!IsAccepted)
                    return new RequestStartTransactionResponse(request, RequestStartStopStatus.Rejected);

                DebugX.Log($"Charging station '{Id}': Incoming RequestStartTransaction for '{(request.EVSEId?.ToString() ?? "-")}'!");

                // Somebody may have plugged in already, and even have started a transaction with
                // that: this one is only refused where somebody is authorized there.
                if (request.EVSEId.HasValue &&
                    evses.TryGetValue(request.EVSEId.Value, out var evse) &&
                    Availability.MayBeUsed(evse)                          &&
                   !Authorization.IsMasterPass(request.GroupIdToken)      &&
                   (ReservationOf(evse.Id) is not Reservation reservation ||
                    reservation.Admits(request.IdToken)                  ||
                   (request.GroupIdToken is not null && reservation.Admits(request.GroupIdToken))))
                {

                    // Without smart charging the profile is ignored (F01.FR.12), and otherwise it has to
                    // be one a transaction can begin with (F01.FR.09, F01.FR.11).
                    if (request.ChargingProfile is not null &&
                        SmartCharging.IsEnabled             &&
                        SmartCharging.WhyNot(evse.Id, request.ChargingProfile, IsForARemoteStart: true) is StatusInfo reason)
                    {
                        return new RequestStartTransactionResponse(
                                   Request:         request,
                                   Status:          RequestStartStopStatus.Rejected,
                                   StatusInfo:      reason
                               );
                    }

                    var wasReserved = evse.IsReserved;

                    // The CSMS has not made sure of who this is, and wants the station to do so (F01.FR.01).
                    if (Authorization.Settings.AuthorizeRemoteStart         &&
                        request.IdToken.Type != IdTokenType.Central         &&
                        request.IdToken.Type != IdTokenType.NoAuthorization &&
                        Transactions.MayBeAuthorized(evse, request.IdToken, request.GroupIdToken))
                    {

                        AfterTheResponse(request, () => Simulator.StartRemotely(evse, request));

                        return new RequestStartTransactionResponse(
                                   Request:         request,
                                   Status:          RequestStartStopStatus.Accepted,
                                   TransactionId:   evse.IsCharging
                                                        ? evse.TransactionId
                                                        : null
                               );

                    }

                    if (Transactions.Authorize(evse, request.IdToken, request.GroupIdToken, request))
                    {

                        AfterTheResponse(request, async () => {

                            if (wasReserved)
                                await SendStatusOf(evse.Id);

                            await Transactions.Send(evse);

                        });

                        // Without a transaction yet, its identification is told once it starts (F01.FR.13, F02.FR.01).
                        return new RequestStartTransactionResponse(
                                   Request:         request,
                                   Status:          RequestStartStopStatus.Accepted,
                                   TransactionId:   evse.IsCharging
                                                        ? evse.TransactionId
                                                        : null,
                                   StatusInfo:      null,
                                   CustomData:      null
                               );

                    }

                }

                return new RequestStartTransactionResponse(
                           request,
                           RequestStartStopStatus.Rejected
                       );

            };

            OCPP.OUT.OnRequestStartTransactionResponseSent += (timestamp,
                                                               sender,
                                                               connection,
                                                               request,
                                                               response,
                                                               runtime,
                                                               sentMessageResult,
                                                               ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnRequestStopTransaction

            OCPP.IN.OnRequestStopTransaction += async (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       ct) => {

                // The owner's to answer, where it has an answer: it knows its
                // transactions, this node only the ones it made up.
                if (OnRequestStopTransactionByOwner is Func<CSMS.RequestStopTransactionRequest, CancellationToken, Task<CS.RequestStopTransactionResponse?>> owner &&
                    await owner(request, ct) is CS.RequestStopTransactionResponse answered)
                    return answered;

                // B02.FR.05
                if (!IsAccepted)
                    return new RequestStopTransactionResponse(request, RequestStartStopStatus.Rejected);

                DebugX.Log($"Charging station '{Id}': Incoming RequestStopTransaction for '{request.TransactionId}'!");

                var evse = evses.Values.FirstOrDefault(evse => evse.IsCharging && request.TransactionId == evse.TransactionId);

                if (evse is null)
                    return new RequestStopTransactionResponse(
                               request,
                               RequestStartStopStatus.Rejected
                           );

                Transactions.Stop(
                    evse,
                    TriggerReason.RemoteStop,
                    StopTransactionReason.Remote
                );

                AfterTheResponse(request, () => Transactions.Send(evse));

                return new RequestStopTransactionResponse(
                           request,
                           RequestStartStopStatus.Accepted
                       );

            };

            OCPP.OUT.OnRequestStopTransactionResponseSent += (timestamp,
                                                              sender,
                                                              connection,
                                                              request,
                                                              response,
                                                              runtime,
                                                              sentMessageResult,
                                                              ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnReserveNow

            OCPP.IN.OnReserveNow += (timestamp,
                                     sender,
                                     connection,
                                     request,
                                     ct) => {

                var controller  = GetComponentConfigs(nameof(ReservationCtrlr)).OfType<ReservationCtrlr>().FirstOrDefault();

                // Not where reservations are switched off, and without an EVSE only
                // where this is offered (H01.FR.18, H01.FR.19).
                var status      = controller?.Enabled == true &&
                                  (request.EVSEId.HasValue || controller.NonEvseSpecific == true)
                                      ? Reserve(request, Now)
                                      : ReservationStatus.Rejected;

                // How the EVSEs stand is the owner's to tell, where there is one.
                if (status == ReservationStatus.Accepted && request.EVSEId.HasValue && OnTriggerMessageByOwner is null)
                    AfterTheResponse(request, () => SendStatusOf(request.EVSEId.Value));

                DebugX.Log($"Charging station '{Id}': Incoming ReserveNow request (reservation id: {request.Id}, idToken: '{request.IdToken.Value}'{(request.EVSEId.HasValue ? $", evseId: '{request.EVSEId.Value}'" : "")}): {status}!");

                return Task.FromResult(
                           new ReserveNowResponse(
                               Request:      request,
                               Status:       status,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnReserveNowResponseSent += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  response,
                                                  runtime,
                                                  sentMessageResult,
                                                  ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #endregion


            #region OnGetCompositeSchedule

            OCPP.IN.OnGetCompositeSchedule += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetCompositeSchedule request for the next {request.Duration.TotalMinutes} minutes of EVSE '{request.EVSEId}'!");

                if (!SmartCharging.IsEnabled)
                    return Task.FromResult(
                               new GetCompositeScheduleResponse(
                                   Request:      request,
                                   Status:       GenericStatus.Rejected,
                                   Result:       NoSmartCharging
                               )
                           );

                // K08.FR.07
                if (request.ChargingRateUnit.HasValue &&
                   !SmartCharging.Settings.RateUnit.Contains(request.ChargingRateUnit.Value))
                {
                    return Task.FromResult(
                               new GetCompositeScheduleResponse(
                                   Request:      request,
                                   Status:       GenericStatus.Rejected,
                                   StatusInfo:   new StatusInfo("UnsupportedRateUnit", "The chargingRateUnit is not supported!")
                               )
                           );
                }

                var schedule = SmartCharging.CompositeSchedule(
                                   request.EVSEId,
                                   request.Duration,
                                   request.ChargingRateUnit
                               );

                // K08.FR.05
                return Task.FromResult(
                           new GetCompositeScheduleResponse(
                               Request:      request,
                               Status:       schedule is not null
                                                 ? GenericStatus.Accepted
                                                 : GenericStatus.Rejected,
                               Schedule:     schedule,
                               StatusInfo:   schedule is not null
                                                 ? null
                                                 : new StatusInfo("UnknownEvse", $"There is no EVSE {request.EVSEId}!"),
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnNotifyAllowedEnergyTransfer

            OCPP.IN.OnNotifyAllowedEnergyTransfer += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming NotifyAllowedEnergyTransfer request allowing energy transfer modes: '{request.AllowedEnergyTransferModes.Select(mode => mode.ToString()).AggregateWith(", ")}'!");

                // Q02.FR.06. Who has no vehicle that could do something else accepts nothing.
                var tellTheVehicle = ISO15118?.MayUse(request.TransactionId, request.AllowedEnergyTransferModes);

                if (tellTheVehicle is not null)
                    AfterTheResponse(request, tellTheVehicle);

                return Task.FromResult(
                           new NotifyAllowedEnergyTransferResponse(
                               Request:      request,
                               Status:       tellTheVehicle is not null
                                                 ? NotifyAllowedEnergyTransferStatus.Accepted
                                                 : NotifyAllowedEnergyTransferStatus.Rejected,
                               StatusInfo:   tellTheVehicle is not null
                                                 ? null
                                                 : ISO15118 is null
                                                       ? new StatusInfo("NotEnabled", "This charging station does not speak ISO 15118!")
                                                       : new StatusInfo("TxNotFound", $"There is no transaction '{request.TransactionId}' of a vehicle that speaks ISO 15118!"),
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnNotifyAllowedEnergyTransferResponseSent += (timestamp,
                                                                   sender,
                                                                   connection,
                                                                   request,
                                                                   response,
                                                                   runtime,
                                                                   sentMessageResult,
                                                                   ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnUnlockConnector

            OCPP.IN.OnUnlockConnector += async (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                ct) => {

                // The owner's to answer, where it has an answer: it knows
                // its locks, this node only those of its simulator.
                if (OnUnlockConnectorByOwner is Func<CSMS.UnlockConnectorRequest, CancellationToken, Task<CS.UnlockConnectorResponse?>> owner &&
                    await owner(request, ct) is CS.UnlockConnectorResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming UnlockConnector request for EVSE '{request.EVSEId}' and connector '{request.ConnectorId}'!");

                // Without a lock this is answered with a CALLERROR (F05.FR.07).
                if (Transactions.Unlock(request.EVSEId, request.ConnectorId) is not UnlockStatus status)
                    return new UnlockConnectorResponse(
                               Request:      request,
                               Status:       UnlockStatus.NotSupported,
                               Result:       Result.FromErrorResponse(
                                                 ResultCode.NotSupported,
                                                 $"Connector {request.ConnectorId} of EVSE {request.EVSEId} has no lock!"
                                             )
                           );

                // Why it may not have worked (G05.FR.02).
                if (evses.TryGetValue(request.EVSEId, out var evse))
                    AfterTheResponse(request, () => Transactions.Send(evse));

                return new UnlockConnectorResponse(
                           Request:      request,
                           Status:       status,
                           StatusInfo:   null,
                           CustomData:   null
                       );

            };

            OCPP.OUT.OnUnlockConnectorResponseSent += (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       response,
                                                       runtime,
                                                       sentMessageResult,
                                                       ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnUpdateDynamicSchedule

            OCPP.IN.OnUpdateDynamicSchedule += (timestamp,
                                               sender,
                                               connection,
                                               request,
                                               ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming UpdateDynamicSchedule request for charging profile '{request.ChargingProfileId}'!");

                if (!SmartCharging.IsEnabled)
                    return Task.FromResult(
                               new UpdateDynamicScheduleResponse(
                                   Request:      request,
                                   Status:       ChargingProfileStatus.Rejected,
                                   Result:       NoSmartCharging
                               )
                           );

                var reason = SmartCharging.Update(request.ChargingProfileId, request.ScheduleUpdate);

                if (reason is null)
                    AfterTheResponse(request, SmartCharging.ApplyAndTell);

                return Task.FromResult(
                           new UpdateDynamicScheduleResponse(
                               Request:      request,
                               Status:       reason is null
                                                 ? ChargingProfileStatus.Accepted
                                                 : ChargingProfileStatus.Rejected,
                               StatusInfo:   reason,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnUpdateDynamicScheduleResponseSent += (timestamp,
                                                           sender,
                                                           connection,
                                                           request,
                                                           response,
                                                           runtime,
                                                           sentMessageResult,
                                                           ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnUsePriorityCharging

            OCPP.IN.OnUsePriorityCharging += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming UsePriorityCharging request for transaction '{request.TransactionId}': {(request.Activate ? "active" : "disabled")}!");

                if (!SmartCharging.IsEnabled)
                    return Task.FromResult(
                               new UsePriorityChargingResponse(
                                   Request:      request,
                                   Status:       PriorityChargingStatus.Rejected,
                                   Result:       NoSmartCharging
                               )
                           );

                var (status, info) = SmartCharging.UsePriorityCharging(request.TransactionId, request.Activate);

                if (status == PriorityChargingStatus.Accepted)
                    AfterTheResponse(request, () => SmartCharging.TellOfPriority(request.TransactionId, request.Activate));

                return Task.FromResult(
                           new UsePriorityChargingResponse(
                               Request:      request,
                               Status:       status,
                               StatusInfo:   info,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnUsePriorityChargingResponseSent += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         response,
                                                         runtime,
                                                         sentMessageResult,
                                                         ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #endregion

            #region Common

            #region BinaryDataStreamsExtensions

            #region Files

            #region OnDeleteFile

            OCPP.IN.OnDeleteFile += (timestamp,
                                     sender,
                                     connection,
                                     request,
                                     ct) => {

                DebugX.Log($"Charging Station '{Id}': Incoming DeleteFile request: {request.FileName}!");

                return Task.FromResult(
                           request.FileName.ToString() == "/hello/world.txt"

                               ? new DeleteFileResponse(
                                     Request:      request,
                                     FileName:     request.FileName,
                                     Status:       DeleteFileStatus.Success,
                                     CustomData:   null
                                 )

                               : new DeleteFileResponse(
                                     Request:      request,
                                     FileName:     request.FileName,
                                     Status:       DeleteFileStatus.NotFound,
                                     CustomData:   null
                                 )
                       );

            };


            OCPP.FORWARD.OnDeleteFileRequestFilter += (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       cancellationToken) =>

                Task.FromResult(
                    RequestForwardingDecision<DeleteFileRequest, DeleteFileResponse>.FORWARD(request)
                );

            #endregion

            #region OnGetFile

            OCPP.IN.OnGetFile += (timestamp,
                                  sender,
                                  connection,
                                  request,
                                  ct) => {


                DebugX.Log($"Charging Station '{Id}' GetFile: {request.FileName}!");

                var fileContent = "Hello world!".ToUTF8Bytes();

                return Task.FromResult(
                           request.FileName.ToString() == "/hello/world.txt"

                               ? new GetFileResponse(
                                     Request:           request,
                                     FileName:          request.FileName,
                                     Status:            GetFileStatus.Success,
                                     FileContent:       fileContent,
                                     FileContentType:   ContentType.Text.Plain,
                                     FileSHA256:        SHA256.HashData(fileContent),
                                     FileSHA512:        SHA512.HashData(fileContent)
                                 )

                               : new GetFileResponse(
                                     Request:           request,
                                     FileName:          request.FileName,
                                     Status:            GetFileStatus.NotFound
                                 )
                       );

            };

            #endregion

            #region OnListDirectory

            OCPP.IN.OnListDirectory += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                var directoryListing = new DirectoryListing();
                directoryListing.AddFile("/hello/world.txt");

                DebugX.Log($"Charging Station '{Id}': Incoming ListDirectory request: {request.DirectoryPath}!");

                return Task.FromResult(
                           request.DirectoryPath.ToString() == "/hello"

                               ? new ListDirectoryResponse(
                                     Request:            request,
                                     DirectoryPath:      request.DirectoryPath,
                                     Status:             ListDirectoryStatus.Success,
                                     DirectoryListing:   directoryListing,
                                     CustomData:         null
                                 )

                               : new ListDirectoryResponse(
                                     Request:            request,
                                     DirectoryPath:      request.DirectoryPath,
                                     Status:             ListDirectoryStatus.NotFound,
                                     DirectoryListing:   null,
                                     CustomData:         null
                                 )
                       );

            };

            #endregion

            #region OnSendFile

            OCPP.IN.OnSendFile += (timestamp,
                                   sender,
                                   connection,
                                   request,
                                   ct) => {

                DebugX.Log($"Charging Station '{Id}': Incoming SendFile request: {request.FileName}!");

                return Task.FromResult(
                           request.FileName.ToString() == "/hello/world.txt"

                               ? new SendFileResponse(
                                     Request:      request,
                                     FileName:     request.FileName,
                                     Status:       SendFileStatus.Success,
                                     CustomData:   null
                                 )

                               : new SendFileResponse(
                                     Request:      request,
                                     FileName:     request.FileName,
                                     Status:       SendFileStatus.NotFound,
                                     CustomData:   null
                                 )
                       );

            };

            #endregion

            #endregion


            #region OnBinaryDataTransfer

            OCPP.IN.OnBinaryDataTransfer += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                DebugX.Log($"Charging Station '{Id}': Incoming BinaryDataTransfer request: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data?.ToHexString() ?? "-"}!");

                // VendorId
                // MessageId
                // Data

                var responseBinaryData = request.Data;

                if (request.Data is not null)
                    responseBinaryData = request.Data.Reverse();

                return Task.FromResult(
                           request.VendorId == Vendor_Id.GraphDefined

                               ? new BinaryDataTransferResponse(
                                       Request:                request,
                                       NetworkPath:            NetworkPath.From(Id),
                                       Status:                 BinaryDataTransferStatus.Accepted,
                                       AdditionalStatusInfo:   null,
                                       Data:                   responseBinaryData
                                   )

                               : new BinaryDataTransferResponse(
                                       Request:                request,
                                       NetworkPath:            NetworkPath.From(Id),
                                       Status:                 BinaryDataTransferStatus.Rejected,
                                       AdditionalStatusInfo:   null,
                                       Data:                   responseBinaryData
                                   )
                       );

            };


            OCPP.FORWARD.OnBinaryDataTransferRequestFilter += (timestamp,
                                                               sender,
                                                               connection,
                                                               request,
                                                               cancellationToken) =>

                Task.FromResult(
                    new RequestForwardingDecision<BinaryDataTransferRequest, BinaryDataTransferResponse>(
                        request,
                        ForwardingDecisions.FORWARD
                    )
                );

            #endregion

            #endregion

            #region E2E Security Extensions

            #region Signer roles and the signature policy (white paper "Signed OCPP Messages and Signer Roles", section 6.4)

            // What the signer role table refuses is answered with its reason: the reason
            // code of the status info is one of the SignerRoleReasons.
            static StatusInfo? Why(Boolean Accepted, SignerRoleReasons Reason, String? ErrorResponse)
                => Accepted
                       ? null
                       : new StatusInfo(Reason.ToString(), ErrorResponse);

            #region OnAddSignerRole

            OCPP.IN.OnAddSignerRole += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                var accepted = SignerRoles.TryAdd(request.SignerRole, out var reason, out var errorResponse);

                return Task.FromResult(
                           new AddSignerRoleResponse(
                               Request:      request,
                               Status:       accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               StatusInfo:   Why(accepted, reason, errorResponse)
                           )
                       );

            };

            #endregion

            #region OnUpdateSignerRole

            OCPP.IN.OnUpdateSignerRole += (timestamp,
                                           sender,
                                           connection,
                                           request,
                                           ct) => {

                var accepted = SignerRoles.TryUpdate(request.SignerRole, out var reason, out var errorResponse);

                return Task.FromResult(
                           new UpdateSignerRoleResponse(
                               Request:      request,
                               Status:       accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               StatusInfo:   Why(accepted, reason, errorResponse)
                           )
                       );

            };

            #endregion

            #region OnDeleteSignerRole

            OCPP.IN.OnDeleteSignerRole += (timestamp,
                                           sender,
                                           connection,
                                           request,
                                           ct) => {

                var accepted = SignerRoles.TryDelete(request.Role, request.Version, out var reason, out var errorResponse);

                return Task.FromResult(
                           new DeleteSignerRoleResponse(
                               Request:      request,
                               Status:       accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               StatusInfo:   Why(accepted, reason, errorResponse)
                           )
                       );

            };

            #endregion

            #region OnGetSignerRoles

            OCPP.IN.OnGetSignerRoles += (timestamp,
                                         sender,
                                         connection,
                                         request,
                                         ct) =>

                Task.FromResult(
                    new GetSignerRolesResponse(
                        Request:       request,
                        Status:        GenericStatus.Accepted,
                        SignerRoles:   SignerRoles.Assignments.
                                           Where (assignment => !request.Roles.Any() || request.Roles.Contains(assignment.Role)).
                                           Select(assignment => assignment.JSON)
                    )
                );

            #endregion

            #region OnSetSignaturePolicy

            OCPP.IN.OnSetSignaturePolicy += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                var accepted = SignerRoles.TrySetPolicy(request.Policy, OCPP.SignaturePolicy, out var reason, out var errorResponse);

                return Task.FromResult(
                           new SetSignaturePolicyResponse(
                               Request:      request,
                               Status:       accepted ? GenericStatus.Accepted : GenericStatus.Rejected,
                               StatusInfo:   Why(accepted, reason, errorResponse)
                           )
                       );

            };

            #endregion

            #region OnGetSignaturePolicy

            OCPP.IN.OnGetSignaturePolicy += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) =>

                Task.FromResult(
                    new GetSignaturePolicyResponse(
                        Request:   request,
                        Status:    GenericStatus.Accepted,
                        Policy:    SignerRoles.Policy
                    )
                );

            #endregion

            #endregion

            #region OnSecureDataTransfer

            OCPP.IN.OnSecureDataTransfer += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                DebugX.Log($"Charging Station '{Id}': Incoming SecureDataTransfer request!");

                // VendorId
                // MessageId
                // Data

                // Null for a method this node does not know, or an AES-GCM tag that does not verify.
                var plaintext           = request.TryDecrypt(GetDecryptionKey(request.NetworkPath.Source, request.KeyId));
                var secureData          = plaintext?.ToUTF8String();
                var responseSecureData  = secureData?.Reverse();
                var keyId               = (UInt16) 1;

                return Task.FromResult(
                           plaintext is not null

                               ? SecureDataTransferResponse.Encrypt(
                                     Request:                request,
                                     Status:                 SecureDataTransferStatus.Accepted,
                                     Destination:            SourceRouting.To(request.NetworkPath.Source),
                                     Parameter:              request.Parameter,
                                     KeyId:                  keyId,
                                     Key:                    GetEncryptionKey    (request.NetworkPath.Source, keyId),
                                     Nonce:                  GetEncryptionNonce  (request.NetworkPath.Source, keyId),
                                     Counter:                GetEncryptionCounter(request.NetworkPath.Source, keyId),
                                     Payload:                responseSecureData?.ToUTF8Bytes() ?? [],
                                     AdditionalStatusInfo:   null,

                                     SignKeys:               null,
                                     SignInfos:              null,
                                     Signatures:             null,

                                     EventTrackingId:        request.EventTrackingId,
                                     NetworkPath:            NetworkPath.From(Id)

                                 )

                               : new SecureDataTransferResponse(
                                     Request:                request,
                                     NetworkPath:            NetworkPath.From(Id),
                                     Status:                 SecureDataTransferStatus.Rejected,
                                     AdditionalStatusInfo:   null,
                                     Ciphertext:             responseSecureData?.ToUTF8Bytes()
                                 )
                       );

            };


            //OCPP.FORWARD.OnSecureDataTransferRequest += (timestamp,
            //                                             sender,
            //                                             connection,
            //                                             request,
            //                                             cancellationToken) =>

            //    Task.FromResult(
            //        new ForwardingDecision<SecureDataTransferRequest, SecureDataTransferResponse>(
            //            request,
            //            ForwardingResult.FORWARD
            //        )
            //    );

            #endregion

            #endregion


            #region OnDataTransfer

            OCPP.IN.OnDataTransfer += async (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                // A web payment that came to nothing is the owner's to hear
                // of, where it listens: it is the one that showed the payment.
                if (OnNotifyWebPaymentFailedByOwner is Func<CSMS.NotifyWebPaymentFailedRequest, CancellationToken, Task<DataTransferResponse?>> owner &&
                    request.VendorId.TextId       == "cloud.charging.open"    &&
                    request.MessageId?.TextId      == "NotifyWebPaymentFailed")
                {

                    String? why = "The data is no JSON object.";

                    if (request.Data is not JObject data ||
                        !CSMS.NotifyWebPaymentFailedRequest.TryParse(data,
                                                                      request.RequestId,
                                                                      request.Destination,
                                                                      request.NetworkPath,
                                                                      out var failed,
                                                                      out why,
                                                                      request.RequestTimestamp,
                                                                      request.RequestTimeout,
                                                                      request.EventTrackingId))
                        return new DataTransferResponse(
                                   Request:       request,
                                   NetworkPath:   NetworkPath.From(Id),
                                   Status:        DataTransferStatus.Rejected,
                                   Data:          null,
                                   StatusInfo:    new StatusInfo(ReasonCode: "FormatViolation", AdditionalInfo: why),
                                   CustomData:    null
                               );

                    if (await owner(failed, ct) is DataTransferResponse answered)
                        return answered;

                }

                DebugX.Log($"Charging Station '{Id}': Incoming DataTransfer: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data?.ToString() ?? "-"}!");

                var responseData = request.Data;

                if (request.Data is not null)
                {

                    if      (request.Data.Type == JTokenType.String)
                        responseData = request.Data.ToString().Reverse();

                    else if (request.Data.Type == JTokenType.Object) {

                        var responseObject = new JObject();

                        foreach (var property in (request.Data as JObject)!)
                        {
                            if (property.Value?.Type == JTokenType.String)
                                responseObject.Add(property.Key,
                                                    property.Value.ToString().Reverse());
                        }

                        responseData = responseObject;

                    }

                    else if (request.Data.Type == JTokenType.Array) {

                        var responseArray = new JArray();

                        foreach (var element in (request.Data as JArray)!)
                        {
                            if (element?.Type == JTokenType.String)
                                responseArray.Add(element.ToString().Reverse());
                        }

                        responseData = responseArray;

                    }

                }


                var response =  request.VendorId == Vendor_Id.GraphDefined

                                    ? new DataTransferResponse(
                                          Request:       request,
                                          NetworkPath:   NetworkPath.From(Id),
                                          Status:        DataTransferStatus.Accepted,
                                          Data:          responseData,
                                          StatusInfo:    null,
                                          CustomData:    null
                                      )

                                    : new DataTransferResponse(
                                          Request:       request,
                                          NetworkPath:   NetworkPath.From(Id),
                                          Status:        DataTransferStatus.UnknownVendorId,
                                          Data:          null,
                                          StatusInfo:    null,
                                          CustomData:    null
                                      );


                return response;

            };


            OCPP.FORWARD.OnDataTransferRequestFilter += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         ct) => {

                if (request.Data?.ToString() == "Please REJECT!")
                {

                    var response = new DataTransferResponse(
                                       request,
                                       DataTransferStatus.Rejected,
                                       Result: Result.Filtered("This message is not allowed!")
                                   );

                    // The response is sent to whoever asked, as this node's answer: signed
                    // by this node, as its signature policy says, like any answer of its own.
                    OCPP.SignaturePolicy.SignResponseMessage(
                        response,
                        response.ToJSON(
                            true,
                            OCPP.CustomDataTransferResponseSerializer,
                            OCPP.CustomStatusInfoSerializer,
                            OCPP.CustomSignatureSerializer,
                            OCPP.CustomCustomDataSerializer
                        ),
                        out _
                    );

                    return Task.FromResult(
                               new RequestForwardingDecision<DataTransferRequest, DataTransferResponse>(
                                   request,
                                   ForwardingDecisions.REJECT,
                                   response,
                                   response.ToJSON(
                                       false,
                                       OCPP.CustomDataTransferResponseSerializer,
                                       OCPP.CustomStatusInfoSerializer,
                                       OCPP.CustomSignatureSerializer,
                                       OCPP.CustomCustomDataSerializer
                                   ),
                                   "The message was REJECTED!"
                               )
                           );

                }

                else
                    return Task.FromResult(
                               new RequestForwardingDecision<DataTransferRequest, DataTransferResponse>(
                                   request,
                                   ForwardingDecisions.FORWARD
                               )
                           );

            };

            #endregion

            #region OnMessageTransfer

            OCPP.IN.OnMessageTransferMessageReceived += (timestamp,
                                                         sender,
                                                         connection,
                                                         request,
                                                         ct) => {

                DebugX.Log($"Charging Station '{Id}': Incoming MessageTransfer: {request.VendorId}.{request.MessageId?.ToString() ?? "-"}: {request.Data?.ToString() ?? "-"}!");

                var responseData = request.Data;

                if (request.Data is not null)
                {

                    if      (request.Data.Type == JTokenType.String)
                        responseData = request.Data.ToString().Reverse();

                    else if (request.Data.Type == JTokenType.Object) {

                        var responseObject = new JObject();

                        foreach (var property in (request.Data as JObject)!)
                        {
                            if (property.Value?.Type == JTokenType.String)
                                responseObject.Add(property.Key,
                                                    property.Value.ToString().Reverse());
                        }

                        responseData = responseObject;

                    }

                    else if (request.Data.Type == JTokenType.Array) {

                        var responseArray = new JArray();

                        foreach (var element in (request.Data as JArray)!)
                        {
                            if (element?.Type == JTokenType.String)
                                responseArray.Add(element.ToString().Reverse());
                        }

                        responseData = responseArray;

                    }

                }

                return Task.CompletedTask;

            };


            OCPP.FORWARD.OnMessageTransferMessageFilter += (timestamp,
                                                            sender,
                                                            connection,
                                                            request,
                                                            ct) => {

                if (request.Data?.ToString() == "Please REJECT!")
                {

                    //var response = new DataTransferResponse(
                    //                   request,
                    //                   DataTransferStatus.Rejected,
                    //                   Result: Result.Filtered("This message is not allowed!")
                    //               );

                    return Task.FromResult(
                               new MessageForwardingDecision<MessageTransferMessage>(
                                   request,
                                   ForwardingDecisions.REJECT,
                                   //response,
                                   //response.ToJSON(
                                   //    OCPP.CustomDataTransferResponseSerializer,
                                   //    OCPP.CustomStatusInfoSerializer,
                                   //    OCPP.CustomSignatureSerializer,
                                   //    OCPP.CustomCustomDataSerializer
                                   //),
                                   RejectMessage: "The message was REJECTED!"
                               )
                           );

                }

                else
                    return Task.FromResult(
                               MessageForwardingDecision<MessageTransferMessage>.FORWARD(request)
                           );

            };

            #endregion

            #endregion

            #region Customer

            #region OnClearDisplayMessage

            OCPP.IN.OnClearDisplayMessage += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                ClearDisplayMessageResponse? response = null;

                DebugX.Log($"Charging station '{Id}': Incoming ClearDisplayMessage request ({request.DisplayMessageId})!");

                // DisplayMessageId

                if (ClearDisplayMessage(request.DisplayMessageId)) {

                    response = new ClearDisplayMessageResponse(
                                   request,
                                   ClearMessageStatus.Accepted
                               );

                }

                else
                    response = new ClearDisplayMessageResponse(
                                   request,
                                   ClearMessageStatus.Unknown
                               );

                return Task.FromResult(response);

            };

            #endregion

            #region OnCostUpdated

            OCPP.IN.OnCostUpdated += (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      ct) => {

                CostUpdatedResponse? response = null;

                DebugX.Log($"Charging station '{Id}': Incoming CostUpdated request '{request.TotalCost}' for transaction '{request.TransactionId}'!");

                // TotalCost
                // TransactionId

                if (transactions.ContainsKey(request.TransactionId) ||
                    evses.Values.Any(evse => evse.IsCharging && evse.TransactionId == request.TransactionId)) {

                    totalCosts.AddOrUpdate(request.TransactionId,
                                           request.TotalCost,
                                           (transactionId, totalCost) => request.TotalCost);

                    response = new CostUpdatedResponse(
                                   request
                               );

                }

                else
                    response = new CostUpdatedResponse(
                                   request,
                                   Result.GenericError($"Unknown transaction identification '{request.TransactionId}'!")
                               );

                return Task.FromResult(response);

            };

            #endregion

            #region OnCustomerInformation

            OCPP.IN.OnCustomerInformation += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming CustomerInformation request ({request.CustomerInformationRequestId})!");

                var (status, statusInfo, then) = AnswerTo(request);

                if (then is not null)
                    AfterTheResponse(request, then);

                return Task.FromResult(
                           new CustomerInformationResponse(
                               request,
                               status,
                               statusInfo
                           )
                       );

            };

            OCPP.OUT.OnCustomerInformationResponseSent += (timestamp,
                                                           sender,
                                                           connection,
                                                           request,
                                                           response,
                                                           runtime,
                                                           sentMessageResult,
                                                           ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetDisplayMessages

            OCPP.IN.OnGetDisplayMessages += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                    DebugX.Log($"Charging station '{Id}': Incoming GetDisplayMessages request ({request.GetDisplayMessagesRequestId})!");

                    var found = DisplayMessages.
                                    Where(displayMessage =>  request.Ids is null || !request.Ids.Any() || request.Ids.Contains(displayMessage.Id)).
                                    Where(displayMessage => !request.State.   HasValue || displayMessage.State    == request.State).
                                    Where(displayMessage => !request.Priority.HasValue || displayMessage.Priority == request.Priority.Value).
                                    ToArray();

                    if (found.Length > 0)
                        AfterTheResponse(
                            request,
                            () => this.NotifyDisplayMessages(
                                      NotifyDisplayMessagesRequestId:   request.GetDisplayMessagesRequestId,
                                      MessageInfos:                     found,
                                      ToBeContinued:                    false,
                                      CustomData:                       null
                                  )
                        );

                    return Task.FromResult(
                               new GetDisplayMessagesResponse(
                                   request,
                                   found.Length > 0
                                       ? GetDisplayMessagesStatus.Accepted
                                       : GetDisplayMessagesStatus.Unknown
                               )
                           );

            };

            OCPP.OUT.OnGetDisplayMessagesResponseSent += (timestamp,
                                                          sender,
                                                          connection,
                                                          request,
                                                          response,
                                                          runtime,
                                                          sentMessageResult,
                                                          ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnSetDisplayMessage

            OCPP.IN.OnSetDisplayMessage += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                var status = request.Message.TransactionId is Transaction_Id transactionId &&
                             await IsOngoing(transactionId, ct) == false
                                 ? DisplayMessageStatus.UnknownTransaction
                                 : SetDisplayMessage(request.Message, Now);

                DebugX.Log($"Charging station '{Id}': Incoming SetDisplayMessage '{request.Message.Messages.First().Content}': {status}!");

                return new SetDisplayMessageResponse(
                           Request:      request,
                           Status:       status,
                           StatusInfo:   null,
                           CustomData:   null
                       );

            };

            // The transactions of the owner end with a TransactionEvent as well.
            OCPP.OUT.OnTransactionEventRequestSent += (timestamp,
                                                       sender,
                                                       connection,
                                                       request,
                                                       sentMessageResult,
                                                       ct) => {

                if (request.EventType == TransactionEvents.Ended)
                    ClearDisplayMessagesOf(request.TransactionInfo.Id);

                return Task.CompletedTask;

            };

            #endregion

            #endregion

            #region DeviceModel

            #region VariableMonitoring

            WireEventStreams();
            WireDERControls();
            WireBatterySwap();

            #region OnSetMonitoringBase

            OCPP.IN.OnSetMonitoringBase += (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetMonitoringBase request ({request.MonitoringBase}).");

                // N03.FR.02
                var isSupported = VariableMonitors.SetBase(request.MonitoringBase);

                AfterTheResponse(request, MonitorsChanged);

                Memory?.Save();

                return Task.FromResult(
                           new SetMonitoringBaseResponse(
                               Request:      request,
                               Status:       isSupported
                                                 ? GenericDeviceModelStatus.Accepted
                                                 : GenericDeviceModelStatus.NotSupported,
                               StatusInfo:   isSupported
                                                 ? null
                                                 : new StatusInfo("InvalidValue", $"There is no monitoring base '{request.MonitoringBase}'."),
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnGetMonitoringReport

            OCPP.IN.OnGetMonitoringReport += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetMonitoringReport request ({request.GetMonitoringReportRequestId}).");

                var monitoringData = VariableMonitors.Report(request.MonitoringCriteria, request.ComponentVariables);

                // The report follows the response, see OnGetMonitoringReportResponseSent.
                if (monitoringData.Count > 0)
                    pendingMonitoringReports[request] = monitoringData;

                return Task.FromResult(
                           new GetMonitoringReportResponse(
                               Request:      request,
                               Status:       monitoringData.Count > 0
                                                 ? GenericDeviceModelStatus.Accepted
                                                 : GenericDeviceModelStatus.EmptyResultSet,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnGetMonitoringReportResponseSent += (timestamp,
                                                           sender,
                                                           connection,
                                                           request,
                                                           response,
                                                           runtime,
                                                           sentMessageResult,
                                                           ct) => {

                SendPendingMonitoringReport(
                    request,
                    request.GetMonitoringReportRequestId,
                    SourceRouting.To(request.NetworkPath.Source),
                    sentMessageResult
                );

                return Task.CompletedTask;

            };

            #endregion

            #region OnSetMonitoringLevel

            OCPP.IN.OnSetMonitoringLevel += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetMonitoringLevel request ({request.Severity}).");

                // N05.FR.02
                var isInRange = request.Severity != Severities.Unknown;

                if (isInRange)
                {
                    VariableMonitors.SetLevel(request.Severity);
                    Memory?.Save();
                }

                return Task.FromResult(
                           new SetMonitoringLevelResponse(
                               Request:      request,
                               Status:       isInRange
                                                 ? GenericStatus.Accepted
                                                 : GenericStatus.Rejected,
                               StatusInfo:   isInRange
                                                 ? null
                                                 : new StatusInfo("ValueOutOfRange", "A severity is between 0 and 9."),
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnSetVariableMonitoring

            OCPP.IN.OnSetVariableMonitoring += (timestamp,
                                                sender,
                                                connection,
                                                request,
                                                ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetVariableMonitoring request ({request.MonitoringData.Count()} monitor(s)).");

                var results = VariableMonitors.Set(
                                  request,
                                  (name, evse) => GetComponentConfigs(name, evse),
                                  OCPP.SignaturePolicy,
                                  Now
                              );

                Memory?.Save();

                AfterTheResponse(request, MonitorsChanged);

                return Task.FromResult(
                           new SetVariableMonitoringResponse(
                               Request:                request,
                               SetMonitoringResults:   results,
                               CustomData:             null
                           )
                       );

            };

            OCPP.OUT.OnSetVariableMonitoringResponseSent += (timestamp,
                                                             sender,
                                                             connection,
                                                             request,
                                                             response,
                                                             runtime,
                                                             sentMessageResult,
                                                             ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnClearVariableMonitoring

            OCPP.IN.OnClearVariableMonitoring += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming ClearVariableMonitoring request (VariableMonitoringIds: {request.VariableMonitoringIds.AggregateWith(", ")})");

                var results = VariableMonitors.Clear(request.VariableMonitoringIds);

                // N13.FR.05
                AfterTheResponse(request, MonitorsChanged);

                Memory?.Save();

                return Task.FromResult(
                           new ClearVariableMonitoringResponse(
                               Request:                  request,
                               ClearMonitoringResults:   results,
                               CustomData:               null
                           )
                       );

            };

            #endregion

            #endregion

            #region Variables

            #region OnGetBaseReport

            OCPP.IN.OnGetBaseReport += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetBaseReport request ({request.GetBaseReportRequestId}, {request.ReportBase}).");

                var (status, reportData) = DeviceModel.BaseReport(
                                               request,
                                               AllComponentConfigs,
                                               OCPP.SignaturePolicy
                                           );

                // The report follows the response, see OnGetBaseReportResponseSent.
                if (status == GenericDeviceModelStatus.Accepted)
                    pendingReports[request] = reportData;

                return Task.FromResult(
                           new GetBaseReportResponse(
                               Request:      request,
                               Status:       status,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnGetBaseReportResponseSent += (timestamp,
                                                     sender,
                                                     connection,
                                                     request,
                                                     response,
                                                     runtime,
                                                     sentMessageResult,
                                                     ct) => {

                SendPendingReport(
                    request,
                    (Int32) request.GetBaseReportRequestId,
                    SourceRouting.To(request.NetworkPath.Source),
                    sentMessageResult
                );

                return Task.CompletedTask;

            };

            #endregion

            #region OnGetReport

            OCPP.IN.OnGetReport += (timestamp,
                                    sender,
                                    connection,
                                    request,
                                    ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetReport request ({request.GetReportRequestId}).");

                var (status, reportData) = DeviceModel.Report(
                                               request,
                                               AllComponentConfigs,
                                               OCPP.SignaturePolicy
                                           );

                // The report follows the response, see OnGetReportResponseSent.
                if (status == GenericDeviceModelStatus.Accepted)
                    pendingReports[request] = reportData;

                return Task.FromResult(
                           new GetReportResponse(
                               Request:      request,
                               Status:       status,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            OCPP.OUT.OnGetReportResponseSent += (timestamp,
                                                 sender,
                                                 connection,
                                                 request,
                                                 response,
                                                 runtime,
                                                 sentMessageResult,
                                                 ct) => {

                SendPendingReport(
                    request,
                    request.GetReportRequestId,
                    SourceRouting.To(request.NetworkPath.Source),
                    sentMessageResult
                );

                return Task.CompletedTask;

            };

            #endregion

            #region OnSetVariables

            OCPP.IN.OnSetVariables += async (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                DebugX.Log($"Charging station '{Id}': {request.VariableData.Count()} SetVariables request(s)");

                // Who may set what is for the policy table, entry by entry: the signature
                // policy of this node decides each of them (DeviceModel.SetVariablesAsync).
                // In its mode "Off", the default, every entry is applied as before.

                var results = await DeviceModel.SetVariablesAsync(
                                        request,
                                        (name, evse) => GetComponentConfigs(name, evse),
                                        OCPP.SignaturePolicy,
                                        ct,
                                        NewInstanceOf
                                    );

                Memory?.Note(request, results);

                foreach (var (data, result) in request.VariableData.Zip(results))
                    if (result.AttributeStatus == SetVariableStatus.Accepted ||
                        result.AttributeStatus == SetVariableStatus.RebootRequired)
                    {
                        VariableMonitors.Written(data.Component, data.Variable);
                    }

                Transactions.WaitForTheClock();
                Transactions.SampledDataChanged();

                AfterTheResponse(request, TellOfMonitors);

                return new SetVariablesResponse(
                           Request:             request,
                           SetVariableResults:  results,
                           CustomData:          null
                       );

            };

            OCPP.OUT.OnSetVariablesResponseSent += (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    response,
                                                    runtime,
                                                    sentMessageResult,
                                                    ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetVariables

            OCPP.IN.OnGetVariables += (timestamp,
                                       sender,
                                       connection,
                                       request,
                                       ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetVariables request accepted.");

                return Task.FromResult(
                           new GetVariablesResponse(
                               Request:     request,
                               Results:     DeviceModel.GetVariables(
                                                request,
                                                (name, evse) => GetComponentConfigs(name, evse),
                                                OCPP.SignaturePolicy
                                            ),
                               CustomData:  null
                           )
                       );

            };

            #endregion

            #endregion


            #region OnChangeAvailability

            OCPP.IN.OnChangeAvailability += async (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   ct) => {

                // The owner's to answer, where it has an answer: it knows what is
                // in service, and this node only what it has.
                if (OnChangeAvailabilityByOwner is Func<CSMS.ChangeAvailabilityRequest, CancellationToken, Task<CS.ChangeAvailabilityResponse?>> owner &&
                    await owner(request, ct) is CS.ChangeAvailabilityResponse answered)
                    return answered;

                DebugX.Log($"Charging station '{Id}': Incoming ChangeAvailability request {request.OperationalStatus.AsText()}{(request.EVSE is not null ? $" for EVSE '{request.EVSE.Id}'{(request.EVSE.ConnectorId.HasValue ? $"/{request.EVSE.ConnectorId}" : "")}" : "")}!");

                var (status, then) = Availability.Change(request);

                if (then is not null)
                    AfterTheResponse(request, then);

                return new ChangeAvailabilityResponse(
                           Request:      request,
                           Status:       status,
                           CustomData:   null
                       );

            };

            OCPP.OUT.OnChangeAvailabilityResponseSent += (timestamp,
                                                          sender,
                                                          connection,
                                                          request,
                                                          response,
                                                          runtime,
                                                          sentMessageResult,
                                                          ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetLog

            OCPP.IN.OnGetLog += (timestamp,
                                 sender,
                                 connection,
                                 request,
                                 ct) => {

                if (GetLogProcessor is OnGetLogDelegate processor)
                    return processor(timestamp, sender, connection, request, ct);

                DebugX.Log($"Charging station '{Id}': Incoming GetLog request ({request.LogRequestId}) for the {request.LogType}.");

                return Task.FromResult(AnswerTo(request));

            };

            OCPP.OUT.OnGetLogResponseSent += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              response,
                                              runtime,
                                              sentMessageResult,
                                              ct)

                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnSetNetworkProfile

            OCPP.IN.OnSetNetworkProfile += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetNetworkProfile request for configuration slot {request.ConfigurationSlot}!");

                if (SetNetworkProfileProcessor is OnSetNetworkProfileDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return NetworkConfigurations.Set(request);

            };

            #endregion

            #region OnTriggerMessage

            OCPP.IN.OnTriggerMessage += async (timestamp,
                                               sender,
                                               connection,
                                               request,
                                               ct) => {

                // The owner's to answer first, where it has an answer: how
                // the EVSEs stand, and whom this node registered with.
                if (OnTriggerMessageByOwner is Func<CSMS.TriggerMessageRequest, CancellationToken, Task<CS.TriggerMessageResponse?>> owner &&
                    await owner(request, ct) is CS.TriggerMessageResponse byOwner)
                    return byOwner;

                // A CustomTrigger is the owner's to answer: "SignSSHKey" of the
                // white paper "OCPP-over-SSH", say. None, and it is rejected.
                if (request.RequestedMessage == MessageTrigger.CustomTrigger)
                    return OnCustomTrigger is Func<CSMS.TriggerMessageRequest, Task<CS.TriggerMessageResponse?>> customTrigger &&
                           await customTrigger(request) is CS.TriggerMessageResponse answered
                               ? answered
                               : new TriggerMessageResponse(request, TriggerMessageStatus.NotImplemented);

                // A certificate is asked for by whoever keeps the key: the owner.
                if ((request.RequestedMessage == MessageTrigger.SignChargingStationCertificate ||
                     request.RequestedMessage == MessageTrigger.SignV2GCertificate             ||
                     request.RequestedMessage == MessageTrigger.SignV2G20Certificate           ||
                     request.RequestedMessage == MessageTrigger.SignCombinedCertificate        ||
                     request.RequestedMessage == MessageTrigger.SignChargingTicketCertificate) &&
                    OnSignCertificateTrigger is Func<CSMS.TriggerMessageRequest, Task<CS.TriggerMessageResponse?>> signCertificateTrigger &&
                    await signCertificateTrigger(request) is CS.TriggerMessageResponse asked)
                {
                    return asked;
                }

                DebugX.Log($"Charging station '{Id}': Incoming TriggerMessage request for '{request.RequestedMessage}'{(request.EVSE is not null ? $" at EVSE '{request.EVSE.Id}'" : "")}!");

                // What is accepted is sent (F06.FR.10), and after the answer (F06.FR.04).
                TriggerMessageResponse Accept(Func<Task> Send)
                {
                    AfterTheResponse(request, Send);
                    return new TriggerMessageResponse(request, TriggerMessageStatus.Accepted);
                }

                var evse      = request.EVSE is not null && evses.TryGetValue(request.EVSE.Id, out var knownEVSE)
                                    ? knownEVSE
                                    : null;

                var rejected  = new TriggerMessageResponse(request, TriggerMessageStatus.Rejected);


                // Not once the CSMS has accepted one (F06.FR.17).
                if (request.RequestedMessage == MessageTrigger.BootNotification)
                    return LastRegistrationStatus == RegistrationStatus.Accepted
                               ? rejected
                               : Accept(() => this.SendBootNotification(BootReason: BootReason.Triggered));

                // OCPP 2.0.1 and 2.1 list Heartbeat in MessageTriggerEnumType, and
                // F06 has the station answer a trigger for it as for any other.
                if (request.RequestedMessage == MessageTrigger.Heartbeat)
                    return Accept(() => this.SendHeartbeat());

                if (request.RequestedMessage == MessageTrigger.StatusNotification)
                {

                    var connectorId = request.EVSE?.ConnectorId ?? evse?.Connectors.FirstOrDefault()?.Id;

                    return evse is not null && connectorId.HasValue && evse.TryGetConnector(connectorId.Value, out var connector)
                               ? Accept(() => SendStatus(evse, connector, StatusOf(evse, connector)))
                               : rejected;

                }

                // The last value this node pretended to have metered.
                if (request.RequestedMessage == MessageTrigger.MeterValues)
                    return evse is not null
                               ? Accept(() => this.SendMeterValues(
                                                  EVSEId:        evse.Id,
                                                  MeterValues:   [
                                                                     new MeterValue(
                                                                         Timestamp:       Now,
                                                                         SampledValues:   [
                                                                                              new SampledValue(
                                                                                                  Value:       evse.MeterReading?.Value ?? (evse.IsCharging ? evse.MeterStartValue : evse.MeterStopValue) ?? 0,
                                                                                                  Context:     ReadingContext.Trigger,
                                                                                                  Measurand:   Measurand.Energy_Active_Import_Register
                                                                                              )
                                                                                          ]
                                                                     )
                                                                 ]
                                              ))
                               : rejected;

                // Idle, unless a log is on its way.
                if (request.RequestedMessage == MessageTrigger.LogStatusNotification)
                    return Accept(() => lastLogStatus is { Status: UploadLogStatus.Uploading } uploading
                                            ? this.SendLogStatusNotification(uploading.Status, uploading.RequestId)
                                            : this.SendLogStatusNotification(UploadLogStatus.Idle));

                // Idle, unless a firmware update began and did not end with "Installed".
                if (request.RequestedMessage == MessageTrigger.FirmwareStatusNotification)
                    return Accept(() => lastFirmwareStatus is { } updating && updating.Status != FirmwareStatus.Installed
                                            ? this.SendFirmwareStatusNotification(updating.Status, updating.RequestId)
                                            : this.SendFirmwareStatusNotification(FirmwareStatus.Idle));

                if (Certificates?.UseOf(request.RequestedMessage) is CertificateSigningUse use)
                    return Accept(() => Certificates.AskFor(use));

                // Everything else - a certificate nobody here has the key of, say.
                return new TriggerMessageResponse(request, TriggerMessageStatus.NotImplemented);

            };

            OCPP.OUT.OnTriggerMessageResponseSent += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      response,
                                                      runtime,
                                                      sentMessageResult,
                                                      ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #endregion

            #region Firmware

            #region OnPublishFirmware

            OCPP.IN.OnPublishFirmware += (timestamp,
                                          sender,
                                          connection,
                                          request,
                                          ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming PublishFirmware request ({request.PublishFirmwareRequestId}) for '" + request.DownloadLocation + "'.");

                // PublishFirmwareRequestId
                // DownloadLocation
                // MD5Checksum
                // Retries
                // RetryInterval

                return Task.FromResult(
                           new PublishFirmwareResponse(
                               Request:      request,
                               Status:       GenericStatus.Accepted,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnReset

            OCPP.IN.OnReset += async (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming '{request.ResetType}' reset request{(request.EVSEId.HasValue ? $" for EVSE '{request.EVSEId}" : "")}'!");

                // The owner's to answer, where it has an answer: this node
                // restarts nothing by itself.
                if (OnResetByOwner is Func<CSMS.ResetRequest, CancellationToken, Task<CS.ResetResponse?>> owner &&
                    await owner(request, ct) is CS.ResetResponse answered)
                    return answered;

                // A station whose simulator boots it can be reset.
                if (Simulator.BootAfterReset)
                {

                    var (answer, reset) = Simulator.AnswerTo(request);

                    if (reset is not null)
                        AfterTheResponse(request, reset);

                    return answer;

                }

                // B13.FR.01
                if (request.ResetType == ResetType.ImmediateAndResume && !Transactions.CanBeResumed)
                    return new ResetResponse(request, ResetStatus.Rejected);

                ResetResponse? response = null;

                // Reset entire charging station
                if (!request.EVSEId.HasValue)
                {

                    response = new ResetResponse(
                                    Request:      request,
                                    Status:       ResetStatus.Accepted,
                                    StatusInfo:   null,
                                    CustomData:   null
                                );

                }

                // Only reset the given EVSE
                else if (evses.ContainsKey(request.EVSEId.Value))
                {

                    response = new ResetResponse(
                                   Request:      request,
                                   Status:       ResetStatus.Accepted,
                                   StatusInfo:   null,
                                   CustomData:   null
                               );

                }

                // Unknown EVSE
                else
                {

                    response = new ResetResponse(
                                    Request:      request,
                                    Status:       ResetStatus.Rejected,
                                    StatusInfo:   null,
                                    CustomData:   null
                                );

                }

                return response;

            };

            OCPP.OUT.OnResetResponseSent += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             response,
                                             runtime,
                                             sentMessageResult,
                                             ct) => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnUnpublishFirmware

            OCPP.IN.OnUnpublishFirmware += (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming UnpublishFirmware request for '" + request.Checksum + "'.");

                // MD5Checksum

                return Task.FromResult(
                           new UnpublishFirmwareResponse(
                               Request:      request,
                               Status:       UnpublishFirmwareStatus.Unpublished,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnUpdateFirmware

            OCPP.IN.OnUpdateFirmware += (timestamp,
                                         sender,
                                         connection,
                                         request,
                                         ct) => {

                if (UpdateFirmwareProcessor is OnUpdateFirmwareDelegate processor)
                    return processor(timestamp, sender, connection, request, ct);

                DebugX.Log($"Charging station '{Id}': Incoming UpdateFirmware request ({request.UpdateFirmwareRequestId}) for '" + request.Firmware.FirmwareURL + "'.");

                // Firmware,
                // UpdateFirmwareRequestId
                // Retries
                // RetryIntervals

                return Task.FromResult(
                           new UpdateFirmwareResponse(
                               Request:      request,
                               Status:       UpdateFirmwareStatus.Accepted,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion

            #region Grid

            #region OnAFRRSignal

            OCPP.IN.OnAFRRSignal += (timestamp,
                                     sender,
                                     connection,
                                     request,
                                     ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming AFRRSignal '{request.Signal}' for timestamp '{request.ActivationTimestamp}'!");

                // ActivationTimestamp
                // Signal

                return Task.FromResult(
                           new AFRRSignalResponse(
                               Request:      request,
                               Status:       request.ActivationTimestamp < Now - TimeSpan.FromDays(1)
                                                 ? GenericStatus.Rejected
                                                 : GenericStatus.Accepted,
                               StatusInfo:   null,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion

            #region LocalList

            #region OnGetLocalListVersion

            OCPP.IN.OnGetLocalListVersion += (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetLocalListVersion request!");

                return Task.FromResult(
                           new GetLocalListVersionResponse(
                               Request:         request,
                               VersionNumber:   Authorization.VersionOfTheLocalList,
                               CustomData:      null
                           )
                       );

            };

            #endregion

            #region OnSendLocalList

            OCPP.IN.OnSendLocalList += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SendLocalList request: '{request.UpdateType.AsText()}' version '{request.VersionNumber}'!");

                var (status, statusInfo) = Authorization.UpdateTheLocalList(request);

                Memory?.Save();

                return Task.FromResult(
                           new SendLocalListResponse(
                               Request:      request,
                               Status:       status,
                               StatusInfo:   statusInfo,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #region OnClearCache

            OCPP.IN.OnClearCache += (timestamp,
                                     sender,
                                     connection,
                                     request,
                                     ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming ClearCache request!");

                // Without an authorization cache there is none it could clear (C11.FR.04).
                return Task.FromResult(
                           new ClearCacheResponse(
                               Request:      request,
                               Status:       Authorization.ClearCache()
                                                 ? ClearCacheStatus.Accepted
                                                 : ClearCacheStatus.Rejected,
                               CustomData:   null
                           )
                       );

            };

            #endregion

            #endregion




            // E2E Charging Tariffs Extensions

            #region OnSetDefaultE2EChargingTariff

            OCPP.IN.OnSetDefaultE2EChargingTariff += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      ct) => {

                SetDefaultE2EChargingTariffResponse? response = null;

                DebugX.Log($"Charging station '{Id}': Incoming SetDefaultChargingTariff!");

                List<EVSEStatusInfo<SetDefaultE2EChargingTariffStatus>>? evseStatusInfos = null;

                if (!request.ChargingTariff.Verify(out var err))
                {
                    response = new SetDefaultE2EChargingTariffResponse(
                                   Request:      request,
                                   Status:       SetDefaultE2EChargingTariffStatus.InvalidSignature,
                                   StatusInfo:   new StatusInfo(
                                                     ReasonCode:       "Invalid charging tariff signature(s)!",
                                                     AdditionalInfo:   err,
                                                     CustomData:       null
                                                 ),
                                   CustomData:   null
                               );
                }

                else if (!request.EVSEIds.Any())
                {

                    foreach (var evse in evses.Values)
                        evse.DefaultChargingTariff = request.ChargingTariff;

                    response = new SetDefaultE2EChargingTariffResponse(
                                   Request:           request,
                                   Status:            SetDefaultE2EChargingTariffStatus.Accepted,
                                   StatusInfo:        null,
                                   EVSEStatusInfos:   null,
                                   CustomData:        null
                               );

                }

                else
                {

                    foreach (var evseId in request.EVSEIds)
                    {
                        if (!evses.ContainsKey(evseId))
                        {
                            response = new SetDefaultE2EChargingTariffResponse(
                                           Request:   request,
                                           Status:    SetDefaultE2EChargingTariffStatus.Rejected,
                                           Result:    Result.GenericError(
                                                          $"Invalid EVSE identification: {evseId}"
                                                      )
                                       );
                        }
                    }

                    if (response == null)
                    {

                        evseStatusInfos = [];

                        foreach (var evseId in request.EVSEIds)
                        {

                            evses[evseId].DefaultChargingTariff = request.ChargingTariff;

                            evseStatusInfos.Add(new EVSEStatusInfo<SetDefaultE2EChargingTariffStatus>(
                                                    EVSEId:           evseId,
                                                    Status:           SetDefaultE2EChargingTariffStatus.Accepted,
                                                    ReasonCode:       null,
                                                    AdditionalInfo:   null,
                                                    CustomData:       null
                                                ));

                        }

                        response = new SetDefaultE2EChargingTariffResponse(
                                       Request:           request,
                                       Status:            SetDefaultE2EChargingTariffStatus.Accepted,
                                       StatusInfo:        null,
                                       EVSEStatusInfos:   evseStatusInfos,
                                       CustomData:        null
                                   );

                    }

                }

                return Task.FromResult(response);

            };

            #endregion

            #region OnGetDefaultChargingTariff

            OCPP.IN.OnGetDefaultChargingTariff += (timestamp,
                                                   sender,
                                                   connection,
                                                   request,
                                                   ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetDefaultChargingTariff!");

                var chargingTariffGroups  = request.EVSEIds.Any()
                                                ? evses.Values.Where(evse => request.EVSEIds.Contains(evse.Id)).GroupBy(evse => evse.DefaultChargingTariff?.Id.ToString() ?? "")
                                                : evses.Values.                                                 GroupBy(evse => evse.DefaultChargingTariff?.Id.ToString() ?? "");

                var chargingTariffMap     = chargingTariffGroups.
                                                Where (group => group.Key != "").
                                                Select(group => new KeyValuePair<Tariff_Id, IEnumerable<EVSE_Id>>(
                                                                    group.First().DefaultChargingTariff!.Id,
                                                                    group.Select(evse => evse.Id)
                                                                ));

                return Task.FromResult(
                           new GetDefaultChargingTariffResponse(
                               Request:             request,
                               Status:              GenericStatus.Accepted,
                               StatusInfo:          null,
                               ChargingTariffs:     chargingTariffGroups.
                                                        Where (group => group.Key != "").
                                                        Select(group => group.First().DefaultChargingTariff).
                                                        Cast<Tariff>(),
                               ChargingTariffMap:   chargingTariffMap.Any()
                                                        ? new ReadOnlyDictionary<Tariff_Id, IEnumerable<EVSE_Id>>(
                                                              new Dictionary<Tariff_Id, IEnumerable<EVSE_Id>>(
                                                                  chargingTariffMap
                                                              )
                                                          )
                                                        : null,
                               CustomData:          null
                           )
                       );

            };

            #endregion

            #region OnRemoveDefaultChargingTariff

            OCPP.IN.OnRemoveDefaultChargingTariff += (timestamp,
                                                      sender,
                                                      connection,
                                                      request,
                                                      ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming RemoveDefaultChargingTariff!");

                var evseIds          = request.EVSEIds.Any()
                                           ? request.EVSEIds
                                           : evses.Keys;

                var evseStatusInfos  = new List<EVSEStatusInfo<RemoveDefaultChargingTariffStatus>>();

                foreach (var evseId in evseIds)
                {

                    if (evses[evseId].DefaultChargingTariff is null)
                    {
                        evseStatusInfos.Add(new EVSEStatusInfo<RemoveDefaultChargingTariffStatus>(
                                                evseId,
                                                RemoveDefaultChargingTariffStatus.NotFound
                                            ));
                        continue;
                    }

                    if (!request.ChargingTariffId.HasValue)
                    {
                        evses[evseId].DefaultChargingTariff = null;
                        continue;
                    }

                    var chargingTariff = evses[evseId].DefaultChargingTariff;

                    if (chargingTariff is null)
                    {
                        evseStatusInfos.Add(new EVSEStatusInfo<RemoveDefaultChargingTariffStatus>(
                                                evseId,
                                                RemoveDefaultChargingTariffStatus.Accepted
                                            ));
                        continue;
                    }

                    if (chargingTariff.Id == request.ChargingTariffId.Value)
                    {
                        evses[evseId].DefaultChargingTariff = null;
                        evseStatusInfos.Add(new EVSEStatusInfo<RemoveDefaultChargingTariffStatus>(
                                                evseId,
                                                RemoveDefaultChargingTariffStatus.Accepted
                                            ));
                        continue;
                    }

                    evseStatusInfos.Add(new EVSEStatusInfo<RemoveDefaultChargingTariffStatus>(
                                            evseId,
                                            RemoveDefaultChargingTariffStatus.NotFound
                                        ));

                }

                return Task.FromResult(
                           new RemoveDefaultChargingTariffResponse(
                               Request:           request,
                               Status:            RemoveDefaultChargingTariffStatus.Accepted,
                               StatusInfo:        null,
                               EVSEStatusInfos:   evseStatusInfos,
                               CustomData:        null
                           )
                       );

            };

            #endregion


            // Advanced diagnostics vendor extensions
            // (test bench remote control: accepted without further effects for now; only for
            // AdjustTimeScale and TimeTravel see TestChargingStationNode.Time.cs)

            #region OnAdjustTimeScale

            OCPP.IN.OnAdjustTimeScale += (timestamp,
                                          sender,
                                          connection,
                                          request,
                                          ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming AdjustTimeScale!");

                return Task.FromResult(
                           new AdjustTimeScaleResponse(
                               Request:   request,
                               Status:    Clock is not SynchronizedClock || RunAt(request, request.Scale)
                                              ? GenericStatus.Accepted
                                              : GenericStatus.Rejected
                           )
                       );

            };

            OCPP.OUT.OnAdjustTimeScaleResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct) =>
                ResponseSent(request, sentMessageResult);

            #endregion

            #region OnAttachCable

            OCPP.IN.OnAttachCable += (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming AttachCable!");

                return Task.FromResult(
                           new AttachCableResponse(
                               Request:   request,
                               Status:    GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnGetExecutingEnvironment

            OCPP.IN.OnGetExecutingEnvironment += (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetExecutingEnvironment!");

                return Task.FromResult(
                           new GetExecutingEnvironmentResponse(
                               Request:   request,
                               Status:    GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnQueryDNS

            OCPP.IN.OnQueryDNS += async (timestamp,
                                         sender,
                                         connection,
                                         request,
                                         ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming QueryDNS!");

                if (QueryDNSProcessor is OnQueryDNSDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return QueryDNSResponse.Rejected(
                           request,
                           "Disabled",
                           "This charging station has no name resolution that could be asked."
                       );

            };

            #endregion

            #region OnGetDNSSubscriptions

            OCPP.IN.OnGetDNSSubscriptions += async (timestamp,
                                                    sender,
                                                    connection,
                                                    request,
                                                    cancellationToken) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetDNSSubscriptions!");

                if (GetDNSSubscriptionsProcessor is OnGetDNSSubscriptionsDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return GetDNSSubscriptionsResponse.Rejected(
                           request,
                           "Disabled",
                           "This charging station has no DNS Push client."
                       );

            };

            #endregion

            #region OnTestDNSPush

            OCPP.IN.OnTestDNSPush += async (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            cancellationToken) => {

                DebugX.Log($"Charging station '{Id}': Incoming TestDNSPush!");

                if (TestDNSPushProcessor is OnTestDNSPushDelegate processor)
                    return await processor(timestamp, sender, connection, request, cancellationToken);

                return TestDNSPushResponse.Rejected(
                           request,
                           "Disabled",
                           "This charging station has no DNS Push client."
                       );

            };

            #endregion

            #region OnQueryModbus

            OCPP.IN.OnQueryModbus += async (timestamp,
                                            sender,
                                            connection,
                                            request,
                                            ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming QueryModbus!");

                if (QueryModbusProcessor is OnQueryModbusDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return QueryModbusResponse.Rejected(
                           request,
                           "NoMeter",
                           "This charging station reads no meter.",
                           request.EVSE
                       );

            };

            #endregion

            #region OnEnrollCertificate

            OCPP.IN.OnEnrollCertificate += async (timestamp,
                                                  sender,
                                                  connection,
                                                  request,
                                                  ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming EnrollCertificate!");

                if (EnrollCertificateProcessor is OnEnrollCertificateDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return new EnrollCertificateResponse(
                           Request:      request,
                           Status:       GenericStatus.Rejected,
                           StatusInfo:   new StatusInfo(
                                             ReasonCode:      global::cloud.charging.open.protocols.OCPP.CertificateEnrollment.UnknownCertificateType,
                                             AdditionalInfo:  "This charging station enrolls no certificates."
                                         )
                       );

            };

            #endregion

            #region OnOpenSSHTunnel

            OCPP.IN.OnOpenSSHTunnel += async (timestamp,
                                              sender,
                                              connection,
                                              request,
                                              ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming OpenSSHTunnel!");

                if (OpenSSHTunnelProcessor is OnOpenSSHTunnelDelegate processor)
                    return await processor(timestamp, sender, connection, request, ct);

                return new OpenSSHTunnelResponse(
                           Request:      request,
                           Status:       GenericStatus.Rejected,
                           StatusInfo:   new StatusInfo(
                                             ReasonCode:      "NotSupported",
                                             AdditionalInfo:  "This charging station opens no SSH tunnels."
                                         )
                       );

            };

            #endregion

            #region OnGetPWMValue

            OCPP.IN.OnGetPWMValue += (timestamp,
                                      sender,
                                      connection,
                                      request,
                                      ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming GetPWMValue!");

                return Task.FromResult(
                           new GetPWMValueResponse(
                               Request:   request,
                               Status:    GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnSetCPVoltage

            OCPP.IN.OnSetCPVoltage += (timestamp,
                                       sender,
                                       connection,
                                       request,
                                       ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetCPVoltage!");

                return Task.FromResult(
                           new SetCPVoltageResponse(
                               Request:   request,
                               Status:    GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnSetErrorState

            OCPP.IN.OnSetErrorState += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SetErrorState!");

                return Task.FromResult(
                           new SetErrorStateResponse(
                               Request:   request,
                               Status:    GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnSwipeRFIDCard

            OCPP.IN.OnSwipeRFIDCard += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming SwipeRFIDCard!");

                return Task.FromResult(
                           new SwipeRFIDCardResponse(
                               Request:   request,
                               Status:    GenericStatus.Accepted
                           )
                       );

            };

            #endregion

            #region OnTimeTravel

            OCPP.IN.OnTimeTravel += (timestamp,
                                     sender,
                                     connection,
                                     request,
                                     ct) => {

                DebugX.Log($"Charging station '{Id}': Incoming TimeTravel!");

                return Task.FromResult(
                           new TimeTravelResponse(
                               Request:   request,
                               Status:    Clock is not SynchronizedClock || TravelTo(request, request.Timestamp)
                                              ? GenericStatus.Accepted
                                              : GenericStatus.Rejected
                           )
                       );

            };

            OCPP.OUT.OnTimeTravelResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct) =>
                ResponseSent(request, sentMessageResult);

            #endregion


            // SyncNetworkTime and TestTimeServer - see TestChargingStationNode.NetworkTime.cs.
            WireNetworkTimeOnDemand();

            // TestConnection, GetConnections and CloseConnection - see TestChargingStationNode.Connections.cs.
            WireConnectionsOnDemand();

        }

    }

}
