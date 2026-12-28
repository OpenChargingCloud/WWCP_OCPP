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

using System.Collections.Concurrent;

using NUnit.Framework;

using org.GraphDefined.Vanaheimr.Illias;

using cloud.charging.open.protocols.WWCP.NetworkingNode;

using cloud.charging.open.protocols.OCPP;
using cloud.charging.open.protocols.OCPPv2_1.CS;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;
using cloud.charging.open.protocols.OCPPv2_1.tests.ChargingStation;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1.tests.CSMS
{

    /// <summary>
    /// A charging station says "Accepted" only of what it does: whoever is told
    /// so relies on it. The node said it of charging profiles it never cleared
    /// and never reported, of a cache it does not have, and of transactions it
    /// never heard of; and whoever builds a station on it had no way to say what
    /// that station does not do.
    /// </summary>
    [TestFixture]
    public class HonestAnswersTests : AChargingStationTests
    {

        #region (private) AProfile(Id, Purpose, StackLevel) / Set(EVSEId, Profile) / Until(Condition)

        private static ChargingProfile AProfile(UInt64                  Id,
                                                ChargingProfilePurpose  Purpose,
                                                UInt32                  StackLevel)

            => new (
                   Id:                       ChargingProfile_Id.Parse(Id),
                   StackLevel:               StackLevel,
                   ChargingProfilePurpose:   Purpose,
                   ChargingProfileKind:      ChargingProfileKinds.Absolute,
                   ChargingSchedules:        [
                                                 new ChargingSchedule(
                                                     Id:                        ChargingSchedule_Id.NewRandom(),
                                                     ChargingRateUnit:          ChargingRateUnits.Watts,
                                                     ChargingSchedulePeriods:   [
                                                                                    new ChargingSchedulePeriod(
                                                                                        StartPeriod:   TimeSpan.Zero,
                                                                                        Limit:         ChargingRateValue.ParseWatts(11000)
                                                                                    )
                                                                                ],
                                                     StartSchedule:             Timestamp.Now
                                                 )
                                             ]
               );

        private async Task Set(Byte EVSEId, ChargingProfile Profile)

            => Assert.That((await testCSMS1!.SetChargingProfile(
                                      Destination:      SourceRouting.To(chargingStation1!.Id),
                                      EVSEId:           EVSE_Id.Parse(EVSEId),
                                      ChargingProfile:  Profile
                                  )).Status,
                           Is.EqualTo(ChargingProfileStatus.Accepted));

        private static async Task Until(Func<Boolean> Condition)
        {

            var patience = DateTime.UtcNow + TimeSpan.FromSeconds(10);

            while (!Condition() && DateTime.UtcNow < patience)
                await Task.Delay(20);

        }

        #endregion

        #region (private) Clear(Id) / Clear(EVSEId, Purpose, StackLevel) / Reported(...)

        private async Task<ClearChargingProfileStatus> Clear(UInt64 Id)

            => (await testCSMS1!.ClearChargingProfile(
                          Destination:        SourceRouting.To(chargingStation1!.Id),
                          ChargingProfileId:  ChargingProfile_Id.Parse(Id)
                      )).Status;

        private async Task<ClearChargingProfileStatus> Clear(Byte?                    EVSEId      = null,
                                                             ChargingProfilePurpose?  Purpose     = null,
                                                             UInt32?                  StackLevel  = null)

            => (await testCSMS1!.ClearChargingProfile(
                          Destination:              SourceRouting.To(chargingStation1!.Id),
                          ChargingProfileCriteria:  new ClearChargingProfile(
                                                        EVSEId:                  EVSEId.HasValue ? EVSE_Id.Parse(EVSEId.Value) : null,
                                                        ChargingProfilePurpose:  Purpose,
                                                        StackLevel:              StackLevel
                                                    )
                      )).Status;

        private async Task<GetChargingProfileStatus> Get(Int64                     RequestId,
                                                         ChargingProfileCriterion  Criterion,
                                                         Byte?                     EVSEId  = null)

            => (await testCSMS1!.GetChargingProfiles(
                          Destination:                   SourceRouting.To(chargingStation1!.Id),
                          GetChargingProfilesRequestId:  RequestId,
                          ChargingProfile:               Criterion,
                          EVSEId:                        EVSEId.HasValue ? EVSE_Id.Parse(EVSEId.Value) : null
                      )).Status;

        #endregion


        #region AChargingProfile_IsReported_AndIsGoneOnceCleared()

        /// <summary>
        /// A profile that was set is reported to whoever asks for it, and to
        /// nobody once it was cleared: "NoProfiles", and "Unknown" to whoever
        /// clears it again.
        /// </summary>
        [Test]
        public async Task AChargingProfile_IsReported_AndIsGoneOnceCleared()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var reports = new ConcurrentQueue<ReportChargingProfilesRequest>();

            testCSMS1!.OCPP.IN.OnReportChargingProfilesRequestReceived += (timestamp, sender, connection, request, ct) => {
                reports.Enqueue(request);
                return Task.CompletedTask;
            };

            var nothingYet   = await Get(4711, new ChargingProfileCriterion(StackLevel: 3));

            await Set(1, AProfile(815, ChargingProfilePurpose.TxDefaultProfile, 3));

            var byStackLevel = await Get(4712, new ChargingProfileCriterion(StackLevel: 3));
            var byItsId      = await Get(4713, new ChargingProfileCriterion(ChargingProfileIds: [ ChargingProfile_Id.Parse(815) ]), 1);
            var ofAnother    = await Get(4714, new ChargingProfileCriterion(StackLevel: 4));
            var ofAnotherId  = await Get(4715, new ChargingProfileCriterion(ChargingProfileIds: [ ChargingProfile_Id.Parse(816) ]));

            await Until(() => reports.Count >= 2);

            var notThere     = await Clear(816);
            var cleared      = await Clear(815);
            var again        = await Clear(815);
            var gone         = await Get(4716, new ChargingProfileCriterion(StackLevel: 3));

            Assert.Multiple(() => {

                Assert.That(nothingYet,    Is.EqualTo(GetChargingProfileStatus.NoProfiles),    "a profile nobody set was promised");
                Assert.That(byStackLevel,  Is.EqualTo(GetChargingProfileStatus.Accepted));
                Assert.That(byItsId,       Is.EqualTo(GetChargingProfileStatus.Accepted));
                Assert.That(ofAnother,     Is.EqualTo(GetChargingProfileStatus.NoProfiles));
                Assert.That(ofAnotherId,   Is.EqualTo(GetChargingProfileStatus.NoProfiles));

                Assert.That(reports.Select(report => report.ReportChargingProfilesRequestId).Order(),            Is.EqualTo(new[] { 4712, 4713 }),  "each question that was accepted is followed by its report, and no other");
                Assert.That(reports.SelectMany(report => report.ChargingProfiles).Select(profile => profile.Id),  Is.All.EqualTo(ChargingProfile_Id.Parse(815)));
                Assert.That(reports.Select(report => report.EVSEId),                                             Is.All.EqualTo(EVSE_Id.Parse(1)));

                Assert.That(notThere,      Is.EqualTo(ClearChargingProfileStatus.Unknown),     "a profile that does not exist was cleared");
                Assert.That(cleared,       Is.EqualTo(ClearChargingProfileStatus.Accepted));
                Assert.That(again,         Is.EqualTo(ClearChargingProfileStatus.Unknown),     "a profile was cleared twice");
                Assert.That(gone,          Is.EqualTo(GetChargingProfileStatus.NoProfiles),    "a cleared profile is still there");

            });

        }

        #endregion

        #region ClearedByCriteria_IsWhatMatchesAllOfThem_AndNoExternalConstraint()

        /// <summary>
        /// Cleared is what matches everything that was asked for, and never an
        /// external constraint, which is not the CSMS's to clear.
        /// </summary>
        [Test]
        public async Task ClearedByCriteria_IsWhatMatchesAllOfThem_AndNoExternalConstraint()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            await Set(1, AProfile(901, ChargingProfilePurpose.TxDefaultProfile, 5));

            var otherEVSE      = await Clear(EVSEId: 2, StackLevel: 5);
            var otherPurpose   = await Clear(EVSEId: 1, Purpose: ChargingProfilePurpose.TxProfile, StackLevel: 5);
            var otherLevel     = await Clear(EVSEId: 1, StackLevel: 6);
            var matching       = await Clear(EVSEId: 1, Purpose: ChargingProfilePurpose.TxDefaultProfile, StackLevel: 5);

            await Set(1, AProfile(902, ChargingProfilePurpose.ChargingStationExternalConstraints, 5));

            var external       = await Clear(902);
            var externalLevel  = await Clear(StackLevel: 5);

            Assert.Multiple(() => {
                Assert.That(otherEVSE,      Is.EqualTo(ClearChargingProfileStatus.Unknown));
                Assert.That(otherPurpose,   Is.EqualTo(ClearChargingProfileStatus.Unknown));
                Assert.That(otherLevel,     Is.EqualTo(ClearChargingProfileStatus.Unknown));
                Assert.That(matching,       Is.EqualTo(ClearChargingProfileStatus.Accepted));
                Assert.That(external,       Is.EqualTo(ClearChargingProfileStatus.Unknown),  "an external constraint was cleared by its id");
                Assert.That(externalLevel,  Is.EqualTo(ClearChargingProfileStatus.Unknown),  "an external constraint was cleared by its stack level");
            });

        }

        #endregion

        #region ACacheThatIsNotThere_IsNotCleared()

        /// <summary>
        /// A station without an authorization cache rejects a ClearCache
        /// (C11.FR.04).
        /// </summary>
        [Test]
        public async Task ACacheThatIsNotThere_IsNotCleared()
        {

            // It has one, unless it is switched off.
            Assert.That((await testCSMS1!.ClearCache(SourceRouting.To(chargingStation1!.Id))).Status,
                        Is.EqualTo(ClearCacheStatus.Accepted));

            chargingStation1.Authorization.CacheSettings.Enabled = false;

            Assert.That((await testCSMS1!.ClearCache(SourceRouting.To(chargingStation1!.Id))).Status,
                        Is.EqualTo(ClearCacheStatus.Rejected));

        }

        #endregion

        #region ATransactionNobodyHeardOf_IsNotOngoing_AndTheOwnerIsAskedFirst()

        /// <summary>
        /// A transaction this node does not know is not ongoing, and asked for
        /// none it says nothing of one (use case E14) - and the owner of the
        /// node, where there is one, is asked first.
        /// </summary>
        [Test]
        public async Task ATransactionNobodyHeardOf_IsNotOngoing_AndTheOwnerIsAskedFirst()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            Task<GetTransactionStatusResponse> Ask(String? TransactionId)
                => testCSMS1!.GetTransactionStatus(
                       Destination:    SourceRouting.To(chargingStation1!.Id),
                       TransactionId:  TransactionId is null ? null : Transaction_Id.Parse(TransactionId)
                   );

            var unknown  = await Ask("nobody-heard-of-it");
            var none     = await Ask(null);

            chargingStation1!.OnGetTransactionStatusByOwner = (request, cancellationToken) =>
                Task.FromResult<GetTransactionStatusResponse?>(
                    request.TransactionId == Transaction_Id.Parse("the-owners")
                        ? new GetTransactionStatusResponse(request, MessagesInQueue: true, OngoingIndicator: true)
                        : null
                );

            try
            {

                var owners   = await Ask("the-owners");
                var another  = await Ask("not-the-owners");

                Assert.Multiple(() => {
                    Assert.That(unknown.OngoingIndicator,  Is.False,  "a transaction nobody heard of is ongoing");
                    Assert.That(none.   OngoingIndicator,  Is.Null,   "no transaction was asked for, and one is ongoing");
                    Assert.That(owners. OngoingIndicator,  Is.True);
                    Assert.That(owners. MessagesInQueue,   Is.True,   "the owner's answer did not reach the CSMS");
                    Assert.That(another.OngoingIndicator,  Is.False,  "an owner that said nothing was not followed by the node's own answer");
                });

            }
            finally
            {
                chargingStation1.OnGetTransactionStatusByOwner = null;
            }

        }

        #endregion

        #region AChangeAvailability_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()

        [Test]
        public async Task AChangeAvailability_IsTheOwnersToAnswer_AndTheNodesWhereItSaysNothing()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            chargingStation1!.OnChangeAvailabilityByOwner = (request, cancellationToken) =>
                Task.FromResult<ChangeAvailabilityResponse?>(
                    request.OperationalStatus == OperationalStatus.Inoperative
                        ? new ChangeAvailabilityResponse(request, ChangeAvailabilityStatus.Rejected, new StatusInfo("NotSupported", "from the owner"))
                        : null
                );

            try
            {

                var inoperative  = await testCSMS1!.ChangeAvailability(SourceRouting.To(chargingStation1.Id), OperationalStatus.Inoperative);
                var operative    = await testCSMS1. ChangeAvailability(SourceRouting.To(chargingStation1.Id), OperationalStatus.Operative);

                Assert.Multiple(() => {
                    Assert.That(inoperative.Status,                      Is.EqualTo(ChangeAvailabilityStatus.Rejected));
                    Assert.That(inoperative.StatusInfo?.AdditionalInfo,  Is.EqualTo("from the owner"));
                    Assert.That(operative.  Status,                      Is.EqualTo(ChangeAvailabilityStatus.Accepted));
                });

            }
            finally
            {
                chargingStation1.OnChangeAvailabilityByOwner = null;
            }

        }

        #endregion

        #region WhatThisNodeDoesNotSupport_IsAnsweredNotSupported_AndNeverHandled()

        /// <summary>
        /// What the owner of the node says it does not do is answered with a
        /// NotSupported that says why, and no handler sees it - unless a gate
        /// keeps it, which comes first: who may not ask is not told what this
        /// node can do. Everything else is answered as ever.
        /// </summary>
        [Test]
        public async Task WhatThisNodeDoesNotSupport_IsAnsweredNotSupported_AndNeverHandled()
        {

            Assert.That(testCSMS1,         Is.Not.Null);
            Assert.That(chargingStation1,  Is.Not.Null);

            var handled = 0;

            chargingStation1!.OCPP.IN.OnGetLocalListVersionRequestReceived += (timestamp, sender, connection, request, ct) => {
                Interlocked.Increment(ref handled);
                return Task.CompletedTask;
            };

            Task<GetLocalListVersionResponse> Ask()
                => testCSMS1!.GetLocalListVersion(SourceRouting.To(chargingStation1!.Id));

            try
            {

                chargingStation1.OCPP.IN.NotSupportedHere = (connection, action, payload) => action == "GetLocalListVersion"
                                                                                                 ? "there is no local list here"
                                                                                                 : null;

                var notSupported  = await Ask();
                var stillThere    = await testCSMS1!.GetTransactionStatus(SourceRouting.To(chargingStation1.Id));

                chargingStation1.OCPP.IN.RequestGate = (connection, action, payload) => "not for you";

                var forbidden     = await Ask();

                Assert.Multiple(() => {
                    Assert.That(notSupported.Result.ResultCode,   Is.EqualTo(ResultCode.NotSupported));
                    Assert.That(notSupported.Result.Description,  Does.Contain("there is no local list here"));
                    Assert.That(stillThere.  Result.ResultCode,   Is.EqualTo(ResultCode.OK));
                    Assert.That(forbidden.   Result.ResultCode,   Is.EqualTo(ResultCode.SecurityError));
                    Assert.That(handled,                          Is.Zero, "a request that is not supported was handled");
                });

            }
            finally
            {
                chargingStation1.OCPP.IN.RequestGate       = null;
                chargingStation1.OCPP.IN.NotSupportedHere  = null;
            }

            Assert.That((await Ask()).Result.ResultCode, Is.EqualTo(ResultCode.OK));

        }

        #endregion

    }

}
