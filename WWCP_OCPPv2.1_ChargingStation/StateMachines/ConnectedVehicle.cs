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

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    #region VehicleOffer

    /// <summary>
    /// A charging schedule a vehicle can choose.
    /// </summary>
    /// <param name="Id">Its identification: the one the CSMS has given it, or 1.</param>
    /// <param name="Limits">What there is for the vehicle, in watts: also what the whole station may take, say, is in there.</param>
    /// <param name="FromTheCSMS">The schedule as it came from the CSMS, with the prices; or null when there is none.</param>
    public sealed record VehicleOffer(ChargingSchedule_Id  Id,
                                      ChargingSchedule     Limits,
                                      ChargingSchedule?    FromTheCSMS);

    #endregion

    #region ContractAnswer

    /// <summary>
    /// Whether a vehicle may charge with its contract certificate.
    /// </summary>
    /// <param name="Status">What is known of the contract, or null when nobody said anything.</param>
    /// <param name="CertificateStatus">What is wrong with the certificate, where somebody has checked it.</param>
    public sealed record ContractAnswer(AuthorizationStatus?         Status,
                                        AuthorizeCertificateStatus?  CertificateStatus   = null)
    {

        /// <summary>
        /// Whether the vehicle may charge.
        /// </summary>
        public Boolean IsAccepted
            => Status == AuthorizationStatus.Accepted;

    }

    #endregion

    #region NewContract

    /// <summary>
    /// A contract certificate for a vehicle, in the response of ISO 15118 it waits for.
    /// </summary>
    /// <param name="EXIResponse">The response.</param>
    /// <param name="RemainingContracts">How many more it can ask for. Only in ISO 15118-20.</param>
    public sealed record NewContract(Byte[]   EXIResponse,
                                     UInt32?  RemainingContracts);

    #endregion


    /// <summary>
    /// A vehicle that speaks ISO 15118, from when it was plugged in until it leaves.
    /// </summary>
    /// <param name="EVSEId">The EVSE it is connected to.</param>
    public sealed class ConnectedVehicle(EVSE_Id EVSEId)
    {

        #region Properties

        /// <summary>
        /// The EVSE it is connected to.
        /// </summary>
        public EVSE_Id                           EVSEId                      { get; } = EVSEId;

        /// <summary>
        /// Its EVCCID.
        /// </summary>
        public String?                           VehicleId                   { get; internal set; }

        /// <summary>
        /// The version of ISO 15118 that is spoken: "&lt;uri&gt;,&lt;major&gt;,&lt;minor&gt;".
        /// </summary>
        public String?                           ProtocolAgreed              { get; internal set; }

        /// <summary>
        /// The versions it knows, the one it likes best first.
        /// </summary>
        public IReadOnlyList<String>             ProtocolsSupported          { get; internal set; } = [];

        /// <summary>
        /// The ways of energy transfer it may use, or null when nobody said so.
        /// </summary>
        public IReadOnlyList<EnergyTransferMode>?  AllowedEnergyTransfers    { get; internal set; }

        /// <summary>
        /// What it needs.
        /// </summary>
        public ChargingNeeds?                    Needs                       { get; internal set; }

        /// <summary>
        /// How many periods of a charging schedule it can take.
        /// </summary>
        public UInt16?                           MaxScheduleTuples           { get; internal set; }

        /// <summary>
        /// What it was offered last.
        /// </summary>
        public IReadOnlyList<VehicleOffer>       Offers                      { get; internal set; } = [];

        /// <summary>
        /// What it has chosen.
        /// </summary>
        public VehicleOffer?                     Choice                      { get; internal set; }

        /// <summary>
        /// Whether it has to hear that there is something else for it now (K16.FR.02).
        /// </summary>
        public Boolean                           ShallRenegotiate            { get; internal set; }

        /// <summary>
        /// Whether it speaks ISO 15118, as far as this is known.
        /// </summary>
        public Boolean                           SpeaksISO15118
            => ProtocolAgreed is not null || Needs is not null;

        /// <summary>
        /// Whether this is ISO 15118-20: "urn:iso:std:iso:15118:-20:AC,1,0", say.
        /// </summary>
        public Boolean                           SpeaksEdition20
            => ProtocolAgreed?.Contains(":15118:-20", StringComparison.Ordinal) == true;

        /// <summary>
        /// Whether the station says what it does at any moment (the dynamic control mode of ISO 15118-20).
        /// </summary>
        public Boolean                           IsControlled
            => Needs?.ControlMode == ControlModes.Dynamic;

        #endregion

        #region Data

        /// <summary>
        /// It waits for an offer: nobody has to tell it that there is another one.
        /// </summary>
        internal Boolean                          IsNegotiating              { get; set; }

        /// <summary>
        /// Who waits for the charging profile.
        /// </summary>
        internal TaskCompletionSource?            WaitsForAProfile           { get; set; }

        /// <summary>
        /// What the CSMS has not heard yet, as the station was offline (K15.FR.20, K17.FR.17).
        /// </summary>
        internal (ChargingNeeds Needs, DateTimeOffset Since)?  UntoldNeeds   { get; set; }

        #endregion


        #region (override) ToString()

        /// <inheritdoc/>
        public override String ToString()
            => $"{VehicleId ?? "A vehicle"} at EVSE {EVSEId}";

        #endregion

    }

}
