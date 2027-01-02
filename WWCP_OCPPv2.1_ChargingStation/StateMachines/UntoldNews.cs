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

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What the CSMS is to be told as soon as it can be told: one after the other, in the order it
    /// happened. It does not outlive the process.
    /// </summary>
    internal sealed class UntoldNews(TestChargingStationNode ChargingStation)
    {

        #region Data

        private readonly Lock                       gate      = new();
        private readonly Queue<Func<Task<Result>>>  untold    = new();
        private readonly SemaphoreSlim              telling   = new (1, 1);

        #endregion


        #region Add(Send)

        /// <summary>
        /// Keep a message.
        /// </summary>
        /// <param name="Send">Sends it, and says what became of it.</param>
        internal void Add(Func<Task<Result>> Send)
        {
            lock (gate)
                untold.Enqueue(Send);
        }

        #endregion

        #region Tell()

        /// <summary>
        /// Send what there is, unless the CSMS cannot be told now.
        /// </summary>
        internal async Task Tell()
        {

            await telling.WaitAsync();

            try
            {

                while (ChargingStation.Connectivity.IsOnline && ChargingStation.IsAccepted)
                {

                    Func<Task<Result>>? next;

                    lock (gate)
                        if (!untold.TryPeek(out next))
                            return;

                    var result = await next();

                    // Whatever the CSMS says to it, it was told.
                    if (result.ResultCode != ResultCode.OK && !ChargingStation.Connectivity.IsOnline)
                        return;

                    lock (gate)
                        untold.Dequeue();

                }

            }
            finally
            {
                telling.Release();
            }

        }

        #endregion

    }

}
