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

using cloud.charging.open.protocols.WWCP;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.BSS
{

    /// <summary>
    /// Logical Component responsible for configuration relating to the
    /// exchange, storage, and transactional capabilities of battery swap station
    /// device model data.
    /// </summary>
    public class DeviceDataCtrlr : OCPPv2_1.DeviceDataCtrlr
    {

        /// <summary>
        /// Create a new battery swap station device data controller.
        /// </summary>
        public DeviceDataCtrlr(BytesPerMessageClass                BytesPerMessage,
                               ItemsPerMessageClass                ItemsPerMessage,
                               ValueSizeClass                      ValueSize,

                               String?                             Instance                         = null,
                               CustomData?                         CustomData                       = null,

                               Boolean                             ConditionalUpdatesSupported      = true,
                               IEnumerable<DataConsistencyModel>?  SupportedConsistencyModels       = null,
                               String                              TransactionScope                 = TransactionScopes.PerSource,
                               Func<IEnumerable<String>>?          TransactionalComponentsGetter    = null,
                               Boolean                             RecursiveTransactionsSupported   = false,
                               UInt32                              MaxTransactionDepth              = 0)

            : base(BytesPerMessage,
                   ItemsPerMessage,
                   ValueSize,
                   Instance,
                   CustomData,
                   ConditionalUpdatesSupported,
                   SupportedConsistencyModels,
                   TransactionScope,
                   TransactionalComponentsGetter,
                   RecursiveTransactionsSupported,
                   MaxTransactionDepth)

        { }

    }

}
