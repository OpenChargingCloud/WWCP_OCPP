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

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.NetworkingNode
{

    public partial class OCPPWebSocketAdapterIN
    {

        #region OnResolveDNS

        /// <summary>
        /// What answers a ResolveDNS that comes in as DataTransfer of the vendor
        /// "cloud.charging.open.dns" (white paper "DNS over OCPP", section 3.1) -
        /// before, and never by, what answers DataTransfer. Null: DataTransfer
        /// answers it, as before.
        /// </summary>
        public ResolveDNSHandler? OnResolveDNS { get; set; }

        #endregion

        #region (private) ResolveDNSOverDataTransfer(Connection, Request, CancellationToken)

        private async Task<DataTransferResponse?> ResolveDNSOverDataTransfer(IMessageConnection   Connection,
                                                                             DataTransferRequest  Request,
                                                                             CancellationToken    CancellationToken)
        {

            if (OnResolveDNS is not ResolveDNSHandler handler)
                return null;

            if (!ResolveDNSWire.TryParseRequestData(Request.Data, out var queries, out var timeout, out var via, out var error))
                return DataTransferResponse.FormationViolation(Request, error);

            ResolveDNSOutcome outcome;

            try
            {
                outcome = await handler(Connection,
                                        Request.NetworkPath.Source.ToString(),
                                        queries,
                                        timeout,
                                        via,
                                        CancellationToken);
            }
            catch (Exception e)
            {
                return DataTransferResponse.ExceptionOccurred(Request, e);
            }

            return outcome.Answers is IReadOnlyList<Byte[]> answers
                       ? new DataTransferResponse(Request,
                                                  DataTransferStatus.Accepted,
                                                  ResolveDNSWire.ResponseData(answers))
                       : new DataTransferResponse(Request,
                                                  DataTransferStatus.Rejected,
                                                  Result: Result.SignatureError(outcome.Refusal));

        }

        #endregion

    }

}
