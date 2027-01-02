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

using System.Collections.Concurrent;
using System.Globalization;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.WWCP.NetworkingNode;
using cloud.charging.open.protocols.OCPPv1_6.CS;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6.CP
{

    /// <summary>
    /// The transactions of a <see cref="TestChargePointNode"/> and the status of its connectors:
    /// what happens at its simulator and what its central system asks for, and what the central
    /// system is told of both (OCPP 1.6, 4.7 - 4.10, 5.11 and 5.12).
    /// </summary>
    /// <remarks>
    /// A transaction begins as soon as somebody is authorized and the EV is connected, whichever
    /// comes first. It ends when the same card, another one of its group or the central system
    /// stops it, when the EV is disconnected, when the central system does not accept the card,
    /// or with a reset.
    ///
    /// A fault does not end it: the connector is Faulted, and goes on where it was once the fault
    /// is resolved (4.9, I1 - I8).
    ///
    /// A connector that is taken out of service during a transaction is Unavailable once this has
    /// ended (5.2, and 4.9, C8 - F8), and so is the charge point once its last one has.
    ///
    /// The configuration keys are read whenever they matter. A charge point that does not have
    /// them behaves as the defaults here say, and does not list them.
    ///
    /// What concerns a transaction is kept in <see cref="Queue"/> until the central system has taken
    /// it, and is sent in chronological order, whichever connector it is about (3.7). What the central
    /// system does not process is sent again, up to TransactionMessageAttempts times (3.7.1); without
    /// a connection it waits. The status of a connector waits for nothing but a first attempt to
    /// send what happened there before.
    /// </remarks>
    public sealed partial class ChargePointTransactions : IDisposable
    {

        #region (class) ATransaction

        private sealed class ATransaction(IdToken  IdTag,
                                          String?  Reference   = null)
        {

            public IdToken           IdTag               { get; } = IdTag;

            /// <summary>
            /// What the charge point calls the transaction, as long as the central system has not said
            /// what it calls it.
            /// </summary>
            public String            Reference           { get; } = Reference ?? Guid.NewGuid().ToString("N");

            /// <summary>
            /// What the central system calls the transaction, once it has said so.
            /// </summary>
            public Transaction_Id?   Id                  { get; set; }

            /// <summary>
            /// The meter reading in Wh that ends the energy, where the identification tag was not accepted.
            /// </summary>
            public Decimal?          EnergyLimit         { get; set; }

            public Boolean           IsEnergyWithheld    { get; set; }

            /// <summary>
            /// When something last happened to it.
            /// </summary>
            public DateTimeOffset    LastSeen            { get; set; }

            /// <summary>
            /// The meter values for the end of the transaction (StopTxnSampledData, StopTxnAlignedData).
            /// </summary>
            public List<MeterValue>  Samples             { get; } = [];

        }

        #endregion

        #region (class) AtAConnector

        private sealed class AtAConnector(ChargePointConnector Connector)
        {

            public ChargePointConnector         Connector       { get; } = Connector;
            public ConcurrentQueue<Func<Task>>  ToBeSent        { get; } = [];

            /// <summary>
            /// Since when the connector has the status it has now.
            /// </summary>
            public DateTimeOffset?              StatusSince     { get; set; }

            /// <summary>
            /// Whether the charging profiles allowed nothing when somebody last looked. They may say
            /// something else as time goes by, and the status is another one only when this is noticed.
            /// </summary>
            public Boolean                      IsStopped       { get; set; }

            public SemaphoreSlim                Sending         { get; } = new (1, 1);

            public ATransaction?                Transaction     { get; set; }

            /// <summary>
            /// The group of whoever is authorized.
            /// </summary>
            public IdToken?                     ParentIdTag     { get; set; }

            /// <summary>
            /// Whether a transaction has ended, and its EV or its cable is still there.
            /// </summary>
            public Boolean                      IsFinishing     { get; set; }

            /// <summary>
            /// Whose cable stays locked although nobody is authorized any more, until whoever it
            /// belongs to is there again (UnlockConnectorOnEVSideDisconnect).
            /// </summary>
            public (IdToken IdTag, IdToken? ParentIdTag)?  HeldFor  { get; set; }

            public ITimer?                      EVConnection    { get; set; }
            public ITimer?                      MeterValues     { get; set; }

        }

        #endregion

        #region Data

        /// <summary>
        /// How many messages about transactions are kept at most.
        /// </summary>
        internal const   Int32                                             MaxMessages  = 10_000;

        private readonly TestChargePointNode                               chargePoint;
        private readonly ConcurrentDictionary<Connector_Id, AtAConnector>  connectors   = [];
        private readonly Object                                            chargePointLock    = new();
        private          ChargePointStatus                                 chargePointStatus  = ChargePointStatus.Available;
        private          Boolean                                           isDisposed;

        private readonly Object                                            queueLock          = new();
        private readonly SemaphoreSlim                                     sending            = new (1, 1);
        private          ITimer?                                           putOff;
        private          (String? Id, Int64 Times)                         failed;

        private const    String                                            energy       = "Energy.Active.Import.Register";

        private const    String                                            startTransaction   = "StartTransaction";
        private const    String                                            stopTransaction    = "StopTransaction";
        private const    String                                            meterValues        = "MeterValues";

        #endregion

        #region Properties

        /// <summary>
        /// The messages about transactions the central system has not taken yet: in memory, unless a
        /// queue kept in a file is given.
        /// </summary>
        /// <remarks>
        /// Each one says which transaction it is about, in the words of the charge point, and what is
        /// to be sent.
        /// </remarks>
        public MessageQueue Queue { get; set; }

        #endregion

        #region Constructor(s)

        internal ChargePointTransactions(TestChargePointNode ChargePoint)
        {
            this.chargePoint  = ChargePoint;
            this.Queue        = new MessageQueue(
                                    MaxMessages:  MaxMessages,
                                    Clock:        ChargePoint.Clock.SteadyClock()
                                );
            this.intervals    = new AlignedTimer(
                                    ChargePoint.Clock,
                                    () => ChargePoint.Now,
                                    () => ClockAlignedDataInterval,
                                    AnIntervalBegins,
                                    e  => DebugX.LogException(e, $"Charge point '{ChargePoint.Id}': its clock-aligned meter values")
                                );
        }

        #endregion


        #region The configuration keys

        private Int64 NumberOf(String Key, Int64 Default)

            => Int64.TryParse(chargePoint.ValueOf(Key), CultureInfo.InvariantCulture, out var number) && number >= 0
                   ? number
                   : Default;

        private Boolean Is(String Key, Boolean Default)

            => Boolean.TryParse(chargePoint.ValueOf(Key), out var yes)
                   ? yes
                   : Default;

        private Boolean HasEnergy(String Key, Boolean Default)

            => chargePoint.ValueOf(Key) is String measurands
                   ? measurands.Split(',').Any(measurand => measurand.Trim() == energy)
                   : Default;


        private TimeSpan  ConnectionTimeOut
            => TimeSpan.FromSeconds(NumberOf(ConfigurationKey.Keys.ConnectionTimeOut,        60));

        private TimeSpan  MeterValueSampleInterval
            => TimeSpan.FromSeconds(NumberOf(ConfigurationKey.Keys.MeterValueSampleInterval,  0));

        private Boolean   StopTransactionOnEVSideDisconnect
            => Is(ConfigurationKey.Keys.StopTransactionOnEVSideDisconnect, true);

        private Boolean   UnlockConnectorOnEVSideDisconnect
            => Is(ConfigurationKey.Keys.UnlockConnectorOnEVSideDisconnect, true);

        private Boolean   StopTransactionOnInvalidId
            => Is(ConfigurationKey.Keys.StopTransactionOnInvalidId,        true);

        private Boolean   AuthorizeRemoteTxRequests
            => Is(ConfigurationKey.Keys.AuthorizeRemoteTxRequests,         false);

        private Int64     TransactionMessageAttempts
            => Math.Max(1, NumberOf(ConfigurationKey.Keys.TransactionMessageAttempts,       3));

        private TimeSpan  TransactionMessageRetryInterval
            => TimeSpan.FromSeconds(NumberOf(ConfigurationKey.Keys.TransactionMessageRetryInterval, 60));

        #endregion

        #region StatusOfTheChargePoint

        /// <summary>
        /// The status of the charge point itself, which is connector 0: it is no sum of the others (4.9).
        /// </summary>
        public ChargePointStatus StatusOfTheChargePoint

            => chargePoint.Availability == Availabilities.Inoperative &&
              !connectors.Values.Any(at => at.Transaction is not null)
                   ? ChargePointStatus.Unavailable
                   : ChargePointStatus.Available;


        /// <summary>
        /// The status of the charge point, which its central system is about to be told.
        /// </summary>
        /// <param name="HasChanged">Whether it was told another one before.</param>
        internal ChargePointStatus TellTheChargePoint(out Boolean HasChanged)
        {
            lock (chargePointLock)
            {

                var status         = StatusOfTheChargePoint;

                HasChanged         = status != chargePointStatus;
                chargePointStatus  = status;

                return status;

            }
        }

        #endregion

        #region StatusOf(Connector) / (internal) StatusSince(Connector)

        /// <summary>
        /// The status of a connector (4.9).
        /// </summary>
        public ChargePointStatus StatusOf(ChargePointConnector Connector)
        {

            var at = At(Connector);

            lock (at)
                return StatusOf(at);

        }


        /// <summary>
        /// Since when a connector has the status it has now, or null where it never had another one.
        /// </summary>
        internal DateTimeOffset? StatusSince(ChargePointConnector Connector)
        {

            var at = At(Connector);

            lock (at)
                return at.StatusSince;

        }


        private ChargePointStatus StatusOf(AtAConnector At)
        {

            var connector = At.Connector;

            if (connector.Fault.HasValue)
                return ChargePointStatus.Faulted;

            if (At.Transaction is ATransaction transaction)
                return !connector.IsEVConnected
                           ? ChargePointStatus.SuspendedEV

                           // It has precedence where both do not want to.
                           : connector.IsEVSESuspended || transaction.IsEnergyWithheld || At.IsStopped
                                 ? ChargePointStatus.SuspendedEVSE

                                 : connector.IsEVSuspended || !connector.IsEVReady
                                       ? ChargePointStatus.SuspendedEV
                                       : ChargePointStatus.Charging;

            // A connector becomes Unavailable once its transaction is over (C8, D8, E8, F8).
            if (connector.Availability == Availabilities.Inoperative)
                return ChargePointStatus.Unavailable;

            // Where it is reserved, whom it is reserved for is there (G2).
            if (connector.AuthorizedIdTag.HasValue)
                return ChargePointStatus.Preparing;

            if (At.IsFinishing)
                return ChargePointStatus.Finishing;

            if (connector.IsReserved)
                return ChargePointStatus.Reserved;

            return connector.IsPluggedIn || connector.IsParkingBayOccupied
                       ? ChargePointStatus.Preparing
                       : ChargePointStatus.Available;

        }

        #endregion


        #region (internal) Change(Connector, What, Before = null)

        /// <summary>
        /// Something changes at a connector: do what follows from it, and tell the central system.
        /// </summary>
        /// <param name="Connector">The connector.</param>
        /// <param name="What">What changes.</param>
        /// <param name="Before">What to do before the central system is told.</param>
        internal async Task Change(ChargePointConnector  Connector,
                                   Action                What,
                                   Func<Task>?           Before   = null)
        {

            var at = At(Connector);

            Do(at, What);

            if (Before is not null)
                await Before();

            await Send(at);

        }

        #endregion

        #region (internal) StopWith(Connector, IdTag, KnownParentIdTag = null)

        /// <summary>
        /// Whoever is authorized presents the same identification tag again: the charging stops,
        /// or does not begin (4.9, B1), and nobody has to be asked (4.1). The same is true for
        /// whoever the charge point knows to be of the same group.
        /// </summary>
        /// <returns>False, where it is another identification tag, or nobody is authorized.</returns>
        internal async Task<Boolean> StopWith(ChargePointConnector  Connector,
                                              IdToken               IdTag,
                                              IdToken?              KnownParentIdTag   = null)
        {

            var at      = At(Connector);
            var isSame  = false;

            Do(at, () => {

                isSame = Connector.AuthorizedIdTag == IdTag ||
                        (Connector.AuthorizedIdTag.HasValue && KnownParentIdTag.HasValue && at.ParentIdTag == KnownParentIdTag);

                if (isSame)
                    End(at, Reasons.Local, IdTag);

                else
                    isSame = Release(at, IdTag, KnownParentIdTag);

            });

            await Send(at);

            return isSame;

        }

        #endregion

        #region (internal) Authorized(Connector, IdTag, ParentIdTag)

        /// <summary>
        /// The central system accepted an identification tag. It begins something, or ends what
        /// one of the same group began.
        /// </summary>
        internal async Task Authorized(ChargePointConnector  Connector,
                                       IdToken               IdTag,
                                       IdToken?              ParentIdTag)
        {

            var at = At(Connector);

            Do(at, () => {

                if (Connector.AuthorizedIdTag.HasValue)
                {
                    if (ParentIdTag.HasValue && at.ParentIdTag == ParentIdTag)
                        End(at, Reasons.Local, IdTag);
                }

                else if (Release(at, IdTag, ParentIdTag))
                { }

                // It may have gone out of service, or the cable of somebody else is still locked.
                else if (Connector.Availability == Availabilities.Inoperative ||
                        (at.HeldFor is not null && !IsHeldFor(at, IdTag, ParentIdTag)))
                { }

                // Whom a connector is reserved for is no question of the central system alone (5.13).
                else if (!Connector.IsReserved || Connector.IdToken == IdTag)
                {
                    Connector.AuthorizedIdTag  = IdTag;
                    at.ParentIdTag             = ParentIdTag;
                }

            });

            await Send(at);

        }

        #endregion


        #region (internal) ConnectorFor(RemoteStart) / Start(RemoteStart, Connector)

        /// <summary>
        /// Where the transaction the central system asks for can begin, or null for nowhere. Where
        /// it leaves the choice to the charge point, an EV that is waiting comes first (5.11).
        /// </summary>
        internal ChargePointConnector? ConnectorFor(RemoteStartTransactionRequest RemoteStart)

            => !chargePoint.IsAccepted
                   ? null
                   : chargePoint.Connectors.
                         Where  (connector => RemoteStart.ConnectorId is null || connector.Id == RemoteStart.ConnectorId).
                         Where  (connector => !connector.AuthorizedIdTag.HasValue                       &&
                                              (At(connector).HeldFor is null || At(connector).HeldFor?.IdTag == RemoteStart.IdTag) &&
                                              !connector.Fault.HasValue                                 &&
                                               connector.Availability != Availabilities.Inoperative     &&
                                             (!connector.IsReserved || connector.IdToken == RemoteStart.IdTag)).
                         OrderByDescending(connector => connector.IsEVConnected).
                         ThenBy           (connector => connector.Id).
                         FirstOrDefault();


        /// <summary>
        /// Begin the transaction the central system asks for.
        /// </summary>
        internal async Task Start(RemoteStartTransactionRequest  RemoteStart,
                                  ChargePointConnector           Connector)
        {

            IdToken? parentIdTag = null;

            if (AuthorizeRemoteTxRequests)
            {

                // As if somebody was there: the list and the cache come first (5.11).
                if (await chargePoint.Authorization.Authorize(RemoteStart.IdTag) is not IdTagInfo idTagInfo ||
                    idTagInfo.Status != AuthorizationStatus.Accepted)
                {
                    return;
                }

                parentIdTag = idTagInfo.ParentIdTag;

            }

            var at = At(Connector);

            Do(at, () => {

                // Somebody may have been faster.
                if (Connector.AuthorizedIdTag.HasValue || Connector.Availability == Availabilities.Inoperative)
                    return;

                Connector.AuthorizedIdTag  = RemoteStart.IdTag;
                chargePoint.SmartCharging.BeginsWith(Connector, RemoteStart.ChargingProfile);
                at.ParentIdTag             = parentIdTag;

            });

            await Send(at);

        }

        #endregion

        #region (internal) ConnectorOf(TransactionId) / Stop(Connector, Reason)

        /// <summary>
        /// Where the given transaction is under way, or null for nowhere.
        /// </summary>
        internal ChargePointConnector? ConnectorOf(Transaction_Id TransactionId)
            => connectors.Values.FirstOrDefault(at => at.Transaction?.Id == TransactionId)?.Connector;


        /// <summary>
        /// End the transaction at the given connector, if there is one.
        /// </summary>
        internal async Task Stop(ChargePointConnector  Connector,
                                 Reasons               Reason)
        {

            var at = At(Connector);

            Do(at, () => End(at, Reason));

            await Send(at);

        }

        #endregion

        #region (internal) ChangeAvailability(ConnectorId, Availability)

        /// <summary>
        /// Take a connector out of service or put it into service again, or with connector 0 the
        /// charge point and all of its connectors (5.2).
        /// </summary>
        /// <returns>What to answer, and what to do once this answer is out.</returns>
        internal (AvailabilityStatus Status, Func<Task>? Then) ChangeAvailability(Connector_Id    ConnectorId,
                                                                                  Availabilities  Availability)
        {

            var isAll      = ConnectorId.Value == 0;
            var concerned  = chargePoint.Connectors.
                                 Where  (connector => isAll || connector.Id == ConnectorId).
                                 OrderBy(connector => connector.Id).
                                 Select (At).
                                 ToArray();

            if (!isAll && concerned.Length == 0)
                return (AvailabilityStatus.Rejected, null);

            if (isAll)
                chargePoint.Availability = Availability;

            var isScheduled = false;

            foreach (var at in concerned)
                Do(at, () => {

                    at.Connector.Availability = Availability;

                    if (Availability != Availabilities.Inoperative)
                        return;

                    if (at.Transaction is not null)
                        isScheduled = true;

                    // Who was authorized and has not begun, has to go elsewhere.
                    else
                        End(at, Reasons.Other);

                });

            return (isScheduled
                        ? AvailabilityStatus.Scheduled
                        : AvailabilityStatus.Accepted,

                    async () => {
                        foreach (var at in concerned)
                            await Send(at);
                    });

        }

        #endregion

        #region (internal) Unlock(ConnectorId)

        /// <summary>
        /// The central system wants a connector to be unlocked. A transaction there ends with this (5.18).
        /// </summary>
        /// <returns>What to answer, and what to do once this answer is out.</returns>
        internal (UnlockStatus Status, Func<Task>? Then) Unlock(Connector_Id ConnectorId)
        {

            var connector = chargePoint.Connectors.FirstOrDefault(connector => connector.Id == ConnectorId);

            if (connector?.HasLock != true)
                return (UnlockStatus.NotSupported, null);

            var at     = At(connector);
            var works  = false;

            Do(at, () => {

                if (connector.AuthorizedIdTag.HasValue || at.Transaction is not null)
                    End(at, Reasons.UnlockCommand);

                works = Move(connector, false);

                if (works)
                    at.HeldFor = null;

            });

            return (works
                        ? UnlockStatus.Unlocked
                        : UnlockStatus.UnlockFailed,

                    () => Send(at));

        }

        #endregion

        #region (private) Move(Connector, Locked) / MoveTheLock(At) / IsHeldFor(...) / Release(...)

        /// <summary>
        /// Try to lock or to unlock a connector. Where this fails, the connector is faulty.
        /// </summary>
        private static Boolean Move(ChargePointConnector  Connector,
                                    Boolean               Locked)
        {

            if (Connector.IsLockJammed)
            {
                Connector.Fault ??= ChargePointErrorCodes.ConnectorLockFailure;
                return false;
            }

            Connector.IsLocked = Locked;

            if (Connector.Fault == ChargePointErrorCodes.ConnectorLockFailure)
                Connector.Fault = null;

            return true;

        }


        /// <summary>
        /// A cable is locked as long as somebody is authorized or it is held for somebody.
        /// </summary>
        private static void MoveTheLock(AtAConnector At)
        {

            var connector     = At.Connector;
            var isToBeLocked  = connector.IsPluggedIn &&
                               (connector.AuthorizedIdTag.HasValue || At.Transaction is not null || At.HeldFor is not null);

            if (connector.HasLock && connector.IsLocked != isToBeLocked)
                Move(connector, isToBeLocked);

        }


        private static Boolean IsHeldFor(AtAConnector  At,
                                         IdToken       IdTag,
                                         IdToken?      ParentIdTag)

            => At.HeldFor is var (idTag, parentIdTag) &&
              (idTag == IdTag ||
              (ParentIdTag.HasValue && parentIdTag == ParentIdTag));


        /// <summary>
        /// Whoever left a locked cable behind is there again, and gets it.
        /// </summary>
        /// <returns>False, where no cable is locked for this identification tag.</returns>
        private static Boolean Release(AtAConnector  At,
                                       IdToken       IdTag,
                                       IdToken?      ParentIdTag)
        {

            if (At.Connector.IsEVConnected || !IsHeldFor(At, IdTag, ParentIdTag))
                return false;

            At.HeldFor = null;

            return true;

        }

        #endregion

        #region (internal) StopAll(Reason) / EndAll(Reason) / SendAll()

        /// <summary>
        /// End every transaction and tell the central system, as before a reset (5.14).
        /// </summary>
        internal async Task StopAll(Reasons Reason)
        {
            foreach (var connector in chargePoint.Connectors)
                await Stop(connector, Reason);
        }

        /// <summary>
        /// End every transaction and forget who is authorized, as a charge point does that boots:
        /// the central system is told once it has accepted the charge point.
        /// </summary>
        internal void EndAll(Reasons Reason)
        {
            foreach (var at in chargePoint.Connectors.Select(At))
                Do(at, () => End(at, Reason));
        }

        /// <summary>
        /// Tell the central system what it has not been told yet, once it has accepted the charge point.
        /// What was put off, is not any longer.
        /// </summary>
        internal async Task SendAll()
        {

            GoOn();

            foreach (var at in chargePoint.Connectors.Select(At))
            {
                Do(at, () => { });
                await Send(at);
            }

            await SendTheQueue();

        }

        #endregion


        #region (private) At(Connector)

        private AtAConnector At(ChargePointConnector Connector)
            => connectors.GetOrAdd(Connector.Id, _ => new AtAConnector(Connector));

        #endregion

        #region (private) Do(At, What)

        /// <summary>
        /// Let something change at a connector, and keep what the central system is to be told.
        /// </summary>
        private void Do(AtAConnector  At,
                        Action        What)
        {
            lock (At)
            {

                if (isDisposed)
                    return;

                if (At.Transaction is not null)
                    At.Transaction.LastSeen = chargePoint.Now;

                var connector    = At.Connector;
                var before       = (StatusOf(At), connector.Fault);
                var hadAnEV      = connector.IsEVConnected;

                What();

                var hasLostIt    = hadAnEV && !connector.IsEVConnected;

                if (hasLostIt)
                {

                    // Whoever comes next is somebody else.
                    if (At.Transaction is null || StopTransactionOnEVSideDisconnect)
                    {

                        if (connector.IsLocked                                  &&
                            connector.AuthorizedIdTag is IdToken whoseItIs      &&
                           !UnlockConnectorOnEVSideDisconnect)
                        {
                            At.HeldFor = (whoseItIs, At.ParentIdTag);
                        }

                        End(At, Reasons.EVDisconnected);

                    }

                }

                // Whoever is authorized has got the cable back.
                if (connector.AuthorizedIdTag.HasValue || !connector.IsPluggedIn)
                    At.HeldFor = null;

                MoveTheLock(At);

                if (At.IsFinishing && !connector.IsPluggedIn && !connector.IsParkingBayOccupied)
                    At.IsFinishing = false;

                if (At.Transaction is ATransaction transaction && transaction.EnergyLimit <= MeterReadingOf(connector))
                {
                    transaction.EnergyLimit       = null;
                    transaction.IsEnergyWithheld  = true;
                }

                if (At.Transaction is null                                 &&
                    connector.AuthorizedIdTag is IdToken idTag             &&
                    connector.IsEVConnected                                &&
                   !connector.Fault.HasValue                               &&
                    connector.Availability != Availabilities.Inoperative   &&
                    chargePoint.IsAccepted)
                {
                    Begin(At, idTag);
                }

                At.IsStopped = chargePoint.SmartCharging.IsStopped(connector);

                // Once the central system has accepted the charge point, it is told of every connector anyway.
                if (chargePoint.IsAccepted &&
                    TellTheChargePoint(out var itHasChanged) is var itsStatus && itHasChanged)
                {

                    TellTheStatus(
                        At,
                        Connector_Id.Parse(0),
                        itsStatus,
                        ChargePointErrorCodes.NoError
                    );

                }

                var now          = (StatusOf(At), connector.Fault);

                if (now != before)
                    At.StatusSince = chargePoint.Now;

                if (now != before && chargePoint.IsAccepted)
                {

                    var (status, fault)  = now;

                    TellTheStatus(
                        At,
                        connector.Id,
                        status,
                        fault ?? ChargePointErrorCodes.NoError,
                        hasLostIt && connector.IsPluggedIn
                            ? "EV side disconnected"
                            : null
                    );

                }

                if (At.Transaction is not null || connector.IsEVConnected || !connector.AuthorizedIdTag.HasValue)
                {
                    At.EVConnection?.Dispose();
                    At.EVConnection = null;
                }

                else
                    At.EVConnection ??= chargePoint.Clock.CreateTimer(
                                            _ => EVDidNotConnect(At),
                                            null,
                                            ConnectionTimeOut,
                                            Timeout.InfiniteTimeSpan
                                        );

                chargePoint.SmartCharging.Follow(connector, At.Transaction?.Reference);

                Remember(At);

            }
        }

        #endregion

        #region (private) Remember(At) / (internal) WasInterrupted(Connector, Transaction)

        /// <summary>
        /// Remember a connector and its transaction for the time after the end of this process.
        /// </summary>
        private void Remember(AtAConnector At)

            => chargePoint.Memory?.Note(
                   At.Connector,
                   At.Transaction is ATransaction transaction
                       ? JSONObject.Create(

                                   new JProperty("reference",   transaction.Reference),
                                   new JProperty("idTag",       transaction.IdTag.ToString()),
                                   new JProperty("lastSeen",    transaction.LastSeen.ToString("o")),

                             transaction.Id.HasValue
                                 ? new JProperty("id",          transaction.Id.Value.Value)
                                 : null,

                             transaction.Samples.Count > 0
                                 ? new JProperty("samples",     new JArray(transaction.Samples.Select(sample => sample.ToJSON())))
                                 : null

                         )
                       : null
               );


        /// <summary>
        /// The process ended while there was a transaction, which has ended with it: when something
        /// was last heard of it, and with what the energy meter said then.
        /// </summary>
        /// <param name="Connector">The connector.</param>
        /// <param name="Transaction">What was remembered about the transaction.</param>
        internal void WasInterrupted(ChargePointConnector  Connector,
                                     JObject               Transaction)
        {

            var at = At(Connector);

            lock (at)
            {

                // It had ended already, and only this was not noted down any more.
                if (Queue.Pending.Any(message => message.Kind == stopTransaction &&
                                                 message.Payload["transaction"]?.Value<String>() == Transaction["reference"]?.Value<String>()))
                {
                    return;
                }

                at.Transaction = new ATransaction(
                                     IdToken.Parse(Transaction["idTag"]!.Value<String>()!),
                                     Transaction["reference"]!.Value<String>()
                                 ) {
                                     Id        = Transaction["id"] is JToken id
                                                     ? Transaction_Id.Parse(id.Value<String>()!)
                                                     : null,
                                     LastSeen  = ChargePointMemory.TimeOf(Transaction["lastSeen"])
                                 };

                foreach (var sample in Transaction["samples"]?.OfType<JObject>() ?? [])
                    at.Transaction.Samples.Add(MeterValue.Parse(sample));

                End(at, Reasons.PowerLoss, When: at.Transaction.LastSeen);

            }

        }

        #endregion

        #region (private) TellTheStatus(At, ConnectorId, Status, ErrorCode, Info = null)

        /// <summary>
        /// Tell the central system a new status. Without a connection nobody will ever ask for it:
        /// once there is one again, what counts is the status of then (4.9).
        /// </summary>
        private void TellTheStatus(AtAConnector           At,
                                   Connector_Id           ConnectorId,
                                   ChargePointStatus      Status,
                                   ChargePointErrorCodes  ErrorCode,
                                   String?                Info   = null)
        {

            if (chargePoint.Connectivity.OfflineSince.HasValue)
                return;

            var since      = chargePoint.Now;
            var connected  = chargePoint.Connectivity.WhileConnected;

            At.ToBeSent.Enqueue(() => connected.IsCancellationRequested
                                          ? Task.CompletedTask
                                          : chargePoint.Simulator.SendStatus(
                                                ConnectorId,
                                                Status,
                                                ErrorCode,
                                                Info,
                                                since
                                            ));

        }

        #endregion

        #region (private) Begin(At, IdTag)

        /// <summary>
        /// Begin a transaction (4.8).
        /// </summary>
        private void Begin(AtAConnector  At,
                           IdToken       IdTag)
        {

            var connector    = At.Connector;
            var timestamp    = chargePoint.Now;
            var transaction  = new ATransaction(IdTag) { LastSeen = timestamp };
            var meterStart   = MeterReadingOf(connector);

            At.Transaction                  = transaction;
            At.IsFinishing                  = false;

            connector.IsCharging            = true;
            connector.IsReserved            = false;
            connector.IdToken               = IdTag;
            connector.StartTimestamp        = timestamp;
            connector.MeterStartValue       = (UInt64) meterStart;

            Sample(transaction, timestamp, meterStart, ReadingContexts.TransactionBegin);

            MeterRegularly(At);

            // A start that is sent has to have an end, whatever happens to this process.
            Remember(At);

            Keep(
                At,
                transaction,
                startTransaction,
                new StartTransactionRequest(
                    Destination:     SourceRouting.To(NetworkingNode_Id.CentralSystem),
                    ConnectorId:     connector.Id,
                    IdTag:           IdTag,
                    StartTimestamp:  timestamp,
                    MeterStart:      WattHour.FromWh(meterStart)
                ).ToJSON(),
                QueuedMessageClass.Transaction
            );

        }

        #endregion

        #region (private) End(At, Reason, IdTag = null, When = null)

        /// <summary>
        /// Nobody is authorized any more, and the transaction ends, if there is one (4.10).
        /// </summary>
        /// <param name="IdTag">The identification tag that was presented for it.</param>
        /// <param name="When">When this was, or null for now.</param>
        private void End(AtAConnector     At,
                         Reasons          Reason,
                         IdToken?         IdTag   = null,
                         DateTimeOffset?  When    = null)
        {

            var connector              = At.Connector;

            connector.AuthorizedIdTag  = null;
            At.ParentIdTag             = null;

            if (At.Transaction is not ATransaction transaction)
                return;

            var timestamp              = When ?? chargePoint.Now;
            var meterStop              = MeterReadingOf(connector);

            Sample(transaction, timestamp, meterStop, ReadingContexts.TransactionEnd);

            At.MeterValues?.Dispose();
            At.MeterValues             = null;
            At.Transaction             = null;
            At.IsFinishing             = connector.IsPluggedIn || connector.IsParkingBayOccupied;

            connector.IsCharging       = false;
            connector.StopTimestamp    = timestamp;
            connector.MeterStopValue   = (UInt64) meterStop;

            Keep(
                At,
                transaction,
                stopTransaction,
                new StopTransactionRequest(
                    Destination:      SourceRouting.To(NetworkingNode_Id.CentralSystem),
                    TransactionId:    transaction.Id ?? Transaction_Id.Parse("0"),
                    StopTimestamp:    timestamp,
                    MeterStop:        WattHour.FromWh(meterStop),
                    IdTag:            IdTag,
                    Reason:           Reason,
                    TransactionData:  transaction.Samples.Count > 0
                                          ? transaction.Samples
                                          : null
                ).ToJSON(),
                QueuedMessageClass.Transaction
            );

        }

        #endregion

        #region (private) MeterRegularly(At) / (internal) TheSampleIntervalHasChanged()

        /// <summary>
        /// Send the meter values of the current transaction every MeterValueSampleInterval, from now on.
        /// </summary>
        private void MeterRegularly(AtAConnector At)
        {

            At.MeterValues?.Dispose();

            At.MeterValues = MeterValueSampleInterval is TimeSpan interval && interval > TimeSpan.Zero
                                 ? chargePoint.Clock.CreateTimer(
                                       _ => MeterValuesAreDue(At),
                                       null,
                                       interval,
                                       interval
                                   )
                                 : null;

        }

        /// <summary>
        /// Whoever charges is metered in the new interval at once.
        /// </summary>
        internal void TheSampleIntervalHasChanged()
        {
            foreach (var at in connectors.Values)
                Do(at, () => {
                    if (at.Transaction is not null)
                        MeterRegularly(at);
                });
        }

        #endregion

        #region (internal) SendMeterValues(ConnectorId)

        /// <summary>
        /// What the meter of the given connector says right now, or without a connector those of
        /// all of them, as somebody asked for it (5.17).
        /// </summary>
        internal async Task SendMeterValues(Connector_Id? ConnectorId)
        {

            foreach (var connector in chargePoint.Connectors.
                                          Where  (connector => ConnectorId is null || connector.Id == ConnectorId).
                                          OrderBy(connector => connector.Id))
            {
                await chargePoint.SendMeterValues(
                          ConnectorId:    connector.Id,
                          MeterValues:    [ EnergyOf(chargePoint.Now, MeterReadingOf(connector), ReadingContexts.Trigger) ],
                          TransactionId:  connectors.TryGetValue(connector.Id, out var at)
                                              ? at.Transaction?.Id
                                              : null
                      );
            }

        }

        #endregion

        #region (private) EVDidNotConnect(At) / MeterValuesAreDue(At)

        /// <summary>
        /// The EV was not connected within ConnectionTimeOut (4.9, B1).
        /// </summary>
        private void EVDidNotConnect(AtAConnector At)
        {

            Do(At, () => {
                if (At.Transaction is null && !At.Connector.IsEVConnected)
                    End(At, Reasons.Other);
            });

            // It logs what goes wrong itself.
            _ = Task.Run(() => Send(At));

        }


        /// <summary>
        /// It is time for the next meter values of the transaction (4.7).
        /// </summary>
        private void MeterValuesAreDue(AtAConnector At)
        {

            Do(At, () => {

                if (At.Transaction is not ATransaction transaction)
                    return;

                var timestamp  = chargePoint.Now;
                var reading    = MeterReadingOf(At.Connector);

                Sample(transaction, timestamp, reading, ReadingContexts.SamplePeriodic);

                if (HasEnergy(ConfigurationKey.Keys.MeterValuesSampledData, true))
                    Keep(
                        At,
                        transaction,
                        meterValues,
                        new MeterValuesRequest(
                            Destination:    SourceRouting.To(NetworkingNode_Id.CentralSystem),
                            ConnectorId:    At.Connector.Id,
                            MeterValues:    [ EnergyOf(timestamp, reading, ReadingContexts.SamplePeriodic) ],
                            TransactionId:  transaction.Id
                        ).ToJSON(),
                        QueuedMessageClass.Evidence
                    );

            });

            _ = Task.Run(() => Send(At));

        }

        #endregion

        #region (private) MeterReadingOf(Connector) / Sample(...) / EnergyOf(...)

        /// <summary>
        /// The energy meter in Wh. A transaction knows whole ones only.
        /// </summary>
        private static Decimal MeterReadingOf(ChargePointConnector Connector)
            => Math.Floor(Connector.MeterReading?.Value ?? 0);


        private void Sample(ATransaction     Transaction,
                            DateTimeOffset   Timestamp,
                            Decimal          Energy,
                            ReadingContexts  Context)
        {
            if (HasEnergy(ConfigurationKey.Keys.StopTxnSampledData, false))
                Transaction.Samples.Add(EnergyOf(Timestamp, Energy, Context));
        }


        /// <summary>
        /// The meter of the simulator knows the imported energy, and nothing else.
        /// </summary>
        private static MeterValue EnergyOf(DateTimeOffset   Timestamp,
                                           Decimal          Energy,
                                           ReadingContexts  Context)

            => new (
                   Timestamp,
                   [
                       new SampledValue(
                           Value:      Energy.ToString(CultureInfo.InvariantCulture),
                           Context:    Context,
                           Measurand:  Measurands.EnergyActiveImportRegister,
                           Unit:       UnitsOfMeasure.Wh
                       )
                   ]
               );

        #endregion

        #region (private) Keep(At, Transaction, Kind, Request, Class)

        /// <summary>
        /// Keep a message about a transaction until the central system has taken it.
        /// </summary>
        private void Keep(AtAConnector        At,
                          ATransaction        Transaction,
                          String              Kind,
                          JObject             Request,
                          QueuedMessageClass  Class)
        {

            // The central system has not said yet, and this waits until it has.
            if (Transaction.Id is null)
                Request.Remove("transactionId");

            QueuedMessage message;

            lock (queueLock)
            {

                // Where the queue is full, every second one of the periodic meter values goes.
                if (Queue.Pending is { } pending && pending.Count >= Queue.MaxMessages)
                    foreach (var superfluous in pending.Where(waiting => waiting.Kind == meterValues).
                                                        Where((_, number) => number % 2 == 0))
                    {
                        Queue.Remove(superfluous);
                    }

                message = Queue.Enqueue(
                              Kind,
                              new JObject(
                                  new JProperty("transaction",  Transaction.Reference),
                                  new JProperty("request",      Request)
                              ),
                              Class
                          );

            }

            At.ToBeSent.Enqueue(() => SendTheQueue(message.Id));

        }

        #endregion

        #region (private) SendTheQueue(UpTo = null) / PutOff(For) / GoOn()

        /// <summary>
        /// Send the messages about transactions, one after the other and the oldest first, until one
        /// of them does not get through. As long as the central system has not accepted the charge
        /// point, everything waits (4.2), and so it does for a while after an attempt that failed.
        /// </summary>
        /// <param name="UpTo">The last one to be sent. The others have somebody else who sees to them.</param>
        private async Task SendTheQueue(String? UpTo = null)
        {

            await sending.WaitAsync();

            try
            {

                while (!isDisposed && putOff is null && chargePoint.IsAccepted)
                {

                    var pending = Queue.Pending;

                    if (pending.Count == 0 ||
                       (UpTo is not null && !pending.Any(message => message.Id == UpTo)) ||
                       !await Send(pending[0]))
                    {
                        return;
                    }

                }

            }
            finally
            {
                sending.Release();
            }

        }


        /// <summary>
        /// Send nothing about any transaction for a while.
        /// </summary>
        private void PutOff(TimeSpan For)
        {
            lock (queueLock)
            {

                putOff?.Dispose();
                putOff = null;

                if (!isDisposed)
                    putOff = chargePoint.Clock.CreateTimer(
                                 _ => {
                                     GoOn();
                                     _ = Task.Run(() => SendTheQueue());
                                 },
                                 null,
                                 For,
                                 Timeout.InfiniteTimeSpan
                             );

            }
        }

        private void GoOn()
        {
            lock (queueLock)
            {
                putOff?.Dispose();
                putOff = null;
            }
        }

        #endregion

        #region (private) Send(Message) / Done(Message) / Transmit(...)

        /// <summary>
        /// Send a message about a transaction, and do what follows from the answer.
        /// </summary>
        /// <returns>Whether to go on with the next one now.</returns>
        private async Task<Boolean> Send(QueuedMessage Message)
        {

            var connected  = chargePoint.Connectivity.WhileConnected;
            var result     = Result.GenericError();

            try
            {

                if (Message.Payload["request"] is not JObject request ||
                    await Transmit(Message, request, connected) is not Result answered)
                {
                    DebugX.Log($"Charge point '{chargePoint.Id}': A {Message.Kind} of the queue cannot be sent: {Message.Payload}");
                    Done(Message);
                    return true;
                }

                result = answered;

            }
            catch (Exception e)
            {
                DebugX.LogException(e, $"{nameof(ChargePointTransactions)}.{nameof(Send)}");
            }

            if (result.ResultCode == ResultCode.OK)
            {
                Done(Message);
                return true;
            }

            // It was never there, or nobody will ever know: another try once there is a connection.
            if (result.ResultCode == ResultCode.UnknownClient || connected.IsCancellationRequested)
            {

                // There may be another connection by now.
                if (chargePoint.Connectivity.IsOnline &&
                    chargePoint.Connectivity.WhileConnected != connected)
                {
                    return true;
                }

                PutOff(TransactionMessageRetryInterval);
                return false;

            }

            failed = (Message.Id, failed.Id == Message.Id ? failed.Times + 1 : 1);

            // 3.7.1
            if (failed.Times >= TransactionMessageAttempts)
            {
                DebugX.Log($"Charge point '{chargePoint.Id}': A {Message.Kind} is given up after {failed.Times} attempts: {result}");
                Done(Message);
                return true;
            }

            PutOff(TransactionMessageRetryInterval * failed.Times);
            return false;

        }


        private void Done(QueuedMessage Message)
        {
            lock (queueLock)
                Queue.Remove(Message);
        }


        /// <summary>
        /// Send what a message says.
        /// </summary>
        /// <returns>What came of it, or null where it cannot be sent at all.</returns>
        private async Task<Result?> Transmit(QueuedMessage      Message,
                                             JObject            Request,
                                             CancellationToken  Connected)
        {

            var destination = SourceRouting.To(NetworkingNode_Id.CentralSystem);

            switch (Message.Kind)
            {

                case startTransaction: {

                    if (!StartTransactionRequest.TryParse(Request, chargePoint.NextRequestId, destination, NetworkPath.Empty, out var start, out _))
                        return null;

                    var response = await chargePoint.SendStartTransactionNotification(
                                             ConnectorId:        start.ConnectorId,
                                             IdTag:              start.IdTag,
                                             StartTimestamp:     start.StartTimestamp,
                                             MeterStart:         start.MeterStart,
                                             CancellationToken:  Connected
                                         );

                    if (response.Result.ResultCode == ResultCode.OK)
                        await Started(Message, start, response);

                    return response.Result;

                }

                // Only the start says what the transaction is called, and it was given up.
                case stopTransaction when Request["transactionId"] is null:
                    return null;

                case stopTransaction: {

                    if (!StopTransactionRequest.TryParse(Request, chargePoint.NextRequestId, destination, NetworkPath.Empty, out var stop, out _))
                        return null;

                    var response = await chargePoint.SendStopTransactionNotification(
                                             TransactionId:      stop.TransactionId,
                                             StopTimestamp:      stop.StopTimestamp,
                                             MeterStop:          stop.MeterStop,
                                             IdTag:              stop.IdTag,
                                             Reason:             stop.Reason,
                                             TransactionData:    stop.TransactionData.Any()
                                                                     ? stop.TransactionData
                                                                     : null,
                                             CancellationToken:  Connected
                                         );

                    if (response.Result.ResultCode == ResultCode.OK &&
                        stop.IdTag         is IdToken   whoStoppedIt &&
                        response.IdTagInfo is IdTagInfo idTagInfo)
                    {
                        await chargePoint.Authorization.TheCentralSystemSaid(whoStoppedIt, idTagInfo);
                    }

                    return response.Result;

                }

                case meterValues: {

                    if (!MeterValuesRequest.TryParse(Request, chargePoint.NextRequestId, destination, NetworkPath.Empty, out var meter, out _))
                        return null;

                    return (await chargePoint.SendMeterValues(
                                      ConnectorId:        meter.ConnectorId,
                                      MeterValues:        meter.MeterValues,
                                      TransactionId:      meter.TransactionId,
                                      CancellationToken:  Connected
                                  )).Result;

                }

                default:
                    return null;

            }

        }

        #endregion

        #region (private) Started(Message, Start, Response)

        /// <summary>
        /// The central system knows of the start of a transaction, and says what it calls it.
        /// </summary>
        private async Task Started(QueuedMessage             Message,
                                   StartTransactionRequest   Start,
                                   StartTransactionResponse  Response)
        {

            var reference = Message.Payload["transaction"]?.Value<String>();

            // It may have ended meanwhile, or belong to a charge point that was restarted.
            if (connectors.Values.FirstOrDefault(at => at.Transaction?.Reference == reference) is AtAConnector at)
            {

                Do(at, () => {

                    if (at.Transaction is not ATransaction transaction || transaction.Reference != reference)
                        return;

                    var connector            = at.Connector;

                    transaction.Id           = Response.TransactionId;
                    connector.TransactionId  = Response.TransactionId;
                    connector.IdTagInfo      = Response.IdTagInfo;

                    if (Response.IdTagInfo.Status == AuthorizationStatus.Accepted)
                        at.ParentIdTag     ??= Response.IdTagInfo.ParentIdTag;

                    // 3.5: end the transaction, or only the energy.
                    else if (StopTransactionOnInvalidId)
                        End(at, Reasons.DeAuthorized);

                    else
                        transaction.EnergyLimit = MeterReadingOf(connector) + NumberOf(ConfigurationKey.Keys.MaxEnergyOnInvalidId, 0);

                });

                _ = Task.Run(() => Send(at));

            }

            // What waits already can say now which transaction it is about. This is written to the
            // file of the queue together with the end of this message.
            lock (queueLock)
            {

                foreach (var waiting in Queue.Pending)
                    if (waiting.Id                                         != Message.Id &&
                        waiting.Payload["transaction"]?.Value<String>()    == reference  &&
                        waiting.Payload["request"] is JObject request                    &&
                        request["transactionId"] is null)
                    {
                        request["transactionId"] = Response.TransactionId.Value;
                    }

                Queue.Remove(Message);

            }

            await chargePoint.Authorization.TheCentralSystemSaid(Start.IdTag, Response.IdTagInfo);

        }

        #endregion

        #region (private) Send(At)

        /// <summary>
        /// Tell the central system what it has not been told yet about the given connector, one
        /// after the other, and what follows from its answers. As long as it has not accepted the
        /// charge point, everything waits (4.2).
        /// </summary>
        private async Task Send(AtAConnector At)
        {

            while (true)
            {

                await At.Sending.WaitAsync();

                try
                {

                    if (isDisposed || !chargePoint.IsAccepted || !At.ToBeSent.TryDequeue(out var next))
                        return;

                    await next();

                }
                catch (Exception e)
                {
                    DebugX.LogException(e, $"{nameof(ChargePointTransactions)}.{nameof(Send)}");
                }
                finally
                {
                    At.Sending.Release();
                }

            }

        }

        #endregion


        #region Dispose()

        /// <summary>
        /// Wait for nothing any more, and send nothing.
        /// </summary>
        public void Dispose()
        {

            isDisposed = true;

            GoOn();
            intervals.Dispose();

            foreach (var at in connectors.Values)
                lock (at)
                {
                    at.EVConnection?.Dispose();
                    at.MeterValues?. Dispose();
                }

        }

        #endregion

    }

}
