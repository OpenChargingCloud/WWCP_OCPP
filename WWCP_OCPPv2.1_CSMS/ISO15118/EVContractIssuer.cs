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

using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CSMS
{

    /// <summary>
    /// What an electric vehicle asks for when it wants a contract certificate (M01, M02).
    /// </summary>
    /// <param name="ChargingStationId">The charging station the vehicle is at.</param>
    /// <param name="SchemaVersion">The version of ISO 15118 the vehicle speaks, by the namespace of its messages.</param>
    /// <param name="Action">Whether it wants a new certificate, or another one in place of the one it has.</param>
    /// <param name="EXIRequest">The request of the vehicle, as it came.</param>
    /// <param name="MaximumContractCertificateChains">How many contracts it can take. Only in ISO 15118-20.</param>
    /// <param name="PrioritizedEMAIds">The contracts it would like to have first. Only in ISO 15118-20.</param>
    public sealed record EVContractRequest(NetworkingNode_Id      ChargingStationId,
                                           ISO15118SchemaVersion  SchemaVersion,
                                           CertificateAction      Action,
                                           Byte[]                 EXIRequest,
                                           UInt32?                MaximumContractCertificateChains,
                                           IEnumerable<String>    PrioritizedEMAIds);


    /// <summary>
    /// What an electric vehicle gets.
    /// </summary>
    /// <param name="EXIResponse">The response for the vehicle, or null when there is none for it.</param>
    /// <param name="RemainingContracts">How many more it can ask for. Only in ISO 15118-20.</param>
    /// <param name="ReasonCode">Why there is no response.</param>
    /// <param name="AdditionalInfo">Why there is no response, in words.</param>
    public sealed record EVContractAnswer(Byte[]?  EXIResponse,
                                          UInt32?  RemainingContracts   = null,
                                          String?  ReasonCode           = null,
                                          String?  AdditionalInfo       = null);


    /// <summary>
    /// Issues the contract certificates of electric vehicles: the certificate provisioning service of an
    /// e-mobility provider, or a gateway to one.
    /// </summary>
    /// <remarks>
    /// The messages are those of ISO 15118 in EXI. A CSMS only passes them on, and knows nothing of what
    /// is in them; that is why this is an interface.
    /// </remarks>
    public interface IEVContractIssuer
    {

        /// <summary>
        /// Answer the request of a vehicle. The vehicle waits for five seconds.
        /// </summary>
        /// <param name="Request">What it asks for.</param>
        /// <param name="CancellationToken">An optional token to cancel this.</param>
        Task<EVContractAnswer> Answer(EVContractRequest  Request,
                                      CancellationToken  CancellationToken   = default);

    }

}
