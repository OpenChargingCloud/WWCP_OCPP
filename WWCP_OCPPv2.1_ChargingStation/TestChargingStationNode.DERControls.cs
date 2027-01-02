/*
 * Copyright (c) 2014-2027 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The DER controls of the charging station (R04, R05).
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region Properties

        /// <summary>
        /// The DER controls the CSMS has set.
        /// </summary>
        public ChargingStationDERControls  DERControls    { get; }

        #endregion


        #region (private) WireDERControls()

        private void WireDERControls()
        {

            #region OnSetDERControl

            OCPP.IN.OnSetDERControl += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                var (status, reason, supersededIds) = DERControls.Set(request);

                AfterTheResponse(request, DERControls.Update);

                return Task.FromResult(
                           new SetDERControlResponse(
                               request,
                               status,
                               supersededIds,
                               reason
                           )
                       );

            };

            OCPP.OUT.OnSetDERControlResponseSent   += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnGetDERControl

            OCPP.IN.OnGetDERControl += (timestamp,
                                        sender,
                                        connection,
                                        request,
                                        ct) => {

                var (status, controls) = DERControls.Find(request);

                AfterTheResponse(
                    request,
                    async () => {
                        await DERControls.Report(request.GetDERControlRequestId, controls);
                        await DERControls.Update();
                    }
                );

                return Task.FromResult(
                           new GetDERControlResponse(
                               request,
                               status
                           )
                       );

            };

            OCPP.OUT.OnGetDERControlResponseSent   += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => ResponseSent(request, sentMessageResult);

            #endregion

            #region OnClearDERControl

            OCPP.IN.OnClearDERControl += (timestamp,
                                          sender,
                                          connection,
                                          request,
                                          ct) => {

                var status = DERControls.Clear(request);

                AfterTheResponse(request, DERControls.Update);

                return Task.FromResult(
                           new ClearDERControlResponse(
                               request,
                               status
                           )
                       );

            };

            OCPP.OUT.OnClearDERControlResponseSent += (timestamp, sender, connection, request, response, runtime, sentMessageResult, ct)
                => ResponseSent(request, sentMessageResult);

            #endregion

        }

        #endregion

    }

}
