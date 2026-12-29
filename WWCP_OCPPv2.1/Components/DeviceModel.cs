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

using System.Diagnostics.CodeAnalysis;

using cloud.charging.open.protocols.WWCP;
using cloud.charging.open.protocols.OCPPv2_1.CSMS;

#endregion

namespace cloud.charging.open.protocols.OCPPv2_1
{

    /// <summary>
    /// Look up the component configurations of the given name, at the given
    /// EVSE or, without one, at the node itself.
    /// </summary>
    /// <param name="Name">The case insensitive name of the component.</param>
    /// <param name="EVSE">The optional EVSE of the component.</param>
    public delegate IEnumerable<ComponentConfig> ComponentConfigLookupDelegate(String  Name,
                                                                               EVSE?   EVSE);

    /// <summary>
    /// Send one part of a report as a NotifyReport request.
    /// </summary>
    /// <param name="SequenceNumber">The number of this part, starting at 0.</param>
    /// <param name="ReportData">The report data of this part.</param>
    /// <param name="ToBeContinued">Whether more parts follow.</param>
    public delegate Task NotifyReportPartDelegate(UInt32                     SequenceNumber,
                                                  IReadOnlyList<ReportData>  ReportData,
                                                  Boolean                    ToBeContinued);


    /// <summary>
    /// The Device Model of a node, read, written and reported as OCPP 2.1 says,
    /// for every node that keeps its components as component configurations.
    /// </summary>
    /// <remarks>
    /// Component and variable names and instances are compared case insensitively.
    /// A write-only variable is never read out, neither by GetVariables nor in a report.
    /// The one exception is a secret (<see cref="VariableConfig.IsSecret"/>): a GetVariables
    /// request signed by somebody in the role "ReadSecrets", or by a "systemadmin", reads it.
    /// </remarks>
    public static class DeviceModel
    {

        #region Data

        /// <summary>
        /// The role whose signature on a GetVariables request reads a secret:
        /// a write-only variable that says so (<see cref="VariableConfig.IsSecret"/>).
        /// </summary>
        public const String ReadSecretsRole  = "ReadSecrets";

        /// <summary>
        /// The role of the administrators of every kind of node, which may do
        /// everything there is, and so is in the role "ReadSecrets" too.
        /// </summary>
        public const String AdminRole        = "systemadmin";

        /// <summary>
        /// The variables that say what is wrong with a component (B07.FR.09).
        /// </summary>
        private static readonly String[] ProblemVariables  = [ "Problem", "Tripped", "Overload", "Fallback" ];

        #endregion

        #region GetVariables        (VariableData, ComponentConfigs)

        /// <summary>
        /// Read the given variables.
        /// </summary>
        /// <param name="VariableData">The variables to read.</param>
        /// <param name="ComponentConfigs">The lookup of the node's component configurations.</param>
        public static IReadOnlyList<GetVariableResult> GetVariables(IEnumerable<GetVariableData>   VariableData,
                                                                    ComponentConfigLookupDelegate  ComponentConfigs)

            => [.. VariableData.Select(getVariableData => GetVariable(getVariableData, ComponentConfigs))];

        #endregion

        #region GetVariables        (Request, ComponentConfigs, SignaturePolicy)

        /// <summary>
        /// Read the variables of the given GetVariables request, each entry
        /// decided by itself: one the signers of the request may not read is
        /// "Rejected" with the reason code "NotAuthorized" (white paper "Signed
        /// OCPP Messages and Signer Roles", section 5.2).
        /// A secret is read when one of the signers is in the role "ReadSecrets"
        /// or a "systemadmin"; for everybody else it is write-only.
        /// </summary>
        /// <param name="Request">A GetVariables request whose signatures are verified.</param>
        /// <param name="ComponentConfigs">The lookup of the node's component configurations.</param>
        /// <param name="SignaturePolicy">The node's signature policy.</param>
        public static IReadOnlyList<GetVariableResult> GetVariables(GetVariablesRequest            Request,
                                                                    ComponentConfigLookupDelegate  ComponentConfigs,
                                                                    SignaturePolicy                SignaturePolicy)
        {

            var mayReadSecrets = MayReadSecrets(Request, SignaturePolicy);

            return [.. Request.VariableData.Select(getVariableData =>
                       SignaturePolicy.DecideVariable(
                           Request,
                           getVariableData.Component.Name,
                           getVariableData.Variable. Name,
                           getVariableData.Component.Instance,
                           (Int32?) getVariableData.Component.EVSE?.Id.Value,
                           "read",
                           out var reason
                       )
                           ? GetVariable(getVariableData, ComponentConfigs, mayReadSecrets)
                           : new GetVariableResult(
                                 AttributeStatus:       GetVariableStatus.Rejected,
                                 Component:             getVariableData.Component,
                                 Variable:              getVariableData.Variable,
                                 AttributeType:         getVariableData.AttributeType,
                                 AttributeStatusInfo:   new StatusInfo("NotAuthorized", reason)
                             ))];

        }

        #endregion

        #region MayReadSecrets      (Request, SignaturePolicy)

