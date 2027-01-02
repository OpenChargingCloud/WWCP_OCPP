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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// Who may charge at a <see cref="TestChargingStationNode"/>: what its local authorization list
    /// and its authorization cache say, and when its CSMS has to be asked (C01, C09 - C16).
    /// </summary>
    /// <remarks>
    /// A node whose owner starts its transactions itself knows nobody.
    ///
    /// Both the list and the cache survive a reset of the simulated station, but not the end of
    /// the process.
    /// </remarks>
    public sealed class ChargingStationAuthorization
    {

        #region Data

        private readonly TestChargingStationNode  station;

        #endregion

        #region Properties

        /// <summary>
        /// How somebody is authorized: the AuthCtrlr of the station.
        /// </summary>
        public AuthCtrlr                           Settings         { get; }

        /// <summary>
        /// The AuthCacheCtrlr of the station.
        /// </summary>
        public AuthCacheCtrlr                      CacheSettings    { get; }

        /// <summary>
        /// The LocalAuthListCtrlr of the station.
        /// </summary>
        public LocalAuthListCtrlr                  ListSettings     { get; }

        /// <summary>
        /// What the CSMS last said about identification tokens (C10).
        /// </summary>
        public AuthorizationCache<IdTokenInfo>     Cache            { get; }

        /// <summary>
        /// The identification tokens the CSMS maintains at the station (D01).
        /// </summary>
        public LocalAuthorizationList<IdTokenInfo> LocalList        { get; } = new();


        private Boolean  HasNone    => station.OnRequestStartTransactionByOwner is not null;
        private Boolean  HasACache  => !HasNone && CacheSettings.Enabled == true;
        private Boolean  HasAList   => !HasNone && ListSettings. Enabled == true;

        #endregion

        #region Constructor(s)

        internal ChargingStationAuthorization(TestChargingStationNode ChargingStation)
        {

            this.station        = ChargingStation;

            // The CSMS is asked about everybody, until it wants something else. While the station
            // is offline, whoever it knows may charge: the CSMS hears of it later (C15, E12).
            this.Settings       = new AuthCtrlr(
                                      AuthorizeRemoteStart:          false,
                                      LocalAuthorizeOffline:         true,
                                      LocalPreAuthorize:             false,
                                      Enabled:                       true,
                                      DisableRemoteAuthorization:    false,
                                      OfflineTxForUnknownIdEnabled:  false,
                                      SupportedIdTokenTypes:         [
                                                                         IdTokenType.Central,
                                                                         IdTokenType.ISO14443,
                                                                         IdTokenType.ISO15693,
                                                                         IdTokenType.KeyCode,
                                                                         IdTokenType.Local,
                                                                         IdTokenType.MACAddress,
                                                                         IdTokenType.NoAuthorization
                                                                     ]
                                  );

            this.CacheSettings  = new AuthCacheCtrlr(
                                      Available:                     true,
                                      Enabled:                       true,
                                      LifeTime:                      TimeSpan.FromDays(1),
                                      Policy:                        CacheEntryReplacementPolicy.LRU,
                                      DisablePostAuthorize:          false,
                                      CountEntries:                  () => Cache!.Count,
                                      MaxEntries:                    1000
                                  );

            this.ListSettings   = new LocalAuthListCtrlr(
                                      Enabled:                       true,
                                      Available:                     true,
                                      ItemsPerMessage:               100,
                                      BytesPerMessage:               65536,
                                      DisablePostAuthorize:          false,
                                      SupportsExpiryDateTime:        true,
                                      CountEntries:                  () => LocalList.Count,
                                      MaxEntries:                    1000
                                  );

            this.Cache          = new AuthorizationCache<IdTokenInfo>(
                                      () => station.Now,
                                      idTokenInfo => idTokenInfo.Status == AuthorizationStatus.Accepted,
                                      idTokenInfo => idTokenInfo.CacheExpiryDateTime,
                                      LifeTime:     () => CacheSettings.LifeTime,
                                      Replacement:  () => CacheSettings.Policy == CacheEntryReplacementPolicy.LFU
                                                              ? CacheReplacement.LeastFrequentlyUsed
                                                              : CacheSettings.Policy == CacheEntryReplacementPolicy.FIFO
                                                                    ? CacheReplacement.FirstInFirstOut
                                                                    : CacheReplacement.LeastRecentlyUsed
                                  ) {
                                      MaxEntries = 1000
                                  };

            // What a cache knew that missed what the CSMS said since then, is not to be relied on.
            this.CacheSettings.OnEnabledSet += isEnabled => {
                if (!isEnabled)
                    Cache.Clear();
            };

        }

        #endregion


        #region (internal) AddComponents() / RemoveComponents()

        internal void AddComponents()
        {
            foreach (var component in new ComponentConfig[] { Settings, CacheSettings, ListSettings })
                if (!station.GetComponentConfigs(component.Name).Contains(component))
                    station.AddComponent(component);
        }

        internal void RemoveComponents()
        {
            foreach (var component in new ComponentConfig[] { Settings, CacheSettings, ListSettings })
                if (station.GetComponentConfigs(component.Name).Contains(component))
                    station.RemoveComponent(component.Name);
        }

        #endregion


        #region (private static) KeyOf(IdToken)

        /// <summary>
        /// The additional information of an identification token does not tell it from others (C01.FR.25).
        /// </summary>
        private static String KeyOf(IdToken IdToken)
            => $"{IdToken.Type} {IdToken.Value}";

        #endregion

        #region (internal) InTheCache(IdToken) / InTheList(IdToken) / Forget(IdToken)

        /// <summary>
        /// What the authorization cache knows about an identification token.
        /// </summary>
        internal IdTokenInfo? InTheCache(IdToken IdToken)

            => Cache.Entries.FirstOrDefault(entry => entry.IdToken == KeyOf(IdToken)).Info;

        /// <summary>
        /// What the local authorization list says about an identification token.
        /// </summary>
        internal IdTokenInfo? InTheList(IdToken IdToken)

            => LocalList.TryGet(KeyOf(IdToken), out var info)
                   ? info
                   : null;

        /// <summary>
        /// Know nothing about an identification token any more, except for what the list says.
        /// </summary>
        internal void Forget(IdToken IdToken)
            => Cache.Forget(KeyOf(IdToken));

        #endregion

        #region (private) TryGetKnown(IdToken, out Info, out IsFromTheList, out IsOutdated)

        /// <summary>
        /// What the station itself knows about an identification token. The list goes before the
        /// cache (C13.FR.01, C14.FR.01).
        /// </summary>
        private Boolean TryGetKnown(IdToken                                                              IdToken,
                                    [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out IdTokenInfo? Info,
                                    out Boolean                                                          IsFromTheList,
                                    out Boolean                                                          IsOutdated)
        {

            IsOutdated     = false;
            IsFromTheList  = HasAList && LocalList.Contains(KeyOf(IdToken));

            if (IsFromTheList && LocalList.TryGet(KeyOf(IdToken), out Info))
            {

                // C14.FR.05
                IsOutdated = ListSettings.SupportsExpiryDateTime == true &&
                             Info.CacheExpiryDateTime <= station.Now;

                return true;

            }

            Info = null;

            return HasACache && Cache.TryGet(KeyOf(IdToken), out Info);

        }

        #endregion


        #region (internal) KnownGroupOf(IdToken)

        /// <summary>
        /// The group of an identification token the station knows to be accepted: whoever is in the
        /// group of a transaction may end it without asking the CSMS (C09.FR.07, C09.FR.11).
        /// </summary>
        internal IdToken? KnownGroupOf(IdToken IdToken)

            => TryGetKnown(IdToken, out var info, out _, out var isOutdated) &&
              !isOutdated &&
               info.Status == AuthorizationStatus.Accepted
                   ? info.GroupIdToken
                   : null;

        #endregion

        #region (internal) IsMasterPass(GroupIdToken)

        /// <summary>
        /// Whether this is the group whose members end every transaction, and begin none (C16).
        /// </summary>
        internal Boolean IsMasterPass(IdToken? GroupIdToken)

            => !HasNone &&
                GroupIdToken is not null &&
                Settings.MasterPassGroupId is { Length: > 0 } masterPassGroupId &&
                String.Equals(GroupIdToken.Value, masterPassGroupId, StringComparison.OrdinalIgnoreCase);

        #endregion

        #region (internal) Authorize(IdToken, CancellationToken = default)

        /// <summary>
        /// Find out whether somebody may charge: by what the station knows, or by asking the CSMS.
        /// </summary>
        /// <returns>What is known about the identification token, or null when nobody could say something.</returns>
        internal async Task<IdTokenInfo?> Authorize(IdToken            IdToken,
                                                    CancellationToken  CancellationToken   = default)
        {

            var mayAsk     = HasNone || Settings.DisableRemoteAuthorization != true;
            var isOnline   = station.OCPP.IsConnectedTo(SourceRouting.CSMS);

            if (isOnline && mayAsk)
            {

                // C10.FR.11: Without LocalPreAuthorize, only the CSMS knows.
                if (!HasNone && Settings.LocalPreAuthorize == true &&
                    TryGetKnown(IdToken, out var known, out var isFromTheList, out var isOutdated) &&
                   !isOutdated)
                {

                    if (known.Status == AuthorizationStatus.Accepted)
                        return known;

                    // It may be another one meanwhile (C10.FR.03, C12.FR.05, C14.FR.03), unless
                    // nobody wants to know.
                    if ((isFromTheList
                             ? ListSettings. DisablePostAuthorize
                             : CacheSettings.DisablePostAuthorize) == true)
                    {
                        return known;
                    }

                }

                // No answer comes over a connection that is gone.
                using var waiting  = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken, station.Connectivity.WhileConnected);

                var       response = await station.Authorize(
                                               IdToken:            IdToken,
                                               CancellationToken:  waiting.Token
                                           );

                if (response.Result.ResultCode == ResultCode.OK)
                {

                    TheCSMSSaid(IdToken, response.IdTokenInfo);

                    // I08.FR.04
                    station.Tariffs?.TheCSMSSaid(
                        IdToken,
                        response.IdTokenInfo.Status == AuthorizationStatus.Accepted
                            ? response.Tariff
                            : null
                    );

                    return response.IdTokenInfo;

                }

                // It was asked, and has no answer. This is not the same as being offline.
                if (station.OCPP.IsConnectedTo(SourceRouting.CSMS))
                    return null;

                isOnline = false;

            }

            return WhatIsKnownOf(IdToken, isOnline);

        }

        #endregion

        #region (internal) AuthorizeAlone(IdToken) / (private) WhatIsKnownOf(IdToken, IsOnline)

        /// <summary>
        /// Find out whether somebody may charge while the CSMS cannot be asked.
        /// </summary>
        internal IdTokenInfo? AuthorizeAlone(IdToken IdToken)
            => WhatIsKnownOf(IdToken, station.OCPP.IsConnectedTo(SourceRouting.CSMS));


        private IdTokenInfo? WhatIsKnownOf(IdToken  IdToken,
                                           Boolean  IsOnline)
        {

            // An owner has to know this itself.
            if (HasNone)
                return null;

            var isKnown = TryGetKnown(IdToken, out var info, out _, out var hasExpired);

            // Online, and the CSMS does not want to be asked.
            if (IsOnline)
                return isKnown && !hasExpired
                           ? info
                           : null;

            if (isKnown)
            {

                // Known not to be accepted, which is not the same as unknown (C15.FR.08).
                if (info!.Status != AuthorizationStatus.Accepted)
                    return info;

                if (hasExpired)
                    return new IdTokenInfo(AuthorizationStatus.Expired);

                return Settings.LocalAuthorizeOffline == true
                           ? info
                           : null;

            }

            // Nothing of this gets into the cache: only the CSMS says something about it (C15.FR.01).
            return Settings.OfflineTxForUnknownIdEnabled == true
                       ? new IdTokenInfo(AuthorizationStatus.Accepted)
                       : null;

        }

        #endregion

        #region (internal) TheCSMSSaid(IdToken, IdTokenInfo)

        /// <summary>
        /// The CSMS said something about an identification token, in an AuthorizeResponse or in a
        /// TransactionEventResponse, and whatever this was is remembered (C10.FR.01, C10.FR.04, C10.FR.05).
        /// </summary>
        internal void TheCSMSSaid(IdToken      IdToken,
                                  IdTokenInfo  IdTokenInfo)
        {

            if (HasACache && IdToken.Type != IdTokenType.NoAuthorization)
            {
                Cache.Remember(KeyOf(IdToken), IdTokenInfo);
                station.Memory?.Save();
            }

        }

        #endregion


        #region (internal) ClearCache()

        /// <summary>
        /// The CSMS wants the station to forget everybody it knows (C11).
        /// </summary>
        /// <returns>False, where there is no authorization cache.</returns>
        internal Boolean ClearCache()
        {

            // C11.FR.04
            if (!HasACache)
                return false;

            Cache.Clear();
            station.Tariffs?.ForgetTheDrivers();
            station.Memory?.Save();

            return true;

        }

        #endregion

        #region (internal) VersionOfTheLocalList

        /// <summary>
        /// The version of the local authorization list, or 0 without one (D02.FR.03).
        /// </summary>
        internal UInt64 VersionOfTheLocalList

            => HasAList
                   ? LocalList.Version
                   : 0;

        #endregion

        #region (internal) UpdateTheLocalList(Request)

        /// <summary>
        /// The CSMS sends the local authorization list, or what has changed in it (D01).
        /// </summary>
        internal (SendLocalListStatus Status, StatusInfo? StatusInfo) UpdateTheLocalList(CSMS.SendLocalListRequest Request)
        {

            if (!HasAList)
                return (SendLocalListStatus.Failed,
                        new StatusInfo("NotEnabled", "There is no local authorization list!"));

            return LocalList.Update(
                       Request.UpdateType == UpdateTypes.Full,
                       Request.VersionNumber,
                       [.. Request.LocalAuthorizationList.Select(data => new LocalListEntry<IdTokenInfo>(
                                                                             KeyOf(data.IdToken),
                                                                             data.IdTokenInfo is not null,
                                                                             data.IdTokenInfo
                                                                         ))],
                       ListSettings.ItemsPerMessage ?? UInt32.MaxValue,
                       ListSettings.MaxEntries
                   ) switch {

                       LocalListUpdateResults.Accepted         => (SendLocalListStatus.Accepted, null),

                       // D01.FR.19
                       LocalListUpdateResults.VersionMismatch  => (SendLocalListStatus.VersionMismatch,
                                                                   null),

                       // D01.FR.18
                       LocalListUpdateResults.NoVersion        => (SendLocalListStatus.Failed,
                                                                   new StatusInfo("ValuePositiveOnly", "0 is no version of a list!")),

                       // D01.FR.06
                       LocalListUpdateResults.Duplicates       => (SendLocalListStatus.Failed,
                                                                   new StatusInfo("InvalidValue",      "An identification token is in there twice!")),

                       LocalListUpdateResults.NothingSaid      => (SendLocalListStatus.Failed,
                                                                   new StatusInfo("MissingParam",      "A full list needs an idTokenInfo for each identification token!")),

                       LocalListUpdateResults.TooManyAtOnce    => (SendLocalListStatus.Failed,
                                                                   new StatusInfo("TooManyElements",   $"There may be {ListSettings.ItemsPerMessage} identification tokens in one message at most!")),

                       _                                       => (SendLocalListStatus.Failed,
                                                                   new StatusInfo("OutOfStorage",      $"There is only room for {ListSettings.MaxEntries} identification tokens!"))

                   };

        }

        #endregion

    }

}
