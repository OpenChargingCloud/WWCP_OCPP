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

namespace cloud.charging.open.protocols.OCPPv1_6.CS
{

    /// <summary>
    /// The UpdateSignerRole request: other keys for a signer role, as a signed role assignment of a greater version.
    /// </summary>
    /// <remarks>
    /// White paper "Signed OCPP Messages and Signer Roles", section 6.4: the
    /// message of OCPP 2.1, as an action of OCPP 1.6.
    /// </remarks>
    public class UpdateSignerRoleRequest : ARequest<UpdateSignerRoleRequest>,
                                          IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v1.6/cp/updateSignerRoleRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext  Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The signed role assignment, as it is to be stored: the role, its keys and its version.
        /// </summary>
        [Mandatory]
        public JObject             SignerRole           { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new UpdateSignerRole request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="SignerRole">The signed role assignment, as it is to be stored.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// 
        /// <param name="SignKeys">An optional enumeration of keys to sign this request.</param>
        /// <param name="SignInfos">An optional enumeration of key algorithm information to sign this request.</param>
        /// <param name="Signatures">An optional enumeration of cryptographic signatures for this message.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// 
        /// <param name="RequestId">An optional request identification.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">The timeout of this request.</param>
        /// <param name="EventTrackingId">An event tracking identification for correlating this request with other events.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="SerializationFormat">The optional serialization format for this request.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public UpdateSignerRoleRequest(SourceRouting            Destination,
                                      JObject                  SignerRole,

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
                   nameof(UpdateSignerRoleRequest)[..^7],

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

            this.SignerRole = (JObject) SignerRole.DeepClone();

            unchecked
            {
                hashCode = (this.SignerRole.ToString(Newtonsoft.Json.Formatting.None).GetHashCode()) * 3 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // tba.

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of an UpdateSignerRole request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomUpdateSignerRoleRequestParser">An optional delegate to parse custom UpdateSignerRole requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static UpdateSignerRoleRequest Parse(JObject                                               JSON,
                                                   Request_Id                                            RequestId,
                                                   SourceRouting                                         Destination,
                                                   NetworkPath                                           NetworkPath,
                                                   DateTimeOffset?                                       RequestTimestamp                     = null,
                                                   TimeSpan?                                             RequestTimeout                       = null,
                                                   EventTracking_Id?                                     EventTrackingId                      = null,
                                                   CustomJObjectParserDelegate<UpdateSignerRoleRequest>?  CustomUpdateSignerRoleRequestParser   = null,
                                                   CustomJObjectParserDelegate<Signature>?               CustomSignatureParser                = null,
                                                   CustomJObjectParserDelegate<CustomData>?              CustomCustomDataParser               = null)
        {


            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var updateSignerRoleRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomUpdateSignerRoleRequestParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return updateSignerRoleRequest;
            }

            throw new ArgumentException("The given JSON representation of an UpdateSignerRole request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out UpdateSignerRoleRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of an UpdateSignerRole request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="UpdateSignerRoleRequest">The parsed UpdateSignerRole request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomUpdateSignerRoleRequestParser">An optional delegate to parse custom UpdateSignerRole requests.</param>
        public static Boolean TryParse(JObject                                               JSON,
                                       Request_Id                                            RequestId,
                                       SourceRouting                                         Destination,
                                       NetworkPath                                           NetworkPath,
                                       [NotNullWhen(true)]  out UpdateSignerRoleRequest?      UpdateSignerRoleRequest,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       DateTimeOffset?                                       RequestTimestamp                     = null,
                                       TimeSpan?                                             RequestTimeout                       = null,
                                       EventTracking_Id?                                     EventTrackingId                      = null,
                                       CustomJObjectParserDelegate<UpdateSignerRoleRequest>?  CustomUpdateSignerRoleRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?               CustomSignatureParser                = null,
                                       CustomJObjectParserDelegate<CustomData>?              CustomCustomDataParser               = null)
        {

            try
            {

                UpdateSignerRoleRequest = null;

                #region SignerRole           [mandatory]

                // As it was received: its signatures are over what it says, member for member.
                if (JSON["signerRole"] is not JObject SignerRole)
                {
                    ErrorResponse = "The role assignment is missing, or is not an object!";
                    return false;
                }

                #endregion

                #region Signatures    [optional, OCPP_CSE]

                if (JSON.ParseOptionalHashSet("signatures",
                                              "cryptographic signatures",
                                              Signature.TryParse,
                                              out HashSet<Signature> signatures,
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
                                           out CustomData? customData,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                UpdateSignerRoleRequest = new UpdateSignerRoleRequest(

                                             Destination,
                                             SignerRole,

                                             null,
                                             null,
                                             signatures,

                                             customData,

                                             RequestId,
                                             RequestTimestamp,
                                             RequestTimeout,
                                             EventTrackingId,
                                             NetworkPath

                                         );

                if (CustomUpdateSignerRoleRequestParser is not null)
                    UpdateSignerRoleRequest = CustomUpdateSignerRoleRequestParser(JSON,
                                                                                UpdateSignerRoleRequest);

                return true;

            }
            catch (Exception e)
            {
                UpdateSignerRoleRequest  = null;
                ErrorResponse           = "The given JSON representation of an UpdateSignerRole request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomUpdateSignerRoleRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomUpdateSignerRoleRequestSerializer">A delegate to serialize custom UpdateSignerRole requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<UpdateSignerRoleRequest>?  CustomUpdateSignerRoleRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?               CustomSignatureSerializer                = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("signerRole",          SignerRole.DeepClone()),

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomUpdateSignerRoleRequestSerializer is not null
                       ? CustomUpdateSignerRoleRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out UpdateSignerRoleRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of an UpdateSignerRole request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="UpdateSignerRoleRequest">The UpdateSignerRole request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomUpdateSignerRoleRequestParser">A delegate to read custom UpdateSignerRole requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                          CBOR,
                                           Request_Id                                         RequestId,
                                           SourceRouting                                      Destination,
                                           NetworkPath                                        NetworkPath,
                                           [NotNullWhen(true)]  out UpdateSignerRoleRequest?   UpdateSignerRoleRequest,
                                           [NotNullWhen(false)] out String?                   ErrorResponse,
                                           DateTimeOffset?                                    RequestTimestamp                     = null,
                                           TimeSpan?                                          RequestTimeout                       = null,
                                           EventTracking_Id?                                  EventTrackingId                      = null,
                                           CustomCBORParserDelegate<UpdateSignerRoleRequest>?  CustomUpdateSignerRoleRequestParser   = null)
        {

            try
            {

                UpdateSignerRoleRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of an UpdateSignerRole request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatory("signerRole",
                                         "role assignment",
                                         SignedObjectCBORExtensions.TryParseJSONObject,
                                         out JObject? SignerRole,
                                         out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalList<Signature>("signatures",
                                               "cryptographic signatures",
                                               OCPPCBORExtensions.TryParseSignature,
                                               out var signatures,
                                               out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? customData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;


                UpdateSignerRoleRequest = new UpdateSignerRoleRequest(

                                             Destination,
                                             SignerRole,

                                             null,
                                             null,
                                             signatures,

                                             customData,

                                             RequestId,
                                             RequestTimestamp,
                                             RequestTimeout,
                                             EventTrackingId,
                                             NetworkPath

                                         );

                if (CustomUpdateSignerRoleRequestParser is not null)
                    UpdateSignerRoleRequest = CustomUpdateSignerRoleRequestParser(CBOR,
                                                                               UpdateSignerRoleRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                UpdateSignerRoleRequest = null;
                ErrorResponse = "The given CBOR representation of an UpdateSignerRole request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomUpdateSignerRoleRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this UpdateSignerRole request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomUpdateSignerRoleRequestSerializer">A delegate to serialize custom UpdateSignerRole requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<UpdateSignerRoleRequest>? CustomUpdateSignerRoleRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("signerRole",                SignedObjectCBORExtensions.ToCBOR(SignerRole)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomUpdateSignerRoleRequestSerializer is not null
                       ? CustomUpdateSignerRoleRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (UpdateSignerRoleRequest1, UpdateSignerRoleRequest2)

        /// <summary>
        /// Compares two UpdateSignerRole requests for equality.
        /// </summary>
        /// <param name="UpdateSignerRoleRequest1">An UpdateSignerRole request.</param>
        /// <param name="UpdateSignerRoleRequest2">Another UpdateSignerRole request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (UpdateSignerRoleRequest? UpdateSignerRoleRequest1,
                                           UpdateSignerRoleRequest? UpdateSignerRoleRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(UpdateSignerRoleRequest1, UpdateSignerRoleRequest2))
                return true;

            // If one is null, but not both, return false.
            if (UpdateSignerRoleRequest1 is null || UpdateSignerRoleRequest2 is null)
                return false;

            return UpdateSignerRoleRequest1.Equals(UpdateSignerRoleRequest2);

        }

        #endregion

        #region Operator != (UpdateSignerRoleRequest1, UpdateSignerRoleRequest2)

        /// <summary>
        /// Compares two UpdateSignerRole requests for inequality.
        /// </summary>
        /// <param name="UpdateSignerRoleRequest1">An UpdateSignerRole request.</param>
        /// <param name="UpdateSignerRoleRequest2">Another UpdateSignerRole request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (UpdateSignerRoleRequest? UpdateSignerRoleRequest1,
                                           UpdateSignerRoleRequest? UpdateSignerRoleRequest2)

            => !(UpdateSignerRoleRequest1 == UpdateSignerRoleRequest2);

        #endregion

        #endregion

        #region IEquatable<UpdateSignerRoleRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two UpdateSignerRole requests for equality.
        /// </summary>
        /// <param name="Object">An UpdateSignerRole request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is UpdateSignerRoleRequest updateSignerRoleRequest &&
                   Equals(updateSignerRoleRequest);

        #endregion

        #region Equals(UpdateSignerRoleRequest)

        /// <summary>
        /// Compares two UpdateSignerRole requests for equality.
        /// </summary>
        /// <param name="UpdateSignerRoleRequest">An UpdateSignerRole request to compare with.</param>
        public override Boolean Equals(UpdateSignerRoleRequest? UpdateSignerRoleRequest)

            => UpdateSignerRoleRequest is not null &&

               JToken.DeepEquals(SignerRole, UpdateSignerRoleRequest.SignerRole) &&

               base.GenericEquals(UpdateSignerRoleRequest);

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

            => $"Role: {SignerRole["role"]}, version {SignerRole["version"]}";

        #endregion

    }

}
