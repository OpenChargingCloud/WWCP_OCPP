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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// The clock-aligned meter values (OCPP 1.6, 3.16.2).
    /// </summary>
    /// <remarks>
    /// There is no main energy meter, so that nothing is ever said about connector 0.
    /// </remarks>
    public sealed partial class ChargePointTransactions
    {

        #region Data

        private readonly AlignedTimer  intervals;

        #endregion

        #region (private) ClockAlignedDataInterval

        private TimeSpan ClockAlignedDataInterval

            => TimeSpan.FromSeconds(Math.Min(NumberOf(ConfigurationKey.Keys.ClockAlignedDataInterval, 0), Int32.MaxValue));

        #endregion


        #region (internal) WaitForTheClock()

        /// <summary>
        /// Wait for the next interval to begin, as it is configured now.
        /// </summary>
        internal void WaitForTheClock()
            => intervals.Restart();

        #endregion

        #region (private) AnIntervalBegins(Timestamp)

        /// <summary>
        /// Tell the central system what every energy meter says, and note it down for the end of the
        /// transactions. What is said about no transaction is not worth being kept for later while
        /// nobody listens.
        /// </summary>
        private void AnIntervalBegins(DateTimeOffset Timestamp)
        {

            var isAskedFor  = HasEnergy(ConfigurationKey.Keys.MeterValuesAlignedData, false);
            var isCollected = HasEnergy(ConfigurationKey.Keys.StopTxnAlignedData,     false);

            if (!isAskedFor && !isCollected)
                return;

            var idle        = new List<(Connector_Id Id, MeterValue Value)>();

            foreach (var connector in chargePoint.Connectors.OrderBy(connector => connector.Id))
            {

                var at = At(connector);

                Do(at, () => {

                    var value = EnergyOf(Timestamp, MeterReadingOf(connector), ReadingContexts.SampleClock);

                    if (at.Transaction is not ATransaction transaction)
                    {

                        if (isAskedFor)
                            idle.Add((connector.Id, value));

                        return;

                    }

                    if (isCollected)
                        transaction.Samples.Add(value);

                    if (isAskedFor)
                        Keep(
                            at,
                            transaction,
                            meterValues,
                            new MeterValuesRequest(
                                Destination:    SourceRouting.To(NetworkingNode_Id.CentralSystem),
                                ConnectorId:    connector.Id,
                                MeterValues:    [ value ],
                                TransactionId:  transaction.Id
                            ).ToJSON(),
                            QueuedMessageClass.Evidence
                        );

                });

                _ = Task.Run(() => Send(at));

            }

            if (idle.Count > 0 && chargePoint.IsAccepted && chargePoint.Connectivity.IsOnline)
                _ = Task.Run(async () => {
                        try
                        {
                            foreach (var (id, value) in idle)
                                await chargePoint.SendMeterValues(
                                          ConnectorId:    id,
                                          MeterValues:    [ value ],
                                          TransactionId:  null
                                      );
                        }
                        catch (Exception e)
                        {
                            DebugX.LogException(e, $"Charge point '{chargePoint.Id}': sending its clock-aligned meter values");
                        }
                    });

        }

        #endregion

    }

}
