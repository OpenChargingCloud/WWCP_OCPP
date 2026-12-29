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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The swapping of batteries (S01 - S04).
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region Properties

        /// <summary>
        /// The swapping of batteries, or null where this is no battery swap station.
        /// </summary>
        public ChargingStationBatterySwap?  BatterySwap    { get; private set; }

        #endregion


        #region SwapsBatteries(...)

        /// <summary>
        /// This is a battery swap station from now on, and each of its EVSEs a slot for a battery.
        /// To be called before the station boots.
        /// </summary>
        /// <param name="TargetSoC">The state of charge in percent a battery needs before somebody may have it.</param>
        /// <param name="MaxSoC">The state of charge in percent up to which a battery is charged.</param>
        /// <param name="InTimeout">The time for inserting the old batteries, one minute by default.</param>
        /// <param name="OutTimeout">The time for taking the new batteries, one minute by default.</param>
        /// <param name="IdToken">The token of the transactions that charge the batteries, or null for none.</param>
        /// <param name="BatteriesPerSwap">The number of batteries of an EV.</param>
        public ChargingStationBatterySwap SwapsBatteries(Byte       TargetSoC          = 80,
                                                         Byte       MaxSoC             = 90,
                                                         TimeSpan?  InTimeout          = null,
                                                         TimeSpan?  OutTimeout         = null,
                                                         String?    IdToken            = null,
                                                         Int32      BatteriesPerSwap   = 1)
        {

            if (BatterySwap is not null)
                throw new InvalidOperationException("This is a battery swap station already!");

            var batterySwap = new ChargingStationBatterySwap(
                                  this,
                                  TargetSoC,
                                  MaxSoC,
                                  InTimeout  ?? TimeSpan.FromMinutes(1),
                                  OutTimeout ?? TimeSpan.FromMinutes(1),
                                  IdToken,
                                  BatteriesPerSwap
                              );

            BatterySwap = batterySwap;

            Transactions.Settings.OnlyEVConnected();

            AddComponent(batterySwap.Settings);

            foreach (var evse in EVSEs)
                evse.AddComponent(new BatteryCartridge(evse.Id, () => batterySwap.BatteryIn(evse.Id)));

            // S04.FR.04: the CSMS sees how full the batteries are, unless the owner says something else.
            if (!GetComponentConfigs(nameof(SampledDataCtrlr)).Any())
                AddComponent(new SampledDataCtrlr(
                                 TxStartedMeasurands:  [ Measurand.Energy_Active_Import_Register ],
                                 TxUpdatedMeasurands:  [ Measurand.Energy_Active_Import_Register, Measurand.SoC ],
                                 TxEndedMeasurands:    [ Measurand.Energy_Active_Import_Register ],
                                 TxUpdatedInterval:    TimeSpan.FromMinutes(1),
                                 TxEndedInterval:      TimeSpan.Zero
                             ));

            return batterySwap;

        }

        #endregion

        #region (private) WireBatterySwap()

        private void WireBatterySwap()
        {

            #region OnRequestBatterySwap

            OCPP.IN.OnRequestBatterySwap += (timestamp,
                                             sender,
                                             connection,
                                             request,
                                             ct) => {

                if (BatterySwap is null)
                    return Task.FromResult(
                               new RequestBatterySwapResponse(
                                   request,
                                   GenericStatus.Rejected,
                                   Result:  Result.FromErrorResponse(
                                                ResultCode.NotSupported,
                                                "This is no battery swap station!"
                                            )
                               )
                           );

                // S02.FR.01, S02.FR.04
                var reason = BatterySwap.Begin(request.RequestBatterySwapRequestId, request.IdToken);

                return Task.FromResult(
                           new RequestBatterySwapResponse(
                               request,
                               reason is null
                                   ? GenericStatus.Accepted
                                   : GenericStatus.Rejected,
                               reason
                           )
                       );

            };

            #endregion

        }

        #endregion

    }

}