        /// <summary>
        /// Whether the given request reads the secrets of the device model: one
        /// of its valid signatures is of somebody in the role "ReadSecrets" or of
        /// a "systemadmin". While the policy of the node is "Off" nobody is asked
        /// for a role, and so nobody holds one.
        /// </summary>
        /// <param name="Request">A request whose signatures are verified.</param>
        /// <param name="SignaturePolicy">The node's signature policy.</param>
        public static Boolean MayReadSecrets(IRequest         Request,
                                             SignaturePolicy  SignaturePolicy)

            => SignaturePolicy.Mode != MessagePolicyModes.Off &&
               SignaturePolicy.SignerRolesOf is not null      &&
               Request.Signatures.Any(signature => signature.Status == VerificationStatus.ValidSignature &&
                                                   SignaturePolicy.SignerRolesOf(signature).Any(role => role == ReadSecretsRole ||
                                                                                                        role == AdminRole));

        #endregion

        #region SetVariablesAsync   (Request, ComponentConfigs, SignaturePolicy, CancellationToken = default, NewInstances = null)

        /// <summary>
        /// Set the variables of the given SetVariables request, each entry
        /// decided by itself: one the signers of the request may not edit is
        /// "Rejected" with the reason code "NotAuthorized", and the rest is
        /// applied as the data consistency model of the request says - with
        /// ACID and BASE the request is one change, and none of it is applied
        /// (white paper "Signed OCPP Messages and Signer Roles", section 5.2).
        /// </summary>
        /// <param name="Request">A SetVariables request whose signatures are verified.</param>
        /// <param name="ComponentConfigs">The lookup of the node's component configurations.</param>
        /// <param name="SignaturePolicy">The node's signature policy.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        /// <param name="NewInstances">Where an instance the node does not have is asked for.</param>
        public static async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(SetVariablesRequest            Request,
                                                                                    ComponentConfigLookupDelegate  ComponentConfigs,
                                                                                    SignaturePolicy                SignaturePolicy,
                                                                                    CancellationToken              CancellationToken   = default,
                                                                                    NewInstanceLookupDelegate?     NewInstances        = null)
        {

            var entries  = Request.VariableData.ToArray();
            var refused  = new String?[entries.Length];

            for (var i = 0; i < entries.Length; i++)
                if (!SignaturePolicy.DecideVariable(
                         Request,
                         entries[i].Component.Name,
                         entries[i].Variable. Name,
                         entries[i].Component.Instance,
                         (Int32?) entries[i].Component.EVSE?.Id.Value,
                         "edit",
                         out var reason
                     ))
                    refused[i] = reason;

            if (refused.All(reason => reason is null))
                return await SetVariablesAsync(Request, ComponentConfigs, CancellationToken, NewInstances).ConfigureAwait(false);

            var model = Request.DataConsistencyModel ?? DataConsistencyModel.IndependentRequests;

            if (model == DataConsistencyModel.ACID || model == DataConsistencyModel.BASE)
                return [.. entries.Select((setVariableData, i) => Refused(setVariableData,
                                                                          "NotAuthorized",
                                                                          refused[i] ?? $"Another entry of this request is not authorized, and with '{model}' the request is one change!"))];

            // A request has at least one entry: when none is left, nothing is set.
            var applied  = refused.All(reason => reason is not null)
                               ? []
                               : await SetVariablesAsync(
                                           new SetVariablesRequest(
                                               Request.Destination,
                                               entries.Where((setVariableData, i) => refused[i] is null),
                                               Request.DataConsistencyModel,
                                               Signatures:        Request.Signatures,
                                               CustomData:        Request.CustomData,
                                               RequestId:         Request.RequestId,
                                               RequestTimestamp:  Request.RequestTimestamp,
                                               RequestTimeout:    Request.RequestTimeout,
                                               EventTrackingId:   Request.EventTrackingId,
                                               NetworkPath:       Request.NetworkPath
                                           ),
                                           ComponentConfigs,
                                           CancellationToken,
                                           NewInstances
                                       ).ConfigureAwait(false);

            var results  = new List<SetVariableResult>();
            var next     = 0;

            for (var i = 0; i < entries.Length; i++)
                results.Add(refused[i] is String reason
                                ? Refused(entries[i], "NotAuthorized", reason)
                                : applied[next++]);

            return results;

        }

        #endregion

        #region SetVariablesAsync   (Request, ComponentConfigs, CancellationToken = default, NewInstances = null)

