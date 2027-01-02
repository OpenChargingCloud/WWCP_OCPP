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

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// A transaction at a charging station, as far as its CSMS was told of it.
    /// </summary>
    public sealed class CSMSTransaction
    {

        #region Data

        private readonly SortedSet<UInt32>  missing  = [];
        private          UInt32             next;

        private          TransactionCosts?  costs;
        private          Decimal?           meterOfTheCosts;

        #endregion

        #region Properties

        /// <summary>
        /// The charging station.
        /// </summary>
        public NetworkingNode_Id        ChargingStationId    { get; }

        /// <summary>
        /// The transaction. Another charging station may use the same identification.
        /// </summary>
        public Transaction_Id           Id                   { get; }

        /// <summary>
        /// When it started, or null as long as nobody said so.
        /// </summary>
        public DateTimeOffset?          StartedAt            { get; private set; }

        /// <summary>
        /// When it ended, or null as long as nobody said so.
        /// </summary>
        public DateTimeOffset?          EndedAt              { get; private set; }

        /// <summary>
        /// Why it ended. A station that does not say so means "Local" (part 2, TransactionType).
        /// </summary>
        public StopTransactionReason?   StoppedReason        { get; private set; }

        /// <summary>
        /// Whether it is still under way, as far as anybody said.
        /// </summary>
        public Boolean                  IsOngoing
            => !EndedAt.HasValue;

        /// <summary>
        /// The charging state.
        /// </summary>
        public ChargingStates?          ChargingState        { get; private set; }

        /// <summary>
        /// The EVSE, and its connector.
        /// </summary>
        public EVSE?                    EVSE                 { get; private set; }

        /// <summary>
        /// Who was authorized: the first identification token the station named.
        /// </summary>
        public IdToken?                 IdToken              { get; private set; }

        /// <summary>
        /// The remote start it goes back to.
        /// </summary>
        public RemoteStart_Id?          RemoteStartId        { get; private set; }

        /// <summary>
        /// The reservation it used.
        /// </summary>
        public Reservation_Id?          ReservationId        { get; private set; }

        /// <summary>
        /// The energy meter in Wh when the transaction started.
        /// </summary>
        public Decimal?                 MeterStart           { get; private set; }

        /// <summary>
        /// The energy meter in Wh as it was reported last.
        /// </summary>
        public Decimal?                 MeterReading         { get; private set; }

        /// <summary>
        /// What it costs including taxes, so far or in the end: as the station says, or else as this
        /// CSMS has calculated. Null where nobody knows. Zero is for free.
        /// </summary>
        public Decimal?                 TotalCost            { get; private set; }

        /// <summary>
        /// What it costs in detail, as the station said last.
        /// </summary>
        public CostDetails?             CostDetails          { get; private set; }

        /// <summary>
        /// The sequence numbers of the events that were not received: a transaction is complete
        /// once it has ended and nothing is missing (E01.FR.07).
        /// </summary>
        public IEnumerable<UInt32>      MissingEvents
        {
            get
            {
                lock (missing)
                    return [.. missing];
            }
        }

        /// <summary>
        /// Whether everything about this transaction is known.
        /// </summary>
        public Boolean                  IsComplete
        {
            get
            {
                lock (missing)
                    return StartedAt.HasValue && EndedAt.HasValue && missing.Count == 0;
            }
        }

        #endregion

        #region Constructor(s)

        internal CSMSTransaction(NetworkingNode_Id  ChargingStationId,
                                 Transaction_Id     Id)
        {
            this.ChargingStationId  = ChargingStationId;
            this.Id                 = Id;
        }

        #endregion


        #region (internal) Add(Event)

        /// <summary>
        /// The charging station said something about the transaction. Events may come late, in any
        /// order, and more than once.
        /// </summary>
        /// <returns>Whether it is news.</returns>
        internal Boolean Add(TransactionEventRequest Event)
        {
            lock (missing)
            {

                var number  = Event.SequenceNumber;
                var isLast  = number >= next;

                if (isLast)
                {

                    for (var between = next; between < number; between++)
                    {

                        // Nobody would ever send that many: a station that counts anyhow.
                        if (missing.Count >= 10_000)
                            break;

                        missing.Add(between);

                    }

                    next = number + 1;

                }

                else if (!missing.Remove(number))
                    return false;


                var energy  = EnergyOf(Event);

                if (Event.EventType == TransactionEvents.Started)
                {
                    StartedAt      = Event.Timestamp;
                    MeterStart     = energy;
                }

                if (Event.EventType == TransactionEvents.Ended)
                {
                    EndedAt        = Event.Timestamp;
                    StoppedReason  = Event.TransactionInfo.StoppedReason ?? StopTransactionReason.Local;
                }

                IdToken           ??= Event.IdToken;
                RemoteStartId     ??= Event.TransactionInfo.RemoteStartId;
                ReservationId     ??= Event.ReservationId;

                if (isLast)
                {
                    ChargingState  = Event.TransactionInfo.ChargingState ?? ChargingState;
                    EVSE           = Event.EVSE                          ?? EVSE;
                    MeterReading   = energy                              ?? MeterReading;
                }

                else
                {
                    EVSE         ??= Event.EVSE;
                    MeterReading ??= energy;
                }

                return true;

            }
        }

        #endregion

        #region (internal) CalculateCosts(Event, TariffOf, TimeZone)

        /// <summary>
        /// What the transaction costs, now that this event was added.
        /// </summary>
        /// <param name="Event">The event.</param>
        /// <param name="TariffOf">The tariff, where the station does not calculate the costs itself.</param>
        /// <param name="TimeZone">The time zone of the station.</param>
        internal Decimal? CalculateCosts(TransactionEventRequest           Event,
                                         Func<CSMSTransaction, Tariff?>?  TariffOf,
                                         TimeZoneInfo?                     TimeZone)
        {
            lock (missing)
            {

                // I12: the station knows best, unless it says that it does not.
                if (Event.CostDetails is not null && Event.SequenceNumber + 1 == next)
                    CostDetails  = Event.CostDetails;

                if (CostDetails is not null && CostDetails.FailureToCalculate != true)
                    return TotalCost = CostDetails.TotalCost.Total.IncludingTaxes ?? CostDetails.TotalCost.Total.ExcludingTaxes;

                // Nobody can say what a transaction costs whose beginning is not known.
                if (costs is null && StartedAt.HasValue && IsOngoing && TariffOf?.Invoke(this) is Tariff tariff)
                    costs        = new TransactionCosts(tariff, Event.Timestamp, 0, TimeZone);

                if (costs is null)
                    return null;

                // The first meter reading may be late.
                meterOfTheCosts ??= MeterReading;

                costs.Continue(
                    EndedAt ?? Event.Timestamp,
                    MeterReading - meterOfTheCosts ?? 0,
                    ChargingState == ChargingStates.Charging
                );

                var details      = costs.Report(IsTheEnd: !IsOngoing);

                return TotalCost = details?.FailureToCalculate == true
                                       ? null
                                       : details?.TotalCost.Total.IncludingTaxes ?? details?.TotalCost.Total.ExcludingTaxes;

            }
        }

        #endregion

        #region (private, static) EnergyOf(Event)

        /// <summary>
        /// The last meter reading of the event in Wh: the sum of all phases, at the outlet.
        /// </summary>
        private static Decimal? EnergyOf(TransactionEventRequest Event)
        {

            foreach (var meterValue in Event.MeterValues.OrderByDescending(meterValue => meterValue.Timestamp))
                foreach (var sample in meterValue.SampledValues)
                    if ((sample.Measurand           is null || sample.Measurand           == Measurand.Energy_Active_Import_Register) &&
                        (sample.MeasurementLocation is null || sample.MeasurementLocation == MeasurementLocation.Outlet)              &&
                         sample.Phase               is null)
                    {

                        var value = sample.Value * (Decimal) Math.Pow(10, sample.UnitOfMeasure?.Multiplier ?? 0);

                        return sample.UnitOfMeasure?.Unit == UnitOfMeasure.kWh
                                   ? value * 1000
                                   : value;

                    }

            return null;

        }

        #endregion


        #region (override) ToString()

        public override String ToString()

            => $"{Id} at {ChargingStationId}: {(IsOngoing ? "ongoing" : $"ended because of {StoppedReason}")}";

        #endregion

    }

}
