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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

using static cloud.charging.open.protocols.OCPPv2_1.VariableSetters;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Logical Component responsible for configuration relating to security of communications between charging station and CSMS
    /// (HTTP Basic Authentication settings).
    /// </summary>
    public class SecurityCtrlr : ALogicalComponentConfig
    {

        #region Properties

        /// <summary>
        /// The charging station identity.
        /// </summary>
        public String?           Identity                          { get; set; }

        /// <summary>
        /// The HTTP Basic Authentication password.
        /// </summary>
        public String?           BasicAuthPassword                 { get; set; }

        /// <summary>
        /// This configuration variable is used to set the organization name of the CSO or an organization trusted by the CSO.
        /// This organization name is used to specify the subject field in the client certificate.
        /// </summary>
        [Mandatory]
        public String            OrganizationName                  { get; set; }

        /// <summary>
        /// Amount of certificates currently installed on the charging station.
        /// </summary>
        [Mandatory]
        public UInt16            CertificateEntries                { get; set; }

        /// <summary>
        /// This configuration variable is used to report the security profile used by the charging station.
        /// </summary>
        [Mandatory]
        public SecurityProfiles  SecurityProfile                   { get; set; }

        /// <summary>
        /// When set to true, only one certificate (plus a temporarily fallback certificate) of certificateType CSMSRootCertificate is allowed to be installed at a time.
        /// When installing a new CSMS Root certificate, the new certificate SHALL replace the old one AND the new CSMS Root Certificate MUST be signed by the old CSMS Root Certificate it is replacing.
        /// </summary>
        public Boolean?          AdditionalRootCertificateCheck    { get; set; }

        /// <summary>
        /// This configuration variable can be used to limit the size of the 'certificateChain' field from the CertificateSignedRequest PDU.
        /// This value SHOULD NOT be set too small. The smaller this value, the less security architectures the Charging Station will support.
        /// It is RECOMMENDED to set at least a size of 5600. This will allow the Charging Station to support most security architectures.
        /// </summary>
        public UInt32?           MaxCertificateChainSize           { get; set; }

        /// <summary>
        /// Whether the security profile may be lowered from 3 to 2, but never to 1. Null where the
        /// charging station does not have this variable, which is as good as false.
        /// </summary>
        public Boolean?          AllowSecurityProfileDowngrade     { get; set; }

        /// <summary>
        /// Whether the certificate of the CSMS may name it by a wildcard only. Null where the
        /// charging station does not have this variable, which is as good as false.
        /// </summary>
        public Boolean?          AllowCSMSTLSWildcards             { get; set; }

        /// <summary>
        /// The identity the current connection was made with, where it has one of its own (B09.FR.28).
        /// </summary>
        public Func<String?>?    IdentityInUse                     { get; set; }

        /// <summary>
        /// Called whenever the CSMS has set the identity or the password. Without anybody here the
        /// CSMS can not set them.
        /// </summary>
        public Action<String>?   OnCredentialsSet                  { get; set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new security controller.
        /// </summary>
        /// <param name="OrganizationName">This configuration variable is used to set the organization name of the CSO or an organization trusted by the CSO. This organization name is used to specify the subject field in the client certificate.</param>
        /// <param name="CertificateEntries">Amount of certificates currently installed on the charging station.</param>
        /// <param name="SecurityProfile">This configuration variable is used to report the security profile used by the charging station.</param>
        /// 
        /// <param name="Identity">The charging station identity.</param>
        /// <param name="BasicAuthPassword">The HTTP Basic Authentication password</param>
        /// <param name="AdditionalRootCertificateCheck">When set to true, only one certificate (plus a temporarily fallback certificate) of certificateType CSMSRootCertificate is allowed to be installed at a time. When installing a new CSMS Root certificate, the new certificate SHALL replace the old one AND the new CSMS Root Certificate MUST be signed by the old CSMS Root Certificate it is replacing.</param>
        /// <param name="MaxCertificateChainSize">This configuration variable can be used to limit the size of the 'certificateChain' field from the CertificateSignedRequest PDU.</param>
        /// <param name="AllowSecurityProfileDowngrade">Whether the security profile may be lowered from 3 to 2, or null when there shall be no such variable.</param>
        /// <param name="AllowCSMSTLSWildcards">Whether the certificate of the CSMS may name it by a wildcard only, or null when there shall be no such variable.</param>
        /// 
        /// <param name="Instance">The optional case insensitive name of the instance in case the component exists as multiple instances.</param>
        /// <param name="CustomData">An optional custom data object allowing to store any kind of customer specific data.</param>
        public SecurityCtrlr(String            OrganizationName,
                             UInt16            CertificateEntries,
                             SecurityProfiles  SecurityProfile,

                             String?           Identity                         = null,
                             String?           BasicAuthPassword                = null,
                             Boolean?          AdditionalRootCertificateCheck   = null,
                             UInt32?           MaxCertificateChainSize          = null,
                             Boolean?          AllowSecurityProfileDowngrade    = null,
                             Boolean?          AllowCSMSTLSWildcards            = null,

                             String?           Instance                         = null,
                             CustomData?       CustomData                       = null)

            : base(nameof(SecurityCtrlr),
                   Instance,
                   I18NString.Create(
                       "Logical Component responsible for configuration relating to security of " +
                       "communications between charging station and CSMS (HTTP Basic Authentication settings)."
                   ),
                   CustomData)

        {

            this.OrganizationName                = OrganizationName;
            this.CertificateEntries              = CertificateEntries;
            this.SecurityProfile                 = SecurityProfile;

            this.Identity                        = Identity;
            this.BasicAuthPassword               = BasicAuthPassword;
            this.AdditionalRootCertificateCheck  = AdditionalRootCertificateCheck;
            this.MaxCertificateChainSize         = MaxCertificateChainSize;
            this.AllowSecurityProfileDowngrade   = AllowSecurityProfileDowngrade;
            this.AllowCSMSTLSWildcards           = AllowCSMSTLSWildcards;

            #region AllowCSMSTLSWildcards

            if (AllowCSMSTLSWildcards.HasValue)
                variableConfigs.Add(
                    new VariableConfig(

                        Name:             "AllowCSMSTLSWildcards",
                        ValueGetter:      () => this.AllowCSMSTLSWildcards == true ? "true" : "false",

                        ValueSetter:      (newValue, oldValue) => SetBoolean(newValue, value => this.AllowCSMSTLSWildcards = value),

                        Attributes:       new VariableAttribute(
                                              Mutability:  MutabilityTypes.ReadWrite
                                          ),

                        Characteristics:  new VariableCharacteristics(
                                              DataType:    DataTypes.Boolean
                                          ),

                        Description:      I18NString.Create("Whether to connect to a CSMS that uses a wildcard TLS server certificate, which OCPP does not allow.")

                    )
                );

            #endregion

            #region AllowSecurityProfileDowngrade

            if (AllowSecurityProfileDowngrade.HasValue)
                variableConfigs.Add(
                    new VariableConfig(

                        Name:             "AllowSecurityProfileDowngrade",
                        ValueGetter:      () => this.AllowSecurityProfileDowngrade == true ? "true" : "false",

                        ValueSetter:      (newValue, oldValue) => SetBoolean(newValue, value => this.AllowSecurityProfileDowngrade = value),

                        Attributes:       new VariableAttribute(
                                              Mutability:  MutabilityTypes.ReadWrite
                                          ),

                        Characteristics:  new VariableCharacteristics(
                                              DataType:    DataTypes.Boolean
                                          ),

                        Description:      I18NString.Create("Whether the security profile may be lowered from 3 to 2. It is never lowered to 1.")

                    )
                );

            #endregion

            #region Identity

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "Identity",
                    ValueGetter:      () => IdentityInUse?.Invoke() ?? this.Identity,

                    ValueSetter:      (newValue, oldValue) => SetCredential("Identity",
                                                                            newValue,
                                                                            NetworkConfiguration.WrongIdentity(newValue),
                                                                            value => this.Identity = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.String,
                                          MaxLimit:    48
                                      ),

                    Description:      I18NString.Create("The charging station identity (identifierString).")

                )
            );

            #endregion

            #region BasicAuthPassword

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "BasicAuthPassword",
                    ValueGetter:      () => this.BasicAuthPassword,

                    ValueSetter:      (newValue, oldValue) => SetCredential("BasicAuthPassword",
                                                                            newValue,
                                                                            NetworkConfiguration.WrongPassword(newValue, 40),
                                                                            value => this.BasicAuthPassword = value),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.WriteOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.String,
                                          MaxLimit:    40,
                                          SupportsMonitoring:  true
                                      ),

                    Description:      I18NString.Create(
                                          "The HTTP Basic Authentication password (16-40 alpha-numeric and special characters allowed " +
                                          "bypasswordString). This configuration variable is write-only, sothat it cannot be accidentally " +
                                          "stored in plaintext by the CSMS when it reads out allconfiguration variables. This configuration " +
                                          "variable is required unless only \"security profile 3 - TLS withclient side certificates\" is implemented."
                                      )

                )
                {
                    // Read by the role "ReadSecrets" and by a "systemadmin", write-only for everybody else.
                    IsSecret = true
                }
            );

            #endregion

            #region OrganizationName

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "OrganizationName",
                    ValueGetter:      ()                   => this.OrganizationName,
                    ValueSetter:      (newValue, oldValue) => {

                                                                  if (newValue is null)
                                                                      return ValueSetterResponse.Rejected(this.OrganizationName, "InvalidValue", "The new OrganizationName must not be null!");

                                                                  if (oldValue is not null && oldValue != this.OrganizationName)
                                                                      return ValueSetterResponse.Rejected(this.OrganizationName, "ValueChanged", $"The old OrganizationName is \"{this.OrganizationName}\" now, not \"{oldValue}\"!");

                                                                  this.OrganizationName = newValue;
                                                                  return ValueSetterResponse.Accepted(this.OrganizationName);

                                                              },

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadWrite
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.String
                                      ),

                    Description:      I18NString.Create(
                                          "This configuration variable is used to set the organization name of the CSO or an organization trusted by the CSO. " +
                                          "This organization name is used to specify the subject field in the client certificate."
                                      )

                )
            );

            #endregion

            #region CertificateEntries

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "CertificateEntries",
                    ValueGetter:      () => this.CertificateEntries.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("Amount of certificates currently installed on the charging station.")

                )
            );

            #endregion

            #region SecurityProfile

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "SecurityProfile",
                    ValueGetter:      () => this.SecurityProfile.AsNumber().ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer
                                      ),

                    Description:      I18NString.Create("This configuration variable is used to report the security profile used by the charging station.")

                )
            );

            #endregion

            #region AdditionalRootCertificateCheck

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "AdditionalRootCertificateCheck",
                    ValueGetter:      () => this.AdditionalRootCertificateCheck.HasValue
                                                ? this.AdditionalRootCertificateCheck.Value
                                                      ? "true"
                                                      : "false"
                                                : null,

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create(
                                          "When set to true, only one certificate (plus a temporarily fallback certificate) of certificateType " +
                                          "CSMSRootCertificate is allowed to be installed at a time. When installing a new CSMS Root certificate, " +
                                          "the new certificate SHALL replace the old one AND the new CSMS Root Certificate MUST be signed by the " +
                                          "old CSMS Root Certificate it is replacing."
                                      )

                )
            );

            #endregion

            #region MaxCertificateChainSize

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "MaxCertificateChainSize",
                    ValueGetter:      () => this.MaxCertificateChainSize?.ToString(),

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Integer,
                                          MaxLimit:    10000
                                      ),

                    Description:      I18NString.Create("The longest certificate chain a CertificateSigned request may have, in characters.")

                )
            );

            #endregion


        }

        #endregion


        #region (private) SetCredential(Name, NewValue, WhatIsWrong, Set)

        private ValueSetterResponse SetCredential(String          Name,
                                                  String?         NewValue,
                                                  String?         WhatIsWrong,
                                                  Action<String>  Set)
        {

            if (OnCredentialsSet is null)
                return ValueSetterResponse.Rejected(null, "ReadOnly", $"Nobody would connect with this {Name} here!");

            // What it was is not said again: it may be a password.
            if (WhatIsWrong is not null)
                return ValueSetterResponse.Rejected(null, "InvalidValue", WhatIsWrong);

            Set(NewValue!);
            OnCredentialsSet(Name);

            return ValueSetterResponse.Accepted(NewValue);

        }

        #endregion


    }

}
