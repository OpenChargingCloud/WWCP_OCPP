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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    #region (record) Battery / BatterySwap

    /// <summary>
    /// A battery that can be swapped.
    /// </summary>
    /// <param name="SerialNumber">Its serial number.</param>
    /// <param name="SoC">Its state of charge in percent.</param>
    /// <param name="SoH">Its state of health in percent.</param>
    /// <param name="ProductionDate">The optional date of its production.</param>
    /// <param name="VendorInfo">Anything else its vendor says.</param>
    public sealed record Battery(String     SerialNumber,
                                 Byte       SoC,
                                 Byte       SoH,
                                 DateTime?  ProductionDate   = null,
                                 String?    VendorInfo       = null);

    /// <summary>
    /// A swap that is under way.
    /// </summary>
    /// <param name="RequestId">The number all its messages have.</param>
    /// <param name="IdToken">Who swaps.</param>
    /// <param name="Offered">The slots of the batteries that may be taken now, and none as long as the old ones are not there.</param>
    public sealed record BatterySwap(Int32                   RequestId,
                                     IdToken                 IdToken,
                                     IReadOnlyList<EVSE_Id>  Offered);

    #endregion


    /// <summary>
    /// The swapping of batteries (S01 - S04). For OCPP a battery swap station is a charging station,
    /// and each of its slots an EVSE: a battery is inserted, charged and taken like an EV is
    /// connected, charged and disconnected.
    /// </summary>
    /// <remarks>
    /// <para>
    /// See <see cref="TestChargingStationNode.SwapsBatteries"/>. One swap is under way at a time, the
    /// old batteries come first, and every swap is about the same number of batteries.
    /// </para>
    /// <para>
    /// A slot is "Occupied" as long as there is a battery (part 2, S, chapter 2). TC_S_105 of part 6
    /// expects "Available" once a battery may be had: this is not what is done here.
    /// </para>
    /// </remarks>
    public sealed class ChargingStationBatterySwap : IDisposable
    {

        #region Data

        private readonly TestChargingStationNode       station;
        private readonly Lock                          gate        = new();
        private readonly Dictionary<EVSE_Id, Battery>  batteries   = [];
        private readonly UntoldNews                    news;

        // Not the same numbers again after the next start.
        private          Int32                         lastRequestId   = Random.Shared.Next(1, 1_000_000_000);
        private          BatterySwap?                  current;
        private          ITimer?                       timer;
        private          Boolean                       isDisposed;

        #endregion

        #region Properties

        /// <summary>
        /// What the CSMS can change.
        /// </summary>
        public BatterySwapCtrlr  Settings            { get; }

        /// <summary>
        /// The number of batteries of an EV.
        /// </summary>
        public Int32             BatteriesPerSwap    { get; }

        /// <summary>
        /// The swap that is under way, or null.
        /// </summary>
        public BatterySwap?      Current
        {
            get
            {
                lock (gate)
                    return current;
            }
        }

        /// <summary>
        /// The slots whose batteries are charged enough, the fullest first (S04.FR.05).
        /// </summary>
        public IReadOnlyList<EVSE_Id>  Eligible
        {
            get
            {
                lock (gate)
                    return [.. batteries.Where  (slot => slot.Value.SoC >= Settings.TargetSoC &&
                                                         station.TryGetEVSE(slot.Key, out var evse) &&
                                                         station.Availability.MayBeUsed(evse)).
                                         OrderByDescending(slot => slot.Value.SoC).
                                         ThenBy (slot => slot.Key).
                                         Select (slot => slot.Key)];
            }
        }

        #endregion

        #region Constructor(s)

        internal ChargingStationBatterySwap(TestChargingStationNode  ChargingStation,
                                            Byte                     TargetSoC,
                                            Byte                     MaxSoC,
                                            TimeSpan                 InTimeout,
                                            TimeSpan                 OutTimeout,
                                            String?                  IdToken,
                                            Int32                    BatteriesPerSwap)
        {

            ArgumentOutOfRangeException.ThrowIfLessThan(BatteriesPerSwap, 1);

            this.station           = ChargingStation;
            this.news              = new UntoldNews(ChargingStation);
            this.BatteriesPerSwap  = BatteriesPerSwap;
            this.Settings          = new BatterySwapCtrlr(
                                         TargetSoC,
                                         MaxSoC,
                                         InTimeout,
                                         OutTimeout,
                                         IdToken,
                                         () => InTheBackground(CheckAll)
                                     );

        }

        #endregion


        #region BatteryIn(EVSEId) / (internal) IsFull(EVSE)

        /// <summary>
        /// The battery in a slot, or null.
        /// </summary>
        public Battery? BatteryIn(EVSE_Id EVSEId)
        {
            lock (gate)
                return batteries.GetValueOrDefault(EVSEId);
        }

        /// <summary>
        /// Whether the battery at an EVSE is charged as far as it shall be (S04.FR.06).
        /// </summary>
        internal Boolean IsFull(ChargingStationEVSE EVSE)
            => BatteryIn(EVSE.Id)?.SoC >= Settings.MaxSoC;

        #endregion

        #region PresentIdToken(IdToken)

        /// <summary>
        /// Somebody wants to swap batteries (S01).
        /// </summary>
        /// <returns>Whether the old batteries can be inserted now.</returns>
        public async Task<Boolean> PresentIdToken(IdToken IdToken)
        {

            if (!station.IsAccepted || Current is not null)
                return false;

            var idTokenInfo = await station.Authorization.Authorize(IdToken);

            // S03.FR.05: without any battery there is nothing to swap.
            return idTokenInfo?.Status == AuthorizationStatus.Accepted &&
                   Begin(null, IdToken) is null;

        }

        #endregion

        #region (internal) Begin(RequestId, IdToken)

        /// <summary>
        /// Somebody may swap batteries.
        /// </summary>
        /// <param name="RequestId">The number the CSMS gave this swap, or null (S02.FR.02).</param>
        /// <param name="IdToken">Who.</param>
        /// <returns>Why not, or null.</returns>
        internal StatusInfo? Begin(Int32?   RequestId,
                                   IdToken  IdToken)
        {

            lock (gate)
            {

                if (current is not null)
                    return new StatusInfo("Unspecified",         "Another battery swap is under way.");

                // S02.FR.04
                if (Eligible.Count < BatteriesPerSwap)
                    return new StatusInfo("NoBatteryAvailable",  $"{Eligible.Count} of {BatteriesPerSwap} batteries can be had.");

                current = new BatterySwap(RequestId ?? ++lastRequestId, IdToken, []);

                // S01.FR.02, S02.FR.05
                WaitFor(current, Settings.InTimeout);

            }

            return null;

        }

        #endregion

        #region PutIn(EVSEId, Battery)

        /// <summary>
        /// The operator puts a battery into a slot. This is no swap.
        /// </summary>
        public async Task<Boolean> PutIn(EVSE_Id  EVSEId,
                                         Battery  Battery)
        {

            if (!IsFree(EVSEId))
                return false;

            await Connect(EVSEId, Battery);

            return true;

        }

        #endregion

        #region Insert(Batteries)

        /// <summary>
        /// Whoever is authorized inserts the old batteries, all of them (S03.FR.01).
        /// </summary>
        /// <returns>Whether they were taken: nobody may insert anything without an authorization, too few or too many batteries, or one where there is one already.</returns>
        public async Task<Boolean> Insert(params (EVSE_Id EVSEId, Battery Battery)[] Batteries)
        {

            BatterySwap swap;

            lock (gate)
            {

                if (current is null || current.Offered.Count > 0                    ||
                    Batteries.Length != BatteriesPerSwap                            ||
                    Batteries.Select(one => one.EVSEId).Distinct().Count() != Batteries.Length ||
                   !Batteries.All(one => IsFree(one.EVSEId)))
                {
                    return false;
                }

                // Nobody gets back what was just inserted. Where the operator took a battery
                // meanwhile, there may be too few of them now.
                swap     = current with { Offered = [.. Eligible.Take(BatteriesPerSwap)] };

                if (swap.Offered.Count < BatteriesPerSwap)
                    return false;

                current  = swap;

                timer?.Dispose();
                timer    = null;

            }

            Note(BatterySwapEvent.BatteryIn, swap, Batteries.Select(one => DataOf(one.EVSEId, one.Battery)));
            await news.Tell();

            foreach (var (evseId, battery) in Batteries)
                await Connect(evseId, battery);

            // S03.FR.06
            lock (gate)
                if (ReferenceEquals(current, swap))
                    WaitFor(swap, Settings.OutTimeout);

            return true;

        }

        #endregion

        #region TakeOut(EVSEIds) / Remove(EVSEId)

        /// <summary>
        /// Whoever has inserted the old batteries takes the new ones, all of them (S03.FR.03).
        /// </summary>
        /// <returns>The batteries, or null where these are not the ones that are offered.</returns>
        public async Task<IReadOnlyList<Battery>?> TakeOut(params EVSE_Id[] EVSEIds)
        {

            BatterySwap  swap;
            Battery[]    taken;

            lock (gate)
            {

                if (current is null || current.Offered.Count == 0 || !current.Offered.ToHashSet().SetEquals(EVSEIds))
                    return null;

                swap     = current;
                current  = null;
                taken    = [.. swap.Offered.Select(evseId => batteries[evseId])];

                timer?.Dispose();
                timer    = null;

            }

            Note(BatterySwapEvent.BatteryOut, swap, swap.Offered.Zip(taken, DataOf));
            await news.Tell();

            foreach (var evseId in swap.Offered)
                await Disconnect(evseId);

            return taken;

        }

        /// <summary>
        /// The operator takes a battery out of a slot. This is no swap.
        /// </summary>
        /// <returns>The battery, or null where there is none, or somebody was promised it.</returns>
        public async Task<Battery?> Remove(EVSE_Id EVSEId)
        {

            Battery? battery;

            lock (gate)
                if (current?.Offered.Contains(EVSEId) == true || !batteries.TryGetValue(EVSEId, out battery))
                    return null;

            await Disconnect(EVSEId);

            return battery;

        }

        #endregion


        #region (private) IsFree(EVSEId) / Connect(EVSEId, Battery) / Disconnect(EVSEId)

        private Boolean IsFree(EVSE_Id EVSEId)

            => station.TryGetEVSE(EVSEId, out var evse) &&
              !evse.IsEVConnected                       &&
               station.Availability.MayBeUsed(evse)     &&
               station.ReservationOf(EVSEId) is null    &&
               BatteryIn(EVSEId)             is null;

        /// <summary>
        /// Charge a battery (S04.FR.01).
        /// </summary>
        private async Task Connect(EVSE_Id  EVSEId,
                                   Battery  Battery)
        {

            if (!station.TryGetEVSE(EVSEId, out var evse))
                return;

            lock (gate)
                batteries[EVSEId] = Battery;

            // A transaction starts with the battery, and not before.
            station.Transactions.Authorize(evse, ChargingToken);

            await station.Simulator.PlugInCable     (EVSEId);
            await station.Simulator.SetStateOfCharge(EVSEId, PercentageByte.Parse(Battery.SoC));
            await station.Simulator.EVReadyToCharge (EVSEId);

        }

        /// <summary>
        /// A battery is gone (S04.FR.07).
        /// </summary>
        private async Task Disconnect(EVSE_Id EVSEId)
        {

            lock (gate)
                batteries.Remove(EVSEId);

            await station.Simulator.UnplugCable(EVSEId);

        }

        /// <summary>
        /// Who charges the batteries (S04.FR.02, S04.FR.03).
        /// </summary>
        private IdToken ChargingToken

            => Settings.IdToken is String idToken
                   ? new IdToken(idToken, IdTokenType.Central)
                   : new IdToken("",      IdTokenType.NoAuthorization);

        #endregion

        #region (internal) StateOfChargeChanged(EVSE) / CheckAll() / WillBoot()

        /// <summary>
        /// A battery is fuller than before, or has given something back.
        /// </summary>
        internal void StateOfChargeChanged(ChargingStationEVSE EVSE)
        {
            lock (gate)
                if (EVSE.StateOfCharge?.Value is Byte soc && batteries.TryGetValue(EVSE.Id, out var battery))
                    batteries[EVSE.Id] = battery with { SoC = soc };
        }

        /// <summary>
        /// Another state of charge is the maximum.
        /// </summary>
        private async Task CheckAll()
        {
            foreach (var evse in station.EVSEs)
            {
                station.Transactions.HardwareChanged(evse, HardwareEvents.StateOfChargeChanged);
                await station.Transactions.Send(evse);
            }
        }

        /// <summary>
        /// The station boots, and all batteries are charged by new transactions afterwards (S04.FR.11).
        /// </summary>
        internal void WillBoot()
        {

            lock (gate)
                GiveUp();

            foreach (var evse in station.EVSEs)
                if (BatteryIn(evse.Id) is not null)
                    station.Transactions.BeginsAnew(evse, ChargingToken);

        }

        #endregion

        #region (private) WaitFor(Swap, Time) / IsTooLate(Swap)

        private void WaitFor(BatterySwap  Swap,
                             TimeSpan     Time)
        {

            timer?.Dispose();

            timer = isDisposed
                        ? null
                        : station.Clock.CreateTimer(
                              _ => InTheBackground(() => IsTooLate(Swap)),
                              null,
                              Time,
                              Timeout.InfiniteTimeSpan
                          );

        }

        /// <summary>
        /// Nobody has inserted the old batteries, or taken the new ones: the swap is over.
        /// </summary>
        private async Task IsTooLate(BatterySwap Swap)
        {

            lock (gate)
            {

                if (!ReferenceEquals(current, Swap))
                    return;

                GiveUp();

            }

            await news.Tell();

        }

        /// <summary>
        /// There is no swap any more. The CSMS would wait for the end of what it knows to have
        /// begun (S03.FR.06).
        /// </summary>
        private void GiveUp()
        {

            if (current is { Offered.Count: > 0 } swap)
                Note(BatterySwapEvent.BatteryOutTimeout, swap, swap.Offered.Select(evseId => DataOf(evseId, batteries[evseId])));

            current  = null;

            timer?.Dispose();
            timer    = null;

        }

        #endregion

        #region (private) Note(Event, Swap, Batteries) / DataOf(EVSEId, Battery) / (internal) Tell()

        private void Note(BatterySwapEvent          Event,
                          BatterySwap               Swap,
                          IEnumerable<BatteryData>  Batteries)
        {

            var data = Batteries.ToArray();

            news.Add(async () => (await station.SendBatterySwap(
                                            Swap.RequestId,
                                            Event,
                                            Swap.IdToken,
                                            data
                                        )).Result);

        }

        private static BatteryData DataOf(EVSE_Id  EVSEId,
                                          Battery  Battery)

            => new (
                   EVSEId,
                   Battery.SerialNumber,
                   Percentage.Parse(Battery.SoC),
                   Percentage.Parse(Battery.SoH),
                   Battery.ProductionDate,
                   Battery.VendorInfo
               );

        /// <summary>
        /// The CSMS can be told again.
        /// </summary>
        internal Task Tell()
            => news.Tell();

        #endregion

        #region (private) InTheBackground(What)

        private void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           if (!isDisposed)
                               await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, $"Charging station '{station.Id}': its battery swaps");
                       }
                   });

        #endregion

        #region Dispose()

        /// <summary>
        /// Wait for nobody any more.
        /// </summary>
        public void Dispose()
        {
            lock (gate)
            {
                isDisposed = true;
                timer?.Dispose();
                timer = null;
            }
        }

        #endregion

    }

}