        /// <summary>
        /// Set the variables of the given SetVariables request: one after the
        /// other, and the variables of a source together - see
        /// <see cref="ISetVariablesSource"/>.
        /// </summary>
        /// <remarks>
        /// With ACID and BASE (OCPP_CSE) only variables of a source are set,
        /// because only a source can take a change as a whole or not at all.
        /// The others are rejected rather than set without being able to roll
        /// them back. Each source is a change of its own: the request is not one
        /// transaction across sources, and entries of other components are not
        /// affected by a source's refusal.
        /// </remarks>
        /// <param name="Request">A SetVariables request.</param>
        /// <param name="ComponentConfigs">The lookup of the node's component configurations.</param>
        /// <param name="CancellationToken">A cancellation token.</param>
        /// <param name="NewInstances">Where an instance the node does not have is asked for, before its entries are UnknownComponent - see <see cref="INewInstancesSource"/>.</param>
        public static async Task<IReadOnlyList<SetVariableResult>> SetVariablesAsync(SetVariablesRequest            Request,
                                                                                    ComponentConfigLookupDelegate  ComponentConfigs,
                                                                                    CancellationToken              CancellationToken   = default,
                                                                                    NewInstanceLookupDelegate?     NewInstances        = null)
        {

            var model     = Request.DataConsistencyModel ?? DataConsistencyModel.IndependentRequests;
            var entries   = Request.VariableData.ToArray();
            var atomic    = model == DataConsistencyModel.ACID || model == DataConsistencyModel.BASE;

            if (!atomic && model != DataConsistencyModel.IndependentRequests)
                return [.. entries.Select(setVariableData => Refused(setVariableData,
                                                                     "UnsupportedParam",
                                                                     $"The data consistency model '{model}' is not supported!"))];

            // An instance the node does not have, which the request makes, is
            // found as if it were there - one and the same for every entry
            // naming it, so that they are one change of its source.
            var made      = new Dictionary<(String Name, String? Instance, Int32? EVSE), ComponentConfig?>();

            IEnumerable<ComponentConfig> Lookup(String Name, EVSE? EVSE)
            {

                var found = ComponentConfigs(Name, EVSE);

                if (NewInstances is null)
                    return found;

                return [ .. found, .. made.Where (pair => String.Equals(pair.Key.Name, Name, StringComparison.OrdinalIgnoreCase) &&
                                                         pair.Key.EVSE == EVSE?.Id.Value &&
                                                         pair.Value is not null).
                                           Select(pair => pair.Value!) ];

            }

            if (NewInstances is not null)
                foreach (var component in entries.Select(setVariableData => setVariableData.Component))
                {

                    var key = (component.Name.ToLowerInvariant(), component.Instance?.ToLowerInvariant(), (Int32?) component.EVSE?.Id.Value);

                    if (component.Instance is not null &&
                        !made.ContainsKey(key) &&
                        !ComponentConfigs(component.Name, component.EVSE).Any(componentConfig => ComponentConfigStore.SameInstance(componentConfig.Instance, component.Instance)))
                    {
                        made[key] = NewInstances(component, Request);
                    }

                }

            // Every entry found and checked before the first is set, so that a
            // change knows whether all of it can be set before any of it is.
            var checks    = entries.Select(setVariableData => Check(setVariableData, Request, Lookup)).ToArray();
            var results   = new SetVariableResult?[entries.Length];

            #region Which entries form one change

            // In the order of their first entry. A change without a source is one
            // entry set through its own setter.
            var changes   = new List<(ISetVariablesSource? Source, Object? Unit, List<Int32> Entries)>();

            for (var index = 0; index < entries.Length; index++)
            {

                var check = checks[index];

                if (check.Source is null)
                {

                    if (check.Refused is not null)
                        results[index] = check.Refused;

                    else if (atomic)
                        results[index] = Refused(entries[index],
                                                 "UnsupportedParam",
                                                 $"{NameOf(entries[index].Component, entries[index].Variable)} cannot be rolled back, so it cannot be set with the data consistency model '{model}'!");

                    else
                        changes.Add((null, null, [ index ]));

                    continue;

                }

                var unit   = model == DataConsistencyModel.BASE
                                 ? check.Source.BaseUnitOf(check.Component!)
                                 : null;

                var change = changes.FindIndex(change => ReferenceEquals(change.Source, check.Source) &&
                                                         Equals(change.Unit, unit));

                if (change >= 0)
                    changes[change].Entries.Add(index);
                else
                    changes.Add((check.Source, unit, [ index ]));

            }

            #endregion

            foreach (var (source, _, ofTheChange) in changes)
            {

                if (source is null)
                {
                    var index = ofTheChange[0];
                    results[index] = await SetOneAsync(checks[index].Entry!, CancellationToken).ConfigureAwait(false);
                    continue;
                }

                var refused = ofTheChange.Where(index => checks[index].Refused is not null).ToArray();

                // All of it or nothing: what was not refused itself is rolled
                // back, and named after the first entry that was.
                if (atomic && refused.Length > 0)
                {

                    var why = NameOf(entries[refused[0]].Component, entries[refused[0]].Variable);

                    foreach (var index in ofTheChange)
                        results[index] = checks[index].Refused
                                             ?? new SetVariableResult(
                                                    AttributeStatus:       SetVariableStatus.Rolledback,
                                                    Component:             entries[index].Component,
                                                    Variable:              entries[index].Variable,
                                                    AttributeType:         entries[index].AttributeType,
                                                    AttributeStatusInfo:   new StatusInfo(
                                                                               "Unspecified",
                                                                               $"Not set, because {why} of the same change could not be!"
                                                                           )
                                                );

                    continue;

                }

                foreach (var index in refused)
                    results[index] = checks[index].Refused;

                var handedOver = ofTheChange.Where(index => checks[index].Refused is null).ToArray();

                if (handedOver.Length == 0)
                    continue;

                var answered   = await HandOverAsync(source,
                                                     [.. handedOver.Select(index => checks[index].Entry!)],
                                                     model,
                                                     CancellationToken).ConfigureAwait(false);

                for (var at = 0; at < handedOver.Length; at++)
                    results[handedOver[at]] = answered[at];

            }

            return [.. results.Select(result => result!)];

        }

