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

using System.Collections.Concurrent;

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

        /// <summary>
        /// The clock was wrong until now: the station does not register itself any sooner because of this.
        /// </summary>
        internal void ClockWasSet(TimeSpan By)
        {
            lock (bootLock)
                if (nextBootNotification > DateTimeOffset.MinValue)
                    nextBootNotification += By;
        }
        private          TaskCompletionSource      connectedAgain     = new (TaskCreationOptions.RunContinuationsAsynchronously);
        private          Int32                     resetOnceIdle;
        private readonly ConcurrentDictionary<EVSE_Id, Boolean>  evsesToReset  = [];

        #endregion

        #region Properties

        /// <summary>
        /// Whether the charging station boots after it has accepted a Reset. Without it, a
        /// Reset is answered and nothing follows, as a node cannot know how to connect anew.
        /// </summary>
        public Boolean                         BootAfterReset       { get; set; }

        /// <summary>
        /// Whether a single EVSE can be reset without the rest of the charging station, where the
        /// station boots after a Reset at all: its AllowReset says so (B11.FR.10).
        /// </summary>
        public Boolean                         CanResetAnEVSE       { get; set; }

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

        /// <summary>
        /// Whether the charging station was ever booted here. From then on it also sees to its
        /// connection itself, and tells what happened while it had none.
        /// </summary>
        public Boolean                         HasBooted            { get; private set; }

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

                else
                    return await Begin(evse, IdToken, idTokenInfo);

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

        #region (internal) PresentContract(EVSE, IdToken, Authorize, CancellationToken)

        /// <summary>
        /// A vehicle presents its contract. Other than a card this ends nothing: a vehicle does so
        /// whenever it begins to speak.
        /// </summary>
        /// <param name="EVSE">The EVSE.</param>
        /// <param name="IdToken">The contract.</param>
        /// <param name="Authorize">Whoever finds out whether it is good.</param>
        /// <param name="CancellationToken">A token to cancel this.</param>
        internal async Task<AuthorizationStatus?> PresentContract(ChargingStationEVSE       EVSE,
                                                                  IdToken                   IdToken,
                                                                  Func<Task<IdTokenInfo?>>  Authorize,
                                                                  CancellationToken         CancellationToken)
        {

            // Nobody can charge at an EVSE that is out of service.
            if (!station.IsAccepted || !station.Availability.MayBeUsed(EVSE))
                return null;

            var idTokenInfo   = await Authorize();

            if (idTokenInfo is null)
                return null;

            if (idTokenInfo.Status != AuthorizationStatus.Accepted)
                return idTokenInfo.Status;

            return await Begin(EVSE, IdToken, idTokenInfo);

        }

        #endregion

        #region (private) Begin(EVSE, IdToken, IdTokenInfo)

        /// <summary>
        /// Somebody may charge, unless it is not here.
        /// </summary>
        private async Task<AuthorizationStatus?> Begin(ChargingStationEVSE  EVSE,
                                                       IdToken              IdToken,
                                                       IdTokenInfo          IdTokenInfo)
        {

            var groupIdToken = IdTokenInfo.GroupIdToken;

            // It may have gone out of service meanwhile.
            if (!station.Availability.MayBeUsed(EVSE))
                return null;

            // C01.FR.21
            if (!IsValidAt(IdTokenInfo, EVSE.Id))
                return AuthorizationStatus.NotAtThisLocation;

            // I08.FR.31
            if (station.Tariffs?.MayCharge(IdToken) == false)
                return null;

            // Whom an EVSE is reserved for is no question of the CSMS alone (H03).
            if (station.ReservationOf(EVSE.Id) is not Reservation reservation ||
                reservation.Admits(IdToken)                                   ||
               (groupIdToken is not null && reservation.Admits(groupIdToken)))
            {

                station.Tariffs?.Greets(EVSE, IdTokenInfo);

                await TellWhatChanged(EVSE, () => station.Transactions.Authorize(EVSE, IdToken, groupIdToken));
                await station.Transactions.Send(EVSE);
            }

            return IdTokenInfo.Status;

        }

        #endregion

        #region RejectTariff(EVSEId)

        /// <inheritdoc/>
        public async Task<Boolean> RejectTariff(EVSE_Id EVSEId)
        {

            if (!station.TryGetEVSE(EVSEId, out var evse) || evse.AuthorizedIdToken is null)
                return false;

            await TellWhatChanged(evse, () => station.Transactions.TariffIsNotAccepted(evse));
            await station.Transactions.Send(evse);

            return true;

        }

        #endregion

        #region (internal) StoppedByEV(EVSE)

        /// <summary>
        /// The vehicle has ended its session (TC_E_46).
        /// </summary>
        internal async Task StoppedByEV(ChargingStationEVSE EVSE)
        {

            await TellWhatChanged(
                      EVSE,
                      () => station.Transactions.Stop(
                                EVSE,
                                TriggerReason.StopAuthorized,
                                StopTransactionReason.StoppedByEV
                            )
                  );

            await station.Transactions.Send(EVSE);

        }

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
                station.Tariffs?.MayCharge(Request.IdToken) == false         ||
               !station.Availability.MayBeUsed(EVSE))
            {
                return;
            }

            station.Tariffs?.Greets(EVSE, idTokenInfo);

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

        #region SetPower(EVSEId, Power)

        /// <inheritdoc/>
        public async Task<Boolean> SetPower(EVSE_Id  EVSEId,
                                            Watt     Power)
        {

            var hasChanged = await Happens(
                                 HardwareEvents.PowerChanged,
                                 EVSEId,
                                 evse => {

                                     if (evse.RequestedPower == Power)
                                         return false;

                                     evse.RequestedPower  = Power;
                                     evse.Power           = ChargingStationSmartCharging.Allowed(evse, Power);
                                     return true;

                                 }
                             );

            if (hasChanged && station.TryGetEVSE(EVSEId, out var evse))
                await station.SmartCharging.EVWantsAnotherPower(evse);

            return hasChanged;

        }

        #endregion

        #region SetStateOfCharge(EVSEId, StateOfCharge)

        /// <inheritdoc/>
        public async Task<Boolean> SetStateOfCharge(EVSE_Id         EVSEId,
                                                    PercentageByte  StateOfCharge)
        {

            var hasChanged = await Happens(
                                 HardwareEvents.StateOfChargeChanged,
                                 EVSEId,
                                 evse => {

                                     if (!evse.IsEVConnected || evse.StateOfCharge == StateOfCharge)
                                         return false;

                                     evse.StateOfCharge = StateOfCharge;
                                     station.BatterySwap?.StateOfChargeChanged(evse);
                                     return true;

                                 }
                             );

            // K01.FR.100
            if (hasChanged && station.SmartCharging.Profiles.Count > 0)
                await station.SmartCharging.ApplyAndTell();

            return hasChanged;

        }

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


        #region DER controls

        /// <inheritdoc/>
        public Task<Boolean> DERControlTakesOver(DERControlType      ControlType,
                                                 GridEventFaultType  Fault,
                                                 String?             ExtraInfo   = null)

            => station.DERControls.TakesOver(ControlType, Fault, ExtraInfo);


        /// <inheritdoc/>
        public Task<Boolean> DERControlReleases()

            => station.DERControls.Releases();

        #endregion


        #region Boot(Reason, CancellationToken = default)

        /// <inheritdoc/>
        /// <remarks>
        /// What is plugged in, reserved, out of order or faulty stays so (B11.FR.02, B11.FR.05).
        /// Who was authorized is forgotten, unless a transaction is under way. After a loss of power
        /// or a crash this goes on only where it may be resumed (E17).
        /// </remarks>
        public Task<Boolean> Boot(BootReason         Reason,
                                  CancellationToken  CancellationToken   = default)

            => Boot(Reason, OnlyRegister: false, CancellationToken);


        /// <summary>
        /// The station did not boot, but found another CSMS than the one that had accepted it (B10.FR.10).
        /// </summary>
        internal Task<Boolean> RegisterAnew()

            => Boot(BootReason.Unknown, OnlyRegister: true, CancellationToken.None);


        private async Task<Boolean> Boot(BootReason         Reason,
                                         Boolean            OnlyRegister,
                                         CancellationToken  CancellationToken)
        {

            station.HardWireMonitors();

            HasBooted         = true;

            station.Transactions.WaitForTheClock();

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
                station.EventStreams.WillBoot();

                if (!OnlyRegister)
                {

                    station.Transactions.InterruptedBy(Reason);
                    station.Transactions.ForgetAuthorizations();
                    station.BatterySwap?.WillBoot();

                    if (ConnectAnew is not null)
                        await ConnectAnew(thisBoot.Token);

                    else if (station.NetworkConfigurations.IsToConnectAnew)
                        await station.NetworkConfigurations.Connect(thisBoot.Token);

                }

                while (!thisAccepted.Task.IsCompleted)
                {

                    // The answer may name another time, and comes in through Registered(...).
                    Task? connected;

                    lock (bootLock)
                    {
                        nextBootNotification  = station.Now + BootRetryInterval;
                        connectedAgain        = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                        connected             = connectedAgain.Task;
                    }

                    // No answer comes over a connection that is gone.
                    using (var waiting = CancellationTokenSource.CreateLinkedTokenSource(thisBoot.Token, station.Connectivity.WhileConnected))
                    {

                        var response = await station.SendBootNotification(
                                                 BootReason:         Reason,
                                                 CancellationToken:  waiting.Token
                                             );

                        // What the CSMS said holds, whatever becomes of the connection.
                        if (response.Result.ResultCode == ResultCode.OK)
                            connected = null;

                    }

                    thisBoot.Token.ThrowIfCancellationRequested();

                    // A BootNotification the CSMS triggered may be accepted before it is time
                    // for the next one, or put it off.
                    while (!thisAccepted.Task.IsCompleted &&
                            connected?.           IsCompleted != true &&
                           nextBootNotification - station.Now is TimeSpan wait && wait > TimeSpan.Zero)
                    {
                        await Task.WhenAny(
                                  thisAccepted.Task,
                                  connected ?? thisAccepted.Task,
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

            station.Connectivity.IsUpToDate();

            // Every connector is told, whether it changed or not (B01.FR.05) - but not once the
            // station boots again, as nothing may come before its next BootNotification.
            foreach (var evse in station.EVSEs)
            {

                if (IsBooting)
                    return false;

                await station.SendStatusOf(evse.Id);

            }

            if (IsBooting)
                return false;

            if (!OnlyRegister)
                await station.QueueSecurityEventAsync(
                          Type:       Reason == BootReason.PowerUp
                                          ? SecurityEventType.StartupOfTheDevice
                                          : SecurityEventType.ResetOrReboot,
                          Timestamp:  station.Now
                      );

            // What could not be told before.
            else
                await station.FlushOfflineQueueAsync();

            await station.EventStreams.Update();
            await station.DERControls. Update();
            await (station.BatterySwap?.Tell() ?? Task.CompletedTask);

            // What an external system has set meanwhile comes before the transactions it is about.
            await station.SmartCharging.BackOnline();

            // What waited for the CSMS to accept the station, and what a reset interrupted.
            await station.Transactions.SendAll();
            await station.Transactions.Resume(station.EVSEs);

            await (station.Certificates?.RenewWhatExpires() ?? Task.CompletedTask);
            await (station.ISO15118?.    BackOnline()       ?? Task.CompletedTask);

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

        #region (internal) ConnectedAgain()

        /// <summary>
        /// The station is online again: a BootNotification nobody answered does not wait any longer.
        /// </summary>
        internal void ConnectedAgain()
        {
            lock (bootLock)
                connectedAgain.TrySetResult();
        }

        #endregion

        #region (internal) AnswerTo(ResetRequest) / Reset(ResetRequest, ...) / TransactionEnded(EVSE)

        /// <summary>
        /// Answer a Reset.
        /// </summary>
        /// <returns>The answer, and what to do once it is out, or null where there is nothing to do yet.</returns>
        internal (ResetResponse Response, Func<Task>? Reset) AnswerTo(ResetRequest ResetRequest)
        {

            ChargingStationEVSE? evse = null;

            if (ResetRequest.EVSEId.HasValue)
            {

                // B11.FR.09, B12.FR.09
                if (!CanResetAnEVSE)
                    return (new ResetResponse(
                                ResetRequest,
                                ResetStatus.Rejected,
                                new StatusInfo("UnsupportedRequest", "This charging station boots as a whole, and no single EVSE.")
                            ),
                            null);

                if (!station.TryGetEVSE(ResetRequest.EVSEId.Value, out evse))
                    return (new ResetResponse(
                                ResetRequest,
                                ResetStatus.Rejected,
                                new StatusInfo("UnknownEvse", $"There is no EVSE {ResetRequest.EVSEId}.")
                            ),
                            null);

            }

            // B13.FR.01
            var resume = ResetRequest.ResetType == ResetType.ImmediateAndResume;

            if (resume && !station.Transactions.CanBeResumed)
                return (new ResetResponse(
                            ResetRequest,
                            ResetStatus.Rejected,
                            new StatusInfo("UnsupportedRequest", "The transactions of this charging station are not resumed.")
                        ),
                        null);

            ChargingStationEVSE[] evses  = evse is null
                                               ? [.. station.EVSEs ]
                                               : [ evse ];

            // B12.FR.01
            if (ResetRequest.ResetType == ResetType.OnIdle && evses.Any(evse => evse.IsCharging))
            {

                if (evse is null)
                    Interlocked.Exchange(ref resetOnceIdle, 1);
                else
                    evsesToReset[evse.Id] = true;

                return (new ResetResponse(ResetRequest, ResetStatus.Scheduled), null);

            }

            // What waited for the end of a transaction does not wait any more.
            if (evse is null)
            {
                Interlocked.Exchange(ref resetOnceIdle, 0);
                evsesToReset.Clear();
            }
            else
                evsesToReset.TryRemove(evse.Id, out _);

            return (new ResetResponse(ResetRequest, ResetStatus.Accepted),
                    async () => {

                        // B13.FR.04
                        if (resume)
                            await station.Transactions.Interrupt(evses, UnlockCables: evse is null);

                        // It ends its transactions before it boots (B12.FR.04, B12.FR.08).
                        else
                            await station.Transactions.End(
                                      evses,
                                      TriggerReason.ResetCommand,
                                      StopTransactionReason.ImmediateReset
                                  );

                        if (evse is null)
                            await Boot(BootReason.RemoteReset);
                        else
                            await ResetOnly(evse);

                    });

        }


        /// <summary>
        /// Reset an EVSE, and not the charging station (B11.FR.08, B13.FR.11). What is plugged in,
        /// reserved, out of order or faulty stays so (B11.FR.05, B12.FR.06), and as nothing of it
        /// changed there is nothing to tell.
        /// </summary>
        private async Task ResetOnly(ChargingStationEVSE EVSE)
        {

            station.Transactions.ForgetAuthorizations(EVSE);

            await Happens(
                      HardwareEvents.EVSEReset,
                      EVSE.Id,
                      evse => true
                  );

            await station.Transactions.Resume([ EVSE ]);

        }


        /// <summary>
        /// The CSMS was told that a transaction ended: reset what waited for it.
        /// </summary>
        /// <remarks>
        /// Not awaited: whoever calls this is still sending the events of this EVSE, and what
        /// follows a reset are events of this EVSE as well.
        /// </remarks>
        internal void TransactionEnded(ChargingStationEVSE EVSE)
        {

            Func<Task>? reset = null;

            if (!station.EVSEs.Any(evse => evse.IsCharging) &&
                Interlocked.Exchange(ref resetOnceIdle, 0) == 1)
            {
                evsesToReset.Clear();
                reset = () => Boot(BootReason.ScheduledReset);
            }

            else if (!EVSE.IsCharging && evsesToReset.TryRemove(EVSE.Id, out _))
                reset = () => ResetOnly(EVSE);

            if (reset is not null)
                _ = Task.Run(async () => {
                    try
                    {
                        await reset();
                    }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"{nameof(ChargingStationSimulator)}.{nameof(TransactionEnded)}");
                    }
                });

        }

        #endregion

        #region Dispose()

        /// <summary>
        /// Stop booting, connecting anew, and what waits for the hardware.
        /// </summary>
        public void Dispose()
        {

            lock (bootLock)
                booting?.Cancel();

            station.NetworkConfigurations.StopReconnecting();
            station.Transactions.         Dispose();
            station.                      ForgetPeriodicMonitors();
            station.EventStreams.         Dispose();
            station.DERControls.          Dispose();
            station.BatterySwap?.         Dispose();
            station.ISO15118?.            Dispose();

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
                        await station.SendStatus(evse, connector, status);

                    if (removed is not null)
                        await station.SendReservationStatusUpdate(
                                  removed.Id,
                                  ReservationUpdateStatus.Removed
                              );

                }

                await station.TellOfMonitors();

            };

        }

        #endregion

    }

}
