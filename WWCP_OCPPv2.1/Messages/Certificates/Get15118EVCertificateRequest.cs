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
    /// The Get15118EVCertificate request.
    /// </summary>
    public class Get15118EVCertificateRequest : ARequest<Get15118EVCertificateRequest>,
                                                IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/get15118EVCertificateRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext          Context
            => DefaultJSONLDContext;

        /// <summary>
        /// ISO/IEC 15118 schema version used for the session between charging station and electric vehicle.
        /// Required for parsing the EXI data stream within the central system.
        /// </summary>
        [Mandatory]
        public ISO15118SchemaVersion  ISO15118SchemaVersion               { get; }

        /// <summary>
        /// Whether certificate needs to be installed or updated.
        /// </summary>
        [Mandatory]
        public CertificateAction      CertificateAction                   { get; }

        /// <summary>
        /// Base64 encoded certificate installation request from the electric vehicle.
        /// If a longer _exiRequest_ is supported, then the supported length must be communicated in variable OCPPCommCtrlr.FieldLength[ \"Get15118EVCertificateRequest.exiRequest\" ].
        /// [max 11000]
        /// </summary>
        [Mandatory]
        public EXIData                EXIRequest                          { get; }

        /// <summary>
        /// The optional maximum number of ISO 15118-20 contracts that EV wants to install.
        /// </summary>
        [Optional]
        public UInt32?                MaximumContractCertificateChains    { get; }

        /// <summary>
        /// The optional enumeration of ISO 15118-20 eMA Ids that have priority in case more
        /// contract certificates than allowed by _maximumContractCertificateChains_ are available.
        /// </summary>
        [Optional]
        public IEnumerable<EMA_Id>    PrioritizedEMAIds                   { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new Get15118EVCertificate request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="ISO15118SchemaVersion">ISO/IEC 15118 schema version used for the session between charging station and electric vehicle. Required for parsing the EXI data stream within the central system.</param>
        /// <param name="CertificateAction">Whether certificate needs to be installed or updated.</param>
        /// <param name="EXIRequest">Base64 encoded certificate installation request from the electric vehicle.</param>
        /// <param name="MaximumContractCertificateChains">The optional maximum number of ISO 15118-20 contracts that EV wants to install.</param>
        /// <param name="PrioritizedEMAIds">The optional enumeration of ISO 15118-20 eMA Ids that have priority in case more contract certificates than allowed by _maximumContractCertificateChains_ are available.</param>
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
        public Get15118EVCertificateRequest(SourceRouting            Destination,
                                            ISO15118SchemaVersion    ISO15118SchemaVersion,
                                            CertificateAction        CertificateAction,
                                            EXIData                  EXIRequest,
                                            UInt32?                  MaximumContractCertificateChains   = null,
                                            IEnumerable<EMA_Id>?     PrioritizedEMAIds                  = null,

                                            IEnumerable<KeyPair>?    SignKeys                           = null,
                                            IEnumerable<SignInfo>?   SignInfos                          = null,
                                            IEnumerable<Signature>?  Signatures                         = null,

                                            CustomData?              CustomData                         = null,

                                            Request_Id?              RequestId                          = null,
                                            DateTimeOffset?          RequestTimestamp                   = null,
                                            TimeSpan?                RequestTimeout                     = null,
                                            EventTracking_Id?        EventTrackingId                    = null,
                                            NetworkPath?             NetworkPath                        = null,
                                            SerializationFormats?    SerializationFormat                = null,
                                            CancellationToken        CancellationToken                  = default)

            : base(Destination,
                   nameof(Get15118EVCertificateRequest)[..^7],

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

            this.ISO15118SchemaVersion             = ISO15118SchemaVersion;
            this.CertificateAction                 = CertificateAction;
            this.EXIRequest                        = EXIRequest;
            this.MaximumContractCertificateChains  = MaximumContractCertificateChains;
            this.PrioritizedEMAIds                 = PrioritizedEMAIds?.Distinct() ?? [];

            unchecked
            {

                hashCode = this.ISO15118SchemaVersion.            GetHashCode()       * 13 ^
                           this.CertificateAction.                GetHashCode()       * 11 ^
                           this.EXIRequest.                       GetHashCode()       *  7 ^
                          (this.MaximumContractCertificateChains?.GetHashCode() ?? 0) *  5 ^
                           this.PrioritizedEMAIds.                CalcHashCode()      *  3 ^
                           base.                                  GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:Get15118EVCertificateRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "CertificateActionEnumType": {
        //             "description": "Defines whether certificate needs to be installed or updated.",
        //             "javaType": "CertificateActionEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "Install",
        //                 "Update"
        //             ]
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
        //         "iso15118SchemaVersion": {
        //             "description": "Schema version currently used for the 15118 session between EV and Charging Station. Needed for parsing of the EXI stream by the CSMS.",
        //             "type": "string",
        //             "maxLength": 50
        //         },
        //         "action": {
        //             "$ref": "#/definitions/CertificateActionEnumType"
        //         },
        //         "exiRequest": {
        //             "description": "Raw CertificateInstallationReq request from EV, Base64 encoded. +\r\nExtended to support ISO 15118-20 certificates. The minimum supported length is 11000. If a longer _exiRequest_ is supported, then the supported length must be communicated in variable OCPPCommCtrlr.FieldLength[ \"Get15118EVCertificateRequest.exiRequest\" ].",
        //             "type": "string",
        //             "maxLength": 11000
        //         },
        //         "maximumContractCertificateChains": {
        //             "description": "Absent during ISO 15118-2 session. Required during ISO 15118-20 session. +\r\nMaximum number of contracts that EV wants to install.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "prioritizedEMAIDs": {
        //             "description": " Absent during ISO 15118-2 session. Optional during ISO 15118-20 session. List of EMAIDs for which contract certificates must be requested first, in case there are more certificates than allowed by _maximumContractCertificateChains_.",
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "type": "string",
        //                 "maxLength": 255
        //             },
        //             "minItems": 1,
        //             "maxItems": 8
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "iso15118SchemaVersion",
        //         "action",
        //         "exiRequest"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a Get15118EVCertificate request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGet15118EVCertificateRequestParser">A delegate to parse custom Get15118EVCertificate requests.</param>
        public static Get15118EVCertificateRequest Parse(JObject                                                     JSON,
                                                         Request_Id                                                  RequestId,
                                                         SourceRouting                                               Destination,
                                                         NetworkPath                                                 NetworkPath,
                                                         DateTimeOffset?                                             RequestTimestamp                           = null,
                                                         TimeSpan?                                                   RequestTimeout                             = null,
                                                         EventTracking_Id?                                           EventTrackingId                            = null,
                                                         CustomJObjectParserDelegate<Get15118EVCertificateRequest>?  CustomGet15118EVCertificateRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var get15118EVCertificateRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomGet15118EVCertificateRequestParser))
            {
                return get15118EVCertificateRequest;
            }

            throw new ArgumentException("The given JSON representation of a Get15118EVCertificate request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out Get15118EVCertificateRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a Get15118EVCertificate request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="Get15118EVCertificateRequest">The parsed Get15118EVCertificate request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGet15118EVCertificateRequestParser">A delegate to parse custom Get15118EVCertificate requests.</param>
        public static Boolean TryParse(JObject                                                     JSON,
                                       Request_Id                                                  RequestId,
                                       SourceRouting                                               Destination,
                                       NetworkPath                                                 NetworkPath,
                                       [NotNullWhen(true)]  out Get15118EVCertificateRequest?      Get15118EVCertificateRequest,
                                       [NotNullWhen(false)] out String?                            ErrorResponse,
                                       DateTimeOffset?                                             RequestTimestamp                           = null,
                                       TimeSpan?                                                   RequestTimeout                             = null,
                                       EventTracking_Id?                                           EventTrackingId                            = null,
                                       CustomJObjectParserDelegate<Get15118EVCertificateRequest>?  CustomGet15118EVCertificateRequestParser   = null)
        {

            try
            {

                Get15118EVCertificateRequest = null;

                #region ISO15118SchemaVersion               [mandatory]

                if (!JSON.ParseMandatory("iso15118SchemaVersion",
                                         "ISO 15118 schema version",
                                         OCPPv2_1.ISO15118SchemaVersion.TryParse,
                                         out ISO15118SchemaVersion ISO15118SchemaVersion,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region CertificateAction                   [mandatory]

                if (!JSON.ParseMandatory("action",
                                         "certificate action",
                                         CertificateActionExtensions.TryParse,
                                         out CertificateAction CertificateAction,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region EXIRequest                          [mandatory]

                if (!JSON.ParseMandatory("exiRequest",
                                         "EXI request",
                                         EXIData.TryParse,
                                         out EXIData EXIRequest,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region MaximumContractCertificateChains    [optional]

                if (JSON.ParseOptional("maximumContractCertificateChains",
                                       "custom data",
                                       out UInt32? MaximumContractCertificateChains,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region PrioritizedEMAIDs                   [optional]

                if (JSON.ParseOptionalHashSet("prioritizedEMAIDs",
                                              "prioritized eMA Ids",
                                              EMA_Id.TryParse,
                                              out HashSet<EMA_Id> PrioritizedEMAIDs,
                                              out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures                          [optional, OCPP_CSE]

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

                #region CustomData                          [optional]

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


                Get15118EVCertificateRequest = new Get15118EVCertificateRequest(

                                                   Destination,
                                                   ISO15118SchemaVersion,
                                                   CertificateAction,
                                                   EXIRequest,
                                                   MaximumContractCertificateChains,
                                                   PrioritizedEMAIDs,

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

                if (CustomGet15118EVCertificateRequestParser is not null)
                    Get15118EVCertificateRequest = CustomGet15118EVCertificateRequestParser(JSON,
                                                                                            Get15118EVCertificateRequest);

                return true;

            }
            catch (Exception e)
            {
                Get15118EVCertificateRequest  = null;
                ErrorResponse                 = "The given JSON representation of a Get15118EVCertificate request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomGet15118EVCertificateRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomGet15118EVCertificateRequestSerializer">A delegate to serialize custom Get15118EVCertificate requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                         IncludeJSONLDContext                           = false,
                              CustomJObjectSerializerDelegate<Get15118EVCertificateRequest>?  CustomGet15118EVCertificateRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?                     CustomSignatureSerializer                      = null,
                              CustomJObjectSerializerDelegate<CustomData>?                    CustomCustomDataSerializer                     = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",                           DefaultJSONLDContext.                  ToString())
                               : null,

                                 new JProperty("iso15118SchemaVersion",              ISO15118SchemaVersion.                 ToString()),
                                 new JProperty("action",                             CertificateAction.                     ToString()),
                                 new JProperty("exiRequest",                         EXIRequest.                            ToString()),

                           MaximumContractCertificateChains.HasValue
                               ? new JProperty("maximumContractCertificateChains",   MaximumContractCertificateChains.Value)
                               : null,

                           PrioritizedEMAIds.Any()
                               ? new JProperty("prioritizedEMAIDs",                  new JArray(PrioritizedEMAIds.Select(prioritizedEMAId => prioritizedEMAId.ToString())))
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",                         new JArray(Signatures.       Select(signature        => signature.       ToJSON(CustomSignatureSerializer,
                                                                                                                                                                     CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",                         CustomData.                            ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomGet15118EVCertificateRequestSerializer is not null
                       ? CustomGet15118EVCertificateRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out Get15118EVCertificateRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a Get15118EVCertificate request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="Get15118EVCertificateRequest">The Get15118EVCertificate request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomGet15118EVCertificateRequestParser">A delegate to read custom Get15118EVCertificate requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                                CBOR,
                                           Request_Id                                               RequestId,
                                           SourceRouting                                            Destination,
                                           NetworkPath                                              NetworkPath,
                                           [NotNullWhen(true)]  out Get15118EVCertificateRequest?   Get15118EVCertificateRequest,
                                           [NotNullWhen(false)] out String?                         ErrorResponse,
                                           DateTimeOffset?                                          RequestTimestamp                           = null,
                                           TimeSpan?                                                RequestTimeout                             = null,
                                           EventTracking_Id?                                        EventTrackingId                            = null,
                                           CustomCBORParserDelegate<Get15118EVCertificateRequest>?  CustomGet15118EVCertificateRequestParser   = null)
        {

            try
            {

                Get15118EVCertificateRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a Get15118EVCertificate request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("iso15118SchemaVersion",
                                             "ISO 15118 schema version",
                                             out var ISO15118SchemaVersionText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!global::cloud.charging.open.protocols.OCPPv2_1.ISO15118SchemaVersion.TryParse(ISO15118SchemaVersionText, out var ISO15118SchemaVersion))
                {
                    ErrorResponse = $"Invalid ISO 15118 schema version '{ISO15118SchemaVersionText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("action",
                                             "certificate action",
                                             out var CertificateActionText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!CertificateActionExtensions.TryParse(CertificateActionText, out var CertificateAction))
                {
                    ErrorResponse = $"Invalid certificate action '{CertificateActionText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("exiRequest",
                                             "EXI request",
                                             out var EXIRequestText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!global::cloud.charging.open.protocols.OCPPv2_1.EXIData.TryParse(EXIRequestText, out var EXIRequest))
                {
                    ErrorResponse = $"Invalid EXI request '{EXIRequestText}'!";
                    return false;
                }

                UInt32? MaximumContractCertificateChains = null;

                if (CBOR.ParseOptionalUInt64("maximumContractCertificateChains",
                                             "custom data",
                                             out var MaximumContractCertificateChainsNumber,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (MaximumContractCertificateChainsNumber is not UInt64 MaximumContractCertificateChainsValue || MaximumContractCertificateChainsValue < UInt32.MinValue || MaximumContractCertificateChainsValue > UInt32.MaxValue)
                    {
                        ErrorResponse = $"Invalid custom data '{MaximumContractCertificateChainsNumber}'!";
                        return false;
                    }

                    MaximumContractCertificateChains = (UInt32) MaximumContractCertificateChainsValue;

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<EMA_Id>("prioritizedEMAIDs",
                                               "prioritized eMA Ids",
                                               (CBORValue item, out EMA_Id value, out String? errorResponse) => {
                                                   value         = default;
                                                   errorResponse = item.Kind == CBORValueKind.TextString && EMA_Id.TryParse(item.AsText(), out value)
                                                                       ? null
                                                                       : $"Invalid prioritized eMA Id '{item}'!";
                                                   return errorResponse is null;
                                               },
                                               out var PrioritizedEMAIDs,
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


                Get15118EVCertificateRequest = new Get15118EVCertificateRequest(

                                                   Destination,
                                                   ISO15118SchemaVersion,
                                                   CertificateAction,
                                                   EXIRequest,
                                                   MaximumContractCertificateChains,
                                                   PrioritizedEMAIDs,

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

                if (CustomGet15118EVCertificateRequestParser is not null)
                    Get15118EVCertificateRequest = CustomGet15118EVCertificateRequestParser(CBOR,
                                                                                           Get15118EVCertificateRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                Get15118EVCertificateRequest = null;
                ErrorResponse = "The given CBOR representation of a Get15118EVCertificate request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomGet15118EVCertificateRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this Get15118EVCertificate request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomGet15118EVCertificateRequestSerializer">A delegate to serialize custom Get15118EVCertificate requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<Get15118EVCertificateRequest>? CustomGet15118EVCertificateRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("iso15118SchemaVersion",     CBORValue.FromText(ISO15118SchemaVersion.ToString())),
                           ("action",                    CBORValue.FromText(CertificateAction.AsText())),
                           ("exiRequest",                CBORValue.FromText(EXIRequest.ToString())),
                           ("maximumContractCertificateChains", OCPPCBORExtensions.UInt(MaximumContractCertificateChains)),
                           ("prioritizedEMAIDs",         OCPPCBORExtensions.Array(PrioritizedEMAIds, x => CBORValue.FromText(x.ToString()))),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomGet15118EVCertificateRequestSerializer is not null
                       ? CustomGet15118EVCertificateRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (Get15118EVCertificateRequest1, Get15118EVCertificateRequest2)

        /// <summary>
        /// Compares two Get15118EVCertificate requests for equality.
        /// </summary>
        /// <param name="Get15118EVCertificateRequest1">A Get15118EVCertificate request.</param>
        /// <param name="Get15118EVCertificateRequest2">Another Get15118EVCertificate request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (Get15118EVCertificateRequest? Get15118EVCertificateRequest1,
                                           Get15118EVCertificateRequest? Get15118EVCertificateRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(Get15118EVCertificateRequest1, Get15118EVCertificateRequest2))
                return true;

            // If one is null, but not both, return false.
            if (Get15118EVCertificateRequest1 is null || Get15118EVCertificateRequest2 is null)
                return false;

            return Get15118EVCertificateRequest1.Equals(Get15118EVCertificateRequest2);

        }

        #endregion

        #region Operator != (Get15118EVCertificateRequest1, Get15118EVCertificateRequest2)

        /// <summary>
        /// Compares two Get15118EVCertificate requests for inequality.
        /// </summary>
        /// <param name="Get15118EVCertificateRequest1">A Get15118EVCertificate request.</param>
        /// <param name="Get15118EVCertificateRequest2">Another Get15118EVCertificate request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (Get15118EVCertificateRequest? Get15118EVCertificateRequest1,
                                           Get15118EVCertificateRequest? Get15118EVCertificateRequest2)

            => !(Get15118EVCertificateRequest1 == Get15118EVCertificateRequest2);

        #endregion

        #endregion

        #region IEquatable<Get15118EVCertificateRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two Get15118EVCertificate requests for equality.
        /// </summary>
        /// <param name="Object">A Get15118EVCertificate request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is Get15118EVCertificateRequest get15118EVCertificateRequest &&
                   Equals(get15118EVCertificateRequest);

        #endregion

        #region Equals(Get15118EVCertificateRequest)

        /// <summary>
        /// Compares two Get15118EVCertificate requests for equality.
        /// </summary>
        /// <param name="Get15118EVCertificateRequest">A Get15118EVCertificate request to compare with.</param>
        public override Boolean Equals(Get15118EVCertificateRequest? Get15118EVCertificateRequest)

            => Get15118EVCertificateRequest is not null &&

               ISO15118SchemaVersion.Equals(Get15118EVCertificateRequest.ISO15118SchemaVersion) &&
               CertificateAction.    Equals(Get15118EVCertificateRequest.CertificateAction)     &&
               EXIRequest.           Equals(Get15118EVCertificateRequest.EXIRequest)            &&

            ((!MaximumContractCertificateChains.HasValue && !Get15118EVCertificateRequest.MaximumContractCertificateChains.HasValue) ||
              (MaximumContractCertificateChains.HasValue &&  Get15118EVCertificateRequest.MaximumContractCertificateChains.HasValue   &&
               MaximumContractCertificateChains.Value.Equals(Get15118EVCertificateRequest.MaximumContractCertificateChains.Value)))   &&

            ((!PrioritizedEMAIds.Any()                   && !Get15118EVCertificateRequest.PrioritizedEMAIds.Any())                   ||
              (PrioritizedEMAIds.Any()                   &&  Get15118EVCertificateRequest.PrioritizedEMAIds.Any()                     &&
               PrioritizedEMAIds.Count().             Equals(Get15118EVCertificateRequest.PrioritizedEMAIds.Count())                  &&
               PrioritizedEMAIds.All(prioritizedEMAId => Get15118EVCertificateRequest.PrioritizedEMAIds.Contains(prioritizedEMAId)))) &&

               base.          GenericEquals(Get15118EVCertificateRequest);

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

            => $"{CertificateAction}, {ISO15118SchemaVersion}";

        #endregion

    }

}