        #endregion


        #region BaseReport          (ComponentConfigs, ReportBase)

        /// <summary>
        /// The report data of the given predefined report.
        /// </summary>
        /// <param name="ComponentConfigs">All component configurations of the node.</param>
        /// <param name="ReportBase">The predefined report.</param>
        public static (GenericDeviceModelStatus Status, IReadOnlyList<ReportData> ReportData)

            BaseReport(IEnumerable<ComponentConfig>  ComponentConfigs,
                       ReportBase                    ReportBase)

        {

            var fullInventory = ReportBase.Equals(ReportBase.FullInventory);

            // B07.FR.09: whether one can charge, and what is wrong. A node that does not say how
            // its EVSEs stand cannot give a summary, and OCPP 2.1 lets it say so.
            if (ReportBase.Equals(ReportBase.SummaryInventory))
            {

                var summary = ToReportData(
                                  ComponentConfigs,
                                  (componentConfig, variableConfig) => IsNamed(variableConfig, "AvailabilityState") ||
                                                                       ProblemVariables.Any(problem => IsNamed(variableConfig, problem) && IsTrue(componentConfig, problem))
                              );

                return summary.Any(reportData => String.Equals(reportData.Variable.Name, "AvailabilityState", StringComparison.OrdinalIgnoreCase))
                           ? (GenericDeviceModelStatus.Accepted,     summary)
                           : (GenericDeviceModelStatus.NotSupported, []);

            }


            if (!fullInventory &&
                !ReportBase.Equals(ReportBase.ConfigurationInventory))
            {
                return (GenericDeviceModelStatus.NotSupported, []);
            }

            var reportData = ToReportData(
                                 ComponentConfigs,
                                 (_, variableConfig) => fullInventory ||
                                                        variableConfig.Attributes?.Mutability != MutabilityTypes.ReadOnly
                             );

            return (reportData.Count > 0
                        ? GenericDeviceModelStatus.Accepted
                        : GenericDeviceModelStatus.EmptyResultSet,
                    reportData);

        }

        #endregion

        #region Report              (ComponentConfigs, ComponentCriteria, ComponentVariables)

        /// <summary>
        /// The report data of a custom report.
        /// </summary>
        /// <remarks>
        /// A component variable without an instance or EVSE asks for every instance and
        /// every EVSE, one without a variable for all of the component's variables. A
        /// component criterion keeps a component whose variable of that name is true - or
        /// missing, unless the criterion is "Problem" (B08.FR.07 - B08.FR.10). Without
        /// either, everything is reported.
        /// </remarks>
        /// <param name="ComponentConfigs">All component configurations of the node.</param>
        /// <param name="ComponentCriteria">The criteria a reported component meets at least one of.</param>
        /// <param name="ComponentVariables">The components and variables to report.</param>
        public static (GenericDeviceModelStatus Status, IReadOnlyList<ReportData> ReportData)

            Report(IEnumerable<ComponentConfig>    ComponentConfigs,
                   IEnumerable<ComponentCriteria>  ComponentCriteria,
                   IEnumerable<ComponentVariable>  ComponentVariables)

        {

            // B08.FR.02
            if (ComponentCriteria.Any(criterion => criterion == OCPPv2_1.ComponentCriteria.Unknown))
                return (GenericDeviceModelStatus.NotSupported, []);

            var criteria     = ComponentCriteria. ToList();
            var asked        = ComponentVariables.ToList();

            var components   = ComponentConfigs.Where(componentConfig => criteria.Count == 0 ||
                                                                         criteria.Any(criterion => Meets(componentConfig, criterion.ToString()))).
                                                ToList();

            var reportData   = asked.Count == 0

                                   ? ToReportData(components)

                                   : [.. components.SelectMany(componentConfig => componentConfig.VariableConfigs.
                                                                                      Where(variableConfig => asked.Any(componentVariable => Matches(componentConfig, variableConfig, componentVariable))).
                                                                                      Select(variableConfig => ToReportData(componentConfig, variableConfig)))];

            return (reportData.Count > 0
                        ? GenericDeviceModelStatus.Accepted
                        : GenericDeviceModelStatus.EmptyResultSet,
                    reportData);

        }

        #endregion

        #region BaseReport          (Request, ComponentConfigs, SignaturePolicy)

        /// <summary>
        /// The report data of the predefined report the given GetBaseReport
        /// request asks for, each variable decided by itself: one the signers
        /// of the request may not read is left out (white paper "Signed OCPP
        /// Messages and Signer Roles", sections 5.2 and 5.3).
        /// </summary>
        /// <param name="Request">A GetBaseReport request whose signatures are verified.</param>
        /// <param name="ComponentConfigs">All component configurations of the node.</param>
        /// <param name="SignaturePolicy">The node's signature policy.</param>
        public static (GenericDeviceModelStatus Status, IReadOnlyList<ReportData> ReportData)

