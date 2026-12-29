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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// An open periodic event stream request.
    /// </summary>
    public class OpenPeriodicEventStreamRequest : ARequest<OpenPeriodicEventStreamRequest>,
                                                  IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/openPeriodicEventStreamRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext       Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The constant stream data.
        /// </summary>
        [Mandatory]
        public ConstantStreamData  ConstantStreamData    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new open periodic event stream request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ConstantStreamData">A constant stream data object.</param>
        /// 
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public OpenPeriodicEventStreamRequest(SourceRouting            Destination,
                                              ConstantStreamData       ConstantStreamData,

                                              IEnumerable<KeyPair>?    SignKeys              = null,
                                              IEnumerable<SignInfo>?   SignInfos             = null,
                                              IEnumerable<Signature>?  Signatures            = null,

                                              CustomData?              CustomData            = null,

                                              Request_Id?              RequestId             = null,
                                              DateTimeOffset?          RequestTimestamp      = null,
                                              TimeSpan?                RequestTimeout        = null,
                                              EventTracking_Id?        EventTrackingId       = null,
                                              NetworkPath?             NetworkPath           = null,
                                              SerializationFormats?    SerializationFormat   = null,
                                              CancellationToken        CancellationToken     = default)

            : base(Destination,
                   nameof(OpenPeriodicEventStreamRequest)[..^7],

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   RequestId,
                   RequestTimestamp,
                   RequestTimeout,
                   EventTrackingId,
                   NetworkPath,
                   SerializationFormat ?? SerializationFormats.JSON,
                   CancellationToken)

        {

            this.ConstantStreamData  = ConstantStreamData;

            unchecked
            {
                hashCode = this.ConstantStreamData.GetHashCode() * 3 ^
                           base.                   GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:OpenPeriodicEventStreamRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "ConstantStreamDataType": {
        //             "javaType": "ConstantStreamData",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "id": {
        //                     "description": "Uniquely identifies the stream",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "params": {
        //                     "$ref": "#/definitions/PeriodicEventStreamParamsType"
        //                 },
        //                 "variableMonitoringId": {
        //                     "description": "Id of monitor used to report his event. It can be a preconfigured or hardwired monitor.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "id",
        //                 "variableMonitoringId",
        //                 "params"
        //             ]
        //         },
        //         "PeriodicEventStreamParamsType": {
        //             "javaType": "PeriodicEventStreamParams",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "interval": {
        //                     "description": "Time in seconds after which stream data is sent.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "values": {
        //                     "description": "Number of items to be sent together in stream.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             }
        //         },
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
        //         "constantStreamData": {
        //             "$ref": "#/definitions/ConstantStreamDataType"
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "constantStreamData"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an OpenPeriodicEventStream request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomOpenPeriodicEventStreamRequestParser">A delegate to parse custom OpenPeriodicEventStream requests.</param>
        public static OpenPeriodicEventStreamRequest Parse(JObject                                                       JSON,
                                                           Request_Id                                                    RequestId,
                                                           SourceRouting                                                 Destination,
                                                           NetworkPath                                                   NetworkPath,
                                                           DateTimeOffset?                                               RequestTimestamp                             = null,
                                                           TimeSpan?                                                     RequestTimeout                               = null,
                                                           EventTracking_Id?                                             EventTrackingId                              = null,
                                                           CustomJObjectParserDelegate<OpenPeriodicEventStreamRequest>?  CustomOpenPeriodicEventStreamRequestParser   = null)
        {


            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var openPeriodicEventStreamRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomOpenPeriodicEventStreamRequestParser))
            {
                return openPeriodicEventStreamRequest;
            }

            throw new ArgumentException("The given JSON representation of an OpenPeriodicEventStream request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out OpenPeriodicEventStreamRequest, out ErrorResponse, CustomAuthorizeRequestParser = null)

        /// <summary>
        /// Try to parse the given JSON representation of an OpenPeriodicEventStream request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="OpenPeriodicEventStreamRequest">The parsed OpenPeriodicEventStream request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomOpenPeriodicEventStreamRequestParser">A delegate to parse custom OpenPeriodicEventStream requests.</param>
        public static Boolean TryParse(JObject                                                       JSON,
                                       Request_Id                                                    RequestId,
                                       SourceRouting                                                 Destination,
                                       NetworkPath                                                   NetworkPath,
                                       [NotNullWhen(true)]  out OpenPeriodicEventStreamRequest?      OpenPeriodicEventStreamRequest,
                                       [NotNullWhen(false)] out String?                              ErrorResponse,
                                       DateTimeOffset?                                               RequestTimestamp                             = null,
                                       TimeSpan?                                                     RequestTimeout                               = null,
                                       EventTracking_Id?                                             EventTrackingId                              = null,
                                       CustomJObjectParserDelegate<OpenPeriodicEventStreamRequest>?  CustomOpenPeriodicEventStreamRequestParser   = null)
        {

            try
            {

                OpenPeriodicEventStreamRequest = null;

                #region ConstantStreamData    [mandatory]

                if (!JSON.ParseMandatoryJSON("constantStreamData",
                                             "constant stream data",
                                             OCPPv2_1.ConstantStreamData.TryParse,
                                             out ConstantStreamData? ConstantStreamData,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures            [optional, OCPP_CSE]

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

                #region CustomData            [optional]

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


                OpenPeriodicEventStreamRequest = new OpenPeriodicEventStreamRequest(

                                                     Destination,
                                                     ConstantStreamData,

                                                     null,
                                                     null,
                                                     Signatures,

                                                     CustomData,

                                                     RequestId,
                                                     RequestTimestamp,
                                                     RequestTimeout,
                                                     EventTrackingId,
                                                     NetworkPath

                                                 );

                if (CustomOpenPeriodicEventStreamRequestParser is not null)
                    OpenPeriodicEventStreamRequest = CustomOpenPeriodicEventStreamRequestParser(JSON,
                                                                                                OpenPeriodicEventStreamRequest);

                return true;

            }
            catch (Exception e)
            {
                OpenPeriodicEventStreamRequest  = null;
                ErrorResponse                   = "The given JSON representation of an OpenPeriodicEventStream request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomOpenPeriodicEventStreamRequestSerializer = null, CustomConstantStreamDataSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomOpenPeriodicEventStreamRequestSerializer">A delegate to serialize custom OpenPeriodicEventStream requests.</param>
        /// <param name="CustomConstantStreamDataSerializer">A delegate to serialize custom constant stream datas.</param>
        /// <param name="CustomPeriodicEventStreamParametersSerializer">A delegate to serialize custom periodic event stream parameterss.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                           IncludeJSONLDContext                             = false,
                              CustomJObjectSerializerDelegate<OpenPeriodicEventStreamRequest>?  CustomOpenPeriodicEventStreamRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<ConstantStreamData>?              CustomConstantStreamDataSerializer               = null,
                              CustomJObjectSerializerDelegate<PeriodicEventStreamParameters>?   CustomPeriodicEventStreamParametersSerializer    = null,
                              CustomJObjectSerializerDelegate<Signature>?                       CustomSignatureSerializer                        = null,
                              CustomJObjectSerializerDelegate<CustomData>?                      CustomCustomDataSerializer                       = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",             DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("constantStreamData",   ConstantStreamData.  ToJSON(CustomConstantStreamDataSerializer,
                                                                                                   CustomPeriodicEventStreamParametersSerializer,
                                                                                                   CustomCustomDataSerializer)),

                           Signatures.Any()
                               ? new JProperty("signatures",           new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                                  CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",           CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomOpenPeriodicEventStreamRequestSerializer is not null
                       ? CustomOpenPeriodicEventStreamRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out OpenPeriodicEventStreamRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an OpenPeriodicEventStream request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="OpenPeriodicEventStreamRequest">The OpenPeriodicEventStream request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomOpenPeriodicEventStreamRequestParser">A delegate to read custom OpenPeriodicEventStream requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                  CBOR,
                                           Request_Id                                                 RequestId,
                                           SourceRouting                                              Destination,
                                           NetworkPath                                                NetworkPath,
                                           [NotNullWhen(true)]  out OpenPeriodicEventStreamRequest?   OpenPeriodicEventStreamRequest,
                                           [NotNullWhen(false)] out String?                           ErrorResponse,
                                           CustomCBORParserDelegate<OpenPeriodicEventStreamRequest>?  CustomOpenPeriodicEventStreamRequestParser)
        {

            try
            {

                OpenPeriodicEventStreamRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an OpenPeriodicEventStream request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatory("constantStreamData",
                                         "constant stream data",
                                         OCPPv2_1.ConstantStreamData.TryParseCBOR,
                                         out ConstantStreamData? ConstantStreamData,
                                         out ErrorResponse))
                {
                    return false;
                }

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


                OpenPeriodicEventStreamRequest = new OpenPeriodicEventStreamRequest(

                                                     Destination,
                                                     ConstantStreamData,

                                                     null,
                                                     null,
                                                     Signatures,

                                                     CustomData,

                                                     RequestId,
                                                     null,
                                                     null,
                                                     null,
                                                     NetworkPath

                                                 );

                if (CustomOpenPeriodicEventStreamRequestParser is not null)
                    OpenPeriodicEventStreamRequest = CustomOpenPeriodicEventStreamRequestParser(CBOR,
                                                                                               OpenPeriodicEventStreamRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                OpenPeriodicEventStreamRequest = null;
                ErrorResponse = "The given CBOR representation of an OpenPeriodicEventStream request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomOpenPeriodicEventStreamRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this OpenPeriodicEventStream request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomOpenPeriodicEventStreamRequestSerializer">A delegate to serialize custom OpenPeriodicEventStream requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<OpenPeriodicEventStreamRequest>? CustomOpenPeriodicEventStreamRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("constantStreamData",        ConstantStreamData.ToCBOR()),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomOpenPeriodicEventStreamRequestSerializer is not null
                       ? CustomOpenPeriodicEventStreamRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (OpenPeriodicEventStreamRequest1, OpenPeriodicEventStreamRequest2)

        /// <summary>
        /// Compares two OpenPeriodicEventStream requests for equality.
        /// </summary>
        /// <param name="OpenPeriodicEventStreamRequest1">An OpenPeriodicEventStream request.</param>
        /// <param name="OpenPeriodicEventStreamRequest2">Another OpenPeriodicEventStream request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (OpenPeriodicEventStreamRequest? OpenPeriodicEventStreamRequest1,
                                           OpenPeriodicEventStreamRequest? OpenPeriodicEventStreamRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(OpenPeriodicEventStreamRequest1, OpenPeriodicEventStreamRequest2))
                return true;

            // If one is null, but not both, return false.
            if (OpenPeriodicEventStreamRequest1 is null || OpenPeriodicEventStreamRequest2 is null)
                return false;

            return OpenPeriodicEventStreamRequest1.Equals(OpenPeriodicEventStreamRequest2);

        }

        #endregion

        #region Operator != (OpenPeriodicEventStreamRequest1, OpenPeriodicEventStreamRequest2)

        /// <summary>
        /// Compares two OpenPeriodicEventStream requests for inequality.
        /// </summary>
        /// <param name="OpenPeriodicEventStreamRequest1">An OpenPeriodicEventStream request.</param>
        /// <param name="OpenPeriodicEventStreamRequest2">Another OpenPeriodicEventStream request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (OpenPeriodicEventStreamRequest? OpenPeriodicEventStreamRequest1,
                                           OpenPeriodicEventStreamRequest? OpenPeriodicEventStreamRequest2)

            => !(OpenPeriodicEventStreamRequest1 == OpenPeriodicEventStreamRequest2);

        #endregion

        #endregion

        #region IEquatable<OpenPeriodicEventStreamRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two OpenPeriodicEventStream requests for equality.
        /// </summary>
        /// <param name="Object">An OpenPeriodicEventStream request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is OpenPeriodicEventStreamRequest openPeriodicEventStreamRequest &&
                   Equals(openPeriodicEventStreamRequest);

        #endregion

        #region Equals(OpenPeriodicEventStreamRequest)

        /// <summary>
        /// Compares two OpenPeriodicEventStream requests for equality.
        /// </summary>
        /// <param name="OpenPeriodicEventStreamRequest">An OpenPeriodicEventStream request to compare with.</param>
        public override Boolean Equals(OpenPeriodicEventStreamRequest? OpenPeriodicEventStreamRequest)

            => OpenPeriodicEventStreamRequest is not null &&

               ConstantStreamData.Equals(OpenPeriodicEventStreamRequest.ConstantStreamData) &&

               base.       GenericEquals(OpenPeriodicEventStreamRequest);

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

            => ConstantStreamData.ToString();

        #endregion


    }

}
