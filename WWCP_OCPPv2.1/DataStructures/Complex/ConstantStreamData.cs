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

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Constant stream data.
    /// </summary>
    public class ConstantStreamData : ACustomData,
                                      ICBORSerializable<ConstantStreamData>,
                                      IEquatable<ConstantStreamData>
    {

        #region Properties

        /// <summary>
        /// The unique identification of the periodic event stream.
        /// </summary>
        [Mandatory]
        public PeriodicEventStream_Id         Id                      { get; }

        /// <summary>
        /// The periodic event stream parameters.
        /// </summary>
        [Mandatory]
        public PeriodicEventStreamParameters  Parameters              { get; }

        /// <summary>
        /// The variable monitoring identification.
        /// </summary>
        [Mandatory]
        public VariableMonitoring_Id          VariableMonitoringId    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create new constant stream data.
        /// </summary>
        /// <param name="Id">An unique identification of the periodic event stream.</param>
        /// <param name="Parameters">Periodic event stream parameters.</param>
        /// <param name="VariableMonitoringId">An optional variable monitoring identification.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public ConstantStreamData(PeriodicEventStream_Id         Id,
                                  PeriodicEventStreamParameters  Parameters,
                                  VariableMonitoring_Id          VariableMonitoringId,
                                  CustomData?                    CustomData   = null)

            : base(CustomData)

        {

            this.Id                    = Id;
            this.Parameters            = Parameters;
            this.VariableMonitoringId  = VariableMonitoringId;

            unchecked
            {

                hashCode = this.Id.                  GetHashCode() * 7 ^
                           this.Parameters.          GetHashCode() * 5 ^
                           this.VariableMonitoringId.GetHashCode() * 3 ^
                           base.                     GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "javaType": "ConstantStreamData",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "id": {
        //             "description": "Uniquely identifies the stream",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "params": {
        //             "$ref": "#/definitions/PeriodicEventStreamParamsType"
        //         },
        //         "variableMonitoringId": {
        //             "description": "Id of monitor used to report his event. It can be a preconfigured or hardwired monitor.",
        //             "type": "integer",
        //             "minimum": 0.0
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "id",
        //         "variableMonitoringId",
        //         "params"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomConstantStreamDataParser = null)

        /// <summary>
        /// Parse the given JSON representation of a constant stream data.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomConstantStreamDataParser">A delegate to parse custom constant stream datas.</param>
        public static ConstantStreamData Parse(JObject                                           JSON,
                                               CustomJObjectParserDelegate<ConstantStreamData>?  CustomConstantStreamDataParser   = null)
        {

            if (TryParse(JSON,
                         out var constantStreamData,
                         out var errorResponse,
                         CustomConstantStreamDataParser))
            {
                return constantStreamData;
            }

            throw new ArgumentException("The given JSON representation of a constant stream data is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(ConstantStreamDataJSON, out ConstantStreamData, out ErrorResponse, CustomConstantStreamDataParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a constant stream data.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ConstantStreamData">The parsed constant stream data.</param>
        public static Boolean TryParse(JObject                                       JSON,
                                       [NotNullWhen(true)]  out ConstantStreamData?  ConstantStreamData,
                                       [NotNullWhen(false)] out String?              ErrorResponse)

            => TryParse(JSON,
                        out ConstantStreamData,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a constant stream data.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ConstantStreamData">The parsed constant stream data.</param>
        /// <param name="CustomConstantStreamDataParser">A delegate to parse custom constant stream datas.</param>
        public static Boolean TryParse(JObject                                           JSON,
                                       [NotNullWhen(true)]  out ConstantStreamData?      ConstantStreamData,
                                       [NotNullWhen(false)] out String?                  ErrorResponse,
                                       CustomJObjectParserDelegate<ConstantStreamData>?  CustomConstantStreamDataParser   = null)
        {

            try
            {

                ConstantStreamData = default;

                #region Id                      [mandatory]

                if (!JSON.ParseMandatory("id",
                                         "periodic event stream identification",
                                         PeriodicEventStream_Id.TryParse,
                                         out PeriodicEventStream_Id Id,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Parameters              [mandatory]

                if (!JSON.ParseMandatoryJSON("params",
                                             "periodic event stream parameters",
                                             PeriodicEventStreamParameters.TryParse,
                                             out PeriodicEventStreamParameters? Parameters,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region VariableMonitoringId    [mandatory]

                if (!JSON.ParseMandatory("variableMonitoringId",
                                         "variable monitoring identification",
                                         VariableMonitoring_Id.TryParse,
                                         out VariableMonitoring_Id VariableMonitoringId,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region CustomData              [optional]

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


                ConstantStreamData = new ConstantStreamData(
                                         Id,
                                         Parameters,
                                         VariableMonitoringId,
                                         CustomData
                                     );

                if (CustomConstantStreamDataParser is not null)
                    ConstantStreamData = CustomConstantStreamDataParser(JSON,
                                                                        ConstantStreamData);

                return true;

            }
            catch (Exception e)
            {
                ConstantStreamData  = default;
                ErrorResponse       = "The given JSON representation of a constant stream data is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomConstantStreamDataSerializer = null, CustomPeriodicEventStreamParametersSerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomConstantStreamDataSerializer">A delegate to serialize custom constant stream datas.</param>
        /// <param name="CustomPeriodicEventStreamParametersSerializer">A delegate to serialize custom periodic event stream parameterss.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<ConstantStreamData>?             CustomConstantStreamDataSerializer              = null,
                              CustomJObjectSerializerDelegate<PeriodicEventStreamParameters>?  CustomPeriodicEventStreamParametersSerializer   = null,
                              CustomJObjectSerializerDelegate<CustomData>?                     CustomCustomDataSerializer                      = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("id",                     Id.                        Value),
                                 new JProperty("variableMonitoringId",   VariableMonitoringId.      Value),
                                 new JProperty("params",                 Parameters.                ToJSON(CustomPeriodicEventStreamParametersSerializer,
                                                                                                           CustomCustomDataSerializer)),

                           CustomData is not null
                               ? new JProperty("customData",             CustomData.                ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomConstantStreamDataSerializer is not null
                       ? CustomConstantStreamDataSerializer(this, json)
                       : json;

        }

        #endregion


        #region (static) TryParseCBOR(CBOR, out ConstantStreamData, out ErrorResponse, CustomConstantStreamDataParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a constant stream data.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ConstantStreamData">The constant stream data.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out ConstantStreamData?  ConstantStreamData,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out ConstantStreamData,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a constant stream data.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ConstantStreamData">The constant stream data.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomConstantStreamDataParser">An optional delegate to read custom constant stream data.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out ConstantStreamData?           ConstantStreamData,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<ConstantStreamData>?  CustomConstantStreamDataParser)
        {

            try
            {

                ConstantStreamData = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a constant stream data is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("id",
                                               "periodic event stream identification",
                                               out var IdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (IdNumber > UInt64.MaxValue || !PeriodicEventStream_Id.TryParse((UInt64) IdNumber, out var Id))
                {
                    ErrorResponse = $"Invalid periodic event stream identification '{IdNumber}'!";
                    return false;
                }

                if (!CBOR.ParseMandatory("params",
                                         "periodic event stream parameters",
                                         OCPPv2_1.PeriodicEventStreamParameters.TryParseCBOR,
                                         out PeriodicEventStreamParameters? Parameters,
                                         out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryUInt64("variableMonitoringId",
                                               "variable monitoring identification",
                                               out var VariableMonitoringIdNumber,
                                               out ErrorResponse))
                {
                    return false;
                }

                if (VariableMonitoringIdNumber > UInt64.MaxValue || !VariableMonitoring_Id.TryParse((UInt64) VariableMonitoringIdNumber, out var VariableMonitoringId))
                {
                    ErrorResponse = $"Invalid variable monitoring identification '{VariableMonitoringIdNumber}'!";
                    return false;
                }

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                ConstantStreamData = new ConstantStreamData(
                                         Id,
                                         Parameters,
                                         VariableMonitoringId,
                                         CustomData
                                     );

                if (CustomConstantStreamDataParser is not null)
                    ConstantStreamData = CustomConstantStreamDataParser(CBOR,
                                                    ConstantStreamData);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ConstantStreamData  = default;
                ErrorResponse  = "The given CBOR representation of a constant stream data is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<ConstantStreamData>.TryParse(CBOR, out ConstantStreamData, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a constant stream data - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<ConstantStreamData>.TryParse(CBORValue                         CBOR,
                                                                    out ConstantStreamData                  Value,
                                                                    [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomConstantStreamDataSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this constant stream data: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomConstantStreamDataSerializer">A delegate to serialize custom constant stream data.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ConstantStreamData>? CustomConstantStreamDataSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("id",                                     CBORValue.FromUInt64(Id.Value)),
                           ("params",                                 Parameters.ToCBOR()),
                           ("variableMonitoringId",                   CBORValue.FromUInt64(VariableMonitoringId.Value)),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomConstantStreamDataSerializer is not null
                       ? CustomConstantStreamDataSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (ConstantStreamData1, ConstantStreamData2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ConstantStreamData1">Constant stream data.</param>
        /// <param name="ConstantStreamData2">Other constant stream data.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (ConstantStreamData? ConstantStreamData1,
                                           ConstantStreamData? ConstantStreamData2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ConstantStreamData1, ConstantStreamData2))
                return true;

            // If one is null, but not both, return false.
            if (ConstantStreamData1 is null || ConstantStreamData2 is null)
                return false;

            return ConstantStreamData1.Equals(ConstantStreamData2);

        }

        #endregion

        #region Operator != (ConstantStreamData1, ConstantStreamData2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ConstantStreamData1">Constant stream data.</param>
        /// <param name="ConstantStreamData2">Other constant stream data.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (ConstantStreamData? ConstantStreamData1,
                                           ConstantStreamData? ConstantStreamData2)

            => !(ConstantStreamData1 == ConstantStreamData2);

        #endregion

        #region Operator <  (ConstantStreamData1, ConstantStreamData2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ConstantStreamData1">Constant stream data.</param>
        /// <param name="ConstantStreamData2">Other constant stream data.</param>
        /// <returns>true|false</returns>
        public static Boolean operator < (ConstantStreamData? ConstantStreamData1,
                                          ConstantStreamData? ConstantStreamData2)
        {

            if (ConstantStreamData1 is null)
                throw new ArgumentNullException(nameof(ConstantStreamData1), "The given constant stream data must not be null!");

            return ConstantStreamData1.CompareTo(ConstantStreamData2) < 0;

        }

        #endregion

        #region Operator <= (ConstantStreamData1, ConstantStreamData2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ConstantStreamData1">Constant stream data.</param>
        /// <param name="ConstantStreamData2">Other constant stream data.</param>
        /// <returns>true|false</returns>
        public static Boolean operator <= (ConstantStreamData? ConstantStreamData1,
                                           ConstantStreamData? ConstantStreamData2)

            => !(ConstantStreamData1 > ConstantStreamData2);

        #endregion

        #region Operator >  (ConstantStreamData1, ConstantStreamData2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ConstantStreamData1">Constant stream data.</param>
        /// <param name="ConstantStreamData2">Other constant stream data.</param>
        /// <returns>true|false</returns>
        public static Boolean operator > (ConstantStreamData? ConstantStreamData1,
                                          ConstantStreamData? ConstantStreamData2)
        {

            if (ConstantStreamData1 is null)
                throw new ArgumentNullException(nameof(ConstantStreamData1), "The given constant stream data must not be null!");

            return ConstantStreamData1.CompareTo(ConstantStreamData2) > 0;

        }

        #endregion

        #region Operator >= (ConstantStreamData1, ConstantStreamData2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ConstantStreamData1">Constant stream data.</param>
        /// <param name="ConstantStreamData2">Other constant stream data.</param>
        /// <returns>true|false</returns>
        public static Boolean operator >= (ConstantStreamData? ConstantStreamData1,
                                           ConstantStreamData? ConstantStreamData2)

            => !(ConstantStreamData1 < ConstantStreamData2);

        #endregion

        #endregion

        #region IComparable<ConstantStreamData> Members

        #region CompareTo(Object)

        /// <summary>
        /// Compares two constant stream datas.
        /// </summary>
        /// <param name="Object">Constant stream data to compare with.</param>
        public Int32 CompareTo(Object? Object)

            => Object is ConstantStreamData constantStreamData
                   ? CompareTo(constantStreamData)
                   : throw new ArgumentException("The given object is not a constant stream data object!",
                                                 nameof(Object));

        #endregion

        #region CompareTo(ConstantStreamData)

        /// <summary>
        /// Compares two constant stream datas.
        /// </summary>
        /// <param name="ConstantStreamData">Constant stream data to compare with.</param>
        public Int32 CompareTo(ConstantStreamData? ConstantStreamData)
        {

            if (ConstantStreamData is null)
                throw new ArgumentNullException(nameof(ConstantStreamData),
                                                "The given constant stream data must not be null!");

            var c = Id.                  CompareTo(ConstantStreamData.Id);

            if (c == 0)
                c = VariableMonitoringId.CompareTo(ConstantStreamData.VariableMonitoringId);

            return c;

        }

        #endregion

        #endregion

        #region IEquatable<ConstantStreamData> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two constant stream datas for equality.
        /// </summary>
        /// <param name="Object">Constant stream data to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ConstantStreamData constantStreamData &&
                   Equals(constantStreamData);

        #endregion

        #region Equals(ConstantStreamData)

        /// <summary>
        /// Compares two constant stream datas for equality.
        /// </summary>
        /// <param name="ConstantStreamData">Constant stream data to compare with.</param>
        public Boolean Equals(ConstantStreamData? ConstantStreamData)

            => ConstantStreamData is not null &&

               Id.                  Equals(ConstantStreamData.Id)                   &&
               Parameters.          Equals(ConstantStreamData.Parameters)           &&
               VariableMonitoringId.Equals(ConstantStreamData.VariableMonitoringId) &&

               base.                Equals(ConstantStreamData);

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

            => $"{Id} ({VariableMonitoringId}): {Parameters}";

        #endregion


    }

}
