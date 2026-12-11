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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.Node.Certificates;
using cloud.charging.open.protocols.WWCP.Node.Configuration;
using cloud.charging.open.protocols.WWCP.Node.Connections;

using cloud.charging.open.protocols.WWCP.Node.Modbus;

using URL = org.GraphDefined.Vanaheimr.Hermod.HTTP.URL;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// The connection a meter is read over - ws://, wss:// or ssh:// - as a
    /// CSMS configures it through ModbusTLSClientController of the meter
    /// (white paper "Secure Modbus", section 9.8, G8): who the node
    /// signs in as, with what, and which host key it believes over SSH.
    /// </summary>
    /// <remarks>
    /// <para>
    /// It is the connection of the type EnergyMeter at the meter's URL, and
    /// what is set is set there, as the page of the connections sets it: two
    /// meters read at one URL share it. A URL no connection goes to makes one,
    /// switched on, with what else the request says; a connection no meter is
    /// read over any more is switched off, and kept - the page of the
    /// connections removes it.
    /// </para>
    /// <para>
    /// The credentials are a password or a TOTP secret, never both. Those
    /// the connection shares with another one are not changed for a meter:
    /// it gets its own. Over SSH the node signs in as the user name of
    /// the URL; a host key written down to be asked about is confirmed by
    /// writing it into the pins, as an administrator does on the page.
    /// </para>
    /// </remarks>
    public abstract partial class OCPPServingNode
    {

        #region Data

        /// <summary>
        /// The variables of a meter that configure the connection it is read over.
        /// </summary>
        protected static readonly String[] MeterConnectionVariables        = [ "Login", "Password", "TOTPSecret", "ClientIdentity",
                                                                             "SSHHostKeyPins", "SSHTrustOnFirstUse", "SSHOnPinMismatch", "SSHProbationTime" ];

        /// <summary>
        /// The variables of a meter that say how its connection stands.
        /// </summary>
        protected static readonly String[] MeterConnectionStateVariables   = [ "SSHClientPublicKey", "SSHHostKeyFingerprint", "SSHHostKeyAwaiting", "ConnectionStatus" ];

        /// <summary>
        /// The variables of a meter that are about a connection over SSH.
        /// </summary>
        private static readonly String[] MeterSSHVariables               = [ "SSHHostKeyPins", "SSHTrustOnFirstUse", "SSHOnPinMismatch", "SSHProbationTime" ];

        #endregion


        #region (private enum) MeterCredentialsChange / (private record) MeterConnectionPlan

        /// <summary>
        /// What becomes of the credentials of a meter's connection.
        /// </summary>
        protected enum MeterCredentialsChange
        {
            Keep,
            Remove,
            Basic,
            TOTP
        }

        /// <summary>
        /// What a request makes of the connection a meter is read over: checked
        /// before anything of the request is changed, put into effect after.
        /// </summary>
        /// <param name="Id">The meter whose instance the request set.</param>
        /// <param name="URL">The connection's URL: the meter's, once the request is set.</param>
        /// <param name="Credentials">What becomes of its credentials.</param>
        /// <param name="Login">The login of new credentials.</param>
        /// <param name="Secret">The password or the TOTP secret of new credentials; null for the one there is.</param>
        /// <param name="Identities">The client identities it shows; null to keep them.</param>
        /// <param name="HostKey">The host keys it pins over SSH; null to keep them, "" for none.</param>
        /// <param name="Trust">How it believes a host key over SSH beyond its pins; null to keep it.</param>
        /// <param name="Pins">What the server of a connection made for it over wss:// is held to.</param>
        protected sealed record MeterConnectionPlan(String                               Id,
                                                  URL                                  URL,
                                                  MeterCredentialsChange               Credentials,
                                                  User_Id?                             Login,
                                                  String?                              Secret,
                                                  IReadOnlyList<ConnectionIdentity>?   Identities,
                                                  String?                              HostKey,
                                                  SshTrustSettings?                    Trust,
                                                  ServerPins?                          Pins       = null);

        #endregion


        #region (protected) MeterConnectionValue(Meter, Variable)

        /// <summary>
        /// A variable of the connection the meter is read over; null for a
        /// variable that is none of these. Empty, and the defaults, where the
        /// meter is read over Modbus/TLS, or no connection goes to its URL.
        /// </summary>
        protected String? MeterConnectionValue(MeterSettings?  Meter,
                                               String          Variable)
        {

            if (!MeterConnectionVariables.     Contains(Variable, StringComparer.OrdinalIgnoreCase) &&
                !MeterConnectionStateVariables.Contains(Variable, StringComparer.OrdinalIgnoreCase))
                return null;

            var over         = Meter?.Endpoint.Over;
            var connection   = over is URL overURL ? MeterConnectionOf(overURL) : null;
            var overSSH      = over is URL sshURL && IsSSH(sshURL);
            var credentials  = CredentialsOf(connection);

            return Variable switch {
                       "Login"                  => overSSH
                                                       ? over!.Value.Login?.ToString() ?? ""
                                                       : credentials?.Login?.ToString() ?? "",
                       // Written, never read.
                       "Password"               => "",
                       "TOTPSecret"             => "",
                       "ClientIdentity"         => connection?.CertificateId ?? "",
                       "SSHHostKeyPins"         => overSSH ? connection?.SshHostKey ?? "" : "",
                       "SSHTrustOnFirstUse"     => (overSSH && connection is not null ? connection.EffectiveSshTrustOnFirstUse : SshTrustOnFirstUse.None).ToString(),
                       "SSHOnPinMismatch"       => (connection?.SshOnPinMismatch ?? SshOnPinMismatch.Refuse).ToString(),
                       "SSHProbationTime"       => ((UInt64) (connection?.SshProbationTime ?? ConnectionEntry.DefaultSshProbationTime).TotalSeconds).ToString(CultureInfo.InvariantCulture),
                       "SSHClientPublicKey"     => overSSH ? SSHPublicKeyShownTo(connection) : "",
                       "SSHHostKeyFingerprint"  => connection is not null && sshTrusts.TryGetValue(connection.Id, out var trust) ? trust.Shown ?? "" : "",
                       "SSHHostKeyAwaiting"     => connection?.SshAwaitingHostKey ?? "",
                       "ConnectionStatus"       => connection is null ? "" : MeterTransportOf(connection.Id) ?? "",
                       _                        => null
                   };

        }

        #endregion

        #region (private) SSHPublicKeyShownTo(Connection)

        /// <summary>
        /// The public key the node signs in with at a meter over SSH, as a
        /// line of authorized_keys: the first the connection names, or the
        /// node's own - made at the first read, for it is to be entered at
        /// the meter before the node can connect.
        /// </summary>
        private String SSHPublicKeyShownTo(ConnectionEntry? Connection)
        {

            if (Connection is not null)
            {

                if (SshPublicKeyLinesOf(Connection) is { Count: > 0 } lines)
                    return lines[0];

                // Keys it names that this node does not have.
                if (Connection.Identities.Count > 0)
                    return "";

            }

            try
            {
                SshKey.MakeIfNeeded().GetAwaiter().GetResult();
                return SshKey.PublicKeyLine ?? "";
            }
            catch
            {
                return "";
            }

        }

        #endregion

        #region (private) TryPlanMeterConnection(Id, Over, Values, out Plan, out Error)

        /// <summary>
        /// What the given variables make of the connection a meter is read
        /// over, at the given URL - or why they cannot be set. Nothing is
        /// changed yet.
        /// </summary>
        private Boolean TryPlanMeterConnection(String                                Id,
                                               URL                                   Over,
                                               IReadOnlyDictionary<String, String>   Values,
                                               out MeterConnectionPlan?              Plan,
                                               out String?                           Error)
        {

            Plan  = null;
            Error = null;

            var connection  = MeterConnectionOf(Over);
            var current     = CredentialsOf(connection);
            var shown       = ShownURL(Over);
            var overSSH     = IsSSH(Over);
            var overTLS     = Over.ToString().StartsWith("wss://", StringComparison.OrdinalIgnoreCase);

            #region What is of SSH, or of TLS

            if (!overSSH && MeterSSHVariables.FirstOrDefault(Values.ContainsKey) is String sshVariable)
                return Fail($"{sshVariable} is of a meter read over SSH, and {shown} is no ssh:// URL.", out Error);

            if (!overTLS && Values.TryGetValue("ClientIdentity", out var noIdentity) && noIdentity.Trim().Length > 0)
                return Fail($"A client identity is shown in a TLS handshake, and {shown} makes none" +
                            (overSSH ? ": over SSH the node signs in with its key." : "."),
                            out Error);

            #endregion

            #region The credentials: Login, Password, TOTPSecret

            var password   = Values.GetValueOrDefault("Password");
            var secret     = Values.GetValueOrDefault("TOTPSecret");
            var saysLogin  = Values.TryGetValue("Login", out var loginText);

            loginText = loginText?.Trim() ?? "";

            if (password is { Length: > 0 } && secret is { Length: > 0 })
                return Fail("The connection of a meter signs in with a password or with a TOTP secret, not with both: send one, and the other empty or not at all.", out Error);

            if (overSSH && saysLogin && loginText != (Over.Login?.ToString() ?? ""))
                return Fail($"Over SSH the node signs in as the user name of the URL, and {shown} says who: set it there, as ssh://login@host.", out Error);

            var login = overSSH
                            ? Over.Login
                            : saysLogin
                                  ? loginText.Length > 0 ? User_Id.TryParse(loginText) : null
                                  : current?.Login;

            if (!overSSH && saysLogin && loginText.Length > 0 && login is null)
                return Fail($"'{loginText}' is no login.", out Error);

            var change     = MeterCredentialsChange.Keep;
            String? newSecret = null;

            if (password is { Length: > 0 })
            {
                change    = MeterCredentialsChange.Basic;
                newSecret = password;
            }

            else if (secret is { Length: > 0 })
            {
                change    = MeterCredentialsChange.TOTP;
                newSecret = secret;
            }

            // Taken away: the password or the secret they are, sent empty, or
            // the login over a WebSocket, which they are nothing without.
            else if ((password is not null && current?.Kind == AuthenticationKind.Basic) ||
                     (secret   is not null && current?.Kind == AuthenticationKind.TOTP)  ||
                     (!overSSH && saysLogin && loginText.Length == 0 && current is not null))
                change = MeterCredentialsChange.Remove;

            // Another login for the password or the secret there is.
            else if (!overSSH && saysLogin && loginText.Length > 0)
            {

                if (current is null || current.Kind == AuthenticationKind.Token)
                    return Fail("A login signs in with a password or with a TOTP secret: send one in the same request.", out Error);

                if (current.Login != login)
                    change = current.Kind == AuthenticationKind.Basic
                                 ? MeterCredentialsChange.Basic
                                 : MeterCredentialsChange.TOTP;

            }

            if (change is MeterCredentialsChange.Basic or MeterCredentialsChange.TOTP && login is null)
                return Fail(overSSH
                                ? $"Over SSH the node signs in as the user name of the URL, and {shown} names none: set it to ssh://login@host."
                                : "A login is needed to sign in with: send Login in the same request.",
                            out Error);

            #endregion

            #region The client identity

            IReadOnlyList<ConnectionIdentity>? identities = null;

            if (overTLS && Values.TryGetValue("ClientIdentity", out var identityText))
            {

                var id = identityText.Trim().ToLowerInvariant();

                if (id.Length > 0 && (Certificates.Get(id) is not CertificateEntry entry || entry.Kind != CertificateKind.TLSIdentity))
                    return Fail($"'{id}' is no TLS identity of the certificate store, so the connection of the meter cannot show it.", out Error);

                identities = id.Length > 0 ? [ new ConnectionIdentity(id) ] : [];

            }

            // One way, not two - as the connection store has it, said before
            // anything is changed.
            var signsIn  = change switch {
                               MeterCredentialsChange.Remove  => false,
                               MeterCredentialsChange.Keep    => current is not null,
                               _                              => true
                           };

            if (overTLS && signsIn && (identities ?? connection?.Identities ?? []).Count > 0)
                return Fail("The connection of a meter proves itself one way, not two: with a login, or with a client identity. Send the other one empty in the same request.", out Error);

            #endregion

            #region The host keys over SSH

            String? hostKey = null;

            if (Values.TryGetValue("SSHHostKeyPins", out var hostKeyText))
            {

                if (!ConnectionEntry.ValidateHostKey(Over, hostKeyText, out var checkedKey, out var why))
                    return Fail(why, out Error);

                hostKey = checkedKey ?? "";

            }

            SshTrustSettings? trust = null;

            if (Values.ContainsKey("SSHTrustOnFirstUse") || Values.ContainsKey("SSHOnPinMismatch") || Values.ContainsKey("SSHProbationTime"))
            {

                trust = new SshTrustSettings(
                            Values.GetValueOrDefault("SSHTrustOnFirstUse") ?? connection?.SshTrustOnFirstUse.ToString(),
                            Values.GetValueOrDefault("SSHOnPinMismatch")   ?? connection?.SshOnPinMismatch.  ToString(),
                            Values.TryGetValue("SSHProbationTime", out var probation)
                                ? Int64.Parse(probation, CultureInfo.InvariantCulture)
                                : (Int64?) (connection?.SshProbationTime ?? ConnectionEntry.DefaultSshProbationTime).TotalSeconds
                        );

                if (!ConnectionEntry.ValidateSshTrust(trust.TrustOnFirstUse, trust.OnPinMismatch, trust.ProbationSeconds,
                                                      out _, out _, out _, out var why))
                    return Fail(why, out Error);

            }

            #endregion

            Plan = new MeterConnectionPlan(Id, Over, change, login, newSecret, identities, hostKey, trust);
            return true;

            static Boolean Fail(String Why, out String? Error)
            {
                Error = Why;
                return false;
            }

        }

        #endregion

        #region (private) TryMakeMeterConnection(Plan, Origin, out Error, out NotSaved)

        /// <summary>
        /// Put what a request makes of the connection a meter is read over into
        /// effect: its credentials first, then the connection, switched on.
        /// </summary>
        private Boolean TryMakeMeterConnection(MeterConnectionPlan  Plan,
                                               String               Origin,
                                               out String?          Error,
                                               out Boolean          NotSaved)
        {

            Error     = null;
            NotSaved  = false;

            var connection   = MeterConnectionOf(Plan.URL);
            var current      = CredentialsOf(connection);
            var description  = I18NString.Create(Capitalized(TheMeter(Plan.Id)));

            // Credentials another connection signs in with as well are not
            // changed for a meter: it gets its own.
            var shared       = current is not null &&
                               Connections.Connections.Count(entry => entry.AuthenticationId == current.Id) > 1;

            var authId       = connection?.AuthenticationId;
            String? made     = null;
            String? dropped  = null;
            var changed      = false;

            #region The credentials

            switch (Plan.Credentials)
            {

                case MeterCredentialsChange.Remove:
                    if (current is not null && !shared)
                        dropped = current.Id;
                    authId = null;
                    break;

                case MeterCredentialsChange.Basic when current is not null && !shared:
                    if (!Connections.TryUpdateBasicAuthentication(current.Id, Plan.Login, Plan.Secret, current.Description, out Error, out NotSaved))
                        return false;
                    changed = true;
                    break;

                case MeterCredentialsChange.Basic:
                    if (!Connections.TryAddBasicAuthentication(Plan.Login, Plan.Secret ?? current?.Password, description, out made, out Error, out NotSaved))
                        return false;
                    authId = made;
                    break;

                case MeterCredentialsChange.TOTP when current is not null && !shared:
                    if (!Connections.TryUpdateTOTPAuthentication(current.Id, Plan.Login, Plan.Secret, current.Description, out Error, out NotSaved))
                        return false;
                    changed = true;
                    break;

                case MeterCredentialsChange.TOTP:
                    // Shared credentials of another login: copied, with how
                    // their passwords are made.
                    var copied = Plan.Secret is null ? current : null;
                    if (!Connections.TryAddTOTPAuthentication(Plan.Login, Plan.Secret ?? current?.SharedSecret, description, out made, out Error, out NotSaved,
                                                              copied?.Validity?.TotalSeconds,
                                                              copied?.Length,
                                                              copied?.Alphabet,
                                                              copied?.HashAlgorithm?.ToString(),
                                                              copied?.TLSChannelBinding))
                        return false;
                    authId = made;
                    break;

            }

            #endregion

            #region The connection

            if (connection is null)
            {

                if (!Connections.TryAddConnection(description,
                                                  Plan.URL,
                                                  nameof(ConnectionType.EnergyMeter),
                                                  true,
                                                  authId,
                                                  null,
                                                  out var id,
                                                  out Error,
                                                  out NotSaved,
                                                  SshHostKey:  Plan.HostKey is { Length: > 0 } ? Plan.HostKey : null,
                                                  SshTrust:    Plan.Trust,
                                                  Pins:        Plan.Pins is not null ? new ServerPinsChange(Plan.Pins) : null,
                                                  Identities:  Plan.Identities))
                {
                    if (made is not null)
                        Connections.TryRemoveAuthentication(made, out _);
                    return false;
                }

                Log.Notice($"The connection '{id}' to {TheMeter(Plan.Id)} at {ShownURL(Plan.URL)} was made (by {Origin}).", "meter", "connections");

            }

            else if (authId != connection.AuthenticationId ||
                     Plan.Identities is not null           ||
                     Plan.HostKey    is not null           ||
                     Plan.Trust      is not null           ||
                     !connection.AutoConnect)
            {

                if (!TryChangeMeterConnection(connection, true, authId, Plan.Identities, Plan.HostKey, Plan.Trust, Origin, out Error, out NotSaved))
                {
                    if (made is not null)
                        Connections.TryRemoveAuthentication(made, out _);
                    return false;
                }

                // Its own credentials, changed: the same ones, which sign in
                // otherwise now.
                if (changed && authId == connection.AuthenticationId)
                    Connections.ConnectAgain(connection.Id);

            }

            else if (changed)
                Connections.ConnectAgain(connection.Id);

            #endregion

            // The credentials it had of its own, nothing signs in with any more.
            if (dropped is not null && !Connections.TryRemoveAuthentication(dropped, out var notRemoved))
                Log.Warning($"The credentials '{dropped}' {TheMeter(Plan.Id)} signed in with could not be removed: {notRemoved}", "meter", "connections");

            return true;

        }

        #endregion

        #region (private) TryChangeMeterConnection(Connection, AutoConnect, AuthenticationId, Identities, HostKey, Trust, Origin, out Error, out NotSaved)

        /// <summary>
        /// Change what is given of a connection, and keep the rest of it.
        /// </summary>
        private Boolean TryChangeMeterConnection(ConnectionEntry                     Connection,
                                                 Boolean                             AutoConnect,
                                                 String?                             AuthenticationId,
                                                 IReadOnlyList<ConnectionIdentity>?  Identities,
                                                 String?                             HostKey,
                                                 SshTrustSettings?                   Trust,
                                                 String                              Origin,
                                                 out String?                         Error,
                                                 out Boolean                         NotSaved)

            => Connections.TryUpdateConnection(Connection.Id,
                                               Connection.Description,
                                               Connection.URL,
                                               Connection.ConnectionType.ToString(),
                                               AutoConnect,
                                               AuthenticationId,
                                               null,
                                               out Error,
                                               out NotSaved,
                                               OCPPVersion:  ConnectionEntry.AsText(Connection.OCPPVersion),
                                               SshHostKey:   HostKey,
                                               SshTrust:     Trust,
                                               Identities:   Identities ?? Connection.Identities,
                                               Origin:       Origin);

        #endregion

        #region (private) URLsTheMetersAreReadOver() / SwitchOffWhatNoMeterIsReadOver(Before, Origin)

        /// <summary>
        /// The URLs of the connections the meters are read over now.
        /// </summary>
        private HashSet<String> URLsTheMetersAreReadOver()

            => [.. ConfiguredMeters().Select(meter => meter.Settings.Endpoint.Over?.ToString()).
                                      OfType<String>() ];

        /// <summary>
        /// Switch off the connection of every URL a meter was read over before,
        /// and none is now: kept, for the page of the connections to remove.
        /// </summary>
        private void SwitchOffWhatNoMeterIsReadOver(IEnumerable<String>  Before,
                                                    String               Origin)
        {

            var now = URLsTheMetersAreReadOver();

            foreach (var url in Before.Where(url => !now.Contains(url)))
            {

                if (Connections.Connections.FirstOrDefault(entry => entry.ConnectionType == ConnectionType.EnergyMeter &&
                                                                    entry.URL.ToString() == url) is not ConnectionEntry { AutoConnect: true } connection)
                    continue;

                if (TryChangeMeterConnection(connection, false, connection.AuthenticationId, null, null, null, Origin, out var error, out _))
                    Log.Notice($"The connection '{connection.Id}' was switched off: no meter is read over it any more (by {Origin}).", "meter", "connections");

                else
                    Log.Warning($"The connection '{connection.Id}' no meter is read over any more could not be switched off: {error}", "meter", "connections");

            }

        }

        #endregion

        #region (private) CredentialsOf(Connection) / (private static) IsSSH(URL)

        private AuthenticationEntry? CredentialsOf(ConnectionEntry? Connection)

            => Connection?.AuthenticationId is String id
                   ? Connections.Authentications.FirstOrDefault(entry => entry.Id == id)
                   : null;

        private static Boolean IsSSH(URL URL)

            => URL.ToString().StartsWith("ssh://", StringComparison.OrdinalIgnoreCase);

        #endregion

    }

}
