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

        #region OnSubscribeDNS / OnPushDNS

        /// <summary>
        /// What answers a SubscribeDNS that comes in as DataTransfer of the
        /// vendor "cloud.charging.open.dns" (white paper "DNS Push for OCPP",
        /// section 4.3) - before, and never by, what answers DataTransfer. Null:
        /// DataTransfer answers it, as before.
        /// </summary>
        public SubscribeDNSHandler? OnSubscribeDNS { get; set; }

        /// <summary>
        /// What takes a PushDNS that comes in as DataTransfer of the vendor
        /// "cloud.charging.open.dns" (white paper "DNS Push for OCPP", section
        /// 4.3) - at the node that dialled, from the node it dialled; before,
        /// and never by, what answers DataTransfer. Null: DataTransfer answers
        /// it, as before.
        /// </summary>
        public PushDNSHandler? OnPushDNS { get; set; }

        #endregion

        #region (private) SubscribeDNSOverDataTransfer(Connection, Request, CancellationToken)

        private async Task<DataTransferResponse?> SubscribeDNSOverDataTransfer(IMessageConnection   Connection,
                                                                               DataTransferRequest  Request,
                                                                               CancellationToken    CancellationToken)
        {

            if (OnSubscribeDNS is not SubscribeDNSHandler handler)
                return null;

            if (!DNSPushWire.TryParseSubscribeDNSRequestData(Request.Data, out var messages, out var error))
                return DataTransferResponse.FormationViolation(Request, error);

            SubscribeDNSOutcome outcome;

            try
            {
                outcome = await handler(Connection,
                                        Request.NetworkPath.Source.ToString(),
                                        messages,
                                        CancellationToken);
            }
            catch (Exception e)
            {
                return DataTransferResponse.ExceptionOccurred(Request, e);
            }

            return outcome.Answers is IReadOnlyList<Byte[]> answers
                       ? new DataTransferResponse(Request,
                                                  DataTransferStatus.Accepted,
                                                  DNSPushWire.ResponseData(answers))
                       : new DataTransferResponse(Request,
                                                  DataTransferStatus.Rejected,
                                                  Result: Result.SignatureError(outcome.Refusal));

        }

        #endregion

        #region (private) PushDNSOverDataTransfer(Connection, Request, CancellationToken)

        private async Task<DataTransferResponse?> PushDNSOverDataTransfer(IMessageConnection   Connection,
                                                                          DataTransferRequest  Request,
                                                                          CancellationToken    CancellationToken)
        {

            if (OnPushDNS is not PushDNSHandler handler)
                return null;

            if (!DNSPushWire.TryParsePushDNSRequestData(Request.Data, out var messages, out var error))
                return DataTransferResponse.FormationViolation(Request, error);

            PushDNSOutcome outcome;

            try
            {
                outcome = await handler(Connection,
                                        Request.NetworkPath.Source.ToString(),
                                        messages,
                                        CancellationToken);
            }
            catch (Exception e)
            {
                return DataTransferResponse.ExceptionOccurred(Request, e);
            }

            return outcome.Accepted
                       ? new DataTransferResponse(Request,
                                                  DataTransferStatus.Accepted)
                       : new DataTransferResponse(Request,
                                                  DataTransferStatus.Rejected,
                                                  Result: Result.SignatureError(outcome.Refusal ?? "The DNS Push messages were not taken."));

        }

        #endregion

    }

}
