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

using System.Diagnostics.CodeAnalysis;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// A key a CSMS had a node make by EnrollCertificate, waiting for its
    /// certificate - or, for an SSH key, for SSHKeySigned.
    /// </summary>
    /// <param name="RequestId">The request id of the EnrollCertificate, which the signing request and the certificate carry.</param>
    /// <param name="CertificateType">The certificate type.</param>
    /// <param name="Target">What the key is for within its type - the EVSEs of a meter, the listeners of a server, a file server and login - so that a new request for the same replaces it.</param>
    /// <param name="KeyId">Where the key waits: the id of the signing request in the certificate store, or the SSH key's name.</param>
    /// <param name="Ask">The EnrollCertificate, with its extensions, for when the certificate comes.</param>
    /// <param name="AskedAt">When it was asked for.</param>
    public sealed record PendingEnrollment(Int32                     RequestId,
                                           String                    CertificateType,
                                           String                    Target,
                                           String                    KeyId,
                                           CertificateEnrollmentAsk  Ask,
                                           DateTimeOffset            AskedAt);


    /// <summary>
    /// The keys of a node waiting for their certificates (white paper
    /// "Certificate Enrollment over OCPP", section 8.3): at most
    /// <see cref="CertificateEnrollment.MaxPendingEnrollments"/>, one per
    /// certificate type and target - a new request for the same replaces the
    /// one that waits - and none longer than <see cref="CertificateEnrollment.PendingFor"/>.
    /// </summary>
    /// <remarks>
    /// What a key that is let go of leaves behind - its signing request in the
    /// certificate store, a pending SSH key - is the node's to remove: Add and
    /// Expire hand back what they let go of.
    /// </remarks>
    public sealed class PendingEnrollments
    {

        #region Data

        private readonly Object                         gate     = new ();
        private readonly List<PendingEnrollment>        pending  = [];
        private readonly TimeProvider                   timeProvider;

        #endregion

        #region Properties

        /// <summary>
        /// The most keys that wait at once.
        /// </summary>
        public Int32 Max { get; }

        /// <summary>
        /// How long a key waits.
        /// </summary>
        public TimeSpan WaitsFor { get; }

        /// <summary>
        /// The keys that wait now, the oldest first.
        /// </summary>
        public IReadOnlyList<PendingEnrollment> All
        {
            get
            {
                lock (gate)
                    return [.. pending];
            }
        }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Keep the keys of a node waiting for their certificates.
        /// </summary>
        /// <param name="TimeProvider">The node's clock.</param>
        /// <param name="Max">The most keys that wait at once.</param>
        /// <param name="WaitsFor">How long a key waits.</param>
        public PendingEnrollments(TimeProvider?  TimeProvider   = null,
                                  Int32?         Max            = null,
                                  TimeSpan?      WaitsFor       = null)
        {
            this.timeProvider  = TimeProvider ?? System.TimeProvider.System;
            this.Max           = Max          ?? CertificateEnrollment.MaxPendingEnrollments;
            this.WaitsFor      = WaitsFor     ?? CertificateEnrollment.PendingFor;
        }

        #endregion


        #region CanTake(CertificateType, Target)

        /// <summary>
        /// Whether a key for the given type and target would be kept: it replaces
        /// one that waits for the same, or there is room for one more.
        /// </summary>
        public Boolean CanTake(String CertificateType,
                               String Target)
        {
            lock (gate)
            {
                RemoveExpired();
                return pending.Count < Max ||
                       pending.Any(waiting => waiting.CertificateType == CertificateType && waiting.Target == Target);
            }
        }

        #endregion

        #region TryAdd(Pending, out Replaced, out Expired)

        /// <summary>
        /// Keep a key waiting: in place of the one that waits for the same type
        /// and target, or beside the others where there is room.
        /// </summary>
        /// <param name="Pending">The key.</param>
        /// <param name="Replaced">The key it replaces, or null.</param>
        /// <param name="Expired">The keys that waited too long, let go of now.</param>
        /// <returns>False where as many keys wait as may: TooManyPendingRequests.</returns>
        public Boolean TryAdd(PendingEnrollment                        Pending,
                              out PendingEnrollment?                   Replaced,
                              out IReadOnlyList<PendingEnrollment>     Expired)
        {
            lock (gate)
            {

                Expired   = RemoveExpired();
                Replaced  = pending.FirstOrDefault(waiting => waiting.CertificateType == Pending.CertificateType &&
                                                              waiting.Target          == Pending.Target);

                if (Replaced is not null)
                    pending.Remove(Replaced);

                else if (pending.Count >= Max)
                    return false;

                // A request id is the CSMS's: a second request under the same
                // id replaces the first, whatever it was for.
                var sameId = pending.FirstOrDefault(waiting => waiting.RequestId == Pending.RequestId);

                if (sameId is not null)
                {
                    pending.Remove(sameId);
                    Expired = [.. Expired, sameId];
                }

                pending.Add(Pending);
                return true;

            }
        }

        #endregion

        #region TryTake(RequestId, out Pending)

        /// <summary>
        /// The key that waits under the given request id, which is no longer kept waiting.
        /// </summary>
        public Boolean TryTake(Int32                                       RequestId,
                               [NotNullWhen(true)] out PendingEnrollment?  Pending)
        {
            lock (gate)
            {

                RemoveExpired();

                Pending = pending.FirstOrDefault(waiting => waiting.RequestId == RequestId);

                if (Pending is not null)
                    pending.Remove(Pending);

                return Pending is not null;

            }
        }

        #endregion

        #region TryGet(RequestId, out Pending)

        /// <summary>
        /// The key that waits under the given request id, which goes on waiting.
        /// </summary>
        public Boolean TryGet(Int32                                       RequestId,
                              [NotNullWhen(true)] out PendingEnrollment?  Pending)
        {
            lock (gate)
            {
                RemoveExpired();
                Pending = pending.FirstOrDefault(waiting => waiting.RequestId == RequestId);
                return Pending is not null;
            }
        }

        #endregion

        #region Remove(Pending)

        /// <summary>
        /// No longer keep the given key waiting.
        /// </summary>
        public Boolean Remove(PendingEnrollment Pending)
        {
            lock (gate)
                return pending.Remove(Pending);
        }

        #endregion

        #region Expire()

        /// <summary>
        /// Let go of the keys that waited too long, and hand them back.
        /// </summary>
        public IReadOnlyList<PendingEnrollment> Expire()
        {
            lock (gate)
                return RemoveExpired();
        }

        private IReadOnlyList<PendingEnrollment> RemoveExpired()
        {

            var now      = timeProvider.GetUtcNow();
            var expired  = pending.Where(waiting => now - waiting.AskedAt > WaitsFor).ToArray();

            foreach (var waiting in expired)
                pending.Remove(waiting);

            return expired;

        }

        #endregion

    }

}