            BaseReport(GetBaseReportRequest          Request,
                       IEnumerable<ComponentConfig>  ComponentConfigs,
                       SignaturePolicy               SignaturePolicy)

            => ReadableBy(Request, BaseReport(ComponentConfigs, Request.ReportBase), SignaturePolicy);

        #endregion

        #region Report              (Request, ComponentConfigs, SignaturePolicy)

        /// <summary>
        /// The report data the given GetReport request asks for, each variable
        /// decided by itself: one the signers of the request may not read is
        /// left out (white paper "Signed OCPP Messages and Signer Roles",
        /// sections 5.2 and 5.3).
        /// </summary>
        /// <param name="Request">A GetReport request whose signatures are verified.</param>
        /// <param name="ComponentConfigs">All component configurations of the node.</param>
        /// <param name="SignaturePolicy">The node's signature policy.</param>
        public static (GenericDeviceModelStatus Status, IReadOnlyList<ReportData> ReportData)

            Report(GetReportRequest              Request,
                   IEnumerable<ComponentConfig>  ComponentConfigs,
                   SignaturePolicy               SignaturePolicy)

            => ReadableBy(Request, Report(ComponentConfigs, Request.ComponentCriteria, Request.ComponentVariables), SignaturePolicy);

        #endregion

        #region (private) ReadableBy(Request, Report, SignaturePolicy)

        /// <summary>
        /// What of a report the signers of its request may read. A report of
        /// which nothing is left is an empty result set: whoever may read
        /// nothing learns no more than that.
        /// </summary>
        private static (GenericDeviceModelStatus Status, IReadOnlyList<ReportData> ReportData)

            ReadableBy(IRequest                                                                Request,
                       (GenericDeviceModelStatus Status, IReadOnlyList<ReportData> ReportData)  Report,
                       SignaturePolicy                                                         SignaturePolicy)

        {

            if (Report.Status != GenericDeviceModelStatus.Accepted)
                return Report;

            IReadOnlyList<ReportData> readable = [.. Report.ReportData.Where(reportData =>
                                                         SignaturePolicy.DecideVariable(
                                                             Request,
                                                             reportData.Component.Name,
                                                             reportData.Variable. Name,
                                                             reportData.Component.Instance,
                                                             (Int32?) reportData.Component.EVSE?.Id.Value,
                                                             "read",
                                                             out _
                                                         ))];

            return (readable.Count > 0
                        ? GenericDeviceModelStatus.Accepted
                        : GenericDeviceModelStatus.EmptyResultSet,
                    readable);

        }

        #endregion

        #region SendReportAsync     (ReportData, PartSize, SendPart)

        /// <summary>
        /// Send the given report data in parts of at most the given size, each one
        /// numbered and marked whether more follow.
        /// </summary>
        /// <param name="ReportData">The report data.</param>
        /// <param name="PartSize">The largest number of report data in one part.</param>
        /// <param name="SendPart">Send one part as a NotifyReport request.</param>
        public static async Task SendReportAsync(IReadOnlyList<ReportData>  ReportData,
                                                 UInt16                     PartSize,
                                                 NotifyReportPartDelegate   SendPart)
        {

            var parts = ReportData.Chunk(Math.Max((UInt16) 1, PartSize)).ToList();

            for (var sequenceNumber = 0; sequenceNumber < parts.Count; sequenceNumber++)
                await SendPart(
                          (UInt32) sequenceNumber,
                          parts[sequenceNumber],
                          sequenceNumber < parts.Count - 1
                      ).ConfigureAwait(false);

        }

        #endregion


        #region (private static) GetVariable        (GetVariableData, ComponentConfigs, MayReadSecrets = false)

        private static GetVariableResult GetVariable(GetVariableData                GetVariableData,
                                                     ComponentConfigLookupDelegate  ComponentConfigs,
                                                     Boolean                        MayReadSecrets   = false)
        {

            var component = GetVariableData.Component;
            var variable  = GetVariableData.Variable;

            if (!TryFind(component, variable, ComponentConfigs, out var componentConfig, out var variableConfig, out var notFound))
                return new GetVariableResult(
                           AttributeStatus:       componentConfig is null
                                                      ? GetVariableStatus.UnknownComponent
                                                      : GetVariableStatus.UnknownVariable,
                           Component:             component,
                           Variable:              variable,
                           AttributeStatusInfo:   notFound
                       );

            var attributeType = variableConfig.Attributes?.Type ?? AttributeTypes.Actual;

            if ((GetVariableData.AttributeType ?? AttributeTypes.Actual) != attributeType)
                return new GetVariableResult(
                           AttributeStatus:       GetVariableStatus.NotSupportedAttributeType,
                           Component:             component,
                           Variable:              variable,
                           AttributeType:         GetVariableData.AttributeType,
                           AttributeStatusInfo:   new StatusInfo(
                                                      "UnsupportedParam",
                                                      $"{NameOf(component, variable)} has no {GetVariableData.AttributeType} attribute!"
                                                  )
                       );

            // A write-only variable, like a password, is never read out,
            // but a secret by whoever may read secrets.
            if (variableConfig.Attributes?.Mutability == MutabilityTypes.WriteOnly &&
                !(variableConfig.IsSecret && MayReadSecrets))
                return new GetVariableResult(
                           AttributeStatus:       GetVariableStatus.Rejected,
                           Component:             component,
                           Variable:              variable,
                           AttributeType:         attributeType,
                           AttributeStatusInfo:   new StatusInfo(
                                                      "WriteOnly",
                                                      $"{NameOf(component, variable)} is write-only!"
                                                  )
                       );

            return new GetVariableResult(
                       AttributeStatus:       GetVariableStatus.Accepted,
                       Component:             component,
                       Variable:              variable,
                       AttributeValue:        variableConfig.Value ?? "",
                       AttributeType:         attributeType
                   );

        }

