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

using org.GraphDefined.Vanaheimr.Hermod.Messaging;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What came of a ResolveDNS: answers, one for every query in their order,
    /// or the refusal of the whole request, which OCPP says as a CALLERROR
    /// SecurityError (white paper "DNS over OCPP", section 3.4).
    /// </summary>
    /// <param name="Answers">The answers, where it was answered.</param>
    /// <param name="Refusal">Why nothing was answered.</param>
    public sealed record ResolveDNSOutcome(IReadOnlyList<Byte[]>?  Answers,
                                           String?                 Refusal);


    /// <summary>
    /// Answer a ResolveDNS that came in over the given connection - the message
    /// of OCPP 2.1, or DataTransfer of OCPP 2.0.1 and 1.6 carrying it.
    /// </summary>
    /// <param name="Connection">The connection it came in over.</param>
    /// <param name="Asker">The identity of the node that sent it.</param>
    /// <param name="Queries">The queries, each a DNS message in wire format.</param>
    /// <param name="Timeout">How long the asker waits, in seconds; null for the default.</param>
    /// <param name="Via">The nodes the queries came through before the asker, the first first.</param>
    /// <param name="CancellationToken">A cancellation token.</param>
    public delegate Task<ResolveDNSOutcome> ResolveDNSHandler(IMessageConnection     Connection,
                                                              String                 Asker,
                                                              IReadOnlyList<Byte[]>  Queries,
                                                              Byte?                  Timeout,
                                                              IReadOnlyList<String>  Via,
                                                              CancellationToken      CancellationToken);

}
