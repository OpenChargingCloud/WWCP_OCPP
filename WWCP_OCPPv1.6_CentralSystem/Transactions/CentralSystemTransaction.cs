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

using System.Globalization;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.CP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// A transaction as a central system knows it.
    /// </summary>
    public sealed class CentralSystemTransaction
    {

        #region Properties

        /// <summary>
        /// The charge point of the transaction.
        /// </summary>
        public NetworkingNode_Id  ChargePointId    { get; }

        /// <summary>
        /// The transaction identification, given by the central system.
        /// </summary>
        public Transaction_Id     Id               { get; }

        /// <summary>
        /// When it began, or null when the central system was never told of its start.
        /// </summary>
        public DateTimeOffset?    StartedAt        { get; private set; }

        /// <summary>
        /// The connector, or null when the central system was never told of the start.
        /// </summary>
        public Connector_Id?      ConnectorId      { get; private set; }

        /// <summary>
        /// Who began it, or null when the central system was never told of the start.
        /// </summary>
        public IdToken?           IdTag            { get; private set; }

        /// <summary>
        /// The reservation the transaction made use of, if any.
        /// </summary>
        public Reservation_Id?    ReservationId    { get; private set; }

        /// <summary>
        /// The meter reading at the start in Wh.
        /// </summary>
        public Decimal?           MeterStart       { get; private set; }

        /// <summary>
        /// The last known meter reading in Wh.
        /// </summary>
        public Decimal?           MeterReading     { get; private set; }

        /// <summary>
        /// When it ended, or null while it is ongoing.
        /// </summary>
        public DateTimeOffset?    EndedAt          { get; private set; }

        /// <summary>
        /// Why it ended. A charge point that does not say so means Local (4.10).
        /// </summary>
        public Reasons?           Reason           { get; private set; }

        /// <summary>
        /// Who ended it, or null when nobody presented an identification tag for it.
        /// </summary>
        public IdToken?           StoppedBy        { get; private set; }

        /// <summary>
        /// Whether the transaction has not ended yet.
        /// </summary>
        public Boolean            IsOngoing
            => !EndedAt.HasValue;

        #endregion

        #region Constructor(s)

        internal CentralSystemTransaction(NetworkingNode_Id  ChargePointId,
                                          Transaction_Id     Id)
        {
            this.ChargePointId  = ChargePointId;
            this.Id             = Id;
        }

        #endregion


        #region (internal) Is(Start) / Began(Start) / Measured(MeterValues) / Ended(Stop)

        /// <summary>
        /// Whether this is the transaction of the given request, which was sent once more
        /// because its answer was lost.
        /// </summary>
        internal Boolean Is(StartTransactionRequest Start)

            => ConnectorId == Start.ConnectorId    &&
               IdTag       == Start.IdTag          &&
               StartedAt   == Start.StartTimestamp &&
               MeterStart  == Start.MeterStart.Value;


        internal void Began(StartTransactionRequest Start)
        {
            StartedAt      = Start.StartTimestamp;
            ConnectorId    = Start.ConnectorId;
            IdTag          = Start.IdTag;
            ReservationId  = Start.ReservationId;
            MeterStart     = Start.MeterStart.Value;
            MeterReading ??= MeterStart;
        }


        internal void Measured(IEnumerable<MeterValue> MeterValues)
        {
            // Those that come late do not say how it is now: the end has said that.
            if (IsOngoing)
                MeterReading = EnergyOf(MeterValues) ?? MeterReading;
        }


        internal void Ended(StopTransactionRequest Stop)
        {

            // The answer was lost, and the end was sent once more.
            if (!IsOngoing)
                return;

            EndedAt        = Stop.StopTimestamp;
            Reason         = Stop.Reason ?? Reasons.Local;
            StoppedBy      = Stop.IdTag;
            MeterReading   = Stop.MeterStop.Value;

        }

        #endregion

        #region (private, static) EnergyOf(MeterValues)

        /// <summary>
        /// The last meter reading in Wh: the sum of all phases, at the outlet.
        /// </summary>
        private static Decimal? EnergyOf(IEnumerable<MeterValue> MeterValues)
        {

            foreach (var meterValue in MeterValues.OrderByDescending(meterValue => meterValue.Timestamp))
                foreach (var sample in meterValue.SampledValues)
                    if (sample.Measurand == Measurands.EnergyActiveImportRegister &&
                        sample.Location  == Locations.Outlet                      &&
                        sample.Format    == ValueFormats.Raw                      &&
                        sample.Phase     is null                                  &&
                        Decimal.TryParse(sample.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
                    {
                        return sample.Unit == UnitsOfMeasure.kWh
                                   ? value * 1000
                                   : value;
                    }

            return null;

        }

        #endregion


        #region (override) ToString()

        public override String ToString()

            => $"{Id} at {ChargePointId}: {(IsOngoing ? "ongoing" : $"ended because of {Reason}")}";

        #endregion

    }

}
