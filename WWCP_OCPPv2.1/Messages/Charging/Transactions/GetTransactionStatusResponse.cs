/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The GetTransactionStatus response.
    /// </summary>
    public class GetTransactionStatusResponse : AResponse<GetTransactionStatusRequest,
                                                          GetTransactionStatusResponse>,
                                                IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/getTransactionStatusResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Whether there are still message to be delivered.
        /// </summary>
        [Mandatory]
        public Boolean        MessagesInQueue     { get; }

        /// <summary>
        /// The optional indication whether the transaction is still ongoing.
        /// </summary>
        [Optional]
        public Boolean?       OngoingIndicator    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new GetTransactionStatus response.
        /// </summary>
        /// <param name="Request">The reset request leading to this response.</param>
        /// <param name="MessagesInQueue">Whether there are still message to be delivered.</param>
        /// <param name="OngoingIndicator">An optional indication whether the transaction is still ongoing.</param>
        /// 
        /// <param name="Result">The machine-readable result code.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message.</param>
        /// 
        /// <param name="Destination">The destination identification of the message within the overlay network.</param>
        /// <param name="NetworkPath">The networking path of the message through the overlay network.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to be used for signing this message.</param>
        /// <param name="SignInfos">An optional enumeration of information to be used for signing this message.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures of this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public GetTransactionStatusResponse(GetTransactionStatusRequest  Request,
                                            Boolean                      MessagesInQueue,
                                            Boolean?                     OngoingIndicator      = null,

                                            Result?                      Result                = null,
                                            DateTimeOffset?              ResponseTimestamp     = null,

                                            SourceRouting?               Destination           = null,
                                            NetworkPath?                 NetworkPath           = null,

                                            IEnumerable<KeyPair>?        SignKeys              = null,
                                            IEnumerable<SignInfo>?       SignInfos             = null,
                                            IEnumerable<Signature>?      Signatures            = null,

                                            CustomData?                  CustomData            = null,

                                            SerializationFormats?        SerializationFormat   = null,
                                            CancellationToken            CancellationToken     = default)

            : base(Request,
                   Result ?? Result.OK(),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            this.MessagesInQueue   = MessagesInQueue;
            this.OngoingIndicator  = OngoingIndicator;

            unchecked
            {

                hashCode = this.MessagesInQueue.  GetHashCode()       * 5 ^
                          (this.OngoingIndicator?.GetHashCode() ?? 0) * 3 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:GetTransactionStatusResponse",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "CustomDataType": {
        //             "description": "This class does not get 'AdditionalProperties = false' in the schema generation, so it can be extended with arbitrary JSON properties to allow adding custom data.",
        //             "javaType": "CustomData",
        //             "type": "object",
        //             "properties": {
        //                 "vendorId": {
        //                     "type": "string",
        //                     "maxLength": 255
        //                 }
        //             },
        //             "required": [
        //                 "vendorId"
        //             ]
        //         }
        //     },
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "ongoingIndicator": {
        //             "description": "Whether the transaction is still ongoing.",
        //             "type": "boolean"
        //         },
        //         "messagesInQueue": {
        //             "description": "Whether there are still message to be delivered.",
        //             "type": "boolean"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "messagesInQueue"
        //     ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a GetTransactionStatus response.
        /// </summary>
        /// <param name="Request">The reset request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomGetTransactionStatusResponseParser">A delegate to parse custom GetTransactionStatus responses.</param>
        public static GetTransactionStatusResponse Parse(GetTransactionStatusRequest                                 Request,
                                                         JObject                                                     JSON,
                                                         SourceRouting                                               Destination,
                                                         NetworkPath                                                 NetworkPath,
                                                         DateTimeOffset?                                             ResponseTimestamp                          = null,
                                                         CustomJObjectParserDelegate<GetTransactionStatusResponse>?  CustomGetTransactionStatusResponseParser   = null,
                                                         CustomJObjectParserDelegate<Signature>?                     CustomSignatureParser                      = null,
                                                         CustomJObjectParserDelegate<CustomData>?                    CustomCustomDataParser                     = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var getTransactionStatusResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomGetTransactionStatusResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return getTransactionStatusResponse;
            }

            throw new ArgumentException("The given JSON representation of a GetTransactionStatus response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out GetTransactionStatusResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a GetTransactionStatus response.
        /// </summary>
        /// <param name="Request">The reset request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="GetTransactionStatusResponse">The parsed GetTransactionStatus response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomGetTransactionStatusResponseParser">A delegate to parse custom GetTransactionStatus responses.</param>
        public static Boolean TryParse(GetTransactionStatusRequest                                 Request,
                                       JObject                                                     JSON,
                                       SourceRouting                                               Destination,
                                       NetworkPath                                                 NetworkPath,
                                       [NotNullWhen(true)]  out GetTransactionStatusResponse?      GetTransactionStatusResponse,
                                       [NotNullWhen(false)] out String?                            ErrorResponse,
                                       DateTimeOffset?                                             ResponseTimestamp                          = null,
                                       CustomJObjectParserDelegate<GetTransactionStatusResponse>?  CustomGetTransactionStatusResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?                     CustomSignatureParser                      = null,
                                       CustomJObjectParserDelegate<CustomData>?                    CustomCustomDataParser                     = null)
        {

            try
            {

                GetTransactionStatusResponse = null;

                #region MessagesInQueue     [mandatory]

                if (!JSON.ParseMandatory("messagesInQueue",
                                         "messages in queue",
                                         out Boolean MessagesInQueue,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region OngoingIndicator    [optional]

                if (JSON.ParseOptional("ongoingIndicator",
                                       "ongoing indicator",
                                       out Boolean? OngoingIndicator,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures          [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> Signatures,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region CustomData          [optional]

                if (JSON.ParseOptionalJSON("customData",
                                           "custom data",
                                           WWCP.CustomData.TryParse,
                                           out CustomData? CustomData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                GetTransactionStatusResponse = new GetTransactionStatusResponse(

                                                   Request,
                                                   MessagesInQueue,
                                                   OngoingIndicator,

                                                   null,
                                                   ResponseTimestamp,

                                                   Destination,
                                                   NetworkPath,

                                                   null,
                                                   null,
                                                   Signatures,

                                                   CustomData

                                               );

                if (CustomGetTransactionStatusResponseParser is not null)
                    GetTransactionStatusResponse = CustomGetTransactionStatusResponseParser(JSON,
                                                                                            GetTransactionStatusResponse);

                return true;

            }
            catch (Exception e)
            {
                GetTransactionStatusResponse  = null;
                ErrorResponse                 = "The given JSON representation of a GetTransactionStatus response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGetTransactionStatusResponseSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGetTransactionStatusResponseSerializer">A delegate to serialize custom GetTransactionStatus responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                         IncludeJSONLDContext                           = false,
                              CustomJObjectSerializerDelegate<GetTransactionStatusResponse>?  CustomGetTransactionStatusResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                     CustomSignatureSerializer                      = null,
                              CustomJObjectSerializerDelegate<CustomData>?                    CustomCustomDataSerializer                     = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",           DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("messagesInQueue",    MessagesInQueue),

                           OngoingIndicator is not null
                               ? new JProperty("ongoingIndicator",   OngoingIndicator)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",         new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                                CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",         CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGetTransactionStatusResponseSerializer is not null
                       ? CustomGetTransactionStatusResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out GetTransactionStatusResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a GetTransactionStatus response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="GetTransactionStatusResponse">The GetTransactionStatus response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomGetTransactionStatusResponseParser">A delegate to read custom GetTransactionStatus responses.</param>
        public static Boolean TryParseCBOR(GetTransactionStatusRequest                              Request,
                                           CBORValue                                                CBOR,
                                           SourceRouting                                            Destination,
                                           NetworkPath                                              NetworkPath,
                                           [NotNullWhen(true)]  out GetTransactionStatusResponse?   GetTransactionStatusResponse,
                                           [NotNullWhen(false)] out String?                         ErrorResponse,
                                           DateTimeOffset?                                          ResponseTimestamp                          = null,
                                           CustomCBORParserDelegate<GetTransactionStatusResponse>?  CustomGetTransactionStatusResponseParser   = null)
        {

            try
            {

                GetTransactionStatusResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a GetTransactionStatus response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryBoolean("messagesInQueue",
                                       "messages in queue",
                                       out var MessagesInQueue,
                                       out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalBoolean("ongoingIndicator",
                                       "ongoing indicator",
                                       out var OngoingIndicator,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Signature>("signatures",
                                               "cryptographic signatures",
                                               OCPPCBORExtensions.TryParseSignature,
                                               out var Signatures,
                                               out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                GetTransactionStatusResponse = new GetTransactionStatusResponse(

                                                   Request,
                                                   MessagesInQueue,
                                                   OngoingIndicator,

                                                   null,
                                                   ResponseTimestamp,

                                                   Destination,
                                                   NetworkPath,

                                                   null,
                                                   null,
                                                   Signatures,

                                                   CustomData

                                               );

                if (CustomGetTransactionStatusResponseParser is not null)
                    GetTransactionStatusResponse = CustomGetTransactionStatusResponseParser(CBOR,
                                                                                           GetTransactionStatusResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                GetTransactionStatusResponse = null;
                ErrorResponse = "The given CBOR representation of a GetTransactionStatus response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGetTransactionStatusResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this GetTransactionStatus response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGetTransactionStatusResponseSerializer">A delegate to serialize custom GetTransactionStatus responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<GetTransactionStatusResponse>? CustomGetTransactionStatusResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("messagesInQueue",           CBORValue.FromBoolean(MessagesInQueue)),
                           ("ongoingIndicator",          OCPPCBORExtensions.Flag(OngoingIndicator)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomGetTransactionStatusResponseSerializer is not null
                       ? CustomGetTransactionStatusResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The GetTransactionStatus failed because of a request error.
        /// </summary>
        /// <param name="Request">The GetTransactionStatus request.</param>
        public static GetTransactionStatusResponse RequestError(GetTransactionStatusRequest  Request,
                                                                EventTracking_Id             EventTrackingId,
                                                                ResultCode                   ErrorCode,
                                                                String?                      ErrorDescription    = null,
                                                                JObject?                     ErrorDetails        = null,
                                                                DateTimeOffset?              ResponseTimestamp   = null,

                                                                SourceRouting?               Destination         = null,
                                                                NetworkPath?                 NetworkPath         = null,

                                                                IEnumerable<KeyPair>?        SignKeys            = null,
                                                                IEnumerable<SignInfo>?       SignInfos           = null,
                                                                IEnumerable<Signature>?      Signatures          = null,

                                                                CustomData?                  CustomData          = null)

            => new (

                   Request,
                   false,
                   null,
                   Result.FromErrorResponse(
                       ErrorCode,
                       ErrorDescription,
                       ErrorDetails
                   ),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData

               );


        /// <summary>
        /// The GetTransactionStatus failed.
        /// </summary>
        /// <param name="Request">The GetTransactionStatus request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetTransactionStatusResponse FormationViolation(GetTransactionStatusRequest  Request,
                                                                      String                       ErrorDescription)

            => new (Request,
                    false,
                    Result: Result.FormationViolation(
                                $"Invalid data format: {ErrorDescription}"
                            ));


        /// <summary>
        /// The GetTransactionStatus failed.
        /// </summary>
        /// <param name="Request">The GetTransactionStatus request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static GetTransactionStatusResponse SignatureError(GetTransactionStatusRequest  Request,
                                                                  String                       ErrorDescription)

            => new (Request,
                    false,
                    Result: Result.SignatureError(
                                $"Invalid signature(s): {ErrorDescription}"
                            ));


        /// <summary>
        /// The GetTransactionStatus failed.
        /// </summary>
        /// <param name="Request">The GetTransactionStatus request.</param>
        /// <param name="Description">An optional error description.</param>
        public static GetTransactionStatusResponse Failed(GetTransactionStatusRequest  Request,
                                                          String?                      Description   = null)

            => new (Request,
                    false,
                    Result: Result.Server(Description));


        /// <summary>
        /// The GetTransactionStatus failed because of an exception.
        /// </summary>
        /// <param name="Request">The GetTransactionStatus request.</param>
        /// <param name="Exception">The exception.</param>
        public static GetTransactionStatusResponse ExceptionOccurred(GetTransactionStatusRequest  Request,
                                                                    Exception                    Exception)

            => new (Request,
                    false,
                    Result: Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (GetTransactionStatusResponse1, GetTransactionStatusResponse2)

        /// <summary>
        /// Compares two GetTransactionStatus responses for equality.
        /// </summary>
        /// <param name="GetTransactionStatusResponse1">A GetTransactionStatus response.</param>
        /// <param name="GetTransactionStatusResponse2">Another GetTransactionStatus response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (GetTransactionStatusResponse? GetTransactionStatusResponse1,
                                           GetTransactionStatusResponse? GetTransactionStatusResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(GetTransactionStatusResponse1, GetTransactionStatusResponse2))
                return true;

            // If one is null, but not both, return false.
            if (GetTransactionStatusResponse1 is null || GetTransactionStatusResponse2 is null)
                return false;

            return GetTransactionStatusResponse1.Equals(GetTransactionStatusResponse2);

        }

        #endregion

        #region Operator != (GetTransactionStatusResponse1, GetTransactionStatusResponse2)

        /// <summary>
        /// Compares two GetTransactionStatus responses for inequality.
        /// </summary>
        /// <param name="GetTransactionStatusResponse1">A GetTransactionStatus response.</param>
        /// <param name="GetTransactionStatusResponse2">Another GetTransactionStatus response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (GetTransactionStatusResponse? GetTransactionStatusResponse1,
                                           GetTransactionStatusResponse? GetTransactionStatusResponse2)

            => !(GetTransactionStatusResponse1 == GetTransactionStatusResponse2);

        #endregion

        #endregion

        #region IEquatable<GetTransactionStatusResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two GetTransactionStatus responses for equality.
        /// </summary>
        /// <param name="Object">A GetTransactionStatus response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is GetTransactionStatusResponse getTransactionStatusResponse &&
                   Equals(getTransactionStatusResponse);

        #endregion

        #region Equals(GetTransactionStatusResponse)

        /// <summary>
        /// Compares two GetTransactionStatus responses for equality.
        /// </summary>
        /// <param name="GetTransactionStatusResponse">A GetTransactionStatus response to compare with.</param>
        public override Boolean Equals(GetTransactionStatusResponse? GetTransactionStatusResponse)

            => GetTransactionStatusResponse is not null &&

               MessagesInQueue.Equals(GetTransactionStatusResponse.MessagesInQueue) &&

            ((!OngoingIndicator.HasValue && !GetTransactionStatusResponse.OngoingIndicator.HasValue) ||
               OngoingIndicator.HasValue &&  GetTransactionStatusResponse.OngoingIndicator.HasValue && OngoingIndicator.Value.Equals(GetTransactionStatusResponse.OngoingIndicator.Value)) &&

               base.    GenericEquals(GetTransactionStatusResponse);

        #endregion

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(

                   MessagesInQueue
                       ? "Messages in queue"
                       : "No messages in queue",

                   OngoingIndicator.HasValue
                       ? OngoingIndicator.Value
                             ? ", ongoing transaction"
                             : ", transaction finished"
                       : ""

               );

        #endregion

    }

}
