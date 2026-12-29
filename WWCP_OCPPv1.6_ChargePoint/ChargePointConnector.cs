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

using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.SMTP;

using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// A Charge Point connector.
    /// </summary>
    public class ChargePointConnector
    {

        public Connector_Id      Id                       { get; }

        public Availabilities    Availability             { get; set; }

        //IEnumerable<StatusSchedule>       StatusSchedule      


        //public IEnumerable<PlugTypes>  PlugTypes               { get; }
        public Watt              MaxPower                 { get; }
        public WattHour?         MaxCapacity              { get; }
        public IEnergyMeter?     EnergyMeter              { get; }


        public Boolean           IsReserved               { get; set; }

        public Boolean           IsCharging               { get; set; }

        public IdToken           IdToken                  { get; set; }

        public IdTagInfo         IdTagInfo                { get; set; }

        public Transaction_Id    TransactionId            { get; set; }

        public ChargingProfile?  ChargingProfile          { get; set; }


        public DateTimeOffset    StartTimestamp           { get; set; }

        public UInt64            MeterStartValue          { get; set; }

        public String?           SignedStartMeterValue    { get; set; }


        public DateTimeOffset    StopTimestamp            { get; set; }

        public UInt64            MeterStopValue           { get; set; }

        public String?           SignedStopMeterValue     { get; set; }


        // What the ChargePointSimulator says of the hardware.

        /// <summary>
        /// Whether there is a vehicle in the parking bay.
        /// </summary>
        public Boolean                 IsParkingBayOccupied    { get; internal set; }

        /// <summary>
        /// Whether there is a cable in this connector.
        /// </summary>
        public Boolean                 IsPluggedIn             { get; internal set; }

        /// <summary>
        /// Whether an EV is connected. The cable may be in the connector without it.
        /// </summary>
        public Boolean                 IsEVConnected           { get; internal set; }

        /// <summary>
        /// Whether the EV is ready to charge.
        /// </summary>
        public Boolean                 IsEVReady               { get; internal set; }

        /// <summary>
        /// Whether the EV takes no energy for now.
        /// </summary>
        public Boolean                 IsEVSuspended           { get; internal set; }

        /// <summary>
        /// Whether the charge point offers no energy here for now.
        /// </summary>
        public Boolean                 IsEVSESuspended         { get; internal set; }

        /// <summary>
        /// What the energy meter shows, or null while nobody said so.
        /// </summary>
        public WattHour?               MeterReading            { get; internal set; }

        /// <summary>
        /// What is wrong with this connector, or null when nothing is.
        /// </summary>
        public ChargePointErrorCodes?  Fault                   { get; internal set; }

        /// <summary>
        /// The most power the charging profiles allow now, or null where there are none.
        /// </summary>
        public Watt?                   AllowedPower            { get; internal set; }

        /// <summary>
        /// The number of phases the charging profiles allow now, or null where there are none.
        /// </summary>
        public Byte?                   AllowedPhases           { get; internal set; }

        /// <summary>
        /// Who was presented here and accepted by the central system, and has not left since.
        /// </summary>
        public IdToken?                AuthorizedIdTag         { get; internal set; }


        /// <summary>
        /// Whether this connector is a socket that locks the plug of a cable.
        /// </summary>
        public Boolean                 HasLock                 { get; }

        /// <summary>
        /// Whether the plug is locked.
        /// </summary>
        public Boolean                 IsLocked                { get; internal set; }

        /// <summary>
        /// Whether the lock does not move, whatever it is told: the simulator says so.
        /// </summary>
        public Boolean                 IsLockJammed            { get; internal set; }


        public ChargePointConnector(Connector_Id    Id,
                                    Availabilities  Availability,

                                    Watt            MaxPower,
                                    WattHour?       MaxCapacity   = null,
                                    IEnergyMeter?   EnergyMeter   = null,
                                    Boolean         HasLock       = false)
        {

            this.Id            = Id;
            this.Availability  = Availability;

            this.MaxPower      = MaxPower;
            this.MaxCapacity   = MaxCapacity;
            this.EnergyMeter   = EnergyMeter;
            this.HasLock       = HasLock;

        }

    }

}
