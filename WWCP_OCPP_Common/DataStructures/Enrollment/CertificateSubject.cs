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

using System.Diagnostics.CodeAnalysis;

using Newtonsoft.Json.Linq;

using org.GraphDefined.Vanaheimr.Illias;
using org.GraphDefined.Vanaheimr.MetrologicalCBOR;

#endregion

namespace cloud.charging.open.protocols.OCPP
{

    /// <summary>
    /// The attributes of the subject an EnrollCertificate request asks for:
    /// CertificateSubjectType of the white paper "Certificate Enrollment over
    /// OCPP". Each may be left out; the node decides the rest.
    /// </summary>
    public class CertificateSubject : IEquatable<CertificateSubject>
    {

        #region Data

        /// <summary>
        /// The largest number of characters of one attribute (RFC 5280, ub-common-name).
        /// </summary>
        public const Byte MaxLength = 64;

        #endregion

        #region Properties

        /// <summary>
        /// The common name (CN).
        /// </summary>
        public String?  CommonName                { get; }

        /// <summary>
        /// The organization (O).
        /// </summary>
        public String?  OrganizationName          { get; }

        /// <summary>
        /// The organizational unit (OU).
        /// </summary>
        public String?  OrganizationalUnitName    { get; }

        /// <summary>
        /// The country (C), two letters.
        /// </summary>
        public String?  CountryName               { get; }

        /// <summary>
        /// The serial number attribute (serialNumber).
        /// </summary>
        public String?  SerialNumber              { get; }

        /// <summary>
        /// Whether no attribute is given.
        /// </summary>
        public Boolean  IsEmpty
            => CommonName             is null &&
               OrganizationName       is null &&
               OrganizationalUnitName is null &&
               CountryName            is null &&
               SerialNumber           is null;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create the attributes of a subject.
        /// </summary>
        /// <param name="CommonName">The common name (CN).</param>
        /// <param name="OrganizationName">The organization (O).</param>
        /// <param name="OrganizationalUnitName">The organizational unit (OU).</param>
        /// <param name="CountryName">The country (C), two letters.</param>
        /// <param name="SerialNumber">The serial number attribute.</param>
        public CertificateSubject(String?  CommonName               = null,
                                  String?  OrganizationName         = null,
                                  String?  OrganizationalUnitName   = null,
                                  String?  CountryName              = null,
                                  String?  SerialNumber             = null)
        {

            this.CommonName              = Clean(CommonName);
            this.OrganizationName        = Clean(OrganizationName);
            this.OrganizationalUnitName  = Clean(OrganizationalUnitName);
            this.CountryName             = Clean(CountryName);
            this.SerialNumber            = Clean(SerialNumber);

            unchecked
            {

                hashCode = (this.CommonName?.            GetHashCode() ?? 0) * 11 ^
                           (this.OrganizationName?.      GetHashCode() ?? 0) *  7 ^
                           (this.OrganizationalUnitName?.GetHashCode() ?? 0) *  5 ^
                           (this.CountryName?.           GetHashCode() ?? 0) *  3 ^
                           (this.SerialNumber?.          GetHashCode() ?? 0);

            }

        }

        private static String? Clean(String? Text)

            => Text?.Trim() is { Length: > 0 } trimmed
                   ? trimmed
                   : null;

        #endregion


        #region (static) TryParse    (JSON, out Subject, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of the attributes of a subject.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Subject">The parsed attributes.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                       JSON,
                                       [NotNullWhen(true)]  out CertificateSubject?  Subject,
                                       [NotNullWhen(false)] out String?              ErrorResponse)
        {

            Subject = null;

            var values = new Dictionary<String, String?>();

            foreach (var name in new[] { "commonName", "organizationName", "organizationalUnitName", "countryName", "serialNumber" })
            {

                var token = JSON[name];

                if (token is null || token.Type == JTokenType.Null)
                {
                    values[name] = null;
                    continue;
                }

                if (token.Type != JTokenType.String)
                {
                    ErrorResponse = $"The subject attribute '{name}' is not a text!";
                    return false;
                }

                var text = token.Value<String>()!;

                if (text.Length > MaxLength)
                {
                    ErrorResponse = $"The subject attribute '{name}' is longer than {MaxLength} characters!";
                    return false;
                }

                values[name] = text;

            }

            if (values["countryName"] is String country &&
                (country.Length != 2 || !country.All(Char.IsAsciiLetterUpper)))
            {
                ErrorResponse = $"The subject attribute 'countryName' '{country}' is not two capital letters!";
                return false;
            }

            Subject        = new CertificateSubject(values["commonName"],
                                                    values["organizationName"],
                                                    values["organizationalUnitName"],
                                                    values["countryName"],
                                                    values["serialNumber"]);
            ErrorResponse  = null;
            return true;

        }

