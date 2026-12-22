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

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    public partial class OCPPWebSocketAdapterOUT
    {

        #region SetKeyDictionary(Request)

        /// <summary>
        /// Send a native SetKeyDictionary request and, once the peer responds Accepted,
        /// synchronize this node's outgoing/incoming CBOR edge state for the peer.
        /// </summary>
        public async Task<SetKeyDictionaryResponse> SetKeyDictionary(SetKeyDictionaryRequest Request)
        {

            try
            {

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out var signingErrors))
                {
                    return SetKeyDictionaryResponse.SignatureError(Request, signingErrors);
                }

                var sendState = await SendJSONRequestAndWait(
                                          OCPP_JSONRequestMessage.FromRequest(
                                              Request,
                                              Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer)
                                          )
                                      );

                if (sendState.IsValidJSONResponse(Request, out var jsonResponse) &&
                    SetKeyDictionaryResponse.TryParse(Request,
                                                      jsonResponse,
                                                      sendState.DestinationReceived,
                                                      sendState.NetworkPathReceived,
                                                      out var response,
                                                      out var parseError,
                                                      sendState.ResponseTimestamp))
                {

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                            out var verifyError,
                            ReceivedJSON: jsonResponse))
                    {
                        return SetKeyDictionaryResponse.SignatureError(Request, verifyError);
                    }

                    // Race-free sender-side activation: only update our edge state AFTER the peer accepted!
                    if (response.Status == GenericStatus.Accepted)
                        SyncSenderAfterSetKeyDictionary(Request, response, sendState.WebSocketConnectionReceived);

                    return response;

                }

                return new SetKeyDictionaryResponse(Request, GenericStatus.Rejected, Result: Result.FromSendRequestState(sendState));

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(SetKeyDictionary), e);
                return SetKeyDictionaryResponse.Failed(Request, Result.FromException(e));
            }

        }

        private void SyncSenderAfterSetKeyDictionary(SetKeyDictionaryRequest   Request,
                                                     SetKeyDictionaryResponse  Response,
                                                     IMessageConnection?       Connection)
        {

            var edge     = parentNetworkingNode.OCPP.CBOR;
            var peer     = Request.Destination.Next;
            var activate = Request.Activate ?? true;

            if (Request.Keys is not null)
            {
                var dict = new CBORKeyDictionary(Request.Keys);
                edge.TryInstallKeyDictionary(dict, Connection, peer, activate, out _);
            }
            else if (Request.DictionaryId is not null)
            {
                edge.TryActivateKeyDictionary(Request.DictionaryId, Connection, peer, out _);
            }
            else
            {
                edge.DeactivateKeyDictionary(Connection, peer);
            }

        }

        #endregion

        #region ListKeyDictionaries(Request)

        /// <summary>
        /// Send a native ListKeyDictionaries request.
        /// </summary>
        public async Task<ListKeyDictionariesResponse> ListKeyDictionaries(ListKeyDictionariesRequest Request)
        {

            try
            {

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out var signingErrors))
                {
                    return ListKeyDictionariesResponse.SignatureError(Request, signingErrors);
                }

                var sendState = await SendJSONRequestAndWait(
                                          OCPP_JSONRequestMessage.FromRequest(
                                              Request,
                                              Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer)
                                          )
                                      );

                if (sendState.IsValidJSONResponse(Request, out var jsonResponse) &&
                    ListKeyDictionariesResponse.TryParse(Request,
                                                         jsonResponse,
                                                         sendState.DestinationReceived,
                                                         sendState.NetworkPathReceived,
                                                         out var response,
                                                         out _,
                                                         sendState.ResponseTimestamp))
                {

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                            out var verifyError,
                            ReceivedJSON: jsonResponse))
                    {
                        return ListKeyDictionariesResponse.SignatureError(Request, verifyError);
                    }

                    return response;

                }

                return new ListKeyDictionariesResponse(Request, [], Result: Result.FromSendRequestState(sendState));

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(ListKeyDictionaries), e);
                return ListKeyDictionariesResponse.Failed(Request, Result.FromException(e));
            }

        }

        #endregion

        #region GetKeyDictionary(Request)

        /// <summary>
        /// Send a native GetKeyDictionary request.
        /// </summary>
        public async Task<GetKeyDictionaryResponse> GetKeyDictionary(GetKeyDictionaryRequest Request)
        {

            try
            {

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out var signingErrors))
                {
                    return GetKeyDictionaryResponse.SignatureError(Request, signingErrors);
                }

                var sendState = await SendJSONRequestAndWait(
                                          OCPP_JSONRequestMessage.FromRequest(
                                              Request,
                                              Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer)
                                          )
                                      );

                if (sendState.IsValidJSONResponse(Request, out var jsonResponse) &&
                    GetKeyDictionaryResponse.TryParse(Request,
                                                      jsonResponse,
                                                      sendState.DestinationReceived,
                                                      sendState.NetworkPathReceived,
                                                      out var response,
                                                      out _,
                                                      sendState.ResponseTimestamp))
                {

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                            out var verifyError,
                            ReceivedJSON: jsonResponse))
                    {
                        return GetKeyDictionaryResponse.SignatureError(Request, verifyError);
                    }

                    return response;

                }

                return new GetKeyDictionaryResponse(Request, GenericStatus.Rejected, Result: Result.FromSendRequestState(sendState));

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(GetKeyDictionary), e);
                return GetKeyDictionaryResponse.Failed(Request, Result.FromException(e));
            }

        }

        #endregion

        #region RemoveKeyDictionary(Request)

        /// <summary>
        /// Send a native RemoveKeyDictionary request and, once Accepted, deactivate
        /// that dictionary on this side if it was active for the target peer.
        /// </summary>
        public async Task<RemoveKeyDictionaryResponse> RemoveKeyDictionary(RemoveKeyDictionaryRequest Request)
        {

            try
            {

                if (!parentNetworkingNode.OCPP.SignaturePolicy.SignRequestMessage(
                        Request,
                        Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out var signingErrors))
                {
                    return RemoveKeyDictionaryResponse.SignatureError(Request, signingErrors);
                }

                var sendState = await SendJSONRequestAndWait(
                                          OCPP_JSONRequestMessage.FromRequest(
                                              Request,
                                              Request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer)
                                          )
                                      );

                if (sendState.IsValidJSONResponse(Request, out var jsonResponse) &&
                    RemoveKeyDictionaryResponse.TryParse(Request,
                                                         jsonResponse,
                                                         sendState.DestinationReceived,
                                                         sendState.NetworkPathReceived,
                                                         out var response,
                                                         out _,
                                                         sendState.ResponseTimestamp))
                {

                    if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyResponseMessage(
                            response,
                            response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                            out var verifyError,
                            ReceivedJSON: jsonResponse))
                    {
                        return RemoveKeyDictionaryResponse.SignatureError(Request, verifyError);
                    }

                    if (response.Status == GenericStatus.Accepted)
                    {
                        var edge   = parentNetworkingNode.OCPP.CBOR;
                        var active = edge.GetKeyDictionary(sendState.WebSocketConnectionReceived, Request.Destination.Next);

                        if (active is not null && String.Equals(active.Id, Request.DictionaryId, StringComparison.OrdinalIgnoreCase))
                            edge.DeactivateKeyDictionary(sendState.WebSocketConnectionReceived, Request.Destination.Next);
                    }

                    return response;

                }

                return new RemoveKeyDictionaryResponse(Request, GenericStatus.Rejected, Result: Result.FromSendRequestState(sendState));

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(RemoveKeyDictionary), e);
                return RemoveKeyDictionaryResponse.Failed(Request, Result.FromException(e));
            }

        }

        #endregion

    }

}
