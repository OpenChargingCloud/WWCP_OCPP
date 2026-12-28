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
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The hardware of a <see cref="TestChargingStationNode"/>, which has none.
    /// </summary>
    /// <remarks>
    /// Nothing happens here by itself: a node whose simulator nobody uses behaves as if there
    /// were none. The station tells the status of a connector that changed (G01), asks the CSMS
    /// about an identification token (C01), and boots (B01 - B03). What becomes of its
    /// transactions, see <see cref="ChargingStationTransactions"/>.
    /// </remarks>
    public sealed class ChargingStationSimulator : IChargingStationSimulator,
                                                   IDisposable
    {

        #region Data

        private readonly TestChargingStationNode   station;
        private readonly Object                    hardware           = new();
        private readonly Object                    bootLock           = new();

        private          CancellationTokenSource?  booting;
        private          TaskCompletionSource?     accepted;
        private          DateTimeOffset            nextBootNotification;
        private          Int32                     resetOnceIdle;

        #endregion

        #region Properties

        /// <summary>
        /// Whether the charging station boots after it has accepted a Reset. Without it, a
        /// Reset is answered and nothing follows, as a node cannot know how to connect anew.
        /// </summary>
        public Boolean                         BootAfterReset       { get; set; }

        /// <summary>
        /// How the charging station hangs up and connects anew while it boots, or null to
        /// boot over the connection it has.
        /// </summary>
        public Func<CancellationToken, Task>?  ConnectAnew          { get; set; }

        /// <summary>
        /// How long to wait before the next BootNotification where the CSMS did not say:
        /// it did not answer, or its interval was 0 (B02.FR.07, B03.FR.05).
        /// </summary>
        public TimeSpan                        BootRetryInterval    { get; set; } = TimeSpan.FromSeconds(30);

        /// <summary>
        /// Whether the charging station boots, and the CSMS has not accepted it yet.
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

        internal ChargingStationSimulator(TestChargingStationNode ChargingStation)
        {
            this.station          = ChargingStation;
            station.OnRegistered += Registered;
        }

        #endregion


        #region Parking bay

        /// <inheritdoc/>
        public Task<Boolean> OccupyParkingBay(EVSE_Id EVSEId)

            => Happens(
                   HardwareEvents.ParkingBayOccupied,
                   EVSEId,
                   evse => {

                       if (evse.IsParkingBayOccupied)
                           return false;

                       evse.IsParkingBayOccupied = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> VacateParkingBay(EVSE_Id EVSEId)

            => Happens(
                   HardwareEvents.ParkingBayVacated,
                   EVSEId,
                   evse => {

                       // Nobody drives away with the cable in the car.
                       if (!evse.IsParkingBayOccupied || evse.IsEVConnected)
                           return false;

                       evse.IsParkingBayOccupied = false;
                       return true;

                   }
               );

        #endregion

        #region Cable

        /// <inheritdoc/>
        public Task<Boolean> PlugInCable(EVSE_Id        EVSEId,
                                         Connector_Id?  ConnectorId   = null)

            => HappensAt(
                   HardwareEvents.CablePluggedIn,
                   EVSEId,
                   ConnectorId,
                   (evse, connector) => {

                       // One EV at a time, whatever number of connectors the EVSE has. Where
                       // the cable is still in the EVSE, it is only the EV that is connected.
                       if (evse.IsEVConnected ||
                           evse.Connectors.Any(other => other != connector && other.IsPluggedIn))
                       {
                           return false;
                       }

                       connector.IsPluggedIn  = true;
                       evse.IsEVConnected     = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> UnplugCable(EVSE_Id  EVSEId,
                                         Boolean  OnlyAtTheEV   = false)

            => HappensAt(
                   OnlyAtTheEV
                       ? HardwareEvents.CableUnpluggedAtTheEV
                       : HardwareEvents.CableUnplugged,
                   EVSEId,
                   station.TryGetEVSE(EVSEId, out var known)
                       ? known.Connectors.FirstOrDefault(connector => connector.IsPluggedIn)?.Id
                       : null,
                   (evse, connector) => {

                       if (!connector.IsPluggedIn || (OnlyAtTheEV && !evse.IsEVConnected))
                           return false;

                       if (!OnlyAtTheEV && connector.Lock?.Active == true)
                           return false;

                       evse.IsEVConnected  = false;
                       evse.IsEVReady      = false;
                       evse.IsEVSuspended  = false;

                       if (!OnlyAtTheEV)
                           connector.IsPluggedIn = false;

                       return true;

                   }
               );

        #endregion

        #region The lock of a cable

        /// <inheritdoc/>
        public Task<Boolean> JamLock(EVSE_Id        EVSEId,
                                     Connector_Id?  ConnectorId   = null)

            => HappensAt(
                   HardwareEvents.LockJammed,
                   EVSEId,
                   ConnectorId,
                   (evse, connector) => {

                       if (connector.Lock is not { IsJammed: false } itsLock)
                           return false;

                       itsLock.IsJammed = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> RepairLock(EVSE_Id        EVSEId,
                                        Connector_Id?  ConnectorId   = null)

            => HappensAt(
                   HardwareEvents.LockRepaired,
                   EVSEId,
                   ConnectorId,
                   (evse, connector) => {

                       if (connector.Lock is not { IsJammed: true } itsLock)
                           return false;

                       itsLock.IsJammed = false;
                       return true;

                   }
               );

        #endregion

        #region PresentIdToken(EVSEId, IdToken, CancellationToken = default)

        /// <inheritdoc/>
        public async Task<AuthorizationStatus?> PresentIdToken(EVSE_Id            EVSEId,
                                                               IdToken            IdToken,
                                                               CancellationToken  CancellationToken   = default)
        {

            if (!await Happens(HardwareEvents.IdTokenPresented, EVSEId, evse => true, IdToken: IdToken) ||
                !station.TryGetEVSE(EVSEId, out var evse))
            {
                return null;
            }

            // Whoever began ends it, and so does whoever is known to be of the same group: nobody
            // has to be asked about that (E07.FR.01, C01.FR.03, C09.FR.07).
            var knownGroup = station.Authorization.KnownGroupOf(IdToken);

            if (station.Transactions.MayStop(evse, IdToken, knownGroup))
            {
                await Stop(evse, IdToken);
                return AuthorizationStatus.Accepted;
            }

            // Whoever left a cable behind gets it (E09.FR.03).
            if (station.Transactions.Release(evse, IdToken, knownGroup))
            {
                await station.Transactions.Send(evse);
                return AuthorizationStatus.Accepted;
            }

            // Nobody can charge at an EVSE that is out of service.
            if (!station.IsAccepted || !station.Availability.MayBeUsed(evse))
                return null;

            var idTokenInfo   = await station.Authorization.Authorize(IdToken, CancellationToken);

            if (idTokenInfo is null)
                return null;

            var groupIdToken  = idTokenInfo.GroupIdToken;

            if (idTokenInfo.Status == AuthorizationStatus.Accepted)
            {

                // It ends everything, and begins nothing (C16.FR.02, C16.FR.03).
                if (station.Authorization.IsMasterPass(groupIdToken))
                {
                    await StopAll(IdToken);
                    return AuthorizationStatus.Accepted;
                }

                // C09.FR.03
                if (station.Transactions.MayStop(evse, IdToken, groupIdToken))
                    await Stop(evse, IdToken);

                else if (station.Transactions.Release(evse, IdToken, groupIdToken))
                    await station.Transactions.Send(evse);

                // It may have gone out of service meanwhile.
                else if (!station.Availability.MayBeUsed(evse))
                    return null;

                // C01.FR.21
                else if (!IsValidAt(idTokenInfo, EVSEId))
                    return AuthorizationStatus.NotAtThisLocation;

                // Whom an EVSE is reserved for is no question of the CSMS alone (H03).
                else if (station.ReservationOf(EVSEId) is not Reservation reservation ||
                         reservation.Admits(IdToken)                                  ||
                        (groupIdToken is not null && reservation.Admits(groupIdToken)))
                {
                    await TellWhatChanged(evse, () => station.Transactions.Authorize(evse, IdToken, groupIdToken));
                    await station.Transactions.Send(evse);
                }

            }

            return idTokenInfo.Status;

        }


        /// <summary>
        /// Without any EVSE, somebody may charge at all of them.
        /// </summary>
        private static Boolean IsValidAt(IdTokenInfo  IdTokenInfo,
                                         EVSE_Id      EVSEId)

            => !IdTokenInfo.ValidEVSEIds.Any() ||
                IdTokenInfo.ValidEVSEIds.Contains(EVSEId);

        #endregion

        #region (internal) StartRemotely(EVSE, Request)

        /// <summary>
        /// The CSMS wants somebody to charge, but the station has to find out first whether this
        /// somebody may (F01.FR.01, F02.FR.09).
        /// </summary>
        internal async Task StartRemotely(ChargingStationEVSE                  EVSE,
                                          CSMS.RequestStartTransactionRequest  Request)
        {

            var idTokenInfo   = await station.Authorization.Authorize(Request.IdToken);
            var groupIdToken  = Request.GroupIdToken ?? idTokenInfo?.GroupIdToken;

            if (idTokenInfo?.Status != AuthorizationStatus.Accepted     ||
                station.Authorization.IsMasterPass(groupIdToken)             ||
                station.Authorization.IsMasterPass(idTokenInfo.GroupIdToken) ||
               !IsValidAt(idTokenInfo, EVSE.Id)                              ||
               !station.Availability.MayBeUsed(EVSE))
            {
                return;
            }

            await TellWhatChanged(EVSE, () => station.Transactions.Authorize(EVSE, Request.IdToken, groupIdToken, Request));
            await station.Transactions.Send(EVSE);

        }

        #endregion

        #region (private) Stop(EVSE, IdToken)

        /// <summary>
        /// The EV driver wants the charging to stop.
        /// </summary>
        private async Task Stop(ChargingStationEVSE  EVSE,
                                IdToken              IdToken)
        {

            await TellWhatChanged(
                      EVSE,
                      () => station.Transactions.Stop(
                                EVSE,
                                TriggerReason.StopAuthorized,
                                StopTransactionReason.Local,
                                IdToken
                            )
                  );

            await station.Transactions.Send(EVSE);

        }

        #endregion

        #region (private) StopAll(IdToken)

        /// <summary>
        /// Somebody with a master pass is there: every transaction ends, and every cable is
        /// released (C16.FR.02).
        /// </summary>
        private async Task StopAll(IdToken IdToken)
        {

            foreach (var evse in station.EVSEs)
                await TellWhatChanged(evse, () => station.Transactions.StopWithTheMasterPass(evse, IdToken));

            foreach (var evse in station.EVSEs)
                await station.Transactions.Send(evse);

        }

        #endregion

        #region EV and EVSE

        /// <inheritdoc/>
        public Task<Boolean> EVReadyToCharge(EVSE_Id EVSEId)

            => Happens(
                   HardwareEvents.EVReady,
                   EVSEId,
                   evse => {

                       if (!evse.IsEVConnected || evse.IsEVReady)
                           return false;

                       evse.IsEVReady = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> SuspendEV(EVSE_Id EVSEId)

            => Happens(
                   HardwareEvents.EVSuspended,
                   EVSEId,
                   evse => {

                       if (!evse.IsEVConnected || evse.IsEVSuspended)
                           return false;

                       evse.IsEVSuspended = true;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> ResumeEV(EVSE_Id EVSEId)

            => Happens(
                   HardwareEvents.EVResumed,
                   EVSEId,
                   evse => {

                       if (!evse.IsEVSuspended)
                           return false;

                       evse.IsEVSuspended = false;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> SuspendEVSE(EVSE_Id  EVSEId,
                                         String?  Reason   = null)

            => Happens(
                   HardwareEvents.EVSESuspended,
                   EVSEId,
                   evse => {

                       if (evse.IsEVSESuspended)
                           return false;

                       evse.IsEVSESuspended = true;
                       return true;

                   },
                   Reason: Reason
               );

        /// <inheritdoc/>
        public Task<Boolean> ResumeEVSE(EVSE_Id EVSEId)

            => Happens(
                   HardwareEvents.EVSEResumed,
                   EVSEId,
                   evse => {

                       if (!evse.IsEVSESuspended)
                           return false;

                       evse.IsEVSESuspended = false;
                       return true;

                   }
               );

        /// <inheritdoc/>
        public Task<Boolean> SetMeter(EVSE_Id   EVSEId,
                                      WattHour  Energy)

            => Happens(
                   HardwareEvents.MeterChanged,
                   EVSEId,
                   evse => {

                       if (evse.MeterReading is WattHour before && Energy < before)
                           return false;

                       evse.MeterReading = Energy;
                       return true;

                   }
               );

        #endregion

        #region Faults

        /// <inheritdoc/>
        public Task<Boolean> SimulateFault(EVSE_Id        EVSEId,
                                           FaultType      FaultType,
                                           Connector_Id?  ConnectorId   = null)

            => HappensAt(
                   HardwareEvents.FaultOccurred,
                   EVSEId,
                   ConnectorId,
                   (evse, connector) => {

                       if (connector.Fault == FaultType)
                           return false;

                       connector.Fault = FaultType;
                       return true;

                   },
                   FaultType.ToString()
               );

        /// <inheritdoc/>
        public Task<Boolean> ClearFault(EVSE_Id        EVSEId,
                                        Connector_Id?  ConnectorId   = null)

            => HappensAt(
                   HardwareEvents.FaultCleared,
                   EVSEId,
                   ConnectorId,
                   (evse, connector) => {

                       if (!connector.Fault.HasValue)
                           return false;

                       connector.Fault = null;
                       return true;

                   }
               );

        #endregion


        #region Boot(Reason, CancellationToken = default)

        /// <inheritdoc/>
        /// <remarks>
        /// What is plugged in, reserved, out of order or faulty stays so (B11.FR.02, B11.FR.05).
        /// Who was authorized is forgotten, unless a transaction is under way: that goes on.
        /// </remarks>
        public async Task<Boolean> Boot(BootReason         Reason,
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

                station.ForgetRegistration();

                station.Transactions.ForgetAuthorizations();

                if (ConnectAnew is not null)
                    await ConnectAnew(thisBoot.Token);

                while (!thisAccepted.Task.IsCompleted)
                {

                    // The answer may name another time, and comes in through Registered(...).
                    nextBootNotification = station.Now + BootRetryInterval;

                    await station.SendBootNotification(
                              BootReason:         Reason,
                              CancellationToken:  thisBoot.Token
                          );

                    // A BootNotification the CSMS triggered may be accepted before it is time
                    // for the next one, or put it off.
                    while (!thisAccepted.Task.IsCompleted &&
                           nextBootNotification - station.Now is TimeSpan wait && wait > TimeSpan.Zero)
                    {
                        await Task.WhenAny(
                                  thisAccepted.Task,
                                  Task.Delay(wait, station.Clock, thisBoot.Token)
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

            // Every connector is told, whether it changed or not (B01.FR.05).
            foreach (var evse in station.EVSEs)
                await station.SendStatusOf(evse.Id);

            await station.SendSecurityEventNotification(
                      Type:       Reason == BootReason.PowerUp
                                      ? SecurityEventType.StartupOfTheDevice
                                      : SecurityEventType.ResetOrReboot,
                      Timestamp:  station.Now
                  );

            // What waited for the CSMS to accept the station.
            await station.Transactions.SendAll();

            return true;

        }

        #endregion

        #region (private) Registered(Status, Interval)

        /// <summary>
        /// The CSMS answered a BootNotification: one of this boot, or one it triggered.
        /// </summary>
        private void Registered(RegistrationStatus  Status,
                                TimeSpan            Interval)
        {

            lock (bootLock)
            {

                if (Status == RegistrationStatus.Accepted)
                    accepted?.TrySetResult();

                else
                    nextBootNotification = station.Now + (Interval > TimeSpan.Zero
                                                              ? Interval
                                                              : BootRetryInterval);

            }

        }

        #endregion

        #region (internal) AnswerTo(ResetRequest) / TransactionEnded()

        /// <summary>
        /// Answer a Reset, and say why the charging station boots afterwards, or null when it does not.
        /// </summary>
        internal (ResetResponse Response, BootReason? BootReason) AnswerTo(ResetRequest ResetRequest)
        {

            // B11.FR.09, B12.FR.09
            if (ResetRequest.EVSEId.HasValue)
                return (new ResetResponse(
                            ResetRequest,
                            ResetStatus.Rejected,
                            new StatusInfo("UnsupportedRequest", "This charging station boots as a whole, and no single EVSE.")
                        ),
                        null);

            if (!station.EVSEs.Any(evse => evse.IsCharging))
                return (new ResetResponse(ResetRequest, ResetStatus.Accepted), BootReason.RemoteReset);

            // B12.FR.01
            if (ResetRequest.ResetType == ResetType.OnIdle)
            {
                Interlocked.Exchange(ref resetOnceIdle, 1);
                return (new ResetResponse(ResetRequest, ResetStatus.Scheduled), null);
            }

            // It ends its transactions before it boots (B12.FR.04), and does not wait any more.
            Interlocked.Exchange(ref resetOnceIdle, 0);

            return (new ResetResponse(ResetRequest, ResetStatus.Accepted), BootReason.RemoteReset);

        }

        /// <summary>
        /// The CSMS was told that a transaction ended: boot, when a Reset waited for the last one.
        /// </summary>
        internal Task TransactionEnded()

            => !station.EVSEs.Any(evse => evse.IsCharging) &&
                Interlocked.Exchange(ref resetOnceIdle, 0) == 1

                   ? Boot(BootReason.ScheduledReset)
                   : Task.CompletedTask;

        #endregion

        #region Dispose()

        /// <summary>
        /// Stop booting, and what waits for the hardware.
        /// </summary>
        public void Dispose()
        {

            lock (bootLock)
                booting?.Cancel();

            station.Transactions.Dispose();

        }

        #endregion


        #region (private) HappensAt(Event, EVSEId, ConnectorId, Change, Reason = null)

        /// <summary>
        /// Something happens at a connector: the one given, or the first of the EVSE.
        /// </summary>
        private Task<Boolean> HappensAt(HardwareEvents                                            Event,
                                        EVSE_Id                                                   EVSEId,
                                        Connector_Id?                                             ConnectorId,
                                        Func<ChargingStationEVSE, ChargingStationConnector, Boolean>  Change,
                                        String?                                                   Reason   = null)
        {

            var connector = station.TryGetEVSE(EVSEId, out var evse)
                                ? evse.Connectors.OrderBy       (candidate => candidate.Id).
                                                  FirstOrDefault(candidate => !ConnectorId.HasValue || candidate.Id == ConnectorId.Value)
                                : null;

            return connector is null
                       ? Task.FromResult(false)
                       : Happens(Event, EVSEId, evse => Change(evse, connector), connector.Id, Reason: Reason);

        }

        #endregion

        #region (private) Happens(Event, EVSEId, Change, ConnectorId = null, IdToken = null, Reason = null)

        /// <summary>
        /// Something happens at an EVSE: note it, tell whoever listens, and tell the CSMS
        /// of every connector whose status it changed, and what became of its transaction.
        /// </summary>
        private async Task<Boolean> Happens(HardwareEvents                       Event,
                                            EVSE_Id                              EVSEId,
                                            Func<ChargingStationEVSE, Boolean>   Change,
                                            Connector_Id?                        ConnectorId   = null,
                                            IdToken?                             IdToken       = null,
                                            String?                              Reason        = null)
        {

            if (!station.TryGetEVSE(EVSEId, out var evse))
                return false;

            var changed = false;

            await TellWhatChanged(
                      evse,
                      () => {
                          changed = Change(evse);
                          if (changed)
                              station.Transactions.HardwareChanged(evse, Event);
                      },
                      () => changed
                                ? station.LogEvent(
                                      nameof(ChargingStationSimulator),
                                      OnHardwareEvent,
                                      logger => logger.Invoke(
                                                    station,
                                                    new HardwareEvent(
                                                        station.Now,
                                                        Event,
                                                        EVSEId,
                                                        ConnectorId,
                                                        IdToken,
                                                        Reason
                                                    )
                                                ),
                                      nameof(OnHardwareEvent)
                                  )
                                : Task.CompletedTask
                  );

            await station.Transactions.Send(evse);

            return changed;

        }

        #endregion

        #region (private) TellWhatChanged(EVSE, Change, Before = null)

        /// <summary>
        /// Change something at an EVSE, and tell the CSMS of every connector whose status is
        /// another one afterwards, and of no other (G01.FR.08).
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="Change">What changes.</param>
        /// <param name="Before">What to do before the CSMS is told.</param>
        private async Task TellWhatChanged(ChargingStationEVSE  EVSE,
                                           Action               Change,
                                           Func<Task>?          Before   = null)
        {

            var tell = this.Change(EVSE, Change);

            if (Before is not null)
                await Before();

            await tell();

        }

        #endregion

        #region (internal) Change(EVSE, What)

        /// <summary>
        /// Change something at an EVSE.
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="What">What changes.</param>
        /// <returns>How to tell the CSMS what this did to its connectors and to its reservation.</returns>
        internal Func<Task> Change(ChargingStationEVSE  EVSE,
                                   Action               What)
            => Change([ EVSE ], What);


        /// <summary>
        /// Let something change at several EVSEs at once, and return what tells the CSMS of it.
        /// </summary>
        internal Func<Task> Change(IReadOnlyCollection<ChargingStationEVSE>  EVSEs,
                                   Action                                    What)
        {

            var whatToTell = new List<(ChargingStationEVSE                                             EVSE,
                                       (ChargingStationConnector Connector, ConnectorStatus Status)[]  Changed,
                                       Reservation?                                                    Removed)>();

            lock (hardware)
            {

                var before = EVSEs.ToDictionary(evse => evse,
                                                evse => evse.Connectors.ToDictionary(connector => connector.Id,
                                                                                     connector => station.StatusOf(evse, connector)));

                What();

                foreach (var evse in EVSEs)
                {

                    Reservation? removed = null;

                    // A reservation nobody could use is none (H01.FR.18, H01.FR.19).
                    if (station.ReservationOf(evse.Id) is Reservation reservation &&
                        evse.Connectors.Any() &&
                        evse.Connectors.All(connector => station.StatusOf(evse, connector) is var status &&
                                                        (status == ConnectorStatus.Unavailable || status == ConnectorStatus.Faulted)) &&
                        station.CancelReservation(reservation.Id))
                    {
                        removed = reservation;
                    }

                    whatToTell.Add((evse,
                                    [.. evse.Connectors.
                                             OrderBy(connector => connector.Id).
                                             Select (connector => (Connector: connector, Status: station.StatusOf(evse, connector))).
                                             Where  (now       => now.Status != before[evse][now.Connector.Id]) ],
                                    removed));

                }

            }

            return async () => {

                // Once the CSMS has accepted the station, it is told of every connector anyway.
                if (!station.IsAccepted)
                    return;

                foreach (var (evse, changed, removed) in whatToTell)
                {

                    foreach (var (connector, status) in changed)
                        await station.SendStatusNotification(
                                  EVSEId:        evse.Id,
                                  ConnectorId:   connector.Id,
                                  Timestamp:     station.Now,
                                  Status:        status
                              );

                    if (removed is not null)
                        await station.SendReservationStatusUpdate(
                                  removed.Id,
                                  ReservationUpdateStatus.Removed
                              );

                }

            };

        }

        #endregion

    }

}
