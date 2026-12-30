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

using System.Collections.Concurrent;
using System.Security.Cryptography.X509Certificates;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The statuses of the station's own certificates: a vehicle wants to see them, and the station cannot
    /// ask the OCSP responders itself (M06).
    /// </summary>
    public sealed partial class ChargingStationISO15118
    {

        #region Data

        /// <summary>
        /// How often to look whether a status is still good.
        /// </summary>
        private static readonly TimeSpan  LookEvery   = TimeSpan.FromHours(1);

        private readonly ITimer           looking;

        /// <summary>
        /// The OCSP responses, by the hashes of their certificates, and until when they are good.
        /// </summary>
        private readonly ConcurrentDictionary<String, (Byte[] Response, DateTimeOffset Until)>  statuses  = [];

        private readonly SemaphoreSlim    refreshing  = new (1, 1);

        #endregion

        #region StatusOf(Certificate, Issuer)

        /// <summary>
        /// The OCSP response for one of the station's certificates, DER encoded; or null when there is none.
        /// </summary>
        /// <param name="Certificate">The certificate.</param>
        /// <param name="Issuer">The certificate of its issuer.</param>
        public Byte[]? StatusOf(X509Certificate2  Certificate,
                                X509Certificate2  Issuer)

            => statuses.TryGetValue(KeyOf(CertificateHashes.Of(Certificate, Issuer: Issuer)), out var status) &&
               status.Until > station.Now
                   ? status.Response
                   : null;


        private static String KeyOf(CertificateHashes Hashes)
            => $"{Hashes.IssuerNameHash} {Hashes.IssuerKeyHash} {Hashes.SerialNumber}";

        #endregion

        #region RefreshStatuses(All = false)

        /// <summary>
        /// Ask the CSMS for the statuses of the certificates for ISO 15118 and of their issuers that are
        /// missing, or not good for much longer (M06.FR.06, M06.FR.10).
        /// </summary>
        /// <param name="All">Whether to ask for all of them, as there is a new certificate (M06.FR.07).</param>
        public async Task RefreshStatuses(Boolean All = false)
        {

            if (station.Certificates is not ChargingStationCertificates certificates || Settings.Enabled != true)
                return;

            await refreshing.WaitAsync();

            try
            {

                var known = new HashSet<String>();
                var roots = Roots().ToArray();

                foreach (var (_, own) in certificates.Kept.Others)
                {

                    var path = VehicleCertificates.Check(own.Certificate, own.Issuers, roots, station.Now);

                    foreach (var (_, hashes, responder) in VehicleCertificates.HashesOf(path.Certificates))
                    {

                        var key = KeyOf(hashes);

                        if (!known.Add(key) || responder is null || HashDataOf(hashes, responder) is not OCSPRequestData hashData)
                            continue;

                        if (!All && statuses.TryGetValue(key, out var status) && status.Until > station.Now + LookEvery)
                            continue;

                        if (!IsOnline || !station.IsAccepted)
                            return;

                        var response = await station.GetCertificateStatus(
                                                 hashData,
                                                 CancellationToken:  station.Connectivity.WhileConnected
                                             );

                        // What there was may still be good (M06.FR.04).
                        if (response.Result.ResultCode != ResultCode.OK          ||
                            response.Status            != GetCertificateStatus.Accepted ||
                           !TryDecode(response.OCSPResult?.ToString(), out var ocspResponse))
                        {
                            continue;
                        }

                        // One that is about another certificate is worth nothing.
                        if (!CertificateStatuses.TryRead(ocspResponse, hashes, out _, out var nextUpdate))
                        {
                            DebugX.Log($"The CSMS has sent an OCSP response that is not about the certificate {hashes.SerialNumber}!");
                            continue;
                        }

                        var latest     = station.Now + CertificateStatuses.MaxAge;

                        statuses[key]  = (ocspResponse, nextUpdate < latest ? nextUpdate.Value : latest);

                    }

                }

                foreach (var key in statuses.Keys)
                    if (!known.Contains(key))
                        statuses.TryRemove(key, out _);

            }
            finally
            {
                refreshing.Release();
            }

        }


        private static Boolean TryDecode(String? Text, out Byte[] Bytes)
        {

            Bytes = [];

            if (String.IsNullOrEmpty(Text))
                return false;

            var buffer = new Byte[Text.Length];

            if (!Convert.TryFromBase64String(Text, buffer, out var length))
                return false;

            Bytes = buffer[..length];
            return true;

        }

        #endregion

    }

}
