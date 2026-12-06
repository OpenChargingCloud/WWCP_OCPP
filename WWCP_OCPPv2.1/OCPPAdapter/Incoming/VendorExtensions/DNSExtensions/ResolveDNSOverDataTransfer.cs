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

        #region (private) ResolveDNSOverDataTransfer(Connection, Request, CancellationToken)

        /// <summary>
        /// A DataTransfer that carries a ResolveDNS, as OCPP 2.0.1 sends it,
        /// answered by what answers ResolveDNS of OCPP 2.1 (white paper "DNS over
        /// OCPP", section 3.1): its answers as the data of an Accepted, a refusal
        /// as a CALLERROR SecurityError. Null where nothing answers ResolveDNS:
        /// left to what answers DataTransfer, as before.
        /// </summary>
        private async Task<DataTransferResponse?> ResolveDNSOverDataTransfer(IMessageConnection   Connection,
                                                                             DataTransferRequest  Request,
                                                                             CancellationToken    CancellationToken)
        {

            if (OnResolveDNS is null)
                return null;

            if (!ResolveDNSWire.TryParseRequestData(Request.Data, out var queries, out var timeout, out var via, out var error))
                return DataTransferResponse.FormationViolation(Request, error);

            var resolveDNS = new ResolveDNSRequest(Request.Destination,
                                                   queries,
                                                   timeout,
                                                   via,
                                                   RequestId:          Request.RequestId,
                                                   RequestTimestamp:   Request.RequestTimestamp,
                                                   RequestTimeout:     Request.RequestTimeout,
                                                   EventTrackingId:    Request.EventTrackingId,
                                                   NetworkPath:        Request.NetworkPath,
                                                   CancellationToken:  CancellationToken);

            var response = await CallProcessor(
                                     OnResolveDNS,
                                     filter => filter.Invoke(
                                                   Now,
                                                   parentNetworkingNode,
                                                   Connection,
                                                   resolveDNS,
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
                                            ResolveDNSWire.ResponseData(response.Answers));

        }

        #endregion

    }

}
