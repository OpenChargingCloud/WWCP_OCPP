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
    /// A QueryModbus response: what came back from the meter, or why nothing
    /// was sent.
    /// </summary>
    /// <remarks>
    /// Accepted means that the charging station tried to put the request to the
    /// meter. What came of it - registers, a Modbus exception, a meter that was
    /// not believed, refused the sign-in or could not be reached - is the
    /// Outcome, and no reason for Rejected, which means that nothing was sent,
    /// with the reason code in StatusInfo and the reason in words
    /// in Error.
    /// </remarks>
    public class QueryModbusResponse : AResponse<QueryModbusRequest,
                                                 QueryModbusResponse>,
                                       IResponse<Result>
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/queryModbusResponse");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext               Context
            => DefaultJSONLDContext;

        /// <summary>
        /// Accepted when the request was put to the meter, Rejected when nothing was sent.
        /// </summary>
        public GenericStatus               Status             { get; }

        /// <summary>
        /// With Rejected: the reason code, and the reason in words.
        /// </summary>
        [Optional]
        public StatusInfo?                 StatusInfo         { get; }

        /// <summary>
        /// The EVSE whose meter was asked.
        /// </summary>
        [Optional]
        public UInt32?                     EVSE               { get; }

        /// <summary>
        /// The unit address the request was sent to.
        /// </summary>
        [Optional]
        public Byte?                       Unit               { get; }

        /// <summary>
        /// The Modbus function.
        /// </summary>
        [Optional]
        public Byte?                       Function           { get; }

        /// <summary>
        /// The first register.
        /// </summary>
        [Optional]
        public UInt16?                     Address            { get; }

        /// <summary>
        /// How many registers were read or written.
        /// </summary>
        [Optional]
        public UInt16?                     Count              { get; }

        /// <summary>
        /// mbaps, ws, wss or ssh.
        /// </summary>
        [Optional]
        public String?                     Transport          { get; }

        /// <summary>
        /// Where the meter was asked, without a password.
        /// </summary>
        [Optional]
        public String?                     URL                { get; }

        /// <summary>
        /// Existing (the charging station's own connection) or New (one of its own, closed again).
        /// </summary>
        [Optional]
        public String?                     Connection         { get; }

        /// <summary>
        /// With Accepted: Answered, Exception, Untrusted, Refused, Unreachable,
        /// TimedOut or Failed.
        /// </summary>
        [Optional]
        public String?                     Outcome            { get; }

        /// <summary>
        /// With a read answered: the registers, the first at Address.
        /// </summary>
        [Optional]
        public IEnumerable<UInt16>         Registers          { get; }

        /// <summary>
        /// With Exception: the Modbus exception code.
        /// </summary>
        [Optional]
        public Byte?                       ExceptionCode      { get; }

        /// <summary>
        /// With Exception: its name, e.g. IllegalFunction, or the number - "exception"
        /// in its JSON.
        /// </summary>
        [Optional]
        public String?                     ExceptionName      { get; }

        /// <summary>
        /// The Modbus PDU sent, in hexadecimal.
        /// </summary>
        [Optional]
        public String?                     RequestPDU         { get; }

        /// <summary>
        /// The Modbus PDU received, in hexadecimal.
        /// </summary>
        [Optional]
        public String?                     ResponsePDU        { get; }

        /// <summary>
        /// Whom the charging station showed the meter.
        /// </summary>
        [Optional]
        public ModbusClient?               SignedInAs         { get; }

        /// <summary>
        /// What the charging station made of the meter.
        /// </summary>
        [Optional]
        public ModbusMeterAuthentication?  Meter              { get; }

        /// <summary>
        /// How long the whole request took, in whole milliseconds - "runtime" in
        /// its JSON. Not Runtime, which is how long this response took to arrive.
        /// </summary>
        [Optional]
        public TimeSpan?                   QueryRuntime       { get; }

        /// <summary>
        /// Why nothing was sent (Rejected), or what went wrong (Accepted), in words.
        /// </summary>
        [Optional]
        public String?                     Error              { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new QueryModbus response.
        /// </summary>
        /// <param name="Request">The QueryModbus request leading to this response.</param>
        /// <param name="Status">Accepted when the request was put to the meter, Rejected when nothing was sent.</param>
        /// <param name="StatusInfo">With Rejected: the reason code, and the reason in words.</param>
        /// <param name="EVSE">The EVSE whose meter was asked.</param>
        /// <param name="Unit">The unit address the request was sent to.</param>
        /// <param name="Function">The Modbus function.</param>
        /// <param name="Address">The first register.</param>
        /// <param name="Count">How many registers were read or written.</param>
        /// <param name="Transport">mbaps, ws, wss or ssh.</param>
        /// <param name="URL">Where the meter was asked, without a password.</param>
        /// <param name="Connection">Existing or New.</param>
        /// <param name="Outcome">Answered, Exception, Untrusted, Refused, Unreachable, TimedOut or Failed.</param>
        /// <param name="Registers">The registers read, the first at Address.</param>
        /// <param name="ExceptionCode">The Modbus exception code.</param>
        /// <param name="ExceptionName">Its name.</param>
        /// <param name="RequestPDU">The Modbus PDU sent, in hexadecimal.</param>
        /// <param name="ResponsePDU">The Modbus PDU received, in hexadecimal.</param>
        /// <param name="SignedInAs">Whom the charging station showed the meter.</param>
        /// <param name="Meter">What the charging station made of the meter.</param>
        /// <param name="QueryRuntime">How long the whole request took.</param>
        /// <param name="Error">Why nothing was sent, or what went wrong, in words.</param>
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
        /// <param name="SerializationFormat">The optional serialization format for this response.</param>
        /// <param name="CancellationToken">An optional token to cancel this request.</param>
        public QueryModbusResponse(QueryModbusRequest           Request,
                                   GenericStatus                Status,
                                   StatusInfo?                  StatusInfo            = null,
                                   UInt32?                      EVSE                  = null,
                                   Byte?                        Unit                  = null,
                                   Byte?                        Function              = null,
                                   UInt16?                      Address               = null,
                                   UInt16?                      Count                 = null,
                                   String?                      Transport             = null,
                                   String?                      URL                   = null,
                                   String?                      Connection            = null,
                                   String?                      Outcome               = null,
                                   IEnumerable<UInt16>?         Registers             = null,
                                   Byte?                        ExceptionCode         = null,
                                   String?                      ExceptionName         = null,
                                   String?                      RequestPDU            = null,
                                   String?                      ResponsePDU           = null,
                                   ModbusClient?                SignedInAs            = null,
                                   ModbusMeterAuthentication?   Meter                 = null,
                                   TimeSpan?                    QueryRuntime          = null,
                                   String?                      Error                 = null,

                                   Result?                      Result                = null,
                                   DateTimeOffset?              ResponseTimestamp     = null,

                                   SourceRouting?               Destination           = null,
                                   NetworkPath?                 NetworkPath           = null,

                                   IEnumerable<KeyPair>?        SignKeys              = null,
                                   IEnumerable<SignInfo>?       SignInfos             = null,
                                   IEnumerable<Signature>?      Signatures            = null,

                                   CustomData?                  CustomData            = null,

                                   SerializationFormats?        SerializationFormat   = null,
                                   CancellationToken            CancellationToken     = default)

            : base(Request,
                   Result ?? Result.OK(),
                   ResponseTimestamp,

                   Destination,
                   NetworkPath,

                   SignKeys,
                   SignInfos,
                   Signatures,

                   CustomData,

                   SerializationFormat,
                   CancellationToken)

        {

            this.Status         = Status;
            this.StatusInfo     = StatusInfo;
            this.EVSE           = EVSE;
            this.Unit           = Unit;
            this.Function       = Function;
            this.Address        = Address;
            this.Count          = Count;
            this.Transport      = Transport;
            this.URL            = URL;
            this.Connection     = Connection;
            this.Outcome        = Outcome;
            this.Registers      = Registers?.ToArray() ?? [];
            this.ExceptionCode  = ExceptionCode;
            this.ExceptionName  = ExceptionName;
            this.RequestPDU     = RequestPDU;
            this.ResponsePDU    = ResponsePDU;
            this.SignedInAs     = SignedInAs;
            this.Meter          = Meter;
            this.QueryRuntime   = QueryRuntime.HasValue
                                      ? TimeSpan.FromMilliseconds(Math.Floor(Math.Max(0, QueryRuntime.Value.TotalMilliseconds)))
                                      : null;
            this.Error          = Error;

            unchecked
            {

                hashCode = this.Status.        GetHashCode()       * 37 ^
                          (this.StatusInfo?.   GetHashCode() ?? 0) * 31 ^
                          (this.EVSE?.         GetHashCode() ?? 0) * 29 ^
                          (this.Function?.     GetHashCode() ?? 0) * 23 ^
                          (this.Address?.      GetHashCode() ?? 0) * 19 ^
                          (this.Outcome?.      GetHashCode() ?? 0) * 17 ^
                           this.Registers.     Aggregate(0, (hash, register) => hash * 31 ^ register.GetHashCode()) * 13 ^
                          (this.ExceptionCode?.GetHashCode() ?? 0) * 11 ^
                          (this.SignedInAs?.   GetHashCode() ?? 0) *  7 ^
                          (this.Meter?.        GetHashCode() ?? 0) *  5 ^
                          (this.Error?.        GetHashCode() ?? 0) *  3 ^
                           base.               GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // See the white paper "QueryModbus", section 5.

        #endregion

        #region (static) Parse   (Request, JSON, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a QueryModbus response.
        /// </summary>
        /// <param name="Request">The QueryModbus request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomQueryModbusResponseParser">An optional delegate to parse custom QueryModbus responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static QueryModbusResponse Parse(QueryModbusRequest                                 Request,
                                                JObject                                            JSON,
                                                SourceRouting                                      Destination,
                                                NetworkPath                                        NetworkPath,
                                                DateTimeOffset?                                    ResponseTimestamp                 = null,
                                                CustomJObjectParserDelegate<QueryModbusResponse>?  CustomQueryModbusResponseParser   = null,
                                                CustomJObjectParserDelegate<Signature>?            CustomSignatureParser             = null,
                                                CustomJObjectParserDelegate<CustomData>?           CustomCustomDataParser            = null)
        {

            if (TryParse(Request,
                         JSON,
                         Destination,
                         NetworkPath,
                         out var queryModbusResponse,
                         out var errorResponse,
                         ResponseTimestamp,
                         CustomQueryModbusResponseParser,
                         CustomSignatureParser,
                         CustomCustomDataParser))
            {
                return queryModbusResponse;
            }

            throw new ArgumentException("The given JSON representation of a QueryModbus response is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(Request, JSON, Destination, NetworkPath, out QueryModbusResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a QueryModbus response.
        /// </summary>
        /// <param name="Request">The QueryModbus request leading to this response.</param>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the response.</param>
        /// <param name="QueryModbusResponse">The parsed QueryModbus response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">The timestamp of the response message creation.</param>
        /// <param name="CustomQueryModbusResponseParser">An optional delegate to parse custom QueryModbus responses.</param>
        /// <param name="CustomSignatureParser">A delegate to parse custom signatures.</param>
        /// <param name="CustomCustomDataParser">A delegate to parse custom data objects.</param>
        public static Boolean TryParse(QueryModbusRequest                                 Request,
                                       JObject                                            JSON,
                                       SourceRouting                                      Destination,
                                       NetworkPath                                        NetworkPath,
                                       [NotNullWhen(true)]  out QueryModbusResponse?      QueryModbusResponse,
                                       [NotNullWhen(false)] out String?                   ErrorResponse,
                                       DateTimeOffset?                                    ResponseTimestamp                 = null,
                                       CustomJObjectParserDelegate<QueryModbusResponse>?  CustomQueryModbusResponseParser   = null,
                                       CustomJObjectParserDelegate<Signature>?            CustomSignatureParser             = null,
                                       CustomJObjectParserDelegate<CustomData>?           CustomCustomDataParser            = null)
        {

            try
            {

                QueryModbusResponse = null;

                #region Status            [mandatory]

                if (!JSON.ParseMandatory("status",
                                         "generic status",
                                         GenericStatus.TryParse,
                                         out GenericStatus status,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region StatusInfo        [optional]

                if (JSON.ParseOptionalJSON("statusInfo",
                                           "detailed status info",
                                           OCPPv2_1.StatusInfo.TryParse,
                                           out StatusInfo? statusInfo,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region The texts         [optional]

                if (!TryText(JSON, "transport",    out var transport,    out ErrorResponse) ||
                    !TryText(JSON, "url",          out var url,          out ErrorResponse) ||
                    !TryText(JSON, "connection",   out var connection,   out ErrorResponse) ||
                    !TryText(JSON, "outcome",      out var outcome,      out ErrorResponse) ||
                    !TryText(JSON, "exception",    out var exception,    out ErrorResponse) ||
                    !TryText(JSON, "requestPDU",   out var requestPDU,   out ErrorResponse) ||
                    !TryText(JSON, "responsePDU",  out var responsePDU,  out ErrorResponse) ||
                    !TryText(JSON, "error",        out var error,        out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region The numbers       [optional]

                if (!TryNumber(JSON, "evseId",        UInt32.MaxValue,  out var evse,           out ErrorResponse) ||
                    !TryNumber(JSON, "unit",           Byte.  MaxValue,  out var unit,           out ErrorResponse) ||
                    !TryNumber(JSON, "function",       Byte.  MaxValue,  out var function,       out ErrorResponse) ||
                    !TryNumber(JSON, "address",        UInt16.MaxValue,  out var address,        out ErrorResponse) ||
                    !TryNumber(JSON, "count",          UInt16.MaxValue,  out var count,          out ErrorResponse) ||
                    !TryNumber(JSON, "exceptionCode",  Byte.  MaxValue,  out var exceptionCode,  out ErrorResponse) ||
                    !TryNumber(JSON, "runtime",        UInt64.MaxValue,  out var runtime,        out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Registers         [optional]

                if (!TryRegisters(JSON["registers"], out var registers, out ErrorResponse))
                    return false;

                #endregion

                #region SignedInAs        [optional]

                ModbusClient? signedInAs = null;

                if (JSON["signedInAs"] is JToken signedInAsToken && signedInAsToken.Type != JTokenType.Null)
                {

                    if (signedInAsToken is not JObject signedInAsJSON)
                    {
                        ErrorResponse = "'signedInAs' must be an object!";
                        return false;
                    }

                    if (!ModbusClient.TryParse(signedInAsJSON, out signedInAs, out ErrorResponse))
                        return false;

                }

                #endregion

                #region Meter             [optional]

                ModbusMeterAuthentication? meter = null;

                if (JSON["meter"] is JToken meterToken && meterToken.Type != JTokenType.Null)
                {

                    if (meterToken is not JObject meterJSON)
                    {
                        ErrorResponse = "'meter' must be an object!";
                        return false;
                    }

                    if (!ModbusMeterAuthentication.TryParse(meterJSON, out meter, out ErrorResponse))
                        return false;

                }

                #endregion

                #region Signatures        [optional, OCPP_CSE]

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

                #region CustomData        [optional]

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


                QueryModbusResponse = new QueryModbusResponse(

                                          Request,
                                          status,
                                          statusInfo,
                                          (UInt32?) evse,
                                          (Byte?)   unit,
                                          (Byte?)   function,
                                          (UInt16?) address,
                                          (UInt16?) count,
                                          transport,
                                          url,
                                          connection,
                                          outcome,
                                          registers,
                                          (Byte?)   exceptionCode,
                                          exception,
                                          requestPDU,
                                          responsePDU,
                                          signedInAs,
                                          meter,
                                          runtime.HasValue ? TimeSpan.FromMilliseconds(runtime.Value) : null,
                                          error,

                                          null,
                                          ResponseTimestamp,

                                          Destination,
                                          NetworkPath,

                                          null,
                                          null,
                                          signatures,

                                          customData

                                      );

                if (CustomQueryModbusResponseParser is not null)
                    QueryModbusResponse = CustomQueryModbusResponseParser(JSON,
                                                                          QueryModbusResponse);

                return true;

            }
            catch (Exception e)
            {
                QueryModbusResponse  = null;
                ErrorResponse        = "The given JSON representation of a QueryModbus response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomQueryModbusResponseSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomQueryModbusResponseSerializer">A delegate to serialize custom QueryModbus responses.</param>
        /// <param name="CustomStatusInfoSerializer">A delegate to serialize a custom status infos.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<QueryModbusResponse>?  CustomQueryModbusResponseSerializer   = null,
                              CustomJObjectSerializerDelegate<StatusInfo>?           CustomStatusInfoSerializer           = null,
                              CustomJObjectSerializerDelegate<Signature>?            CustomSignatureSerializer             = null,
                              CustomJObjectSerializerDelegate<CustomData>?           CustomCustomDataSerializer            = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("status",         Status.ToString()),

                           StatusInfo is not null
                               ? new JProperty("statusInfo",     StatusInfo.ToJSON(CustomStatusInfoSerializer,
                                                                                   CustomCustomDataSerializer))
                               : null,

                           EVSE.         HasValue    ? new JProperty("evseId",         EVSE.         Value)                       : null,
                           Unit.         HasValue    ? new JProperty("unit",           Unit.         Value)                       : null,
                           Function.     HasValue    ? new JProperty("function",       Function.     Value)                       : null,
                           Address.      HasValue    ? new JProperty("address",        Address.      Value)                       : null,
                           Count.        HasValue    ? new JProperty("count",          Count.        Value)                       : null,
                           Transport     is not null ? new JProperty("transport",      Transport)                                 : null,
                           URL           is not null ? new JProperty("url",            URL)                                       : null,
                           Connection    is not null ? new JProperty("connection",     Connection)                                : null,
                           Outcome       is not null ? new JProperty("outcome",        Outcome)                                   : null,
                           Registers.Any()           ? new JProperty("registers",      new JArray(Registers.Select(register => (UInt32) register))) : null,
                           ExceptionCode.HasValue    ? new JProperty("exceptionCode",  ExceptionCode.Value)                       : null,
                           ExceptionName is not null ? new JProperty("exception",      ExceptionName)                             : null,
                           RequestPDU    is not null ? new JProperty("requestPDU",     RequestPDU)                                : null,
                           ResponsePDU   is not null ? new JProperty("responsePDU",    ResponsePDU)                               : null,
                           SignedInAs    is not null ? new JProperty("signedInAs",     SignedInAs.ToJSON())                       : null,
                           Meter         is not null ? new JProperty("meter",          Meter.     ToJSON())                       : null,
                           QueryRuntime. HasValue    ? new JProperty("runtime",        (UInt64) QueryRuntime.Value.TotalMilliseconds) : null,
                           Error         is not null ? new JProperty("error",          Error)                                     : null,

                           Signatures.Any()
                               ? new JProperty("signatures",     new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                            CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",     CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomQueryModbusResponseSerializer is not null
                       ? CustomQueryModbusResponseSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(Request, CBOR, ..., out QueryModbusResponse, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a QueryModbus response - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="Request">The request leading to this response.</param>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="QueryModbusResponse">The QueryModbus response.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="ResponseTimestamp">An optional response timestamp.</param>
        /// <param name="CustomQueryModbusResponseParser">A delegate to read custom QueryModbus responses.</param>
        public static Boolean TryParseCBOR(QueryModbusRequest                              Request,
                                           CBORValue                                       CBOR,
                                           SourceRouting                                   Destination,
                                           NetworkPath                                     NetworkPath,
                                           [NotNullWhen(true)]  out QueryModbusResponse?   QueryModbusResponse,
                                           [NotNullWhen(false)] out String?                ErrorResponse,
                                           DateTimeOffset?                                 ResponseTimestamp                 = null,
                                           CustomCBORParserDelegate<QueryModbusResponse>?  CustomQueryModbusResponseParser   = null)
        {

            try
            {

                QueryModbusResponse = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a QueryModbus response is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("status",
                                             "generic status",
                                             out var statusText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!GenericStatusExtensions.TryParse(statusText, out var status))
                {
                    ErrorResponse = $"Invalid generic status '{statusText}'!";
                    return false;
                }

                CBOR.ParseOptional("statusInfo",
                                   "detailed status info",
                                   OCPPv2_1.StatusInfo.TryParseCBOR,
                                   out StatusInfo? statusInfo,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                String? transport = null, url = null, connection = null, outcome = null, exception = null, requestPDU = null, responsePDU = null, error = null;

                foreach (var (key, assign) in new (String, Action<String?>)[] {
                                                  ("transport",      text => transport    = text),
                                                  ("url",            text => url          = text),
                                                  ("connection",     text => connection   = text),
                                                  ("outcome",        text => outcome      = text),
                                                  ("exception",      text => exception    = text),
                                                  ("requestPDU",     text => requestPDU   = text),
                                                  ("responsePDU",    text => responsePDU  = text),
                                                  ("error",          text => error        = text)
                                              })
                {

                    CBOR.ParseOptionalText(key, key, out var text, out ErrorResponse);

                    if (ErrorResponse is not null)
                        return false;

                    assign(text);

                }

                UInt64? evse = null, unit = null, function = null, address = null, count = null, exceptionCode = null, runtime = null;

                foreach (var (key, maximum, assign) in new (String, UInt64, Action<UInt64?>)[] {
                                                           ("evseId",         UInt32.MaxValue,  number => evse           = number),
                                                           ("unit",           Byte.  MaxValue,  number => unit           = number),
                                                           ("function",       Byte.  MaxValue,  number => function       = number),
                                                           ("address",        UInt16.MaxValue,  number => address        = number),
                                                           ("count",          UInt16.MaxValue,  number => count          = number),
                                                           ("exceptionCode",  Byte.  MaxValue,  number => exceptionCode  = number),
                                                           ("runtime",        UInt64.MaxValue,  number => runtime        = number)
                                                       })
                {

                    CBOR.ParseOptionalUInt64(key, key, out var number, out ErrorResponse);

                    if (ErrorResponse is not null)
                        return false;

                    if (number > maximum)
                    {
                        ErrorResponse = $"'{key}' must not be larger than {maximum}!";
                        return false;
                    }

                    assign(number);

                }

                CBOR.ParseOptionalList<UInt16>("registers",
                                               "registers",
                                               TryParseCBORRegister,
                                               out var registers,
                                               out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("signedInAs",
                                   "whom the meter was shown",
                                   ModbusClient.TryParseCBOR,
                                   out ModbusClient? signedInAs,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("meter",
                                   "verdict on the meter",
                                   ModbusMeterAuthentication.TryParseCBOR,
                                   out ModbusMeterAuthentication? meter,
                                   out ErrorResponse);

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


                QueryModbusResponse = new QueryModbusResponse(

                                          Request,
                                          status,
                                          statusInfo,
                                          (UInt32?) evse,
                                          (Byte?)   unit,
                                          (Byte?)   function,
                                          (UInt16?) address,
                                          (UInt16?) count,
                                          transport,
                                          url,
                                          connection,
                                          outcome,
                                          registers,
                                          (Byte?)   exceptionCode,
                                          exception,
                                          requestPDU,
                                          responsePDU,
                                          signedInAs,
                                          meter,
                                          runtime.HasValue ? TimeSpan.FromMilliseconds(runtime.Value) : null,
                                          error,

                                          null,
                                          ResponseTimestamp,

                                          Destination,
                                          NetworkPath,

                                          null,
                                          null,
                                          signatures,

                                          customData

                                      );

                if (CustomQueryModbusResponseParser is not null)
                    QueryModbusResponse = CustomQueryModbusResponseParser(CBOR,
                                                                          QueryModbusResponse);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                QueryModbusResponse  = null;
                ErrorResponse        = "The given CBOR representation of a QueryModbus response is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomQueryModbusResponseSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this QueryModbus response: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomQueryModbusResponseSerializer">A delegate to serialize custom QueryModbus responses.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<QueryModbusResponse>? CustomQueryModbusResponseSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("status",         CBORValue.FromText(Status.AsText())),
                           ("statusInfo",     StatusInfo?.ToCBOR()),
                           ("evseId",         OCPPCBORExtensions.UInt(EVSE)),
                           ("unit",           OCPPCBORExtensions.UInt(Unit)),
                           ("function",       OCPPCBORExtensions.UInt(Function)),
                           ("address",        OCPPCBORExtensions.UInt(Address)),
                           ("count",          OCPPCBORExtensions.UInt(Count)),
                           ("transport",      OCPPCBORExtensions.Text(Transport)),
                           ("url",            OCPPCBORExtensions.Text(URL)),
                           ("connection",     OCPPCBORExtensions.Text(Connection)),
                           ("outcome",        OCPPCBORExtensions.Text(Outcome)),
                           ("registers",      OCPPCBORExtensions.Array(Registers, register => CBORValue.FromUInt64(register))),
                           ("exceptionCode",  OCPPCBORExtensions.UInt(ExceptionCode)),
                           ("exception",      OCPPCBORExtensions.Text(ExceptionName)),
                           ("requestPDU",     OCPPCBORExtensions.Text(RequestPDU)),
                           ("responsePDU",    OCPPCBORExtensions.Text(ResponsePDU)),
                           ("signedInAs",     SignedInAs?.ToCBOR()),
                           ("meter",          Meter?.     ToCBOR()),
                           ("runtime",        OCPPCBORExtensions.UInt(QueryRuntime.HasValue ? (UInt64) QueryRuntime.Value.TotalMilliseconds : null)),
                           ("error",          OCPPCBORExtensions.Text(Error)),
                           ("signatures",     OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",     CustomData?.ToCBOR())
                       );

            return CustomQueryModbusResponseSerializer is not null
                       ? CustomQueryModbusResponseSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region (private static) TryText     (JSON, Key, out Text,             out ErrorResponse)

        private static Boolean TryText(JObject JSON, String Key, out String? Text, [NotNullWhen(false)] out String? ErrorResponse)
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

        #region (private static) TryNumber   (JSON, Key, Maximum, out Number,  out ErrorResponse)

        private static Boolean TryNumber(JObject JSON, String Key, UInt64 Maximum, out UInt64? Number, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Number         = null;
            ErrorResponse  = null;

            if (JSON[Key] is null or { Type: JTokenType.Null })
                return true;

            if (JSON[Key] is not JValue { Type: JTokenType.Integer } value ||
                value.Value is System.Numerics.BigInteger ||
                value.Value<Int64>() < 0 ||
                value.Value<UInt64>() > Maximum)
            {
                ErrorResponse = $"'{Key}' must be a whole number from 0 to {Maximum}!";
                return false;
            }

            Number = value.Value<UInt64>();
            return true;

        }

        #endregion

        #region (private static) TryRegisters(JSON, out Registers,             out ErrorResponse)

        private static Boolean TryRegisters(JToken? JSON, out List<UInt16> Registers, [NotNullWhen(false)] out String? ErrorResponse)
        {

            Registers      = [];
            ErrorResponse  = null;

            if (JSON is null || JSON.Type == JTokenType.Null)
                return true;

            if (JSON is not JArray array)
            {
                ErrorResponse = "'registers' must be an array!";
                return false;
            }

            foreach (var item in array)
            {

                if (item is not JValue { Type: JTokenType.Integer } value ||
                    value.Value is System.Numerics.BigInteger ||
                    value.Value<Int64>() is < 0 or > UInt16.MaxValue)
                {
                    ErrorResponse = "Every register must be a whole number from 0 to 65535!";
                    return false;
                }

                Registers.Add(value.Value<UInt16>());

            }

            return true;

        }

        #endregion

        #region (private static) TryParseCBORRegister(CBOR, out Register,      out ErrorResponse)

        private static Boolean TryParseCBORRegister(CBORValue CBOR, out UInt16 Register, [NotNullWhen(false)] out String? ErrorResponse)
        {

            if (CBOR.Kind == CBORValueKind.UnsignedInteger &&
                CBOR.AsUInt64() <= UInt16.MaxValue)
            {
                Register       = (UInt16) CBOR.AsUInt64();
                ErrorResponse  = null;
                return true;
            }

            Register       = 0;
            ErrorResponse  = "Every register must be a whole number from 0 to 65535!";
            return false;

        }

        #endregion


        #region Static methods

        /// <summary>
        /// Nothing was sent, for the given reason.
        /// </summary>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="ReasonCode">The reason code of the white paper: UnknownEVSE, NoMeter, UnsupportedFunction, InvalidRequest, UnknownIdentity, IdentityDisabled, NoIdentity, NotApplicable, NotConnected, WriteRoleRequired, Busy.</param>
        /// <param name="Error">The reason, in words.</param>
        /// <param name="EVSE">The EVSE whose meter was to be asked.</param>
        public static QueryModbusResponse Rejected(QueryModbusRequest  Request,
                                                   String              ReasonCode,
                                                   String              Error,
                                                   UInt32?             EVSE   = null)

            => new (Request,
                    GenericStatus.Rejected,
                    new StatusInfo(ReasonCode, Error.Length > 1024 ? Error[..1024] : Error),
                    EVSE:                 EVSE,
                    Error:                Error,
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The QueryModbus failed because of a request error.
        /// </summary>
        /// <param name="Request">The QueryModbus request leading to this response.</param>
        public static QueryModbusResponse RequestError(QueryModbusRequest       Request,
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
                   GenericStatus.Rejected,
                   Result:             Result.FromErrorResponse(
                                           ErrorCode,
                                           ErrorDescription,
                                           ErrorDetails
                                       ),
                   ResponseTimestamp:  ResponseTimestamp,

                   Destination:        Destination,
                   NetworkPath:        NetworkPath,

                   SignKeys:           SignKeys,
                   SignInfos:          SignInfos,
                   Signatures:         Signatures,

                   CustomData:         CustomData

               );


        /// <summary>
        /// The QueryModbus failed.
        /// </summary>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static QueryModbusResponse FormationViolation(QueryModbusRequest  Request,
                                                             String              ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FormationViolation(
                                              $"Invalid data format: {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The QueryModbus failed.
        /// </summary>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="ErrorDescription">An optional error description.</param>
        public static QueryModbusResponse SignatureError(QueryModbusRequest  Request,
                                                         String              ErrorDescription)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.SignatureError(
                                              $"Invalid signature(s): {ErrorDescription}"
                                          ),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The QueryModbus failed.
        /// </summary>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="Description">An optional error description.</param>
        public static QueryModbusResponse Failed(QueryModbusRequest  Request,
                                                 String?             Description   = null)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.Server(Description),
                    SerializationFormat:  Request.SerializationFormat);


        /// <summary>
        /// The QueryModbus failed because of an exception.
        /// </summary>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="Exception">The exception.</param>
        public static QueryModbusResponse ExceptionOccurred(QueryModbusRequest  Request,
                                                            Exception           Exception)

            => new (Request,
                    GenericStatus.Rejected,
                    Result:               Result.FromException(Exception),
                    SerializationFormat:  Request.SerializationFormat);

        #endregion


        #region Operator overloading

        #region Operator == (QueryModbusResponse1, QueryModbusResponse2)

        /// <summary>
        /// Compares two QueryModbus responses for equality.
        /// </summary>
        /// <param name="QueryModbusResponse1">A QueryModbus response.</param>
        /// <param name="QueryModbusResponse2">Another QueryModbus response.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (QueryModbusResponse? QueryModbusResponse1,
                                           QueryModbusResponse? QueryModbusResponse2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(QueryModbusResponse1, QueryModbusResponse2))
                return true;

            // If one is null, but not both, return false.
            if (QueryModbusResponse1 is null || QueryModbusResponse2 is null)
                return false;

            return QueryModbusResponse1.Equals(QueryModbusResponse2);

        }

        #endregion

        #region Operator != (QueryModbusResponse1, QueryModbusResponse2)

        /// <summary>
        /// Compares two QueryModbus responses for inequality.
        /// </summary>
        /// <param name="QueryModbusResponse1">A QueryModbus response.</param>
        /// <param name="QueryModbusResponse2">Another QueryModbus response.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (QueryModbusResponse? QueryModbusResponse1,
                                           QueryModbusResponse? QueryModbusResponse2)

            => !(QueryModbusResponse1 == QueryModbusResponse2);

        #endregion

        #endregion

        #region IEquatable<QueryModbusResponse> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two QueryModbus responses for equality.
        /// </summary>
        /// <param name="Object">A QueryModbus response to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is QueryModbusResponse queryModbusResponse &&
                   Equals(queryModbusResponse);

        #endregion

        #region Equals(QueryModbusResponse)

        /// <summary>
        /// Compares two QueryModbus responses for equality.
        /// </summary>
        /// <param name="QueryModbusResponse">A QueryModbus response to compare with.</param>
        public override Boolean Equals(QueryModbusResponse? QueryModbusResponse)

            => QueryModbusResponse is not null &&

               Status.Equals(QueryModbusResponse.Status) &&

             ((StatusInfo is null && QueryModbusResponse.StatusInfo is null) ||
              (StatusInfo is not null && QueryModbusResponse.StatusInfo is not null && StatusInfo.Equals(QueryModbusResponse.StatusInfo))) &&

               EVSE          == QueryModbusResponse.EVSE          &&
               Unit          == QueryModbusResponse.Unit          &&
               Function      == QueryModbusResponse.Function      &&
               Address       == QueryModbusResponse.Address       &&
               Count         == QueryModbusResponse.Count         &&
               String.Equals(Transport,     QueryModbusResponse.Transport,     StringComparison.Ordinal) &&
               String.Equals(URL,           QueryModbusResponse.URL,           StringComparison.Ordinal) &&
               String.Equals(Connection,    QueryModbusResponse.Connection,    StringComparison.Ordinal) &&
               String.Equals(Outcome,       QueryModbusResponse.Outcome,       StringComparison.Ordinal) &&
               Registers.SequenceEqual(QueryModbusResponse.Registers)            &&
               ExceptionCode == QueryModbusResponse.ExceptionCode &&
               String.Equals(ExceptionName, QueryModbusResponse.ExceptionName, StringComparison.Ordinal) &&
               String.Equals(RequestPDU,    QueryModbusResponse.RequestPDU,    StringComparison.OrdinalIgnoreCase) &&
               String.Equals(ResponsePDU,   QueryModbusResponse.ResponsePDU,   StringComparison.OrdinalIgnoreCase) &&
               Equals(SignedInAs, QueryModbusResponse.SignedInAs) &&
               Equals(Meter,      QueryModbusResponse.Meter)      &&
               QueryRuntime  == QueryModbusResponse.QueryRuntime  &&
               String.Equals(Error,         QueryModbusResponse.Error,         StringComparison.Ordinal);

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

                   Status,

                   StatusInfo is not null
                       ? $" ({StatusInfo.ReasonCode})"
                       : "",

                   Outcome is not null
                       ? $", {Outcome} over {Transport}"
                       : "",

                   Registers.Any()
                       ? $", {Registers.Count()} register(s)"
                       : "",

                   ExceptionName is not null
                       ? $", {ExceptionName}"
                       : "",

                   Error is not null
                       ? $": {Error}"
                       : ""

               );

        #endregion

    }

}