        #endregion

        #region ToJSON()

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        public JObject ToJSON()

            => JSONObject.Create(

                   CommonName is not null
                       ? new JProperty("commonName",              CommonName)
                       : null,

                   OrganizationName is not null
                       ? new JProperty("organizationName",        OrganizationName)
                       : null,

                   OrganizationalUnitName is not null
                       ? new JProperty("organizationalUnitName",  OrganizationalUnitName)
                       : null,

                   CountryName is not null
                       ? new JProperty("countryName",             CountryName)
                       : null,

                   SerialNumber is not null
                       ? new JProperty("serialNumber",            SerialNumber)
                       : null

               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out Subject, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of the attributes of a subject.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Subject">The attributes.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                     CBOR,
                                           [NotNullWhen(true)]  out CertificateSubject?  Subject,
                                           [NotNullWhen(false)] out String?              ErrorResponse)
        {

            Subject = null;

            if (CBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The given CBOR representation of a subject is not a map!";
                return false;
            }

            try
            {
                return TryParse((JObject) CBORJSON.ToJSON(CBOR), out Subject, out ErrorResponse);
            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of a subject is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR()

        /// <summary>
        /// Return the CBOR representation of this object.
        /// </summary>
        public CBORValue ToCBOR()

            => CBORJSON.ToCBOR(ToJSON());

        #endregion


        #region IEquatable<CertificateSubject> Members

        /// <summary>
        /// Compares two subjects for equality.
        /// </summary>
        /// <param name="Object">A subject to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is CertificateSubject subject &&
                   Equals(subject);


        /// <summary>
        /// Compares two subjects for equality.
        /// </summary>
        /// <param name="Subject">A subject to compare with.</param>
        public Boolean Equals(CertificateSubject? Subject)

            => Subject is not null &&

               String.Equals(CommonName,             Subject.CommonName,             StringComparison.Ordinal) &&
               String.Equals(OrganizationName,       Subject.OrganizationName,       StringComparison.Ordinal) &&
               String.Equals(OrganizationalUnitName, Subject.OrganizationalUnitName, StringComparison.Ordinal) &&
               String.Equals(CountryName,            Subject.CountryName,            StringComparison.Ordinal) &&
               String.Equals(SerialNumber,           Subject.SerialNumber,           StringComparison.Ordinal);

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
        /// Return a text representation of this object, as a distinguished name.
        /// </summary>
        public override String ToString()

            => String.Join(", ", new[] {
                                     CommonName             is not null ? "CN=" + CommonName             : null,
                                     OrganizationalUnitName is not null ? "OU=" + OrganizationalUnitName : null,
                                     OrganizationName       is not null ? "O="  + OrganizationName       : null,
                                     CountryName            is not null ? "C="  + CountryName            : null,
                                     SerialNumber           is not null ? "serialNumber=" + SerialNumber : null
                                 }.Where(part => part is not null));

        #endregion

    }


    /// <summary>
    /// The names and addresses a certificate is to cover: SubjectAltNameType of
    /// the white paper "Certificate Enrollment over OCPP".
    /// </summary>
    public class SubjectAltNames : IEquatable<SubjectAltNames>
    {

        #region Properties

        /// <summary>
        /// The DNS names.
        /// </summary>
        public IReadOnlyList<String>  DNSNames       { get; }

        /// <summary>
        /// The IP addresses, as text.
        /// </summary>
        public IReadOnlyList<String>  IPAddresses    { get; }

        /// <summary>
        /// Whether neither a name nor an address is given.
        /// </summary>
        public Boolean                IsEmpty
            => DNSNames.Count == 0 && IPAddresses.Count == 0;

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create the names and addresses a certificate is to cover.
        /// </summary>
        /// <param name="DNSNames">The DNS names.</param>
        /// <param name="IPAddresses">The IP addresses, as text.</param>
        public SubjectAltNames(IEnumerable<String>?  DNSNames      = null,
                               IEnumerable<String>?  IPAddresses   = null)
        {

            this.DNSNames     = DNSNames?.   Select(name    => name.   Trim()).Where(name    => name.   Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? [];
            this.IPAddresses  = IPAddresses?.Select(address => address.Trim()).Where(address => address.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray() ?? [];

            unchecked
            {
                hashCode = this.DNSNames.   Aggregate(17, (hash, name)    => hash * 31 ^ name.   ToLowerInvariant().GetHashCode()) * 3 ^
                           this.IPAddresses.Aggregate(19, (hash, address) => hash * 31 ^ address.ToLowerInvariant().GetHashCode());
            }

        }

        #endregion


        #region (static) TryParse    (JSON, out Names, out ErrorResponse)

        /// <summary>
        /// Try to parse the given JSON representation of names and addresses.
        /// </summary>
        /// <param name="JSON">The JSON to be parsed.</param>
        /// <param name="Names">The parsed names and addresses.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParse(JObject                                    JSON,
                                       [NotNullWhen(true)]  out SubjectAltNames?  Names,
                                       [NotNullWhen(false)] out String?           ErrorResponse)
        {

            Names = null;

            if (!TryTexts(JSON, "dnsNames", out var dnsNames, out ErrorResponse))
                return false;

            if (!TryTexts(JSON, "ipAddresses", out var ipAddresses, out ErrorResponse))
                return false;

            foreach (var address in ipAddresses)
                if (!System.Net.IPAddress.TryParse(address, out _))
                {
                    ErrorResponse = $"'{address}' is not an IP address!";
                    return false;
                }

            foreach (var name in dnsNames)
                if (name.Length > 253 || Uri.CheckHostName(name.StartsWith("*.") ? name[2..] : name) != UriHostNameType.Dns)
                {
                    ErrorResponse = $"'{name}' is not a DNS name!";
                    return false;
                }

            Names = new SubjectAltNames(dnsNames, ipAddresses);
            return true;

        }

        private static Boolean TryTexts(JObject                           JSON,
                                        String                            Name,
                                        out IReadOnlyList<String>         Texts,
                                        [NotNullWhen(false)] out String?  ErrorResponse)
        {

            Texts          = [];
            ErrorResponse  = null;

            var token = JSON[Name];

            if (token is null || token.Type == JTokenType.Null)
                return true;

            if (token is not JArray array || array.Any(item => item.Type != JTokenType.String))
            {
                ErrorResponse = $"'{Name}' is not an array of texts!";
                return false;
            }

            Texts = array.Select(item => item.Value<String>()!).ToArray();
            return true;

        }

        #endregion

        #region ToJSON()

        /// <summary>
        /// Return a JSON representation of this object.
        /// </summary>
        public JObject ToJSON()

            => JSONObject.Create(

                   DNSNames.Count > 0
                       ? new JProperty("dnsNames",     new JArray(DNSNames))
                       : null,

                   IPAddresses.Count > 0
                       ? new JProperty("ipAddresses",  new JArray(IPAddresses))
                       : null

               );

        #endregion

        #region (static) TryParseCBOR(CBOR, out Names, out ErrorResponse)

        /// <summary>
        /// Try to read the given CBOR representation of names and addresses.
        /// </summary>
        /// <param name="CBOR">The CBOR to be read.</param>
        /// <param name="Names">The names and addresses.</param>
        /// <param name="ErrorResponse">An optional error response.</param>
        public static Boolean TryParseCBOR(CBORValue                                  CBOR,
                                           [NotNullWhen(true)]  out SubjectAltNames?  Names,
                                           [NotNullWhen(false)] out String?           ErrorResponse)
        {

            Names = null;

            if (CBOR.Kind != CBORValueKind.Map)
            {
                ErrorResponse = "The given CBOR representation of subject alternative names is not a map!";
                return false;
            }

            try
            {
                return TryParse((JObject) CBORJSON.ToJSON(CBOR), out Names, out ErrorResponse);
            }
            catch (Exception e)
            {
                ErrorResponse = "The given CBOR representation of subject alternative names is invalid: " + e.Message;
                return false;
            }

        }

        #endregion

        #region ToCBOR()

        /// <summary>
        /// Return the CBOR representation of this object.
        /// </summary>
        public CBORValue ToCBOR()

            => CBORJSON.ToCBOR(ToJSON());

        #endregion


        #region IEquatable<SubjectAltNames> Members

        /// <summary>
        /// Compares two sets of names and addresses for equality.
        /// </summary>
        /// <param name="Object">Names and addresses to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is SubjectAltNames names &&
                   Equals(names);


        /// <summary>
        /// Compares two sets of names and addresses for equality, ignoring case.
        /// </summary>
        /// <param name="Names">Names and addresses to compare with.</param>
        public Boolean Equals(SubjectAltNames? Names)

            => Names is not null &&

               DNSNames.   SequenceEqual(Names.DNSNames,    StringComparer.OrdinalIgnoreCase) &&
               IPAddresses.SequenceEqual(Names.IPAddresses, StringComparer.OrdinalIgnoreCase);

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

            => String.Join(", ", DNSNames.Concat(IPAddresses));

        #endregion

    }

}
