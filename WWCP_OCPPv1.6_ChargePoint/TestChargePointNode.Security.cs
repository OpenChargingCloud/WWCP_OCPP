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

using System.Security.Cryptography.X509Certificates;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv1_6.CP;
using cloud.charging.open.protocols.WWCP.WebSockets;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// The certificates, the AuthorizationKey and the security profile of this node, where no owner has them.
    /// </summary>
    public partial class TestChargePointNode
    {

        #region Security / KeepsItsCertificates(...)

        /// <summary>
        /// The security of the connection, where this node takes care of it itself.
        /// </summary>
        public ChargePointSecurity?  Security    { get; private set; }

        /// <summary>
        /// This charge point keeps its certificates, its AuthorizationKey and its security profile itself
        /// from now on: it asks for new certificates, checks what it gets, and connects anew after a change.
        /// To be called before it connects.
        /// </summary>
        /// <param name="CpoName">Who operates it: the organization in the certificates it asks for. The central system can set this.</param>
        /// <param name="AdditionalRootCertificateCheck">Whether a new root certificate of the central system replaces the old one, and has to be signed by it.</param>
        /// <param name="MaxCertificates">The largest number of certificates that can be installed.</param>
        /// <param name="Directory">Where to keep the certificates, their keys and the AuthorizationKey, readable for this charge point only; or null for the memory of this process.</param>
        public ChargePointSecurity KeepsItsCertificates(String   CpoName                          = "",
                                                        Boolean  AdditionalRootCertificateCheck   = false,
                                                        UInt16   MaxCertificates                  = 128,
                                                        String?  Directory                        = null)
        {

            if (Security is not null || WWCPWebSocketClients.Any())
                throw new InvalidOperationException("A charge point begins to keep its certificates before it connects, and does so once!");

            cpoName  = CpoName;

            Security = new ChargePointSecurity(
                           this,
                           AdditionalRootCertificateCheck,
                           MaxCertificates,
                           Directory
                       );

            return Security;

        }

        /// <summary>
        /// Who operates this charge point, while the central system has not said so.
        /// </summary>
        internal String cpoName = "";

        /// <summary>
        /// The value of this key is not kept here, but where it is used.
        /// </summary>
        internal void IsWhatItsOwnerSays(String Key)
            => Configuration.TryRemove(Key, out _);

        #endregion

        #region (protected override) WillConnectToItsCentralSystem(...) / WasConnectedToItsCentralSystem(...)

        /// <inheritdoc/>
        protected override Task<HowToConnect> WillConnectToItsCentralSystem(HowToConnect                   How,
                                                                            X509Certificate2?              Certificate,
                                                                            IEnumerable<X509Certificate2>  Roots)

            => Security?.HowItConnects(How, Certificate, Roots) ??
               base.WillConnectToItsCentralSystem(How, Certificate, Roots);

        /// <inheritdoc/>
        protected override Task WasConnectedToItsCentralSystem(ConnectionToItsCentralSystem  Connection,
                                                               IWWCPWebSocketClient?         Client,
                                                               HowToConnect                  How)

            => Security?.WasConnected(Connection, Client, How) ??
               base.WasConnectedToItsCentralSystem(Connection, Client, How);

        #endregion

    }

}
