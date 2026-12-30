/*
 * Copyright (c) 2014-2025 GraphDefined GmbH <achim.friedland@graphdefined.com>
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
using org.GraphDefined.Vanaheimr.Hermod;
using org.GraphDefined.Vanaheimr.Hermod.DNS;
using org.GraphDefined.Vanaheimr.Hermod.Mail;
using org.GraphDefined.Vanaheimr.Hermod.HTTP;
using org.GraphDefined.Vanaheimr.Hermod.SMTP;
using org.GraphDefined.Vanaheimr.Hermod.WebSocket;
using org.GraphDefined.Vanaheimr.Norn.NTS;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.NetworkingNode;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.TimeServer
{

    #region (class) ChargingStationConnector

    /// <summary>
    /// A connector at a charging station.
    /// </summary>
    public class ChargingStationConnector
    {

        #region Properties

        public Connector_Id    Id               { get; }
        public ConnectorType  ConnectorType    { get; }

        #endregion

        #region ChargingStationConnector(Id, ConnectorType)

        public ChargingStationConnector(Connector_Id    Id,
                                        ConnectorType  ConnectorType)
        {

            this.Id             = Id;
            this.ConnectorType  = ConnectorType;

        }

        #endregion

    }

    #endregion

    #region (class) ChargingStationEVSE

    /// <summary>
    /// An EVSE at a charging station.
    /// </summary>
    public class ChargingStationEVSE
    {

        #region Properties

        public EVSE_Id            Id                       { get; }

        public Reservation_Id?    ReservationId            { get; set; }

        public OperationalStatus  AdminStatus              { get; set; }

        public ConnectorStatus    Status                   { get; set; }


        public String?            MeterType                { get; set; }
        public String?            MeterSerialNumber        { get; set; }
        public String?            MeterPublicKey           { get; set; }


        public Boolean            IsReserved               { get; set; }

        public Boolean            IsCharging               { get; set; }

        public IdToken?           IdToken                  { get; set; }

        public IdToken?           GroupIdToken             { get; set; }

        public Transaction_Id?    TransactionId            { get; set; }

        public RemoteStart_Id?    RemoteStartId            { get; set; }

        public ChargingProfile?   ChargingProfile          { get; set; }


        public DateTime?          StartTimestamp           { get; set; }

        public Decimal?           MeterStartValue          { get; set; }

        public String?            SignedStartMeterValue    { get; set; }

        public DateTime?          StopTimestamp            { get; set; }

        public Decimal?           MeterStopValue           { get; set; }

        public String?            SignedStopMeterValue     { get; set; }


        public Tariff?    DefaultChargingTariff    { get; set; }

        #endregion

        #region ChargingStationEVSE(Id, AdminStatus, ...)

        public ChargingStationEVSE(EVSE_Id                                 Id,
                                   OperationalStatus                       AdminStatus,
                                   String?                                 MeterType           = null,
                                   String?                                 MeterSerialNumber   = null,
                                   String?                                 MeterPublicKey      = null,
                                   IEnumerable<ChargingStationConnector>?  Connectors          = null)
        {

            this.Id                 = Id;
            this.AdminStatus        = AdminStatus;
            this.MeterType          = MeterType;
            this.MeterSerialNumber  = MeterSerialNumber;
            this.MeterPublicKey     = MeterPublicKey;
            this.connectors         = Connectors is not null && Connectors.Any()
                                          ? new HashSet<ChargingStationConnector>(Connectors)
                                          : new HashSet<ChargingStationConnector>();

        }

        #endregion


        #region Connectors

        private readonly HashSet<ChargingStationConnector> connectors;

        public IEnumerable<ChargingStationConnector> Connectors
            => connectors;

        public Boolean TryGetConnector(Connector_Id ConnectorId, out ChargingStationConnector? Connector)
        {

            Connector = connectors.FirstOrDefault(connector => connector.Id == ConnectorId);

            return Connector is not null;

        }

        #endregion


    }

    #endregion


    /// <summary>
    /// An abstract time server node.
    /// </summary>
    public abstract class ATimeServerNode : AOCPPNetworkingNode,
                                            ITimeServerNode
    {

        #region Data

      //  private readonly HTTPExtAPI  HTTPAPI;

        #endregion

        #region Properties

        /// <summary>
        /// The time server vendor identification.
        /// </summary>
        [Mandatory]
        public String                      VendorName                 { get; }      = "";

        /// <summary>
        ///  The time server model identification.
        /// </summary>
        [Mandatory]
        public String                      Model                      { get; }      = "";

        /// <summary>
        /// The optional serial number of the time server.
        /// </summary>
        [Optional]
        public String?                     SerialNumber               { get; }

        /// <summary>
        /// The optional firmware version of the time server.
        /// </summary>
        [Optional]
        public String?                     SoftwareVersion            { get; }


        /// <summary>
        /// The time at the CSMS.
        /// </summary>
        public DateTimeOffset?             CSMSTime                   { get; set; }



        public HTTPAPI?                    HTTPAPI                           { get; }

        public WebAPI?                     WebAPI                            { get; }
        public HTTPPath?                   WebAPI_Path                       { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new abstract time server node.
        /// </summary>
        /// <param name="Id">The unique identification of this time server node.</param>
        public ATimeServerNode(NetworkingNode_Id  Id,
                            String             VendorName,
                            String             Model,
                            String?            SerialNumber                   = null,
                            String?            SoftwareVersion                = null,
                            I18NString?        Description                    = null,
                            CustomData?        CustomData                     = null,

                            SignaturePolicy?   SignaturePolicy                = null,
                            SignaturePolicy?   ForwardingSignaturePolicy      = null,

                            Boolean            HTTPAPI_Disabled               = false,
                            IPPort?            HTTPAPI_Port                   = null,
                            String?            HTTPAPI_ServerName             = null,
                            String?            HTTPAPI_ServiceName            = null,
                            EMailAddress?      HTTPAPI_RobotEMailAddress      = null,
                            String?            HTTPAPI_RobotGPGPassphrase     = null,
                            Boolean            HTTPAPI_EventLoggingDisabled   = false,

                            WebAPI?            WebAPI                         = null,
                            Boolean            WebAPI_Disabled                = false,
                            HTTPPath?          WebAPI_Path                    = null,

                            WebSocketServer?   ControlWebSocketServer         = null,

                            Boolean            DisableSendHeartbeats          = false,
                            TimeSpan?          SendHeartbeatsEvery            = null,
                            TimeSpan?          DefaultRequestTimeout          = null,

                            Boolean            DisableMaintenanceTasks        = false,
                            TimeSpan?          MaintenanceEvery               = null,
                            DNSClient?         DNSClient                      = null,

                            TimeProvider?      Clock                          = null,

                            Func<ATimeServerNode, NTSServer>?  NTSServer   = null)

            : base(Id,
                   Description,
                   CustomData,

                   SignaturePolicy,
                   ForwardingSignaturePolicy,

                   !HTTPAPI_Disabled
                       ? new HTTPExtAPI(
                             new HTTPServer(
                                 TCPPort:             HTTPAPI_Port       ?? IPPort.Auto,
                                 HTTPServerName:      HTTPAPI_ServerName ?? "GraphDefined OCPP Test TimeServer",
                                 DNSClient:           DNSClient,
                                 AutoStart:           true
                             ),
                             HTTPServerName:          "GraphDefined OCPP Test TimeServer",
                             HTTPServiceName:         "GraphDefined OCPP Test TimeServer Service",
                             APIRobotEMailAddress:    EMailAddress.Parse("GraphDefined OCPP Test TimeServer Robot <robot@charging.cloud>"),
                             APIRobotGPGPassphrase:   "test123",
                             SMTPSubmissionClient:    new NullMailer()
                         )
                       : null,
                   ControlWebSocketServer,

                   DisableSendHeartbeats,
                   SendHeartbeatsEvery,

                   DefaultRequestTimeout ?? TimeSpan.FromMinutes(1),

                   DisableMaintenanceTasks,
                   MaintenanceEvery,

                   DNSClient,
                   Clock)

        {

            // Not a property initialiser: those run before the constructor
            // and so cannot reach this node's clock. Until a CSMS says
            // otherwise, the time this node was built is the best guess.
            CSMSTime = Now;

            if (VendorName.IsNullOrEmpty())
                throw new ArgumentNullException(nameof(VendorName),  "The given vendor name must not be null or empty!");

            if (Model.     IsNullOrEmpty())
                throw new ArgumentNullException(nameof(Model),       "The given model must not be null or empty!");

            this.VendorName               = VendorName;
            this.Model                    = Model;
            this.SerialNumber             = SerialNumber;
            this.SoftwareVersion          = SoftwareVersion;

            // It does not listen before somebody starts it: see StartTimeServer().
            this.NTSServer                = NTSServer?.Invoke(this) ?? new NTSServer(
                                                                           MasterKeysFilePath:  null,
                                                                           TimeProvider:        this.Clock
                                                                       );

            #region Setup Web-/Upload-/DownloadAPIs

            this.WebAPI_Path              = WebAPI_Path ?? HTTPPath.Parse("webapi");

            if (HTTPExtAPI is not null)
            {

                this.HTTPAPI              = HTTPAPI ?? new HTTPAPI(
                                                           this,
                                                           HTTPExtAPI,
                                                           EventLoggingDisabled: HTTPAPI_EventLoggingDisabled
                                                       );

                #region HTTP API Security Settings

                this.HTTPExtAPI.HTTPServer.AddPipeline(
                    new AnonymousAccessPipeline(
                        // Allow some URLs for anonymous access...
                        request => request.Path.StartsWith(HTTPExtAPI.URLPathPrefix + this.WebAPI_Path)
                    )
                );

                #endregion

                if (!WebAPI_Disabled)
                {

                    this.WebAPI           = WebAPI ?? new WebAPI(
                                                          this,
                                                          HTTPExtAPI.HTTPServer,
                                                          URLPathPrefix:   this.WebAPI_Path
                                                      );

                }

            }

            #endregion

        }

        #endregion


        #region StartTimeServer() / StopTimeServer()

        /// <summary>
        /// Whether the keys for its time server are also handed out over connections without TLS, as
        /// something else protects them.
        /// </summary>
        public Boolean    HandsOutTimeKeysWithoutTLS    { get; set; }

        /// <summary>
        /// Tells everybody the time who has the keys for it.
        /// </summary>
        public NTSServer  NTSServer                     { get; }


        /// <summary>
        /// Answer whoever asks for the time from now on.
        /// </summary>
        public Task StartTimeServer(CancellationToken CancellationToken = default)
            => NTSServer.Start(CancellationToken);

        /// <summary>
        /// Do not answer any more.
        /// </summary>
        public Task StopTimeServer()
            => NTSServer.ShutdownAsync();

        #endregion


        #region (override) HandleErrors(Module, Caller, ErrorResponse)

        public override Task HandleErrors(String  Module,
                                          String  Caller,
                                          String  ErrorResponse)
        {

            DebugX.Log($"{Module}.{Caller}: {ErrorResponse}");

            return base.HandleErrors(
                       Module,
                       Caller,
                       ErrorResponse
                   );

        }

        #endregion

        #region (override) HandleErrors(Module, Caller, ExceptionOccurred)

        public override Task HandleErrors(String     Module,
                                          String     Caller,
                                          Exception  ExceptionOccurred)
        {

            DebugX.LogException(ExceptionOccurred, $"{Module}.{Caller}");

            return base.HandleErrors(
                       Module,
                       Caller,
                       ExceptionOccurred
                   );

        }

        #endregion


    }

}
