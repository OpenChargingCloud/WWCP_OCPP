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
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The PushDNS response: that the messages of the request were taken (white paper "DNS Push
    /// for OCPP", section 4.3). It carries nothing else: the messages of a PushDNS are
    /// unidirectional and have no DSO response, and a request that is not taken is answered
    /// with a CALLERROR.
    /// </summary>
    public class PushDNSResponse : AResponse<PushDNSRequest,
                                             PushDNSResponse>,
                                   IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/pushDNSResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new PushDNS response.
        /// </summary>
        /// <param name="Request">The PushDNS request leading to this response.</param>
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
        public PushDNSResponse(PushDNSRequest           Request,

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

            unchecked
            {
                hashCode = base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // {
        // }

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a PushDNS response.
        /// </summary>
        /// <param name="Request">The PushDNS request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomPushDNSResponseParser">A delegate to parse custom PushDNS responses.</param>
        public static PushDNSResponse Parse(PushDNSRequest                                 Request,
                                            JObject                                        JSON,
                                            SourceRouting                                  Destination,
                                            NetworkPath                                    NetworkPath,
                                            DateTimeOffset?                                ResponseTimestamp             = null,
                                            CustomJObjectParserDelegate<PushDNSResponse>?  CustomPushDNSResponseParser   = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var pushDNSResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomPushDNSResponseParser))
            {
                return pushDNSResponse;
            }

            throw new ArgumentException("The given JSON representation of a PushDNS response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out PushDNSResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a PushDNS response.
        /// </summary>
        /// <param name="Request">The PushDNS request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="PushDNSResponse">The parsed PushDNS response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomPushDNSResponseParser">A delegate to parse custom PushDNS responses.</param>
        public static Boolean TryParse(PushDNSRequest                                 Request,
                                       JObject                                        JSON,
                                       SourceRouting                                  Destination,
                                       NetworkPath                                    NetworkPath,
                                       [NotNullWhen(true)]  out PushDNSResponse?      PushDNSResponse,
                                       [NotNullWhen(false)] out String?               ErrorResponse,
                                       DateTimeOffset?                                ResponseTimestamp             = null,
                                       CustomJObjectParserDelegate<PushDNSResponse>?  CustomPushDNSResponseParser   = null)
        {

            try
            {

                PushDNSResponse = null;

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


                PushDNSResponse = new PushDNSResponse(

                                      Request,

                                      null,
                                      ResponseTimestamp,

                                      Destination,
                                      NetworkPath,

                                      null,
                                      null,
                                      Signatures,

                                      CustomData

                                  );

                if (CustomPushDNSResponseParser is not null)
                    PushDNSResponse = CustomPushDNSResponseParser(JSON,
                                                                  PushDNSResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                PushDNSResponse  = null;
                ErrorResponse    = "The given JSON representation of a PushDNS response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(IncludeJSONLDContext = false, CustomPushDNSResponseSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="IncludeJSONLDContext">Whether to include the JSON-LD context or not.</param>
        /// <param name="CustomPushDNSResponseSerializer">A delegate to serialize custom PushDNS responses.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                            IncludeJSONLDContext              = false,
                              CustomJObjectSerializerDelegate<PushDNSResponse>?  CustomPushDNSResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?        CustomSignatureSerializer         = null,
                              CustomJObjectSerializerDelegate<CustomData>?       CustomCustomDataSerializer        = null)
        {

            var json = JSONObject.Create(

                           IncludeJSONLDContext
                               ? new JProperty("@context",     DefaultJSONLDContext.ToString())
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomPushDNSResponseSerializer is not null
                       ? CustomPushDNSResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out PushDNSResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a PushDNS response - the keys of its JSON
        /// object.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="PushDNSResponse">The PushDNS response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomPushDNSResponseParser">A delegate to read custom PushDNS responses.</param>
        public static Boolean TryParseCBOR(PushDNSRequest                              Request,
                                           CBORValue                                   CBOR,
                                           SourceRouting                               Destination,
                                           NetworkPath                                 NetworkPath,
                                           [NotNullWhen(true)]  out PushDNSResponse?   PushDNSResponse,
                                           [NotNullWhen(false)] out String?            ErrorResponse,
                                           DateTimeOffset?                             ResponseTimestamp             = null,
                                           CustomCBORParserDelegate<PushDNSResponse>?  CustomPushDNSResponseParser   = null)
        {

            try
            {

                PushDNSResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a PushDNS response is not a map!";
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


                PushDNSResponse = new PushDNSResponse(

                                      Request,

                                      null,
                                      ResponseTimestamp,

                                      Destination,
                                      NetworkPath,

                                      null,
                                      null,
                                      Signatures,

                                      CustomData

                                  );

                if (CustomPushDNSResponseParser is not null)
                    PushDNSResponse = CustomPushDNSResponseParser(CBOR,
                                                                  PushDNSResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                PushDNSResponse  = null;
                ErrorResponse    = "The given CBOR representation of a PushDNS response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomPushDNSResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this PushDNS response: the keys of its JSON object.
        /// </summary>
        /// <param name="CustomPushDNSResponseSerializer">A delegate to serialize custom PushDNS responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<PushDNSResponse>? CustomPushDNSResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signatures",   OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",   CustomData?.ToCBOR())
                       );

            return CustomPushDNSResponseSerializer is not null
                       ? CustomPushDNSResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// The PushDNS failed because of a request error.
        /// </summary>
        /// <param name="Request">The PushDNS request.</param>
        public static PushDNSResponse RequestError(PushDNSRequest           Request,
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
        /// The PushDNS failed.
        /// </summary>
        /// <param name="Request">The PushDNS request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static PushDNSResponse FormationViolation(PushDNSRequest  Request,
                                                         String          ErrorDescription)

            => new (Request,
                    Result:  Result.FormationViolation(
                                 $"Invalid data format: {ErrorDescription}"
                             ));


        /// <summary>
        /// The PushDNS failed.
        /// </summary>
        /// <param name="Request">The PushDNS request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static PushDNSResponse SignatureError(PushDNSRequest  Request,
                                                     String          ErrorDescription)

            => new (Request,
                    Result:  Result.SignatureError(
                                 $"Invalid signature(s): {ErrorDescription}"
                             ));


        /// <summary>
        /// The PushDNS failed.
        /// </summary>
        /// <param name="Request">The PushDNS request.</param>
        /// <param name="Description">An optional error description.</param>
        public static PushDNSResponse Failed(PushDNSRequest  Request,
                                             String?         Description   = null)

            => new (Request,
                    Result:  Result.Server(Description));


        /// <summary>
        /// The PushDNS failed because of an exception.
        /// </summary>
        /// <param name="Request">The PushDNS request.</param>
        /// <param name="Exception">The exception.</param>
        public static PushDNSResponse ExceptionOccurred(PushDNSRequest  Request,
                                                        Exception       Exception)

            => new (Request,
                    Result:  Result.FromException(Exception));

        #endregion


        #region Operator overloading

        #region Operator == (PushDNSResponse1, PushDNSResponse2)

        /// <summary>
        /// Compares two PushDNS responses for equality.
        /// </summary>
        /// <param name="PushDNSResponse1">A PushDNS response.</param>
        /// <param name="PushDNSResponse2">Another PushDNS response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (PushDNSResponse? PushDNSResponse1,
                                           PushDNSResponse? PushDNSResponse2)
        {

            if (ReferenceEquals(PushDNSResponse1, PushDNSResponse2))
                return true;

            if (PushDNSResponse1 is null || PushDNSResponse2 is null)
                return false;

            return PushDNSResponse1.Equals(PushDNSResponse2);

        }

        #endregion

        #region Operator != (PushDNSResponse1, PushDNSResponse2)

        /// <summary>
        /// Compares two PushDNS responses for inequality.
        /// </summary>
        /// <param name="PushDNSResponse1">A PushDNS response.</param>
        /// <param name="PushDNSResponse2">Another PushDNS response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (PushDNSResponse? PushDNSResponse1,
                                           PushDNSResponse? PushDNSResponse2)

            => !(PushDNSResponse1 == PushDNSResponse2);

        #endregion

        #endregion

        #region IEquatable<PushDNSResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two PushDNS responses for equality.
        /// </summary>
        /// <param name="Object">A PushDNS response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is PushDNSResponse pushDNSResponse &&
                   Equals(pushDNSResponse);

        #endregion

        #region Equals(PushDNSResponse)

        /// <summary>
        /// Compares two PushDNS responses for equality.
        /// </summary>
        /// <param name="PushDNSResponse">A PushDNS response to compare with.</param>
        public override Boolean Equals(PushDNSResponse? PushDNSResponse)

            => PushDNSResponse is not null &&

               base.GenericEquals(PushDNSResponse);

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

            => Result.ResultCode == ResultCode.OK
                   ? "Taken"
                   : $"Not taken: {Result.ResultCode}";

        #endregion

    }

}
