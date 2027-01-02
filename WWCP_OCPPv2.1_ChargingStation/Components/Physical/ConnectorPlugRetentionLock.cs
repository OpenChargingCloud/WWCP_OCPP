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

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.CS
{

    /// <summary>
    /// The lock that keeps the plug of a cable in a socket. It belongs to a connector; where the
    /// cable is attached to the charging station there is none.
    /// </summary>
    public class ConnectorPlugRetentionLock : APhysicalComponentConfig
    {

        #region Properties

        /// <summary>
        /// Whether the plug is locked.
        /// </summary>
        public Boolean  Active      { get; private set; }

        /// <summary>
        /// Whether the last attempt to lock or to unlock failed.
        /// </summary>
        public Boolean  Problem     { get; private set; }

        /// <summary>
        /// Whether the lock does not move, whatever it is told: the simulator says so.
        /// </summary>
        public Boolean  IsJammed    { get; internal set; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new connector lock.
        /// </summary>
        /// <param name="EVSE">The EVSE and the connector the lock belongs to.</param>
        public ConnectorPlugRetentionLock(EVSE EVSE)

            : base(nameof(ConnectorPlugRetentionLock),
                   null,
                   EVSE,
                   null,
                   I18NString.Create("Locking mechanism to retain an inserted plug, both to prevent on-load disconnection, and to prevent theft of charging cables."),
                   null)

        {

            #region Active

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "Active",
                    ValueGetter:      () => this.Active
                                                ? "true"
                                                : "false",

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("Whether the plug is locked.")

                )
            );

            #endregion

            #region Problem

            variableConfigs.Add(
                new VariableConfig(

                    Name:             "Problem",
                    ValueGetter:      () => this.Problem
                                                ? "true"
                                                : "false",

                    Attributes:       new VariableAttribute(
                                          Mutability:  MutabilityTypes.ReadOnly
                                      ),

                    Characteristics:  new VariableCharacteristics(
                                          DataType:    DataTypes.Boolean
                                      ),

                    Description:      I18NString.Create("Whether locking or unlocking failed.")

                )
            );

            #endregion

        }

        #endregion


        #region (internal) Move(Locked)

        /// <summary>
        /// Try to lock or to unlock the plug.
        /// </summary>
        /// <returns>Whether this worked.</returns>
        internal Boolean Move(Boolean Locked)
        {

            if (!IsJammed)
                Active = Locked;

            Problem = IsJammed;

            return !IsJammed;

        }

        #endregion

    }

}
