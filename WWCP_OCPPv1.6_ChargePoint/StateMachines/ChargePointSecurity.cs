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

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.OCPPv1_6.CS;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// The security of the connection of a charge point, where it takes care of it itself: its
    /// certificates, its AuthorizationKey and its security profile (OCPP 1.6 security white paper,
    /// edition 3, A01 - A03, A05 and M03 - M05).
    /// </summary>
    /// <remarks>
    /// See <see cref="TestChargePointNode.KeepsItsCertificates"/>. After a change the charge point
    /// connects anew by itself, and goes back to what has worked before when it has to.
    /// </remarks>
    public sealed class ChargePointSecurity
    {

        #region Data

        /// <summary>
        /// How many characters the certificates of a CertificateSigned may have together.
        /// </summary>
        internal const  UInt16                    MaxCertificateChainSize   = 10000;

        /// <summary>
        /// How often to look whether the certificate expires.
        /// </summary>
        private static readonly TimeSpan          LookEvery                 = TimeSpan.FromHours(1);

        private const   String                    TypeOfTheRoot             = "CentralSystemRootCertificate";
        private const   String                    ForTheChargePoint         = "ChargePointCertificate";

        private readonly TestChargePointNode      chargePoint;
        private readonly String?                  file;
        private readonly Lock                     gate                      = new();
        private readonly ITimer                   looking;

        private          ConnectionToItsCentralSystem?  connection;
        private          IWWCPWebSocketClient?    client;
        private          X509Certificate2?        given;
        private          String?                  authorizationKey;
        private          Byte?                    remembered;
        private          Byte?                    before;
        private          String?                  renewing;
        private          CancellationTokenSource? connecting;

        #endregion

        #region Properties

        /// <summary>
        /// The certificates themselves.
        /// </summary>
        public OwnCertificates  Kept               { get; }

        /// <summary>
        /// The security profile of the connection, or 0 where there is no security at all.
        /// </summary>
        public Byte             SecurityProfile    { get; private set; }

        /// <summary>
        /// Whether something has changed the next connection will be different by.
        /// </summary>
        internal Boolean        IsToConnectAnew    { get; private set; }

        #endregion

        #region Constructor(s)

        internal ChargePointSecurity(TestChargePointNode  ChargePoint,
                                     Boolean              AdditionalRootCertificateCheck,
                                     UInt16               MaxCertificates,
                                     String?              Directory)
        {

            this.chargePoint  = ChargePoint;
            this.file         = Directory is not null
                                    ? Path.Combine(Directory, "security.json")
                                    : null;

            this.Kept         = new OwnCertificates(
                                    () => ChargePoint.Now,
                                    ChargePoint.CertificateSources,
                                    TypeOfTheRoot,
                                    ForTheChargePoint,
                                    AdditionalRootCertificateCheck,
                                    MaxCertificates,
                                    Directory
                                );

            this.looking      = ChargePoint.Clock.CreateTimer(
                                    _ => InTheBackground(RenewWhatExpires),
                                    null,
                                    LookEvery,
                                    LookEvery
                                );

            Restore();

        }

        #endregion


        #region (internal) HowItConnects(How, Certificate, Roots)

        /// <summary>
        /// The charge point is about to be connected by somebody: what it got from its central system since
        /// is newer than what it is given.
        /// </summary>
        /// <param name="How">How it is to be connected.</param>
        /// <param name="Certificate">The certificate it is given, if any.</param>
        /// <param name="Roots">The root certificates it is given.</param>
        internal async Task<HowToConnect> HowItConnects(HowToConnect                   How,
                                                        X509Certificate2?              Certificate,
                                                        IEnumerable<X509Certificate2>  Roots)
        {

            given            = Certificate;

            await Kept.TakeOver(Roots);

            SecurityProfile  = Math.Max(
                                   remembered ?? 0,
                                   IsOverTLS(How.URL)
                                       ? How.WithCertificate
                                             ? (Byte) 3
                                             : (Byte) 2
                                       : How.Login is not null
                                             ? (Byte) 1
                                             : (Byte) 0
                               );

            return HowToConnectWith(
                       How.URL,
                       How.Login,
                       SecurityProfile,
                       Kept.Renewed ?? Kept.InUse,
                       Kept.Roots
                   );

        }

        /// <summary>
        /// The charge point was connected.
        /// </summary>
        /// <param name="Connection">How, and how to do this again.</param>
        /// <param name="Client">The client.</param>
        /// <param name="How">What was different.</param>
        internal async Task WasConnected(ConnectionToItsCentralSystem  Connection,
                                         IWWCPWebSocketClient?         Client,
                                         HowToConnect                  How)
        {

            lock (gate)
            {
                connecting?.Cancel();
                connection  = Connection;
                client      = Client;
            }

            await Worked(How);

        }

        #endregion

        #region (private) HowToConnectWith(...) / IsOverTLS(URL) / URLFor(URL, SecurityProfile)

        private HowToConnect HowToConnectWith(URL                   RemoteURL,
                                              IHTTPAuthentication?  Login,
                                              Byte                  Profile,
                                              OwnCertificate?       Certificate,
                                              X509Certificate2[]    Roots)

            => new (
                   URLFor(RemoteURL, Profile),
                   Profile is 1 or 2
                       ? authorizationKey is not null
                             ? HTTPBasicAuthentication.Create(
                                   (Login as HTTPBasicAuthentication)?.Username ?? chargePoint.Id.ToString(),
                                   authorizationKey
                               )
                             : Login
                       : null,
                   Profile == 3,
                   Profile >= 2 ? Roots : [],
                   NoOtherRoots:  Roots.Length > 0,
                   Certificate:   Profile == 3 ? Certificate : null
               );

        private static Boolean IsOverTLS(URL RemoteURL)
            => RemoteURL.Scheme == URIScheme.https || RemoteURL.Scheme == URIScheme.wss;

        /// <summary>
        /// The white paper knows no other URL for another security profile: it is the same one, with TLS.
        /// </summary>
        private static URL URLFor(URL RemoteURL, Byte Profile)
        {

            if (Profile < 2 || IsOverTLS(RemoteURL))
                return RemoteURL;

            var text = RemoteURL.ToString();

            return URL.Parse("wss" + text[text.IndexOf("://", StringComparison.Ordinal)..]);

        }

        #endregion


        #region (internal) WhatItCanBe(...) / SetAuthorizationKey(NewKey) / SetSecurityProfile(NewProfile)

        /// <summary>
        /// The given AuthorizationKey, or null when it can not be this: it has at least 16 octets, or
        /// 32 to 40 hexadecimal digits where these are what is sent.
        /// </summary>
        internal String? AuthorizationKeyFrom(String Text)

            => Text.Length is >= 16 and <= 40                      &&
               Text.All(character => character is > ' ' and <= '~') &&
              (!chargePoint.SendAuthorizationKeyAsOctets           ||
                Text.Length >= 32 && Text.Length % 2 == 0 && Text.All(Char.IsAsciiHexDigit))
                   ? Text
                   : null;

        internal void SetAuthorizationKey(String NewKey)
        {

            authorizationKey  = NewKey;
            IsToConnectAnew   = SecurityProfile is 1 or 2;

            Save();

            // A01.FR.11, A01.FR.12: that it has changed, and not to what.
            Note("The AuthorizationKey has changed.");

        }

        /// <summary>
        /// The given security profile, or null when the charge point can not change to it (A05.FR.01 - A05.FR.05).
        /// </summary>
        internal String? SecurityProfileFrom(String Text)

            => Byte.TryParse(Text, out var profile)                                                          &&
               profile is >= 1 and <= 3                                                                      &&
               profile > SecurityProfile                                                                     &&
              (profile == 3 || authorizationKey is not null || connection?.Login is HTTPBasicAuthentication) &&
              (profile == 1 || Kept.Roots.Any(root => IsValid(root)))                                        &&
              (profile <  3 || Kept.HasAValidOne || IsValid(given))
                   ? profile.ToString()
                   : null;

        private Boolean IsValid(X509Certificate2? Certificate)

            => Certificate is not null                 &&
               Certificate.NotBefore <= chargePoint.Now &&
               Certificate.NotAfter  >  chargePoint.Now;

        internal void SetSecurityProfile(String NewProfile)
        {

            before          ??= SecurityProfile;
            SecurityProfile   = Byte.Parse(NewProfile);
            IsToConnectAnew   = true;

            Note($"The security profile has changed to {NewProfile}.");

        }

        #endregion

        #region (internal) AskFor() / Take(Request, AfterTheResponse)

        /// <summary>
        /// Whether the charge point can ask for a certificate: it has to know for whom it works (A02.FR.13).
        /// </summary>
        internal Boolean CanAsk
            => chargePoint.ValueOf(ConfigurationKey.Keys.CpoName) is { Length: > 0 };

        /// <summary>
        /// Make a new key, and ask the central system for its certificate (A02.FR.02, A02.FR.03). It is asked once:
        /// "It is NOT RECOMMENDED to let the Charge Point retry".
        /// </summary>
        internal async Task AskFor()
        {

            var asked     = Kept.AskFor(
                                ForTheChargePoint,
                                chargePoint.ChargePointSerialNumber ?? chargePoint.Id.ToString(),
                                chargePoint.ValueOf(ConfigurationKey.Keys.CpoName) ?? "",
                                TypeOfTheRoot,
                                ECCurve.NamedCurves.nistP256
                            );

            var response  = await chargePoint.SignCertificate(asked.SigningRequest);

            if (response.Result.ResultCode != ResultCode.OK || response.Status != GenericStatus.Accepted)
            {

                Kept.Forget(asked);

                // Nobody has heard of it: another time.
                if (response.Result.ResultCode != ResultCode.OK)
                    renewing = null;

            }

        }

        /// <summary>
        /// Answer a CertificateSigned, and use the certificate when it is good.
        /// </summary>
        /// <param name="Request">The request.</param>
        /// <param name="AfterTheResponse">What to do once it is answered.</param>
        internal CertificateSignedResponse Take(CertificateSignedRequest  Request,
                                                Action<Func<Task>>        AfterTheResponse)
        {

            if (Request.CertificateChain.TextLength > MaxCertificateChainSize)
                return new CertificateSignedResponse(Request, CertificateSignedStatus.Rejected);

            var isShown          = SecurityProfile == 3;
            var (answer, asked)  = Kept.Take(Request.CertificateChain, null, isShown);

            if (answer.Status != CertificateAnswerStatus.Accepted)
            {

                // A02.FR.07; one that nobody has asked for is only refused.
                if (asked is not null)
                    AfterTheResponse(() => chargePoint.QueueSecurityEventAsync(
                                               SecurityEvent.InvalidChargePointCertificate,
                                               answer.AdditionalInfo
                                           ));

                return new CertificateSignedResponse(Request, CertificateSignedStatus.Rejected);

            }

            Note("There is a new charge point certificate.");

            // A02.FR.08
            if (isShown)
                AfterTheResponse(ConnectAnew);

            return new CertificateSignedResponse(Request, CertificateSignedStatus.Accepted);

        }

        #endregion

        #region (internal) RenewWhatExpires()

        /// <summary>
        /// Ask for a new certificate a month before the old one expires (A03.FR.02).
        /// </summary>
        internal async Task RenewWhatExpires()
        {

            if (!chargePoint.IsAccepted || !chargePoint.Connectivity.IsOnline || !CanAsk)
                return;

            if (Kept.ToBeRenewed(given).Select(found => found.Certificate).FirstOrDefault() is X509Certificate2 certificate &&
                Interlocked.Exchange(ref renewing, certificate.Thumbprint) != certificate.Thumbprint)
            {
                await AskFor();
            }

        }

        private static void InTheBackground(Func<Task> What)

            => _ = Task.Run(async () => {
                       try
                       {
                           await What();
                       }
                       catch (Exception e)
                       {
                           DebugX.LogException(e, nameof(ChargePointSecurity));
                       }
                   });

        #endregion


        #region (internal) WasLost(Client) / ConnectAnew()

        /// <summary>
        /// The connection is gone. Its client may come back by itself, but it knows only what there
        /// was when it was made.
        /// </summary>
        internal void WasLost(IWWCPWebSocketClient Client)
        {
            if (ReferenceEquals(Client, client)                            &&
                Kept.HasSomethingNew                                       &&
                Client is WebSocketClient { ReconnectPolicy: not null })
            {
                InTheBackground(ConnectAnew);
            }
        }

        /// <summary>
        /// Hang up, and connect with what there is now: the new security profile, the new certificate or
        /// the new root certificate. When this does not work the old one is tried, and both take turns until
        /// one of them does (A05.FR.08, M05.FR.13).
        /// </summary>
        internal async Task ConnectAnew()
        {

            ConnectionToItsCentralSystem?  to;
            IWWCPWebSocketClient?          old;
            var                            thisTime  = new CancellationTokenSource();

            lock (gate)
            {

                IsToConnectAnew  = false;
                to               = connection;
                old              = client;

                if (to is null)
                    return;

                connecting?.Cancel();
                connecting       = thisTime;
                client           = null;

            }

            var policy = (old as WebSocketClient)?.ReconnectPolicy;

            if (old is not null)
                await chargePoint.DisconnectClient(old);

            for (var failures = 0; !thisTime.IsCancellationRequested; failures++)
            {

                foreach (var how in Ways(to))
                {

                    var (isConnected, newClient) = await to.ConnectTo(how, thisTime.Token);

                    if (isConnected)
                    {

                        if (newClient is WebSocketClient webSocketClient)
                            webSocketClient.ReconnectPolicy ??= policy;

                        lock (gate)
                            if (ReferenceEquals(connecting, thisTime))
                            {
                                client      = newClient;
                                connecting  = null;
                            }

                        await Worked(how);
                        return;

                    }

                    // Nobody comes back to it, and it does not try again by itself.
                    if (newClient is not null)
                        await chargePoint.DisconnectClient(newClient);

                    if (thisTime.IsCancellationRequested)
                        return;

                }

                await Task.Delay(
                          TimeSpan.FromSeconds(Math.Min(60, Math.Pow(2, Math.Min(failures, 6)))),
                          chargePoint.Clock,
                          thisTime.Token
                      ).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);

            }

        }

        /// <summary>
        /// Everything that is to be tried, the newest first.
        /// </summary>
        private IEnumerable<HowToConnect> Ways(ConnectionToItsCentralSystem To)
        {

            foreach (var profile in before is Byte old && old != SecurityProfile ? (Byte[]) [ SecurityProfile, old ] : [ SecurityProfile ])
                foreach (var certificate in profile == 3 && Kept.Renewed is OwnCertificate renewed ? (OwnCertificate?[]) [ renewed, Kept.InUse ] : [ Kept.InUse ])
                    foreach (var roots in profile >= 2 ? Kept.RootsToTry(true) : [ [] ])
                        yield return HowToConnectWith(To.RemoteURL, To.Login, profile, certificate, roots);

        }

        #endregion

        #region (private) Worked(How)

        /// <summary>
        /// The charge point is connected: what has worked stays, and the rest is not needed any more.
        /// </summary>
        private async Task Worked(HowToConnect How)
        {

            if (IsOverTLS(How.URL))
                await Kept.RootsWorked(How.Roots);

            if (How.WithCertificate)
                Kept.Worked(WithTheNewOne: How.Certificate is not null && ReferenceEquals(How.Certificate, Kept.Renewed));

            var profile = IsOverTLS(How.URL)
                              ? How.WithCertificate ? (Byte) 3 : (Byte) 2
                              : How.Login is null   ? (Byte) 0 : (Byte) 1;

            // A05.FR.08
            if (profile != SecurityProfile)
            {
                SecurityProfile = profile;
                Note($"The security profile is {profile} again: the central system could not be reached with the new one.");
            }

            before = null;

            Save();

        }

        #endregion

        #region (private) Note(What) / Save() / Restore()

        private void Note(String What)

            => chargePoint.StationLog.AddSecurityEvent(
                   SecurityEvent.ReconfigurationOfSecurityParameters.ToString(),
                   What,
                   chargePoint.Now
               );

        private void Save()
        {

            if (file is null)
                return;

            var json = new JObject(new JProperty("securityProfile", (Int32) SecurityProfile));

            if (authorizationKey is not null)
                json["authorizationKey"] = authorizationKey;

            Directory.CreateDirectory(Path.GetDirectoryName(file)!);

            // Not half of it when the power goes.
            File.WriteAllText(file + ".new", json.ToString());
            File.Move        (file + ".new", file, overwrite: true);

        }

        private void Restore()
        {

            if (file is null || !File.Exists(file))
                return;

            try
            {
                var json          = JObject.Parse(File.ReadAllText(file));
                remembered        = json["securityProfile"]?.Value<Byte>();
                authorizationKey  = json["authorizationKey"]?.Value<String>();
            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"{nameof(ChargePointSecurity)}: '{file}' can not be read");
            }

        }

        #endregion

    }


    /// <summary>
    /// How a charge point was connected to its central system, and how to do this again.
    /// </summary>
    /// <param name="RemoteURL">The URL that was connected to.</param>
    /// <param name="Login">The login that was used.</param>
    /// <param name="ConnectTo">Connect once more, and say whether this worked.</param>
    public sealed record ConnectionToItsCentralSystem(URL                   RemoteURL,
                                                      IHTTPAuthentication?  Login,
                                                      Func<HowToConnect,
                                                           CancellationToken,
                                                           Task<(Boolean, IWWCPWebSocketClient?)>>  ConnectTo);

}
