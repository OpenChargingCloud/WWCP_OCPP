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
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The UnpublishFirmware request.
    /// </summary>
    public class UnpublishFirmwareRequest : ARequest<UnpublishFirmwareRequest>,
                                            IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/unpublishFirmwareRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The MD5 checksum over the entire firmware image as a hexadecimal string of length 32.
        /// </summary>
        [Mandatory]
        public String         Checksum    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new UnpublishFirmware request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="Checksum">The MD5 checksum over the entire firmware image as a hexadecimal string of length 32.</param>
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
        public UnpublishFirmwareRequest(SourceRouting            Destination,
                                        String                   Checksum,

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
                   nameof(UnpublishFirmwareRequest)[..^7],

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

            this.Checksum = Checksum;

            unchecked
            {
                hashCode = this.Checksum.GetHashCode() * 3 ^
                           base.         GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:UnpublishFirmwareRequest",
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
        //         "checksum": {
        //             "description": "The MD5 checksum over the entire firmware file as a hexadecimal string of length 32. ",
        //             "type": "string",
        //             "maxLength": 32
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "checksum"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an UnpublishFirmware request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomUnpublishFirmwareRequestParser">A delegate to parse custom UnpublishFirmware requests.</param>
        public static UnpublishFirmwareRequest Parse(JObject                                                 JSON,
                                                     Request_Id                                              RequestId,
                                                     SourceRouting                                           Destination,
                                                     NetworkPath                                             NetworkPath,
                                                     DateTimeOffset?                                         RequestTimestamp                       = null,
                                                     TimeSpan?                                               RequestTimeout                         = null,
                                                     EventTracking_Id?                                       EventTrackingId                        = null,
                                                     CustomJObjectParserDelegate<UnpublishFirmwareRequest>?  CustomUnpublishFirmwareRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var unpublishFirmwareRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomUnpublishFirmwareRequestParser))
            {
                return unpublishFirmwareRequest;
            }

            throw new ArgumentException("The given JSON representation of an UnpublishFirmware request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out UnpublishFirmwareRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an UnpublishFirmware request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="UnpublishFirmwareRequest">The parsed UnpublishFirmware request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomUnpublishFirmwareRequestParser">A delegate to parse custom UnpublishFirmware requests.</param>
        public static Boolean TryParse(JObject                                                 JSON,
                                       Request_Id                                              RequestId,
                                       SourceRouting                                           Destination,
                                       NetworkPath                                             NetworkPath,
                                       [NotNullWhen(true)]  out UnpublishFirmwareRequest?      UnpublishFirmwareRequest,
                                       [NotNullWhen(false)] out String?                        ErrorResponse,
                                       DateTimeOffset?                                         RequestTimestamp                       = null,
                                       TimeSpan?                                               RequestTimeout                         = null,
                                       EventTracking_Id?                                       EventTrackingId                        = null,
                                       CustomJObjectParserDelegate<UnpublishFirmwareRequest>?  CustomUnpublishFirmwareRequestParser   = null)
        {

            try
            {

                UnpublishFirmwareRequest = null;

                #region Checksum      [mandatory]

                if (!JSON.ParseMandatoryText("checksum",
                                             "checksum",
                                             out String? Checksum,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures    [optional, OCPP_CSE]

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

                #region CustomData    [optional]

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


                UnpublishFirmwareRequest = new UnpublishFirmwareRequest(

                                               Destination,
                                               Checksum,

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

                if (CustomUnpublishFirmwareRequestParser is not null)
                    UnpublishFirmwareRequest = CustomUnpublishFirmwareRequestParser(JSON,
                                                                                    UnpublishFirmwareRequest);

                return true;

            }
            catch (Exception e)
            {
                UnpublishFirmwareRequest  = null;
                ErrorResponse             = "The given JSON representation of an UnpublishFirmware request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomUnpublishFirmwareRequestSerializer = null, CustomFirmwareSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomUnpublishFirmwareRequestSerializer">A delegate to serialize custom start transaction requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                     IncludeJSONLDContext                       = false,
                              CustomJObjectSerializerDelegate<UnpublishFirmwareRequest>?  CustomUnpublishFirmwareRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                 CustomSignatureSerializer                  = null,
                              CustomJObjectSerializerDelegate<CustomData>?                CustomCustomDataSerializer                 = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("checksum",     Checksum),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomUnpublishFirmwareRequestSerializer is not null
                       ? CustomUnpublishFirmwareRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out UnpublishFirmwareRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an UnpublishFirmware request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="UnpublishFirmwareRequest">The UnpublishFirmware request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomUnpublishFirmwareRequestParser">A delegate to read custom UnpublishFirmware requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                            CBOR,
                                           Request_Id                                           RequestId,
                                           SourceRouting                                        Destination,
                                           NetworkPath                                          NetworkPath,
                                           [NotNullWhen(true)]  out UnpublishFirmwareRequest?   UnpublishFirmwareRequest,
                                           [NotNullWhen(false)] out String?                     ErrorResponse,
                                           DateTimeOffset?                                      RequestTimestamp                       = null,
                                           TimeSpan?                                            RequestTimeout                         = null,
                                           EventTracking_Id?                                    EventTrackingId                        = null,
                                           CustomCBORParserDelegate<UnpublishFirmwareRequest>?  CustomUnpublishFirmwareRequestParser   = null)
        {

            try
            {

                UnpublishFirmwareRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an UnpublishFirmware request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("checksum",
                                       "checksum",
                                       out var Checksum,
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


                UnpublishFirmwareRequest = new UnpublishFirmwareRequest(

                                               Destination,
                                               Checksum,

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

                if (CustomUnpublishFirmwareRequestParser is not null)
                    UnpublishFirmwareRequest = CustomUnpublishFirmwareRequestParser(CBOR,
                                                                                   UnpublishFirmwareRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                UnpublishFirmwareRequest = null;
                ErrorResponse = "The given CBOR representation of an UnpublishFirmware request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomUnpublishFirmwareRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this UnpublishFirmware request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomUnpublishFirmwareRequestSerializer">A delegate to serialize custom UnpublishFirmware requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<UnpublishFirmwareRequest>? CustomUnpublishFirmwareRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("checksum",                  CBORValue.FromText(Checksum)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomUnpublishFirmwareRequestSerializer is not null
                       ? CustomUnpublishFirmwareRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (UnpublishFirmwareRequest1, UnpublishFirmwareRequest2)

        /// <summary>
        /// Compares two UnpublishFirmware requests for equality.
        /// </summary>
        /// <param name="UnpublishFirmwareRequest1">An UnpublishFirmware request.</param>
        /// <param name="UnpublishFirmwareRequest2">Another UnpublishFirmware request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (UnpublishFirmwareRequest? UnpublishFirmwareRequest1,
                                           UnpublishFirmwareRequest? UnpublishFirmwareRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(UnpublishFirmwareRequest1, UnpublishFirmwareRequest2))
                return true;

            // If one is null, but not both, return false.
            if (UnpublishFirmwareRequest1 is null || UnpublishFirmwareRequest2 is null)
                return false;

            return UnpublishFirmwareRequest1.Equals(UnpublishFirmwareRequest2);

        }

        #endregion

        #region Operator != (UnpublishFirmwareRequest1, UnpublishFirmwareRequest2)

        /// <summary>
        /// Compares two UnpublishFirmware requests for inequality.
        /// </summary>
        /// <param name="UnpublishFirmwareRequest1">An UnpublishFirmware request.</param>
        /// <param name="UnpublishFirmwareRequest2">Another UnpublishFirmware request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (UnpublishFirmwareRequest? UnpublishFirmwareRequest1,
                                           UnpublishFirmwareRequest? UnpublishFirmwareRequest2)

            => !(UnpublishFirmwareRequest1 == UnpublishFirmwareRequest2);

        #endregion

        #endregion

        #region IEquatable<UnpublishFirmwareRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two UnpublishFirmware requests for equality.
        /// </summary>
        /// <param name="Object">An UnpublishFirmware request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is UnpublishFirmwareRequest unpublishFirmwareRequest &&
                   Equals(unpublishFirmwareRequest);

        #endregion

        #region Equals(UnpublishFirmwareRequest)

        /// <summary>
        /// Compares two UnpublishFirmware requests for equality.
        /// </summary>
        /// <param name="UnpublishFirmwareRequest">An UnpublishFirmware request to compare with.</param>
        public override Boolean Equals(UnpublishFirmwareRequest? UnpublishFirmwareRequest)

            => UnpublishFirmwareRequest is not null &&

               Checksum.Equals(UnpublishFirmwareRequest.Checksum) &&

               base.GenericEquals(UnpublishFirmwareRequest);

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

            => Checksum;

        #endregion

    }

}
