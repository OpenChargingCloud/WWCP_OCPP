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

using System.Globalization;
using System.Text.RegularExpressions;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;

using static cloud.charging.open.protocols.OCPPv2_1.VariableSetters;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// What a configuration slot says about how to connect to a CSMS.
    /// </summary>
    /// <param name="URL">The URL of the CSMS, without the identity of the charging station, or null where the slot is empty.</param>
    /// <param name="SecurityProfile">The security profile, or null where nothing was said about it.</param>
    /// <param name="Interface">The network interface.</param>
    /// <param name="Transport">The transport of OCPP.</param>
    /// <param name="Version">The version of OCPP, which is of no meaning here (part 2, 2.1.8).</param>
    /// <param name="MessageTimeout">How long to wait for the answer to a message.</param>
    /// <param name="Identity">The identity to use, or null for the one of the charging station.</param>
    /// <param name="BasicAuthPassword">The password to use, or null for the one of the charging station.</param>
    public sealed record NetworkConfigurationValues(String?            URL                 = null,
                                                    SecurityProfiles?  SecurityProfile     = null,
                                                    String             Interface           = "Any",
                                                    String             Transport           = "JSON",
                                                    String             Version             = "OCPP21",
                                                    UInt32             MessageTimeout      = 30,
                                                    String?            Identity            = null,
                                                    String?            BasicAuthPassword   = null)
    {

        /// <summary>
        /// The network configuration without its password, which nobody shall read in a log.
        /// </summary>
        public override String ToString()
            => $"'{URL}', security profile {SecurityProfile?.AsNumber()}";

    }


    /// <summary>
    /// The network connection profile of a configuration slot (part 2, 2.1.8).
    /// </summary>
    public sealed class NetworkConfiguration : ALogicalComponentConfig
    {

        #region Data

        private readonly Func<NetworkConfiguration, ValueSetterResponse?>                    mayBeSet;
        private readonly Func<SecurityProfiles, String?>                                     isADowngrade;

        private static readonly Regex     identifierString   = new (@"^[A-Za-z0-9*\-_=+|@.]{1,48}$", RegexOptions.CultureInvariant);

        private static readonly String[]  interfaces         = [ "Wired0", "Wired1", "Wired2", "Wired3", "Wireless0", "Wireless1", "Wireless2", "Wireless3", "Any" ];
        private static readonly String[]  versions           = [ "OCPP12", "OCPP15", "OCPP16", "OCPP20", "OCPP201", "OCPP21" ];

        /// <summary>
        /// How long a password may be at most.
        /// </summary>
        public  const Int32               MaxPasswordLength  = 64;

        #endregion

        #region Properties

        /// <summary>
        /// The configuration slot.
        /// </summary>
        public Int32                       Slot         { get; }

        /// <summary>
        /// What it says.
        /// </summary>
        public NetworkConfigurationValues  Values       { get; internal set; } = new ();

        /// <summary>
        /// Whether something was changed since the station connected with it.
        /// </summary>
        public Boolean                     IsChanged    { get; internal set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new, empty configuration slot.
        /// </summary>
        /// <param name="Slot">The configuration slot.</param>
        /// <param name="CurrentProfile">The security profile of the current connection.</param>
        /// <param name="MayBeSet">Why a variable of this slot can not be set now, or null.</param>
        /// <param name="IsADowngrade">Why a security profile is too low, or null.</param>
        internal NetworkConfiguration(Int32                                             Slot,
                                      Func<SecurityProfiles>                            CurrentProfile,
                                      Func<NetworkConfiguration, ValueSetterResponse?>  MayBeSet,
                                      Func<SecurityProfiles, String?>                   IsADowngrade)

            : base(nameof(NetworkConfiguration),
                   Slot.ToString(CultureInfo.InvariantCulture),
                   I18NString.Create("The network connection profile of a configuration slot."),
                   null)

        {

            this.Slot          = Slot;
            this.mayBeSet      = MayBeSet;
            this.isADowngrade  = IsADowngrade;

            Add("OcppCsmsUrl",
                DataTypes.String,
                "The URL of the CSMS, without the identity of the charging station.",
                () => Values.URL ?? "",
                value => WrongURL(value) is String wrong
                             ? Invalid(wrong)
                             : Set(Values with { URL = value }, value),
                MaxLimit: 2000);

            Add("OcppInterface",
                DataTypes.OptionList,
                "The network interface to use.",
                () => Values.Interface,
                value => SetOneOf(value, interfaces, name => Values with { Interface = name }),
                interfaces);

            Add("OcppTransport",
                DataTypes.OptionList,
                "The transport of OCPP, which is always JSON.",
                () => Values.Transport,
                value => SetOneOf(value, [ "JSON" ], name => Values with { Transport = name }),
                [ "JSON" ]);

            Add("OcppVersion",
                DataTypes.OptionList,
                "The version of OCPP. The WebSocket subprotocol decides, not this.",
                () => Values.Version,
                value => SetOneOf(value, versions, name => Values with { Version = name }),
                versions);

            Add("MessageTimeout",
                DataTypes.Integer,
                "How long to wait for the answer to a message.",
                () => Values.MessageTimeout.ToString(CultureInfo.InvariantCulture),
                value => SetInteger(value, 1, Int32.MaxValue / 1000, seconds => Change(Values with { MessageTimeout = (UInt32) seconds })),
                Unit: UnitsOfMeasure.TimeSpan());

            Add("SecurityProfile",
                DataTypes.Integer,
                "The security profile.",
                () => (Values.SecurityProfile ?? CurrentProfile()).AsNumber().ToString(CultureInfo.InvariantCulture),
                value => {

                    if (value is not ("1" or "2" or "3"))
                        return Invalid($"'{value}' is no security profile!");

                    var profile = OCPPSecurityProfilesExtensions.Parse(value);

                    // B09.FR.32, B09.FR.35
                    return isADowngrade(profile) is String why
                               ? ValueSetterResponse.Rejected(null, "NoSecurityDowngrade", why)
                               : Set(Values with { SecurityProfile = profile }, value);

                });

            Add("Identity",
                DataTypes.String,
                "The identity to use, where it is not the one of the charging station.",
                () => Values.Identity ?? "",
                value => WrongIdentity(value) is String wrong
                             ? Invalid(wrong)
                             : Set(Values with { Identity = value }, value),
                MaxLimit: 48);

            Add("BasicAuthPassword",
                DataTypes.String,
                "The password to use, where it is not the one of the charging station.",
                () => Values.BasicAuthPassword,
                value => WrongPassword(value, MaxPasswordLength) is String wrong
                             ? Invalid(wrong)
                             : Set(Values with { BasicAuthPassword = value }, value),
                MaxLimit:    MaxPasswordLength,
                Mutability:  MutabilityTypes.WriteOnly);

            // Neither of them is supported (B09.FR.13).
            Add("VpnEnabled", DataTypes.Boolean, "Whether a VPN is used.",           () => "false", null, Mutability: MutabilityTypes.ReadOnly);
            Add("ApnEnabled", DataTypes.Boolean, "Whether a mobile network is used.", () => "false", null, Mutability: MutabilityTypes.ReadOnly);

        }

        #endregion


        #region WhatIsWrong(Values)

        /// <summary>
        /// Why nobody can connect with these values, or null.
        /// </summary>
        /// <param name="Values">The values.</param>
        /// <param name="CurrentProfile">The security profile where they do not name one.</param>
        public static String? WhatIsWrong(NetworkConfigurationValues  Values,
                                          SecurityProfiles            CurrentProfile)
        {

            if (WrongURL(Values.URL) is String wrongURL)
                return $"OcppCsmsUrl: {wrongURL}";

            var profile   = Values.SecurityProfile ?? CurrentProfile;
            var isSecure  = Values.URL!.StartsWith("wss://", StringComparison.OrdinalIgnoreCase);

            if (isSecure != (profile is SecurityProfiles.SecurityProfile2 or SecurityProfiles.SecurityProfile3))
                return $"SecurityProfile: {profile.AsNumber()} is not possible with '{Values.URL}': security profile 1 is ws://, 2 and 3 are wss://.";

            if (Values.Transport != "JSON")
                return $"OcppTransport: '{Values.Transport}' is not supported.";

            if (Values.Identity is not null && WrongIdentity(Values.Identity) is String wrongIdentity)
                return $"Identity: {wrongIdentity}";

            if (Values.BasicAuthPassword is not null && WrongPassword(Values.BasicAuthPassword, MaxPasswordLength) is String wrongPassword)
                return $"BasicAuthPassword: {wrongPassword}";

            return null;

        }

        #endregion

        #region (static) WrongURL(Text) / WrongIdentity(Text) / WrongPassword(Text, MaxLength)

        internal static String? WrongURL(String? Text)

            => String.IsNullOrEmpty(Text)
                   ? "There is none!"
                   : Text.Length <= 2000                              &&
                     Uri.TryCreate(Text, UriKind.Absolute, out var url) &&
                     url.Scheme is "ws" or "wss"                      &&
                     url.Host.Length > 0                              &&
                     url.UserInfo.Length == 0
                         ? null
                         : $"'{Text}' is no URL of a WebSocket!";

        internal static String? WrongIdentity(String? Text)

            => Text is not null && identifierString.IsMatch(Text)
                   ? null
                   : $"'{Text}' can not be the identity of a charging station: it has 1 to 48 characters, and no colon among them (A00.FR.204)!";

        internal static String? WrongPassword(String?  Text,
                                              Int32    MaxLength)

            => Text is not null && Text.Length >= 16 && Text.Length <= MaxLength
                   ? null
                   : $"A password has 16 to {MaxLength} characters (A00.FR.205)!";

        #endregion


        #region (private) Add(...)

        private void Add(String                               Name,
                         DataTypes                            DataType,
                         String                               Description,
                         Func<String?>                        Get,
                         Func<String?, ValueSetterResponse>?  Set,
                         String[]?                            ValuesList   = null,
                         Decimal?                             MaxLimit     = null,
                         UnitsOfMeasure?                      Unit         = null,
                         MutabilityTypes                      Mutability   = MutabilityTypes.ReadWrite)

            => variableConfigs.Add(
                   new VariableConfig(

                       Name:             Name,
                       ValueGetter:      Get,

                       ValueSetter:      Set is null
                                             ? null
                                             : (newValue, oldValue) => mayBeSet(this) ?? Set(newValue),

                       Attributes:       new VariableAttribute(
                                             Mutability:  Mutability
                                         ),

                       Characteristics:  new VariableCharacteristics(
                                             DataType:    DataType,
                                             Unit:        Unit,
                                             MaxLimit:    MaxLimit,
                                             ValuesList:  ValuesList
                                         ),

                       Description:      I18NString.Create(Description)

                   )
                   {
                       IsSecret = Mutability == MutabilityTypes.WriteOnly
                   }
               );

        #endregion

        #region (private) Change(NewValues) / Set(NewValues, Value) / SetOneOf(...) / Invalid(Why)

        private void Change(NetworkConfigurationValues NewValues)
        {
            Values     = NewValues;
            IsChanged  = true;
        }

        private ValueSetterResponse Set(NetworkConfigurationValues  NewValues,
                                        String?                     Value)
        {
            Change(NewValues);
            return ValueSetterResponse.Accepted(Value);
        }

        private ValueSetterResponse SetOneOf(String?                                   Value,
                                             String[]                                  Possible,
                                             Func<String, NetworkConfigurationValues>  NewValues)

            => Value is not null && Possible.Contains(Value)
                   ? Set(NewValues(Value), Value)
                   : Invalid($"'{Value}' is none of {String.Join(", ", Possible)}!");

        private static ValueSetterResponse Invalid(String Why)
            => ValueSetterResponse.Rejected(null, "InvalidValue", Why);

        #endregion

    }

}
