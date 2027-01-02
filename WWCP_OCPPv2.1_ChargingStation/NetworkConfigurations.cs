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
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The network connection profiles of a charging station that nobody else keeps: the CSMS sets
    /// them, says in which order they are tried, and the station connects with them when it boots
    /// (part 2, A05, B09 and B10).
    /// </summary>
    /// <remarks>
    /// The connection the station was given is the profile of its first configuration slot.
    /// A connection that is lost while the station runs is made anew here only where the station
    /// was booted by its simulator, and neither its client nor its owner does so.
    /// </remarks>
    public sealed class NetworkConfigurations
    {

        #region Data

        /// <summary>
        /// The configuration slots of a charging station (B09.FR.06: at least two).
        /// </summary>
        public static readonly String[]  SlotNames  = [ "1", "2", "3" ];

        private readonly TestChargingStationNode   station;
        private readonly NetworkConfiguration[]    slots;
        private readonly Object                    changes      = new();

        private          IWWCPWebSocketClient?     itsClient;
        private          NetworkConfigurationValues?  whatWorked;
        private          Boolean                   isKeptHere;
        private          Boolean                   isLost;
        private          CancellationTokenSource?  reconnecting;
        private          Int32                     connecting;

        #endregion

        #region Properties

        /// <summary>
        /// The configuration slots.
        /// </summary>
        public IEnumerable<NetworkConfiguration>  Slots
            => slots;

        /// <summary>
        /// The slot the station is connected with, or was the last time.
        /// </summary>
        public NetworkConfiguration?              Active    { get; private set; }

        /// <summary>
        /// The slots to connect with, the first one first.
        /// </summary>
        public NetworkConfiguration[]             Priority
            => [.. station.CommCtrlr.NetworkConfigurationPriority.
                       Select(name => slots.FirstOrDefault(slot => slot.Instance == name)).
                       OfType<NetworkConfiguration>()];

        /// <summary>
        /// Whether to connect anew when the station boots: with another slot than the one it is
        /// connected with, or as this one was set since (B10.FR.04), or as its connection is lost, or
        /// as there is a new certificate that has not been tried.
        /// </summary>
        public Boolean IsToConnectAnew

            => isKeptHere         &&
               Active is not null &&
               Priority.FirstOrDefault() is NetworkConfiguration first &&
               (first != Active || first.IsChanged || isLost || station.Certificates?.Kept.HasSomethingNew == true);

        /// <summary>
        /// Whether a connection is made here just now.
        /// </summary>
        internal Boolean IsConnecting
            => Volatile.Read(ref connecting) > 0;

        private SecurityProfiles CurrentProfile
            => station.SecurityCtrlr.SecurityProfile;

        #endregion

        #region Constructor(s)

        internal NetworkConfigurations(TestChargingStationNode ChargingStation)
        {

            this.station  = ChargingStation;

            this.slots    = [.. SlotNames.Select(name => new NetworkConfiguration(
                                                             Int32.Parse(name, CultureInfo.InvariantCulture),
                                                             () => CurrentProfile,
                                                             MayBeSet,
                                                             IsADowngrade
                                                         )) ];

        }

        #endregion


        #region (internal) KeepHere() / GiveWay()

        /// <summary>
        /// The network connection profiles are kept here.
        /// </summary>
        internal void KeepHere()
        {

            isKeptHere = true;

            foreach (var slot in slots)
                station.AddComponent(slot);

            station.CommCtrlr.    NetworkConfigurationPrioritySetter  = SetPriority;
            station.SecurityCtrlr.IdentityInUse                       = () => Active?.Values.Identity;
            station.SecurityCtrlr.OnCredentialsSet                    = CredentialsSet;

        }

        /// <summary>
        /// Somebody else keeps them.
        /// </summary>
        internal void GiveWay()
        {

            isKeptHere = false;

            foreach (var slot in slots)
                station.RemoveComponent(slot.Name, slot.Instance);

            station.CommCtrlr.    NetworkConfigurationPrioritySetter  = null;
            station.CommCtrlr.    ActiveNetworkProfile                = null;
            station.SecurityCtrlr.IdentityInUse                       = null;
            station.SecurityCtrlr.OnCredentialsSet                    = null;

        }

        #endregion


        #region (internal) Set(Request)

        /// <summary>
        /// Answer a SetNetworkProfile.
        /// </summary>
        internal SetNetworkProfileResponse Set(SetNetworkProfileRequest Request)
        {

            SetNetworkProfileResponse Rejected(String ReasonCode, String Why)
                => new (Request, SetNetworkProfileStatus.Rejected, new StatusInfo(ReasonCode, Why));

            var profile  = Request.NetworkConnectionProfile;
            var slot     = slots.FirstOrDefault(slot => slot.Slot == Request.ConfigurationSlot);

            // B09.FR.05
            if (slot is null)
                return Rejected("InvalidConfSlot", $"There is no configuration slot {Request.ConfigurationSlot}, only {String.Join(", ", SlotNames)}.");

            // B09.FR.04, B09.FR.31
            if (IsADowngrade(profile.SecurityProfile) is String downgrade)
                return Rejected("NoSecurityDowngrade", downgrade);

            if (profile.VPNConfiguration is not null || profile.APNConfiguration is not null)
                return Rejected("InvalidNetworkConf", "vpn, apn: This charging station has neither of them.");

            var url      = profile.CentralServiceURL.ToString();

            var values   = new NetworkConfigurationValues(
                               url,
                               profile.SecurityProfile,
                               profile.NetworkInterface.ToString(),
                               profile.Transport.AsText(),
                               profile.Version?.ToString() ?? "OCPP21",
                               (UInt32) Math.Max(1, profile.MessageTimeout.TotalSeconds),
                               profile.Identity,
                               profile.BasicAuthPassword
                           );

            // B09.FR.02
            if (NetworkConfiguration.WhatIsWrong(values, CurrentProfile) is String wrong)
                return Rejected("InvalidNetworkConf", wrong);

            // B09.FR.01, B09.FR.09
            lock (changes)
            {
                slot.Values     = values;
                slot.IsChanged  = true;
            }

            return new SetNetworkProfileResponse(Request, SetNetworkProfileStatus.Accepted);

        }

        #endregion

        #region (private) SetPriority(NewValue)

        /// <summary>
        /// Set which slots to connect with, and in which order.
        /// </summary>
        private ValueSetterResponse SetPriority(String? NewValue)
        {

            static ValueSetterResponse Rejected(String ReasonCode, String Why)
                => ValueSetterResponse.Rejected(null, ReasonCode, Why);

            var names = (NewValue ?? "").Split(',', StringSplitOptions.TrimEntries);

            if (names.FirstOrDefault(name => !SlotNames.Contains(name)) is String unknown)
                return Rejected("InvalidValue", $"There is no configuration slot '{unknown}', only {String.Join(", ", SlotNames)}.");

            if (names.Distinct().Count() != names.Length)
                return Rejected("InvalidValue", "A configuration slot can be there only once.");

            lock (changes)
            {

                var added = names.Except(station.CommCtrlr.NetworkConfigurationPriority).ToHashSet();

                // B09.FR.20: Whatever is only taken away or put into another order was fine before.
                foreach (var slot in slots.Where(slot => added.Contains(slot.Instance!)))
                {

                    // B09.FR.34, B10.FR.02
                    if (NetworkConfiguration.WhatIsWrong(slot.Values, CurrentProfile) is String wrong)
                        return Rejected("InvalidNetworkConf", $"Configuration slot {slot.Slot}: {wrong}");

                    var profile = slot.Values.SecurityProfile ?? CurrentProfile;

                    // A05.FR.08, A05.FR.09, A05.FR.10
                    if (IsADowngrade(profile) is String downgrade)
                        return Rejected("NoSecurityDowngrade", $"Configuration slot {slot.Slot}: {downgrade}");

                    if (WhatIsMissingFor(profile) is String missing)
                        return Rejected("InvalidNetworkConf", $"Configuration slot {slot.Slot}: {missing}");

                }

                station.CommCtrlr.NetworkConfigurationPriority = names;

                return ValueSetterResponse.Accepted(String.Join(",", names));

            }

        }

        #endregion

        #region (private) MayBeSet(Slot) / IsADowngrade(Profile) / WhatIsMissingFor(Profile)

        /// <summary>
        /// What the station may need the next moment is not changed value by value (B09.FR.22).
        /// </summary>
        private ValueSetterResponse? MayBeSet(NetworkConfiguration Slot)

            => station.CommCtrlr.NetworkConfigurationPriority.Contains(Slot.Instance)
                   ? ValueSetterResponse.Rejected(null,
                                                  "PriorityNetworkConf",
                                                  $"Configuration slot {Slot.Slot} is part of the NetworkConfigurationPriority: take it out of there first.")
                   : null;

        private String? IsADowngrade(SecurityProfiles Profile)
        {

            var current = CurrentProfile.AsNumber();
            var profile = Profile.       AsNumber();

            return profile >= current
                       ? null
                       : profile == 1
                             ? $"Security profile {current} is never lowered to 1."
                             : station.SecurityCtrlr.AllowSecurityProfileDowngrade == true
                                   ? null
                                   : $"Security profile {current} is not lowered to {profile}: AllowSecurityProfileDowngrade is false.";

        }

        private String? WhatIsMissingFor(SecurityProfiles Profile)
        {

            if (Profile.AsNumber() <= CurrentProfile.AsNumber())
                return null;

            // A05.FR.02
            if (!InstalledRoots().Any() && station.ConnectionToItsCSMS?.KnowsWhomToTrust != true)
                return $"Security profile {Profile.AsNumber()} needs a CSMSRootCertificate.";

            // A05.FR.03
            if (Profile == SecurityProfiles.SecurityProfile3         &&
                station.ConnectionToItsCSMS?.   HasACertificate != true &&
                station.Certificates?.Kept.     HasAValidOne    != true)
                return "Security profile 3 needs a ChargingStationCertificate.";

            return null;

        }

        private IEnumerable<X509Certificate2> InstalledRoots()

            => station.Certificates is not null
                   ? station.Certificates.Kept.Roots
                   : station.CertificateSources.
                       Installed([ InstallCertificateUse.CSMSRootCertificate.ToString() ]).
                       Select   (installed => installed.Certificate);

        #endregion

        #region (private) CredentialsSet(Name)

        /// <summary>
        /// The identity or the password of the station itself was set, and shall be used now
        /// (B09.FR.26, B09.FR.27).
        /// </summary>
        private void CredentialsSet(String Name)
        {

            lock (changes)
            {

                if (Active is null)
                    return;

                Active.Values     = Name == "Identity"
                                        ? Active.Values with { Identity          = null }
                                        : Active.Values with { BasicAuthPassword = null };

                Active.IsChanged  = true;

            }

            // A01.FR.11, A01.FR.12
            station.NoteSecurityChange($"The {Name} of this charging station was changed.");

        }

        #endregion


        #region (internal) WasConnected(Connection)

        /// <summary>
        /// The station was connected to its CSMS by somebody else than this.
        /// </summary>
        internal void WasConnected(ConnectionToACSMS Connection)
        {

            if (!isKeptHere)
                return;

            var url      = Connection.RemoteURL.ToString();

            url          = url.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ? "wss://" + url[8..] :
                           url.StartsWith("http://",  StringComparison.OrdinalIgnoreCase) ? "ws://"  + url[7..] : url;

            // The identity is no part of the URL of the CSMS.
            var name     = "/" + station.Id;
            url          = url.TrimEnd('/');

            if (url.EndsWith(name, StringComparison.Ordinal))
                url      = url[..^name.Length];

            var login    = Connection.Authentication as HTTPBasicAuthentication;

            var values   = new NetworkConfigurationValues(
                               url,
                               url.StartsWith("ws://", StringComparison.OrdinalIgnoreCase)
                                   ? SecurityProfiles.SecurityProfile1
                                   : Connection.HasACertificate
                                         ? SecurityProfiles.SecurityProfile3
                                         : SecurityProfiles.SecurityProfile2,
                               Identity:           login?.Username,
                               BasicAuthPassword:  login?.Password
                           );

            lock (changes)
            {

                var slot = Priority.FirstOrDefault(slot => slot.Values.URL == url)
                               ?? Active
                               ?? Priority.FirstOrDefault();

                if (slot is null)
                    return;

                slot.Values = values;
                IsActive(slot, values, Connection.Client);

            }

        }

        #endregion

        #region (private) IsActive(Slot, Values, Client)

        private void IsActive(NetworkConfiguration        Slot,
                              NetworkConfigurationValues  Values,
                              IWWCPWebSocketClient?       Client)
        {

            var profile                             = Values.SecurityProfile ?? CurrentProfile;

            // A05.FR.06: There is no way back.
            if (Active is not null && profile.AsNumber() > CurrentProfile.AsNumber())
            {

                foreach (var lower in slots.Where(slot => slot != Slot && slot.Values.SecurityProfile?.AsNumber() < profile.AsNumber()))
                    lower.Values = new NetworkConfigurationValues();

                station.CommCtrlr.NetworkConfigurationPriority  = [.. Priority.Where(slot => slot.Values.URL is not null).Select(slot => slot.Instance!)];

            }

            isLost                                  = false;
            Active                                  = Slot;
            Slot.IsChanged                          = Slot.Values != Values;
            whatWorked                              = Values;
            itsClient                               = Client;

            station.CommCtrlr.ActiveNetworkProfile  = Slot.Slot;
            station.SecurityCtrlr.SecurityProfile   = profile;

            // Lost before it was known here.
            if (Client is WebSocketClient { Networking.IsCompleted: true })
                WasLost(Client);

        }

        #endregion

        #region (internal) Connect(CancellationToken)

        /// <summary>
        /// Hang up, and connect with the slots in the order of their priority. When none of them
        /// works the last one that did is tried as well, and then all of them again: a station that
        /// gives up is a stranded one (B10.FR.03, B10.FR.04, B10.FR.06 - B10.FR.09).
        /// </summary>
        internal async Task Connect(CancellationToken CancellationToken)
        {

            StopReconnecting();

            await Connect(
                      () => [.. Priority.Select(slot => (slot, slot.Values)) ],
                      WaitFirst: false,
                      CancellationToken
                  );

        }

        #endregion

        #region (private) Connect(Slots, WaitFirst, CancellationToken)

        /// <summary>
        /// Connect with one of these slots.
        /// </summary>
        /// <param name="Slots">The slots, and what to connect with, the first one first.</param>
        /// <param name="WaitFirst">Whether to wait before the first attempt already.</param>
        private async Task Connect(Func<(NetworkConfiguration Slot, NetworkConfigurationValues Values)[]>  Slots,
                                   Boolean                                                                 WaitFirst,
                                   CancellationToken                                                       CancellationToken)
        {

            var hasNewCertificate = station.Certificates?.Kept.Renewed is not null;

            // As it was: the slot may say something else by now.
            var last       = Active;
            var lastValues = whatWorked;
            var waits      = WaitFirst ? 0 : -1;

            async Task<Boolean> Try(NetworkConfiguration Slot, NetworkConfigurationValues Values, Boolean WithTheNewCertificate)
            {

                if (waits >= 0)
                    await Task.Delay(BackOff(waits), station.Clock, CancellationToken);

                waits++;

                return await ConnectWith(Slot, Values, WithTheNewCertificate, CancellationToken);

            }

            Interlocked.Increment(ref connecting);

            try
            {

                // B10.FR.06
                if (Interlocked.Exchange(ref itsClient, null) is IWWCPWebSocketClient client)
                    await station.DisconnectClient(client, "The charging station connects anew.");

                // B10.FR.08 with A02.FR.28: a new certificate and the old one take turns.
                for (var withTheNewOne = hasNewCertificate; ; withTheNewOne = hasNewCertificate && !withTheNewOne)
                {

                    var slots = Slots();

                    foreach (var (slot, values) in slots)
                        for (var attempt = 0; attempt < station.CommCtrlr.NetworkProfileConnectionAttempts; attempt++)
                            if (await Try(slot, values, withTheNewOne))
                                return;

                    // B10.FR.07, with the old certificate (A02.FR.28)
                    if (last       is not null &&
                        lastValues is not null &&
                       (withTheNewOne || !slots.Contains((last, lastValues))) &&
                        await Try(last, lastValues, WithTheNewCertificate: false))
                    {
                        return;
                    }

                    // Nothing was tried: do not run in circles.
                    if (slots.Length == 0 && (last is null || lastValues is null))
                        await Task.Delay(BackOff(waits < 0 ? 0 : waits), station.Clock, CancellationToken);

                }

            }
            finally
            {
                Interlocked.Decrement(ref connecting);
            }

        }

        #endregion

        #region (internal) WasLost(Client)

        /// <summary>
        /// The connection to the CSMS was lost: connect anew, first the way that worked, and then
        /// with the other slots (part 4, 5.3; B10.FR.03, B10.FR.08, B10.FR.09).
        /// </summary>
        internal void WasLost(IWWCPWebSocketClient Client)
        {

            lock (changes)
            {

                if (!isKeptHere                                                    ||
                    !ReferenceEquals(Client, itsClient)                            ||
                     Client is WebSocketClient { ReconnectPolicy: not null }       ||
                     Active is null                                                ||
                     whatWorked is null)
                {
                    return;
                }

                isLost = true;

                // Whoever boots the station another way connects it as well.
                if (!station.Simulator.HasBooted || station.Simulator.ConnectAnew is not null)
                    return;

            }

            ConnectAgain(WaitFirst: true);

        }

        #endregion

        #region (internal) ShowTheNewCertificate() / (private) ConnectAgain(WaitFirst) / (internal) StopReconnecting()

        /// <summary>
        /// The station has a new certificate: hang up, and connect with it (A02.FR.08).
        /// </summary>
        internal Task ShowTheNewCertificate()
        {

            if (isKeptHere && station.Simulator.ConnectAnew is null)
                ConnectAgain(WaitFirst: false);

            return Task.CompletedTask;

        }

        /// <summary>
        /// Connect the way that worked, and then with the other slots.
        /// </summary>
        private void ConnectAgain(Boolean WaitFirst)
        {

            CancellationTokenSource     thisTime;
            NetworkConfiguration        before;
            NetworkConfigurationValues  valuesBefore;

            lock (changes)
            {

                if (Active is null || whatWorked is null)
                    return;

                reconnecting?.Cancel();
                reconnecting  = thisTime = new CancellationTokenSource();
                before        = Active;
                valuesBefore  = whatWorked;

            }

            _ = Task.Run(async () => {
                    try
                    {

                        await Connect(
                                  () => [ (before, valuesBefore),
                                          .. Priority.Where (slot => slot != before).
                                                      Select(slot => (slot, slot.Values)) ],
                                  WaitFirst,
                                  thisTime.Token
                              );

                        // B10.FR.10
                        if (Active != before && !station.Simulator.IsBooting)
                            await station.Simulator.RegisterAnew();

                        await station.Connectivity.BackOnline();

                    }
                    catch (OperationCanceledException) when (thisTime.IsCancellationRequested)
                    { }
                    catch (Exception e)
                    {
                        DebugX.LogException(e, $"{nameof(NetworkConfigurations)}.{nameof(ConnectAgain)}");
                    }
                });

        }

        /// <summary>
        /// Whatever was lost stays lost, until the station boots.
        /// </summary>
        internal void StopReconnecting()
        {
            lock (changes)
                reconnecting?.Cancel();
        }

        #endregion

        #region (private) ConnectWith(Slot, Values, CancellationToken)

        private async Task<Boolean> ConnectWith(NetworkConfiguration        Slot,
                                                NetworkConfigurationValues  Values,
                                                Boolean                     WithTheNewCertificate,
                                                CancellationToken           CancellationToken)
        {

            CancellationToken.ThrowIfCancellationRequested();

            if (station.ConnectionToItsCSMS is not ConnectionToACSMS before ||
                NetworkConfiguration.WhatIsWrong(Values, CurrentProfile) is not null)
            {
                return false;
            }

            // B09.FR.16, B09.FR.18
            var profile   = Values.SecurityProfile   ?? CurrentProfile;
            var identity  = Values.Identity          ?? station.SecurityCtrlr.Identity ?? station.Id.ToString();
            var password  = Values.BasicAuthPassword ?? station.SecurityCtrlr.BasicAuthPassword;

            var kept      = station.Certificates;
            var withOne   = profile == SecurityProfiles.SecurityProfile3;
            var own       = withOne
                                ? WithTheNewCertificate
                                      ? kept?.Kept.Renewed
                                      : kept?.Kept.InUse
                                : null;

            try
            {

                // M05.FR.14 - M05.FR.16: an old root certificate is for the CSMS it was good for.
                foreach (var roots in kept?.Kept.RootsToTry(Values.URL == whatWorked?.URL) ?? [ [.. InstalledRoots()] ])
                {

                    var (isConnected, client) = await before.ConnectTo(
                                                          new HowToConnect(
                                                              URL.Parse($"{Values.URL!.TrimEnd('/')}/{Uri.EscapeDataString(identity)}"),
                                                              password is not null && !withOne
                                                                  ? HTTPBasicAuthentication.Create(identity, password)
                                                                  : null,
                                                              withOne,
                                                              roots,
                                                              NoOtherRoots:  kept is not null && roots.Length > 0,
                                                              Certificate:   own
                                                          ),
                                                          CancellationToken
                                                      );

                    if (isConnected)
                    {

                        lock (changes)
                            IsActive(Slot, Values, client);

                        if (kept is not null)
                        {

                            if (profile != SecurityProfiles.SecurityProfile1)
                                await kept.Kept.RootsWorked(roots);

                            if (withOne)
                                await kept.Worked(WithTheNewCertificate);

                        }

                        return true;

                    }

                    // Nobody comes back to it, and it does not try again by itself.
                    if (client is not null)
                        await station.DisconnectClient(client);

                }

            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                DebugX.LogException(e, $"{nameof(NetworkConfigurations)}.{nameof(ConnectWith)}({Values})");
            }

            return false;

        }

        #endregion

        #region (private) BackOff(Failures)

        /// <summary>
        /// How long to wait after so many failures (part 4, 5.3).
        /// </summary>
        private TimeSpan BackOff(Int32 Failures)
        {

            var commCtrlr = station.CommCtrlr;

            return (commCtrlr.RetryBackOffWaitMinimum ?? TimeSpan.FromSeconds(1)) *
                        Math.Pow(2, Math.Min(Math.Min(Failures, 16), commCtrlr.RetryBackOffRepeatTimes ?? 5)) +
                   (commCtrlr.RetryBackOffRandomRange ?? TimeSpan.Zero) * Random.Shared.NextDouble();

        }

        #endregion

    }


    /// <summary>
    /// How a charging station was connected to its CSMS, and how to connect it to another one the
    /// same way.
    /// </summary>
    /// <param name="RemoteURL">The URL that was connected to.</param>
    /// <param name="Authentication">The login that was used.</param>
    /// <param name="HasACertificate">Whether the charging station has a TLS client certificate.</param>
    /// <param name="KnowsWhomToTrust">Whether the certificate of the CSMS is checked against something of its own.</param>
    /// <param name="Client">The client of the connection.</param>
    /// <param name="ConnectTo">Connect once more, and say whether this worked.</param>
    public sealed record ConnectionToACSMS(URL                    RemoteURL,
                                           IHTTPAuthentication?   Authentication,
                                           Boolean                HasACertificate,
                                           Boolean                KnowsWhomToTrust,
                                           IWWCPWebSocketClient?  Client,
                                           Func<HowToConnect,
                                                CancellationToken,
                                                Task<(Boolean, IWWCPWebSocketClient?)>>  ConnectTo);

}
