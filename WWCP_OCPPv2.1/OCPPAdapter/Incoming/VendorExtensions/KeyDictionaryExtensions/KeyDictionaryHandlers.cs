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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.Messaging;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPP.WebSockets;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.NetworkingNode
{

    #region Delegates

    public delegate Task<SetKeyDictionaryResponse>    OnSetKeyDictionaryDelegate   (DateTimeOffset Timestamp, IEventSender Sender, IMessageConnection Connection, SetKeyDictionaryRequest    Request, CancellationToken CancellationToken);
    public delegate Task<ListKeyDictionariesResponse> OnListKeyDictionariesDelegate(DateTimeOffset Timestamp, IEventSender Sender, IMessageConnection Connection, ListKeyDictionariesRequest Request, CancellationToken CancellationToken);
    public delegate Task<GetKeyDictionaryResponse>    OnGetKeyDictionaryDelegate   (DateTimeOffset Timestamp, IEventSender Sender, IMessageConnection Connection, GetKeyDictionaryRequest    Request, CancellationToken CancellationToken);
    public delegate Task<RemoveKeyDictionaryResponse> OnRemoveKeyDictionaryDelegate(DateTimeOffset Timestamp, IEventSender Sender, IMessageConnection Connection, RemoveKeyDictionaryRequest Request, CancellationToken CancellationToken);

    #endregion

    public partial class OCPPWebSocketAdapterIN
    {

        // Wired via reflection by OCPPWebSocketAdapterIN!

        #region Receive_SetKeyDictionary

        public event OnSetKeyDictionaryDelegate? OnSetKeyDictionary;

        public async Task<OCPP_Response>
            Receive_SetKeyDictionary(DateTimeOffset      RequestTimestamp,
                                     IMessageConnection  WebSocketConnection,
                                     SourceRouting       Destination,
                                     NetworkPath         NetworkPath,
                                     EventTracking_Id    EventTrackingId,
                                     Request_Id          RequestId,
                                     JObject             JSONRequest,
                                     CancellationToken   CancellationToken)
        {

            try
            {

                if (!SetKeyDictionaryRequest.TryParse(JSONRequest,
                                                      RequestId,
                                                      Destination,
                                                      NetworkPath,
                                                      out var request,
                                                      out var errorResponse,
                                                      RequestTimestamp,
                                                      parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                      EventTrackingId))
                {
                    return OCPP_Response.CouldNotParse(EventTrackingId, RequestId, nameof(Receive_SetKeyDictionary)[8..], JSONRequest, errorResponse);
                }

                SetKeyDictionaryResponse? response = null;

                if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection:   ConnectionRightsOf(WebSocketConnection)))
                {
                    response = SetKeyDictionaryResponse.SignatureError(request, errorResponse);
                }

                response ??= await CallProcessor(
                                       OnSetKeyDictionary,
                                       filter => filter.Invoke(Now, parentNetworkingNode, WebSocketConnection, request, CancellationToken)
                                   );

                response ??= HandleSetKeyDictionaryDefault(WebSocketConnection, request);

                if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                    return securityError;

                parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                    response,
                    response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                    out _
                );

                return OCPP_Response.JSONResponse(
                           EventTrackingId,
                           SourceRouting.To(NetworkPath.Source),
                           NetworkPath.From(parentNetworkingNode.Id),
                           RequestId,
                           response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                           null,
                           CancellationToken
                       );

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(Receive_SetKeyDictionary), e);
                return OCPP_Response.ExceptionOccurred(EventTrackingId, RequestId, nameof(Receive_SetKeyDictionary)[8..], JSONRequest, e);
            }

        }

        private SetKeyDictionaryResponse HandleSetKeyDictionaryDefault(IMessageConnection       Connection,
                                                                       SetKeyDictionaryRequest  Request)
        {

            var edge     = parentNetworkingNode.OCPP.CBOR;
            var peer     = Request.NetworkPath.Length > 0 ? (NetworkingNode_Id?) Request.NetworkPath.Source : null;
            var activate = Request.Activate ?? true;

            // Case 1: keys supplied -> build dictionary (ID = SHA-256 of deterministic CBOR keys), verify optional hash, install & optionally activate.
            if (Request.Keys is not null)
            {

                CBORKeyDictionary dict;
                try
                {
                    dict = new CBORKeyDictionary(Request.Keys);
                }
                catch (ArgumentException e)
                {
                    return SetKeyDictionaryResponse.Rejected(Request, "InvalidValue", e.Message);
                }

                if (Request.DictionaryId is not null &&
                    !String.Equals(Request.DictionaryId, dict.Id, StringComparison.OrdinalIgnoreCase))
                {
                    return SetKeyDictionaryResponse.Rejected(Request, "HashMismatch", $"Declared dictionaryId '{Request.DictionaryId}' does not match SHA-256 '{dict.Id}'.");
                }

                if (!edge.TryInstallKeyDictionary(dict, Connection, peer, activate, out var cacheError))
                    return SetKeyDictionaryResponse.Rejected(Request, "CacheFull", cacheError);

                return SetKeyDictionaryResponse.Accepted(Request, dict.Id);

            }

            // Case 2: dictionaryId alone -> activate already-cached dictionary by SHA-256 id.
            if (Request.DictionaryId is not null)
            {

                if (!edge.TryActivateKeyDictionary(Request.DictionaryId, Connection, peer, out var existing))
                    return SetKeyDictionaryResponse.Rejected(Request, "NotFound", $"No cached CBOR key dictionary with id '{Request.DictionaryId}'.");

                return SetKeyDictionaryResponse.Accepted(Request, existing.Id);

            }

            // Case 3: neither keys nor dictionaryId -> deactivate compaction on this connection (revert to canonical text keys).
            edge.DeactivateKeyDictionary(Connection, peer);
            return SetKeyDictionaryResponse.Accepted(Request, null);

        }

        #endregion

        #region Receive_ListKeyDictionaries

        public event OnListKeyDictionariesDelegate? OnListKeyDictionaries;

        public async Task<OCPP_Response>
            Receive_ListKeyDictionaries(DateTimeOffset      RequestTimestamp,
                                        IMessageConnection  WebSocketConnection,
                                        SourceRouting       Destination,
                                        NetworkPath         NetworkPath,
                                        EventTracking_Id    EventTrackingId,
                                        Request_Id          RequestId,
                                        JObject             JSONRequest,
                                        CancellationToken   CancellationToken)
        {

            try
            {

                if (!ListKeyDictionariesRequest.TryParse(JSONRequest,
                                                         RequestId,
                                                         Destination,
                                                         NetworkPath,
                                                         out var request,
                                                         out var errorResponse,
                                                         RequestTimestamp,
                                                         parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                         EventTrackingId))
                {
                    return OCPP_Response.CouldNotParse(EventTrackingId, RequestId, nameof(Receive_ListKeyDictionaries)[8..], JSONRequest, errorResponse);
                }

                ListKeyDictionariesResponse? response = null;

                if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection:   ConnectionRightsOf(WebSocketConnection)))
                {
                    response = ListKeyDictionariesResponse.SignatureError(request, errorResponse);
                }

                response ??= await CallProcessor(
                                       OnListKeyDictionaries,
                                       filter => filter.Invoke(Now, parentNetworkingNode, WebSocketConnection, request, CancellationToken)
                                   );

                if (response is null)
                {
                    var peer              = request.NetworkPath.Length > 0 ? (NetworkingNode_Id?) request.NetworkPath.Source : null;
                    var (activeId, dicts) = parentNetworkingNode.OCPP.CBOR.ListKeyDictionaries(WebSocketConnection, peer);
                    response              = new ListKeyDictionariesResponse(request, dicts, activeId);
                }

                if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                    return securityError;

                parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                    response,
                    response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                    out _
                );

                return OCPP_Response.JSONResponse(
                           EventTrackingId,
                           SourceRouting.To(NetworkPath.Source),
                           NetworkPath.From(parentNetworkingNode.Id),
                           RequestId,
                           response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                           null,
                           CancellationToken
                       );

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(Receive_ListKeyDictionaries), e);
                return OCPP_Response.ExceptionOccurred(EventTrackingId, RequestId, nameof(Receive_ListKeyDictionaries)[8..], JSONRequest, e);
            }

        }

        #endregion

        #region Receive_GetKeyDictionary

        public event OnGetKeyDictionaryDelegate? OnGetKeyDictionary;

        public async Task<OCPP_Response>
            Receive_GetKeyDictionary(DateTimeOffset      RequestTimestamp,
                                     IMessageConnection  WebSocketConnection,
                                     SourceRouting       Destination,
                                     NetworkPath         NetworkPath,
                                     EventTracking_Id    EventTrackingId,
                                     Request_Id          RequestId,
                                     JObject             JSONRequest,
                                     CancellationToken   CancellationToken)
        {

            try
            {

                if (!GetKeyDictionaryRequest.TryParse(JSONRequest,
                                                      RequestId,
                                                      Destination,
                                                      NetworkPath,
                                                      out var request,
                                                      out var errorResponse,
                                                      RequestTimestamp,
                                                      parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                      EventTrackingId))
                {
                    return OCPP_Response.CouldNotParse(EventTrackingId, RequestId, nameof(Receive_GetKeyDictionary)[8..], JSONRequest, errorResponse);
                }

                GetKeyDictionaryResponse? response = null;

                if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection:   ConnectionRightsOf(WebSocketConnection)))
                {
                    response = GetKeyDictionaryResponse.SignatureError(request, errorResponse);
                }

                response ??= await CallProcessor(
                                       OnGetKeyDictionary,
                                       filter => filter.Invoke(Now, parentNetworkingNode, WebSocketConnection, request, CancellationToken)
                                   );

                if (response is null)
                {
                    response = parentNetworkingNode.OCPP.CBOR.TryGetKeyDictionary(request.DictionaryId, out var dict)
                                   ? GetKeyDictionaryResponse.Accepted(request, dict)
                                   : GetKeyDictionaryResponse.Rejected(request, "NotFound", $"No cached CBOR key dictionary with id '{request.DictionaryId}'.");
                }

                if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                    return securityError;

                parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                    response,
                    response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                    out _
                );

                return OCPP_Response.JSONResponse(
                           EventTrackingId,
                           SourceRouting.To(NetworkPath.Source),
                           NetworkPath.From(parentNetworkingNode.Id),
                           RequestId,
                           response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                           null,
                           CancellationToken
                       );

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(Receive_GetKeyDictionary), e);
                return OCPP_Response.ExceptionOccurred(EventTrackingId, RequestId, nameof(Receive_GetKeyDictionary)[8..], JSONRequest, e);
            }

        }

        #endregion

        #region Receive_RemoveKeyDictionary

        public event OnRemoveKeyDictionaryDelegate? OnRemoveKeyDictionary;

        public async Task<OCPP_Response>
            Receive_RemoveKeyDictionary(DateTimeOffset      RequestTimestamp,
                                        IMessageConnection  WebSocketConnection,
                                        SourceRouting       Destination,
                                        NetworkPath         NetworkPath,
                                        EventTracking_Id    EventTrackingId,
                                        Request_Id          RequestId,
                                        JObject             JSONRequest,
                                        CancellationToken   CancellationToken)
        {

            try
            {

                if (!RemoveKeyDictionaryRequest.TryParse(JSONRequest,
                                                         RequestId,
                                                         Destination,
                                                         NetworkPath,
                                                         out var request,
                                                         out var errorResponse,
                                                         RequestTimestamp,
                                                         parentNetworkingNode.OCPP.DefaultRequestTimeout,
                                                         EventTrackingId))
                {
                    return OCPP_Response.CouldNotParse(EventTrackingId, RequestId, nameof(Receive_RemoveKeyDictionary)[8..], JSONRequest, errorResponse);
                }

                RemoveKeyDictionaryResponse? response = null;

                if (!parentNetworkingNode.OCPP.SignaturePolicy.VerifyRequestMessage(
                        request,
                        request.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                        out errorResponse,
                        ReceivedJSON: JSONRequest,
                        Connection:   ConnectionRightsOf(WebSocketConnection)))
                {
                    response = RemoveKeyDictionaryResponse.SignatureError(request, errorResponse);
                }

                response ??= await CallProcessor(
                                       OnRemoveKeyDictionary,
                                       filter => filter.Invoke(Now, parentNetworkingNode, WebSocketConnection, request, CancellationToken)
                                   );

                if (response is null)
                {
                    var peer = request.NetworkPath.Length > 0 ? (NetworkingNode_Id?) request.NetworkPath.Source : null;

                    if (parentNetworkingNode.OCPP.CBOR.TryRemoveKeyDictionary(request.DictionaryId, WebSocketConnection, peer, out var inUseElsewhere))
                        response = RemoveKeyDictionaryResponse.Accepted(request);
                    else if (inUseElsewhere)
                        response = RemoveKeyDictionaryResponse.Rejected(request, "InUse", $"CBOR key dictionary '{request.DictionaryId}' is currently active on another connection.");
                    else
                        response = RemoveKeyDictionaryResponse.Rejected(request, "NotFound", $"No cached CBOR key dictionary with id '{request.DictionaryId}'.");
                }

                if (SecurityErrorFor(response.Result, EventTrackingId, NetworkPath, RequestId) is OCPP_Response securityError)
                    return securityError;

                parentNetworkingNode.OCPP.SignaturePolicy.SignResponseMessage(
                    response,
                    response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                    out _
                );

                return OCPP_Response.JSONResponse(
                           EventTrackingId,
                           SourceRouting.To(NetworkPath.Source),
                           NetworkPath.From(parentNetworkingNode.Id),
                           RequestId,
                           response.ToJSON(null, parentNetworkingNode.OCPP.CustomSignatureSerializer, parentNetworkingNode.OCPP.CustomCustomDataSerializer),
                           null,
                           CancellationToken
                       );

            }
            catch (Exception e)
            {
                await HandleErrors(nameof(Receive_RemoveKeyDictionary), e);
                return OCPP_Response.ExceptionOccurred(EventTrackingId, RequestId, nameof(Receive_RemoveKeyDictionary)[8..], JSONRequest, e);
            }

        }

        #endregion

    }

}
