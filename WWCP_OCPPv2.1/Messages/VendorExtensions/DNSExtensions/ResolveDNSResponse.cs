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
    /// The ResolveDNS response: one DNS answer for every query of the request, in their order
    /// (white paper "DNS over OCPP", section 3.2). It has no status: whatever went wrong with a
    /// query is said in its answer.
    /// </summary>
    public class ResolveDNSResponse : AResponse<ResolveDNSRequest,
                                                ResolveDNSResponse>,
                                      IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/resolveDNSResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext          Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The DNS answers: one complete DNS message in wire format for every query, in their order.
        /// </summary>
        [Mandatory]
        public IReadOnlyList<Byte[]>  Answers    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new ResolveDNS response.
        /// </summary>
        /// <param name="Request">The ResolveDNS request leading to this response.</param>
        /// <param name="Answers">The DNS answers: one for every query, in their order.</param>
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
        public ResolveDNSResponse(ResolveDNSRequest        Request,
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
        //   "answers":  [ "AACBgAABAAEAAAABB2V4YW1wbGUDY29tAAABAAHADAABAAEAAA4QAARduNgiAAApEAAAAAAAAAA=" ]
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a ResolveDNS response.
        /// </summary>
        /// <param name="Request">The ResolveDNS request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomResolveDNSResponseParser">A delegate to parse custom ResolveDNS responses.</param>
        public static ResolveDNSResponse Parse(ResolveDNSRequest                                 Request,
                                               JObject                                           JSON,
                                               SourceRouting                                     Destination,
                                               NetworkPath                                       NetworkPath,
                                               DateTimeOffset?                                   ResponseTimestamp                = null,
                                               CustomJObjectParserDelegate<ResolveDNSResponse>?  CustomResolveDNSResponseParser   = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var resolveDNSResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomResolveDNSResponseParser))
            {
                return resolveDNSResponse;
            }

            throw new ArgumentException("The given JSON representation of a ResolveDNS response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out ResolveDNSResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a ResolveDNS response: as many answers as
        /// the request had queries.
        /// </summary>
        /// <param name="Request">The ResolveDNS request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResolveDNSResponse">The parsed ResolveDNS response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomResolveDNSResponseParser">A delegate to parse custom ResolveDNS responses.</param>
        public static Boolean TryParse(ResolveDNSRequest                                 Request,
                                       JObject                                           JSON,
                                       SourceRouting                                     Destination,
                                       NetworkPath                                       NetworkPath,
                                       [NotNullWhen(true)]  out ResolveDNSResponse?      ResolveDNSResponse,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       DateTimeOffset?                                   ResponseTimestamp                = null,
                                       CustomJObjectParserDelegate<ResolveDNSResponse>?  CustomResolveDNSResponseParser   = null)
        {

            try
            {

                ResolveDNSResponse = null;

                if (!ResolveDNSWire.TryParseJSON(JSON, "answers", false, out var answers, out ErrorResponse))
                    return false;

                if (answers.Count != Request.Queries.Count)
                {
                    ErrorResponse = $"The response has {answers.Count} answers for {Request.Queries.Count} queries!";
                    return false;
                }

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


                ResolveDNSResponse = new ResolveDNSResponse(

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

                if (CustomResolveDNSResponseParser is not null)
                    ResolveDNSResponse = CustomResolveDNSResponseParser(JSON,
                                                                        ResolveDNSResponse);

                return true;

            }
            catch (Exception e)
            {
                ResolveDNSResponse  = null;
                ErrorResponse       = "The given JSON representation of a ResolveDNS response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomResolveDNSResponseSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomResolveDNSResponseSerializer">A delegate to serialize custom ResolveDNS responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                               IncludeJSONLDContext                 = false,
                              CustomJObjectSerializerDelegate<ResolveDNSResponse>?  CustomResolveDNSResponseSerializer   = null,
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

            return CustomResolveDNSResponseSerializer is not null
                       ? CustomResolveDNSResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out ResolveDNSResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a ResolveDNS response - the keys of its JSON
        /// object, and the DNS messages as byte strings.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="ResolveDNSResponse">The ResolveDNS response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomResolveDNSResponseParser">A delegate to read custom ResolveDNS responses.</param>
        public static Boolean TryParseCBOR(ResolveDNSRequest                              Request,
                                           CBORValue                                      CBOR,
                                           SourceRouting                                  Destination,
                                           NetworkPath                                    NetworkPath,
                                           [NotNullWhen(true)]  out ResolveDNSResponse?   ResolveDNSResponse,
                                           [NotNullWhen(false)] out String?               ErrorResponse,
                                           DateTimeOffset?                                ResponseTimestamp                = null,
                                           CustomCBORParserDelegate<ResolveDNSResponse>?  CustomResolveDNSResponseParser   = null)
        {

            try
            {

                ResolveDNSResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a ResolveDNS response is not a map!";
                    return false;
                }

                if (!ResolveDNSWire.TryParseCBOR(CBOR, "answers", false, out var answers, out ErrorResponse))
                    return false;

                if (answers.Count != Request.Queries.Count)
                {
                    ErrorResponse = $"The response has {answers.Count} answers for {Request.Queries.Count} queries!";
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


                ResolveDNSResponse = new ResolveDNSResponse(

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

                if (CustomResolveDNSResponseParser is not null)
                    ResolveDNSResponse = CustomResolveDNSResponseParser(CBOR,
                                                                        ResolveDNSResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ResolveDNSResponse  = null;
                ErrorResponse       = "The given CBOR representation of a ResolveDNS response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomResolveDNSResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this ResolveDNS response: the keys of its JSON object,
        /// and the DNS messages as byte strings.
        /// </summary>
        /// <param name="CustomResolveDNSResponseSerializer">A delegate to serialize custom ResolveDNS responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ResolveDNSResponse>? CustomResolveDNSResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("answers",      ResolveDNSWire.ToCBOR(Answers)),
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomResolveDNSResponseSerializer is not null
                       ? CustomResolveDNSResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The ResolveDNS failed because of a request error.
        /// </summary>
        /// <param name="Request">The ResolveDNS request.</param>
        public static ResolveDNSResponse RequestError(ResolveDNSRequest        Request,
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
        /// The ResolveDNS failed.
        /// </summary>
        /// <param name="Request">The ResolveDNS request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static ResolveDNSResponse FormationViolation(ResolveDNSRequest  Request,
                                                            String             ErrorDescription)

            => new (Request,
                    [],
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The ResolveDNS failed.
        /// </summary>
        /// <param name="Request">The ResolveDNS request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static ResolveDNSResponse SignatureError(ResolveDNSRequest  Request,
                                                        String             ErrorDescription)

            => new (Request,
                    [],
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The ResolveDNS failed.
        /// </summary>
        /// <param name="Request">The ResolveDNS request.</param>
        /// <param name="Description">An optional error description.</param>
        public static ResolveDNSResponse Failed(ResolveDNSRequest  Request,
                                                String?            Description   = null)

            => new (Request,
                    [],
                    Result:  Result.Server(Description));


        /// <summary>
        /// The ResolveDNS failed because of an exception.
        /// </summary>
        /// <param name="Request">The ResolveDNS request.</param>
        /// <param name="Exception">The exception.</param>
        public static ResolveDNSResponse ExceptionOccurred(ResolveDNSRequest  Request,
                                                           Exception          Exception)

            => new (Request,
                    [],
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (ResolveDNSResponse1, ResolveDNSResponse2)

        /// <summary>
        /// Compares two ResolveDNS responses for equality.
        /// </summary>
        /// <param name="ResolveDNSResponse1">A ResolveDNS response.</param>
        /// <param name="ResolveDNSResponse2">Another ResolveDNS response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (ResolveDNSResponse? ResolveDNSResponse1,
                                           ResolveDNSResponse? ResolveDNSResponse2)
        {

            if (ReferenceEquals(ResolveDNSResponse1, ResolveDNSResponse2))
                return true;

            if (ResolveDNSResponse1 is null || ResolveDNSResponse2 is null)
                return false;

            return ResolveDNSResponse1.Equals(ResolveDNSResponse2);

        }

        #endregion

        #region Operator != (ResolveDNSResponse1, ResolveDNSResponse2)

        /// <summary>
        /// Compares two ResolveDNS responses for inequality.
        /// </summary>
        /// <param name="ResolveDNSResponse1">A ResolveDNS response.</param>
        /// <param name="ResolveDNSResponse2">Another ResolveDNS response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (ResolveDNSResponse? ResolveDNSResponse1,
                                           ResolveDNSResponse? ResolveDNSResponse2)

            => !(ResolveDNSResponse1 == ResolveDNSResponse2);

        #endregion

        #endregion

        #region IEquatable<ResolveDNSResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two ResolveDNS responses for equality.
        /// </summary>
        /// <param name="Object">A ResolveDNS response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ResolveDNSResponse resolveDNSResponse &&
                   Equals(resolveDNSResponse);

        #endregion

        #region Equals(ResolveDNSResponse)

        /// <summary>
        /// Compares two ResolveDNS responses for equality.
        /// </summary>
        /// <param name="ResolveDNSResponse">A ResolveDNS response to compare with.</param>
        public override Boolean Equals(ResolveDNSResponse? ResolveDNSResponse)

            => ResolveDNSResponse is not null &&

               Answers.Count == ResolveDNSResponse.Answers.Count &&
               Answers.Zip(ResolveDNSResponse.Answers).All(pair => pair.First.AsSpan().SequenceEqual(pair.Second)) &&

               base.GenericEquals(ResolveDNSResponse);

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

            => $"{Answers.Count} DNS {(Answers.Count == 1 ? "answer" : "answers")}";

        #endregion

    }

}
