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

using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;

using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What was wrong with the TLS of a CSMS.
    /// </summary>
    public enum WrongTLS
    {

        /// <summary>
        /// Its certificate is not valid, or not for it.
        /// </summary>
        InvalidCertificate,

        /// <summary>
        /// It only speaks versions of TLS before 1.2.
        /// </summary>
        InvalidVersion,

        /// <summary>
        /// It supports none of the cipher suites.
        /// </summary>
        InvalidCipherSuite

    }


    /// <summary>
    /// How a charging station judges the TLS of its CSMS, and what it has to tell when that was not
    /// good enough: OCPP 2.1, part 2, A00.FR.308 - A00.FR.323 and A00.FR.409 - A00.FR.425, and the same of the
    /// OCPP 1.6 security white paper.
    /// </summary>
    /// <param name="AllowsWildcards">Whether the certificate may name the CSMS by a wildcard only.</param>
    /// <param name="Tell">Tells the CSMS what was wrong, and why, once there is a connection again.</param>
    public sealed class TLSOfTheCSMS(Func<Boolean>                 AllowsWildcards,
                                     Func<WrongTLS, String, Task>  Tell)
    {

        // "A security event only needs to be sent once for repeated failed connection attempts, in
        //  order to avoid overflow to the offline queue."
        private readonly HashSet<WrongTLS>  told  = [];

        #region Judge(Validator, Hostname)

        /// <summary>
        /// What decides whether this is the CSMS: the validator the station was given, or else
        /// what the operating system has found out by the given roots and the name.
        /// </summary>
        /// <param name="Validator">The validator the station was given, if any: it decides alone.</param>
        /// <param name="Hostname">The name the certificate has to be for.</param>
        public RemoteTLSServerCertificateValidationHandler<IWebSocketClient>

            Judge(RemoteTLSServerCertificateValidationHandler<IWebSocketClient>?  Validator,
                  String                                                          Hostname)

        {

            // The client looks what is behind such a validator, and would not find it behind this one.
            if (Validator is not null && KeyPinValidator.TryGetKeyPins(Validator, out _, out _))
                return Validator;

            return (sender, certificate, chain, client, policyErrors) => {

                       var result  = Validator is not null
                                         ? Validator(sender, certificate, chain, client, policyErrors)
                                         : WhatIsWrongWith(certificate, chain, policyErrors, Hostname) is String wrong
                                               ? TLSValidationResult.Failed(wrong)
                                               : TLSValidationResult.Success();

                       // A00.FR.310, A00.FR.412
                       if (!result.IsValid)
                           Say(WrongTLS.InvalidCertificate,
                               result.Errors.Any()
                                   ? result.Errors.Select(error => error.ToString()).AggregateWith(", ")
                                   : "The certificate of the CSMS is not valid.");

                       return result;

                   };

        }

        #endregion

        #region (private) WhatIsWrongWith(Certificate, Chain, PolicyErrors, Hostname)

        private String? WhatIsWrongWith(X509Certificate2?  Certificate,
                                        X509Chain?         Chain,
                                        SslPolicyErrors    PolicyErrors,
                                        String             Hostname)
        {

            if (Certificate is null || PolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable))
                return "The CSMS has shown no certificate.";

            if (PolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
                return $"The certificate of the CSMS is not for '{Hostname}'.";

            if (PolicyErrors.HasFlag(SslPolicyErrors.RemoteCertificateChainErrors) &&
                (Chain is null || !OwnCertificates.EndsAtATrustedOne(Chain)))
                return $"The certificate of the CSMS is not valid: {Chain?.ChainStatus.Select(status => status.Status.ToString()).Distinct().AggregateWith(", ")}";

            // A00.FR.309, and part 2, 2.2.11: a wildcard is not the name of the CSMS.
            if (!AllowsWildcards()                                  &&
                !System.Net.IPAddress.TryParse(Hostname, out _)     &&
                !Certificate.MatchesHostname(Hostname, allowWildcards: false))
            {
                return $"The certificate of the CSMS is for '{Hostname}' by a wildcard only.";
            }

            return null;

        }

        #endregion

        #region Failed(Client) / Worked()

        /// <summary>
        /// There is no connection: say so when it was because of the TLS of the CSMS.
        /// </summary>
        /// <param name="Client">The client that has tried.</param>
        public void Failed(IWWCPWebSocketClient? Client)
        {

            // It got as far as TLS, and not beyond it.
            if (Client is not ATLSClient { TLSServerAnswer: TLSServerAnswer answer, TLSSession: null })
                return;

            // A00.FR.316, A00.FR.419
            if (answer.WantsAnOlderVersion)
                Say(WrongTLS.InvalidVersion,
                    answer.Version.HasValue
                        ? $"The CSMS has chosen the version 0x{answer.Version:X4} of TLS."
                        : "The CSMS does not speak the versions of TLS this charging station speaks.");

            // A00.FR.323, A00.FR.426
            else if (answer.FoundNoCipherSuite)
                Say(WrongTLS.InvalidCipherSuite,
                    "The CSMS supports none of the cipher suites of this charging station.");

        }

        /// <summary>
        /// There is a connection: when the next one fails this is worth to be told again.
        /// </summary>
        public void Worked()
        {
            lock (told)
                told.Clear();
        }

        #endregion

        #region (private) Say(What, Why)

        private void Say(WrongTLS What, String Why)
        {

            lock (told)
                if (!told.Add(What))
                    return;

            // It is critical, and waits for the next connection.
            _ = Tell(What, Why).
                    ContinueWith(
                        task => DebugX.LogException(task.Exception!, $"{nameof(TLSOfTheCSMS)}.{nameof(Say)}({What})"),
                        TaskContinuationOptions.OnlyOnFaulted
                    );

        }

        #endregion

    }

}
