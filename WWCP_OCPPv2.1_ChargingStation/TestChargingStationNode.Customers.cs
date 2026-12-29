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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a charging station knows about a customer (N09, N10).
    /// </summary>
    public partial class TestChargingStationNode
    {

        /// <summary>
        /// The longest data of a NotifyCustomerInformation (OCPP 2.1).
        /// </summary>
        public const Int32 MaxCustomerDataLength = 512;


        #region (private) AnswerTo(CustomerInformationRequest)

        /// <summary>
        /// Report or forget what is known about a customer.
        /// </summary>
        /// <returns>What to answer, and what to do once this answer is out.</returns>
        private (CustomerInformationStatus Status, StatusInfo? StatusInfo, Func<Task>? Then) AnswerTo(CustomerInformationRequest Request)
        {

            // N09.FR.09
            var customers = new Object?[] { Request.IdToken, Request.CustomerCertificate, Request.CustomerIdentifier }.Count(customer => customer is not null);

            if (customers != 1)
                return (CustomerInformationStatus.Invalid,
                        new StatusInfo(customers == 0 ? "MissingParam" : "InvalidMessage", "One of idToken, customerCertificate and customerIdentifier says who the customer is."),
                        null);

            // N09.FR.07, N10.FR.07
            if (!Request.Report && !Request.Clear)
                return (CustomerInformationStatus.Rejected,
                        new StatusInfo("NoError", "There is neither something to report nor something to clear."),
                        null);

            // Nobody is forgotten in the middle of a transaction (N10.FR.05).
            if (Request.Clear && EVSEs.Any(evse => evse.IsCharging && IsOf(Request.IdToken, evse.IdToken)))
                return (CustomerInformationStatus.Rejected,
                        new StatusInfo("TxInProgress", "This customer is charging."),
                        null);

            var known  = KnownAbout(Request.IdToken);

            var told   = !Request.Report
                             ? $"The data about this customer is cleared."
                             : known.HasValues
                                   ? known.ToString(Newtonsoft.Json.Formatting.None)
                                   : "";

            var then   = Request.Clear && Request.IdToken is not null
                             ? Forget(Request.IdToken)
                             : [];

            return (CustomerInformationStatus.Accepted,
                    null,
                    async () => {

                        var parts        = told.Chunk(MaxCustomerDataLength).Select(part => new String(part)).DefaultIfEmpty("").ToArray();
                        var generatedAt  = Now;

                        for (var number = 0; number < parts.Length; number++)
                            await this.NotifyCustomerInformation(
                                      NotifyCustomerInformationRequestId:   Request.CustomerInformationRequestId,
                                      Data:                                 parts[number],
                                      SequenceNumber:                       (UInt32) number,
                                      GeneratedAt:                          generatedAt,
                                      ToBeContinued:                        number < parts.Length - 1
                                  );

                        foreach (var next in then)
                            await next();

                    });

        }

        #endregion

        #region (private) KnownAbout(IdToken) / Forget(IdToken)

        /// <summary>
        /// All that is known about whoever has this identification token. Nothing is ever kept about
        /// a contract certificate or a customer identifier.
        /// </summary>
        private JObject KnownAbout(IdToken? IdToken)

            => IdToken is null
                   ? []
                   : JSONObject.Create(

                         Authorization.InTheCache(IdToken) is IdTokenInfo cached
                             ? new JProperty("authorizationCache",      cached.ToJSON())
                             : null,

                         Authorization.InTheList (IdToken) is IdTokenInfo listed
                             ? new JProperty("localAuthorizationList",  listed.ToJSON())
                             : null,

                         ReservationsOf(IdToken) is { Length: > 0 } reservations
                             ? new JProperty("reservations",            new JArray(reservations.Select(reservation => new JObject(
                                                                            new JProperty("id",          reservation.Id.ToString()),
                                                                            new JProperty("expiryDate",  reservation.ExpiryDate.ToString("o"))
                                                                        ))))
                             : null,

                         EVSEs.FirstOrDefault(evse => evse.IsCharging && IsOf(IdToken, evse.IdToken)) is ChargingStationEVSE charging
                             ? new JProperty("transaction",             charging.TransactionId?.ToString())
                             : null

                     );


        /// <summary>
        /// Forget all this, except for the local authorization list, which only the CSMS changes
        /// (N10.FR.03, N10.FR.06).
        /// </summary>
        /// <returns>What to tell the CSMS about it.</returns>
        private Func<Task>[] Forget(IdToken IdToken)
        {

            Authorization.Forget(IdToken);

            var cancelled = ReservationsOf(IdToken).Where(reservation => CancelReservation(reservation.Id)).ToArray();

            Memory?.Save();

            return [.. cancelled.Select<Reservation, Func<Task>>(reservation => async () => {

                           await this.SendReservationStatusUpdate(
                                     reservation.Id,
                                     ReservationUpdateStatus.Removed
                                 );

                           if (reservation.EVSEId.HasValue)
                               await SendStatusOf(reservation.EVSEId.Value);

                       })];

        }


        private Reservation[] ReservationsOf(IdToken IdToken)

            => [.. Reservations.Where(reservation => IsOf(IdToken, reservation.IdToken))];


        private static Boolean IsOf(IdToken?  Customer,
                                    IdToken?  IdToken)

            => Customer is not null &&
               IdToken  is not null &&
               Customer.Type == IdToken.Type &&
               String.Equals(Customer.Value, IdToken.Value, StringComparison.OrdinalIgnoreCase);

        #endregion

    }

}
