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
    /// Which entry an authorization cache gives up first, when it is full.
    /// </summary>
    public enum CacheReplacement
    {

        /// <summary>
        /// The one that was not used for the longest time.
        /// </summary>
        LeastRecentlyUsed,

        /// <summary>
        /// The one that was used the least.
        /// </summary>
        LeastFrequentlyUsed,

        /// <summary>
        /// The one that came first.
        /// </summary>
        FirstInFirstOut

    }


    /// <summary>
    /// What a backend last said about identification tokens, as a charging station remembers it by
    /// itself (OCPP 2.1, C10 - C12; OCPP 1.6, 3.5.1). Nothing of OCPP but these rules is in it.
    /// </summary>
    /// <typeparam name="TInfo">What there is to know about an identification token.</typeparam>
    /// <param name="Now">The time.</param>
    /// <param name="IsAccepted">Whether somebody may charge with this.</param>
    /// <param name="ExpiryOf">When this is no longer true, if it says so.</param>
    /// <param name="WhenExpired">What an entry becomes that is no longer true, or null where it is removed.</param>
    /// <param name="LifeTime">How long an entry is true that does not say so itself, or null for ever.</param>
    /// <param name="Replacement">Which entry has to go, when there is no room for a new one.</param>
    public sealed class AuthorizationCache<TInfo>(Func<DateTimeOffset>          Now,
                                                  Func<TInfo, Boolean>          IsAccepted,
                                                  Func<TInfo, DateTimeOffset?>  ExpiryOf,
                                                  Func<TInfo, TInfo>?           WhenExpired   = null,
                                                  Func<TimeSpan?>?              LifeTime      = null,
                                                  Func<CacheReplacement>?       Replacement   = null)

        where TInfo : notnull

    {

        #region (class) Entry

        private sealed class Entry(UInt64 Added)
        {

            public required TInfo           Info         { get; set; }
            public required DateTimeOffset  Updated      { get; set; }
            public          UInt64          Added        { get; } = Added;
            public          UInt64          LastUsed     { get; set; } = Added;
            public          UInt64          TimesUsed    { get; set; }

        }

        #endregion

        #region Data

        private readonly Dictionary<String, Entry>  entries   = new (StringComparer.OrdinalIgnoreCase);
        private readonly Object                     itsLock   = new();
        private          UInt64                     counter;

        #endregion

        #region Properties

        /// <summary>
        /// How many identification tokens are remembered at most.
        /// </summary>
        public UInt32  MaxEntries    { get; init; } = 1000;

        /// <summary>
        /// How many identification tokens are remembered.
        /// </summary>
        public UInt32  Count
        {
            get
            {
                lock (itsLock)
                {
                    LetExpire();
                    return (UInt32) entries.Count;
                }
            }
        }

        #endregion


        #region Remember(IdToken, Info)

        /// <summary>
        /// The backend said something about an identification token, whether it accepted it or not.
        /// </summary>
        public void Remember(String  IdToken,
                             TInfo   Info)
        {
            lock (itsLock)
            {

                LetExpire();

                // It was outdated before it came in, so nobody shall rely on it (C10.FR.10).
                if (WhenExpired is null && ExpiryOf(Info) is DateTimeOffset expiry && expiry <= Now())
                {
                    entries.Remove(IdToken);
                    return;
                }

                if (entries.TryGetValue(IdToken, out var entry))
                {
                    entry.Info      = Info;
                    entry.Updated   = Now();
                    entry.LastUsed  = ++counter;
                    return;
                }

                if (MaxEntries == 0)
                    return;

                MakeRoom();

                entries.Add(IdToken, new Entry(++counter) {
                                         Info     = Info,
                                         Updated  = Now()
                                     });

            }
        }

        #endregion

        #region TryGet(IdToken, out Info)

        /// <summary>
        /// What the backend last said about an identification token somebody presents.
        /// </summary>
        public Boolean TryGet(String                                                          IdToken,
                              [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out TInfo?  Info)
        {
            lock (itsLock)
            {

                LetExpire();

                if (entries.TryGetValue(IdToken, out var entry))
                {

                    entry.LastUsed = ++counter;
                    entry.TimesUsed++;

                    Info = entry.Info;
                    return true;

                }

                Info = default;
                return false;

            }
        }

        #endregion

        #region Entries / Restore(IdToken, Info, Updated)

        /// <summary>
        /// What is remembered, and since when, in the order it came.
        /// </summary>
        public IReadOnlyList<(String IdToken, TInfo Info, DateTimeOffset Updated)> Entries
        {
            get
            {
                lock (itsLock)
                {
                    LetExpire();
                    return [.. entries.OrderBy(entry => entry.Value.Added).
                                       Select (entry => (entry.Key, entry.Value.Info, entry.Value.Updated))];
                }
            }
        }

        /// <summary>
        /// Remember what was remembered before: it does not get any younger.
        /// </summary>
        public void Restore(String          IdToken,
                            TInfo           Info,
                            DateTimeOffset  Updated)
        {
            lock (itsLock)
            {

                Remember(IdToken, Info);

                if (entries.TryGetValue(IdToken, out var entry))
                    entry.Updated = Updated;

            }
        }

        #endregion

        #region Forget(IdToken) / Clear()

        /// <summary>
        /// Remember nothing about an identification token any more.
        /// </summary>
        public Boolean Forget(String IdToken)
        {
            lock (itsLock)
                return entries.Remove(IdToken);
        }

        /// <summary>
        /// Remember nothing any more.
        /// </summary>
        public void Clear()
        {
            lock (itsLock)
                entries.Clear();
        }

        #endregion


        #region (private) IsExpired(Entry) / LetExpire()

        /// <summary>
        /// What an entry says about itself goes before the life time of all of them (C10.FR.08).
        /// </summary>
        private Boolean IsExpired(Entry Entry)

            => ExpiryOf(Entry.Info) is DateTimeOffset expiry
                   ? expiry <= Now()
                   : LifeTime?.Invoke() is TimeSpan lifeTime && Entry.Updated + lifeTime <= Now();

        private void LetExpire()
        {
            foreach (var (idToken, entry) in entries.Where(entry => IsExpired(entry.Value)).ToArray())
            {

                if (WhenExpired is null)
                    entries.Remove(idToken);

                else if (IsAccepted(entry.Info))
                    entry.Info = WhenExpired(entry.Info);

            }
        }

        #endregion

        #region (private) MakeRoom()

        /// <summary>
        /// Whoever may not charge goes first, and only then one of the others (C10.FR.07; OCPP 1.6, 3.5.1).
        /// </summary>
        private void MakeRoom()
        {

            if (entries.Count < MaxEntries)
                return;

            foreach (var (idToken, _) in entries.Where(entry => !IsAccepted(entry.Value.Info)).ToArray())
                entries.Remove(idToken);

            while (entries.Count >= MaxEntries)
                entries.Remove(
                    (Replacement?.Invoke() switch {
                         CacheReplacement.FirstInFirstOut      => entries.OrderBy(entry => entry.Value.Added),
                         CacheReplacement.LeastFrequentlyUsed  => entries.OrderBy(entry => entry.Value.TimesUsed).ThenBy(entry => entry.Value.LastUsed),
                         _                                     => entries.OrderBy(entry => entry.Value.LastUsed)
                     }).First().Key
                );

        }

        #endregion


    }

}
