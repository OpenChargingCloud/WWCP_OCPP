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


namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// What a transaction makes of the hardware of an EVSE.
    /// </summary>
    /// <param name="IsParkingBayOccupied">Whether something, probably an EV, is in the parking bay.</param>
    /// <param name="IsEVConnected">Whether an EV is connected.</param>
    /// <param name="IsEVReady">Whether the EV takes energy as soon as it is offered.</param>
    /// <param name="IsEVSuspended">Whether the EV does not want any energy.</param>
    /// <param name="IsEVSESuspended">Whether the EVSE does not offer any energy.</param>
    /// <param name="IsEnergyLimitReached">Whether the EVSE does not offer any energy, as there is as much of it already as there shall be.</param>
    public readonly record struct EVSEFacts(Boolean  IsParkingBayOccupied   = false,
                                            Boolean  IsEVConnected          = false,
                                            Boolean  IsEVReady              = false,
                                            Boolean  IsEVSuspended          = false,
                                            Boolean  IsEVSESuspended        = false,
                                            Boolean  IsEnergyLimitReached   = false);


    /// <summary>
    /// Something the CSMS is to be told about a transaction: a TransactionEvent without its meter values.
    /// </summary>
    /// <param name="EventType">Whether the transaction started, went on or ended.</param>
    /// <param name="TriggerReason">What happened.</param>
    /// <param name="SequenceNumber">The number of this event within its transaction, beginning with 0.</param>
    /// <param name="TransactionId">The transaction.</param>
    /// <param name="Timestamp">When it happened.</param>
    /// <param name="ChargingState">The charging state afterwards.</param>
    /// <param name="TimeSpentCharging">For how long energy was transferred so far.</param>
    /// <param name="StoppedReason">Why the transaction ended.</param>
    /// <param name="RemoteStartId">The remote start this transaction goes back to.</param>
    /// <param name="IdToken">The identification token, where it is news to this transaction.</param>
    /// <param name="ReservationId">The reservation that was used, where this is news to this transaction.</param>
    /// <param name="OperationMode">The operation mode, where this is news to this transaction.</param>
    /// <param name="CostDetails">What the transaction costs, where this is known from before the process started.</param>
    public sealed record TransactionStep(TransactionEvents       EventType,
                                         TriggerReason           TriggerReason,
                                         UInt32                  SequenceNumber,
                                         Transaction_Id          TransactionId,
                                         DateTimeOffset          Timestamp,
                                         ChargingStates          ChargingState,
                                         TimeSpan                TimeSpentCharging,
                                         StopTransactionReason?  StoppedReason   = null,
                                         RemoteStart_Id?         RemoteStartId   = null,
                                         IdToken?                IdToken         = null,
                                         Reservation_Id?         ReservationId   = null,
                                         OperationMode?          OperationMode   = null,
                                         CostDetails?            CostDetails     = null);

}
