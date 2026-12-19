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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The SubscribeDNS response: the DSO responses to the messages of the request with a
    /// nonzero MESSAGE ID, in their order - none for a unidirectional message (white paper "DNS
    /// Push for OCPP", section 4.3). It has no status: whatever went wrong with a message is said
    /// in its DSO response.
    /// </summary>
    public class SubscribeDNSResponse : AResponse<SubscribeDNSRequest,
                                                SubscribeDNSResponse>,
                                      IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/subscribeDNSResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext          Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The DSO responses: 0 to 16 complete DSO messages in wire format, one for every message
        /// of the request with a nonzero MESSAGE ID, in their order.
        /// </summary>
        [Mandatory]
        public IReadOnlyList<Byte[]>  Answers    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new SubscribeDNS response.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request leading to this response.</param>
        /// <param name="Answers">The DSO responses: one for every message with a nonzero MESSAGE ID, in their order.</param>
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
        public SubscribeDNSResponse(SubscribeDNSRequest        Request,
                                  IEnumerable<Byte[]>      Answers,

                                  Result?                  Result                = null,
                                  DateTimeOffset?          ResponseTimestamp     = null,

                                  SourceRouting?           Destination           = null,
                                  NetworkPath?             NetworkPath           = null,

                                  IEnumerable<KeyPair>?    SignKeys              = null,
                                  IEnumerable<SignInfo>?   SignInfos             = null,
                                  IEnumerable<Signature>?  Signatures            = null,

                                  CustomData?              CustomData            = null,

                                  SerializationFormats?    SerializationFormat   = null,
                                  CancellationToken        CancellationToken     = default)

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

            this.Answers = [.. Answers];

            unchecked
            {

                var answersHash = 0;

                foreach (var answer in this.Answers)
                    answersHash = answersHash * 31 ^ Convert.ToBase64String(answer).GetHashCode();

                hashCode = answersHash * 3 ^
                           base.GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //   "answers":  [ "AAGwAAAAAAAAAAAA" ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a SubscribeDNS response.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSubscribeDNSResponseParser">A delegate to parse custom SubscribeDNS responses.</param>
        public static SubscribeDNSResponse Parse(SubscribeDNSRequest                                 Request,
                                               JObject                                           JSON,
                                               SourceRouting                                     Destination,
                                               NetworkPath                                       NetworkPath,
                                               DateTimeOffset?                                   ResponseTimestamp                = null,
                                               CustomJObjectParserDelegate<SubscribeDNSResponse>?  CustomSubscribeDNSResponseParser   = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var subscribeDNSResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomSubscribeDNSResponseParser))
            {
                return subscribeDNSResponse;
            }

            throw new ArgumentException("The given JSON representation of a SubscribeDNS response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out SubscribeDNSResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a SubscribeDNS response: no more answers
        /// than the request had messages.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="SubscribeDNSResponse">The parsed SubscribeDNS response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSubscribeDNSResponseParser">A delegate to parse custom SubscribeDNS responses.</param>
        public static Boolean TryParse(SubscribeDNSRequest                                 Request,
                                       JObject                                           JSON,
                                       SourceRouting                                     Destination,
                                       NetworkPath                                       NetworkPath,
                                       [NotNullWhen(true)]  out SubscribeDNSResponse?      SubscribeDNSResponse,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       DateTimeOffset?                                   ResponseTimestamp                = null,
                                       CustomJObjectParserDelegate<SubscribeDNSResponse>?  CustomSubscribeDNSResponseParser   = null)
        {

            try
            {

                SubscribeDNSResponse = null;

                if (!DNSPushWire.TryParseSubscribeAnswers(JSON, out var answers, out ErrorResponse))
                    return false;

                if (!DNSPushWire.TryAnswerCount(answers.Count, Request.Messages.Count, out ErrorResponse))
                    return false;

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


                SubscribeDNSResponse = new SubscribeDNSResponse(

                                         Request,
                                         answers,

                                         null,
                                         ResponseTimestamp,

                                         Destination,
                                         NetworkPath,

                                         null,
                                         null,
                                         Signatures,

                                         CustomData

                                     );

                if (CustomSubscribeDNSResponseParser is not null)
                    SubscribeDNSResponse = CustomSubscribeDNSResponseParser(JSON,
                                                                        SubscribeDNSResponse);

                return true;

            }
            catch (Exception e)
            {
                SubscribeDNSResponse  = null;
                ErrorResponse       = "The given JSON representation of a SubscribeDNS response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomSubscribeDNSResponseSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomSubscribeDNSResponseSerializer">A delegate to serialize custom SubscribeDNS responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                               IncludeJSONLDContext                 = false,
                              CustomJObjectSerializerDelegate<SubscribeDNSResponse>?  CustomSubscribeDNSResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?           CustomSignatureSerializer            = null,
                              CustomJObjectSerializerDelegate<CustomData>?          CustomCustomDataSerializer           = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("answers",      ResolveDNSWire.ToJSON(Answers)),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomSubscribeDNSResponseSerializer is not null
                       ? CustomSubscribeDNSResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out SubscribeDNSResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a SubscribeDNS response - the keys of its JSON
        /// object, and the DSO messages as byte strings.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="SubscribeDNSResponse">The SubscribeDNS response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomSubscribeDNSResponseParser">A delegate to read custom SubscribeDNS responses.</param>
        public static Boolean TryParseCBOR(SubscribeDNSRequest                              Request,
                                           CBORValue                                      CBOR,
                                           SourceRouting                                  Destination,
                                           NetworkPath                                    NetworkPath,
                                           [NotNullWhen(true)]  out SubscribeDNSResponse?   SubscribeDNSResponse,
                                           [NotNullWhen(false)] out String?               ErrorResponse,
                                           DateTimeOffset?                                ResponseTimestamp                = null,
                                           CustomCBORParserDelegate<SubscribeDNSResponse>?  CustomSubscribeDNSResponseParser   = null)
        {

            try
            {

                SubscribeDNSResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a SubscribeDNS response is not a map!";
                    return false;
                }

                if (!DNSPushWire.TryParseSubscribeAnswers(CBOR, out var answers, out ErrorResponse))
                    return false;

                if (!DNSPushWire.TryAnswerCount(answers.Count, Request.Messages.Count, out ErrorResponse))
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


                SubscribeDNSResponse = new SubscribeDNSResponse(

                                         Request,
                                         answers,

                                         null,
                                         ResponseTimestamp,

                                         Destination,
                                         NetworkPath,

                                         null,
                                         null,
                                         Signatures,

                                         CustomData

                                     );

                if (CustomSubscribeDNSResponseParser is not null)
                    SubscribeDNSResponse = CustomSubscribeDNSResponseParser(CBOR,
                                                                        SubscribeDNSResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                SubscribeDNSResponse  = null;
                ErrorResponse       = "The given CBOR representation of a SubscribeDNS response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomSubscribeDNSResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this SubscribeDNS response: the keys of its JSON object,
        /// and the DSO messages as byte strings.
        /// </summary>
        /// <param name="CustomSubscribeDNSResponseSerializer">A delegate to serialize custom SubscribeDNS responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<SubscribeDNSResponse>? CustomSubscribeDNSResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("answers",      ResolveDNSWire.ToCBOR(Answers)),
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomSubscribeDNSResponseSerializer is not null
                       ? CustomSubscribeDNSResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The SubscribeDNS failed because of a request error.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request.</param>
        public static SubscribeDNSResponse RequestError(SubscribeDNSRequest        Request,
                                                      EventTracking_Id         EventTrackingId,
                                                      ResultCode               ErrorCode,
                                                      String?                  ErrorDescription    = null,
                                                      JObject?                 ErrorDetails        = null,
                                                      DateTimeOffset?          ResponseTimestamp   = null,

                                                      SourceRouting?           Destination         = null,
                                                      NetworkPath?             NetworkPath         = null,

                                                      IEnumerable<KeyPair>?    SignKeys            = null,
                                                      IEnumerable<SignInfo>?   SignInfos           = null,
                                                      IEnumerable<Signature>?  Signatures          = null,

                                                      CustomData?              CustomData          = null)

            => new (

                   Request,
                   [],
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
        /// The SubscribeDNS failed.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static SubscribeDNSResponse FormationViolation(SubscribeDNSRequest  Request,
                                                            String             ErrorDescription)

            => new (Request,
                    [],
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The SubscribeDNS failed.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static SubscribeDNSResponse SignatureError(SubscribeDNSRequest  Request,
                                                        String             ErrorDescription)

            => new (Request,
                    [],
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The SubscribeDNS failed.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request.</param>
        /// <param name="Description">An optional error description.</param>
        public static SubscribeDNSResponse Failed(SubscribeDNSRequest  Request,
                                                String?            Description   = null)

            => new (Request,
                    [],
                    Result:  Result.Server(Description));


        /// <summary>
        /// The SubscribeDNS failed because of an exception.
        /// </summary>
        /// <param name="Request">The SubscribeDNS request.</param>
        /// <param name="Exception">The exception.</param>
        public static SubscribeDNSResponse ExceptionOccurred(SubscribeDNSRequest  Request,
                                                           Exception          Exception)

            => new (Request,
                    [],
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (SubscribeDNSResponse1, SubscribeDNSResponse2)

        /// <summary>
        /// Compares two SubscribeDNS responses for equality.
        /// </summary>
        /// <param name="SubscribeDNSResponse1">A SubscribeDNS response.</param>
        /// <param name="SubscribeDNSResponse2">Another SubscribeDNS response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (SubscribeDNSResponse? SubscribeDNSResponse1,
                                           SubscribeDNSResponse? SubscribeDNSResponse2)
        {

            if (ReferenceEquals(SubscribeDNSResponse1, SubscribeDNSResponse2))
                return true;

            if (SubscribeDNSResponse1 is null || SubscribeDNSResponse2 is null)
                return false;

            return SubscribeDNSResponse1.Equals(SubscribeDNSResponse2);

        }

        #endregion

        #region Operator != (SubscribeDNSResponse1, SubscribeDNSResponse2)

        /// <summary>
        /// Compares two SubscribeDNS responses for inequality.
        /// </summary>
        /// <param name="SubscribeDNSResponse1">A SubscribeDNS response.</param>
        /// <param name="SubscribeDNSResponse2">Another SubscribeDNS response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (SubscribeDNSResponse? SubscribeDNSResponse1,
                                           SubscribeDNSResponse? SubscribeDNSResponse2)

            => !(SubscribeDNSResponse1 == SubscribeDNSResponse2);

        #endregion

        #endregion

        #region IEquatable<SubscribeDNSResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two SubscribeDNS responses for equality.
        /// </summary>
        /// <param name="Object">A SubscribeDNS response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SubscribeDNSResponse subscribeDNSResponse &&
                   Equals(subscribeDNSResponse);

        #endregion

        #region Equals(SubscribeDNSResponse)

        /// <summary>
        /// Compares two SubscribeDNS responses for equality.
        /// </summary>
        /// <param name="SubscribeDNSResponse">A SubscribeDNS response to compare with.</param>
        public override Boolean Equals(SubscribeDNSResponse? SubscribeDNSResponse)

            => SubscribeDNSResponse is not null &&

               Answers.Count == SubscribeDNSResponse.Answers.Count &&
               Answers.Zip(SubscribeDNSResponse.Answers).All(pair => pair.First.AsSpan().SequenceEqual(pair.Second)) &&

               base.GenericEquals(SubscribeDNSResponse);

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

            => $"{Answers.Count} DSO {(Answers.Count == 1 ? "response" : "responses")}";

        #endregion

    }

}
