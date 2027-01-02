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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// Who may charge at a <see cref="TestChargePointNode"/>: what its local authorization list and
    /// its authorization cache say, and when its central system has to be asked (OCPP 1.6, 3.5).
    /// </summary>
    /// <remarks>
    /// A charge point has an authorization cache when it has the configuration key
    /// AuthorizationCacheEnabled, and a local authorization list when it has LocalAuthListEnabled:
    /// this is how it reports them (3.5.1, 3.5.2). A node whose owner starts its transactions
    /// itself has neither.
    ///
    /// Both survive a reset of the simulated charge point, and the end of the process where the
    /// charge point has a <see cref="ChargePointMemory"/>.
    /// </remarks>
    public sealed class ChargePointAuthorization
    {

        #region Data

        private readonly TestChargePointNode  chargePoint;

        #endregion

        #region Properties

        /// <summary>
        /// What the central system last said about identification tags (3.5.1).
        /// </summary>
        public AuthorizationCache<IdTagInfo>      Cache        { get; }

        /// <summary>
        /// The identification tags the central system maintains at the charge point (3.5.2).
        /// </summary>
        public LocalAuthorizationList<IdTagInfo>  LocalList    { get; } = new (AnEmptyListHasNoVersion: true);

        #endregion

        #region Constructor(s)

        internal ChargePointAuthorization(TestChargePointNode ChargePoint)
        {

            this.chargePoint  = ChargePoint;

            this.Cache        = new AuthorizationCache<IdTagInfo>(
                                    () => chargePoint.Now,
                                    idTagInfo => idTagInfo.Status == AuthorizationStatus.Accepted,
                                    idTagInfo => idTagInfo.ExpiryDate,
                                    idTagInfo => new IdTagInfo(
                                                     AuthorizationStatus.Expired,
                                                     idTagInfo.ExpiryDate,
                                                     idTagInfo.ParentIdTag
                                                 ),
                                    Replacement:  () => CacheReplacement.FirstInFirstOut
                                );

        }

        #endregion


        #region The configuration keys

        private Boolean HasNone
            => chargePoint.OnRemoteStartTransactionByOwner is not null;

        private Boolean Is(String Key)

            => Boolean.TryParse(chargePoint.ValueOf(Key), out var yes) && yes;

        private UInt32 LimitOf(String Key)

            => UInt32.TryParse(chargePoint.ValueOf(Key), CultureInfo.InvariantCulture, out var limit)
                   ? limit
                   : UInt32.MaxValue;


        private Boolean HasACache
        {
            get
            {

                var hasACache = !HasNone && Is(ConfigurationKey.Keys.AuthorizationCacheEnabled);

                // What it knew would miss what the central system says from now on.
                if (!hasACache)
                    Cache.Clear();

                return hasACache;

            }
        }

        private Boolean HasAList
            => !HasNone && Is(ConfigurationKey.Keys.LocalAuthListEnabled);

        #endregion

        #region (private) TryGetKnown(IdTag, out Info, out IsOutdated)

        /// <summary>
        /// What the charge point itself knows about an identification tag. The list goes before
        /// the cache (3.5.3).
        /// </summary>
        private Boolean TryGetKnown(IdToken        IdTag,
                                    out IdTagInfo  Info,
                                    out Boolean    IsOutdated)
        {

            if (HasAList && LocalList.TryGet(IdTag.ToString(), out Info))
            {
                IsOutdated = Info.ExpiryDate <= chargePoint.Now;
                return true;
            }

            Info        = default;
            IsOutdated  = false;

            return HasACache && Cache.TryGet(IdTag.ToString(), out Info);

        }

        #endregion


        #region (internal) KnownParentOf(IdTag)

        /// <summary>
        /// The group of an identification tag the charge point knows to be accepted: whoever is in
        /// the group of a transaction may end it without asking the central system (4.1).
        /// </summary>
        internal IdToken? KnownParentOf(IdToken IdTag)

            => TryGetKnown(IdTag, out var info, out var isOutdated) &&
              !isOutdated &&
               info.Status == AuthorizationStatus.Accepted
                   ? info.ParentIdTag
                   : null;

        #endregion

        #region (internal) Authorize(IdTag, CancellationToken = default)

        /// <summary>
        /// Find out whether somebody may charge: by what the charge point knows, or by asking the
        /// central system.
        /// </summary>
        /// <returns>What is known about the identification tag, or null when nobody could say something.</returns>
        internal async Task<IdTagInfo?> Authorize(IdToken            IdTag,
                                                  CancellationToken  CancellationToken   = default)
        {

            var centralSystem = SourceRouting.To(NetworkingNode_Id.CentralSystem);

            if (chargePoint.OCPP.IsConnectedTo(centralSystem))
            {

                // Whoever is not accepted may be so meanwhile (3.5.1).
                if (Is(ConfigurationKey.Keys.LocalPreAuthorize)            &&
                    TryGetKnown(IdTag, out var known, out var isOutdated) &&
                   !isOutdated                                            &&
                    known.Status == AuthorizationStatus.Accepted)
                {
                    return known;
                }

                // No answer comes over a connection that is gone.
                using var waiting  = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken, chargePoint.Connectivity.WhileConnected);

                var       response = await chargePoint.Authorize(
                                               IdTag:              IdTag,
                                               CancellationToken:  waiting.Token
                                           );

                if (response.Result.ResultCode == ResultCode.OK)
                {
                    await TheCentralSystemSaid(IdTag, response.IdTagInfo);
                    return response.IdTagInfo;
                }

                // It was asked, and has no answer. This is not the same as being offline.
                if (chargePoint.OCPP.IsConnectedTo(centralSystem))
                    return null;

            }

            // An owner has to know this itself.
            if (HasNone)
                return null;

            if (TryGetKnown(IdTag, out var info, out var hasExpired))
            {

                // Known not to be accepted, which is not the same as unknown (3.5.4).
                if (info.Status != AuthorizationStatus.Accepted)
                    return info;

                if (hasExpired)
                    return new IdTagInfo(AuthorizationStatus.Expired);

                return Is(ConfigurationKey.Keys.LocalAuthorizeOffline)
                           ? info
                           : null;

            }

            return Is(ConfigurationKey.Keys.AllowOfflineTxForUnknownId)
                       ? new IdTagInfo(AuthorizationStatus.Accepted)
                       : null;

        }

        #endregion

        #region (internal) TheCentralSystemSaid(IdTag, IdTagInfo)

        /// <summary>
        /// The central system said something about an identification tag, in an Authorize.conf, a
        /// StartTransaction.conf or a StopTransaction.conf. The cache remembers whatever this was,
        /// unless the identification tag is in the list (3.5.3): where this says something else,
        /// the central system has to know (3.5.2).
        /// </summary>
        internal async Task TheCentralSystemSaid(IdToken    IdTag,
                                                 IdTagInfo  IdTagInfo)
        {

            if (HasAList && LocalList.TryGet(IdTag.ToString(), out var listed))
            {

                // Whoever is charging somewhere else is valid all the same.
                static Boolean isValid(IdTagInfo info)
                    => info.Status is AuthorizationStatus.Accepted or AuthorizationStatus.ConcurrentTx;

                if (isValid(listed) != isValid(IdTagInfo))
                    await chargePoint.SendStatusNotification(
                              ConnectorId:      Connector_Id.Parse(0),
                              Status:           chargePoint.Transactions.StatusOfTheChargePoint,
                              ErrorCode:        ChargePointErrorCodes.LocalListConflict,
                              StatusTimestamp:  chargePoint.Now
                          );

            }

            else if (HasACache)
            {
                Cache.Remember(IdTag.ToString(), IdTagInfo);
                chargePoint.Memory?.Save();
            }

        }

        #endregion


        #region (internal) ClearCache()

        /// <summary>
        /// The central system wants the charge point to forget everybody it knows (5.4).
        /// </summary>
        internal ClearCacheStatus ClearCache()
        {

            if (!HasACache)
                return ClearCacheStatus.Rejected;

            Cache.Clear();
            chargePoint.Memory?.Save();

            return ClearCacheStatus.Accepted;

        }

        #endregion

        #region (internal) VersionOfTheLocalList

        /// <summary>
        /// The version of the local authorization list: 0 while it is empty, and -1 without one (5.10).
        /// </summary>
        internal Int64 VersionOfTheLocalList

            => HasAList
                   ? (Int64) LocalList.Version
                   : -1;

        #endregion

        #region (internal) UpdateTheLocalList(Request)

        /// <summary>
        /// The central system sends the local authorization list, or what has changed in it (5.15).
        /// </summary>
        internal UpdateStatus UpdateTheLocalList(SendLocalListRequest Request)
        {

            if (!HasAList)
                return UpdateStatus.NotSupported;

            var result = LocalList.Update(
                             Request.UpdateType == UpdateTypes.Full,
                             Request.ListVersion,
                             [.. Request.LocalAuthorizationList.Select(data => new LocalListEntry<IdTagInfo>(
                                                                                   data.IdTag.ToString(),
                                                                                   data.IdTagInfo.HasValue,
                                                                                   data.IdTagInfo ?? default
                                                                               ))],
                             LimitOf(ConfigurationKey.Keys.SendLocalListMaxLength),
                             LimitOf(ConfigurationKey.Keys.LocalAuthListMaxLength)
                         );

            chargePoint.Memory?.Save();

            return result switch {
                       LocalListUpdateResults.Accepted         => UpdateStatus.Accepted,
                       LocalListUpdateResults.VersionMismatch  => UpdateStatus.VersionMismatch,
                       _                                       => UpdateStatus.Failed
                   };

        }

        #endregion

    }

}
