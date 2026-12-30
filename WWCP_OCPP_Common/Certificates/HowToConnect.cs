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

using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Hermod.HTTP;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// What is different when a charging station connects once more.
    /// </summary>
    /// <param name="URL">The URL to connect to.</param>
    /// <param name="Login">The login.</param>
    /// <param name="WithCertificate">Whether to show a TLS client certificate.</param>
    /// <param name="Roots">The root certificates to trust.</param>
    /// <param name="NoOtherRoots">Whether to trust these only, or else those it was started with as well.</param>
    /// <param name="Certificate">The TLS client certificate, or null for the one it was started with.</param>
    public sealed record HowToConnect(URL                   URL,
                                      IHTTPAuthentication?  Login,
                                      Boolean               WithCertificate,
                                      X509Certificate2[]    Roots,
                                      Boolean               NoOtherRoots   = false,
                                      OwnCertificate?       Certificate    = null)
    {

        #region Trusting(Policy)

        /// <summary>
        /// The given policy, which trusts these root certificates as well, or no others than these.
        /// </summary>
        /// <param name="Policy">What the charging station was started with, if anything.</param>
        public X509ChainPolicy? Trusting(X509ChainPolicy? Policy)
        {

            if (Roots.Length == 0)
                return Policy;

            var policy = Policy?.Clone() ?? new X509ChainPolicy {
                                                RevocationMode  = X509RevocationMode.NoCheck
                                            };

            policy.TrustMode = X509ChainTrustMode.CustomRootTrust;

            if (NoOtherRoots)
                policy.CustomTrustStore.Clear();

            policy.CustomTrustStore.AddRange(Roots);

            return policy;

        }

        #endregion

    }

}
