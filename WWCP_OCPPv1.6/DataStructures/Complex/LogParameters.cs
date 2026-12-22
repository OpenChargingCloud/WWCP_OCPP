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
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// Log parameters.
    /// </summary>
    public class LogParameters : IEquatable<LogParameters>,
                             ICBORSerializable<LogParameters>
    {

        #region Properties

        /// <summary>
        /// The URL of the location at the remote system where the log should be stored.
        /// </summary>
        public URL        RemoteLocation     { get; }

        /// <summary>
        /// The optional timestamp of the oldest logging information to include in the diagnostics.
        /// </summary>
        public DateTime?  OldestTimestamp    { get; }

        /// <summary>
        /// The optional timestamp of the latest logging information to include in the diagnostics.
        /// </summary>
        public DateTime?  LatestTimestamp    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new log parameters.
        /// </summary>
        /// <param name="RemoteLocation">The URL of the location at the remote system where the log should be stored.</param>
        /// <param name="OldestTimestamp">An optional timestamp of the oldest logging information to include in the diagnostics.</param>
        /// <param name="LatestTimestamp">An optional timestamp of the latest logging information to include in the diagnostics.</param>
        public LogParameters(URL        RemoteLocation,
                             DateTime?  OldestTimestamp   = null,
                             DateTime?  LatestTimestamp   = null)
        {

            this.RemoteLocation   = RemoteLocation;
            this.OldestTimestamp  = OldestTimestamp;
            this.LatestTimestamp  = LatestTimestamp;

        }

        #endregion


        #region Documentation

        // ???

        #endregion

        #region (static) Parse   (JSON, CustomLogParametersParser = null)

        /// <summary>
        /// Parse the given JSON representation of log parameters.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomLogParametersParser">An optional delegate to parse custom LogParameterss.</param>
        public static LogParameters Parse(JObject                                      JSON,
                                          CustomJObjectParserDelegate<LogParameters>?  CustomLogParametersParser   = null)
        {

            if (TryParse(JSON,
                         out var logParameters,
                         out var errorResponse,
                         CustomLogParametersParser))
            {
                return logParameters;
            }

            throw new ArgumentException("The given JSON representation of log parameters is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out LogParameters, out ErrorResponse, CustomLogParametersParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of log parameters.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="LogParameters">The parsed log parameters.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                  JSON,
                                       [NotNullWhen(true)]  out LogParameters?  LogParameters,
                                       [NotNullWhen(false)] out String?         ErrorResponse)

            => TryParse(JSON,
                        out LogParameters,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of log parameters.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="LogParameters">The parsed log parameters.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomLogParametersParser">An optional delegate to parse custom LogParameterss.</param>
        public static Boolean TryParse(JObject                                      JSON,
                                       [NotNullWhen(true)]  out LogParameters?      LogParameters,
                                       [NotNullWhen(false)] out String?             ErrorResponse,
                                       CustomJObjectParserDelegate<LogParameters>?  CustomLogParametersParser)
        {

            try
            {

                LogParameters = null;

                #region RemoteLocation     [mandatory]

                if (!JSON.ParseMandatory("remoteLocation",
                                         "remote location",
                                         URL.TryParse,
                                         out URL RemoteLocation,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region OldestTimestamp    [optional]

                if (JSON.ParseOptional("oldestTimestamp",
                                       "oldest timestamp",
                                       out DateTime? OldestTimestamp,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region LatestTimestamp    [optional]

                if (JSON.ParseOptional("latestTimestamp",
                                       "latest timestamp",
                                       out DateTime? LatestTimestamp,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                LogParameters = new LogParameters(
                                    RemoteLocation,
                                    OldestTimestamp,
                                    LatestTimestamp
                                );

                if (CustomLogParametersParser is not null)
                    LogParameters = CustomLogParametersParser(JSON,
                                                        LogParameters);

                return true;

            }
            catch (Exception e)
            {
                LogParameters  = default;
                ErrorResponse  = "The given JSON representation of log parameters is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomLogParametersSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomLogParametersSerializer">A delegate to serialize custom log parameters.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<LogParameters>? CustomLogParametersSerializer = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("remoteLocation",   RemoteLocation.       ToString()),

                           OldestTimestamp.HasValue
                               ? new JProperty("oldestTimestamp",  OldestTimestamp.Value.ToISO8601())
                               : null,

                           LatestTimestamp.HasValue
                               ? new JProperty("latestTimestamp",  LatestTimestamp.Value.ToISO8601())
                               : null

                       );

            return CustomLogParametersSerializer is not null
                       ? CustomLogParametersSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, ..., out LogParameters, out ErrorResponse, ...)

        /// <summary>
        /// Try to read the given CBOR representation of a log parameters - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="LogParameters">The log parameters.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out LogParameters?   LogParameters,
                                           [NotNullWhen(false)] out String?          ErrorResponse)

            => TryParseCBOR(CBOR,
                            out LogParameters,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a log parameters - the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="LogParameters">The log parameters.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomLogParametersParser">A delegate to read custom log parameterss.</param>
        public static Boolean TryParseCBOR(CBORValue                                 CBOR,
                                           [NotNullWhen(true)]  out LogParameters?   LogParameters,
                                           [NotNullWhen(false)] out String?          ErrorResponse,
                                           CustomCBORParserDelegate<LogParameters>?  CustomLogParametersParser)
        {

            try
            {

                LogParameters = null;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a log parameters is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("remoteLocation",
                                             "remote location",
                                             out var RemoteLocationText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!global::org.GraphDefined.Vanaheimr.Hermod.HTTP.URL.TryParse(RemoteLocationText, out var RemoteLocation))
                {
                    ErrorResponse = $"Invalid remote location '{RemoteLocationText}'!";
                    return false;
                }

                CBOR.ParseOptionalValue("oldestTimestamp",
                                        "oldest timestamp",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? OldestTimestampOffset,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                DateTime? OldestTimestamp = OldestTimestampOffset?.UtcDateTime;

                CBOR.ParseOptionalValue("latestTimestamp",
                                        "latest timestamp",
                                        OCPPCBORExtensions.TryParseTimestamp,
                                        out DateTimeOffset? LatestTimestampOffset,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                DateTime? LatestTimestamp = LatestTimestampOffset?.UtcDateTime;


                LogParameters = new LogParameters(
                                    RemoteLocation,
                                    OldestTimestamp,
                                    LatestTimestamp
                                );

                if (CustomLogParametersParser is not null)
                    LogParameters = CustomLogParametersParser(CBOR,
                                                             LogParameters);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                LogParameters = null;
                ErrorResponse = "The given CBOR representation of a log parameters is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<LogParameters>.TryParse(CBOR, out LogParameters, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a log parameters - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<LogParameters>.TryParse(CBORValue                         CBOR,
                                                   out LogParameters                  Value,
                                                   [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomLogParametersSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this log parameters: the keys of its
        /// JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomLogParametersSerializer">A delegate to serialize custom log parameterss.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<LogParameters>? CustomLogParametersSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("remoteLocation",            CBORValue.FromText(RemoteLocation.ToString())),
                           ("oldestTimestamp",           OldestTimestamp.HasValue ? (CBORValue?) new DateTimeOffset(OldestTimestamp.Value.ToUniversalTime()).ToCBOR() : null),
                           ("latestTimestamp",           LatestTimestamp.HasValue ? (CBORValue?) new DateTimeOffset(LatestTimestamp.Value.ToUniversalTime()).ToCBOR() : null)
                       );

            return CustomLogParametersSerializer is not null
                       ? CustomLogParametersSerializer(this, cbor)
                       : cbor;

        }

        #endregion


        #region Operator overloading

        #region Operator == (LogParameters1, LogParameters2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="LogParameters1">Log parameters.</param>
        /// <param name="LogParameters2">Other log parameters.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (LogParameters? LogParameters1,
                                           LogParameters? LogParameters2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(LogParameters1, LogParameters2))
                return true;

            // If one is null, but not both, return false.
            if (LogParameters1 is null || LogParameters2 is null)
                return false;

            return LogParameters1.Equals(LogParameters2);

        }

        #endregion

        #region Operator != (LogParameters1, LogParameters2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="LogParameters1">Log parameters.</param>
        /// <param name="LogParameters2">Other log parameters.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (LogParameters? LogParameters1,
                                           LogParameters? LogParameters2)

            => !(LogParameters1 == LogParameters2);

        #endregion

        #endregion

        #region IEquatable<LogParameters> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two log parameters for equality.
        /// </summary>
        /// <param name="Object">A log parameters to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is LogParameters logParameters &&
                   Equals(logParameters);

        #endregion

        #region Equals(LogParameters)

        /// <summary>
        /// Compares two log parameters for equality.
        /// </summary>
        /// <param name="LogParameters">A log parameters to compare with.</param>
        public Boolean Equals(LogParameters? LogParameters)

            => LogParameters is not null &&

               RemoteLocation.Equals(LogParameters.RemoteLocation) &&

            ((!OldestTimestamp.HasValue && !LogParameters.OldestTimestamp.HasValue) ||
              (OldestTimestamp.HasValue &&  LogParameters.OldestTimestamp.HasValue && OldestTimestamp.Value.Equals(LogParameters.OldestTimestamp.Value))) &&

            ((!LatestTimestamp.HasValue && !LogParameters.LatestTimestamp.HasValue) ||
              (LatestTimestamp.HasValue &&  LogParameters.LatestTimestamp.HasValue && LatestTimestamp.Value.Equals(LogParameters.LatestTimestamp.Value)));

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the HashCode of this object.
        /// </summary>
        public override Int32 GetHashCode()
        {
            unchecked
            {

                return RemoteLocation.  GetHashCode()       * 5 ^

                      (OldestTimestamp?.GetHashCode() ?? 0) * 3 ^
                      (LatestTimestamp?.GetHashCode() ?? 0);

            }
        }

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(
                   RemoteLocation,
                   OldestTimestamp.HasValue ? $", > {OldestTimestamp.Value.ToISO8601()}" : "",
                   LatestTimestamp.HasValue ? $", < {LatestTimestamp.Value.ToISO8601()}" : ""
               );

        #endregion

    }

}
