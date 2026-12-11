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
    /// What came of a SubscribeDNS: the DSO responses, one for every message of the request
    /// with a nonzero MESSAGE ID, in their order - or the refusal of the whole request, which
    /// OCPP says as a CALLERROR SecurityError (white paper "DNS Push for OCPP", section 4.3).
    /// </summary>
    /// <param name="Answers">The DSO responses, where it was answered.</param>
    /// <param name="Refusal">Why nothing was answered.</param>
    public sealed record SubscribeDNSOutcome(IReadOnlyList<Byte[]>?  Answers,
                                             String?                 Refusal);


    /// <summary>
    /// Answer a SubscribeDNS that came in over the given connection - the message of OCPP 2.1,
    /// or DataTransfer of OCPP 2.0.1 and 1.6 carrying it (white paper "DNS Push for OCPP",
    /// section 4.3).
    /// </summary>
    /// <param name="Connection">The connection it came in over.</param>
    /// <param name="Asker">The identity of the node that sent it.</param>
    /// <param name="Messages">The DSO messages (RFC 8490), each in wire format: SUBSCRIBE, UNSUBSCRIBE or RECONFIRM.</param>
    /// <param name="CancellationToken">A cancellation token.</param>
    public delegate Task<SubscribeDNSOutcome> SubscribeDNSHandler(IMessageConnection     Connection,
                                                                  String                 Asker,
                                                                  IReadOnlyList<Byte[]>  Messages,
                                                                  CancellationToken      CancellationToken);


    /// <summary>
    /// What came of a PushDNS: taken, or the refusal of the whole request, which OCPP says as
    /// a CALLERROR SecurityError (white paper "DNS Push for OCPP", section 4.3).
    /// </summary>
    /// <param name="Accepted">Whether the messages were taken.</param>
    /// <param name="Refusal">Why they were not taken.</param>
    public sealed record PushDNSOutcome(Boolean  Accepted,
                                        String?  Refusal);


    /// <summary>
    /// Take a PushDNS that came in over the given connection - the message of OCPP 2.1, or
    /// DataTransfer of OCPP 2.0.1 and 1.6 carrying it (white paper "DNS Push for OCPP",
    /// section 4.3).
    /// </summary>
    /// <param name="Connection">The connection it came in over.</param>
    /// <param name="Sender">The identity of the node that sent it.</param>
    /// <param name="Messages">The unidirectional DSO messages (RFC 8490), each in wire format: PUSH, or a Retry Delay.</param>
    /// <param name="CancellationToken">A cancellation token.</param>
    public delegate Task<PushDNSOutcome> PushDNSHandler(IMessageConnection     Connection,
                                                        String                 Sender,
                                                        IReadOnlyList<Byte[]>  Messages,
                                                        CancellationToken      CancellationToken);

}
