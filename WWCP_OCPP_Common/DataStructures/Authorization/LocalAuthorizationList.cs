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

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What became of an update of a local authorization list.
    /// </summary>
    public enum LocalListUpdateResults
    {

        /// <summary>
        /// The list is as the backend wants it.
        /// </summary>
        Accepted,

        /// <summary>
        /// Only the changes were sent, and their version is not newer than the list.
        /// </summary>
        VersionMismatch,

        /// <summary>
        /// 0 is no version, but says that there is no list.
        /// </summary>
        NoVersion,

        /// <summary>
        /// An identification token is in there twice.
        /// </summary>
        Duplicates,

        /// <summary>
        /// A whole list has to say something about each of its identification tokens.
        /// </summary>
        NothingSaid,

        /// <summary>
        /// There are more identification tokens in one message than the station takes.
        /// </summary>
        TooManyAtOnce,

        /// <summary>
        /// There is no room for that many identification tokens.
        /// </summary>
        TooMany

    }


    /// <summary>
    /// One entry of an update of a local authorization list.
    /// </summary>
    /// <param name="IdToken">The identification token.</param>
    /// <param name="IsSaid">Whether there is something to know about it. When not, it is taken from the list.</param>
    /// <param name="Info">What there is to know about it.</param>
    public readonly record struct LocalListEntry<TInfo>(String   IdToken,
                                                        Boolean  IsSaid,
                                                        TInfo?   Info);


    /// <summary>
    /// A list of identification tokens that a backend maintains at a charging station
    /// (OCPP 2.1, D01 and D02; OCPP 1.6, 3.5.2). Nothing but its updates changes it (D01.FR.09).
    /// </summary>
    /// <typeparam name="TInfo">What there is to know about an identification token.</typeparam>
    /// <param name="AnEmptyListHasNoVersion">Whether the version of an empty list is 0 (OCPP 1.6, 5.10).</param>
    public sealed class LocalAuthorizationList<TInfo>(Boolean AnEmptyListHasNoVersion = false)

        where TInfo : notnull

    {

        #region Data

        private readonly Object                     itsLock   = new();
        private          Dictionary<String, TInfo>  entries   = new (StringComparer.OrdinalIgnoreCase);

        #endregion

        #region Properties

        /// <summary>
        /// The version of the list, or 0 where the backend has sent none yet.
        /// </summary>
        public UInt64  Version       { get; private set; }

        /// <summary>
        /// How many identification tokens are in the list.
        /// </summary>
        public UInt32  Count
        {
            get
            {
                lock (itsLock)
                    return (UInt32) entries.Count;
            }
        }

        #endregion


        #region Update(IsComplete, Version, Changes, MaxAtOnce, MaxEntries)

        /// <summary>
        /// Replace the list, or only what has changed. It stays as it is, unless all of this is possible.
        /// </summary>
        /// <param name="IsComplete">Whether this is the whole list, and not only what has changed.</param>
        /// <param name="Version">The version of the list afterwards.</param>
        /// <param name="Changes">The entries.</param>
        /// <param name="MaxAtOnce">How many entries may come at once.</param>
        /// <param name="MaxEntries">How many entries the list may have.</param>
        public LocalListUpdateResults Update(Boolean                                     IsComplete,
                                             UInt64                                      Version,
                                             IReadOnlyCollection<LocalListEntry<TInfo>>  Changes,
                                             UInt32                                      MaxAtOnce,
                                             UInt32                                      MaxEntries)
        {

            // Where an empty list has no version, 0 is the version of one.
            if (Version == 0 && !(AnEmptyListHasNoVersion && IsComplete && Changes.Count == 0))
                return LocalListUpdateResults.NoVersion;

            if (Changes.Count > MaxAtOnce)
                return LocalListUpdateResults.TooManyAtOnce;

            if (Changes.Select(change => change.IdToken).Distinct(StringComparer.OrdinalIgnoreCase).Count() < Changes.Count)
                return LocalListUpdateResults.Duplicates;

            if (IsComplete && Changes.Any(change => !change.IsSaid))
                return LocalListUpdateResults.NothingSaid;

            lock (itsLock)
            {

                if (!IsComplete && Version <= this.Version)
                    return LocalListUpdateResults.VersionMismatch;

                var updated = new Dictionary<String, TInfo>(
                                  IsComplete ? [] : entries,
                                  StringComparer.OrdinalIgnoreCase
                              );

                foreach (var change in Changes)
                {
                    if (change.IsSaid)
                        updated[change.IdToken] = change.Info!;
                    else
                        updated.Remove(change.IdToken);
                }

                if (updated.Count > MaxEntries)
                    return LocalListUpdateResults.TooMany;

                entries       = updated;
                this.Version  = AnEmptyListHasNoVersion && updated.Count == 0
                                    ? 0
                                    : Version;

                return LocalListUpdateResults.Accepted;

            }

        }

        #endregion

        #region Entries

        /// <summary>
        /// What is in the list.
        /// </summary>
        public IReadOnlyList<(String IdToken, TInfo Info)> Entries
        {
            get
            {
                lock (itsLock)
                    return [.. entries.Select(entry => (entry.Key, entry.Value))];
            }
        }

        #endregion

        #region TryGet(IdToken, out Info) / Contains(IdToken)

        /// <summary>
        /// What the list says about an identification token.
        /// </summary>
        public Boolean TryGet(String                                                          IdToken,
                              [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TInfo?  Info)
        {
            lock (itsLock)
                return entries.TryGetValue(IdToken, out Info);
        }

        /// <summary>
        /// Whether the list says something about an identification token.
        /// </summary>
        public Boolean Contains(String IdToken)
        {
            lock (itsLock)
                return entries.ContainsKey(IdToken);
        }

        #endregion

    }

}
