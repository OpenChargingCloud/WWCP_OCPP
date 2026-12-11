/*
 * Copyright (c) 2014-2026 GraphDefined GmbH <achim.friedland@graphdefined.com>
 * This file is part of WWCP OCPP <https://github.com/OpenChargingCloud/WWCP_OCPP>
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * You may obtain a copy of the License at
 *
 *     http://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

#region Usings

using System.Collections.Concurrent;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Connections;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// DNS queries sent upwards over an OCPP connection this node dialled
    /// (white paper "DNS over OCPP", chapter 3): ResolveDNS over OCPP 2.1, the
    /// same object as DataTransfer over 2.0.1 and 1.6.
    /// </summary>
    public partial class OCPPConnecting
    {

        #region Data

        /// <summary>
        /// The connections over which the far end said it knows no ResolveDNS of
        /// OCPP 2.1 - one that speaks OCPP 2.0.1 -, asked with DataTransfer from
        /// then on, until the connection is dialled again.
        /// </summary>
        private readonly ConcurrentDictionary<String, Boolean> resolveDNSAsDataTransfer = new (StringComparer.Ordinal);

        #endregion


        #region (override) ResolveDNSAsync(Connection, Queries, Timeout, Via, CancellationToken)

        /// <inheritdoc/>
        public override async Task<DNSOverConnectionAnswer> ResolveDNSAsync(ConnectionEntry        Connection,
                                                                            IReadOnlyList<Byte[]>  Queries,
                                                                            TimeSpan               Timeout,
                                                                            IReadOnlyList<String>  Via,
                                                                            CancellationToken      CancellationToken)
        {

            // Until its back end accepted it, a node sends nothing of its own but
            // its BootNotification (OCPP 2.1, B02; strict for OCPP 1.6 as well):
            // its names wait, and its other name servers are asked meanwhile. A
            // connection that registers nothing asks as it is.
            if (WWCPNode is OCPPServingNode serving &&
                serving.RegistrationStateOf(Connection.Id) is String registration &&
                registration != nameof(RegistrationState.Accepted))
            {
                return DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotConnected,
                                                      $"The back end of '{Connection.Id}' has not accepted this {WWCPNode.NodeNoun} yet ({registration}), and nothing but its BootNotification is sent until it has.");
            }

            var destination  = SourceRouting.To(WWCPNode.NextHopOf(Connection));
            var seconds      = (Byte) Math.Clamp(Math.Ceiling(Timeout.TotalSeconds), ResolveDNSWire.MinTimeoutSeconds, ResolveDNSWire.MaxTimeoutSeconds);

            try
            {

                if (Connection.OCPPVersion == OCPPVersion.OCPP1_6)
                {

                    if (Node16 is not OCPPv1_6.NetworkingNode.AOCPPNetworkingNode node16)
                        return DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotConnected, $"This {WWCPNode.NodeNoun} speaks no OCPP 1.6.");

                    var response16 = await node16.OCPP.OUT.DataTransfer(
                                               new OCPPv1_6.DataTransferRequest(
                                                   Destination:        destination,
                                                   VendorId:           OCPPv1_6.Vendor_Id. Parse(ResolveDNSWire.VendorId),
                                                   MessageId:          OCPPv1_6.Message_Id.Parse(ResolveDNSWire.MessageId),
                                                   Data:               ResolveDNSWire.RequestData(Queries, seconds, Via),
                                                   RequestTimeout:     RequestTimeoutOf(seconds),
                                                   NetworkPath:        NetworkPath.From(node16.Id),
                                                   CancellationToken:  CancellationToken
                                               )
                                           ).ConfigureAwait(false);

                    return AnswerOfDataTransfer(response16.Result.ResultCode,
                                                response16.Result.Description,
                                                response16.Status.ToString(),
                                                response16.Data,
                                                Queries.Count);

                }

                var node21 = Node21;

                if (!resolveDNSAsDataTransfer.ContainsKey(Connection.Id))
                {

                    var response21 = await node21.OCPP.OUT.ResolveDNS(
                                               new OCPPv2_1.CS.ResolveDNSRequest(
                                                   Destination:        destination,
                                                   Queries:            Queries,
                                                   Timeout:            seconds,
                                                   Via:                Via,
                                                   NetworkPath:        NetworkPath.From(node21.Id),
                                                   CancellationToken:  CancellationToken
                                               )
                                           ).ConfigureAwait(false);

                    if (response21.Result.ResultCode == ResultCode.OK)
                        return response21.Answers.Count == Queries.Count
                                   ? DNSOverConnectionAnswer.Answered(response21.Answers)
                                   : DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.Refused,
                                                                    $"{response21.Answers.Count} answers for {Queries.Count} queries.");

                    // The far end knows no ResolveDNS: one of OCPP 2.0.1, asked the
                    // same over DataTransfer (section 3.1).
                    if (response21.Result.ResultCode != ResultCode.NotImplemented &&
                        response21.Result.ResultCode != ResultCode.NotSupported)
                    {
                        return FailedOver(response21.Result.ResultCode, response21.Result.Description);
                    }

                    resolveDNSAsDataTransfer.TryAdd(Connection.Id, true);

                }

                var response = await node21.OCPP.OUT.DataTransfer(
                                         new OCPPv2_1.DataTransferRequest(
                                             Destination:        destination,
                                             VendorId:           WWCP.Vendor_Id.     Parse(ResolveDNSWire.VendorId),
                                             MessageId:          OCPPv2_1.Message_Id.Parse(ResolveDNSWire.MessageId),
                                             Data:               ResolveDNSWire.RequestData(Queries, seconds, Via),
                                             RequestTimeout:     RequestTimeoutOf(seconds),
                                             NetworkPath:        NetworkPath.From(node21.Id),
                                             CancellationToken:  CancellationToken
                                         )
                                     ).ConfigureAwait(false);

                return AnswerOfDataTransfer(response.Result.ResultCode,
                                            response.Result.Description,
                                            response.Status.ToString(),
                                            response.Data,
                                            Queries.Count);

            }
            catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
            {
                return DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.TimedOut, "Cancelled.");
            }
            catch (Exception e)
            {
                return DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotConnected, e.Message);
            }

        }

        #endregion

        #region ServeResolveDNS(Node21, Node16 = null)

        /// <summary>
        /// Answer the ResolveDNS of the nodes below - over OCPP 2.1, and as
        /// DataTransfer over OCPP 2.0.1 and 1.6 - as this node's resolver for
        /// them says: "dns.ocppResolver" and the rights of their logins (white
        /// paper "DNS over OCPP", chapter 5). A node whose resolver is off
        /// answers a CALLERROR SecurityError.
        /// </summary>
        /// <remarks>
        /// Answered by this node whatever node a request names as its
        /// destination: a station below a local controller addresses its CSMS,
        /// and the controller would send it on, up to the CSMS in the station's
        /// name - routed rather than asked anew under the controller's identity
        /// with the station in "via", as section 5.4 says, and past the
        /// controller's own zone, cache and hop limit.
        /// </remarks>
        /// <param name="Node21">The OCPP 2.1 node that is asked.</param>
        /// <param name="Node16">The OCPP 1.6 node that is asked, where there is one.</param>
        public void ServeResolveDNS(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode   Node21,
                                    OCPPv1_6.NetworkingNode.AOCPPNetworkingNode?  Node16   = null)
        {

            AnswerResolveDNSHere(Node21.OCPP.IN);

            Node21.OCPP.IN.OnResolveDNS += async (timestamp, sender, connection, request, cancellationToken) => {

                var outcome = await AnswerResolveDNS(connection,
                                                     request.NetworkPath.Source.ToString(),
                                                     request.Queries,
                                                     request.Timeout,
                                                     request.Via,
                                                     cancellationToken).ConfigureAwait(false);

                return outcome.Answers is IReadOnlyList<Byte[]> answers
                           ? new OCPPv2_1.CSMS.ResolveDNSResponse(request, answers)
                           : new OCPPv2_1.CSMS.ResolveDNSResponse(request, [], OCPPv2_1.Result.SignatureError(outcome.Refusal));

            };

            if (Node16 is not null)
            {
                AnswerResolveDNSHere(Node16.OCPP.IN);
                Node16.OCPP.IN.OnResolveDNS = AnswerResolveDNS;
            }

            // DNS Push beside it, served and taken where names are served
            // (white paper "DNS Push for OCPP", section 4.3).
            ServeDNSPush(Node21, Node16);

        }

        /// <summary>
        /// Have the given incoming adapter of OCPP 2.1 answer every ResolveDNS
        /// itself - and every DataTransfer that carries one -, whatever it
        /// answers itself besides.
        /// </summary>
        private static void AnswerResolveDNSHere(OCPPv2_1.NetworkingNode.OCPPWebSocketAdapterIN IN)
        {
            var before = IN.AnsweredHere;
            IN.AnsweredHere = (connection, action, payload) => IsResolveDNS(action, payload) || before?.Invoke(connection, action, payload) == true;
        }

        /// <summary>
        /// Have the given incoming adapter of OCPP 1.6 answer every ResolveDNS
        /// itself, as a DataTransfer, whatever it answers itself besides.
        /// </summary>
        private static void AnswerResolveDNSHere(OCPPv1_6.NetworkingNode.OCPPWebSocketAdapterIN IN)
        {
            var before = IN.AnsweredHere;
            IN.AnsweredHere = (connection, action, payload) => IsResolveDNS(action, payload) || before?.Invoke(connection, action, payload) == true;
        }

        /// <summary>
        /// Whether a request of the given action and payload asks ResolveDNS:
        /// as itself, or as a DataTransfer.
        /// </summary>
        private static Boolean IsResolveDNS(String    Action,
                                            JObject?  Payload)

            => Action == ResolveDNSWire.MessageId ||
               (Action == "DataTransfer" &&
                Payload?["vendorId"]?.Value<String>() is String vendorId &&
                ResolveDNSWire.IsResolveDNS(vendorId, Payload["messageId"]?.Value<String>()));

        #endregion

        #region AnswerResolveDNS(Connection, Asker, Queries, Timeout, Via, CancellationToken)

        /// <summary>
        /// Answer a ResolveDNS that came in over the given connection, by
        /// <see cref="WWCPNode.AnswerResolveDNSAsync(IMessageConnection?, ConnectionUse, String, IEnumerable{String}, IReadOnlyList{Byte[]}, TimeSpan, IReadOnlyList{String}, CancellationToken)"/>,
        /// with the identities of this node's OCPP nodes as its own.
        /// </summary>
        public async Task<ResolveDNSOutcome> AnswerResolveDNS(IMessageConnection     Connection,
                                                              String                 Asker,
                                                              IReadOnlyList<Byte[]>  Queries,
                                                              Byte?                  Timeout,
                                                              IReadOnlyList<String>  Via,
                                                              CancellationToken      CancellationToken)
        {

            var served = await WWCPNode.AnswerResolveDNSAsync(Connection,
                                                              ConnectionUse.OCPP,
                                                              Asker,
                                                              [.. Nodes.Select(node => node.Id.ToString())],
                                                              Queries,
                                                              TimeSpan.FromSeconds(Timeout ?? ResolveDNSWire.DefaultTimeoutSeconds),
                                                              Via,
                                                              CancellationToken).ConfigureAwait(false);

            return new ResolveDNSOutcome(served.Answers, served.Refusal);

        }

        #endregion

        #region ForgetResolveDNSFallback(ConnectionId)

        /// <summary>
        /// Forget that a connection's far end knew no ResolveDNS: a connection
        /// made again may lead to another one - see ReadyToSend.
        /// </summary>
        public void ForgetResolveDNSFallback(String ConnectionId)
        {
            resolveDNSAsDataTransfer.  TryRemove(ConnectionId, out _);
            subscribeDNSAsDataTransfer.TryRemove(ConnectionId, out _);
        }

        #endregion


        #region (private static) RequestTimeoutOf(Seconds)

        /// <summary>
        /// The asker waits for the OCPP answer a little longer than the far end
        /// waits for the DNS answers: a query without its answer in time is
        /// answered SERVFAIL (section 3.2).
        /// </summary>
        private static TimeSpan RequestTimeoutOf(Byte Seconds)

            => TimeSpan.FromSeconds(Seconds + 5);

        #endregion

        #region (private static) AnswerOfDataTransfer(Code, Description, Status, Data, QueryCount)

        private static DNSOverConnectionAnswer AnswerOfDataTransfer(ResultCode  Code,
                                                                    String?     Description,
                                                                    String   Status,
                                                                    JToken?  Data,
                                                                    Int32    QueryCount)
        {

            if (Code != ResultCode.OK)
                return FailedOver(Code, Description);

            return Status switch {

                "Accepted"          => ResolveDNSWire.TryParseResponseData(Data, QueryCount, out var answers, out var error)
                                           ? DNSOverConnectionAnswer.Answered(answers)
                                           : DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.Refused, error),

                "UnknownVendorId" or
                "UnknownMessageId"  => DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotImplemented,
                                                                      $"The far end knows no DataTransfer '{ResolveDNSWire.VendorId}' '{ResolveDNSWire.MessageId}' ({Status})."),

                _                   => DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.Refused,
                                                                      $"DataTransfer {Status}.")

            };

        }

        #endregion

        #region (private static) FailedOver(Code, Description)

        /// <summary>
        /// What an OCPP result other than OK says of the name server over the
        /// connection.
        /// </summary>
        private static DNSOverConnectionAnswer FailedOver(ResultCode  Code,
                                                          String?     Description)
        {

            var code    = Code;
            var said    = Description is { Length: > 0 } description
                              ? $"{code}: {description}"
                              : code.ToString();

            var status  = code == ResultCode.NotImplemented || code == ResultCode.NotSupported
                              ? DNSOverConnectionStatus.NotImplemented
                              : code == ResultCode.Timeout
                                    ? DNSOverConnectionStatus.TimedOut
                                    : code == ResultCode.NetworkError || code == ResultCode.UnknownClient
                                          ? DNSOverConnectionStatus.NotConnected
                                          : DNSOverConnectionStatus.Refused;

            return DNSOverConnectionAnswer.Failed(status, said);

        }

        #endregion

    }

}
