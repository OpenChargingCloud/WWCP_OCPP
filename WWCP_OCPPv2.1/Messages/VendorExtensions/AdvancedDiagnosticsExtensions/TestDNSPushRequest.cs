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
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// The TestDNSPush request: subscribe to a probe name, and tell when the expected
    /// record arrives - the white paper "DNS Push in Operation", section 5.3.
    /// </summary>
    public class TestDNSPushRequest : ARequest<TestDNSPushRequest>,
                                    IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/testDNSPushRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Chosen by the CSMS; the notifications carry it.
        /// </summary>
        public Int32                   TestRequestId { get; }

        /// <summary>
        /// The probe name.
        /// </summary>
        public String                  Name { get; }

        /// <summary>
        /// The record, in presentation format, whose arrival completes the test.
        /// </summary>
        public String                  Expect { get; }

        /// <summary>
        /// The record type. Default: TXT.
        /// </summary>
        public String?                 Type { get; }

        /// <summary>
        /// Subscribe at this name server only.
        /// An instance of DNSServerController.
        /// </summary>
        public String?                 ServerId { get; }

        /// <summary>
        /// How long to wait for the expected record after subscribing, 1 to 600 s. Default: 60 s.
        /// </summary>
        public TimeSpan?               Timeout { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new TestDNSPush request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="TestRequestId">Chosen by the CSMS; the notifications carry it.</param>
        /// <param name="Name">The probe name.</param>
        /// <param name="Expect">The record, in presentation format, whose arrival completes the test.</param>
        /// <param name="Type">The record type. Default: TXT.</param>
        /// <param name="ServerId">Subscribe at this name server only. An instance of DNSServerController.</param>
        /// <param name="Timeout">How long to wait for the expected record after subscribing, 1 to 600 s. Default: 60 s.</param>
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
        public TestDNSPushRequest(SourceRouting           Destination,
                                 Int32                   TestRequestId,
                                 String                  Name,
                                 String                  Expect,
                                 String?                 Type = null,
                                 String?                 ServerId = null,
                                 TimeSpan?               Timeout = null,

                                 IEnumerable<KeyPair>?   SignKeys = null,
                                 IEnumerable<SignInfo>?  SignInfos = null,
                                 IEnumerable<Signature>? Signatures = null,

                                 CustomData?             CustomData = null,

                                 Request_Id?             RequestId = null,
                                 DateTimeOffset?         RequestTimestamp = null,
                                 TimeSpan?               RequestTimeout = null,
                                 EventTracking_Id?       EventTrackingId = null,
                                 NetworkPath?            NetworkPath = null,
                                 SerializationFormats?   SerializationFormat = null,
                                 CancellationToken       CancellationToken = default)

            : base(Destination,
                   nameof(TestDNSPushRequest)[..^7],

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

            if (String.IsNullOrWhiteSpace(Name))
                throw new ArgumentNullException(nameof(Name), "The given probe name must not be null or empty!");

            if (String.IsNullOrWhiteSpace(Expect))
                throw new ArgumentNullException(nameof(Expect), "The given expected record must not be null or empty!");

            this.TestRequestId = TestRequestId;
            this.Name = Name.Trim();
            this.Expect = Expect.Trim();
            this.Type = Type?.Trim();
            this.ServerId = ServerId?.Trim();
            this.Timeout = Timeout;

            unchecked
            {
                hashCode = this.TestRequestId.GetHashCode() * 31 ^
                           this.Name.GetHashCode() * 31 ^
                           this.Expect.GetHashCode() * 31 ^
                           (this.Type?.GetHashCode() ?? 0) * 31 ^
                           (this.ServerId?.GetHashCode() ?? 0) * 31 ^
                           this.Timeout.GetHashCode() * 31 ^
                           base.GetHashCode();
            }

        }

        #endregion


        #region Documentation

        // See the white paper "DNS Push in Operation", section 5.3.

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a TestDNSPush request.
        /// </summary>
        public static TestDNSPushRequest Parse(JObject                                   JSON,
                                 Request_Id                                RequestId,
                                 SourceRouting                             Destination,
                                 NetworkPath                               NetworkPath,
                                 DateTimeOffset?                           RequestTimestamp   = null,
                                 TimeSpan?                                 RequestTimeout     = null,
                                 EventTracking_Id?                         EventTrackingId    = null,
                                 CustomJObjectParserDelegate<TestDNSPushRequest>?  CustomTestDNSPushRequestParser   = null)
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
                         CustomTestDNSPushRequestParser))
            {
                return request;
            }

            throw new ArgumentException("The given JSON representation of a TestDNSPush request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out TestDNSPushRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a TestDNSPush request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="TestDNSPushRequest">The parsed TestDNSPush request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomTestDNSPushRequestParser">An optional delegate to parse custom TestDNSPush requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom data.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       Request_Id                                RequestId,
                                       SourceRouting                             Destination,
                                       NetworkPath                               NetworkPath,
                                       [NotNullWhen(true)]  out TestDNSPushRequest?  TestDNSPushRequest,
                                       [NotNullWhen(false)] out String?          ErrorResponse,
                                       DateTimeOffset?                           RequestTimestamp         = null,
                                       TimeSpan?                                 RequestTimeout           = null,
                                       EventTracking_Id?                         EventTrackingId          = null,
                                       CustomJObjectParserDelegate<TestDNSPushRequest>?  CustomTestDNSPushRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?   CustomSignatureParser    = null,
                                       CustomJObjectParserDelegate<CustomData>?  CustomCustomDataParser   = null)
        {

            try
            {

                TestDNSPushRequest = null;

                if (!JSON.ParseMandatory("requestId",
                                         "request identification",
                                         out Int32 _testRequestId,
                                         out ErrorResponse))
                {
                    return false;
                }

                if (!JSON.ParseMandatoryText("name",
                                             "probe name",
                                             out var _name,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_name.Length > 255)
                {
                    ErrorResponse = "'name' must be at most 255 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_name))
                {
                    ErrorResponse = "'name' must not be empty!";
                    return false;
                }

                if (!JSON.ParseMandatoryText("expect",
                                             "expected record",
                                             out var _expect,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_expect.Length > 255)
                {
                    ErrorResponse = "'expect' must be at most 255 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_expect))
                {
                    ErrorResponse = "'expect' must not be empty!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "type", out var _type, out ErrorResponse))
                    return false;

                if (_type is not null && _type.Length > 16)
                {
                    ErrorResponse = "'type' must be at most 16 characters long!";
                    return false;
                }

                if (!DNSPushTests.TryText(JSON, "serverId", out var _serverId, out ErrorResponse))
                    return false;

                if (_serverId is not null && _serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                if (!DNSPushTests.TryUInt32(JSON, "timeout", 0, out var _timeout, out ErrorResponse))
                    return false;

                if (_timeout.HasValue && (_timeout.Value < 1 || _timeout.Value > 600))
                {
                    ErrorResponse = "'timeout' must be 1 to 600 seconds!";
                    return false;
                }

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


                TestDNSPushRequest = new TestDNSPushRequest(

                           Destination,
                           _testRequestId,
                           _name,
                           _expect,
                           _type,
                           _serverId,
                           _timeout.HasValue ? TimeSpan.FromSeconds(_timeout.Value) : null,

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

                if (CustomTestDNSPushRequestParser is not null)
                    TestDNSPushRequest = CustomTestDNSPushRequestParser(JSON, TestDNSPushRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TestDNSPushRequest  = null;
                ErrorResponse = "The given JSON representation of a TestDNSPush request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomTestDNSPushRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomTestDNSPushRequestSerializer">A delegate to serialize custom TestDNSPush requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<TestDNSPushRequest>?  CustomTestDNSPushRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?   CustomSignatureSerializer    = null,
                              CustomJObjectSerializerDelegate<CustomData>?  CustomCustomDataSerializer   = null)
        {

            var json = JSONObject.Create(

                           new JProperty("requestId", TestRequestId),
                           new JProperty("name", Name),
                           new JProperty("expect", Expect),
                           Type is not null ? new JProperty("type", Type) : null,
                           ServerId is not null ? new JProperty("serverId", ServerId) : null,
                           Timeout.HasValue ? new JProperty("timeout", (UInt32) Timeout.Value.TotalSeconds) : null,

                           Signatures.Any()
                               ? new JProperty("signatures",   new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                          CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomTestDNSPushRequestSerializer is not null
                       ? CustomTestDNSPushRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out TestDNSPushRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a TestDNSPush request - the keys
        /// of its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="TestDNSPushRequest">The TestDNSPush request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomTestDNSPushRequestParser">A delegate to read custom TestDNSPush requests.</param>
        public static Boolean TryParseCBOR(CBORValue                              CBOR,
                                           Request_Id                             RequestId,
                                           SourceRouting                          Destination,
                                           NetworkPath                            NetworkPath,
                                           [NotNullWhen(true)]  out TestDNSPushRequest?  TestDNSPushRequest,
                                           [NotNullWhen(false)] out String?       ErrorResponse,
                                           DateTimeOffset?                        RequestTimestamp         = null,
                                           TimeSpan?                              RequestTimeout           = null,
                                           EventTracking_Id?                      EventTrackingId          = null,
                                           CustomCBORParserDelegate<TestDNSPushRequest>?  CustomTestDNSPushRequestParser   = null)
        {

            try
            {

                TestDNSPushRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a TestDNSPush request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryInt64("requestId",
                                              "request identification",
                                              out var _testRequestIdNumber,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (_testRequestIdNumber < Int32.MinValue || _testRequestIdNumber > Int32.MaxValue)
                {
                    ErrorResponse = $"Invalid request identification '{_testRequestIdNumber}'!";
                    return false;
                }

                var _testRequestId = (Int32) _testRequestIdNumber;

                if (!CBOR.ParseMandatoryText("name",
                                             "probe name",
                                             out var _name,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_name.Length > 255)
                {
                    ErrorResponse = "'name' must be at most 255 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_name))
                {
                    ErrorResponse = "'name' must not be empty!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("expect",
                                             "expected record",
                                             out var _expect,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (_expect.Length > 255)
                {
                    ErrorResponse = "'expect' must be at most 255 characters long!";
                    return false;
                }

                if (String.IsNullOrWhiteSpace(_expect))
                {
                    ErrorResponse = "'expect' must not be empty!";
                    return false;
                }

                CBOR.ParseOptionalText("type", "record type", out var _type, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_type is not null && _type.Length > 16)
                {
                    ErrorResponse = "'type' must be at most 16 characters long!";
                    return false;
                }

                CBOR.ParseOptionalText("serverId", "name server", out var _serverId, out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (_serverId is not null && _serverId.Length > 50)
                {
                    ErrorResponse = "'serverId' must be at most 50 characters long!";
                    return false;
                }

                if (!DNSPushTests.TryCBORUInt32(CBOR, "timeout", 0, out var _timeout, out ErrorResponse))
                    return false;

                if (_timeout.HasValue && (_timeout.Value < 1 || _timeout.Value > 600))
                {
                    ErrorResponse = "'timeout' must be 1 to 600 seconds!";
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


                TestDNSPushRequest = new TestDNSPushRequest(

                           Destination,
                           _testRequestId,
                           _name,
                           _expect,
                           _type,
                           _serverId,
                           _timeout.HasValue ? TimeSpan.FromSeconds(_timeout.Value) : null,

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

                if (CustomTestDNSPushRequestParser is not null)
                    TestDNSPushRequest = CustomTestDNSPushRequestParser(CBOR, TestDNSPushRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                TestDNSPushRequest  = null;
                ErrorResponse = "The given CBOR representation of a TestDNSPush request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomTestDNSPushRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this TestDNSPush request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomTestDNSPushRequestSerializer">A delegate to serialize custom TestDNSPush requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<TestDNSPushRequest>? CustomTestDNSPushRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("requestId", CBORValue.FromInt64(TestRequestId)),
                           ("name", CBORValue.FromText(Name)),
                           ("expect", CBORValue.FromText(Expect)),
                           ("type", OCPPCBORExtensions.Text(Type)),
                           ("serverId", OCPPCBORExtensions.Text(ServerId)),
                           ("timeout", OCPPCBORExtensions.UInt(Timeout.HasValue ? (UInt64) Timeout.Value.TotalSeconds : null)),
                           ("signatures", OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData", CustomData?.ToCBOR())
                       );

            return CustomTestDNSPushRequestSerializer is not null
                       ? CustomTestDNSPushRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        /// <summary>
        /// Compares two TestDNSPush requests for equality.
        /// </summary>
        public static Boolean operator == (TestDNSPushRequest? TestDNSPushRequest1,
                                           TestDNSPushRequest? TestDNSPushRequest2)

            => ReferenceEquals(TestDNSPushRequest1, TestDNSPushRequest2) ||
               (TestDNSPushRequest1 is not null && TestDNSPushRequest1.Equals(TestDNSPushRequest2));

        /// <summary>
        /// Compares two TestDNSPush requests for inequality.
        /// </summary>
        public static Boolean operator != (TestDNSPushRequest? TestDNSPushRequest1,
                                           TestDNSPushRequest? TestDNSPushRequest2)

            => !(TestDNSPushRequest1 == TestDNSPushRequest2);

        #endregion

        #region IEquatable<TestDNSPushRequest> Members

        /// <summary>
        /// Compares two TestDNSPush requests for equality.
        /// </summary>
        /// <param name="Object">A TestDNSPush request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is TestDNSPushRequest other &&
                   Equals(other);

        /// <summary>
        /// Compares two TestDNSPush requests for equality.
        /// </summary>
        /// <param name="TestDNSPushRequest">A TestDNSPush request to compare with.</param>
        public override Boolean Equals(TestDNSPushRequest? TestDNSPushRequest)

            => TestDNSPushRequest is not null &&

               Equals(TestRequestId, TestDNSPushRequest.TestRequestId) &&
               String.Equals(Name, TestDNSPushRequest.Name, StringComparison.Ordinal) &&
               String.Equals(Expect, TestDNSPushRequest.Expect, StringComparison.Ordinal) &&
               String.Equals(Type, TestDNSPushRequest.Type, StringComparison.Ordinal) &&
               String.Equals(ServerId, TestDNSPushRequest.ServerId, StringComparison.Ordinal) &&
               Equals(Timeout, TestDNSPushRequest.Timeout) &&

               base.GenericEquals(TestDNSPushRequest);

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

            => $"{TestRequestId}: {Name} {Type ?? "TXT"}, expect '{Expect}'";

        #endregion

    }

}
