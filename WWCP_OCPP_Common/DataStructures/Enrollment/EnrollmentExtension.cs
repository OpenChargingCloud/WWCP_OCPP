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

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// One extension of an EnrollCertificate request: an object named by its
    /// JSON-LD context, with the properties its use case defines (white paper
    /// "Certificate Enrollment over OCPP", chapter 4).
    /// </summary>
    /// <remarks>
    /// A context is only a name: it is never fetched. A node that does not
    /// understand a critical extension refuses the request; one that is not
    /// critical may be ignored. In CBOR the object is the same, converted by
    /// Styx's CBORJSON.
    /// </remarks>
    public class EnrollmentExtension : IEquatable<EnrollmentExtension>
    {

        #region Properties

        /// <summary>
        /// The JSON-LD context naming the use case.
        /// </summary>
        public String   Context       { get; }

        /// <summary>
        /// Whether a node that does not understand the extension has to refuse the request.
        /// </summary>
        public Boolean  Critical      { get; }

        /// <summary>
        /// The properties of the use case, without @context and critical.
        /// </summary>
        public JObject  Properties    { get; }

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new extension of an EnrollCertificate request.
        /// </summary>
        /// <param name="Context">The JSON-LD context naming the use case.</param>
        /// <param name="Properties">The properties of the use case.</param>
        /// <param name="Critical">Whether a node that does not understand the extension has to refuse the request.</param>
        public EnrollmentExtension(String    Context,
                                   JObject?  Properties   = null,
                                   Boolean   Critical     = false)
        {

            if (Context.IsNullOrEmpty())
                throw new ArgumentException("The context of an extension must not be empty!", nameof(Context));

            this.Context     = Context.Trim();
            this.Critical    = Critical;
            this.Properties  = Properties is null
                                   ? []
                                   : (JObject) Properties.DeepClone();

            this.Properties.Remove("@context");
            this.Properties.Remove("critical");

            unchecked
            {

                hashCode = this.Context.GetHashCode() * 5 ^
                           this.Critical.GetHashCode() * 3 ^
                           this.Properties.ToString(Newtonsoft.Json.Formatting.None).GetHashCode();

            }

        }

        #endregion


        #region Text(Name), Integers(Name), Texts(Name)

        /// <summary>
        /// The text property of the given name, or null.
        /// </summary>
        /// <param name="Name">The name of the property.</param>
        public String? Text(String Name)

            => Properties[Name] is JValue { Type: JTokenType.String } value
                   ? value.Value<String>()
                   : null;

        /// <summary>
        /// The texts of the array property of the given name; empty where there is none,
        /// null where it is there and not an array of texts.
        /// </summary>
        /// <param name="Name">The name of the property.</param>
        public IReadOnlyList<String>? Texts(String Name)
        {

            if (Properties[Name] is null)
                return [];

            if (Properties[Name] is not JArray array ||
                array.Any(item => item.Type != JTokenType.String))
                return null;

            return array.Select(item => item.Value<String>()!).ToArray();

        }

        /// <summary>
        /// The integers of the array property of the given name; empty where there is none,
        /// null where it is there and not an array of integers.
        /// </summary>
        /// <param name="Name">The name of the property.</param>
        public IReadOnlyList<Int64>? Integers(String Name)
        {

            if (Properties[Name] is null)
                return [];

            if (Properties[Name] is not JArray array ||
                array.Any(item => item.Type != JTokenType.Integer))
                return null;

            return array.Select(item => item.Value<Int64>()).ToArray();

        }

        #endregion


        #region (static) TryParse    (JSON, out Extension, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of an extension.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Extension">The parsed extension.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                        JSON,
                                       [NotNullWhen(true)]  out EnrollmentExtension?  Extension,
                                       [NotNullWhen(false)] out String?               ErrorResponse)
        {

            Extension = null;

            if (JSON["@context"] is not JValue { Type: JTokenType.String } context ||
                context.Value<String>().IsNullOrEmpty())
            {
                ErrorResponse = "An extension has no '@context'!";
                return false;
            }

            var critical = false;

            if (JSON["critical"] is JToken criticalToken)
            {

                if (criticalToken.Type != JTokenType.Boolean)
                {
                    ErrorResponse = $"The 'critical' of the extension '{context.Value<String>()}' is not a boolean!";
                    return false;
                }

                critical = criticalToken.Value<Boolean>();

            }

            Extension      = new EnrollmentExtension(context.Value<String>()!, JSON, critical);
            ErrorResponse  = null;
            return true;

        }

        #endregion

        #region ToJSON()

        /// <summary>
        /// Return a JSON representation of this object: @context first, then
        /// critical where it is set, then the properties of the use case.
        /// </summary>
        public JObject ToJSON()
        {

            var json = new JObject(new JProperty("@context", Context));

            if (Critical)
                json.Add("critical", true);

            foreach (var property in Properties.Properties())
                json.Add(property.Name, property.Value.DeepClone());

            return json;

        }

        #endregion

        #region (static) TryParseCBOR(CBOR, out Extension, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of an extension.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Extension">The extension.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                      CBOR,
                                           [NotNullWhen(true)]  out EnrollmentExtension?  Extension,
                                           [NotNullWhen(false)] out String?               ErrorResponse)
        {

            Extension = null;

            if (CBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The given CBOR representation of an extension is not a map!";
                return false;
            }

            try
            {
                return TryParse((JObject) CBORJSON.ToJSON(CBOR), out Extension, out ErrorResponse);
            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of an extension is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR()

        /// <summary>
        /// Return the CBOR representation of this extension.
        /// </summary>
        public CBORValue ToCBOR()

            => CBORJSON.ToCBOR(ToJSON());

        #endregion


        #region IEquatable<EnrollmentExtension> Members

        /// <summary>
        /// Compares two extensions for equality.
        /// </summary>
        /// <param name="Object">An extension to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is EnrollmentExtension extension &&
                   Equals(extension);


        /// <summary>
        /// Compares two extensions for equality.
        /// </summary>
        /// <param name="Extension">An extension to compare with.</param>
        public Boolean Equals(EnrollmentExtension? Extension)

            => Extension is not null &&

               Context. Equals(Extension.Context) &&
               Critical.Equals(Extension.Critical) &&
               JToken.DeepEquals(Properties, Extension.Properties);

        #endregion

        #region (override) GetHashCode()

        private readonly Int32 hashCode;

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()
            => hashCode;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => $"{Context}{(Critical ? " (critical)" : "")}: {Properties.ToString(Newtonsoft.Json.Formatting.None)}";

        #endregion

    }

}
