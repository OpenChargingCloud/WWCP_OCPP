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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;

using cloud.charging.open.protocols.WWCP;

using System.Diagnostics.CodeAnalysis;

using cloud.charging.open.protocols.OCPP;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// A VPN configuration.
    /// </summary>
    public class VPNConfiguration : ACustomData,
                                    ICBORSerializable<VPNConfiguration>,
                                    IEquatable<VPNConfiguration>
    {

        #region Properties

        /// <summary>
        /// The VPN server URL.
        /// </summary>
        [Mandatory]
        public URL           ServerURL       { get; }

        /// <summary>
        /// The VPN login/user(name).
        /// </summary>
        [Mandatory]
        public String        Login           { get; }

        /// <summary>
        /// The VPN password.
        /// </summary>
        [Mandatory]
        public String        Password        { get; }

        /// <summary>
        /// The VPN shared secret/key.
        /// </summary>
        [Mandatory]
        public String        SharedSecret    { get; }

        /// <summary>
        /// The VPN protocol.
        /// </summary>
        [Mandatory]
        public VPNProtocols  Protocol        { get; }

        /// <summary>
        /// The optional VPN (user/access) group.
        /// </summary>
        [Optional]
        public String?       AccessGroup     { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new VPN configuration.
        /// </summary>
        /// <param name="ServerURL">The VPN server URL.</param>
        /// <param name="Login">The VPN login/user(name).</param>
        /// <param name="Password">The VPN password.</param>
        /// <param name="SharedSecret">The VPN shared secret/key.</param>
        /// <param name="Protocol">The VPN protocol.</param>
        /// <param name="AccessGroup">An optional VPN (user/access) group.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public VPNConfiguration(URL           ServerURL,
                                String        Login,
                                String        Password,
                                String        SharedSecret,
                                VPNProtocols  Protocol,
                                String?       AccessGroup   = null,
                                CustomData?   CustomData    = null)

            : base(CustomData)

        {

            this.ServerURL     = ServerURL;
            this.Login         = Login;
            this.Password      = Password;
            this.SharedSecret  = SharedSecret;
            this.Protocol      = Protocol;
            this.AccessGroup   = AccessGroup;

        }

        #endregion


        #region Documentation

        // "VPNType": {
        //   "description": "VPN\r\nurn:x-oca:ocpp:uid:2:233268\r\nVPN Configuration settings",
        //   "javaType": "VPN",
        //   "type": "object",
        //   "additionalProperties": false,
        //   "properties": {
        //     "customData": {
        //       "$ref": "#/definitions/CustomDataType"
        //     },
        //     "server": {
        //       "description": "VPN. Server. URI\r\nurn:x-oca:ocpp:uid:1:569272\r\nVPN Server Address",
        //       "type": "string",
        //       "maxLength": 2000
        //     },
        //     "user": {
        //       "description": "VPN. User. User_ Name\r\nurn:x-oca:ocpp:uid:1:569273\r\nVPN User",
        //       "type": "string",
        //       "maxLength": 50
        //     },
        //     "group": {
        //       "description": "VPN. Group. Group_ Name\r\nurn:x-oca:ocpp:uid:1:569274\r\nVPN group.",
        //       "type": "string",
        //       "maxLength": 50
        //     },
        //     "password": {
        //       "description": "VPN. Password. Password\r\nurn:x-oca:ocpp:uid:1:569275\r\nVPN Password.",
        //       "type": "string",
        //       "maxLength": 64
        //     },
        //     "key": {
        //       "description": "VPN. Key. VPN_ Key\r\nurn:x-oca:ocpp:uid:1:569276\r\nVPN shared secret.",
        //       "type": "string",
        //       "maxLength": 255
        //     },
        //     "type": {
        //       "$ref": "#/definitions/VPNEnumType"
        //     }
        //   },
        //   "required": [
        //     "server",
        //     "user",
        //     "password",
        //     "key",
        //     "type"
        //   ]
        // }

        #endregion

        #region (static) Parse   (JSON, CustomVPNConfigurationParser = null)

        /// <summary>
        /// Parse the given JSON representation of a VPN configuration.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="CustomVPNConfigurationParser">A delegate to parse custom VPN configuration JSON objects.</param>
        public static VPNConfiguration Parse(JObject                                         JSON,
                                             CustomJObjectParserDelegate<VPNConfiguration>?  CustomVPNConfigurationParser   = null)
        {

            if (TryParse(JSON,
                         out var vpnConfiguration,
                         out var errorResponse,
                         CustomVPNConfigurationParser) &&
                vpnConfiguration is not null)
            {
                return vpnConfiguration;
            }

            throw new ArgumentException("The given JSON representation of a VPN configuration is invalid: " + errorResponse,
                                        nameof(JSON));

        }

        #endregion

        #region (static) TryParse(JSON, out VPNConfiguration, CustomVPNConfigurationParser = null)

        // Note: The following is needed to satisfy pattern matching delegates! Do not refactor it!

        /// <summary>
        /// Try to parse the given JSON representation of a VPN configuration.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="VPNConfiguration">The parsed VPN configuration.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                JSON,
                                       out VPNConfiguration?  VPNConfiguration,
                                       out String?            ErrorResponse)

            => TryParse(JSON,
                        out VPNConfiguration,
                        out ErrorResponse,
                        null);


        /// <summary>
        /// Try to parse the given JSON representation of a VPN configuration.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="VPNConfiguration">The parsed VPN configuration.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomVPNConfigurationParser">A delegate to parse custom VPN configuration JSON objects.</param>
        public static Boolean TryParse(JObject                                         JSON,
                                       out VPNConfiguration?                           VPNConfiguration,
                                       out String?                                     ErrorResponse,
                                       CustomJObjectParserDelegate<VPNConfiguration>?  CustomVPNConfigurationParser)
        {

            try
            {

                VPNConfiguration = default;

                #region ServerURL       [mandatory]

                if (!JSON.ParseMandatory("server",
                                         "VPN server URL",
                                         URL.TryParse,
                                         out URL ServerURL,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Login           [mandatory]

                if (!JSON.ParseMandatoryText("user",
                                             "VPN login/user(name)",
                                             out String Login,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Password        [mandatory]

                if (!JSON.ParseMandatoryText("password",
                                             "VPN password",
                                             out String Password,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region SharedSecret    [mandatory]

                if (!JSON.ParseMandatoryText("key",
                                             "VPN shared secret/key",
                                             out String SharedSecret,
                                             out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region Protocol        [mandatory]

                if (!JSON.ParseMandatory("type",
                                         "VPN protocol type/name",
                                         VPNProtocolsExtensions.TryParse,
                                         out VPNProtocols Protocol,
                                         out ErrorResponse))
                {
                    return false;
                }

                #endregion

                #region AccessGroup     [mandatory]

                var AccessGroup = JSON.GetString("group");

                #endregion

                #region CustomData      [optional]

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


                VPNConfiguration = new VPNConfiguration(ServerURL,
                                                        Login,
                                                        Password,
                                                        SharedSecret,
                                                        Protocol,
                                                        AccessGroup,
                                                        CustomData);

                if (CustomVPNConfigurationParser is not null)
                    VPNConfiguration = CustomVPNConfigurationParser(JSON,
                                                                    VPNConfiguration);

                return true;

            }
            catch (Exception e)
            {
                VPNConfiguration  = default;
                ErrorResponse     = "The given JSON representation of a VPN configuration is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToJSON(CustomVPNConfigurationSerializer = null, CustomCustomDataSerializer = null)

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        /// <param name="CustomVPNConfigurationSerializer">A delegate to serialize custom VPN configurations.</param>
        /// <param name="CustomCustomDataSerializer">A delegate to serialize CustomData objects.</param>
        public JObject ToJSON(CustomJObjectSerializerDelegate<VPNConfiguration>?  CustomVPNConfigurationSerializer   = null,
                              CustomJObjectSerializerDelegate<CustomData>?        CustomCustomDataSerializer         = null)
        {

            var json = JSONObject.Create(

                                 new JProperty("server",       ServerURL. ToString()),
                                 new JProperty("user",         Login),
                                 new JProperty("password",     Password),
                                 new JProperty("key",          SharedSecret),
                                 new JProperty("type",         Protocol.  AsText()),

                           AccessGroup is not null
                               ? new JProperty("group",        AccessGroup)
                               : null,

                           CustomData is not null
                               ? new JProperty("customData",   CustomData.ToJSON(CustomCustomDataSerializer))
                               : null

                       );

            return CustomVPNConfigurationSerializer is not null
                       ? CustomVPNConfigurationSerializer(this, json)
                       : json;

        }

        #endregion


        #region (static) TryParseCBOR(CBOR, out VPNConfiguration, out ErrorResponse, CustomVPNConfigurationParser = null)

        /// <summary>
        /// Try to read the given CBOR representation of a VPN configuration.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="VPNConfiguration">The VPN configuration.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                       [NotNullWhen(true)]  out VPNConfiguration?  VPNConfiguration,
                                       [NotNullWhen(false)] out String?           ErrorResponse)

            => TryParseCBOR(CBOR,
                            out VPNConfiguration,
                            out ErrorResponse,
                            null);


        /// <summary>
        /// Try to read the given CBOR representation of a VPN configuration.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="VPNConfiguration">The VPN configuration.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        /// <param name="CustomVPNConfigurationParser">An optional delegate to read custom VPN configurations.</param>
        public static Boolean TryParseCBOR(CBORValue                                   CBOR,
                                       [NotNullWhen(true)]  out VPNConfiguration?           VPNConfiguration,
                                       [NotNullWhen(false)] out String?            ErrorResponse,
                                       CustomCBORParserDelegate<VPNConfiguration>?  CustomVPNConfigurationParser)
        {

            try
            {

                VPNConfiguration = default;

                if (CBOR.Kind != CBORValueKind.Map)
                {
                    ErrorResponse = "The given CBOR representation of a VPN configuration is not a map!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("server",
                                             "VPN server",
                                             out var ServerURLText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!URL.TryParse(ServerURLText, out var ServerURL))
                {
                    ErrorResponse = $"Invalid VPN server '{ServerURLText}'!";
                    return false;
                }

                if (!CBOR.ParseMandatoryText("user",
                                             "VPN user",
                                             out var Login,
                                             out ErrorResponse))
                {
                    return false;
                }

                CBOR.ParseOptionalText("group",
                                       "VPN group",
                                       out var AccessGroup,
                                       out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                if (!CBOR.ParseMandatoryText("password",
                                             "VPN password",
                                             out var Password,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryText("key",
                                             "VPN shared secret",
                                             out var SharedSecret,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!CBOR.ParseMandatoryText("type",
                                             "VPN type",
                                             out var ProtocolText,
                                             out ErrorResponse))
                {
                    return false;
                }

                if (!VPNProtocolsExtensions.TryParse(ProtocolText, out var Protocol))
                {
                    ErrorResponse = $"Invalid VPN type '{ProtocolText}'!";
                    return false;
                }

                CBOR.ParseOptional("customData",
                                   "custom data",
                                   OCPPCBORExtensions.TryParseCustomData,
                                   out CustomData? CustomData,
                                   out ErrorResponse);

                if (ErrorResponse is not null)
                    return false;

                VPNConfiguration = new VPNConfiguration(
                                       ServerURL,
                                       Login,
                                       Password,
                                       SharedSecret,
                                       Protocol,
                                       AccessGroup,
                                       CustomData
                                   );

                if (CustomVPNConfigurationParser is not null)
                    VPNConfiguration = CustomVPNConfigurationParser(CBOR,
                                                  VPNConfiguration);

                ErrorResponse = null;
                return true;

            }
            catch (Exception e)
            {
                VPNConfiguration  = default;
                ErrorResponse  = "The given CBOR representation of a VPN configuration is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region (static) ICBORSerializable<VPNConfiguration>.TryParse(CBOR, out VPNConfiguration, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of a VPN configuration - see TryParseCBOR(),
        /// which is not called TryParse, so that a method group of TryParse stays the JSON one.
        /// </summary>
        static Boolean ICBORSerializable<VPNConfiguration>.TryParse(CBORValue                         CBOR,
                                                                  out VPNConfiguration                  Value,
                                                                  [NotNullWhen(false)] out String?  ErrorResponse)
        {
            var result = TryParseCBOR(CBOR, out var value, out ErrorResponse);
            Value = value!;
            return result;
        }

        #endregion

        #region ToCBOR(CustomVPNConfigurationSerializer = null)

        /// <summary>
        /// Return the CBOR representation of this VPN configuration: the keys of
        /// its JSON object, and its values as what they are.
        /// </summary>
        /// <param name="CustomVPNConfigurationSerializer">A delegate to serialize custom VPN configurations.</param>
        public CBORValue ToCBOR(CustomCBORSerializerDelegate<VPNConfiguration>? CustomVPNConfigurationSerializer = null)
        {

            var cbor = OCPPCBORExtensions.Map(
                           ("server",                                 CBORValue.FromText(ServerURL.ToString())),
                           ("user",                                   CBORValue.FromText(Login)),
                           ("group",                                  OCPPCBORExtensions.Text(AccessGroup)),
                           ("password",                               CBORValue.FromText(Password)),
                           ("key",                                    CBORValue.FromText(SharedSecret)),
                           ("type",                                   CBORValue.FromText(Protocol.AsText())),
                           ("customData",              CustomData?.ToCBOR())
                       );

            return CustomVPNConfigurationSerializer is not null
                       ? CustomVPNConfigurationSerializer(this, cbor)
                       : cbor;

        }

        #endregion

        #region Operator overloading

        #region Operator == (VPNConfiguration1, VPNConfiguration2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="VPNConfiguration1">A VPN configuration.</param>
        /// <param name="VPNConfiguration2">Another VPN configuration.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (VPNConfiguration? VPNConfiguration1,
                                           VPNConfiguration? VPNConfiguration2)
        {

            // If both are null, or both are same instance, return true.
            if (ReferenceEquals(VPNConfiguration1, VPNConfiguration2))
                return true;

            // If one is null, but not both, return false.
            if (VPNConfiguration1 is null || VPNConfiguration2 is null)
                return false;

            return VPNConfiguration1.Equals(VPNConfiguration2);

        }

        #endregion

        #region Operator != (VPNConfiguration1, VPNConfiguration2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="VPNConfiguration1">A VPN configuration.</param>
        /// <param name="VPNConfiguration2">Another VPN configuration.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (VPNConfiguration? VPNConfiguration1,
                                           VPNConfiguration? VPNConfiguration2)

            => !(VPNConfiguration1 == VPNConfiguration2);

        #endregion

        #endregion

        #region IEquatable<VPNConfiguration> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two VPN configurations for equality.
        /// </summary>
        /// <param name="Object">A VPN configuration to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is VPNConfiguration vpnConfiguration &&
                   Equals(vpnConfiguration);

        #endregion

        #region Equals(VPNConfiguration)

        /// <summary>
        /// Compares two VPN configurations for equality.
        /// </summary>
        /// <param name="VPNConfiguration">A VPN configuration to compare with.</param>
        public Boolean Equals(VPNConfiguration? VPNConfiguration)

            => VPNConfiguration is not null &&

               ServerURL.   Equals(VPNConfiguration.ServerURL)    &&
               Login.       Equals(VPNConfiguration.Login)        &&
               Password.    Equals(VPNConfiguration.Password)     &&
               SharedSecret.Equals(VPNConfiguration.SharedSecret) &&
               Protocol.    Equals(VPNConfiguration.Protocol)     &&

             ((AccessGroup is     null && VPNConfiguration.AccessGroup is     null) ||
              (AccessGroup is not null && VPNConfiguration.AccessGroup is not null && AccessGroup.Equals(VPNConfiguration.AccessGroup))) &&

               base.        Equals(VPNConfiguration);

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

                return ServerURL.   GetHashCode()       * 17 ^
                       Login.       GetHashCode()       * 13 ^
                       Password.    GetHashCode()       * 11 ^
                       SharedSecret.GetHashCode()       *  7 ^
                       Protocol.    GetHashCode()       *  5 ^
                      (AccessGroup?.GetHashCode() ?? 0) *  3 ^

                       base.        GetHashCode();

            }
        }

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => String.Concat(

                   Login,
                   " / '", Password, "'",
                   " @ ",
                   ServerURL,
                   " (", Protocol, ")"

               );

        #endregion

    }

}
