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
    /// A charging schedule period.
    /// </summary>
    public class ChargingSchedulePeriod : ACustomData,
                                          ICBORSerializable<ChargingSchedulePeriod>,
                                          IEquatable<ChargingSchedulePeriod>
    {

        #region Properties

        /// <summary>
        /// The start of the period relative to the start of the charging schedule.
        /// This value also defines the stop time of the previous period.
        /// </summary>
        [Mandatory]
        public TimeSpan                         StartPeriod               { get; }

        /// <summary>
        /// The number of phases that can be used for charging.
        /// </summary>
        [Optional]
        public Byte?                            NumberOfPhases            { get; }

        /// <summary>
        /// Optional electrical phase to use for charging.
        /// Only allowed when numberPhases is 1 and when the EVSE is capable of switching the phase connected to the EV,
        /// i.e. ACPhaseSwitchingSupported is defined and true.
        /// It’s not allowed unless both conditions above are true. If both conditions are true, and phaseToUse is omitted,
        /// the charging station / EVSE will make the selection on its own.
        /// </summary>
        [Optional]
        public PhasesToUse?                     PhaseToUse                { get; }


        /// <summary>
        /// Optional charging rate limit during the schedule period is given
        /// in the applicable chargingRateUnit.
        /// </summary>
        [Optional]
        public ChargingRateValue?               Limit                     { get; }

        /// <summary>
        /// Optional charging rate limit in chargingRateUnit on phase L2.
        /// </summary>
        [Optional]
        public ChargingRateValue?               Limit_L2                  { get; }

        /// <summary>
        /// Optional charging rate limit in chargingRateUnit on phase L3.
        /// </summary>
        [Optional]
        public ChargingRateValue?               Limit_L3                  { get; }


        /// <summary>
        /// Optional discharging limit in chargingRateUnit that the EV is allowed to discharge
        /// with.Note, these are negative values in order to be consistent with setpoint, which
        /// can be positive and negative.
        /// For AC this field represents the sum of all phases, unless values are provided for
        /// L2 and L3, in which case this field represents phase L1.
        /// </summary>
        public ChargingRateValue?               DischargeLimit            { get; }

        /// <summary>
        /// Optional discharging limit in chargingRateUnit on phase L2.
        /// </summary>
        public ChargingRateValue?               DischargeLimit_L2         { get; }

        /// <summary>
        /// Optional discharging limit in chargingRateUnit on phase L3.
        /// </summary>
        public ChargingRateValue?               DischargeLimit_L3         { get; }


        /// <summary>
        /// Optional setpoint in chargingRateUnit that the EV should follow as close as possible.
        /// Use negative values for discharging.
        /// For AC this field represents the sum of all phases, unless values are provided for L2
        /// and L3, in which case this field represents phase L1.
        /// In LocalFrequency mode, the value of setpoint is calculated automatically based on
        /// v2xBaseline and the power value from v2xFreqWattCurve and/or v2xSignalWattCurve.
        /// </summary>
        public ChargingRateValue?               Setpoint                  { get; }

        /// <summary>
        /// Optional setpoint in chargingRateUnit on phase L2.
        /// </summary>
        public ChargingRateValue?               Setpoint_L2               { get; }

        /// <summary>
        /// Optional setpoint in chargingRateUnit on phase L3.
        /// </summary>
        public ChargingRateValue?               Setpoint_L3               { get; }


        /// <summary>
        /// Optional setpoint for reactive power (or current) in chargingRateUnit that the EV
        /// should follow as close as possible. Positive values for inductive, negative for
        /// capacitive reactive power or current.
        /// For AC this field represents the sum of all phases, unless values are provided for
        /// L2 and L3, in which case this field represents phase L1.
        /// </summary>
        public ChargingRateValue?               SetpointReactive          { get; }

        /// <summary>
        /// Optional setpoint for reactive power (or current) in chargingRateUnit on phase L2.
        /// </summary>
        public ChargingRateValue?               SetpointReactive_L2       { get; }

        /// <summary>
        /// Optional setpoint for reactive power (or current) in chargingRateUnit on phase L3.
        /// </summary>
        public ChargingRateValue?               SetpointReactive_L3       { get; }


        /// <summary>
        /// The optional indication whether the EV should attempt to keep its battery management system
        /// preconditioned for this time interval, such that the EV can charge/discharge at requested power immediately.
        /// </summary>
        public Boolean?                         PreconditioningRequest    { get; }

        /// <summary>
        /// The optional indication whether the EVSE must turn off power electronics/modules associated with this transaction.
        /// </summary>
        public Boolean?                         EVSESleep                 { get; }

        /// <summary>
        /// The optional V2X operation mode that should be used during this time interval.
        /// When absent it defaults to "charging only".
        /// </summary>
        public OperationMode?                   OperationMode             { get; }

        /// <summary>
        /// The optional power baseline value that is used on top of all values of
        /// the V2X Frequency-Watt and V2X Signal-Watt curve.
        /// </summary>
        public Watt?                            V2XBaseline               { get; }

        /// <summary>
        /// The optional power frequency curve used, but not required, when operationMode = LocalFrequency.
        /// When used it must contain at least two coordinates to specify a power frequency curve to use during this period.
        /// The curve determines the value of setpoint power for a given frequency.
        /// The charging rate unit must be W for local frequency control.
        /// It allows for 20 points, instead of the normal maximum of 10 for DER curves.
        /// </summary>
        public IEnumerable<V2XFreqWattEntry>    V2XFreqWattCurve          { get; }

        /// <summary>
        /// The optional power frequency curve used, but not required, when operationMode = LocalFrequency.
        /// When used it must contain at least two coordinates to specify a power frequency curve to use during this period.
        /// The curve determines the value of setpoint power for a given signal.
        /// The charging rate unit must be W for local frequency control.
        /// </summary>
        public IEnumerable<V2XSignalWattEntry>  V2XSignalWattCurve        { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new charging schedule period.
        /// </summary>
        /// <param name="StartPeriod">The start of the period relative to the start of the charging schedule. This value also defines the stop time of the previous period.</param>
        /// <param name="Limit">Power limit during the schedule period in Amperes.</param>
        /// <param name="NumberOfPhases">The number of phases that can be used for charging.</param>
        /// <param name="PhaseToUse">Optional electrical phase to use for charging.</param>
        /// 
        /// <param name="Limit">Optional charging rate limit in chargingRateUnit.</param>
        /// <param name="Limit_L2">Optional charging rate limit in chargingRateUnit on phase L2.</param>
        /// <param name="Limit_L3">Optional charging rate limit in chargingRateUnit on phase L3.</param>
        /// 
        /// <param name="DischargeLimit">Optional discharging limit in chargingRateUnit.</param>
        /// <param name="DischargeLimit_L2">Optional discharging limit in chargingRateUnit on phase L2.</param>
        /// <param name="DischargeLimit_L3">Optional discharging limit in chargingRateUnit on phase L3.</param>
        /// 
        /// <param name="Setpoint">Optional setpoint in chargingRateUnit.</param>
        /// <param name="Setpoint_L2">Optional setpoint in chargingRateUnit on phase L2.</param>
        /// <param name="Setpoint_L3">Optional setpoint in chargingRateUnit on phase L3.</param>
        /// 
        /// <param name="SetpointReactive">Optional setpoint for reactive power (or current) in chargingRateUnit.</param>
        /// <param name="SetpointReactive_L2">Optional setpoint for reactive power (or current) in chargingRateUnit on phase L2.</param>
        /// <param name="SetpointReactive_L3">Optional setpoint for reactive power (or current) in chargingRateUnit on phase L3.</param>
        /// 
        /// <param name="PreconditioningRequest">The optional indication whether the EV should attempt to keep its battery management system preconditioned for this time interval, such that the EV can charge/discharge at requested power immediately.</param>
        /// <param name="EVSESleep">The optional indication whether the EVSE must turn off power electronics/modules associated with this transaction. Default value when absent is false.</param>
        /// <param name="OperationMode">The optional V2X operation mode that should be used during this time interval. When absent it defaults to "charging only".</param>
        /// <param name="V2XBaseline">The optional power baseline value that is used on top of all values of the V2X Frequency-Watt and V2X Signal-Watt curve.</param>
        /// <param name="V2XFreqWattCurve">The optional power frequency curve used, but not required, when operationMode = LocalFrequency.</param>
        /// <param name="V2XSignalWattCurve">An optional power frequency curve used, but not required, when operationMode = LocalFrequency.</param>
        /// 
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public ChargingSchedulePeriod(TimeSpan                          StartPeriod,
                                      Byte?                             NumberOfPhases           = null,
                                      PhasesToUse?                      PhaseToUse               = null,

                                      ChargingRateValue?                Limit                    = null,
                                      ChargingRateValue?                Limit_L2                 = null,
                                      ChargingRateValue?                Limit_L3                 = null,

                                      ChargingRateValue?                DischargeLimit           = null,
                                      ChargingRateValue?                DischargeLimit_L2        = null,
                                      ChargingRateValue?                DischargeLimit_L3        = null,

                                      ChargingRateValue?                Setpoint                 = null,
                                      ChargingRateValue?                Setpoint_L2              = null,
                                      ChargingRateValue?                Setpoint_L3              = null,

                                      ChargingRateValue?                SetpointReactive         = null,
                                      ChargingRateValue?                SetpointReactive_L2      = null,
                                      ChargingRateValue?                SetpointReactive_L3      = null,

                                      Boolean?                          PreconditioningRequest   = null,
                                      Boolean?                          EVSESleep                = null,
                                      OperationMode?                    OperationMode            = null,
                                      Watt?                             V2XBaseline              = null,
                                      IEnumerable<V2XFreqWattEntry>?    V2XFreqWattCurve         = null,
                                      IEnumerable<V2XSignalWattEntry>?  V2XSignalWattCurve       = null,

                                      CustomData?                       CustomData               = null)

            : base(CustomData)

        {

            this.StartPeriod             = StartPeriod;
            this.NumberOfPhases          = NumberOfPhases;
            this.PhaseToUse              = PhaseToUse;

            this.Limit                   = Limit;
            this.Limit_L2                = Limit_L2;
            this.Limit_L3                = Limit_L3;

            this.DischargeLimit          = DischargeLimit;
            this.DischargeLimit_L2       = DischargeLimit_L2;
            this.DischargeLimit_L3       = DischargeLimit_L3;

            this.Setpoint                = Setpoint;
            this.Setpoint_L2             = Setpoint_L2;
            this.Setpoint_L3             = Setpoint_L3;

            this.SetpointReactive        = SetpointReactive;
            this.SetpointReactive_L2     = SetpointReactive_L2;
            this.SetpointReactive_L3     = SetpointReactive_L3;

            this.PreconditioningRequest  = PreconditioningRequest;
            this.EVSESleep               = EVSESleep;
            this.OperationMode           = OperationMode;
            this.V2XBaseline             = V2XBaseline;
            this.V2XFreqWattCurve        = V2XFreqWattCurve?.  Distinct() ?? [];
            this.V2XSignalWattCurve      = V2XSignalWattCurve?.Distinct() ?? [];

            unchecked
            {

                hashCode = this.StartPeriod.            GetHashCode()       * 79 ^
                          (this.NumberOfPhases?.        GetHashCode() ?? 0) * 73 ^
                          (this.PhaseToUse?.            GetHashCode() ?? 0) * 71 ^

                          (this.Limit?.                 GetHashCode() ?? 0) * 67 ^
                          (this.Limit_L2?.              GetHashCode() ?? 0) * 61 ^
                          (this.Limit_L3?.              GetHashCode() ?? 0) * 59 ^

                          (this.DischargeLimit?.        GetHashCode() ?? 0) * 53 ^
                          (this.DischargeLimit_L2?.     GetHashCode() ?? 0) * 47 ^
                          (this.DischargeLimit_L3?.     GetHashCode() ?? 0) * 43 ^

                          (this.Setpoint?.              GetHashCode() ?? 0) * 41 ^
                          (this.Setpoint_L2?.           GetHashCode() ?? 0) * 37 ^
                          (this.Setpoint_L3?.           GetHashCode() ?? 0) * 31 ^

                          (this.SetpointReactive?.      GetHashCode() ?? 0) * 29 ^
                          (this.SetpointReactive_L2?.   GetHashCode() ?? 0) * 23 ^
                          (this.SetpointReactive_L3?.   GetHashCode() ?? 0) * 19 ^

                          (this.PreconditioningRequest?.GetHashCode() ?? 0) * 17 ^
                          (this.EVSESleep?.             GetHashCode() ?? 0) * 13 ^
                          (this.OperationMode?.         GetHashCode() ?? 0) * 11 ^
                          (this.V2XBaseline?.           GetHashCode() ?? 0) *  7 ^
                           this.V2XFreqWattCurve.       CalcHashCode()      *  5 ^
                           this.V2XSignalWattCurve.     CalcHashCode()      *  3 ^

                           base.                        GetHashCode();

            }

        }

        #endregion


        #region Documentation

        // {
        //     "description": "Charging schedule period structure defines a time period in a charging schedule. It is used in: CompositeScheduleType and in ChargingScheduleType. When used in a NotifyEVChargingScheduleRequest only _startPeriod_, _limit_, _limit_L2_, _limit_L3_ are relevant.",
        //     "javaType": "ChargingSchedulePeriod",
        //     "type": "object",
        //     "additionalProperties": false,
        //     "properties": {
        //         "startPeriod": {
        //             "description": "Start of the period, in seconds from the start of schedule. The value of StartPeriod also defines the stop time of the previous period.",
        //             "type": "integer"
        //         },
        //         "limit": {
        //             "description": "Optional only when not required by the _operationMode_, as in CentralSetpoint, ExternalSetpoint, ExternalLimits, LocalFrequency,  LocalLoadBalancing. +\r\nCharging rate limit during the schedule period, in the applicable _chargingRateUnit_. \r\nThis SHOULD be a non-negative value; a negative value is only supported for backwards compatibility with older systems that use a negative value to specify a discharging limit.\r\nWhen using _chargingRateUnit_ = `W`, this field represents the sum of the power of all phases, unless values are provided for L2 and L3, in which case this field represents phase L1.",
        //             "type": "number"
        //         },
        //         "limit_L2": {
        //             "description": "Charging rate limit on phase L2  in the applicable _chargingRateUnit_. ",
        //             "type": "number"
        //         },
        //         "limit_L3": {
        //             "description": "Charging rate limit on phase L3  in the applicable _chargingRateUnit_. ",
        //             "type": "number"
        //         },
        //         "numberPhases": {
        //             "description": "The number of phases that can be used for charging. +\r\nFor a DC EVSE this field should be omitted. +\r\nFor an AC EVSE a default value of _numberPhases_ = 3 will be assumed if the field is absent.",
        //             "type": "integer",
        //             "minimum": 0.0,
        //             "maximum": 3.0
        //         },
        //         "phaseToUse": {
        //             "description": "Values: 1..3, Used if numberPhases=1 and if the EVSE is capable of switching the phase connected to the EV, i.e. ACPhaseSwitchingSupported is defined and true. It\u2019s not allowed unless both conditions above are true. If both conditions are true, and phaseToUse is omitted, the Charging Station / EVSE will make the selection on its own.",
        //             "type": "integer",
        //             "minimum": 0.0,
        //             "maximum": 3.0
        //         },
        //         "dischargeLimit": {
        //             "description": "Limit in _chargingRateUnit_ that the EV is allowed to discharge with. Note, these are negative values in order to be consistent with _setpoint_, which can be positive and negative.  +\r\nFor AC this field represents the sum of all phases, unless values are provided for L2 and L3, in which case this field represents phase L1.",
        //             "type": "number",
        //             "maximum": 0.0
        //         },
        //         "dischargeLimit_L2": {
        //             "description": "Limit in _chargingRateUnit_ on phase L2 that the EV is allowed to discharge with. ",
        //             "type": "number",
        //             "maximum": 0.0
        //         },
        //         "dischargeLimit_L3": {
        //             "description": "Limit in _chargingRateUnit_ on phase L3 that the EV is allowed to discharge with. ",
        //             "type": "number",
        //             "maximum": 0.0
        //         },
        //         "setpoint": {
        //             "description": "Setpoint in _chargingRateUnit_ that the EV should follow as close as possible. Use negative values for discharging. +\r\nWhen a limit and/or _dischargeLimit_ are given the overshoot when following _setpoint_ must remain within these values.\r\nThis field represents the sum of all phases, unless values are provided for L2 and L3, in which case this field represents phase L1.",
        //             "type": "number"
        //         },
        //         "setpoint_L2": {
        //             "description": "Setpoint in _chargingRateUnit_ that the EV should follow on phase L2 as close as possible.",
        //             "type": "number"
        //         },
        //         "setpoint_L3": {
        //             "description": "Setpoint in _chargingRateUnit_ that the EV should follow on phase L3 as close as possible. ",
        //             "type": "number"
        //         },
        //         "setpointReactive": {
        //             "description": "Setpoint for reactive power (or current) in _chargingRateUnit_ that the EV should follow as closely as possible. Positive values for inductive, negative for capacitive reactive power or current.  +\r\nThis field represents the sum of all phases, unless values are provided for L2 and L3, in which case this field represents phase L1.",
        //             "type": "number"
        //         },
        //         "setpointReactive_L2": {
        //             "description": "Setpoint for reactive power (or current) in _chargingRateUnit_ that the EV should follow on phase L2 as closely as possible. ",
        //             "type": "number"
        //         },
        //         "setpointReactive_L3": {
        //             "description": "Setpoint for reactive power (or current) in _chargingRateUnit_ that the EV should follow on phase L3 as closely as possible. ",
        //             "type": "number"
        //         },
        //         "preconditioningRequest": {
        //             "description": "If  true, the EV should attempt to keep the BMS preconditioned for this time interval.",
        //             "type": "boolean"
        //         },
        //         "evseSleep": {
        //             "description": "If true, the EVSE must turn off power electronics/modules associated with this transaction. Default value when absent is false.",
        //             "type": "boolean"
        //         },
        //         "v2xBaseline": {
        //             "description": "Power value that, when present, is used as a baseline on top of which values from _v2xFreqWattCurve_ and _v2xSignalWattCurve_ are added.",
        //             "type": "number"
        //         },
        //         "operationMode": {
        //             "$ref": "#/definitions/OperationModeEnumType"
        //         },
        //         "v2xFreqWattCurve": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/V2XFreqWattPointType"
        //             },
        //             "minItems": 1,
        //             "maxItems": 20
        //         },
        //         "v2xSignalWattCurve": {
        //             "type": "array",
        //             "additionalItems": false,
        //             "items": {
        //                 "$ref": "#/definitions/V2XSignalWattPointType"
        //             },
        //             "minItems": 1,
        //             "maxItems": 20
        //         },
        //         "customData": {
        //             "$ref": "#/definitions/CustomDataType"
        //         }
        //     },
        //     "required": [
        //         "startPeriod"
        //     ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomChargingSchedulePeriodParser = null)

        /// <summary>
        /// Parse the given JSON representation of a charging schedule period.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomChargingSchedulePeriodParser">A delegate to parse custom CustomChargingSchedulePeriod JSON objects.</param>
        public static ChargingSchedulePeriod Parse(JObject                                               JSON,
                                                   CustomJObjectParserDelegate<ChargingSchedulePeriod>?  CustomChargingSchedulePeriodParser   = null)
        {

            if (TryParse(JSON,
                         out var chargingSchedulePeriod,
                         out var errorResponse,
                         CustomChargingSchedulePeriodParser))
            {
                return chargingSchedulePeriod;
            }

            throw new ArgumentException("The given JSON representation of a charging schedule period is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out ChargingSchedulePeriod, out ErrorResponse, CustomChargingSchedulePeriodParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a charging schedule period.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ChargingSchedulePeriod">The parsed connector type.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                           JSON,
                                       [NotNullWhen(true)]  out ChargingSchedulePeriod?  ChargingSchedulePeriod,
                                       [NotNullWhen(false)] out String?                  ErrorResponse)

            => TryParse(JSON,
                        out ChargingSchedulePeriod,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a charging schedule period.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="ChargingSchedulePeriod">The parsed connector type.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingSchedulePeriodParser">A delegate to parse custom CustomChargingSchedulePeriod JSON objects.</param>
        public static Boolean TryParse(JObject                                               JSON,
                                       [NotNullWhen(true)]  out ChargingSchedulePeriod?      ChargingSchedulePeriod,
                                       [NotNullWhen(false)] out String?                      ErrorResponse,
                                       CustomJObjectParserDelegate<ChargingSchedulePeriod>?  CustomChargingSchedulePeriodParser)
        {

            try
            {

                ChargingSchedulePeriod = default;

                #region StartPeriod               [mandatory]

                if (!JSON.ParseMandatory("startPeriod",
                                         "start period",
                                         out TimeSpan StartPeriod,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region NumberPhases              [optional]

                if (JSON.ParseOptional("numberPhases",
                                       "number of phases",
                                       out Byte? NumberPhases,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                       return false;
                }

                #endregion

                #region PhaseToUse                [optional]

                // A number from 1 to 3, as ToJSON() writes it.
                if (JSON.ParseOptional("phaseToUse",
                                       "electrical phase to use",
                                       out Byte? phaseToUseNumber,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                var PhaseToUse = phaseToUseNumber.HasValue
                                     ? PhasesToUseExtensions.TryParse(phaseToUseNumber.Value)
                                     : null;

                if (phaseToUseNumber.HasValue && !PhaseToUse.HasValue)
                {
                    ErrorResponse = "The given electrical phase to use '" + phaseToUseNumber.Value + "' is not valid!";
                    return false;
                }

                #endregion


                #region Limit                     [optional]

                if (JSON.ParseOptional("limit",
                                       "charging rate limit",
                                       out ChargingRateValue? Limit,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Limit_L2                  [optional]

                if (JSON.ParseOptional("limit_L2",
                                       "charging rate limit on phase L2",
                                       out ChargingRateValue? Limit_L2,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Limit_L3                  [optional]

                if (JSON.ParseOptional("limit_L3",
                                       "charging rate limit on phase L3",
                                       out ChargingRateValue? Limit_L3,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region DischargeLimit            [optional]

                if (JSON.ParseOptional("dischargeLimit",
                                       "discharging rate limit",
                                       out ChargingRateValue? DischargeLimit,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region DischargeLimit_L2         [optional]

                if (JSON.ParseOptional("dischargeLimit_L2",
                                       "discharging rate limit on phase L2",
                                       out ChargingRateValue? DischargeLimit_L2,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region DischargeLimit_L3         [optional]

                if (JSON.ParseOptional("dischargeLimit_L3",
                                       "discharging rate limit on phase L3",
                                       out ChargingRateValue? DischargeLimit_L3,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region Setpoint                  [optional]

                if (JSON.ParseOptional("setpoint",
                                       "charging rate setpoint",
                                       out ChargingRateValue? Setpoint,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Setpoint_L2               [optional]

                if (JSON.ParseOptional("setpoint_L2",
                                       "charging rate setpoint on phase L2",
                                       out ChargingRateValue? Setpoint_L2,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region Setpoint_L3               [optional]

                if (JSON.ParseOptional("setpoint_L3",
                                       "charging rate setpoint on phase L3",
                                       out ChargingRateValue? Setpoint_L3,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region SetpointReactive          [optional]

                if (JSON.ParseOptional("setpointReactive",
                                       "charging rate setpoint reactive",
                                       out ChargingRateValue? SetpointReactive,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region SetpointReactive_L2       [optional]

                if (JSON.ParseOptional("setpointReactive_L2",
                                       "charging rate setpoint reactive on phase L2",
                                       out ChargingRateValue? SetpointReactive_L2,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region SetpointReactive_L3       [optional]

                if (JSON.ParseOptional("setpointReactive_L3",
                                       "charging rate setpoint reactive on phase L3",
                                       out ChargingRateValue? SetpointReactive_L3,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region PreconditioningRequest    [optional]

                if (JSON.ParseOptional("preconditioningRequest",
                                       "preconditioning request",
                                       out Boolean? PreconditioningRequest,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region EVSESleep                 [optional]

                if (JSON.ParseOptional("evseSleep",
                                       "EVSE sleep",
                                       out Boolean? EVSESleep,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region OperationMode             [optional]

                if (JSON.ParseOptional("operationMode",
                                       "V2X operation mode",
                                       OCPPv2_1.OperationMode.TryParse,
                                       out OperationMode? OperationMode,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region V2XBaseline               [optional]

                if (JSON.ParseOptional("v2xBaseline",
                                       "V2X baseline",
                                       out Watt? V2XBaseline,
                                       out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region V2XFreqWattCurve          [optional]

                if (JSON.ParseOptionalJSON("v2xFreqWattCurve",
                                           "V2X Frequency-Watt curve",
                                           V2XFreqWattEntry.TryParse,
                                           out IEnumerable<V2XFreqWattEntry> V2XFreqWattCurve,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion

                #region V2XSignalWattCurve        [optional]

                if (JSON.ParseOptionalJSON("v2xSignalWattCurve",
                                           "V2X Signal-Watt curve",
                                           V2XSignalWattEntry.TryParse,
                                           out IEnumerable<V2XSignalWattEntry> V2XSignalWattCurve,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;
                }

                #endregion


                #region CustomData                [optional]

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


                ChargingSchedulePeriod = new ChargingSchedulePeriod(

                                             StartPeriod,
                                             NumberPhases,
                                             PhaseToUse,

                                             Limit,
                                             Limit_L2,
                                             Limit_L3,

                                             DischargeLimit,
                                             DischargeLimit_L2,
                                             DischargeLimit_L3,

                                             Setpoint,
                                             Setpoint_L2,
                                             Setpoint_L3,

                                             SetpointReactive,
                                             SetpointReactive_L2,
                                             SetpointReactive_L3,

                                             PreconditioningRequest,
                                             EVSESleep,
                                             OperationMode,
                                             V2XBaseline,
                                             V2XFreqWattCurve,
                                             V2XSignalWattCurve,

                                             CustomData

                                         );

                if (CustomChargingSchedulePeriodParser is not null)
                    ChargingSchedulePeriod = CustomChargingSchedulePeriodParser(JSON,
                                                                                ChargingSchedulePeriod);

                return true;

            }
            catch (Exception e)
            {
                ChargingSchedulePeriod  = default;
                ErrorResponse           = "The given JSON representation of a charging schedule period is invalid: " + e.Message;
                return false;

            }

        }

        #endregion

        #region ToJSON(CustomChargingSchedulePeriodSerializer = null, CustomV2XFreqWattEntrySerializer = null, ...)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomChargingSchedulePeriodSerializer">A delegate to serialize custom charging schedule periods.</param>
        /// <param name="CustomV2XFreqWattEntrySerializer">A delegate to serialize custom V2X Frequency-Watt entrys.</param>
        /// <param name="CustomV2XSignalWattEntrySerializer">A delegate to serialize custom V2X Signal-Watt entrys.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<ChargingSchedulePeriod>?  CustomChargingSchedulePeriodSerializer   = null,
                              CustomJObjectSerializerDelegate<V2XFreqWattEntry>?        CustomV2XFreqWattEntrySerializer         = null,
                              CustomJObjectSerializerDelegate<V2XSignalWattEntry>?      CustomV2XSignalWattEntrySerializer       = null,
                              CustomJObjectSerializerDelegate<CustomData>?              CustomCustomDataSerializer               = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("startPeriod",              (UInt32) Math.Round(StartPeriod.TotalSeconds, 0)),

                           NumberOfPhases.        HasValue
                               ? new JProperty("numberPhases",             NumberOfPhases)
                               : null,

                           PhaseToUse.            HasValue
                               ? new JProperty("phaseToUse",               PhaseToUse.            Value.AsNumber())
                               : null,


                           Limit.                 HasValue
                               ? new JProperty("limit",                    Limit.                 Value.Value)
                               : null,

                           Limit_L2.              HasValue
                               ? new JProperty("limit_L2",                 Limit_L2.              Value.Value)
                               : null,

                           Limit_L3.              HasValue
                               ? new JProperty("limit_L3",                 Limit_L3.              Value.Value)
                               : null,


                           DischargeLimit.        HasValue
                               ? new JProperty("dischargeLimit",           DischargeLimit.        Value.Value)
                               : null,

                           DischargeLimit_L2.     HasValue
                               ? new JProperty("dischargeLimit_L2",        DischargeLimit_L2.     Value.Value)
                               : null,

                           DischargeLimit_L3.     HasValue
                               ? new JProperty("dischargeLimit_L3",        DischargeLimit_L3.     Value.Value)
                               : null,


                           Setpoint.              HasValue
                               ? new JProperty("setpoint",                 Setpoint.              Value.Value)
                               : null,

                           Setpoint_L2.           HasValue
                               ? new JProperty("setpoint_L2",              Setpoint_L2.           Value.Value)
                               : null,

                           Setpoint_L3.           HasValue
                               ? new JProperty("setpoint_L3",              Setpoint_L3.           Value.Value)
                               : null,


                           SetpointReactive.      HasValue
                               ? new JProperty("setpointReactive",         SetpointReactive.      Value.Value)
                               : null,

                           SetpointReactive_L2.   HasValue
                               ? new JProperty("setpointReactive_L2",      SetpointReactive_L2.   Value.Value)
                               : null,

                           SetpointReactive_L3.   HasValue
                               ? new JProperty("setpointReactive_L3",      SetpointReactive_L3.   Value.Value)
                               : null,


                           PreconditioningRequest.HasValue
                               ? new JProperty("preconditioningRequest",   PreconditioningRequest.Value)
                               : null,

                           EVSESleep.             HasValue
                               ? new JProperty("evseSleep",                EVSESleep.             Value)
                               : null,

                           OperationMode.         HasValue
                               ? new JProperty("operationMode",            OperationMode.         Value.ToString())
                               : null,

                           V2XBaseline.           HasValue
                               ? new JProperty("v2xBaseline",              V2XBaseline.           Value.Value)
                               : null,

                           V2XFreqWattCurve.      Any()
                               ? new JProperty("v2xFreqWattCurve",         new JArray(V2XFreqWattCurve.  Select(v2xFreqWattEntry   => v2xFreqWattEntry.  ToJSON(CustomV2XFreqWattEntrySerializer,
                                                                                                                                                                CustomCustomDataSerializer))))
                               : null,

                           V2XSignalWattCurve.    Any()
                               ? new JProperty("v2xSignalWattCurve",       new JArray(V2XSignalWattCurve.Select(v2xSignalWattEntry => v2xSignalWattEntry.ToJSON(CustomV2XSignalWattEntrySerializer,
                                                                                                                                                                CustomCustomDataSerializer))))
                               : null,


                           CustomData is not null
                               ? new JProperty("customData",               CustomData.                  ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomChargingSchedulePeriodSerializer is not null
                       ? CustomChargingSchedulePeriodSerializer(this, json)
                       : json;

        }

        #endregion

        #region WithUnit(ChargingRateUnit)

        /// <summary>
        /// This period with its limits and setpoints in the given unit: they are
        /// written as plain numbers, in the chargingRateUnit of their schedule.
        /// </summary>
        /// <param name="ChargingRateUnit">The chargingRateUnit of the schedule (Watt or Ampere).</param>
        public ChargingSchedulePeriod WithUnit(ChargingRateUnits ChargingRateUnit)

            => new (
                   StartPeriod,
                   NumberOfPhases,
                   PhaseToUse,

                   Limit?.              WithUnit(ChargingRateUnit),
                   Limit_L2?.           WithUnit(ChargingRateUnit),
                   Limit_L3?.           WithUnit(ChargingRateUnit),

                   DischargeLimit?.     WithUnit(ChargingRateUnit),
                   DischargeLimit_L2?.  WithUnit(ChargingRateUnit),
                   DischargeLimit_L3?.  WithUnit(ChargingRateUnit),

                   Setpoint?.           WithUnit(ChargingRateUnit),
                   Setpoint_L2?.        WithUnit(ChargingRateUnit),
                   Setpoint_L3?.        WithUnit(ChargingRateUnit),

                   SetpointReactive?.   WithUnit(ChargingRateUnit),
                   SetpointReactive_L2?.WithUnit(ChargingRateUnit),
                   SetpointReactive_L3?.WithUnit(ChargingRateUnit),

                   PreconditioningRequest,
                   EVSESleep,
                   OperationMode,
                   V2XBaseline,
                   V2XFreqWattCurve,
                   V2XSignalWattCurve,

                   CustomData
               );

        #endregion


        #region (static) TryParseCBOR(CBOR, out ChargingSchedulePeriod, out ErrorResponse, CustomChargingSchedulePeriodParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a charging schedule period.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ChargingSchedulePeriod">The charging schedule period.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out ChargingSchedulePeriod?  ChargingSchedulePeriod,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out ChargingSchedulePeriod,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a charging schedule period.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="ChargingSchedulePeriod">The charging schedule period.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomChargingSchedulePeriodParser">An optional delegate to read custom charging schedule periods.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out ChargingSchedulePeriod?           ChargingSchedulePeriod,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<ChargingSchedulePeriod>?  CustomChargingSchedulePeriodParser)
        {

            try
            {

                ChargingSchedulePeriod = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a charging schedule period is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryValue("startPeriod",
                                              "start period",
                                              OCPPCBORExtensions.TryParseDuration,
                                              out TimeSpan StartPeriod,
                                              out ErrorResponse))
                {
                    return false;
                }

                Byte? NumberOfPhases = null;

                if (CBOR.ParseOptionalUInt64("numberPhases",
                                             "number of phases",
                                             out var numberOfPhases,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (numberOfPhases is not UInt64 phases || phases > 3)
                    {
                        ErrorResponse = $"Invalid number of phases '{numberOfPhases}'!";
                        return false;
                    }

                    NumberOfPhases = (Byte) phases;

                }
                else if (ErrorResponse is not null)
                    return false;

                PhasesToUse? PhaseToUse = null;

                if (CBOR.ParseOptionalUInt64("phaseToUse",
                                             "electrical phase to use",
                                             out var phaseToUseNumber,
                                             out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (phaseToUseNumber is not UInt64 phaseNumber || phaseNumber > Byte.MaxValue ||
                        !PhasesToUseExtensions.TryParse((Byte) phaseNumber, out var phaseToUse))
                    {
                        ErrorResponse = $"Invalid electrical phase to use '{phaseToUseNumber}'!";
                        return false;
                    }

                    PhaseToUse = phaseToUse;

                }
                else if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("limit",
                                        "limit",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? Limit,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("limit_L2",
                                        "limit_L2",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? Limit_L2,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("limit_L3",
                                        "limit_L3",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? Limit_L3,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("dischargeLimit",
                                        "dischargeLimit",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? DischargeLimit,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("dischargeLimit_L2",
                                        "dischargeLimit_L2",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? DischargeLimit_L2,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("dischargeLimit_L3",
                                        "dischargeLimit_L3",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? DischargeLimit_L3,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("setpoint",
                                        "setpoint",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? Setpoint,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("setpoint_L2",
                                        "setpoint_L2",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? Setpoint_L2,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("setpoint_L3",
                                        "setpoint_L3",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? Setpoint_L3,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("setpointReactive",
                                        "setpointReactive",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? SetpointReactive,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("setpointReactive_L2",
                                        "setpointReactive_L2",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? SetpointReactive_L2,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("setpointReactive_L3",
                                        "setpointReactive_L3",
                                        ChargingRateValue.TryParseCBOR,
                                        out ChargingRateValue? SetpointReactive_L3,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalBoolean("preconditioningRequest",
                                          "preconditioning request",
                                          out var PreconditioningRequest,
                                          out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalBoolean("evseSleep",
                                          "EVSE sleep",
                                          out var EVSESleep,
                                          out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                OperationMode? OperationMode = null;

                if (CBOR.ParseOptionalText("operationMode",
                                           "V2X operation mode",
                                           out var operationModeText,
                                           out ErrorResponse))
                {
                    if (ErrorResponse is not null)
                        return false;


                    if (!OCPPv2_1.OperationMode.TryParse(operationModeText!, out var operationMode))
                    {
                        ErrorResponse = $"Invalid V2X operation mode '{operationModeText}'!";
                        return false;
                    }

                    OperationMode = operationMode;

                }
                else if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalValue("v2xBaseline",
                                        "V2X baseline",
                                        OCPPCBORExtensions.TryParseWatt,
                                        out Watt? V2XBaseline,
                                        out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<V2XFreqWattEntry>("v2xFreqWattCurve",
                                                         "V2X frequency-watt curve",
                                                         OCPPv2_1.V2XFreqWattEntry.TryParseCBOR,
                                                         out var V2XFreqWattCurve,
                                                         out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                CBOR.ParseOptionalList<V2XSignalWattEntry>("v2xSignalWattCurve",
                                                           "V2X signal-watt curve",
                                                           OCPPv2_1.V2XSignalWattEntry.TryParseCBOR,
                                                           out var V2XSignalWattCurve,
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


                ChargingSchedulePeriod = new ChargingSchedulePeriod(
                                             StartPeriod,
                                             NumberOfPhases,
                                             PhaseToUse,
                                             Limit,
                                             Limit_L2,
                                             Limit_L3,
                                             DischargeLimit,
                                             DischargeLimit_L2,
                                             DischargeLimit_L3,
                                             Setpoint,
                                             Setpoint_L2,
                                             Setpoint_L3,
                                             SetpointReactive,
                                             SetpointReactive_L2,
                                             SetpointReactive_L3,
                                             PreconditioningRequest,
                                             EVSESleep,
                                             OperationMode,
                                             V2XBaseline,
                                             V2XFreqWattCurve,
                                             V2XSignalWattCurve,
                                             CustomData
                                         );

                if (CustomChargingSchedulePeriodParser is not null)
                    ChargingSchedulePeriod = CustomChargingSchedulePeriodParser(CBOR,
                                                        ChargingSchedulePeriod);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                ChargingSchedulePeriod  = default;
                ErrorResponse  = "The given CBOR representation of a charging schedule period is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<ChargingSchedulePeriod>.TryParse(CBOR, out ChargingSchedulePeriod, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a charging schedule period - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<ChargingSchedulePeriod>.TryParse(CBORValue                         CBOR,
                                                                        out ChargingSchedulePeriod                  Value,
                                                                        [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomChargingSchedulePeriodSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this charging schedule period: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomChargingSchedulePeriodSerializer">A delegate to serialize custom charging schedule periods.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<ChargingSchedulePeriod>? CustomChargingSchedulePeriodSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("startPeriod",             StartPeriod.ToCBOR()),
                           ("numberPhases",            OCPPCBORExtensions.UInt(NumberOfPhases)),
                           ("phaseToUse",              OCPPCBORExtensions.UInt(PhaseToUse?.AsNumber())),
                           ("limit",                   Limit?.ToCBOR()),
                           ("limit_L2",                Limit_L2?.ToCBOR()),
                           ("limit_L3",                Limit_L3?.ToCBOR()),
                           ("dischargeLimit",          DischargeLimit?.ToCBOR()),
                           ("dischargeLimit_L2",       DischargeLimit_L2?.ToCBOR()),
                           ("dischargeLimit_L3",       DischargeLimit_L3?.ToCBOR()),
                           ("setpoint",                Setpoint?.ToCBOR()),
                           ("setpoint_L2",             Setpoint_L2?.ToCBOR()),
                           ("setpoint_L3",             Setpoint_L3?.ToCBOR()),
                           ("setpointReactive",        SetpointReactive?.ToCBOR()),
                           ("setpointReactive_L2",     SetpointReactive_L2?.ToCBOR()),
                           ("setpointReactive_L3",     SetpointReactive_L3?.ToCBOR()),
                           ("preconditioningRequest",  OCPPCBORExtensions.Flag(PreconditioningRequest)),
                           ("evseSleep",               OCPPCBORExtensions.Flag(EVSESleep)),
                           ("operationMode",           OCPPCBORExtensions.Text(OperationMode?.ToString())),
                           ("v2xBaseline",             V2XBaseline?.ToCBOR()),
                           ("v2xFreqWattCurve",        OCPPCBORExtensions.Array(V2XFreqWattCurve,   v2xFreqWattEntry   => v2xFreqWattEntry.  ToCBOR())),
                           ("v2xSignalWattCurve",      OCPPCBORExtensions.Array(V2XSignalWattCurve, v2xSignalWattEntry => v2xSignalWattEntry.ToCBOR())),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomChargingSchedulePeriodSerializer is not null
                       ? CustomChargingSchedulePeriodSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (ChargingSchedulePeriod1, ChargingSchedulePeriod2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ChargingSchedulePeriod1">A charging schedule period.</param>
        /// <param name="ChargingSchedulePeriod2">Another charging schedule period.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (ChargingSchedulePeriod ChargingSchedulePeriod1,
                                           ChargingSchedulePeriod ChargingSchedulePeriod2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(ChargingSchedulePeriod1, ChargingSchedulePeriod2))
                return true;

            // If one is null, but not both, return false.
            if (ChargingSchedulePeriod1 is null || ChargingSchedulePeriod2 is null)
                return false;

            return ChargingSchedulePeriod1.Equals(ChargingSchedulePeriod2);

        }

        #endregion

        #region Operator != (ChargingSchedulePeriod1, ChargingSchedulePeriod2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="ChargingSchedulePeriod1">A charging schedule period.</param>
        /// <param name="ChargingSchedulePeriod2">Another charging schedule period.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (ChargingSchedulePeriod ChargingSchedulePeriod1,
                                           ChargingSchedulePeriod ChargingSchedulePeriod2)

            => !(ChargingSchedulePeriod1 == ChargingSchedulePeriod2);

        #endregion

        #endregion

        #region IEquatable<ChargingSchedulePeriod> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two charging schedule periods for equality..
        /// </summary>
        /// <param name="Object">A charging schedule period to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is ChargingSchedulePeriod chargingSchedulePeriod &&
                   Equals(chargingSchedulePeriod);

        #endregion

        #region Equals(ChargingSchedulePeriod)

        /// <summary>
        /// Compares two charging schedule periods for equality.
        /// </summary>
        /// <param name="ChargingSchedulePeriod">A charging schedule period to compare with.</param>
        public Boolean Equals(ChargingSchedulePeriod? ChargingSchedulePeriod)

            => ChargingSchedulePeriod is not null &&

               StartPeriod.Equals(ChargingSchedulePeriod.StartPeriod) &&

            ((!NumberOfPhases.         HasValue && !ChargingSchedulePeriod.NumberOfPhases.        HasValue) ||
              (NumberOfPhases.         HasValue &&  ChargingSchedulePeriod.NumberOfPhases.        HasValue &&
               NumberOfPhases.         Value.Equals(ChargingSchedulePeriod.NumberOfPhases.        Value))) &&

            ((!PhaseToUse.             HasValue && !ChargingSchedulePeriod.PhaseToUse.            HasValue) ||
              (PhaseToUse.             HasValue &&  ChargingSchedulePeriod.PhaseToUse.            HasValue &&
               PhaseToUse.             Value.Equals(ChargingSchedulePeriod.PhaseToUse.            Value))) &&


             ((!Limit.                 HasValue && !ChargingSchedulePeriod.Limit.                 HasValue) ||
                Limit.                 HasValue &&  ChargingSchedulePeriod.Limit.                 HasValue &&
                Limit.                 Value.Equals(ChargingSchedulePeriod.Limit.                 Value))  &&

             ((!Limit_L2.              HasValue && !ChargingSchedulePeriod.Limit_L2.              HasValue) ||
                Limit_L2.              HasValue &&  ChargingSchedulePeriod.Limit_L2.              HasValue &&
                Limit_L2.              Value.Equals(ChargingSchedulePeriod.Limit_L2.              Value))  &&

             ((!Limit_L3.              HasValue && !ChargingSchedulePeriod.Limit_L3.              HasValue) ||
                Limit_L3.              HasValue &&  ChargingSchedulePeriod.Limit_L3.              HasValue &&
                Limit_L3.              Value.Equals(ChargingSchedulePeriod.Limit_L3.              Value))  &&


             ((!DischargeLimit.        HasValue && !ChargingSchedulePeriod.DischargeLimit.        HasValue) ||
                DischargeLimit.        HasValue &&  ChargingSchedulePeriod.DischargeLimit.        HasValue &&
                DischargeLimit.        Value.Equals(ChargingSchedulePeriod.DischargeLimit.        Value))  &&

             ((!DischargeLimit_L2.     HasValue && !ChargingSchedulePeriod.DischargeLimit_L2.     HasValue) ||
                DischargeLimit_L2.     HasValue &&  ChargingSchedulePeriod.DischargeLimit_L2.     HasValue &&
                DischargeLimit_L2.     Value.Equals(ChargingSchedulePeriod.DischargeLimit_L2.     Value))  &&

             ((!DischargeLimit_L3.     HasValue && !ChargingSchedulePeriod.DischargeLimit_L3.     HasValue) ||
                DischargeLimit_L3.     HasValue &&  ChargingSchedulePeriod.DischargeLimit_L3.     HasValue &&
                DischargeLimit_L3.     Value.Equals(ChargingSchedulePeriod.DischargeLimit_L3.     Value))  &&


             ((!Setpoint.              HasValue && !ChargingSchedulePeriod.Setpoint.              HasValue) ||
                Setpoint.              HasValue &&  ChargingSchedulePeriod.Setpoint.              HasValue &&
                Setpoint.              Value.Equals(ChargingSchedulePeriod.Setpoint.              Value))  &&

             ((!Setpoint_L2.           HasValue && !ChargingSchedulePeriod.Setpoint_L2.           HasValue) ||
                Setpoint_L2.           HasValue &&  ChargingSchedulePeriod.Setpoint_L2.           HasValue &&
                Setpoint_L2.           Value.Equals(ChargingSchedulePeriod.Setpoint_L2.           Value))  &&

             ((!Setpoint_L3.           HasValue && !ChargingSchedulePeriod.Setpoint_L3.           HasValue) ||
                Setpoint_L3.           HasValue &&  ChargingSchedulePeriod.Setpoint_L3.           HasValue &&
                Setpoint_L3.           Value.Equals(ChargingSchedulePeriod.Setpoint_L3.           Value))  &&


             ((!SetpointReactive.      HasValue && !ChargingSchedulePeriod.SetpointReactive.      HasValue) ||
                SetpointReactive.      HasValue &&  ChargingSchedulePeriod.SetpointReactive.      HasValue &&
                SetpointReactive.      Value.Equals(ChargingSchedulePeriod.SetpointReactive.      Value))  &&

             ((!SetpointReactive_L2.   HasValue && !ChargingSchedulePeriod.SetpointReactive_L2.   HasValue) ||
                SetpointReactive_L2.   HasValue &&  ChargingSchedulePeriod.SetpointReactive_L2.   HasValue &&
                SetpointReactive_L2.   Value.Equals(ChargingSchedulePeriod.SetpointReactive_L2.   Value))  &&

             ((!SetpointReactive_L3.   HasValue && !ChargingSchedulePeriod.SetpointReactive_L3.   HasValue) ||
                SetpointReactive_L3.   HasValue &&  ChargingSchedulePeriod.SetpointReactive_L3.   HasValue &&
                SetpointReactive_L3.   Value.Equals(ChargingSchedulePeriod.SetpointReactive_L3.   Value))  &&


             ((!PreconditioningRequest.HasValue && !ChargingSchedulePeriod.PreconditioningRequest.HasValue) ||
                PreconditioningRequest.HasValue &&  ChargingSchedulePeriod.PreconditioningRequest.HasValue &&
                PreconditioningRequest.Value.Equals(ChargingSchedulePeriod.PreconditioningRequest.Value))  &&

             ((!EVSESleep.             HasValue && !ChargingSchedulePeriod.EVSESleep.             HasValue) ||
                EVSESleep.             HasValue &&  ChargingSchedulePeriod.EVSESleep.             HasValue &&
                EVSESleep.             Value.Equals(ChargingSchedulePeriod.EVSESleep.             Value))  &&

             ((!OperationMode.         HasValue && !ChargingSchedulePeriod.OperationMode.         HasValue) ||
                OperationMode.         HasValue &&  ChargingSchedulePeriod.OperationMode.         HasValue &&
                OperationMode.         Value.Equals(ChargingSchedulePeriod.OperationMode.         Value))  &&

             ((!V2XBaseline.           HasValue && !ChargingSchedulePeriod.V2XBaseline.           HasValue) ||
                V2XBaseline.           HasValue &&  ChargingSchedulePeriod.V2XBaseline.           HasValue &&
                V2XBaseline.           Value.Equals(ChargingSchedulePeriod.V2XBaseline.           Value))  &&

               V2XFreqWattCurve.  Count().Equals(ChargingSchedulePeriod.V2XFreqWattCurve.  Count()) &&
               V2XFreqWattCurve.  All(v2xFreqWattEntry   => ChargingSchedulePeriod.V2XFreqWattCurve.  Contains(v2xFreqWattEntry))   &&

               V2XSignalWattCurve.Count().Equals(ChargingSchedulePeriod.V2XSignalWattCurve.Count()) &&
               V2XSignalWattCurve.All(v2xSignalWattEntry => ChargingSchedulePeriod.V2XSignalWattCurve.Contains(v2xSignalWattEntry)) &&


               base.       Equals(ChargingSchedulePeriod);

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

                   (Int32) StartPeriod.TotalSeconds,

                   NumberOfPhases.HasValue
                       ? $", {NumberOfPhases} phases"
                       : "",

                   PhaseToUse.HasValue
                       ? $", using phase: {PhaseToUse.Value.AsText()}"
                       : ""

               );

        #endregion

    }

}
