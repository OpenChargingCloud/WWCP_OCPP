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

using cloud.charging.open.protocols.OCPP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The certificates of the charging station (A02, A03, M03 - M05).
    /// </summary>
    public partial class TestChargingStationNode
    {

        #region KeepsItsCertificates(...)

        /// <summary>
        /// This charging station keeps its certificates and their private keys itself from now on: it
        /// asks for new ones, checks what it gets, and changes to it. To be called before it connects.
        /// </summary>
        /// <param name="AdditionalRootCertificateCheck">Whether a new CSMS root certificate replaces the old one, and has to be signed by it.</param>
        /// <param name="CertSigningWaitMinimum">How long to wait for a certificate before it is asked for again, half a minute by default.</param>
        /// <param name="CertSigningRepeatTimes">How often this time is doubled.</param>
        /// <param name="MaxCertificates">The largest number of certificates that can be installed.</param>
        /// <param name="SECCId">The common name of the certificates for ISO 15118, or null for none of those.</param>
        /// <param name="Directory">Where to keep the certificates and their keys, readable for this station only; or null for the memory of this process.</param>
        public ChargingStationCertificates KeepsItsCertificates(Boolean    AdditionalRootCertificateCheck   = false,
                                                                TimeSpan?  CertSigningWaitMinimum           = null,
                                                                UInt16     CertSigningRepeatTimes           = 3,
                                                                UInt16     MaxCertificates                  = 128,
                                                                String?    SECCId                           = null,
                                                                String?    Directory                        = null)
        {

            if (Certificates is not null || ConnectionToItsCSMS is not null)
                throw new InvalidOperationException("A charging station begins to keep its certificates before it connects, and does so once!");

            Certificates = new ChargingStationCertificates(
                               this,
                               AdditionalRootCertificateCheck,
                               CertSigningWaitMinimum ?? TimeSpan.FromSeconds(30),
                               CertSigningRepeatTimes,
                               MaxCertificates,
                               SECCId,
                               Directory
                           );

            SecurityCtrlr.AddVariableConfigs(Certificates.Variables());

            return Certificates;

        }

        #endregion

        #region (internal) NoteSecurityChange(What)

        /// <summary>
        /// Something about the security of the connection has changed: this is for the security log, and
        /// never says what a password is (A01.FR.11, A01.FR.12). The CSMS knows, as it wanted it.
        /// </summary>
        internal void NoteSecurityChange(String What)

            => StationLog.AddSecurityEvent(
                   SecurityEventType.ReconfigurationOfSecurityParameters.ToString(),
                   What,
                   Now
               );

        #endregion

    }

}