        #endregion

        #region (private static) Check              (SetVariableData, ComponentConfigs)

        /// <summary>
        /// An entry of a SetVariables request as far as it was checked: what it
        /// was found to mean, where it is set, and why not, if it is not.
        /// </summary>
        /// <param name="Entry">The entry with its component and variable, when both were found.</param>
        /// <param name="Component">The component, when it was found.</param>
        /// <param name="Source">Where the entry is set together with others, when it is - known as soon as the component is.</param>
        /// <param name="Refused">Why the entry cannot be set, or null when it may be tried.</param>
        private sealed record EntryCheck(SetVariableEntry?     Entry,
                                         ComponentConfig?      Component,
                                         ISetVariablesSource?  Source,
                                         SetVariableResult?    Refused);

        private static EntryCheck Check(SetVariableData                SetVariableData,
                                        SetVariablesRequest            Request,
                                        ComponentConfigLookupDelegate  ComponentConfigs)
        {

            var component = SetVariableData.Component;
            var variable  = SetVariableData.Variable;

            if (!TryFind(component, variable, ComponentConfigs, out var componentConfig, out var variableConfig, out var notFound))
                return new EntryCheck(
                           null,
                           componentConfig,
                           componentConfig?.SetVariablesSource,
                           new SetVariableResult(
                               AttributeStatus:       componentConfig is null
                                                          ? SetVariableStatus.UnknownComponent
                                                          : SetVariableStatus.UnknownVariable,
                               Component:             component,
                               Variable:              variable,
                               AttributeType:         SetVariableData.AttributeType,
                               AttributeStatusInfo:   notFound
                           )
                       );

            var source        = variableConfig.SetVariablesSource ?? componentConfig!.SetVariablesSource;
            var attributeType = variableConfig.Attributes?.Type ?? AttributeTypes.Actual;

            if ((SetVariableData.AttributeType ?? AttributeTypes.Actual) != attributeType)
                return new EntryCheck(
                           null,
                           componentConfig,
                           source,
                           new SetVariableResult(
                               AttributeStatus:       SetVariableStatus.NotSupportedAttributeType,
                               Component:             component,
                               Variable:              variable,
                               AttributeType:         SetVariableData.AttributeType,
                               AttributeStatusInfo:   new StatusInfo(
                                                          "UnsupportedParam",
                                                          $"{NameOf(component, variable)} has no {SetVariableData.AttributeType} attribute!"
                                                      )
                           )
                       );

            if (variableConfig.Attributes?.Mutability == MutabilityTypes.ReadOnly)
                return new EntryCheck(
                           null,
                           componentConfig,
                           source,
                           new SetVariableResult(
                               AttributeStatus:       SetVariableStatus.Rejected,
                               Component:             component,
                               Variable:              variable,
                               AttributeType:         attributeType,
                               AttributeStatusInfo:   new StatusInfo(
                                                          "ReadOnly",
                                                          $"{NameOf(component, variable)} is read-only!"
                                                      )
                           )
                       );

            return new EntryCheck(
                       new SetVariableEntry(SetVariableData, componentConfig!, variableConfig, Request),
                       componentConfig,
                       source,
                       null
                   );

        }

        #endregion

        #region (private static) SetOneAsync        (Entry, CancellationToken)

        /// <summary>
        /// Set an entry through its variable's own setter.
        /// </summary>
        private static async Task<SetVariableResult> SetOneAsync(SetVariableEntry   Entry,
                                                                 CancellationToken  CancellationToken)
        {

            var component      = Entry.Data.Component;
            var variable       = Entry.Data.Variable;
            var variableConfig = Entry.Variable;

            ValueSetterResponse response;

            try
            {

                response = await variableConfig.SetAsync(
                                     Entry.Data.AttributeValue,
                                     Entry.Data.OldAttributeValue,
                                     CancellationToken
                                 ).ConfigureAwait(false);

            }
            catch (Exception e)
            {
                response = ValueSetterResponse.Rejected(
                               variableConfig.Value,
                               "InternalError",
                               $"{NameOf(component, variable)} could not be set: {e.Message}"
                           );
            }

            return new SetVariableResult(
                       AttributeStatus:       response.Status,
                       Component:             component,
                       Variable:              variable,
                       AttributeType:         variableConfig.Attributes?.Type ?? AttributeTypes.Actual,
                       AttributeStatusInfo:   response.StatusInfo
                   );

        }

