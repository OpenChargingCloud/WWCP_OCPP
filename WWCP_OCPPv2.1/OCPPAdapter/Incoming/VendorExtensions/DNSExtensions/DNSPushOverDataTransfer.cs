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

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    public partial class OCPPWebSocketAdapterIN
    {

        #region (private) SubscribeDNSOverDataTransfer(Connection, Request, CancellationToken)

        /// <summary>
        /// A DataTransfer that carries a SubscribeDNS, as OCPP 2.0.1 sends it,
        /// answered by what answers SubscribeDNS of OCPP 2.1 (white paper "DNS
        /// Push for OCPP", section 4.3): its DSO responses as the data of an
        /// Accepted, a refusal as a CALLERROR SecurityError. Null where nothing
        /// answers SubscribeDNS: left to what answers DataTransfer, as before.
        /// </summary>
        private async Task<DataTransferResponse?> SubscribeDNSOverDataTransfer(IMessageConnection   Connection,
                                                                               DataTransferRequest  Request,
                                                                               CancellationToken    CancellationToken)
        {

            if (OnSubscribeDNS is null)
                return null;

            if (!DNSPushWire.TryParseSubscribeDNSRequestData(Request.Data, out var messages, out var error))
                return DataTransferResponse.FormationViolation(Request, error);

            var subscribeDNS = new SubscribeDNSRequest(Request.Destination,
                                                       messages,
                                                       RequestId:          Request.RequestId,
                                                       RequestTimestamp:   Request.RequestTimestamp,
                                                       RequestTimeout:     Request.RequestTimeout,
                                                       EventTrackingId:    Request.EventTrackingId,
                                                       NetworkPath:        Request.NetworkPath,
                                                       CancellationToken:  CancellationToken);

            var response = await CallProcessor(
                                     OnSubscribeDNS,
                                     filter => filter.Invoke(
                                                   Now,
                                                   parentNetworkingNode,
                                                   Connection,
                                                   subscribeDNS,
                                                   CancellationToken
                                               )
                                 );

            if (response is null)
                return null;

            if (response.Result.ResultCode != ResultCode.OK)
                return new DataTransferResponse(Request,
                                                DataTransferStatus.Rejected,
                                                Result: response.Result);

            return new DataTransferResponse(Request,
                                            DataTransferStatus.Accepted,
                                            DNSPushWire.ResponseData(response.Answers));

        }

        #endregion

        #region (private) PushDNSOverDataTransfer(Connection, Request, CancellationToken)

        /// <summary>
        /// A DataTransfer that carries a PushDNS, as OCPP 2.0.1 sends it, taken
        /// by what takes PushDNS of OCPP 2.1 (white paper "DNS Push for OCPP",
        /// section 4.3): an Accepted without data, a refusal as a CALLERROR
        /// SecurityError. Null where nothing takes PushDNS: left to what answers
        /// DataTransfer, as before.
        /// </summary>
        private async Task<DataTransferResponse?> PushDNSOverDataTransfer(IMessageConnection   Connection,
                                                                          DataTransferRequest  Request,
                                                                          CancellationToken    CancellationToken)
        {

            if (OnPushDNS is null)
                return null;

            if (!DNSPushWire.TryParsePushDNSRequestData(Request.Data, out var messages, out var error))
                return DataTransferResponse.FormationViolation(Request, error);

            var pushDNS = new PushDNSRequest(Request.Destination,
                                             messages,
                                             RequestId:          Request.RequestId,
                                             RequestTimestamp:   Request.RequestTimestamp,
                                             RequestTimeout:     Request.RequestTimeout,
                                             EventTrackingId:    Request.EventTrackingId,
                                             NetworkPath:        Request.NetworkPath,
                                             CancellationToken:  CancellationToken);

            var response = await CallProcessor(
                                     OnPushDNS,
                                     filter => filter.Invoke(
                                                   Now,
                                                   parentNetworkingNode,
                                                   Connection,
                                                   pushDNS,
                                                   CancellationToken
                                               )
                                 );

            if (response is null)
                return null;

            if (response.Result.ResultCode != ResultCode.OK)
                return new DataTransferResponse(Request,
                                                DataTransferStatus.Rejected,
                                                Result: response.Result);

            return new DataTransferResponse(Request,
                                            DataTransferStatus.Accepted);

        }

        #endregion

    }

}
