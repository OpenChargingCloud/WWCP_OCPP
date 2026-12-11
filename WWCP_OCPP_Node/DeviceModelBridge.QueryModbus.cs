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

using cloud.charging.open.protocols.WWCP.Node;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

using OCPPv1_6 = cloud.charging.open.protocols.OCPPv1_6;
using OCPPv2_1 = cloud.charging.open.protocols.OCPPv2_1;

#endregion

namespace cloud.charging.open.protocols.OCPP.Node
{

    /// <summary>
    /// QueryModbus of the white paper "QueryModbus" (SecureModbus/QueryModbus.md):
    /// a CSMS has the node send one Modbus request to the meter of an EVSE, as
    /// it talks to it, or signed in as somebody else, and say what came back.
    /// </summary>
    /// <remarks>
    /// Answered by <see cref="IModbusQueryNode.QueryModbusAsync"/> of the node,
    /// as the meter test of the web interface and queryModbus of the command
    /// line are, so that none of the three can say something about a meter the
    /// others do not. What this adds is OCPP's: who asked, the way of signing
    /// in read from its text, and Rejected with a reason code where nothing was
    /// sent - every other outcome is an answer, and Accepted. A node that reads
    /// no meter - one that does not implement IModbusQueryNode - says so with
    /// the reason code NoMeter.
    /// </remarks>
    public sealed partial class DeviceModelBridge
    {

        #region QueryModbus(Request, CancellationToken = default)

        /// <summary>
        /// Answer a QueryModbus request of OCPP 2.1.
        /// </summary>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        public async Task<OCPPv2_1.CS.QueryModbusResponse> QueryModbus(OCPPv2_1.CSMS.QueryModbusRequest  Request,
                                                                       CancellationToken                 CancellationToken   = default)
        {

            var (result, refused) = await QueryModbus(Request.EVSE,
                                                      Request.Meter,
                                                      Request.Function,
                                                      Request.Address,
                                                      Request.Count,
                                                      Request.Values,
                                                      Request.Unit,
                                                      Request.Identity,
                                                      Request.Credentials,
                                                      Request.NewConnection,
                                                      Request.QueryTimeout,
                                                      Request.NetworkPath,
                                                      CancellationToken);

            if (refused is not null)
                return OCPPv2_1.CS.QueryModbusResponse.Rejected(Request, refused.RejectedWith ?? ModbusQueryRefusals.InvalidRequest, refused.Error ?? "", refused.EVSE);

            if (!result!.IsAccepted)
                return OCPPv2_1.CS.QueryModbusResponse.Rejected(Request, result.RejectedWith!, result.Error ?? result.RejectedWith!, result.EVSE ?? Request.EVSE);

            return new OCPPv2_1.CS.QueryModbusResponse(
                       Request,
                       OCPPv2_1.GenericStatus.Accepted,
                       EVSE:                 result.EVSE ?? Request.EVSE,
                       Unit:                 result.Unit,
                       Function:             result.Function,
                       Address:              result.Address,
                       Count:                result.Count,
                       Transport:            result.Transport,
                       URL:                  result.URL,
                       Connection:           result.Connection,
                       Outcome:              result.Outcome,
                       Registers:            result.Registers,
                       ExceptionCode:        result.ExceptionCode,
                       ExceptionName:        result.Exception,
                       RequestPDU:           result.RequestPDU,
                       ResponsePDU:          result.ResponsePDU,
                       SignedInAs:           result.SignedInAs is ModbusQueryClient client
                                                 ? new OCPPv2_1.ModbusClient(client.Credentials,
                                                                             client.Method,
                                                                             client.Login,
                                                                             client.Identity,
                                                                             client.Role,
                                                                             client.Fingerprint,
                                                                             client.NotAfter)
                                                 : null,
                       Meter:                result.Meter is ModbusQueryMeter meter
                                                 ? new OCPPv2_1.ModbusMeterAuthentication(meter.Accepted,
                                                                                          meter.Status,
                                                                                          meter.CertificateFingerprint,
                                                                                          meter.RootFingerprint,
                                                                                          meter.HostKeyFingerprint,
                                                                                          meter.TLSVersion,
                                                                                          meter.CipherSuite)
                                                 : null,
                       QueryRuntime:         result.Runtime,
                       Error:                result.Error,
                       SerializationFormat:  Request.SerializationFormat
                   );

        }

        #endregion

        #region QueryModbus(Request, CancellationToken = default)

