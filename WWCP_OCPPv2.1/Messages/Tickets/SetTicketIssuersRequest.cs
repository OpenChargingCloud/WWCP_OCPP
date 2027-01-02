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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The SetTicketIssuers request: a CSMS gives a charging station the ticket issuers of one EMSP,
    /// whose ticket signatures it will believe (white paper "Charging Tickets", section 10).
    /// No issuers at all: the station no longer believes the tickets of this EMSP.
    /// </summary>
    public class SetTicketIssuersRequest : ARequest<SetTicketIssuersRequest>,
                                           IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/setTicketIssuersRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext              Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The EMSP, as its party, e.g. "DE*GDF".
        /// </summary>
        [Mandatory]
        public String                     EMSP       { get; }

        /// <summary>
        /// The ticket issuers of the EMSP. None: the station no longer believes its tickets.
        /// </summary>
        [Mandatory]
        public IEnumerable<TicketIssuer>  Issuers    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SetTicketIssuers request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EMSP">The EMSP, as its party, e.g. "DE*GDF".</param>
        /// <param name="Issuers">The ticket issuers of the EMSP. None: the station no longer believes its tickets.</param>
        public SetTicketIssuersRequest(SourceRouting                Destination,
                                       String                       EMSP,
                                       IEnumerable<TicketIssuer>    Issuers,

                                       IEnumerable<KeyPair>?        SignKeys              = null,
                                       IEnumerable<SignInfo>?       SignInfos             = null,
                                       IEnumerable<Signature>?      Signatures            = null,

                                       CustomData?                  CustomData            = null,

                                       Request_Id?                  RequestId             = null,
                                       DateTimeOffset?              RequestTimestamp      = null,
                                       TimeSpan?                    RequestTimeout        = null,
                                       EventTracking_Id?            EventTrackingId       = null,
                                       NetworkPath?                 NetworkPath           = null,
                                       SerializationFormats?        SerializationFormat   = null,
                                       CancellationToken            CancellationToken     = default)

            : base(Destination,
                   nameof(SetTicketIssuersRequest)[..^7],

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

            this.EMSP     = EMSP;
            this.Issuers  = Issuers?.Distinct().ToArray() ?? [];

            unchecked
            {

                hashCode = this.EMSP.GetHashCode() * 3 ^
                           this.Issuers.Aggregate(0, (sum, issuer) => sum ^ issuer.GetHashCode()) * 5 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SetTicketIssuers request.
        /// </summary>
        public static SetTicketIssuersRequest Parse(JObject                                               JSON,
                                                    Request_Id                                            RequestId,
                                                    SourceRouting                                         Destination,
                                                    NetworkPath                                           NetworkPath,
                                                    DateTimeOffset?                                       RequestTimestamp                    = null,
                                                    TimeSpan?                                             RequestTimeout                      = null,
                                                    EventTracking_Id?                                     EventTrackingId                     = null,
                                                    CustomJObjectParserDelegate<SetTicketIssuersRequest>?  CustomSetTicketIssuersRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var request,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomSetTicketIssuersRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a SetTicketIssuers request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out SetTicketIssuersRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SetTicketIssuers request.
        /// </summary>
        public static Boolean TryParse(JObject                                               JSON,
                                       Request_Id                                            RequestId,
                                       SourceRouting                                         Destination,
                                       NetworkPath                                           NetworkPath,
                                       [NotNullWhen(true)]  out SetTicketIssuersRequest?     SetTicketIssuersRequest,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       DateTimeOffset?                                       RequestTimestamp                    = null,
                                       TimeSpan?                                             RequestTimeout                      = null,
                                       EventTracking_Id?                                     EventTrackingId                     = null,
                                       CustomJObjectParserDelegate<SetTicketIssuersRequest>?  CustomSetTicketIssuersRequestParser   = null)
        {

            try
            {

                SetTicketIssuersRequest = null;

                #region EMSP                 [mandatory]

                if (!JSON.ParseMandatoryText("emsp",
                                             "e-mobility provider",
                                             out String? EMSP,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Issuers              [mandatory]

                if (!JSON.ParseMandatoryList("issuers",
                                             "ticket issuers",
                                             TicketIssuer.TryParse,
                                             out List<TicketIssuer> Issuers,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Signatures           [optional, OCPP_CSE]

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

                #region CustomData           [optional]

                if (JSON.ParseOptionalJSONMayBeNull("customData",
                                                    "custom data",
                                                    WWCP.CustomData.TryParse,
                                                    out CustomData? CustomData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                SetTicketIssuersRequest = new SetTicketIssuersRequest(

                                              Destination,
                                              EMSP!.Trim(),
                                              Issuers,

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

                if (CustomSetTicketIssuersRequestParser is not null)
                    SetTicketIssuersRequest = CustomSetTicketIssuersRequestParser(JSON,
                                                                                  SetTicketIssuersRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetTicketIssuersRequest  = null;
                ErrorResponse            = "The given JSON representation of a SetTicketIssuers request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSetTicketIssuersRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSetTicketIssuersRequestSerializer">A delegate to serialize custom SetTicketIssuers requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                   IncludeJSONLDContext                      = false,
                              CustomJObjectSerializerDelegate<SetTicketIssuersRequest>?  CustomSetTicketIssuersRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?               CustomSignatureSerializer                 = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer                = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",    DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("emsp",        EMSP),

                                 // An empty list is written as well: it is what says "no longer".
                                 new JProperty("issuers",     new JArray(Issuers.Select(issuer => issuer.ToJSON()))),

                           Signatures.Any()
                               ? new JProperty("signatures",  new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                       CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",  CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSetTicketIssuersRequestSerializer is not null
                       ? CustomSetTicketIssuersRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out SetTicketIssuersRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SetTicketIssuers request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SetTicketIssuersRequest">The SetTicketIssuers request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSetTicketIssuersRequestParser">A delegate to read custom SetTicketIssuers requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                           CBOR,
                                           Request_Id                                          RequestId,
                                           SourceRouting                                       Destination,
                                           NetworkPath                                         NetworkPath,
                                           [NotNullWhen(true)]  out SetTicketIssuersRequest?   SetTicketIssuersRequest,
                                           [NotNullWhen(false)] out String?                    ErrorResponse,
                                           DateTimeOffset?                                     RequestTimestamp                      = null,
                                           TimeSpan?                                           RequestTimeout                        = null,
                                           EventTracking_Id?                                   EventTrackingId                       = null,
                                           CustomCBORParserDelegate<SetTicketIssuersRequest>?  CustomSetTicketIssuersRequestParser   = null)
        {

            try
            {

                SetTicketIssuersRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetTicketIssuers request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("emsp",
                                             "e-mobility provider",
                                             out var EMSP,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (EMSP.Trim().Length == 0)
                {
                    ErrorResponse = "The e-mobility provider must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryList<TicketIssuer>("issuers",
                                                           "ticket issuers",
                                                           TicketIssuer.TryParseCBOR,
                                                           out var Issuers,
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


                SetTicketIssuersRequest = new SetTicketIssuersRequest(

                                              Destination,
                                              EMSP.Trim(),
                                              Issuers,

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

                if (CustomSetTicketIssuersRequestParser is not null)
                    SetTicketIssuersRequest = CustomSetTicketIssuersRequestParser(CBOR,
                                                                                  SetTicketIssuersRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetTicketIssuersRequest = null;
                ErrorResponse = "The given CBOR representation of a SetTicketIssuers request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSetTicketIssuersRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SetTicketIssuers request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomSetTicketIssuersRequestSerializer">A delegate to serialize custom SetTicketIssuers requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetTicketIssuersRequest>? CustomSetTicketIssuersRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("emsp",                      CBORValue.FromText(EMSP)),
                           // Not OCPPCBORExtensions.Array(), which leaves an empty list out: here it says "no longer".
                           ("issuers",                   CBORValue.FromArray(Issuers.Select(issuer => issuer.ToCBOR()))),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSetTicketIssuersRequestSerializer is not null
                       ? CustomSetTicketIssuersRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two SetTicketIssuers requests for equality.
        /// </summary>
        public static Boolean operator == (SetTicketIssuersRequest? SetTicketIssuersRequest1,
                                           SetTicketIssuersRequest? SetTicketIssuersRequest2)

            => ReferenceEquals(SetTicketIssuersRequest1, SetTicketIssuersRequest2) ||
               (SetTicketIssuersRequest1 is not null && SetTicketIssuersRequest2 is not null && SetTicketIssuersRequest1.Equals(SetTicketIssuersRequest2));

        /// <summary>
        /// Compares two SetTicketIssuers requests for inequality.
        /// </summary>
        public static Boolean operator != (SetTicketIssuersRequest? SetTicketIssuersRequest1,
                                           SetTicketIssuersRequest? SetTicketIssuersRequest2)

            => !(SetTicketIssuersRequest1 == SetTicketIssuersRequest2);

        #endregion

        #region IEquatable<SetTicketIssuersRequest> Members

        /// <summary>
        /// Compares two SetTicketIssuers requests for equality.
        /// </summary>
        public override Boolean Equals(Object? Object)

            => Object is SetTicketIssuersRequest request &&
                   Equals(request);

        /// <summary>
        /// Compares two SetTicketIssuers requests for equality.
        /// </summary>
        public override Boolean Equals(SetTicketIssuersRequest? SetTicketIssuersRequest)

            => SetTicketIssuersRequest is not null &&

               String.Equals(EMSP, SetTicketIssuersRequest.EMSP, StringComparison.Ordinal) &&
               Issuers.SequenceEqual(SetTicketIssuersRequest.Issuers) &&

               base.GenericEquals(SetTicketIssuersRequest);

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

            => $"{EMSP}: {Issuers.Count()} ticket issuer(s)";

        #endregion

    }

}
