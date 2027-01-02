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
    /// The SetTicketStatus request: a CSMS gives a charging station the signed status list of one EMSP,
    /// as the EMSP signed it (white paper "Charging Tickets", section 10). The request does not verify
    /// the signature: the station does, against the ticket issuers SetTicketIssuers gave it.
    /// </summary>
    public class SetTicketStatusRequest : ARequest<SetTicketStatusRequest>,
                                          IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/setTicketStatusRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The EMSP, as its party, e.g. "DE*GDF".
        /// </summary>
        [Mandatory]
        public String         EMSP      { get; }

        /// <summary>
        /// The status list: the COSE_Sign bytes the EMSP signed, passed on unchanged.
        /// Base64 in JSON, a byte string in CBOR.
        /// </summary>
        [Mandatory]
        public Byte[]         Status    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SetTicketStatus request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EMSP">The EMSP, as its party, e.g. "DE*GDF".</param>
        /// <param name="Status">The status list: the COSE_Sign bytes the EMSP signed, passed on unchanged.</param>
        public SetTicketStatusRequest(SourceRouting                Destination,
                                      String                       EMSP,
                                      Byte[]                       Status,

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
                   nameof(SetTicketStatusRequest)[..^7],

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

            this.EMSP    = EMSP;
            this.Status  = Status ?? [];

            unchecked
            {

                var statusHashCode = new HashCode();
                statusHashCode.AddBytes(this.Status);

                hashCode = this.EMSP.GetHashCode() * 3 ^
                           statusHashCode.ToHashCode() * 5 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SetTicketStatus request.
        /// </summary>
        public static SetTicketStatusRequest Parse(JObject                                              JSON,
                                                   Request_Id                                           RequestId,
                                                   SourceRouting                                        Destination,
                                                   NetworkPath                                          NetworkPath,
                                                   DateTimeOffset?                                      RequestTimestamp                   = null,
                                                   TimeSpan?                                            RequestTimeout                     = null,
                                                   EventTracking_Id?                                    EventTrackingId                    = null,
                                                   CustomJObjectParserDelegate<SetTicketStatusRequest>?  CustomSetTicketStatusRequestParser   = null)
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
                         CustomSetTicketStatusRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a SetTicketStatus request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out SetTicketStatusRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SetTicketStatus request.
        /// </summary>
        public static Boolean TryParse(JObject                                              JSON,
                                       Request_Id                                           RequestId,
                                       SourceRouting                                        Destination,
                                       NetworkPath                                          NetworkPath,
                                       [NotNullWhen(true)]  out SetTicketStatusRequest?     SetTicketStatusRequest,
                                       [NotNullWhen(false)] out String?                     ErrorResponse,
                                       DateTimeOffset?                                      RequestTimestamp                   = null,
                                       TimeSpan?                                            RequestTimeout                     = null,
                                       EventTracking_Id?                                    EventTrackingId                    = null,
                                       CustomJObjectParserDelegate<SetTicketStatusRequest>?  CustomSetTicketStatusRequestParser   = null)
        {

            try
            {

                SetTicketStatusRequest = null;

                #region EMSP                 [mandatory]

                if (!JSON.ParseMandatoryText("emsp",
                                             "e-mobility provider",
                                             out String? EMSP,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Status               [mandatory]

                if (!JSON.ParseMandatoryText("status",
                                             "signed status list",
                                             out String? StatusBase64,
                                             out ErrorResponse))
                {
                    return false;
                }

                Byte[] Status;

                try
                {
                    Status = Convert.FromBase64String(StatusBase64!.Trim());
                }
                catch (FormatException)
                {
                    ErrorResponse = "The given 'status' is not Base64!";
                    return false;
                }

                if (Status.Length == 0)
                {
                    ErrorResponse = "The given 'status' must not be empty!";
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


                SetTicketStatusRequest = new SetTicketStatusRequest(

                                             Destination,
                                             EMSP!.Trim(),
                                             Status,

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

                if (CustomSetTicketStatusRequestParser is not null)
                    SetTicketStatusRequest = CustomSetTicketStatusRequestParser(JSON,
                                                                                SetTicketStatusRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetTicketStatusRequest  = null;
                ErrorResponse           = "The given JSON representation of a SetTicketStatus request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSetTicketStatusRequestSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSetTicketStatusRequestSerializer">A delegate to serialize custom SetTicketStatus requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                                  IncludeJSONLDContext                     = false,
                              CustomJObjectSerializerDelegate<SetTicketStatusRequest>?  CustomSetTicketStatusRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?              CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?             CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",    DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("emsp",        EMSP),

                                 // Standard Base64, with padding.
                                 new JProperty("status",      Convert.ToBase64String(Status)),

                           Signatures.Any()
                               ? new JProperty("signatures",  new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                       CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",  CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSetTicketStatusRequestSerializer is not null
                       ? CustomSetTicketStatusRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out SetTicketStatusRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SetTicketStatus request - the keys of
        /// its JSON object, and its values as what they are: the status list as a byte string.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SetTicketStatusRequest">The SetTicketStatus request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomSetTicketStatusRequestParser">A delegate to read custom SetTicketStatus requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                          CBOR,
                                           Request_Id                                         RequestId,
                                           SourceRouting                                      Destination,
                                           NetworkPath                                        NetworkPath,
                                           [NotNullWhen(true)]  out SetTicketStatusRequest?   SetTicketStatusRequest,
                                           [NotNullWhen(false)] out String?                   ErrorResponse,
                                           DateTimeOffset?                                    RequestTimestamp                     = null,
                                           TimeSpan?                                          RequestTimeout                       = null,
                                           EventTracking_Id?                                  EventTrackingId                      = null,
                                           CustomCBORParserDelegate<SetTicketStatusRequest>?  CustomSetTicketStatusRequestParser   = null)
        {

            try
            {

                SetTicketStatusRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SetTicketStatus request is not a map!";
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

                // A byte string, not a text: what is not one is refused.
                if (!CBOR.ParseMandatoryBytes("status",
                                              "signed status list",
                                              out var Status,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (Status.Length == 0)
                {
                    ErrorResponse = "The given 'status' must not be empty!";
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


                SetTicketStatusRequest = new SetTicketStatusRequest(

                                             Destination,
                                             EMSP.Trim(),
                                             Status,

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

                if (CustomSetTicketStatusRequestParser is not null)
                    SetTicketStatusRequest = CustomSetTicketStatusRequestParser(CBOR,
                                                                                SetTicketStatusRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SetTicketStatusRequest = null;
                ErrorResponse = "The given CBOR representation of a SetTicketStatus request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSetTicketStatusRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SetTicketStatus request: the keys of its
        /// JSON object, and its values as what they are: the status list as a byte string.
        /// </summary>
        /// <param name="CustomSetTicketStatusRequestSerializer">A delegate to serialize custom SetTicketStatus requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SetTicketStatusRequest>? CustomSetTicketStatusRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("emsp",                      CBORValue.FromText(EMSP)),
                           ("status",                    CBORValue.FromBytes(Status)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomSetTicketStatusRequestSerializer is not null
                       ? CustomSetTicketStatusRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two SetTicketStatus requests for equality.
        /// </summary>
        public static Boolean operator == (SetTicketStatusRequest? SetTicketStatusRequest1,
                                           SetTicketStatusRequest? SetTicketStatusRequest2)

            => ReferenceEquals(SetTicketStatusRequest1, SetTicketStatusRequest2) ||
               (SetTicketStatusRequest1 is not null && SetTicketStatusRequest2 is not null && SetTicketStatusRequest1.Equals(SetTicketStatusRequest2));

        /// <summary>
        /// Compares two SetTicketStatus requests for inequality.
        /// </summary>
        public static Boolean operator != (SetTicketStatusRequest? SetTicketStatusRequest1,
                                           SetTicketStatusRequest? SetTicketStatusRequest2)

            => !(SetTicketStatusRequest1 == SetTicketStatusRequest2);

        #endregion

        #region IEquatable<SetTicketStatusRequest> Members

        /// <summary>
        /// Compares two SetTicketStatus requests for equality.
        /// </summary>
        public override Boolean Equals(Object? Object)

            => Object is SetTicketStatusRequest request &&
                   Equals(request);

        /// <summary>
        /// Compares two SetTicketStatus requests for equality.
        /// </summary>
        public override Boolean Equals(SetTicketStatusRequest? SetTicketStatusRequest)

            => SetTicketStatusRequest is not null &&

               String.Equals(EMSP, SetTicketStatusRequest.EMSP, StringComparison.Ordinal) &&
               Status.AsSpan().SequenceEqual(SetTicketStatusRequest.Status) &&

               base.GenericEquals(SetTicketStatusRequest);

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

            => $"{EMSP}: a status list of {Status.Length} bytes";

        #endregion

    }

}
