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
    /// What setting a variable came to: its status for the SetVariables result,
    /// why, and the value the variable has afterwards.
    /// </summary>
    public class ValueSetterResponse
    {

        #region Properties

        /// <summary>
        /// The value of the variable after the attempt.
        /// </summary>
        public String?            NewValue        { get; }

        /// <summary>
        /// The status of the attempt, as the SetVariables result reports it.
        /// </summary>
        public SetVariableStatus  Status          { get; }

        /// <summary>
        /// Why the attempt came to its status, as the SetVariables result reports it.
        /// </summary>
        public StatusInfo?        StatusInfo      { get; }

        /// <summary>
        /// The reason a rejected attempt was rejected, or null.
        /// </summary>
        public String?            ErrorMessage
            => Status == SetVariableStatus.Accepted || Status == SetVariableStatus.RebootRequired
                   ? null
                   : StatusInfo?.AdditionalInfo ?? StatusInfo?.ReasonCode ?? Status.ToString();

        #endregion

        #region Constructor(s)

        /// <summary>
        /// The attempt was accepted, or rejected with the given error message.
        /// </summary>
        /// <param name="NewValue">The value of the variable after the attempt.</param>
        /// <param name="ErrorMessage">The reason the attempt was rejected, or null when it was accepted.</param>
        public ValueSetterResponse(String?  NewValue,
                                   String?  ErrorMessage   = null)

            : this(NewValue,
                   ErrorMessage is null
                       ? SetVariableStatus.Accepted
                       : SetVariableStatus.Rejected,
                   ErrorMessage is null
                       ? null
                       : new StatusInfo("error", ErrorMessage))

        { }

        /// <summary>
        /// The attempt came to the given status, for the given reason.
        /// </summary>
        /// <param name="NewValue">The value of the variable after the attempt.</param>
        /// <param name="Status">The status of the attempt.</param>
        /// <param name="StatusInfo">Why the attempt came to its status.</param>
        public ValueSetterResponse(String?            NewValue,
                                   SetVariableStatus  Status,
                                   StatusInfo?        StatusInfo   = null)
        {

            this.NewValue    = NewValue;
            this.Status      = Status;
            this.StatusInfo  = StatusInfo;

        }

        #endregion


        #region (static) Accepted       (NewValue)

        /// <summary>
        /// The variable has the given new value.
        /// </summary>
        /// <param name="NewValue">The new value of the variable.</param>
        public static ValueSetterResponse Accepted(String? NewValue)

            => new (NewValue,
                    SetVariableStatus.Accepted);

        #endregion

        #region (static) RebootRequired (NewValue)

        /// <summary>
        /// The variable has the given new value, which takes effect after a reboot.
        /// </summary>
        /// <param name="NewValue">The new value of the variable.</param>
        public static ValueSetterResponse RebootRequired(String? NewValue)

            => new (NewValue,
                    SetVariableStatus.RebootRequired);

        #endregion

        #region (static) Rejected       (OldValue, ReasonCode, AdditionalInfo = null)

        /// <summary>
        /// The variable keeps its value, for the given reason.
        /// </summary>
        /// <param name="OldValue">The value the variable keeps.</param>
        /// <param name="ReasonCode">A reason code, e.g. "ReadOnly", "InvalidValue" or "ValueOutOfRange".</param>
        /// <param name="AdditionalInfo">More about the reason, for a person to read.</param>
        public static ValueSetterResponse Rejected(String?  OldValue,
                                                   String   ReasonCode,
                                                   String?  AdditionalInfo   = null)

            => new (OldValue,
                    SetVariableStatus.Rejected,
                    new StatusInfo(ReasonCode, AdditionalInfo));

        #endregion

    }


    /// <summary>
    /// A variable.
    /// </summary>
    public class VariableConfig : ACustomData,
                                  ICBORSerializable<VariableConfig>,
                                  IEquatable<VariableConfig>
    {

        #region Data

        public readonly Func<String?>?                                                         ValueGetter;
        public readonly Func<String?, String?, ValueSetterResponse>?                           ValueSetter;
        public readonly Func<String?, String?, CancellationToken, Task<ValueSetterResponse>>?  AsyncValueSetter;

        #endregion

        #region Properties

        /// <summary>
        /// The case insensitive name of the variable. Name should be taken from the list of standardized variable names whenever possible.
        /// [max 50]
        /// </summary>
        [Mandatory]
        public String                    Name               { get; }

        /// <summary>
        /// The optional case insensitive name of the instance in case the variable exists as multiple instances.
        /// [max 50]
        /// </summary>
        [Optional]
        public String?                   Instance           { get; }


        [Optional]
        public VariableAttribute?        Attributes         { get; }


        [Optional]
        public VariableCharacteristics?  Characteristics    { get; }


        [Optional]
        public VariableMonitoring?       Monitorings        { get; }


        [Optional]
        public I18NString?               Description        { get; }


        /// <summary>
        /// The last time this variable was set/updated.
        /// </summary>
        public DateTimeOffset?           LastUpdate         { get; private set; }

        /// <summary>
        /// The value of the variable.
        /// </summary>
        public String?                   Value
            => ValueGetter?.Invoke();

        /// <summary>
        /// Where this variable is set together with others, when that is not
        /// where its component's variables are - see
        /// <see cref="ComponentConfig.SetVariablesSource"/>. Its own setter is
        /// then not used. Not part of the JSON.
        /// </summary>
        public ISetVariablesSource?      SetVariablesSource { get; init; }

        /// <summary>
        /// Whether this write-only variable is a secret somebody in the role
        /// "ReadSecrets", or a "systemadmin", reads by a signed GetVariables
        /// request (<see cref="DeviceModel.MayReadSecrets"/>). For everybody
        /// else, and in every report, it stays write-only. Not part of the JSON.
        /// </summary>
        public Boolean                   IsSecret           { get; init; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new variable.
        /// </summary>
        /// <param name="Name">The case insensitive name of the variable. Name should be taken from the list of standardized variable names whenever possible.</param>
        /// <param name="ValueGetter">A delegate to return the value of the variable. In some rare cases of WriteOnly variables this might be null!</param>
        /// <param name="ValueSetter">A delegate to set the value of the variable. The old value can optionally be passed as second parameter. This is null for all ReadOnly variables.</param>
        ///
        /// <param name="Instance">The optional case insensitive name of the instance in case the variable exists as multiple instances.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        /// <param name="AsyncValueSetter">A delegate to set the value of the variable asynchronously, for a source that has to wait to take it. When given, it is used instead of the ValueSetter.</param>
        public VariableConfig(String                                                                 Name,
                              Func<String?>?                                                         ValueGetter        = null,
                              Func<String?, String?, ValueSetterResponse>?                           ValueSetter        = null,
                              String?                                                                Instance           = null,

                              VariableAttribute?                                                     Attributes         = null,
                              VariableCharacteristics?                                               Characteristics    = null,
                              VariableMonitoring?                                                    Monitorings        = null,
                              I18NString?                                                            Description        = null,

                              CustomData?                                                            CustomData         = null,

                              Func<String?, String?, CancellationToken, Task<ValueSetterResponse>>?  AsyncValueSetter   = null)

            : base(CustomData)

        {

            this.Name              = Name.     Trim();
            this.ValueGetter       = ValueGetter;
            this.ValueSetter       = ValueSetter;
            this.AsyncValueSetter  = AsyncValueSetter;
            this.Instance          = Instance?.Trim();

            this.Attributes       = Attributes;
            this.Characteristics  = Characteristics;
            this.Monitorings      = Monitorings;
            this.Description      = Description;

            if (this.Name.IsNullOrEmpty())
                throw new ArgumentNullException(nameof(Name), "The given name must not be null or empty!");

        }

        #endregion


        #region (static) Invalid

        /// <summary>
        /// An invalid variable.
        /// </summary>
        public static VariableConfig Invalid

            => new ("<invalid!>", () => "");

        #endregion


        #region Documentation

        // "VariableConfigType": {
        //   "description": "Reference key to a component-variable.",
        //   "javaType": "VariableConfig",
        //   "type": "object",
        //   "additionalProperties": false,
        //   "properties": {
        //     "customData": {
        //       "$ref": "#/definitions/CustomDataType"
        //     },
        //     "name": {
        //       "description": "Name of the variable. Name should be taken from the list of standardized variable names whenever possible. Case Insensitive. strongly advised to use Camel Case.",
        //       "type":        "string",
        //       "maxLength":    50
        //     },
        //     "instance": {
        //       "description": "Name of instance in case the variable exists as multiple instances. Case Insensitive. strongly advised to use Camel Case.",
        //       "type":        "string",
        //       "maxLength":    50
        //     }
        //   },
        //   "required": [
        //     "name"
        //   ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomVariableConfigParser = null)

        /// <summary>
        /// Parse the given JSON representation of a variable.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomVariableConfigParser">A delegate to parse custom variable JSON objects.</param>
        public static VariableConfig Parse(JObject                                 JSON,
                                     CustomJObjectParserDelegate<VariableConfig>?  CustomVariableConfigParser   = null)
        {

            if (TryParse(JSON,
                         out var variable,
                         out var errorResponse,
                         CustomVariableConfigParser) &&
                variable is not null)
            {
                return variable;
            }

            throw new ArgumentException("The given JSON representation of a variable is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out VariableConfig, CustomVariableConfigParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a variable.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="VariableConfig">The parsed variable.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                   JSON,
                                       [NotNullWhen(true)]  out VariableConfig?  VariableConfig,
                                       [NotNullWhen(false)] out String?          ErrorResponse)

            => TryParse(JSON,
                        out VariableConfig,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a variable.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="VariableConfig">The parsed variable.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomVariableConfigParser">A delegate to parse custom variable JSON objects.</param>
        public static Boolean TryParse(JObject                                       JSON,
                                       [NotNullWhen(true)]  out VariableConfig?      VariableConfig,
                                       [NotNullWhen(false)] out String?              ErrorResponse,
                                       CustomJObjectParserDelegate<VariableConfig>?  CustomVariableConfigParser)
        {

            try
            {

                VariableConfig = default;

                #region Name               [mandatory]

                if (!JSON.ParseMandatoryText("name",
                                             "variable name",
                                             out var Name,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Instance           [optional]

                // Written as "instance"; "type" is still read from older peers.
                var Instance = JSON.GetString("instance") ?? JSON.GetString("type");

                #endregion


                #region Attributes         [optional]

                if (JSON.ParseOptionalJSON("attributes",
                                           "variable attributes",
                                           VariableAttribute.TryParse,
                                           out VariableAttribute? Attributes,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Characteristics    [optional]

                if (JSON.ParseOptionalJSON("characteristics",
                                           "variable characteristics",
                                           VariableCharacteristics.TryParse,
                                           out VariableCharacteristics? Characteristics,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Monitorings        [optional]

                if (JSON.ParseOptionalJSON("monitorings",
                                           "variable monitorings",
                                           VariableMonitoring.TryParse,
                                           out VariableMonitoring? Monitorings,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Description        [optional]

                if (JSON.ParseOptional("description",
                                       "variable description",
                                       I18NString.TryParse,
                                       out I18NString? Description,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region CustomData         [optional]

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


                VariableConfig = new VariableConfig(

                                     Name,
                                     () => "",
                                     null,
                                     Instance,

                                     Attributes,
                                     Characteristics,
                                     Monitorings,
                                     Description,

                                     CustomData

                                 );

                if (CustomVariableConfigParser is not null)
                    VariableConfig = CustomVariableConfigParser(JSON,
                                                                VariableConfig);

                return true;

            }
            catch (Exception e)
            {
                VariableConfig  = default;
                ErrorResponse   = "The given JSON representation of a variable is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomVariableConfigSerializer = null, CustomCustomDataSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomVariableConfigSerializer">A delegate to serialize custom variables.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<VariableConfig>?  CustomVariableConfigSerializer   = null,
                              CustomJObjectSerializerDelegate<CustomData>?      CustomCustomDataSerializer       = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("name",        Name),

                           Instance is not null
                               ? new JProperty("instance",    Instance)
                               : null,

                           Attributes is not null
                               ? new JProperty("attributes",        Attributes.     ToJSON(CustomCustomDataSerializer: CustomCustomDataSerializer))
                               : null,

                           Characteristics is not null
                               ? new JProperty("characteristics",   Characteristics.ToJSON(CustomCustomDataSerializer: CustomCustomDataSerializer))
                               : null,

                           Monitorings is not null
                               ? new JProperty("monitorings",       Monitorings.    ToJSON(CustomCustomDataSerializer: CustomCustomDataSerializer))
                               : null,

                           Description is not null && Description.IsNotNullOrEmpty()
                               ? new JProperty("description",       Description.    ToJSON())
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",  CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomVariableConfigSerializer is not null
                       ? CustomVariableConfigSerializer(this, json)
                       : json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, out VariableConfig, out ErrorResponse, CustomVariableConfigParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a variable configuration.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="VariableConfig">The variable configuration.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                       CBOR,
                                           [NotNullWhen(true)]  out VariableConfig?  VariableConfig,
                                           [NotNullWhen(false)] out String?                ErrorResponse)

            => TryParseCBOR(CBOR,
                            out VariableConfig,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a variable configuration.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="VariableConfig">The variable configuration.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomVariableConfigParser">An optional delegate to read custom variable configurations.</param>
        public static Boolean TryParseCBOR(CBORValue                                            CBOR,
                                           [NotNullWhen(true)]  out VariableConfig?       VariableConfig,
                                           [NotNullWhen(false)] out String?                     ErrorResponse,
                                           CustomCBORParserDelegate<VariableConfig>?  CustomVariableConfigParser)
        {

            try
            {

                VariableConfig = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a variable configuration is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("name",
                                             "variable name",
                                             out var Name,
                                             out ErrorResponse))
                {
                    return false;
                }

                // "type" is read where there is no "instance", as with JSON.
                if (!CBOR.ParseOptionalText("instance",
                                            "instance",
                                            out var Instance,
                                            out ErrorResponse))
                {

                    if (ErrorResponse is not null)
                        return false;

                    CBOR.ParseOptionalText("type",
                                           "type",
                                           out Instance,
                                           out ErrorResponse);

                }

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("attributes",
                                   "variable attributes",
                                   VariableAttribute.TryParseCBOR,
                                   out VariableAttribute? Attributes,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("characteristics",
                                   "variable characteristics",
                                   VariableCharacteristics.TryParseCBOR,
                                   out VariableCharacteristics? Characteristics,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("monitorings",
                                   "variable monitorings",
                                   VariableMonitoring.TryParseCBOR,
                                   out VariableMonitoring? Monitorings,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptional("description",
                                   "variable description",
                                   (CBORValue cbor, [NotNullWhen(true)] out I18NString? text, [NotNullWhen(false)] out String? errorResponse) => I18NString.TryParse(cbor, out text, out errorResponse),
                                   out I18NString? Description,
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


                VariableConfig = new VariableConfig(
                                     Name,
                                     () => "",
                                     null,
                                     Instance,
                                     Attributes,
                                     Characteristics,
                                     Monitorings,
                                     Description,
                                     CustomData
                                 );

                if (CustomVariableConfigParser is not null)
                    VariableConfig = CustomVariableConfigParser(CBOR,
                                                                VariableConfig);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                VariableConfig  = default;
                ErrorResponse  = "The given CBOR representation of a variable configuration is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<VariableConfig>.TryParse(CBOR, out VariableConfig, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a variable configuration - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<VariableConfig>.TryParse(CBORValue                         CBOR,
                                                                  out VariableConfig                Value,
                                                                  [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomVariableConfigSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this variable configuration: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomVariableConfigSerializer">A delegate to serialize custom variable configurations.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<VariableConfig>? CustomVariableConfigSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("name",             CBORValue.FromText(Name)),
                           ("instance",         OCPPCBORExtensions.Text(Instance)),
                           ("attributes",       Attributes?.ToCBOR()),
                           ("characteristics",  Characteristics?.ToCBOR()),
                           ("monitorings",      Monitorings?.ToCBOR()),
                           ("description",      Description is not null && Description.IsNotNullOrEmpty() ? (CBORValue?) Description.ToCBOR() : null),
                           ("customData",       CustomData?.ToCBOR())
                       );

            return CustomVariableConfigSerializer is not null
                       ? CustomVariableConfigSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this object.
        /// </summary>
        public VariableConfig Clone()

            => new (

                   new String(Name.ToCharArray()),
                   ValueGetter,
                   ValueSetter,

                   Instance is not null
                       ? new String(Instance.ToCharArray())
                       : null,

                   Attributes?.     Clone(),
                   Characteristics?.Clone(),
                   Monitorings?.    Clone(),

                   Description?.    Clone(),

                   CustomData,

                   AsyncValueSetter

               );

        #endregion


        #region IsWritable

        /// <summary>
        /// Whether this variable can be set at all: it is not read-only, and it has a setter.
        /// </summary>
        public Boolean IsWritable

            => Attributes?.Mutability != MutabilityTypes.ReadOnly &&
               (ValueSetter is not null || AsyncValueSetter is not null);

        #endregion

        #region SetAsync(NewValue, OldValue = null, CancellationToken = default)

        /// <summary>
        /// Set this variable to the given value.
        /// </summary>
        /// <param name="NewValue">The new value.</param>
        /// <param name="OldValue">The value the variable must have now, for a compare-and-set, or null.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        public async Task<ValueSetterResponse> SetAsync(String?            NewValue,
                                                        String?            OldValue            = null,
                                                        CancellationToken  CancellationToken   = default)
        {

            var displayName = $"{Name}{(Instance is not null ? $"({Instance})" : "")}";

            if (Attributes?.Mutability == MutabilityTypes.ReadOnly)
                return ValueSetterResponse.Rejected(
                           Value,
                           "ReadOnly",
                           $"{displayName} is read-only!"
                       );

            if (AsyncValueSetter is null && ValueSetter is null)
                return ValueSetterResponse.Rejected(
                           Value,
                           "UnsupportedRequest",
                           $"{displayName} cannot be set!"
                       );

            if (OldValue is not null && ValueGetter is not null)
            {

                var currentValue = ValueGetter();

                if (!String.Equals(currentValue ?? "", OldValue, StringComparison.Ordinal))
                {

                    var isSecret = Attributes?.Mutability == MutabilityTypes.WriteOnly || IsSecret;

                    return ValueSetterResponse.Rejected(
                               isSecret ? null : currentValue,
                               "ValueChanged",
                               isSecret
                                   ? $"'{displayName}' does not match the expected value!"
                                   : $"'{displayName}' is \"{currentValue ?? ""}\" now, not \"{OldValue}\"!"
                           );

                }

            }

            var response = AsyncValueSetter is not null
                               ? await AsyncValueSetter(NewValue, OldValue, CancellationToken).ConfigureAwait(false)
                               : ValueSetter!(NewValue, OldValue);

            if (response.Status == SetVariableStatus.Accepted ||
                response.Status == SetVariableStatus.RebootRequired)
            {
                LastUpdate = Timestamp.Now;
            }

            return response;

        }

        #endregion



        #region Operator overloading

        #region Operator == (VariableConfig1, VariableConfig2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="VariableConfig1">A variable.</param>
        /// <param name="VariableConfig2">Another variable.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (VariableConfig? VariableConfig1,
                                           VariableConfig? VariableConfig2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(VariableConfig1, VariableConfig2))
                return true;

            // If one is null, but not both, return false.
            if (VariableConfig1 is null || VariableConfig2 is null)
                return false;

            return VariableConfig1.Equals(VariableConfig2);

        }

        #endregion

        #region Operator != (VariableConfig1, VariableConfig2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="VariableConfig1">A variable.</param>
        /// <param name="VariableConfig2">Another variable.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (VariableConfig? VariableConfig1,
                                           VariableConfig? VariableConfig2)

            => !(VariableConfig1 == VariableConfig2);

        #endregion

        #endregion

        #region IEquatable<VariableConfig> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two variables for equality.
        /// </summary>
        /// <param name="Object">A variable to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is VariableConfig variable &&
                   Equals(variable);

        #endregion

        #region Equals(VariableConfig)

        /// <summary>
        /// Compares two variables for equality.
        /// </summary>
        /// <param name="VariableConfig">A variable to compare with.</param>
        public Boolean Equals(VariableConfig? VariableConfig)

            => VariableConfig is not null &&

               String.Equals(Name,     VariableConfig.Name,     StringComparison.OrdinalIgnoreCase) &&
               String.Equals(Instance, VariableConfig.Instance, StringComparison.OrdinalIgnoreCase) &&

               base.  Equals(VariableConfig);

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

                return Name.     ToLower().GetHashCode()       * 5 ^
                      (Instance?.ToLower().GetHashCode() ?? 0) * 3 ^

                       base.             GetHashCode();

            }
        }

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(

                   Name,

                   Instance is not null && Instance.IsNotNullOrEmpty()
                       ? " (" + Instance + ")"
                       : null

               );

        #endregion

    }

}
