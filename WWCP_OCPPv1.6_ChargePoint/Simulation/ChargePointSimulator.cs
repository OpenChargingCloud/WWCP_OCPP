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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// The hardware of a <see cref="TestChargePointNode"/>, which has none.
    /// </summary>
    /// <remarks>
    /// Nothing happens here by itself: a node whose simulator nobody uses behaves as if there were
    /// none. What the charge point makes of what happens is what OCPP asks of it without any
    /// transaction: it tells the status of a connector that changed (OCPP 1.6, 4.9), asks the central
    /// system about an identification tag (4.1), and boots (4.2). Transactions do not follow from it yet.
    /// </remarks>
    public sealed class ChargePointSimulator : IChargePointSimulator,
                                               IDisposable
    {

        #region Data

        private readonly TestChargePointNode       chargePoint;
        private readonly Object                    hardware           = new();
        private readonly Object                    bootLock           = new();

        private          CancellationTokenSource?  booting;
        private          TaskCompletionSource?     accepted;
        private          DateTimeOffset            nextBootNotification;

        #endregion

        #region Properties

        /// <summary>
        /// Whether the charge point boots after it has accepted a Reset. Without it, a
        /// Reset is answered and nothing follows, as a node cannot know how to connect anew.
        /// </summary>
        public Boolean                         BootAfterReset       { get; set; }

        /// <summary>
        /// How the charge point hangs up and connects anew while it boots, or null to
        /// boot over the connection it has.
        /// </summary>
        public Func<CancellationToken, Task>?  ConnectAnew          { get; set; }

        /// <summary>
        /// How long to wait before the next BootNotification where the central system did not say:
        /// it did not answer, or its interval was 0 (OCPP 1.6, 4.2).
        /// </summary>
        public TimeSpan                        BootRetryInterval    { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Whether the charge point boots, and the central system has not accepted it yet.
        /// </summary>
        public Boolean                         IsBooting
        {
            get
            {
                lock (bootLock)
                    return booting is not null;
            }
        }

        #endregion

        #region Events

        /// <inheritdoc/>
        public event OnHardwareEventDelegate?  OnHardwareEvent;

        #endregion

        #region Constructor(s)

        internal ChargePointSimulator(TestChargePointNode ChargePoint)
        {
            this.chargePoint          = ChargePoint;
            chargePoint.OnRegistered += Registered;
        }

        #endregion


        #region Parking bay

        /// <inheritdoc/>
        public Task<Boolean> OccupyParkingBay(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.ParkingBayOccupied,
                   ConnectorId,
                   connector => {

                       if (connector.IsParkingBayOccupied)
                           return false;

                       connector.IsParkingBayOccupied = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> VacateParkingBay(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.ParkingBayVacated,
                   ConnectorId,
                   connector => {

                       // Nobody drives away with the cable in the car.
                       if (!connector.IsParkingBayOccupied || connector.IsEVConnected)
                           return false;

                       connector.IsParkingBayOccupied = false;
                       return true;

                   }
               );

        #endregion

        #region Cable

        /// <inheritdoc/>
        public Task<Boolean> PlugInCable(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.CablePluggedIn,
                   ConnectorId,
                   connector => {

                       if (connector.IsEVConnected)
                           return false;

                       connector.IsPluggedIn    = true;
                       connector.IsEVConnected  = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> UnplugCable(Connector_Id  ConnectorId,
                                         Boolean       OnlyAtTheEV   = false)

            => Happens(
                   OnlyAtTheEV
                       ? HardwareEvents.CableUnpluggedAtTheEV
                       : HardwareEvents.CableUnplugged,
                   ConnectorId,
                   connector => {

                       if (!connector.IsPluggedIn || (OnlyAtTheEV && !connector.IsEVConnected))
                           return false;

                       connector.IsEVConnected  = false;
                       connector.IsEVReady      = false;
                       connector.IsEVSuspended  = false;

                       if (!OnlyAtTheEV)
                       {
                           connector.IsPluggedIn      = false;
                           connector.AuthorizedIdTag  = null;
                       }

                       return true;

                   }
               );

        #endregion

        #region PresentIdTag(ConnectorId, IdTag, CancellationToken = default)

        /// <inheritdoc/>
        public async Task<AuthorizationStatus?> PresentIdTag(Connector_Id       ConnectorId,
                                                             IdToken            IdTag,
                                                             CancellationToken  CancellationToken   = default)
        {

            if (!await Happens(HardwareEvents.IdTokenPresented, ConnectorId, connector => true, IdTag) ||
                !chargePoint.IsAccepted)
            {
                return null;
            }

            var response = await chargePoint.Authorize(
                                     IdTag:              IdTag,
                                     CancellationToken:  CancellationToken
                                 );

            if (response.Result.ResultCode != ResultCode.OK)
                return null;

            var connector = chargePoint.Connectors.First(connector => connector.Id == ConnectorId);

            // Whom a connector is reserved for is no question of the central system alone (OCPP 1.6, 5.13).
            if (response.IdTagInfo.Status == AuthorizationStatus.Accepted &&
               (!connector.IsReserved || connector.IdToken == IdTag))
            {
                await TellWhatChanged(connector, () => connector.AuthorizedIdTag = IdTag);
            }

            return response.IdTagInfo.Status;

        }

        #endregion

        #region EV and EVSE

        /// <inheritdoc/>
        public Task<Boolean> EVReadyToCharge(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.EVReady,
                   ConnectorId,
                   connector => {

                       if (!connector.IsEVConnected || connector.IsEVReady)
                           return false;

                       connector.IsEVReady = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> SuspendEV(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.EVSuspended,
                   ConnectorId,
                   connector => {

                       if (!connector.IsEVConnected || connector.IsEVSuspended)
                           return false;

                       connector.IsEVSuspended = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> ResumeEV(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.EVResumed,
                   ConnectorId,
                   connector => {

                       if (!connector.IsEVSuspended)
                           return false;

                       connector.IsEVSuspended = false;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> SuspendEVSE(Connector_Id  ConnectorId,
                                         String?       Reason   = null)

            => Happens(
                   HardwareEvents.EVSESuspended,
                   ConnectorId,
                   connector => {

                       if (connector.IsEVSESuspended)
                           return false;

                       connector.IsEVSESuspended = true;
                       return true;

                   },
                   Reason: Reason
               );

        /// <inheritdoc/>
        public Task<Boolean> ResumeEVSE(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.EVSEResumed,
                   ConnectorId,
                   connector => {

                       if (!connector.IsEVSESuspended)
                           return false;

                       connector.IsEVSESuspended = false;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> SetMeter(Connector_Id  ConnectorId,
                                      WattHour      Energy)

            => Happens(
                   HardwareEvents.MeterChanged,
                   ConnectorId,
                   connector => {

                       if (connector.MeterReading is WattHour before && Energy < before)
                           return false;

                       connector.MeterReading = Energy;
                       return true;

                   }
               );

        #endregion

        #region Faults

        /// <inheritdoc/>
        public Task<Boolean> SimulateFault(Connector_Id           ConnectorId,
                                           ChargePointErrorCodes  ErrorCode)

            => Happens(
                   HardwareEvents.FaultOccurred,
                   ConnectorId,
                   connector => {

                       if (ErrorCode == ChargePointErrorCodes.NoError || connector.Fault == ErrorCode)
                           return false;

                       connector.Fault = ErrorCode;
                       return true;

                   },
                   Reason: ErrorCode.ToString()
               );

        /// <inheritdoc/>
        public Task<Boolean> ClearFault(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.FaultCleared,
                   ConnectorId,
                   connector => {

                       if (!connector.Fault.HasValue)
                           return false;

                       connector.Fault = null;
                       return true;

                   }
               );

        #endregion


        #region Boot(AfterAReset = false, CancellationToken = default)

        /// <inheritdoc/>
        /// <remarks>
        /// What is plugged in, reserved, out of order or faulty stays so (OCPP 1.6, 4.9).
        /// Who was authorized is forgotten.
        /// </remarks>
        public async Task<Boolean> Boot(Boolean            AfterAReset         = false,
                                        CancellationToken  CancellationToken   = default)
        {

            var thisBoot      = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken);
            var thisAccepted  = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            lock (bootLock)
            {
                booting?.Cancel();
                booting   = thisBoot;
                accepted  = thisAccepted;
            }

            try
            {

                chargePoint.ForgetRegistration();

                foreach (var connector in chargePoint.Connectors)
                    connector.AuthorizedIdTag = null;

                if (ConnectAnew is not null)
                    await ConnectAnew(thisBoot.Token);

                while (!thisAccepted.Task.IsCompleted)
                {

                    // The answer may name another time, and comes in through Registered(...).
                    nextBootNotification = chargePoint.Now + BootRetryInterval;

                    await chargePoint.SendBootNotification(CancellationToken: thisBoot.Token);

                    // A BootNotification the central system triggered may be accepted before it is time
                    // for the next one, or put it off.
                    while (!thisAccepted.Task.IsCompleted &&
                           nextBootNotification - chargePoint.Now is TimeSpan wait && wait > TimeSpan.Zero)
                    {
                        await Task.WhenAny(
                                  thisAccepted.Task,
                                  Task.Delay(wait, chargePoint.Clock, thisBoot.Token)
                              );
                        thisBoot.Token.ThrowIfCancellationRequested();
                    }

                }

            }
            catch (OperationCanceledException) when (thisBoot.IsCancellationRequested)
            {
                return false;
            }
            finally
            {

                lock (bootLock)
                {
                    if (booting == thisBoot)
                    {
                        booting   = null;
                        accepted  = null;
                    }
                }

                thisBoot.Dispose();

            }

            // The charge point itself is connector 0, and never anything but Available here.
            await SendStatus(Connector_Id.Parse(0), ChargePointStatus.Available, ChargePointErrorCodes.NoError);

            foreach (var connector in chargePoint.Connectors.OrderBy(connector => connector.Id))
                await SendStatus(connector.Id, StatusOf(connector), connector.Fault ?? ChargePointErrorCodes.NoError);

            await chargePoint.SendSecurityEventNotification(
                      Type:       AfterAReset
                                      ? SecurityEvent.ResetOrReboot
                                      : SecurityEvent.StartupOfTheDevice,
                      Timestamp:  chargePoint.Now
                  );

            return true;

        }

        #endregion

        #region (private) Registered(Status, Interval)

        /// <summary>
        /// The central system answered a BootNotification: one of this boot, or one it triggered.
        /// </summary>
        private void Registered(RegistrationStatus  Status,
                                TimeSpan            Interval)
        {

            lock (bootLock)
            {

                if (Status == RegistrationStatus.Accepted)
                    accepted?.TrySetResult();

                else
                    nextBootNotification = chargePoint.Now + (Interval > TimeSpan.Zero
                                                              ? Interval
                                                              : BootRetryInterval);

            }

        }

        #endregion

        #region Dispose()

        /// <summary>
        /// Stop booting.
        /// </summary>
        public void Dispose()
        {
            lock (bootLock)
                booting?.Cancel();
        }

        #endregion


        #region (private) Happens(Event, ConnectorId, Change, IdTag = null, Reason = null)

        /// <summary>
        /// Something happens at a connector: note it, tell whoever listens, and tell the central
        /// system when it changed the status of the connector.
        /// </summary>
        private async Task<Boolean> Happens(HardwareEvents                       Event,
                                            Connector_Id                         ConnectorId,
                                            Func<ChargePointConnector, Boolean>  Change,
                                            IdToken?                             IdTag    = null,
                                            String?                              Reason   = null)
        {

            var connector = chargePoint.Connectors.FirstOrDefault(connector => connector.Id == ConnectorId);

            if (connector is null)
                return false;

            var changed = false;

            await TellWhatChanged(
                      connector,
                      () => changed = Change(connector),
                      () => changed
                                ? chargePoint.LogEvent(
                                      nameof(ChargePointSimulator),
                                      OnHardwareEvent,
                                      logger => logger.Invoke(
                                                    chargePoint,
                                                    new HardwareEvent(
                                                        chargePoint.Now,
                                                        Event,
                                                        ConnectorId,
                                                        IdTag,
                                                        Reason
                                                    )
                                                ),
                                      nameof(OnHardwareEvent)
                                  )
                                : Task.CompletedTask
                  );

            return changed;

        }

        #endregion

        #region (private) TellWhatChanged(Connector, Change, Before = null)

        /// <summary>
        /// Change something at a connector, and tell the central system its status, when it is another
        /// one or has another reason afterwards.
        /// </summary>
        /// <param name="Connector">The connector.</param>
        /// <param name="Change">What changes.</param>
        /// <param name="Before">What to do before the central system is told.</param>
        private async Task TellWhatChanged(ChargePointConnector  Connector,
                                           Action                Change,
                                           Func<Task>?           Before   = null)
        {

            (ChargePointStatus Status, ChargePointErrorCodes? Fault) before, now;

            lock (hardware)
            {
                before  = (StatusOf(Connector), Connector.Fault);
                Change();
                now     = (StatusOf(Connector), Connector.Fault);
            }

            if (Before is not null)
                await Before();

            // Once the central system has accepted the charge point, it is told of every connector anyway.
            if (now != before && chargePoint.IsAccepted)
                await SendStatus(Connector.Id, now.Status, now.Fault ?? ChargePointErrorCodes.NoError);

        }

        #endregion

        #region (private) StatusOf(Connector) / SendStatus(ConnectorId, Status, ErrorCode)

        /// <summary>
        /// The status of a connector without a transaction. It is Preparing as soon as somebody begins
        /// to use it, and where it is reserved, once whom it is reserved for is there (OCPP 1.6, 4.9: A2, G2).
        /// </summary>
        private static ChargePointStatus StatusOf(ChargePointConnector Connector)
        {

            if (Connector.Fault.HasValue)
                return ChargePointStatus.Faulted;

            if (Connector.Availability == Availabilities.Inoperative)
                return ChargePointStatus.Unavailable;

            if (Connector.AuthorizedIdTag.HasValue)
                return ChargePointStatus.Preparing;

            if (Connector.IsReserved)
                return ChargePointStatus.Reserved;

            return Connector.IsPluggedIn || Connector.IsParkingBayOccupied
                       ? ChargePointStatus.Preparing
                       : ChargePointStatus.Available;

        }

        private Task SendStatus(Connector_Id           ConnectorId,
                                ChargePointStatus      Status,
                                ChargePointErrorCodes  ErrorCode)

            => chargePoint.SendStatusNotification(
                   ConnectorId:      ConnectorId,
                   Status:           Status,
                   ErrorCode:        ErrorCode,
                   StatusTimestamp:  chargePoint.Now
               );

        #endregion

    }

}
