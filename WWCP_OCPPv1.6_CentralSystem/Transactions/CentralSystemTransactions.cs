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
using cloud.charging.open.protocols.OCPPv1_6.CP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// The transactions a central system was told of (4.7, 4.8 and 4.10).
    /// </summary>
    /// <remarks>
    /// A central system cannot refuse a transaction: also what does not fit together is noted
    /// down as it comes, and can be asked for. An end without a start, say, has no StartedAt.
    /// </remarks>
    public sealed class CentralSystemTransactions
    {

        #region Data

        private readonly Dictionary<(NetworkingNode_Id, Transaction_Id), CentralSystemTransaction>  transactions  = [];
        private readonly Queue<CentralSystemTransaction>                                            ended         = [];

        #endregion

        #region Properties

        /// <summary>
        /// How many of the transactions that have ended are remembered.
        /// </summary>
        public Int32                                  MaxEnded    { get; set; } = 1000;

        /// <summary>
        /// All transactions, also those that have ended.
        /// </summary>
        public IEnumerable<CentralSystemTransaction>  All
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
        public IEnumerable<CentralSystemTransaction>  Ongoing
            => All.Where(transaction => transaction.IsOngoing);

        #endregion


        #region TryGet(ChargePointId, TransactionId, out Transaction)

        /// <summary>
        /// Find a transaction.
        /// </summary>
        public Boolean TryGet(NetworkingNode_Id                                  ChargePointId,
                              Transaction_Id                                     TransactionId,
                              [NotNullWhen(true)] out CentralSystemTransaction?  Transaction)
        {
            lock (transactions)
                return transactions.TryGetValue((ChargePointId, TransactionId), out Transaction);
        }

        #endregion


        #region (internal) IdFor(Start)

        /// <summary>
        /// The identification of the transaction a charge point begins: a new one, or the one it
        /// had already been given in an answer that was lost.
        /// </summary>
        internal Transaction_Id IdFor(StartTransactionRequest Start)
        {
            lock (transactions)
            {

                if (transactions.Values.FirstOrDefault(transaction => transaction.ChargePointId == Start.NetworkPath.Source &&
                                                                      transaction.Is(Start)) is CentralSystemTransaction known)
                {
                    return known.Id;
                }

                Transaction_Id id;

                do
                    id = Transaction_Id.NewRandom;
                while (transactions.Values.Any(transaction => transaction.Id == id));

                // At once, so that nobody else gets it.
                Get(Start.NetworkPath.Source, id).Began(Start);

                return id;

            }
        }

        #endregion

        #region (internal) Began(Start, TransactionId) / Measured(MeterValues) / Ended(Stop)

        /// <summary>
        /// A transaction began, and somebody else gave it its identification.
        /// </summary>
        internal void Began(StartTransactionRequest  Start,
                            Transaction_Id           TransactionId)
        {
            lock (transactions)
                Get(Start.NetworkPath.Source, TransactionId).Began(Start);
        }


        /// <summary>
        /// A charge point measured something, in one of its transactions or without one.
        /// </summary>
        internal void Measured(MeterValuesRequest MeterValues)
        {
            lock (transactions)
                if (MeterValues.TransactionId is Transaction_Id id &&
                    transactions.TryGetValue((MeterValues.NetworkPath.Source, id), out var transaction))
                {
                    transaction.Measured(MeterValues.MeterValues);
                }
        }


        /// <summary>
        /// A transaction ended, whether the central system knew it or not.
        /// </summary>
        internal void Ended(StopTransactionRequest Stop)
        {
            lock (transactions)
            {

                var transaction  = Get(Stop.NetworkPath.Source, Stop.TransactionId);
                var wasOngoing   = transaction.IsOngoing;

                transaction.Ended(Stop);

                if (!wasOngoing)
                    return;

                ended.Enqueue(transaction);

                while (ended.Count > MaxEnded)
                {
                    var oldest = ended.Dequeue();
                    transactions.Remove((oldest.ChargePointId, oldest.Id));
                }

            }
        }

        #endregion

        #region (private) Get(ChargePointId, TransactionId)

        private CentralSystemTransaction Get(NetworkingNode_Id  ChargePointId,
                                             Transaction_Id     TransactionId)
        {

            if (!transactions.TryGetValue((ChargePointId, TransactionId), out var transaction))
                transactions.Add(
                    (ChargePointId, TransactionId),
                    transaction = new CentralSystemTransaction(ChargePointId, TransactionId)
                );

            return transaction;

        }

        #endregion

    }

}
