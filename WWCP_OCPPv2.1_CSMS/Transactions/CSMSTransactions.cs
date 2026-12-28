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

using System.Diagnostics.CodeAnalysis;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv2_1.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The transactions a CSMS was told of.
    /// </summary>
    /// <remarks>
    /// A CSMS cannot refuse a transaction: also what does not fit together is noted down as it
    /// comes, and can be asked for. An end without a start, say, has no StartedAt.
    /// </remarks>
    public sealed class CSMSTransactions
    {

        #region Data

        private readonly Dictionary<(NetworkingNode_Id, Transaction_Id), CSMSTransaction>  transactions  = [];
        private readonly Queue<CSMSTransaction>                                            ended         = [];

        #endregion

        #region Properties

        /// <summary>
        /// How many of the transactions that have ended are remembered.
        /// </summary>
        public Int32                         MaxEnded    { get; set; } = 1000;

        /// <summary>
        /// All transactions, also those that have ended.
        /// </summary>
        public IEnumerable<CSMSTransaction>  All
        {
            get
            {
                lock (transactions)
                    return [.. transactions.Values];
            }
        }

        /// <summary>
        /// The transactions that have not ended yet.
        /// </summary>
        public IEnumerable<CSMSTransaction>  Ongoing
            => All.Where(transaction => transaction.IsOngoing);

        #endregion


        #region TryGet(ChargingStationId, TransactionId, out Transaction)

        /// <summary>
        /// Find a transaction.
        /// </summary>
        public Boolean TryGet(NetworkingNode_Id                         ChargingStationId,
                              Transaction_Id                            TransactionId,
                              [NotNullWhen(true)] out CSMSTransaction?  Transaction)
        {
            lock (transactions)
                return transactions.TryGetValue((ChargingStationId, TransactionId), out Transaction);
        }

        #endregion

        #region (internal) Add(Event)

        /// <summary>
        /// A charging station said something about one of its transactions.
        /// </summary>
        internal CSMSTransaction Add(TransactionEventRequest Event)
        {
            lock (transactions)
            {

                var key = (Event.NetworkPath.Source, Event.TransactionInfo.Id);

                if (!transactions.TryGetValue(key, out var transaction))
                    transactions.Add(
                        key,
                        transaction = new CSMSTransaction(
                                          Event.NetworkPath.Source,
                                          Event.TransactionInfo.Id
                                      )
                    );

                var wasOngoing = transaction.IsOngoing;

                transaction.Add(Event);

                if (wasOngoing && !transaction.IsOngoing)
                {

                    ended.Enqueue(transaction);

                    while (ended.Count > MaxEnded)
                    {
                        var oldest = ended.Dequeue();
                        transactions.Remove((oldest.ChargingStationId, oldest.Id));
                    }

                }

                return transaction;

            }
        }

        #endregion

    }

}
