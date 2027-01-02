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

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// A part of the charging infrastructure: the charging station itself, one of its EVSEs or one
    /// of its connectors (part 2, 2.14).
    /// </summary>
    public class InfrastructureComponent : APhysicalComponentConfig
    {

        internal InfrastructureComponent(String                       Name,
                                         EVSE?                        EVSE,
                                         IEnumerable<VariableConfig>  Variables,
                                         String                       Description)

            : base(Name,
                   null,
                   EVSE,
                   Variables,
                   I18NString.Create(Description),
                   null)

        { }

    }


    /// <summary>
    /// What a station says about itself, its EVSEs and its connectors in its device model: whether
    /// they are there, how they stand, and what they can do (part 2, 2.14).
    /// </summary>
    /// <remarks>
    /// How a connector stands is what a StatusNotification says of it. An EVSE is what its best
    /// connector is, unless one is in use, and the station is what its best EVSE is.
    /// </remarks>
    public sealed class ChargingInfrastructure
    {

        #region Data

        private readonly TestChargingStationNode                                       station;
        private readonly InfrastructureComponent                                       ofTheStation;
        private readonly (ChargingStationEVSE EVSE, InfrastructureComponent Component)[]  ofTheEVSEs;

        private static readonly String[] AvailabilityStates  = [ "Available", "Occupied", "Reserved", "Unavailable", "Faulted" ];

        private static readonly String[] ChargingStateNames  = [ "EVConnected", "Charging", "SuspendedEV", "SuspendedEVSE", "Idle" ];

        #endregion

        #region Constructor(s)

        internal ChargingInfrastructure(TestChargingStationNode ChargingStation)
        {

            this.station       = ChargingStation;

            this.ofTheStation  = new InfrastructureComponent(
                                     "ChargingStation",
                                     null,
                                     [
                                         Available(),
                                         AvailabilityState(() => StatusOf(station.EVSEs.Select(StatusOf))),
                                         Problem          (() => station.EVSEs.Any(HasAProblem)),
                                         SupplyPhases     (() => PhasesOf(station)),
                                         Variable("ActiveTransactionId",
                                                  DataTypes.String,
                                                  () => String.Join(",", station.EVSEs.Where (evse => evse.IsCharging && evse.TransactionId.HasValue).
                                                                                       Select(evse => evse.TransactionId!.Value.ToString())),
                                                  "The transactions under way.",
                                                  Monitored: true)
                                     ],
                                     "The entire charging station as a logical entity."
                                 );

            this.ofTheEVSEs    = [.. station.EVSEs.Select(OfTheEVSE).SelectMany(components => components) ];

        }

        #endregion


        #region (internal) AddComponents() / RemoveComponents()

        internal void AddComponents()
        {

            if (!station.GetComponentConfigs(ofTheStation.Name).Any())
                station.AddComponent(ofTheStation);

            foreach (var (evse, component) in ofTheEVSEs)
                evse.AddComponent(component);

        }

        internal void RemoveComponents()
        {

            if (station.GetComponentConfigs(ofTheStation.Name).Contains(ofTheStation))
                station.RemoveComponent(ofTheStation.Name);

            foreach (var (evse, component) in ofTheEVSEs)
                if (evse.ComponentConfigs.Contains(component))
                    evse.ComponentConfigs.TryRemove(component.Name, component.Instance, component.EVSE, out _);

        }

        #endregion


        #region (private) OfTheEVSE(EVSE)

        private IEnumerable<(ChargingStationEVSE EVSE, InfrastructureComponent Component)> OfTheEVSE(ChargingStationEVSE EVSE)
        {

            yield return (EVSE,
                          new InfrastructureComponent(
                              "EVSE",
                              new EVSE(EVSE.Id),
                              [
                                  Available(),
                                  AvailabilityState(() => StatusOf(EVSE)),
                                  Problem          (() => HasAProblem(EVSE)),
                                  SupplyPhases     (() => PhasesOf(EVSE)),

                                  // The power of the moment is known where the simulator was told, and the most there
                                  // can be always (part 2, 2.14.8).
                                  new VariableConfig(
                                      Name:             "Power",
                                      ValueGetter:      () => EVSE.Power?.Value.ToString(CultureInfo.InvariantCulture),
                                      Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadOnly),
                                      Characteristics:  new VariableCharacteristics(
                                                            Unit:      UnitsOfMeasure.Watts(),
                                                            DataType:  DataTypes.Decimal,
                                                            MaxLimit:  MaxPowerOf(EVSE),
                                                            SupportsMonitoring:  true
                                                        ),
                                      Description:      I18NString.Create("The power this EVSE provides, and the most it can provide.")
                                  ),

                                  Variable("AllowReset",
                                           DataTypes.Boolean,
                                           () => station.Simulator.BootAfterReset && station.Simulator.CanResetAnEVSE ? "true" : "false",
                                           "Whether this EVSE can be reset individually."),

                                  Variable("ChargingState",
                                           DataTypes.OptionList,
                                           () => station.Transactions.ChargingStateOf(EVSE).ToString(),
                                           "The charging state of the transaction under way.",
                                           ChargingStateNames,
                                           Monitored: true),

                                  Variable("ActiveTransactionId",
                                           DataTypes.String,
                                           () => EVSE.IsCharging ? EVSE.TransactionId?.ToString() ?? "" : "",
                                           "The transaction under way, or nothing.",
                                           Monitored: true)
                              ],
                              "The Electric Vehicle Supply Equipment, i.e. a part of the charging station that delivers energy to one EV at a time."
                          ));

            foreach (var connector in EVSE.Connectors.OrderBy(connector => connector.Id))
                yield return (EVSE,
                              new InfrastructureComponent(
                                  "Connector",
                                  new EVSE(EVSE.Id, connector.Id),
                                  [
                                      Available(),
                                      AvailabilityState(() => station.StatusOf(EVSE, connector)),
                                      Problem          (() => station.StatusOf(EVSE, connector) == ConnectorStatus.Faulted),
                                      SupplyPhases     (() => EVSE.SupplyPhases ?? PhasesOf(connector.ConnectorType)),
                                      Variable("ConnectorType",
                                               DataTypes.String,
                                               () => connector.ConnectorType.ToString(),
                                               "The type of the connector.")
                                  ],
                                  "A means to connect an EV to a charging station."
                              ));

        }

        #endregion

        #region (private) StatusOf(EVSE) / StatusOf(Statuses)

        private ConnectorStatus StatusOf(ChargingStationEVSE EVSE)
        {

            // One EV at a time: what is in use is so for all of the EVSE.
            var used = EVSE.Connectors.FirstOrDefault(connector => connector.IsPluggedIn);

            return used is not null
                       ? station.StatusOf(EVSE, used)
                       : StatusOf(EVSE.Connectors.Select(connector => station.StatusOf(EVSE, connector)));

        }

        /// <summary>
        /// The best of the given ones.
        /// </summary>
        private static ConnectorStatus StatusOf(IEnumerable<ConnectorStatus> Statuses)
        {

            var statuses = Statuses.ToArray();

            foreach (var status in new[] { ConnectorStatus.Available, ConnectorStatus.Reserved, ConnectorStatus.Occupied, ConnectorStatus.Unavailable, ConnectorStatus.Faulted })
                if (statuses.Contains(status))
                    return status;

            return ConnectorStatus.Unavailable;

        }

        #endregion

        #region (private static) PhasesOf(...) / MaxPowerOf(EVSE)

        /// <summary>
        /// 0 means direct current (part 2, 2.14.6).
        /// </summary>
        private static Byte PhasesOf(ConnectorType ConnectorType)
        {

            if (ConnectorType == ConnectorType.cCCS1    || ConnectorType == ConnectorType.cCCS2 ||
                ConnectorType == ConnectorType.cChaoJi  || ConnectorType == ConnectorType.cG105 ||
                ConnectorType == ConnectorType.cGBT_DC  || ConnectorType == ConnectorType.cMCS  ||
                ConnectorType == ConnectorType.cNACS    || ConnectorType == ConnectorType.cTesla ||
                ConnectorType == ConnectorType.cUltraChaoJi || ConnectorType == ConnectorType.Pan)
            {
                return 0;
            }

            return ConnectorType == ConnectorType.cType1          || ConnectorType == ConnectorType.s309_1P_16A    ||
                   ConnectorType == ConnectorType.s309_1P_32A     || ConnectorType == ConnectorType.sBS1361        ||
                   ConnectorType == ConnectorType.sCEE_7_7        || ConnectorType == ConnectorType.Other1PhMax16A ||
                   ConnectorType == ConnectorType.Other1PhOver16A
                       ? (Byte) 1
                       : (Byte) 3;

        }

        internal static Byte PhasesOf(ChargingStationEVSE EVSE)

            => EVSE.SupplyPhases ??
               EVSE.Connectors.Select        (connector => PhasesOf(connector.ConnectorType)).
                               DefaultIfEmpty((Byte) 3).
                               Max();

        /// <summary>
        /// The station gets alternating current, whatever its EVSEs make of it.
        /// </summary>
        internal static Byte PhasesOf(TestChargingStationNode ChargingStation)

            => ChargingStation.EVSEs.Any() && ChargingStation.EVSEs.All(evse => PhasesOf(evse) == 1)
                   ? (Byte) 1
                   : (Byte) 3;


        internal static Decimal MaxPowerOf(ChargingStationEVSE EVSE)

            => EVSE.MaxPower?.Value ??
               PhasesOf(EVSE) switch {
                   0  => 50000,
                   1  =>  7360,
                   _  => 22080
               };

        #endregion

        #region (private static) Available() / AvailabilityState(...) / SupplyPhases(...) / Variable(...)

        private static VariableConfig Available()

            => Variable("Available",
                        DataTypes.Boolean,
                        () => "true",
                        "Whether the component exists and is locally configured and wired for use.");

        private static VariableConfig AvailabilityState(Func<ConnectorStatus> Status)

            => Variable("AvailabilityState",
                        DataTypes.OptionList,
                        () => Status().ToString(),
                        "The current availability state.",
                        AvailabilityStates,
                        Monitored: true);

        private Boolean HasAProblem(ChargingStationEVSE EVSE)

            => EVSE.Connectors.Any(connector => station.StatusOf(EVSE, connector) == ConnectorStatus.Faulted);

        private static VariableConfig Problem(Func<Boolean> HasAProblem)

            => Variable("Problem",
                        DataTypes.Boolean,
                        () => HasAProblem() ? "true" : "false",
                        "Whether there is a fault.",
                        Monitored: true);

        private static VariableConfig SupplyPhases(Func<Byte> Phases)

            => Variable("SupplyPhases",
                        DataTypes.Integer,
                        () => Phases().ToString(CultureInfo.InvariantCulture),
                        "The number of alternating current phases: 1 or 3, or 0 for direct current.");

        private static VariableConfig Variable(String                Name,
                                               DataTypes             DataType,
                                               Func<String?>         Value,
                                               String                Description,
                                               IEnumerable<String>?  ValuesList   = null,
                                               Boolean               Monitored    = false)

            => new (
                   Name:             Name,
                   ValueGetter:      Value,
                   Attributes:       new VariableAttribute(Mutability: MutabilityTypes.ReadOnly),
                   Characteristics:  new VariableCharacteristics(
                                         DataType:            DataType,
                                         ValuesList:          ValuesList,
                                         SupportsMonitoring:  Monitored
                                     ),
                   Description:      I18NString.Create(Description)
               );

        #endregion

    }

}
