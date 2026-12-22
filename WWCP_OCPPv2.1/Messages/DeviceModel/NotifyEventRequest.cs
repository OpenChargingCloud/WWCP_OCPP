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
    /// A notify event request.
    /// </summary>
    public class NotifyEventRequest : ARequest<NotifyEventRequest>,
                                      IRequest
    {

        #region Data

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public readonly static JSONLDContext DefaultJSONLDContext = JSONLDContext.Parse("https://open.charging.cloud/context/ocpp/v2.1/cs/notifyEventRequest");

        #endregion

        #region Properties

        /// <summary>
        /// The JSON-LD context of this object.
        /// </summary>
        public JSONLDContext           Context
            => DefaultJSONLDContext;

        /// <summary>
        /// The timestamp of the moment this message was generated at the charging station.
        /// </summary>
        [Mandatory]
        public DateTimeOffset          GeneratedAt       { get; }

        /// <summary>
        /// The sequence number of this message.
        /// First message starts at 0.
        /// </summary>
        [Mandatory]
        public UInt32                  SequenceNumber    { get; }

        /// <summary>
        /// The enumeration of event data.
        /// A single event data element contains only the component, variable
        /// and variable monitoring data that caused the event.
        /// </summary>
        [Mandatory]
        public IEnumerable<EventData>  EventData         { get; }

        /// <summary>
        /// The optional "to be continued" indicator whether another part of the monitoring
        /// data follows in an upcoming NotifyCustomerInformationRequest message.
        /// Default value when omitted is false.
        /// </summary>
        [Optional]
        public Boolean?                ToBeContinued     { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a notify event request.
        /// </summary>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="GeneratedAt">The timestamp of the moment this message was generated at the charging station.</param>
        /// <param name="SequenceNumber">The sequence number of this message. First message starts at 0.</param>
        /// <param name="EventData">The enumeration of event data.</param>
        /// <param name="ToBeContinued">The optional "to be continued" indicator whether another part of the monitoring data follows in an upcoming NotifyCustomerInformationRequest message. Default value when omitted is false.</param>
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
        public NotifyEventRequest(SourceRouting            Destination,
                                  DateTimeOffset           GeneratedAt,
                                  UInt32                   SequenceNumber,
                                  IEnumerable<EventData>   EventData,
                                  Boolean?                 ToBeContinued         = null,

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
                   nameof(NotifyEventRequest)[..^7],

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

            if (!EventData.Any())
                throw new ArgumentException("The given enumeration of event data must not be empty!",
                                            nameof(EventData));

            this.GeneratedAt     = GeneratedAt;
            this.SequenceNumber  = SequenceNumber;
            this.EventData       = EventData.Distinct();
            this.ToBeContinued   = ToBeContinued;


            unchecked
            {

                hashCode = this.GeneratedAt.   GetHashCode()       * 13 ^
                           this.SequenceNumber.GetHashCode()       * 11 ^
                           this.EventData.     CalcHashCode()      *  7 ^
                          (this.ToBeContinued?.GetHashCode() ?? 0) *  5 ^
                          (this.CustomData?.   GetHashCode() ?? 0) *  3 ^
                           base.               GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "$schema": "http://json-schema.org/draft-06/schema#",
        //     "$id": "urn:OCPP:Cp:2:2025:1:NotifyEventRequest",
        //     "comment": "OCPP 2.1 Edition 1 (c) OCA, Creative Commons Attribution-NoDerivatives 4.0 International Public License",
        //     "definitions": {
        //         "EventNotificationEnumType": {
        //             "description": "Specifies the event notification type of the message.",
        //             "javaType": "EventNotificationEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "HardWiredNotification",
        //                 "HardWiredMonitor",
        //                 "PreconfiguredMonitor",
        //                 "CustomMonitor"
        //             ]
        //         },
        //         "EventTriggerEnumType": {
        //             "description": "Type of trigger for this event, e.g. exceeding a threshold value.",
        //             "javaType": "EventTriggerEnum",
        //             "type": "string",
        //             "additionalProperties": false,
        //             "enum": [
        //                 "Alerting",
        //                 "Delta",
        //                 "Periodic"
        //             ]
        //         },
        //         "ComponentType": {
        //             "description": "A physical or logical component",
        //             "javaType": "Component",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "evse": {
        //                     "$ref": "#/definitions/EVSEType"
        //                 },
        //                 "name": {
        //                     "description": "Name of the component. Name should be taken from the list of standardized component names whenever possible. Case Insensitive. strongly advised to use Camel Case.",
        //                     "type": "string",
        //                     "maxLength": 50
        //                 },
        //                 "instance": {
        //                     "description": "Name of instance in case the component exists as multiple instances. Case Insensitive. strongly advised to use Camel Case.",
        //                     "type": "string",
        //                     "maxLength": 50
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "name"
        //             ]
        //         },
        //         "EventDataType": {
        //             "description": "Class to report an event notification for a component-variable.",
        //             "javaType": "EventData",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "eventId": {
        //                     "description": "Identifies the event. This field can be referred to as a cause by other events.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "timestamp": {
        //                     "description": "Timestamp of the moment the report was generated.",
        //                     "type": "string",
        //                     "format": "date-time"
        //                 },
        //                 "trigger": {
        //                     "$ref": "#/definitions/EventTriggerEnumType"
        //                 },
        //                 "cause": {
        //                     "description": "Refers to the Id of an event that is considered to be the cause for this event.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "actualValue": {
        //                     "description": "Actual value (_attributeType_ Actual) of the variable.\r\n\r\nThe Configuration Variable &lt;&lt;configkey-reporting-value-size,ReportingValueSize&gt;&gt; can be used to limit GetVariableResult.attributeValue, VariableAttribute.value and EventData.actualValue. The max size of these values will always remain equal. ",
        //                     "type": "string",
        //                     "maxLength": 2500
        //                 },
        //                 "techCode": {
        //                     "description": "Technical (error) code as reported by component.",
        //                     "type": "string",
        //                     "maxLength": 50
        //                 },
        //                 "techInfo": {
        //                     "description": "Technical detail information as reported by component.",
        //                     "type": "string",
        //                     "maxLength": 500
        //                 },
        //                 "cleared": {
        //                     "description": "_Cleared_ is set to true to report the clearing of a monitored situation, i.e. a 'return to normal'. ",
        //                     "type": "boolean"
        //                 },
        //                 "transactionId": {
        //                     "description": "If an event notification is linked to a specific transaction, this field can be used to specify its transactionId.",
        //                     "type": "string",
        //                     "maxLength": 36
        //                 },
        //                 "component": {
        //                     "$ref": "#/definitions/ComponentType"
        //                 },
        //                 "variableMonitoringId": {
        //                     "description": "Identifies the VariableMonitoring which triggered the event.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "eventNotificationType": {
        //                     "$ref": "#/definitions/EventNotificationEnumType"
        //                 },
        //                 "variable": {
        //                     "$ref": "#/definitions/VariableType"
        //                 },
        //                 "severity": {
        //                     "description": "*(2.1)* Severity associated with the monitor in _variableMonitoringId_ or with the hardwired notification.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "eventId",
        //                 "timestamp",
        //                 "trigger",
        //                 "actualValue",
        //                 "eventNotificationType",
        //                 "component",
        //                 "variable"
        //             ]
        //         },
        //         "EVSEType": {
        //             "description": "Electric Vehicle Supply Equipment",
        //             "javaType": "EVSE",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "id": {
        //                     "description": "EVSE Identifier. This contains a number (&gt; 0) designating an EVSE of the Charging Station.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "connectorId": {
        //                     "description": "An id to designate a specific connector (on an EVSE) by connector index number.",
        //                     "type": "integer",
        //                     "minimum": 0.0
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "id"
        //             ]
        //         },
        //         "VariableType": {
        //             "description": "Reference key to a component-variable.",
        //             "javaType": "Variable",
        //             "type": "object",
        //             "additionalProperties": false,
        //             "properties": {
        //                 "name": {
        //                     "description": "Name of the variable. Name should be taken from the list of standardized variable names whenever possible. Case Insensitive. strongly advised to use Camel Case.",
        //                     "type": "string",
        //                     "maxLength": 50
        //                 },
        //                 "instance": {
        //                     "description": "Name of instance in case the variable exists as multiple instances. Case Insensitive. strongly advised to use Camel Case.",
        //                     "type": "string",
        //                     "maxLength": 50
        //                 },
        //                 "customData": {
        //                     "$ref": "#/definitions/CustomDataType"
        //                 }
        //             },
        //             "required": [
        //                 "name"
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
        //         "generatedAt": {
        //             "description": "Timestamp of the moment this message was generated at the Charging Station.",
        //             "type": "string",
        //             "format": "date-time"
        //         },
        //         "tbc": {
        //             "description": "\u201cto be continued\u201d indicator. Indicates whether another part of the report follows in an upcoming notifyEventRequest message. Default value when omitted is false. ",
        //             "type": "boolean",
        //             "default": false
        //         },
        //         "seqNo": {
        //             "description": "Sequence number of this message. First message starts at 0.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "eventData": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/EventDataType"
        //             },
        //             "minItems": 1
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "generatedAt",
        //         "seqNo",
        //         "eventData"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, RequestId, Destination, NetworkPath, ...)

        /// <summary>
        /// Parse the given JSON representation of a notify event request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyEventRequestParser">A delegate to parse custom notify event requests.</param>
        public static NotifyEventRequest Parse(JObject                                           JSON,
                                               Request_Id                                        RequestId,
                                               SourceRouting                                     Destination,
                                               NetworkPath                                       NetworkPath,
                                               DateTimeOffset?                                   RequestTimestamp                 = null,
                                               TimeSpan?                                         RequestTimeout                   = null,
                                               EventTracking_Id?                                 EventTrackingId                  = null,
                                               CustomJObjectParserDelegate<NotifyEventRequest>?  CustomNotifyEventRequestParser   = null)
        {

            if (TryParse(JSON,
                         RequestId,
                         Destination,
                         NetworkPath,
                         out var notifyEventRequest,
                         out var errorResponse,
                         RequestTimestamp,
                         RequestTimeout,
                         EventTrackingId,
                         CustomNotifyEventRequestParser))
            {
                return notifyEventRequest;
            }

            throw new ArgumentException("The given JSON representation of a notify event request is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, RequestId, Destination, NetworkPath, out NotifyEventRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to parse the given JSON representation of a notify event request.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the request.</param>
        /// <param name="NotifyEventRequest">The parsed notify event request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyEventRequestParser">A delegate to parse custom notify event requests.</param>
        public static Boolean TryParse(JObject                                           JSON,
                                       Request_Id                                        RequestId,
                                       SourceRouting                                     Destination,
                                       NetworkPath                                       NetworkPath,
                                       [NotNullWhen(true)]  out NotifyEventRequest?      NotifyEventRequest,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       DateTimeOffset?                                   RequestTimestamp                 = null,
                                       TimeSpan?                                         RequestTimeout                   = null,
                                       EventTracking_Id?                                 EventTrackingId                  = null,
                                       CustomJObjectParserDelegate<NotifyEventRequest>?  CustomNotifyEventRequestParser   = null)
        {

            try
            {

                NotifyEventRequest = null;

                #region GeneratedAt       [mandatory]

                if (!JSON.ParseMandatory("generatedAt",
                                         "generated at",
                                         out DateTime GeneratedAt,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region SequenceNumber    [mandatory]

                if (!JSON.ParseMandatory("seqNo",
                                         "sequence number",
                                         out UInt32 SequenceNumber,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region EventData         [mandatory]

                if (!JSON.ParseMandatoryHashSet("eventData",
                                                "event data",
                                                OCPPv2_1.EventData.TryParse,
                                                out HashSet<EventData> EventData,
                                                out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region ToBeContinued     [optional]

                if (JSON.ParseOptional("tbc",
                                       "to be continued",
                                       out Boolean? ToBeContinued,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Signatures        [optional, OCPP_CSE]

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

                #region CustomData        [optional]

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


                NotifyEventRequest = new NotifyEventRequest(

                                         Destination,
                                         GeneratedAt,
                                         SequenceNumber,
                                         EventData,
                                         ToBeContinued,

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

                if (CustomNotifyEventRequestParser is not null)
                    NotifyEventRequest = CustomNotifyEventRequestParser(JSON,
                                                                        NotifyEventRequest);

                return true;

            }
            catch (Exception e)
            {
                NotifyEventRequest  = null;
                ErrorResponse       = "The given JSON representation of a notify event request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomNotifyEventRequestSerializer = null, CustomEventDataSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomNotifyEventRequestSerializer">A delegate to serialize custom NotifyEvent requests.</param>
        /// <param name="CustomEventDataSerializer">A delegate to serialize custom event data objects.</param>
        /// <param name="CustomComponentSerializer">A delegate to serialize custom components.</param>
        /// <param name="CustomEVSESerializer">A delegate to serialize custom EVSEs.</param>
        /// <param name="CustomVariableSerializer">A delegate to serialize custom variables.</param>
        /// <param name="CustomSignatureSerializer">A delegate to serialize cryptographic signature objects.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(Boolean                                               IncludeJSONLDContext                 = false,
                              CustomJObjectSerializerDelegate<NotifyEventRequest>?  CustomNotifyEventRequestSerializer   = null,
                              CustomJObjectSerializerDelegate<EventData>?           CustomEventDataSerializer            = null,
                              CustomJObjectSerializerDelegate<Component>?           CustomComponentSerializer            = null,
                              CustomJObjectSerializerDelegate<EVSE>?                CustomEVSESerializer                 = null,
                              CustomJObjectSerializerDelegate<Variable>?            CustomVariableSerializer             = null,
                              CustomJObjectSerializerDelegate<Signature>?           CustomSignatureSerializer            = null,
                              CustomJObjectSerializerDelegate<CustomData>?          CustomCustomDataSerializer           = null)
        {

            var json = JSONObject.Create(

                            IncludeJSONLDContext
                               ? new JProperty("@context",      DefaultJSONLDContext.ToString())
                               : null,

                                 new JProperty("generatedAt",   GeneratedAt.         ToISO8601()),

                                 new JProperty("seqNo",         SequenceNumber),

                                 new JProperty("eventData",     new JArray(EventData.Select(eventData => eventData.ToJSON(CustomEventDataSerializer,
                                                                                                                          CustomComponentSerializer,
                                                                                                                          CustomEVSESerializer,
                                                                                                                          CustomVariableSerializer,
                                                                                                                          CustomCustomDataSerializer)))),

                           ToBeContinued.HasValue
                               ? new JProperty("tbc",           ToBeContinued.Value)
                               : null,

                           Signatures.Any()
                               ? new JProperty("signatures",    new JArray(Signatures.Select(signature => signature.ToJSON(CustomSignatureSerializer,
                                                                                                                           CustomCustomDataSerializer))))
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",    CustomData.          ToJSON(CustomCustomDataSerializer))
                               : null);

            return CustomNotifyEventRequestSerializer is not null
                       ? CustomNotifyEventRequestSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out NotifyEventRequest, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a NotifyEvent request - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="RequestId">The request identification.</param>
        /// <param name="Destination">The destination networking node identification or source routing path.</param>
        /// <param name="NetworkPath">The network path of the message.</param>
        /// <param name="NotifyEventRequest">The NotifyEvent request.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="RequestTimestamp">An optional request timestamp.</param>
        /// <param name="RequestTimeout">An optional request timeout.</param>
        /// <param name="EventTrackingId">An optional event tracking identification for correlating this request with other events.</param>
        /// <param name="CustomNotifyEventRequestParser">A delegate to read custom NotifyEvent requests.</param>
        public static Boolean TryParseCBOR(CBORValue                                      CBOR,
                                           Request_Id                                     RequestId,
                                           SourceRouting                                  Destination,
                                           NetworkPath                                    NetworkPath,
                                           [NotNullWhen(true)]  out NotifyEventRequest?   NotifyEventRequest,
                                           [NotNullWhen(false)] out String?               ErrorResponse,
                                           DateTimeOffset?                                RequestTimestamp                 = null,
                                           TimeSpan?                                      RequestTimeout                   = null,
                                           EventTracking_Id?                              EventTrackingId                  = null,
                                           CustomCBORParserDelegate<NotifyEventRequest>?  CustomNotifyEventRequestParser   = null)
        {

            try
            {

                NotifyEventRequest = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a NotifyEvent request is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryValue("generatedAt",
                                              "generated at",
                                              OCPPCBORExtensions.TryParseTimestamp,
                                              out DateTimeOffset GeneratedAt,
                                              out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("seqNo",
                                               "sequence number",
                                               out var SequenceNumberNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (SequenceNumberNumber < UInt32.MinValue || SequenceNumberNumber > UInt32.MaxValue)
                {
                    ErrorResponse = $"Invalid sequence number '{SequenceNumberNumber}'!";
                    return false;
                }

                var SequenceNumber = (UInt32) SequenceNumberNumber;

                if (!CBOR.ParseMandatoryList<EventData>("eventData",
                                               "event data",
                                               OCPPv2_1.EventData.TryParseCBOR,
                                               out var EventData,
                                               out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalBoolean("tbc",
                                       "to be continued",
                                       out var ToBeContinued,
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


                NotifyEventRequest = new NotifyEventRequest(

                                         Destination,
                                         GeneratedAt,
                                         SequenceNumber,
                                         EventData,
                                         ToBeContinued,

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

                if (CustomNotifyEventRequestParser is not null)
                    NotifyEventRequest = CustomNotifyEventRequestParser(CBOR,
                                                                       NotifyEventRequest);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                NotifyEventRequest = null;
                ErrorResponse = "The given CBOR representation of a NotifyEvent request is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR(CustomNotifyEventRequestSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this NotifyEvent request: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomNotifyEventRequestSerializer">A delegate to serialize custom NotifyEvent requests.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<NotifyEventRequest>? CustomNotifyEventRequestSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("generatedAt",               GeneratedAt.ToCBOR()),
                           ("seqNo",                     CBORValue.FromUInt64(SequenceNumber)),
                           ("eventData",                 OCPPCBORExtensions.Array(EventData, x => x.ToCBOR())),
                           ("tbc",                       OCPPCBORExtensions.Flag(ToBeContinued)),
                           ("signatures",                OCPPCBORExtensions.Array(Signatures, s => s.ToCBOR())),
                           ("customData",                CustomData?.ToCBOR())
                       );

            return CustomNotifyEventRequestSerializer is not null
                       ? CustomNotifyEventRequestSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (NotifyEventRequest1, NotifyEventRequest2)

        /// <summary>
        /// Compares two notify event requests for equality.
        /// </summary>
        /// <param name="NotifyEventRequest1">A notify event request.</param>
        /// <param name="NotifyEventRequest2">Another notify event request.</param>
        /// <returns>True if both match; False otherwise.</returns>
        public static Boolean operator == (NotifyEventRequest? NotifyEventRequest1,
                                           NotifyEventRequest? NotifyEventRequest2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(NotifyEventRequest1, NotifyEventRequest2))
                return true;

            // If one is null, but not both, return false.
            if (NotifyEventRequest1 is null || NotifyEventRequest2 is null)
                return false;

            return NotifyEventRequest1.Equals(NotifyEventRequest2);

        }

        #endregion

        #region Operator != (NotifyEventRequest1, NotifyEventRequest2)

        /// <summary>
        /// Compares two notify event requests for inequality.
        /// </summary>
        /// <param name="NotifyEventRequest1">A notify event request.</param>
        /// <param name="NotifyEventRequest2">Another notify event request.</param>
        /// <returns>False if both match; True otherwise.</returns>
        public static Boolean operator != (NotifyEventRequest? NotifyEventRequest1,
                                           NotifyEventRequest? NotifyEventRequest2)

            => !(NotifyEventRequest1 == NotifyEventRequest2);

        #endregion

        #endregion

        #region IEquatable<NotifyEventRequest> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two notify event requests for equality.
        /// </summary>
        /// <param name="Object">A notify event request to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is NotifyEventRequest notifyEventRequest &&
                   Equals(notifyEventRequest);

        #endregion

        #region Equals(NotifyEventRequest)

        /// <summary>
        /// Compares two notify event requests for equality.
        /// </summary>
        /// <param name="NotifyEventRequest">A notify event request to compare with.</param>
        public override Boolean Equals(NotifyEventRequest? NotifyEventRequest)

            => NotifyEventRequest is not null &&

               GeneratedAt.   Equals(NotifyEventRequest.GeneratedAt)    &&
               SequenceNumber.Equals(NotifyEventRequest.SequenceNumber) &&

               EventData.Count().Equals(NotifyEventRequest.EventData.Count())     &&
               EventData.All(data => NotifyEventRequest.EventData.Contains(data)) &&

            ((!ToBeContinued.HasValue && !NotifyEventRequest.ToBeContinued.HasValue) ||
               ToBeContinued.HasValue &&  NotifyEventRequest.ToBeContinued.HasValue && ToBeContinued.Value.Equals(NotifyEventRequest.ToBeContinued.Value)) &&

               base.GenericEquals(NotifyEventRequest);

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

            => $"{EventData.AggregateWith(", ")} ({GeneratedAt})";

        #endregion

    }

}
