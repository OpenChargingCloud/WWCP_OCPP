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

using System.Collections.Concurrent;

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
    /// none. What the charge point makes of what happens is what OCPP asks of it: it tells the status
    /// of a connector that changed (OCPP 1.6, 4.9), asks the central system about an identification
    /// tag (4.1), and boots (4.2). The transactions that follow from it are those of its
    /// <see cref="ChargePointTransactions"/>.
    /// </remarks>
    public sealed class ChargePointSimulator : IChargePointSimulator,
                                               IDisposable
    {

        #region Data

        private readonly TestChargePointNode       chargePoint;
        private readonly Object                    bootLock           = new();

        private          CancellationTokenSource?  booting;
        private          TaskCompletionSource?     accepted;
        private          TaskCompletionSource?     connectedAgain;
        private          DateTimeOffset            nextBootNotification;

        /// <summary>
        /// The clock was wrong until now: the charge point does not register itself any sooner because of this.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            lock (bootLock)
                if (nextBootNotification > DateTimeOffset.MinValue)
                    nextBootNotification += By;
        }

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

        #region (internal) HasBooted

        /// <summary>
        /// Whether somebody has booted the charge point with this, who then leaves it to itself.
        /// </summary>
        internal Boolean HasBooted    { get; private set; }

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

                       if (!OnlyAtTheEV && connector.IsLocked)
                           return false;

                       connector.IsEVConnected  = false;
                       connector.IsEVReady      = false;
                       connector.IsEVSuspended  = false;

                       if (!OnlyAtTheEV)
                           connector.IsPluggedIn = false;

                       return true;

                   }
               );

        #endregion

        #region The lock of a cable

        /// <inheritdoc/>
        public Task<Boolean> JamLock(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.LockJammed,
                   ConnectorId,
                   connector => {

                       if (!connector.HasLock || connector.IsLockJammed)
                           return false;

                       connector.IsLockJammed = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> RepairLock(Connector_Id ConnectorId)

            => Happens(
                   HardwareEvents.LockRepaired,
                   ConnectorId,
                   connector => {

                       if (!connector.IsLockJammed)
                           return false;

                       connector.IsLockJammed = false;

                       if (connector.Fault == ChargePointErrorCodes.ConnectorLockFailure)
                           connector.Fault    = null;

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

            if (!await Happens(HardwareEvents.IdTokenPresented, ConnectorId, connector => true, IdTag))
                return null;

            var connector = chargePoint.Connectors.First(connector => connector.Id == ConnectorId);

            // Whoever began ends it, and so does whoever is known to be of the same group: nobody
            // has to be asked about that (OCPP 1.6, 4.1).
            if (await chargePoint.Transactions.StopWith(connector, IdTag, chargePoint.Authorization.KnownParentOf(IdTag)))
                return AuthorizationStatus.Accepted;

            // Nobody can charge at a connector that is out of service.
            if (!chargePoint.IsAccepted ||
               (connector.Availability == Availabilities.Inoperative && !connector.IsCharging))
            {
                return null;
            }

            if (await chargePoint.Authorization.Authorize(IdTag, CancellationToken) is not IdTagInfo idTagInfo)
                return null;

            if (idTagInfo.Status == AuthorizationStatus.Accepted)
                await chargePoint.Transactions.Authorized(connector, IdTag, idTagInfo.ParentIdTag);

            return idTagInfo.Status;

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
        /// Who was authorized is forgotten, and a transaction has ended: its end is told once the
        /// central system has accepted the charge point.
        /// </remarks>
        public async Task<Boolean> Boot(Boolean            AfterAReset         = false,
                                        CancellationToken  CancellationToken   = default)
        {

            HasBooted         = true;

            chargePoint.Transactions.WaitForTheClock();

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

                chargePoint.Transactions.EndAll(AfterAReset
                                                    ? Reasons.Reboot
                                                    : Reasons.PowerLoss);

                if (ConnectAnew is not null)
                    await ConnectAnew(thisBoot.Token);

                while (!thisAccepted.Task.IsCompleted)
                {

                    // The answer may name another time, and comes in through Registered(...).
                    Task? connected;

                    lock (bootLock)
                    {
                        nextBootNotification  = chargePoint.Now + BootRetryInterval;
                        connectedAgain        = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        connected             = connectedAgain.Task;
                    }

                    // No answer comes over a connection that is gone.
                    using (var waiting = CancellationTokenSource.CreateLinkedTokenSource(thisBoot.Token, chargePoint.Connectivity.WhileConnected))
                    {

                        var response = await chargePoint.SendBootNotification(CancellationToken: waiting.Token);

                        // What the central system said holds, whatever becomes of the connection.
                        if (response.Result.ResultCode == ResultCode.OK)
                            connected = null;

                    }

                    thisBoot.Token.ThrowIfCancellationRequested();

                    // A BootNotification the central system triggered may be accepted before it is time
                    // for the next one, or put it off.
                    while (!thisAccepted.Task.IsCompleted &&
                            connected?.       IsCompleted != true &&
                           nextBootNotification - chargePoint.Now is TimeSpan wait && wait > TimeSpan.Zero)
                    {
                        await Task.WhenAny(
                                  thisAccepted.Task,
                                  connected ?? thisAccepted.Task,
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

            chargePoint.Connectivity.IsUpToDate();

            await SendStatusOf(null);

            await chargePoint.QueueSecurityEventAsync(
                      AfterAReset
                          ? SecurityEvent.ResetOrReboot
                          : SecurityEvent.StartupOfTheDevice
                  );

            // What waited for the central system to accept the charge point.
            await chargePoint.Transactions.SendAll();

            if (chargePoint.Security is not null)
                await chargePoint.Security.RenewWhatExpires();

            return true;

        }

        #endregion

        #region (internal) ConnectedAgain()

        /// <summary>
        /// The charge point is online again: a BootNotification nobody answered is sent once more, and
        /// does not wait until it would have been time for it.
        /// </summary>
        internal void ConnectedAgain()
        {
            lock (bootLock)
                connectedAgain?.TrySetResult();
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
        /// Stop booting, and what waits for the hardware.
        /// </summary>
        public void Dispose()
        {

            lock (bootLock)
                booting?.Cancel();

            chargePoint.Transactions.Dispose();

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

            await chargePoint.Transactions.Change(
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

        #region (internal) SendStatusOf(ConnectorId)

        /// <summary>
        /// Tell the central system the status of a connector, of the charge point itself, which is
        /// connector 0, or, without a connector, of all of them.
        /// </summary>
        internal async Task SendStatusOf(Connector_Id? ConnectorId)
        {

            if (ConnectorId is null || ConnectorId.Value.Value == 0)
                await SendStatus(Connector_Id.Parse(0), chargePoint.Transactions.TellTheChargePoint(out _), ChargePointErrorCodes.NoError);

            foreach (var connector in chargePoint.Connectors.
                                          Where  (connector => ConnectorId is null || connector.Id == ConnectorId).
                                          OrderBy(connector => connector.Id))
            {
                await SendStatus(connector.Id, chargePoint.Transactions.StatusOf(connector), connector.Fault ?? ChargePointErrorCodes.NoError);
            }

        }

        #endregion

        #region (internal) SendUntoldStatus() / SendStatus(ConnectorId, Status, ErrorCode, Info = null, Since = null)

        /// <summary>
        /// The status of its connectors as the central system knows them.
        /// </summary>
        private readonly ConcurrentDictionary<Connector_Id, (ChargePointStatus, ChargePointErrorCodes)> told = [];


        /// <summary>
        /// Tell the central system the status of every connector that has another one now than it
        /// was told, but not what happened in between (4.9).
        /// </summary>
        internal async Task SendUntoldStatus()
        {

            async Task SendIfUntold(Connector_Id           ConnectorId,
                                    ChargePointStatus      Status,
                                    ChargePointErrorCodes  ErrorCode,
                                    DateTimeOffset?        Since)
            {
                if (!told.TryGetValue(ConnectorId, out var before) || before != (Status, ErrorCode))
                    await SendStatus(ConnectorId, Status, ErrorCode, Since: Since);
            }

            await SendIfUntold(
                      Connector_Id.Parse(0),
                      chargePoint.Transactions.TellTheChargePoint(out _),
                      ChargePointErrorCodes.NoError,
                      null
                  );

            foreach (var connector in chargePoint.Connectors.OrderBy(connector => connector.Id))
                await SendIfUntold(
                          connector.Id,
                          chargePoint.Transactions.StatusOf(connector),
                          connector.Fault ?? ChargePointErrorCodes.NoError,
                          chargePoint.Transactions.StatusSince(connector)
                      );

        }

        internal async Task SendStatus(Connector_Id           ConnectorId,
                                       ChargePointStatus      Status,
                                       ChargePointErrorCodes  ErrorCode,
                                       String?                Info    = null,
                                       DateTimeOffset?        Since   = null)
        {

            var response = await chargePoint.SendStatusNotification(
                                     ConnectorId:        ConnectorId,
                                     Status:             Status,
                                     ErrorCode:          ErrorCode,
                                     Info:               Info,
                                     StatusTimestamp:    Since ?? chargePoint.Now,
                                     CancellationToken:  chargePoint.Connectivity.WhileConnected
                                 );

            if (response.Result.ResultCode == ResultCode.OK)
                told[ConnectorId] = (Status, ErrorCode);

        }

        #endregion

    }

}
