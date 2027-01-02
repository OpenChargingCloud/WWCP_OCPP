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
    /// The QueryModbus request: have the charging station send one Modbus request to
    /// the meter of an EVSE, as it talks to it, or signed in as somebody else,
    /// and say what came back.
    /// </summary>
    /// <remarks>
    /// A Diagnostic Tool of the white paper "QueryModbus" (SecureModbus/QueryModbus.md).
    /// The numbers are read as whole numbers and not checked against what
    /// Modbus allows: a function, an address, a count, a value or a unit out
    /// of range is the charging station's to refuse, with the reason code
    /// UnsupportedFunction or InvalidRequest, and not a request that cannot be
    /// read at all. The same holds for the way of signing in, which is text.
    /// </remarks>
    public class QueryModbusRequest : ARequest<QueryModbusRequest>,
                                      IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/csms/queryModbusRequest");

        /// <summary>
        /// The longest id of a TLS identity a request may carry.
        /// </summary>
        public const Int32 MaxIdentityLength = 64;

        /// <summary>
        /// The longest id of a meter a request may carry: what an instance of a
        /// component may have.
        /// </summary>
        public const Int32 MaxMeterLength    = 50;

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext        Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The EVSE whose meter is asked: the instance of its ModbusTLSClientController.
        /// </summary>
        /// <remarks>Either this or <see cref="Meter"/>.</remarks>
        [Optional]
        public UInt32?              EVSE             { get; }

        /// <summary>
        /// The meter asked, by its id - the instance of its ModbusTLSClientController; a
        /// node that reads meters of its own, not of EVSEs, takes only this.
        /// </summary>
        /// <remarks>Either this or <see cref="EVSE"/>.</remarks>
        [Optional]
        public String?              Meter            { get; }

        /// <summary>
        /// The Modbus function: 3, 4, 6 or 16.
        /// </summary>
        [Mandatory]
        public Int64                Function         { get; }

        /// <summary>
        /// The first register, as on the wire.
        /// </summary>
        [Mandatory]
        public Int64                Address          { get; }

        /// <summary>
        /// For a read: how many registers.
        /// </summary>
        [Optional]
        public Int64?               Count            { get; }

        /// <summary>
        /// For a write: the values.
        /// </summary>
        [Optional]
        public IEnumerable<Int64>   Values           { get; }

        /// <summary>
        /// The Modbus unit address; null for the meter's own.
        /// </summary>
        [Optional]
        public Int64?               Unit             { get; }

        /// <summary>
        /// The id of the TLS identity of the certificate store to show instead
        /// of the configured one.
        /// </summary>
        [Optional]
        public String?              Identity         { get; }

        /// <summary>
        /// Configured (null), Ephemeral or None.
        /// </summary>
        [Optional]
        public String?              Credentials      { get; }

        /// <summary>
        /// Over a WebSocket or SSH: a connection of its own with the configured
        /// credentials instead of the existing one.
        /// </summary>
        [Optional]
        public Boolean?             NewConnection    { get; }

        /// <summary>
        /// For opening the connection and for the exchange, each, in whole
        /// seconds - "timeout" in its JSON. Not RequestTimeout, which is how long
        /// the sender waits for the response.
        /// </summary>
        [Optional]
        public TimeSpan?            QueryTimeout     { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new QueryModbus request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="EVSE">The EVSE whose meter is asked: the instance of its ModbusTLSClientController.</param>
        /// <param name="Function">The Modbus function: 3, 4, 6 or 16.</param>
        /// <param name="Address">The first register, as on the wire.</param>
        /// <param name="Count">For a read: how many registers.</param>
        /// <param name="Values">For a write: the values.</param>
        /// <param name="Unit">The Modbus unit address; null for the meter's own.</param>
        /// <param name="Identity">The id of the TLS identity to show instead of the configured one.</param>
        /// <param name="Credentials">Configured (null), Ephemeral or None.</param>
        /// <param name="NewConnection">Over a WebSocket or SSH: a connection of its own.</param>
        /// <param name="QueryTimeout">For opening the connection and for the exchange, each, in whole seconds.</param>
        /// <param name="Meter">The meter asked, by its id, instead of the meter of an EVSE.</param>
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
        public QueryModbusRequest(SourceRouting            Destination,
                                  UInt32?                  EVSE,
                                  Int64                    Function,
                                  Int64                    Address,
                                  Int64?                   Count                 = null,
                                  IEnumerable<Int64>?      Values                = null,
                                  Int64?                   Unit                  = null,
                                  String?                  Identity              = null,
                                  String?                  Credentials           = null,
                                  Boolean?                 NewConnection         = null,
                                  TimeSpan?                QueryTimeout          = null,
                                  String?                  Meter                 = null,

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
                   nameof(QueryModbusRequest)[..^7],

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

            this.EVSE           = EVSE;
            this.Meter          = Meter?.Trim() is { Length: > 0 } meter ? meter : null;
            this.Function       = Function;
            this.Address        = Address;
            this.Count          = Count;
            this.Values         = Values?.ToArray() ?? [];
            this.Unit           = Unit;
            this.Identity       = Identity?.   Trim() is { Length: > 0 } identity    ? identity    : null;
            this.Credentials    = Credentials?.Trim() is { Length: > 0 } credentials ? credentials : null;
            this.NewConnection  = NewConnection;
            this.QueryTimeout   = QueryTimeout.HasValue
                                      ? TimeSpan.FromSeconds(Math.Floor(Math.Max(0, QueryTimeout.Value.TotalSeconds)))
                                      : null;

            unchecked
            {

                hashCode = (this.EVSE?.        GetHashCode() ?? 0) * 37 ^
                          (this.Meter?.        GetHashCode() ?? 0) * 41 ^
                           this.Function.      GetHashCode()       * 31 ^
                           this.Address.       GetHashCode()       * 29 ^
                          (this.Count?.        GetHashCode() ?? 0) * 23 ^
                           this.Values.        Aggregate(0, (hash, value) => hash * 31 ^ value.GetHashCode()) * 19 ^
                          (this.Unit?.         GetHashCode() ?? 0) * 17 ^
                          (this.Identity?.     GetHashCode() ?? 0) * 13 ^
                          (this.Credentials?.  GetHashCode() ?? 0) * 11 ^
                          (this.NewConnection?.GetHashCode() ?? 0) *  7 ^
                          (this.QueryTimeout?. GetHashCode() ?? 0) *  5 ^
                           base.               GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //   "meter":        "grid-1",                  // optional, ≤ 50: either this or the EVSE
        //   "evseId":       1,                         // optional, ≥ 1: either this or the meter
        //   "unit":          1,                         // optional, 0…255
        //   "function":      3,                         // mandatory: 3, 4, 6, 16
        //   "address":       40000,                     // mandatory, 0…65535
        //   "count":         2,                         // optional, 1…125
        //   "values":        [ 1 ],                     // optional, each 0…65535
        //   "identity":      "3f2a9c1d0b7e6a55",        // optional, ≤ 64
        //   "credentials":   "Ephemeral",               // optional: Configured, Ephemeral, None
        //   "newConnection": true,                      // optional
        //   "timeout":       5,                         // optional, 1…60 seconds
        //   "signatures":    [ ... ],                   // optional
        //   "customData":    { ... }                    // optional
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a QueryModbus request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomQueryModbusRequestParser">An optional delegate to parse custom QueryModbus requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static QueryModbusRequest Parse(JObject                                           JSON,
                                               Request_Id                                        RequestId,
                                               SourceRouting                                     Destination,
                                               NetworkPath                                       NetworkPath,
                                               DateTimeOffset?                                   RequestTimestamp                 = null,
                                               TimeSpan?                                         RequestTimeout                   = null,
                                               EventTracking_Id?                                 EventTrackingId                  = null,
                                               CustomJObjectParserDelegate<QueryModbusRequest>?  CustomQueryModbusRequestParser   = null,
                                               CustomJObjectParserDelegate<Signature>?           CustomSignatureParser            = null,
                                               CustomJObjectParserDelegate<CustomData>?          CustomCustomDataParser           = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var queryModbusRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomQueryModbusRequestParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return queryModbusRequest;
            }

            throw new ArgumentException("The given JSON representation of a QueryModbus request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out QueryModbusRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a QueryModbus request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="QueryModbusRequest">The parsed QueryModbus request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomQueryModbusRequestParser">An optional delegate to parse custom QueryModbus requests.</param>
        /// <param name="CustomSignatureParser">An optional delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">An optional delegate to parse custom CustomData objects.</param>
        public static Boolean TryParse(JObject                                           JSON,
                                       Request_Id                                        RequestId,
                                       SourceRouting                                     Destination,
                                       NetworkPath                                       NetworkPath,
                                       [NotNullWhen(true)]  out QueryModbusRequest?      QueryModbusRequest,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       DateTimeOffset?                                   RequestTimestamp                 = null,
                                       TimeSpan?                                         RequestTimeout                   = null,
                                       EventTracking_Id?                                 EventTrackingId                  = null,
                                       CustomJObjectParserDelegate<QueryModbusRequest>?  CustomQueryModbusRequestParser   = null,
                                       CustomJObjectParserDelegate<Signature>?           CustomSignatureParser            = null,
                                       CustomJObjectParserDelegate<CustomData>?          CustomCustomDataParser           = null)
        {

            try
            {

                QueryModbusRequest = null;

                #region EVSE, Function, Address    [mandatory]

                if (!TryParseInteger(JSON, "evseId",    out var evse,      out ErrorResponse) ||
                    !TryParseInteger(JSON, "function", out var function,  out ErrorResponse, Mandatory: true) ||
                    !TryParseInteger(JSON, "address",  out var address,   out ErrorResponse, Mandatory: true))
                {
                    return false;
                }

                #endregion

                #region Count, Unit, Timeout       [optional]

                if (!TryParseInteger(JSON, "count",    out var count,     out ErrorResponse) ||
                    !TryParseInteger(JSON, "unit",     out var unit,      out ErrorResponse) ||
                    !TryParseInteger(JSON, "timeout",  out var timeout,   out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Values                     [optional]

                if (!TryParseIntegers(JSON["values"], "values", out var values, out ErrorResponse))
                    return false;

                #endregion

                #region Identity, Credentials      [optional]

                if (!TryParseText(JSON, "meter",        out var meter,        out ErrorResponse) ||
                    !TryParseText(JSON, "identity",     out var identity,     out ErrorResponse) ||
                    !TryParseText(JSON, "credentials",  out var credentials,  out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region NewConnection              [optional]

                Boolean? newConnection = null;

                if (JSON["newConnection"] is JToken newConnectionToken && newConnectionToken.Type != JTokenType.Null)
                {

                    if (newConnectionToken.Type != JTokenType.Boolean)
                    {
                        ErrorResponse = "'newConnection' must be a boolean!";
                        return false;
                    }

                    newConnection = newConnectionToken.Value<Boolean>();

                }

                #endregion

                #region Signatures                 [optional, OCPP_CSE]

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

                #region CustomData                 [optional]

                if (JSON.ParseOptionalJSONMayBeNull("customData",
                                                    "custom data",
                                                    WWCP.CustomData.TryParse,
                                                    out CustomData? customData,
                                                    out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                if (!TryCheck(evse, meter, identity, timeout, out ErrorResponse))
                    return false;

                QueryModbusRequest = new QueryModbusRequest(

                                         Destination,
                                         (UInt32?) evse,
                                         function!.Value,
                                         address!.Value,
                                         count,
                                         values,
                                         unit,
                                         identity,
                                         credentials,
                                         newConnection,
                                         timeout.HasValue ? TimeSpan.FromSeconds(timeout.Value) : null,
                                         meter,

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

                if (CustomQueryModbusRequestParser is not null)
                    QueryModbusRequest = CustomQueryModbusRequestParser(JSON,
                                                                        QueryModbusRequest);

                return true;

            }
            catch (Exception e)
            {
                QueryModbusRequest  = null;
                ErrorResponse       = "The given JSON representation of a QueryModbus request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomQueryModbusRequestSerializer = null, CustomSignatureSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomQueryModbusRequestSerializer">A delegate to serialize custom QueryModbus requests.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<QueryModbusRequest>?  CustomQueryModbusRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<Signature>?           CustomSignatureSerializer            = null,
                              CustomJObjectSerializerDelegate<CustomData>?          CustomCustomDataSerializer           = null)
        {

            var json = JSONObject.Create(

                           EVSE.HasValue               ? new JProperty("evseId",         EVSE.Value)                                  : null,
                           Meter         is not null   ? new JProperty("meter",          Meter)                                       : null,
                           Unit.HasValue               ? new JProperty("unit",           Unit.Value)                                  : null,
                                 new JProperty("function",       Function),
                                 new JProperty("address",        Address),
                           Count.HasValue              ? new JProperty("count",          Count.Value)                                 : null,
                           Values.Any()                ? new JProperty("values",         new JArray(Values))                          : null,
                           Identity      is not null   ? new JProperty("identity",       Identity)                                    : null,
                           Credentials   is not null   ? new JProperty("credentials",    Credentials)                                 : null,
                           NewConnection.HasValue      ? new JProperty("newConnection",  NewConnection.Value)                         : null,
                           QueryTimeout. HasValue      ? new JProperty("timeout",        (UInt64) QueryTimeout.Value.TotalSeconds)    : null,

                           Signatures.Any()
                               ? new JProperty("signatures",     new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                            CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",     CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomQueryModbusRequestSerializer is not null
                       ? CustomQueryModbusRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out QueryModbusRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a QueryModbus request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="QueryModbusRequest">The QueryModbus request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomQueryModbusRequestParser">A delegate to read custom QueryModbus requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                      CBOR,
                                           Request_Id                                     RequestId,
                                           SourceRouting                                  Destination,
                                           NetworkPath                                    NetworkPath,
                                           [NotNullWhen(true)]  out QueryModbusRequest?   QueryModbusRequest,
                                           [NotNullWhen(false)] out String?               ErrorResponse,
                                           DateTimeOffset?                                RequestTimestamp                 = null,
                                           TimeSpan?                                      RequestTimeout                   = null,
                                           EventTracking_Id?                              EventTrackingId                  = null,
                                           CustomCBORParserDelegate<QueryModbusRequest>?  CustomQueryModbusRequestParser   = null)
        {

            try
            {

                QueryModbusRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a QueryModbus request is not a map!";
                    return false;
                }

                CBOR.ParseOptionalInt64("evseId", "EVSE", out var evse, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("meter", "meter", out var meter, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                if (!CBOR.ParseMandatoryInt64("function", "Modbus function",  out var function,  out ErrorResponse) ||
                    !CBOR.ParseMandatoryInt64("address",  "first register",   out var address,   out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalInt64("count",    "number of registers",  out var count,    out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalInt64("unit",     "unit address",         out var unit,     out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalInt64("timeout",  "timeout",              out var timeout,  out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<Int64>("values",
                                              "register values",
                                              TryParseCBORInteger,
                                              out var values,
                                              out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("identity",     "TLS identity",       out var identity,     out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalText("credentials",  "way of signing in",  out var credentials,  out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalBoolean("newConnection", "connection of its own", out var newConnection, out ErrorResponse);
                if (ErrorResponse is not null)
                    return false;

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


                if (!TryCheck(evse, meter, identity, timeout, out ErrorResponse))
                    return false;

                QueryModbusRequest = new QueryModbusRequest(

                                         Destination,
                                         (UInt32?) evse,
                                         function,
                                         address,
                                         count,
                                         values,
                                         unit,
                                         identity,
                                         credentials,
                                         newConnection,
                                         timeout.HasValue ? TimeSpan.FromSeconds(timeout.Value) : null,
                                         meter,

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

                if (CustomQueryModbusRequestParser is not null)
                    QueryModbusRequest = CustomQueryModbusRequestParser(CBOR,
                                                                        QueryModbusRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                QueryModbusRequest  = null;
                ErrorResponse       = "The given CBOR representation of a QueryModbus request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomQueryModbusRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this QueryModbus request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomQueryModbusRequestSerializer">A delegate to serialize custom QueryModbus requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<QueryModbusRequest>? CustomQueryModbusRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("evseId",         OCPPCBORExtensions.UInt(EVSE)),
                           ("meter",          OCPPCBORExtensions.Text(Meter)),
                           ("unit",           OCPPCBORExtensions.Int(Unit)),
                           ("function",       CBORValue.FromInt64(Function)),
                           ("address",        CBORValue.FromInt64(Address)),
                           ("count",          OCPPCBORExtensions.Int(Count)),
                           ("values",         OCPPCBORExtensions.Array(Values, CBORValue.FromInt64)),
                           ("identity",       OCPPCBORExtensions.Text(Identity)),
                           ("credentials",    OCPPCBORExtensions.Text(Credentials)),
                           ("newConnection",  OCPPCBORExtensions.Flag(NewConnection)),
                           ("timeout",        OCPPCBORExtensions.UInt(QueryTimeout.HasValue ? (UInt64) QueryTimeout.Value.TotalSeconds : null)),
                           ("signatures",     OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",     CustomData?.ToCBOR())
                       );

            return CustomQueryModbusRequestSerializer is not null
                       ? CustomQueryModbusRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region (static) TryParseInteger (JSON, Key, out Integer,  out ErrorResponse, Mandatory = false)

        /// <summary>
        /// A whole number, as JSON: any, and not only one Modbus allows - which
        /// it is not is the charging station's to say.
        /// </summary>
        internal static Boolean TryParseInteger(JObject                           JSON,
                                                String                            Key,
                                                out Int64?                        Integer,
                                                [NotNullWhen(false)] out String?  ErrorResponse,
                                                Boolean                           Mandatory   = false)
        {

            Integer        = null;
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
            {

                if (Mandatory)
                {
                    ErrorResponse = $"'{Key}' is missing!";
                    return false;
                }

                return true;

            }

            if (JSON[Key] is not JValue { Type: JTokenType.Integer } value ||
                value.Value is System.Numerics.BigInteger)
            {
                ErrorResponse = $"'{Key}' must be a whole number!";
                return false;
            }

            Integer = value.Value<Int64>();
            return true;

        }

        #endregion

        #region (static) TryParseIntegers(JSON, Key, out Integers, out ErrorResponse)

        /// <summary>
        /// An optional array of whole numbers, in its order.
        /// </summary>
        internal static Boolean TryParseIntegers(JToken?                           JSON,
                                                 String                            Key,
                                                 out List<Int64>                   Integers,
                                                 [NotNullWhen(false)] out String?  ErrorResponse)
        {

            Integers       = [];
            ErrorResponse  = null;

            if (JSON is null || JSON.Type == JTokenType.Null)
                return true;

            if (JSON is not JArray array)
            {
                ErrorResponse = $"'{Key}' must be an array!";
                return false;
            }

            foreach (var item in array)
            {

                if (item is not JValue { Type: JTokenType.Integer } value ||
                    value.Value is System.Numerics.BigInteger)
                {
                    ErrorResponse = $"Every entry of '{Key}' must be a whole number!";
                    return false;
                }

                Integers.Add(value.Value<Int64>());

            }

            return true;

        }

        #endregion

        #region (static) TryParseCBORInteger(CBOR, out Integer, out ErrorResponse)

        /// <summary>
        /// One entry of an array of whole numbers, as CBOR.
        /// </summary>
        internal static Boolean TryParseCBORInteger(CBORValue                         CBOR,
                                                    out Int64                         Integer,
                                                    [NotNullWhen(false)] out String?  ErrorResponse)
        {

            if (CBOR.Kind is CBORValueKind.UnsignedInteger or CBORValueKind.NegativeInteger)
            {
                try
                {
                    Integer        = CBOR.AsInt64();
                    ErrorResponse  = null;
                    return true;
                }
                catch (OverflowException)
                { }
            }

            Integer        = 0;
            ErrorResponse  = "An entry that must be a whole number is not!";
            return false;

        }

        #endregion

        #region (private static) TryParseText(JSON, Key, out Text, out ErrorResponse)

        private static Boolean TryParseText(JObject JSON, String Key, out String? Text, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Text           = null;
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
                return true;

            if (JSON[Key] is not JValue { Type: JTokenType.String } value)
            {
                ErrorResponse = $"'{Key}' must be text!";
                return false;
            }

            Text = value.Value<String>();
            return true;

        }

        #endregion

        #region (private static) TryCheck(EVSE, Identity, Timeout, out ErrorResponse)

        /// <summary>
        /// What cannot be carried at all: neither an EVSE nor a meter, or both,
        /// an EVSE that is no EVSE number, a meter id of more than 50 characters, an id
        /// of a TLS identity of more than 64 characters, a negative timeout or
        /// one too long to be one. Whether they mean anything, and the Modbus
        /// numbers, are the charging station's to say.
        /// </summary>
        private static Boolean TryCheck(Int64?                            EVSE,
                                        String?                           Meter,
                                        String?                           Identity,
                                        Int64?                            Timeout,
                                        [NotNullWhen(false)] out String?  ErrorResponse)
        {

            var meter     = Meter?.Trim() is { Length: > 0 } text ? text : null;

            ErrorResponse = EVSE is null && meter is null                   ? "Either an EVSE or a meter must be named!"
                          : EVSE is not null && meter is not null           ? "Either an EVSE or a meter must be named, not both!"
                          : EVSE    < 0 || EVSE > UInt32.MaxValue          ? "The EVSE must be a whole number that is not negative!"
                          : meter?.Length > MaxMeterLength                  ? $"The meter must not be longer than {MaxMeterLength} characters!"
                          : Identity?.Length > MaxIdentityLength            ? $"The TLS identity must not be longer than {MaxIdentityLength} characters!"
                          : Timeout < 0   || Timeout > Int32.MaxValue       ? "The timeout must be a number of seconds that is not negative!"
                          : null;

            return ErrorResponse is null;

        }

        #endregion


        #region Operator overloading

        #region Operator == (QueryModbusRequest1, QueryModbusRequest2)

        /// <summary>
        /// Compares two QueryModbus requests for equality.
        /// </summary>
        /// <param name="QueryModbusRequest1">A QueryModbus request.</param>
        /// <param name="QueryModbusRequest2">Another QueryModbus request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (QueryModbusRequest? QueryModbusRequest1,
                                           QueryModbusRequest? QueryModbusRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(QueryModbusRequest1, QueryModbusRequest2))
                return true;

            // If one is null, but not both, return false.
            if (QueryModbusRequest1 is null || QueryModbusRequest2 is null)
                return false;

            return QueryModbusRequest1.Equals(QueryModbusRequest2);

        }

        #endregion

        #region Operator != (QueryModbusRequest1, QueryModbusRequest2)

        /// <summary>
        /// Compares two QueryModbus requests for inequality.
        /// </summary>
        /// <param name="QueryModbusRequest1">A QueryModbus request.</param>
        /// <param name="QueryModbusRequest2">Another QueryModbus request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (QueryModbusRequest? QueryModbusRequest1,
                                           QueryModbusRequest? QueryModbusRequest2)

            => !(QueryModbusRequest1 == QueryModbusRequest2);

        #endregion

        #endregion

        #region IEquatable<QueryModbusRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two QueryModbus requests for equality.
        /// </summary>
        /// <param name="Object">A QueryModbus request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is QueryModbusRequest queryModbusRequest &&
                   Equals(queryModbusRequest);

        #endregion

        #region Equals(QueryModbusRequest)

        /// <summary>
        /// Compares two QueryModbus requests for equality.
        /// </summary>
        /// <param name="QueryModbusRequest">A QueryModbus request to compare with.</param>
        public override Boolean Equals(QueryModbusRequest? QueryModbusRequest)

            => QueryModbusRequest is not null &&

               EVSE          == QueryModbusRequest.EVSE          &&
               String.Equals(Meter,       QueryModbusRequest.Meter,       StringComparison.Ordinal) &&
               Function      == QueryModbusRequest.Function      &&
               Address       == QueryModbusRequest.Address       &&
               Count         == QueryModbusRequest.Count         &&
               Values.SequenceEqual(QueryModbusRequest.Values)   &&
               Unit          == QueryModbusRequest.Unit          &&
               String.Equals(Identity,    QueryModbusRequest.Identity,    StringComparison.Ordinal) &&
               String.Equals(Credentials, QueryModbusRequest.Credentials, StringComparison.Ordinal) &&
               NewConnection == QueryModbusRequest.NewConnection &&
               QueryTimeout  == QueryModbusRequest.QueryTimeout  &&

               base.GenericEquals(QueryModbusRequest);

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

            => String.Concat(

                   Meter is not null ? $"Meter {Meter}: " : $"EVSE {EVSE}: ",
                   $"function {Function} at {Address}",

                   Count.HasValue
                       ? $", {Count} register(s)"
                       : "",

                   Values.Any()
                       ? $", values {String.Join(" ", Values)}"
                       : "",

                   Unit.HasValue
                       ? $", unit {Unit}"
                       : "",

                   Identity is not null
                       ? $", as '{Identity}'"
                       : "",

                   Credentials is not null
                       ? $", {Credentials}"
                       : "",

                   NewConnection == true
                       ? ", new connection"
                       : ""

               );

        #endregion

    }

}