        #endregion

        #region (private static) HandOverAsync      (Source, Entries, Model, CancellationToken)

        /// <summary>
        /// Let a source set one change of its own. A source that throws, or does
        /// not answer each entry, has set nothing anybody can tell apart, so
        /// every entry of the change is then an internal error.
        /// </summary>
        private static async Task<IReadOnlyList<SetVariableResult>> HandOverAsync(ISetVariablesSource              Source,
                                                                                  IReadOnlyList<SetVariableEntry>  Entries,
                                                                                  DataConsistencyModel             Model,
                                                                                  CancellationToken                CancellationToken)
        {

            String why;

            try
            {

                var answered = await Source.SetVariablesAsync(Entries, Model, CancellationToken).ConfigureAwait(false);

                if (answered.Count == Entries.Count)
                    return answered;

                why = $"answered {answered.Count} of {Entries.Count} entries";

            }
            catch (Exception e)
            {
                why = e.Message;
            }

            return [.. Entries.Select(entry => Refused(entry.Data,
                                                       "InternalError",
                                                       $"{NameOf(entry.Data.Component, entry.Data.Variable)} could not be set: {why}"))];

        }

        #endregion

        #region (private static) Refused            (SetVariableData, ReasonCode, AdditionalInfo)

        private static SetVariableResult Refused(SetVariableData  SetVariableData,
                                                 String           ReasonCode,
                                                 String           AdditionalInfo)

            => new (
                   AttributeStatus:       SetVariableStatus.Rejected,
                   Component:             SetVariableData.Component,
                   Variable:              SetVariableData.Variable,
                   AttributeType:         SetVariableData.AttributeType,
                   AttributeStatusInfo:   new StatusInfo(
                                              ReasonCode,
                                              AdditionalInfo
                                          )
               );

        #endregion

        #region (internal static) TryFind           (Component, Variable, ComponentConfigs, out ComponentConfig, out VariableConfig, out NotFound)

        internal static Boolean TryFind(Component                                   Component,
                                        Variable                                    Variable,
                                        ComponentConfigLookupDelegate               ComponentConfigs,
                                        out ComponentConfig?                        ComponentConfig,
                                        [NotNullWhen(true)]  out VariableConfig?    VariableConfig,
                                        [NotNullWhen(false)] out StatusInfo?        NotFound)
        {

            VariableConfig   = null;
            NotFound         = null;

            // Every connector of an EVSE has its own, and none stands in for another one.
            var candidates   = ComponentConfigs(Component.Name, Component.EVSE).
                                   Where(componentConfig => ComponentConfigStore.SameInstance(componentConfig.Instance, Component.Instance)).
                                   ToArray();

            var connectorId  = Component.EVSE?.ConnectorId;

            ComponentConfig  = candidates.FirstOrDefault(candidate => candidate.EVSE?.ConnectorId == connectorId) ??
                               candidates.FirstOrDefault(candidate => candidate.EVSE?.ConnectorId is null || connectorId is null);

            if (ComponentConfig is null)
            {
                NotFound = new StatusInfo(
                               "NotFound",
                               $"Unknown component '{Component.Name}{(Component.Instance is not null ? $"({Component.Instance})" : "")}'!"
                           );
                return false;
            }

            var variablesOfThatName = ComponentConfig.VariableConfigs.
                                          Where(variableConfig => String.Equals(variableConfig.Name, Variable.Name, StringComparison.OrdinalIgnoreCase)).
                                          ToList();

            VariableConfig = variablesOfThatName.FirstOrDefault(variableConfig => ComponentConfigStore.SameInstance(variableConfig.Instance, Variable.Instance));

            if (VariableConfig is null)
            {
                NotFound = new StatusInfo(
                               "NotFound",
                               variablesOfThatName.Count == 0
                                   ? $"Unknown variable '{Variable.Name}' of component '{Component.Name}'!"
                                   : $"Unknown instance '{Variable.Instance}' of variable '{Variable.Name}' of component '{Component.Name}'!"
                           );
                return false;
            }

            return true;

        }

        #endregion

        #region (private static) ToReportData       (ComponentConfigs, Include = null)

        private static IReadOnlyList<ReportData> ToReportData(IEnumerable<ComponentConfig>   ComponentConfigs,
                                                              Func<ComponentConfig, VariableConfig, Boolean>? Include   = null)

            => [.. ComponentConfigs.
                       OrderBy (componentConfig => componentConfig.Name,           StringComparer.OrdinalIgnoreCase).
                       ThenBy  (componentConfig => componentConfig.EVSE?.Id.Value).
                       ThenBy  (componentConfig => componentConfig.Instance ?? "", StringComparer.OrdinalIgnoreCase).
                       SelectMany(componentConfig => componentConfig.VariableConfigs.
                                                         Where (variableConfig => Include is null || Include(componentConfig, variableConfig)).
                                                         Select(variableConfig => ToReportData(componentConfig, variableConfig)))];

