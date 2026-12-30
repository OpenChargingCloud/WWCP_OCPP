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

using System.Collections.Concurrent;
using System.Runtime.CompilerServices;

using org.GraphDefined.Vanaheimr.Hermod.Messaging;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPP.NetworkingNode
{

    /// <summary>
    /// One CALL at a time: "A Charging Station or CSMS SHALL NOT send a CALL message to the
    /// other party unless the CALL message it sent before has been responded to or has timed
    /// out. [...] this rule is per OCPP-J connection" (OCPP 2.1 Edition 2, part 4, 4.1.1; a
    /// SHOULD NOT in OCPP-J 1.6). The same for every version of OCPP.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The CALLs of a connection get their turn in the order they asked for it. Only CALLs
    /// wait: answers and SENDs cross them, as they may.
    /// </para>
    /// <para>
    /// A turn belongs to the connection itself, not to the node at its far end: one that
    /// connected anew is not kept waiting for an answer its old connection still owes. In
    /// an overlay network a connection stands for one between each two nodes that talk over
    /// it, and those do not wait for each other.
    /// </para>
    /// <para>
    /// The CALLs a node forwards wait in the same lines as its own: to the far end they
    /// all come from it.
    /// </para>
    /// </remarks>
    /// <param name="Now">The clock the timeouts of the requests are measured by: one that nobody sets.</param>
    public sealed class CallsInTurn(Func<DateTimeOffset> Now)
    {

        #region (class) Line

        /// <summary>
        /// The CALLs that want to go the same way: at most one of them has its turn.
        /// </summary>
        private sealed class Line
        {

            private readonly Lock                                         sync     = new();
            private readonly LinkedList<TaskCompletionSource<Boolean>>    waiting  = [];
            private          Boolean                                      taken;

            /// <summary>
            /// Wait for a turn: false, where none came until then.
            /// </summary>
            public async Task<Boolean> Enter(Func<DateTimeOffset>  Now,
                                             DateTimeOffset        Until,
                                             CancellationToken     CancellationToken)
            {

                TaskCompletionSource<Boolean> mine;

                lock (sync)
                {

                    if (!taken)
                    {
                        taken = true;
                        return true;
                    }

                    mine = new TaskCompletionSource<Boolean>(TaskCreationOptions.RunContinuationsAsynchronously);
                    waiting.AddLast(mine);

                }

                // By the clock below the one of the node, which is not always the one on the wall.
                while (!mine.Task.IsCompleted && Now() < Until && !CancellationToken.IsCancellationRequested)
                    await Task.WhenAny(mine.Task, Task.Delay(100, CancellationToken));

                lock (sync)
                {

                    // Its turn may have come in the meantime.
                    if (mine.Task.IsCompleted)
                        return true;

                    waiting.Remove(mine);
                    return false;

                }

            }

            /// <summary>
            /// The turn is over: the next one in line has it.
            /// </summary>
            public void Leave()
            {
                lock (sync)
                {

                    if (waiting.First is LinkedListNode<TaskCompletionSource<Boolean>> next)
                    {
                        waiting.RemoveFirst();
                        next.Value.SetResult(true);
                    }

                    else
                        taken = false;

                }
            }

        }

        #endregion

        #region (class) Turn

        /// <summary>
        /// The turn of a CALL. It is over when disposed of.
        /// </summary>
        public sealed class Turn : IDisposable
        {

            private readonly IMessageConnection?  connection;
            private          Action?              leave;

            /// <summary>
            /// A turn nobody has to wait for.
            /// </summary>
            public Turn()
                : this(null, null)
            { }

            internal Turn(IMessageConnection?  Connection,
                          Action?              Leave)
            {
                this.connection  = Connection;
                this.leave       = Leave;
            }

            /// <summary>
            /// Whether the turn is over.
            /// </summary>
            public Boolean IsOver
                => Volatile.Read(ref leave) is null;

            /// <summary>
            /// Nothing is going to be answered over a connection that is gone: whoever waits
            /// for this turn does not have to wait for the timeout of the request as well.
            /// </summary>
            public void EndWhenDisconnected()
            {
                if (connection is not null && IsGone(connection))
                    Dispose();
            }

            public void Dispose()
                => Interlocked.Exchange(ref leave, null)?.Invoke();

        }

        #endregion

        #region Data

        // The lines of a connection go with it.
        private readonly ConditionalWeakTable<IMessageConnection, ConcurrentDictionary<(NetworkingNode_Id From, NetworkingNode_Id To), Line>> lines = [];

        #endregion

        #region (private, static) IsGone(Connection)

        private static Boolean IsGone(IMessageConnection Connection)

            => !Connection.IsAlive ||
                Connection is WebSocketClientConnection { IsClosed: true } ||
                Connection is WebSocketServerConnection { IsClosed: true };

        #endregion


        #region Wait(Way, Until, CancellationToken = default)

        /// <summary>
        /// Wait until a CALL may be sent. It is in line as soon as this returns, whether its
        /// turn has come or not.
        /// </summary>
        /// <param name="Way">The connection the CALL goes over now, and who asks whom where the connection is one of an overlay network. No connection: there is nothing to wait for.</param>
        /// <param name="Until">When the CALL has timed out.</param>
        /// <param name="CancellationToken">A token to call it off.</param>
        /// <returns>The turn, to be disposed of when the CALL was answered or has timed out - or null, where it did not come in time.</returns>
        public async Task<Turn?> Wait(Func<(IMessageConnection? Connection, (NetworkingNode_Id From, NetworkingNode_Id To)? Between)>  Way,
                                      DateTimeOffset                                                                                  Until,
                                      CancellationToken                                                                               CancellationToken   = default)
        {

            while (true)
            {

                var (connection, between) = Way();

                if (connection is null || IsGone(connection))
                    return new Turn();

                var line = lines.GetValue   (connection, _ => new ConcurrentDictionary<(NetworkingNode_Id From, NetworkingNode_Id To), Line>()).
                                 GetOrAdd   (between ?? (NetworkingNode_Id.Zero, NetworkingNode_Id.Zero), _ => new Line());

                if (!await line.Enter(Now, Until, CancellationToken))
                    return null;

                // The far end may have connected anew while this CALL was waiting: then it is
                // the turn at the new connection that counts.
                if (ReferenceEquals(Way().Connection, connection))
                    return new Turn(connection, line.Leave);

                line.Leave();

            }

        }

        #endregion

    }

}
