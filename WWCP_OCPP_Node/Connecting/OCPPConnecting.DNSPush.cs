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
using System.Runtime.CompilerServices;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Hermod.DNS;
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
    /// DNS Push over an OCPP connection (white paper "DNS Push for OCPP", section
    /// 4.3): SubscribeDNS upwards over a connection this node dialled, PushDNS
    /// downwards over one it accepted - over OCPP 2.1 as messages of their own,
    /// over 2.0.1 and 1.6 as DataTransfer.
    /// </summary>
    public partial class OCPPConnecting
    {

        #region Data

        /// <summary>
        /// The connections over which the far end said it knows no SubscribeDNS of
        /// OCPP 2.1, asked with DataTransfer from then on, until the connection is
        /// dialled again.
        /// </summary>
        private readonly ConcurrentDictionary<String, Boolean>                subscribeDNSAsDataTransfer  = new (StringComparer.Ordinal);

        /// <summary>
        /// The connections below whose far end knows no PushDNS of OCPP 2.1, pushed
        /// to with DataTransfer for as long as the connection lasts.
        /// </summary>
        private readonly ConditionalWeakTable<IMessageConnection, Object>     pushDNSAsDataTransfer       = new ();

        /// <summary>
        /// How long a push waits for its answer.
        /// </summary>
        public static readonly TimeSpan                                      PushDNSTimeout              = TimeSpan.FromSeconds(30);

        #endregion


        #region (override) SubscribeDNSAsync(Connection, Messages, CancellationToken)

        /// <inheritdoc/>
        public override async Task<DNSOverConnectionAnswer> SubscribeDNSAsync(ConnectionEntry        Connection,
                                                                              IReadOnlyList<Byte[]>  Messages,
                                                                              CancellationToken      CancellationToken)
        {

            // Nothing of its own before its back end accepted it - as ResolveDNS.
            if (WWCPNode is OCPPServingNode serving &&
                serving.RegistrationStateOf(Connection.Id) is String registration &&
                registration != nameof(RegistrationState.Accepted))
            {
                return DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotConnected,
                                                      $"The back end of '{Connection.Id}' has not accepted this {WWCPNode.NodeNoun} yet ({registration}), and nothing but its BootNotification is sent until it has.");
            }

            var destination = SourceRouting.To(WWCPNode.NextHopOf(Connection));

            try
            {

                if (Connection.OCPPVersion == OCPPVersion.OCPP1_6)
                {

                    if (Node16 is not OCPPv1_6.NetworkingNode.AOCPPNetworkingNode node16)
                        return DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotConnected, $"This {WWCPNode.NodeNoun} speaks no OCPP 1.6.");

                    var response16 = await node16.OCPP.OUT.DataTransfer(
                                               new OCPPv1_6.DataTransferRequest(
                                                   Destination:        destination,
                                                   VendorId:           OCPPv1_6.Vendor_Id. Parse(DNSPushWire.VendorId),
                                                   MessageId:          OCPPv1_6.Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                                   Data:               DNSPushWire.RequestData(Messages),
                                                   NetworkPath:        NetworkPath.From(node16.Id),
                                                   CancellationToken:  CancellationToken
                                               )
                                           ).ConfigureAwait(false);

                    return SubscribedOverDataTransfer(response16.Result.ResultCode,
                                                      response16.Result.Description,
                                                      response16.Status.ToString(),
                                                      response16.Data,
                                                      Messages.Count);

                }

                var node21 = Node21;

                if (!subscribeDNSAsDataTransfer.ContainsKey(Connection.Id))
                {

                    var response21 = await node21.OCPP.OUT.SubscribeDNS(
                                               new OCPPv2_1.CS.SubscribeDNSRequest(
                                                   Destination:        destination,
                                                   Messages:           Messages,
                                                   NetworkPath:        NetworkPath.From(node21.Id),
                                                   CancellationToken:  CancellationToken
                                               )
                                           ).ConfigureAwait(false);

                    if (response21.Result.ResultCode == ResultCode.OK)
                        return response21.Answers.Count() <= Messages.Count
                                   ? DNSOverConnectionAnswer.Answered([.. response21.Answers])
                                   : DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.Refused,
                                                                    $"{response21.Answers.Count()} answers for {Messages.Count} messages.");

                    // The far end knows no SubscribeDNS: one of OCPP 2.0.1, asked the
                    // same over DataTransfer.
                    if (response21.Result.ResultCode != ResultCode.NotImplemented &&
                        response21.Result.ResultCode != ResultCode.NotSupported)
                    {
                        return FailedOver(response21.Result.ResultCode, response21.Result.Description);
                    }

                    subscribeDNSAsDataTransfer.TryAdd(Connection.Id, true);

                }

                var response = await node21.OCPP.OUT.DataTransfer(
                                         new OCPPv2_1.DataTransferRequest(
                                             Destination:        destination,
                                             VendorId:           WWCP.Vendor_Id.     Parse(DNSPushWire.VendorId),
                                             MessageId:          OCPPv2_1.Message_Id.Parse(DNSPushWire.SubscribeDNSMessageId),
                                             Data:               DNSPushWire.RequestData(Messages),
                                             NetworkPath:        NetworkPath.From(node21.Id),
                                             CancellationToken:  CancellationToken
                                         )
                                     ).ConfigureAwait(false);

                return SubscribedOverDataTransfer(response.Result.ResultCode,
                                                  response.Result.Description,
                                                  response.Status.ToString(),
                                                  response.Data,
                                                  Messages.Count);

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

        #region ServeDNSPush(Node21, Node16 = null)

        /// <summary>
        /// Serve the SubscribeDNS of the nodes below - over OCPP 2.1, and as
        /// DataTransfer over OCPP 2.0.1 and 1.6 - in a DSO session per connection
        /// that pushes with PushDNS, as "dns.push" and the rights of their logins say;
        /// and take what is pushed with PushDNS over the connections this node
        /// dialled for the name servers over them.
        /// </summary>
        /// <remarks>
        /// Served by this node whatever node a request names as its destination, as
        /// ResolveDNS is: a station below a local controller subscribes at the
        /// controller, which is the push proxy of its stations (section 5.3).
        /// </remarks>
        /// <param name="Node21">The OCPP 2.1 node.</param>
        /// <param name="Node16">The OCPP 1.6 node, where there is one.</param>
        public void ServeDNSPush(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode   Node21,
                                 OCPPv1_6.NetworkingNode.AOCPPNetworkingNode?  Node16   = null)
        {

            AnswerDNSPushHere(Node21.OCPP.IN);

            Node21.OCPP.IN.OnSubscribeDNS += async (timestamp, sender, connection, request, cancellationToken) => {

                var outcome = await AnswerSubscribeDNS(connection,
                                                       request.NetworkPath.Source.ToString(),
                                                       [.. request.Messages],
                                                       PushOver21(Node21, connection, request.NetworkPath.Source),
                                                       cancellationToken).ConfigureAwait(false);

                return outcome.Answers is IReadOnlyList<Byte[]> answers
                           ? new OCPPv2_1.CSMS.SubscribeDNSResponse(request, answers)
                           : new OCPPv2_1.CSMS.SubscribeDNSResponse(request, [], OCPPv2_1.Result.SignatureError(outcome.Refusal));

            };

            Node21.OCPP.IN.OnPushDNS += async (timestamp, sender, connection, request, cancellationToken) => {

                var outcome = await ReceivePushDNS(connection, request.NetworkPath.Source.ToString(), [.. request.Messages], cancellationToken).ConfigureAwait(false);

                return outcome.Accepted
                           ? new OCPPv2_1.CS.PushDNSResponse(request)
                           : new OCPPv2_1.CS.PushDNSResponse(request, OCPPv2_1.Result.SignatureError(outcome.Refusal));

            };

            if (Node16 is not null)
            {

                AnswerDNSPushHere(Node16.OCPP.IN);

                Node16.OCPP.IN.OnSubscribeDNS = (connection, asker, messages, cancellationToken)
                                                    => NetworkingNode_Id.TryParse(asker, out var askerId)
                                                           ? AnswerSubscribeDNS(connection, asker, messages, PushOver16(Node16, askerId), cancellationToken)
                                                           : Task.FromResult(new SubscribeDNSOutcome(null, $"'{asker}' is no identity of a node."));

                Node16.OCPP.IN.OnPushDNS      = ReceivePushDNS;

            }

        }

        /// <summary>
        /// Have the given incoming adapter of OCPP 2.1 answer every SubscribeDNS and
        /// PushDNS itself - and every DataTransfer that carries one.
        /// </summary>
        private static void AnswerDNSPushHere(OCPPv2_1.NetworkingNode.OCPPWebSocketAdapterIN IN)
        {
            var before = IN.AnsweredHere;
            IN.AnsweredHere = (connection, action, payload) => IsDNSPush(action, payload) || before?.Invoke(connection, action, payload) == true;
        }

        /// <summary>
        /// Have the given incoming adapter of OCPP 1.6 answer every SubscribeDNS and
        /// PushDNS itself, as a DataTransfer.
        /// </summary>
        private static void AnswerDNSPushHere(OCPPv1_6.NetworkingNode.OCPPWebSocketAdapterIN IN)
        {
            var before = IN.AnsweredHere;
            IN.AnsweredHere = (connection, action, payload) => IsDNSPush(action, payload) || before?.Invoke(connection, action, payload) == true;
        }

        /// <summary>
        /// Whether a request of the given action and payload is SubscribeDNS or
        /// PushDNS: as itself, or as a DataTransfer.
        /// </summary>
        public static Boolean IsDNSPush(String    Action,
                                        JObject?  Payload)

            => Action == DNSPushWire.SubscribeDNSMessageId ||
               Action == DNSPushWire.PushDNSMessageId      ||
               (Action == "DataTransfer" &&
                Payload?["vendorId"]?.Value<String>() is String vendorId &&
                (DNSPushWire.IsSubscribeDNS(vendorId, Payload["messageId"]?.Value<String>()) ||
                 DNSPushWire.IsPushDNS     (vendorId, Payload["messageId"]?.Value<String>())));

        #endregion

        #region AnswerSubscribeDNS(Connection, Asker, Messages, Push, CancellationToken)

        /// <summary>
        /// Answer a SubscribeDNS that came in over the given connection, by
        /// <see cref="WWCPNode.AnswerSubscribeDNSAsync"/>.
        /// </summary>
        public async Task<SubscribeDNSOutcome> AnswerSubscribeDNS(IMessageConnection     Connection,
                                                                  String                 Asker,
                                                                  IReadOnlyList<Byte[]>  Messages,
                                                                  DNSDSOPushSender       Push,
                                                                  CancellationToken      CancellationToken)
        {

            var served = await WWCPNode.AnswerSubscribeDNSAsync(Connection,
                                                                ConnectionUse.OCPP,
                                                                Asker,
                                                                Messages,
                                                                Push,
                                                                CancellationToken).ConfigureAwait(false);

            return new SubscribeDNSOutcome(served.Answers, served.Refusal);

        }

        #endregion

        #region ReceivePushDNS(Connection, Sender, Messages, CancellationToken)

        /// <summary>
        /// Take what a name server pushed over the given connection, by
        /// <see cref="WWCPNode.ReceivePushDNSAsync"/>.
        /// </summary>
        public async Task<PushDNSOutcome> ReceivePushDNS(IMessageConnection     Connection,
                                                         String                 Sender,
                                                         IReadOnlyList<Byte[]>  Messages,
                                                         CancellationToken      CancellationToken)

            => await WWCPNode.ReceivePushDNSAsync(Connection, Messages).ConfigureAwait(false)
                   ? new PushDNSOutcome(true,  null)
                   : new PushDNSOutcome(false, $"This {WWCPNode.NodeNoun} holds no DNS subscriptions over this connection.");

        #endregion


        #region (private) PushOver21(Node21, Connection, Station)

        /// <summary>
        /// How a DSO session pushes to a node below over OCPP 2.1: PushDNS, or
        /// DataTransfer where the node speaks OCPP 2.0.1 or knows no PushDNS.
        /// </summary>
        private DNSDSOPushSender PushOver21(OCPPv2_1.NetworkingNode.AOCPPNetworkingNode  Node21,
                                            IMessageConnection                           Connection,
                                            NetworkingNode_Id                            Station)

            => async (messages, cancellationToken) => {

                try
                {

                    if (!pushDNSAsDataTransfer.TryGetValue(Connection, out _) &&
                        Connection.Subprotocol?.Contains("2.0.1", StringComparison.Ordinal) != true)
                    {

                        var response = await Node21.OCPP.OUT.PushDNS(
                                                 new OCPPv2_1.CSMS.PushDNSRequest(
                                                     Destination:        SourceRouting.To(Station),
                                                     Messages:           messages,
                                                     RequestTimeout:     PushDNSTimeout,
                                                     NetworkPath:        NetworkPath.From(Node21.Id),
                                                     CancellationToken:  cancellationToken
                                                 )
                                             ).ConfigureAwait(false);

                        if (response.Result.ResultCode != ResultCode.NotImplemented &&
                            response.Result.ResultCode != ResultCode.NotSupported)
                        {
                            return response.Result.ResultCode == ResultCode.OK;
                        }

                        pushDNSAsDataTransfer.AddOrUpdate(Connection, true);

                    }

                    var overDataTransfer = await Node21.OCPP.OUT.DataTransfer(
                                                     new OCPPv2_1.DataTransferRequest(
                                                         Destination:        SourceRouting.To(Station),
                                                         VendorId:           WWCP.Vendor_Id.     Parse(DNSPushWire.VendorId),
                                                         MessageId:          OCPPv2_1.Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                                         Data:               DNSPushWire.RequestData(messages),
                                                         RequestTimeout:     PushDNSTimeout,
                                                         NetworkPath:        NetworkPath.From(Node21.Id),
                                                         CancellationToken:  cancellationToken
                                                     )
                                                 ).ConfigureAwait(false);

                    return overDataTransfer.Result.ResultCode == ResultCode.OK &&
                           overDataTransfer.Status.ToString() == "Accepted";

                }
                catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    return false;
                }

            };

        #endregion

        #region (private) PushOver16(Node16, Station)

        /// <summary>
        /// How a DSO session pushes to a charge point over OCPP 1.6: DataTransfer.
        /// </summary>
        private static DNSDSOPushSender PushOver16(OCPPv1_6.NetworkingNode.AOCPPNetworkingNode  Node16,
                                                   NetworkingNode_Id                            Station)

            => async (messages, cancellationToken) => {

                try
                {

                    var response = await Node16.OCPP.OUT.DataTransfer(
                                             new OCPPv1_6.DataTransferRequest(
                                                 Destination:        SourceRouting.To(Station),
                                                 VendorId:           OCPPv1_6.Vendor_Id. Parse(DNSPushWire.VendorId),
                                                 MessageId:          OCPPv1_6.Message_Id.Parse(DNSPushWire.PushDNSMessageId),
                                                 Data:               DNSPushWire.RequestData(messages),
                                                 RequestTimeout:     PushDNSTimeout,
                                                 NetworkPath:        NetworkPath.From(Node16.Id),
                                                 CancellationToken:  cancellationToken
                                             )
                                         ).ConfigureAwait(false);

                    return response.Result.ResultCode == ResultCode.OK &&
                           response.Status.ToString() == "Accepted";

                }
                catch (Exception e) when (e is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    return false;
                }

            };

        #endregion

        #region (private static) SubscribedOverDataTransfer(Code, Description, Status, Data, MessageCount)

        private static DNSOverConnectionAnswer SubscribedOverDataTransfer(ResultCode  Code,
                                                                          String?     Description,
                                                                          String      Status,
                                                                          JToken?     Data,
                                                                          Int32       MessageCount)
        {

            if (Code != ResultCode.OK)
                return FailedOver(Code, Description);

            return Status switch {

                "Accepted"          => DNSPushWire.TryParseSubscribeDNSResponseData(Data, MessageCount, out var answers, out var error)
                                           ? DNSOverConnectionAnswer.Answered(answers)
                                           : DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.Refused, error),

                "UnknownVendorId" or
                "UnknownMessageId"  => DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.NotImplemented,
                                                                      $"The far end knows no DataTransfer '{DNSPushWire.VendorId}' '{DNSPushWire.SubscribeDNSMessageId}' ({Status})."),

                _                   => DNSOverConnectionAnswer.Failed(DNSOverConnectionStatus.Refused,
                                                                      $"DataTransfer {Status}.")

            };

        }

        #endregion

    }

}