        #endregion

        #region (private static) ToReportData       (ComponentConfig, VariableConfig)

        private static ReportData ToReportData(ComponentConfig  ComponentConfig,
                                               VariableConfig   VariableConfig)
        {

            var mutability = VariableConfig.Attributes?.Mutability ?? MutabilityTypes.ReadWrite;

            return new ReportData(
                       Component:                new Component(
                                                     ComponentConfig.Name,
                                                     ComponentConfig.Instance,
                                                     ComponentConfig.EVSE
                                                 ),
                       Variable:                 new Variable(
                                                     VariableConfig.Name,
                                                     VariableConfig.Instance
                                                 ),
                       VariableAttributes:       [
                                                     new VariableAttribute(
                                                         Type:         VariableConfig.Attributes?.Type ?? AttributeTypes.Actual,
                                                         // A write-only variable, like a password, is never read out, and
                                                         // no other one goes without its value, even when that is empty.
                                                         Value:        mutability == MutabilityTypes.WriteOnly
                                                                           ? null
                                                                           : ValueOf(VariableConfig) ?? "",
                                                         Mutability:   mutability,
                                                         Persistent:   VariableConfig.Attributes?.Persistent,
                                                         Constant:     VariableConfig.Attributes?.Constant
                                                     )
                                                 ],
                       VariableCharacteristics:  VariableConfig.Characteristics
                   );

        }

        #endregion

        #region (private static) ValueOf            (VariableConfig)

        /// <summary>
        /// The value of the given variable, or none when its getter fails:
        /// one variable must not cost the whole report.
        /// </summary>
        private static String? ValueOf(VariableConfig VariableConfig)
        {
            try
            {
                return VariableConfig.Value;
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region (private static) Matches            (ComponentConfig, VariableConfig, ComponentVariable)

        private static Boolean Matches(ComponentConfig    ComponentConfig,
                                       VariableConfig     VariableConfig,
                                       ComponentVariable  ComponentVariable)

            => String.Equals(ComponentConfig.Name, ComponentVariable.Component.Name, StringComparison.OrdinalIgnoreCase) &&

               (ComponentVariable.Component.Instance is null ||
                ComponentConfigStore.SameInstance(ComponentConfig.Instance, ComponentVariable.Component.Instance))       &&

               (ComponentVariable.Component.EVSE is null ||
                (ComponentConfig.EVSE?.Id == ComponentVariable.Component.EVSE.Id &&
                 (!ComponentVariable.Component.EVSE.ConnectorId.HasValue ||
                  ComponentConfig.EVSE?.ConnectorId == ComponentVariable.Component.EVSE.ConnectorId)))                     &&

               (ComponentVariable.Variable is null ||
                (String.Equals(VariableConfig.Name, ComponentVariable.Variable.Name, StringComparison.OrdinalIgnoreCase) &&
                 (ComponentVariable.Variable.Instance is null ||
                  ComponentConfigStore.SameInstance(VariableConfig.Instance, ComponentVariable.Variable.Instance))));

        #endregion

        #region (private static) Meets              (ComponentConfig, Criterion)

        /// <summary>
        /// Whether a component meets a criterion of a custom report: one that does not say
        /// whether it is active, available or enabled, is (B08.FR.07 - B08.FR.09), and one that
        /// does not say whether it has a problem, has none (B08.FR.10).
        /// </summary>
        private static Boolean Meets(ComponentConfig  ComponentConfig,
                                     String           Criterion)

            => IsTrue(ComponentConfig, Criterion) ||
               (!String.Equals(Criterion, "Problem", StringComparison.OrdinalIgnoreCase) &&
                !ComponentConfig.VariableConfigs.Any(variableConfig => variableConfig.Instance is null && IsNamed(variableConfig, Criterion)));


        private static Boolean IsNamed(VariableConfig  VariableConfig,
                                       String          Name)

            => String.Equals(VariableConfig.Name, Name, StringComparison.OrdinalIgnoreCase);

        #endregion

        #region (private static) IsTrue             (ComponentConfig, VariableName)

        private static Boolean IsTrue(ComponentConfig  ComponentConfig,
                                      String           VariableName)
        {

            var value = ComponentConfig.VariableConfigs.
                            FirstOrDefault(variableConfig => String.Equals(variableConfig.Name, VariableName, StringComparison.OrdinalIgnoreCase) &&
                                                             variableConfig.Instance is null &&
                                                             variableConfig.Attributes?.Mutability != MutabilityTypes.WriteOnly) is VariableConfig variable
                            ? ValueOf(variable)
                            : null;

            return String.Equals(value, "true", StringComparison.OrdinalIgnoreCase) || value == "1";

        }

        #endregion

        #region (private static) NameOf             (Component, Variable)

        private static String NameOf(Component  Component,
                                     Variable   Variable)

            => $"{Component.Name}{(Component.Instance is not null ? $"({Component.Instance})" : "")}/" +
               $"{Variable. Name}{(Variable. Instance is not null ? $"({Variable. Instance})" : "")}";

        #endregion

    }

}
