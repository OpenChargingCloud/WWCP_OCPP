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

using System.Globalization;

using cloud.charging.open.protocols.OCPPv1_6.CP;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// The configuration keys OCPP 1.6 wants every charge point to have, and those of the
    /// features this one has (OCPP 1.6, chapter 9): what they are when nobody has set them, what
    /// they can be, and what happens at once when they are changed.
    /// </summary>
    /// <remarks>
    /// Where the charge point has an owner who decides about its transactions, the owner knows
    /// what may be configured there: most of these keys are not there then.
    /// </remarks>
    internal sealed class StandardConfigurationKeys
    {

        #region (class) StandardKey

        /// <summary>
        /// A configuration key of the specification.
        /// </summary>
        /// <param name="Name">Its name.</param>
        /// <param name="AccessRights">Whether it can be changed.</param>
        /// <param name="Value">What it is while nobody has set it.</param>
        /// <param name="Check">The given value as it is to be kept, or null where the key can not be that.</param>
        /// <param name="Changed">What to do once it has been changed.</param>
        /// <param name="IsAlwaysThere">Whether it does not matter who decides about the transactions.</param>
        /// <param name="IsThere">Whether the charge point has it, where not every one does.</param>
        internal sealed record StandardKey(String                  Name,
                                           AccessRights            AccessRights,
                                           Func<String>            Value,
                                           Func<String, String?>?  Check           = null,
                                           Action<String>?         Changed         = null,
                                           Boolean                 IsAlwaysThere   = false,
                                           Func<Boolean>?          IsThere         = null);

        #endregion

        #region Data

        private const    String                           energy             = "Energy.Active.Import.Register";
        private const    UInt32                           maxKeys            = 100;
        private const    UInt32                           maxSizeOfTheList   = 10000;
        private const    UInt32                           maxSizeOfOnePart   = 1000;

        private static   readonly HashSet<String>         phaseRotations     = [ "NotApplicable", "Unknown", "RST", "RTS", "SRT", "STR", "TRS", "TSR" ];

        private readonly TestChargePointNode              chargePoint;
        private readonly Dictionary<String, StandardKey>  keys;

        #endregion

        #region Constructor(s)

        internal StandardConfigurationKeys(TestChargePointNode ChargePoint)
        {

            this.chargePoint  = ChargePoint;

            this.keys         = new[] {

                // 9.1. Core profile
                ReadWrite(ConfigurationKey.Keys.AuthorizationCacheEnabled,          "false",  YesOrNo),
                ReadWrite(ConfigurationKey.Keys.AuthorizeRemoteTxRequests,          "false",  YesOrNo),
                ReadWrite(ConfigurationKey.Keys.ClockAlignedDataInterval,           "0",      Number()) with { Changed = _ => chargePoint.Transactions.WaitForTheClock() },
                ReadWrite(ConfigurationKey.Keys.ConnectionTimeOut,                  "60",     Number()),
                new (     ConfigurationKey.Keys.ConnectorPhaseRotation,
                          AccessRights.ReadWrite,
                          () => String.Join(",", Enumerable.Range(0, NumberOfConnectors + 1).Select(connector => $"{connector}.Unknown")),
                          PhaseRotation),
                ReadOnly (ConfigurationKey.Keys.ConnectorPhaseRotationMaxLength,    () => (NumberOfConnectors + 1).ToString(CultureInfo.InvariantCulture)),
                ReadOnly (ConfigurationKey.Keys.GetConfigurationMaxKeys,            () => maxKeys.ToString(CultureInfo.InvariantCulture)) with { IsAlwaysThere = true },
                new (     ConfigurationKey.Keys.HeartbeatInterval,
                          AccessRights.ReadWrite,
                          () => ((Int64) chargePoint.SendHeartbeatsEvery.TotalSeconds).ToString(CultureInfo.InvariantCulture),
                          Number(1),
                          seconds => chargePoint.SetHeartbeatInterval(TimeSpan.FromSeconds(Int64.Parse(seconds, CultureInfo.InvariantCulture))),
                          IsAlwaysThere: true),
                ReadWrite(ConfigurationKey.Keys.LocalAuthorizeOffline,              "true",  YesOrNo),
                ReadWrite(ConfigurationKey.Keys.LocalPreAuthorize,                  "false",  YesOrNo),
                ReadWrite(ConfigurationKey.Keys.MaxEnergyOnInvalidId,               "0",      Number()),
                ReadWrite(ConfigurationKey.Keys.MeterValuesAlignedData,             "",       Measured),
                ReadOnly (ConfigurationKey.Keys.MeterValuesAlignedDataMaxLength,    () => "1"),
                ReadWrite(ConfigurationKey.Keys.MeterValuesSampledData,             energy,   Measured),
                ReadOnly (ConfigurationKey.Keys.MeterValuesSampledDataMaxLength,    () => "1"),
                ReadWrite(ConfigurationKey.Keys.MeterValueSampleInterval,           "0",      Number()) with { Changed = _ => chargePoint.Transactions.TheSampleIntervalHasChanged() },
                ReadOnly (ConfigurationKey.Keys.NumberOfConnectors,                 () => NumberOfConnectors.ToString(CultureInfo.InvariantCulture)) with { IsAlwaysThere = true },
                ReadWrite(ConfigurationKey.Keys.ResetRetries,                       "0",      Number()),
                ReadWrite(ConfigurationKey.Keys.StopTransactionOnEVSideDisconnect,  "true",   YesOrNo),
                ReadWrite(ConfigurationKey.Keys.StopTransactionOnInvalidId,         "true",   YesOrNo),
                ReadWrite(ConfigurationKey.Keys.StopTxnAlignedData,                 "",       Measured),
                ReadOnly (ConfigurationKey.Keys.StopTxnAlignedDataMaxLength,        () => "1"),
                ReadWrite(ConfigurationKey.Keys.StopTxnSampledData,                 "",       Measured),
                ReadOnly (ConfigurationKey.Keys.StopTxnSampledDataMaxLength,        () => "1"),
                ReadOnly (ConfigurationKey.Keys.SupportedFeatureProfiles,           () => String.Join(",", FeatureProfiles)),
                ReadOnly (ConfigurationKey.Keys.SupportedFeatureProfilesMaxLength,  () => "6"),
                ReadWrite(ConfigurationKey.Keys.TransactionMessageAttempts,         "3",      Number()),
                ReadWrite(ConfigurationKey.Keys.TransactionMessageRetryInterval,    "60",     Number()),
                ReadWrite(ConfigurationKey.Keys.UnlockConnectorOnEVSideDisconnect,  "true",   YesOrNo),

                // 9.2. Local authorization list management profile
                ReadWrite(ConfigurationKey.Keys.LocalAuthListEnabled,               "false",  YesOrNo),
                ReadOnly (ConfigurationKey.Keys.LocalAuthListMaxLength,             () => maxSizeOfTheList.ToString(CultureInfo.InvariantCulture)),
                ReadOnly (ConfigurationKey.Keys.SendLocalListMaxLength,             () => maxSizeOfOnePart.ToString(CultureInfo.InvariantCulture)),

                // Security white paper, 7: where the charge point takes care of this itself
                OfSecurity(ConfigurationKey.Keys.AdditionalRootCertificateCheck,    AccessRights.ReadOnly,   security => security.Kept.AdditionalRootCertificateCheck ? "true" : "false"),
                OfSecurity(ConfigurationKey.Keys.AuthorizationKey,                  AccessRights.WriteOnly,  security => "",
                           (security, value) => security.AuthorizationKeyFrom(value),
                           (security, value) => security.SetAuthorizationKey (value)),
                OfSecurity(ConfigurationKey.Keys.CertificateSignedMaxChainSize,     AccessRights.ReadOnly,   security => ChargePointSecurity.MaxCertificateChainSize.ToString(CultureInfo.InvariantCulture)),
                OfSecurity(ConfigurationKey.Keys.CertificateStoreMaxLength,         AccessRights.ReadOnly,   security => security.Kept.MaxCertificates.              ToString(CultureInfo.InvariantCulture)),
                OfSecurity(ConfigurationKey.Keys.CpoName,                           AccessRights.ReadWrite,  security => chargePoint.cpoName,
                           (security, value) => value.Trim() is { Length: > 0 and <= 64 } name ? name : null),
                OfSecurity(ConfigurationKey.Keys.SecurityProfile,                   AccessRights.ReadWrite,  security => security.SecurityProfile.                   ToString(CultureInfo.InvariantCulture),
                           (security, value) => security.SecurityProfileFrom (value),
                           (security, value) => security.SetSecurityProfile  (value)),

                // 8. File transfers: how the logs are uploaded
                ReadOnly (ConfigurationKey.Keys.SupportedFileTransferProtocols,     () => "HTTPS,HTTP"),

                ReadOnly (ConfigurationKey.Keys.ChargeProfileMaxStackLevel,               () => ChargePointSmartCharging.MaxStackLevel.ToString(CultureInfo.InvariantCulture)),
                ReadOnly (ConfigurationKey.Keys.ChargingScheduleAllowedChargingRateUnit,  () => "Current,Power"),
                ReadOnly (ConfigurationKey.Keys.ChargingScheduleMaxPeriods,               () => ChargePointSmartCharging.MaxPeriods.   ToString(CultureInfo.InvariantCulture)),
                ReadOnly (ConfigurationKey.Keys.ConnectorSwitch3to1PhaseSupported,        () => "true"),
                ReadOnly (ConfigurationKey.Keys.MaxChargingProfilesInstalled,             () => ChargePointSmartCharging.MaxProfiles.  ToString(CultureInfo.InvariantCulture))

            }.ToDictionary(key => key.Name, StringComparer.OrdinalIgnoreCase);

        }

        #endregion


        #region (private, static) ReadWrite(...) / ReadOnly(...)

        private static StandardKey ReadWrite(String                 Name,
                                             String                 Value,
                                             Func<String, String?>  Check)

            => new (Name, AccessRights.ReadWrite, () => Value, Check);

        private static StandardKey ReadOnly (String                 Name,
                                             Func<String>           Value)

            => new (Name, AccessRights.ReadOnly,  Value);

        private StandardKey OfSecurity(String                                     Name,
                                       AccessRights                               AccessRights,
                                       Func<ChargePointSecurity, String>          Value,
                                       Func<ChargePointSecurity, String, String?>?  Check     = null,
                                       Action<ChargePointSecurity, String>?       Changed   = null)

            => new (Name,
                    AccessRights,
                    () => Value(chargePoint.Security!),
                    Check is not null
                        ? value => Check(chargePoint.Security!, value)
                        : null,
                    Changed is not null
                        ? value => {

                              // It is what the connection says, and a password is not to be kept twice.
                              chargePoint.IsWhatItsOwnerSays(Name);

                              Changed(chargePoint.Security!, value);

                          }
                        : null,
                    IsAlwaysThere:  true,
                    IsThere:        () => chargePoint.Security is not null);

        #endregion

        #region (private) What the charge point has

        private Int32 NumberOfConnectors
            => chargePoint.Connectors.Count();

        private IEnumerable<String> FeatureProfiles
        {
            get
            {

                yield return "Core";

                if (chargePoint.GetDiagnosticsProcessor is not null &&
                    chargePoint.UpdateFirmwareProcessor is not null)
                {
                    yield return "FirmwareManagement";
                }

                yield return "LocalAuthListManagement";
                yield return "RemoteTrigger";
                yield return "SmartCharging";

            }
        }

        #endregion

        #region (private) What a key can be

        private static String? YesOrNo(String Value)

            => Boolean.TryParse(Value, out var yes)
                   ? (yes ? "true" : "false")
                   : null;


        private static Func<String, String?> Number(Int32 Min = 0)

            => value => Int32.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var number) && number >= Min
                            ? number.ToString(CultureInfo.InvariantCulture)
                            : null;


        /// <summary>
        /// The meter of the simulator knows the imported energy, and nothing else.
        /// </summary>
        private static String? Measured(String Value)

            => Value.Trim() is "" or energy
                   ? Value.Trim()
                   : null;


        /// <summary>
        /// The phase rotation of connectors, each of them once: 0.RST,1.RST,2.RTS
        /// </summary>
        private String? PhaseRotation(String Value)
        {

            var connectors  = new HashSet<Int32>();
            var rotations   = Value.Split(',', StringSplitOptions.TrimEntries);

            foreach (var rotation in rotations)
            {

                var parts = rotation.Split('.');

                if (parts.Length != 2                                                                                     ||
                   !Int32.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var connector)          ||
                    connector > NumberOfConnectors                                                                        ||
                   !connectors.Add(connector)                                                                             ||
                   !phaseRotations.Contains(parts[1]))
                {
                    return null;
                }

            }

            return String.Join(",", rotations);

        }

        #endregion


        #region Find(Key) / All

        /// <summary>
        /// The given key, or null where the charge point does not have it.
        /// </summary>
        internal StandardKey? Find(String Key)

            => keys.TryGetValue(Key, out var key) &&
              (key.IsAlwaysThere || chargePoint.OnRemoteStartTransactionByOwner is null) &&
              (key.IsThere?.Invoke() ?? true)
                   ? key
                   : null;

        /// <summary>
        /// All keys the charge point has.
        /// </summary>
        internal IEnumerable<StandardKey> All

            => keys.Values.
                    Where  (key => Find(key.Name) is not null).
                    OrderBy(key => key.Name, StringComparer.Ordinal);

        #endregion

    }

}