        /// <summary>
        /// Answer a QueryModbus request of OCPP 1.6.
        /// </summary>
        /// <remarks>
        /// As for OCPP 2.1, with the EVSE as n of the configuration keys
        /// meters.&lt;n&gt; - the same number - and with the reason code as a
        /// property of its own, as OCPP 1.6 has no StatusInfo.
        /// </remarks>
        /// <param name="Request">The QueryModbus request.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        public async Task<OCPPv1_6.CP.QueryModbusResponse> QueryModbus(OCPPv1_6.CS.QueryModbusRequest  Request,
                                                                       CancellationToken               CancellationToken   = default)
        {

            var (result, refused) = await QueryModbus(Request.EVSE,
                                                      Request.Meter,
                                                      Request.Function,
                                                      Request.Address,
                                                      Request.Count,
                                                      Request.Values,
                                                      Request.Unit,
                                                      Request.Identity,
                                                      Request.Credentials,
                                                      Request.NewConnection,
                                                      Request.QueryTimeout,
                                                      Request.NetworkPath,
                                                      CancellationToken);

            if (refused is not null)
                return OCPPv1_6.CP.QueryModbusResponse.Rejected(Request, refused.RejectedWith ?? ModbusQueryRefusals.InvalidRequest, refused.Error ?? "", refused.EVSE);

            if (!result!.IsAccepted)
                return OCPPv1_6.CP.QueryModbusResponse.Rejected(Request, result.RejectedWith!, result.Error ?? result.RejectedWith!, result.EVSE ?? Request.EVSE);

            return new OCPPv1_6.CP.QueryModbusResponse(
                       Request,
                       OCPPv1_6.GenericStatus.Accepted,
                       EVSE:                 result.EVSE ?? Request.EVSE,
                       Unit:                 result.Unit,
                       Function:             result.Function,
                       Address:              result.Address,
                       Count:                result.Count,
                       Transport:            result.Transport,
                       URL:                  result.URL,
                       Connection:           result.Connection,
                       Outcome:              result.Outcome,
                       Registers:            result.Registers,
                       ExceptionCode:        result.ExceptionCode,
                       ExceptionName:        result.Exception,
                       RequestPDU:           result.RequestPDU,
                       ResponsePDU:          result.ResponsePDU,
                       SignedInAs:           result.SignedInAs is ModbusQueryClient client
                                                 ? new OCPPv1_6.ModbusClient(client.Credentials,
                                                                             client.Method,
                                                                             client.Login,
                                                                             client.Identity,
                                                                             client.Role,
                                                                             client.Fingerprint,
                                                                             client.NotAfter)
                                                 : null,
                       Meter:                result.Meter is ModbusQueryMeter meter
                                                 ? new OCPPv1_6.ModbusMeterAuthentication(meter.Accepted,
                                                                                          meter.Status,
                                                                                          meter.CertificateFingerprint,
                                                                                          meter.RootFingerprint,
                                                                                          meter.HostKeyFingerprint,
                                                                                          meter.TLSVersion,
                                                                                          meter.CipherSuite)
                                                 : null,
                       QueryRuntime:         result.Runtime,
                       Error:                result.Error,
                       SerializationFormat:  Request.SerializationFormat
                   );

        }

        #endregion


        #region (private) QueryModbus(EVSE, Meter, Function, Address, Count, Values, Unit, Identity, Credentials, NewConnection, Timeout, NetworkPath, CancellationToken)

        /// <summary>
        /// What both versions share: the way of signing in read from its text,
        /// whom to name as having asked, and the node asked - or a refusal where
        /// the node reads no meter or the request cannot be put to it.
        /// </summary>
        /// <returns>The node's result, or a refusal of the bridge's own.</returns>
        private async Task<(ModbusQueryResult? Result, ModbusQueryResult? Refused)>

            QueryModbus(UInt32?              EVSE,
                        String?              Meter,
                        Int64                Function,
                        Int64                Address,
                        Int64?               Count,
                        IEnumerable<Int64>   Values,
                        Int64?               Unit,
                        String?              Identity,
                        String?              Credentials,
                        Boolean?             NewConnection,
                        TimeSpan?            Timeout,
                        NetworkPath?         NetworkPath,
                        CancellationToken    CancellationToken)

        {

            if (node is not IModbusQueryNode modbusQueryNode)
                return (null, ModbusQueryResult.Rejected(ModbusQueryRefusals.NoMeter,
                                                         $"This {node.Kind.Name} reads no meter.",
                                                         EVSE));

            if (!TryParseCredentials(Credentials, out var credentials, out var error))
                return (null, ModbusQueryResult.Rejected(ModbusQueryRefusals.InvalidRequest, error, EVSE));

            var askedBy = ChangeOrigin.OCPP(NetworkPath is { Length: > 0 } path
                                                ? path.Source.ToString()
                                                : "CSMS");

            var values  = Values.ToArray();

            // The line the web interface and the command line write, naming
            // whoever sent the request.
            node.Log.Info($"'{askedBy}' asked this {node.Kind.Name} over OCPP to send Modbus function {Function} at {Address} to {(Meter is not null ? $"the meter '{Meter}'" : $"the meter of EVSE {EVSE}")}.",
                          "modbus", "test", "ocpp");

            var result = await modbusQueryNode.QueryModbusAsync(
                                   new ModbusQuery(
                                       EVSE,
                                       Function,
                                       Address,
                                       Count,
                                       values.Length > 0 ? values : null,
                                       Unit,
                                       Identity,
                                       credentials,
                                       NewConnection ?? false,
                                       Timeout,
                                       askedBy,
                                       Meter
                                   ),
                                   CancellationToken
                               );

            return (result, null);

        }

        #endregion

        #region (static)  TryParseCredentials(Text, out Credentials, out ErrorResponse)

        /// <summary>
        /// The way of signing in of a QueryModbus request: Configured, Ephemeral
        /// or None, as the white paper writes them; nothing for Configured.
        /// </summary>
        /// <param name="Text">The text of the request.</param>
        /// <param name="Credentials">The way of signing in; null for Configured.</param>
        /// <param name="ErrorResponse">Why the text is none of them.</param>
        public static Boolean TryParseCredentials(String?                           Text,
                                                  out ModbusQueryCredentials?       Credentials,
                                                  [NotNullWhen(false)] out String?  ErrorResponse)
        {

            Credentials    = null;
            ErrorResponse  = null;

            switch (Text)
            {

                case null:
                    return true;

                case nameof(ModbusQueryCredentials.Configured):
                    Credentials = ModbusQueryCredentials.Configured;
                    return true;

                case nameof(ModbusQueryCredentials.Ephemeral):
                    Credentials = ModbusQueryCredentials.Ephemeral;
                    return true;

                case nameof(ModbusQueryCredentials.None):
                    Credentials = ModbusQueryCredentials.None;
                    return true;

                default:
                    ErrorResponse = $"'{Text}' is no way of signing in: Configured, Ephemeral or None.";
                    return false;

            }

        }

        #endregion

    }

}
