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

using org.GraphDefined.Vanaheimr.Illias;

#endregion

namespace cloud.charging.open.protocols.OCPPv1_6
{

    /// <summary>
    /// Extension methods for PublicKeyWithSignedMeterValue.
    /// </summary>
    public static class PublicKeyWithSignedMeterValueExtensions
    {

        /// <summary>
        /// Indicates whether this PublicKeyWithSignedMeterValue is null or empty.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue">A PublicKeyWithSignedMeterValue.</param>
        public static Boolean IsNullOrEmpty(this PublicKeyWithSignedMeterValue? PublicKeyWithSignedMeterValue)
            => !PublicKeyWithSignedMeterValue.HasValue || PublicKeyWithSignedMeterValue.Value.IsNullOrEmpty;

        /// <summary>
        /// Indicates whether this PublicKeyWithSignedMeterValue is null or empty.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue">A PublicKeyWithSignedMeterValue.</param>
        public static Boolean IsNotNullOrEmpty(this PublicKeyWithSignedMeterValue? PublicKeyWithSignedMeterValue)
            => PublicKeyWithSignedMeterValue.HasValue && PublicKeyWithSignedMeterValue.Value.IsNotNullOrEmpty;

    }


    /// <summary>
    /// When a charge point sends the public key of its meter with a signed meter value:
    /// the value of the configuration key PublicKeyWithSignedMeterValue, after the OCA
    /// paper "Signed Meter Values in OCPP" v1.0 (2025-02-10) - Never, OncePerTransaction
    /// or EveryMeterValue, as the configuration variable of the same name of OCPP 2.x.
    /// </summary>
    /// <remarks>
    /// Unlike other predefined strings, only these three values are parsed: the
    /// configuration key is an enumeration, and a charge point refuses anything else.
    /// </remarks>
    public readonly struct PublicKeyWithSignedMeterValue : IId,
                                                           IEquatable<PublicKeyWithSignedMeterValue>,
                                                           IComparable<PublicKeyWithSignedMeterValue>
    {

        #region Data

        private readonly static Dictionary<String, PublicKeyWithSignedMeterValue>  lookup = new (StringComparer.OrdinalIgnoreCase);
        private readonly        String                                             InternalId;

        #endregion

        #region Properties

        /// <summary>
        /// Indicates whether this PublicKeyWithSignedMeterValue is null or empty.
        /// </summary>
        public readonly Boolean IsNullOrEmpty
            => InternalId.IsNullOrEmpty();

        /// <summary>
        /// Indicates whether this PublicKeyWithSignedMeterValue is NOT null or empty.
        /// </summary>
        public readonly Boolean IsNotNullOrEmpty
            => InternalId.IsNotNullOrEmpty();

        /// <summary>
        /// The length of the PublicKeyWithSignedMeterValue.
        /// </summary>
        public readonly UInt64 Length
            => (UInt64) (InternalId?.Length ?? 0);

        #endregion

        #region Constructor(s)

        /// <summary>
        /// Create a new PublicKeyWithSignedMeterValue based on the given text.
        /// </summary>
        /// <param name="Text">The text representation of a PublicKeyWithSignedMeterValue.</param>
        private PublicKeyWithSignedMeterValue(String Text)
        {
            this.InternalId = Text;
        }

        #endregion


        #region (private static) Register(Text)

        private static PublicKeyWithSignedMeterValue Register(String Text)

            => lookup.AddAndReturnValue(
                   Text,
                   new PublicKeyWithSignedMeterValue(Text)
               );

        #endregion


        #region (static) Parse   (Text)

        /// <summary>
        /// Parse the given string as a PublicKeyWithSignedMeterValue.
        /// </summary>
        /// <param name="Text">A text representation of a PublicKeyWithSignedMeterValue.</param>
        public static PublicKeyWithSignedMeterValue Parse(String Text)
        {

            if (TryParse(Text, out var publicKeyWithSignedMeterValue))
                return publicKeyWithSignedMeterValue;

            throw new ArgumentException($"Invalid text representation of a PublicKeyWithSignedMeterValue: '{Text}'!",
                                        nameof(Text));

        }

        #endregion

        #region (static) TryParse(Text)

        /// <summary>
        /// Try to parse the given text as a PublicKeyWithSignedMeterValue.
        /// </summary>
        /// <param name="Text">A text representation of a PublicKeyWithSignedMeterValue.</param>
        public static PublicKeyWithSignedMeterValue? TryParse(String Text)
        {

            if (TryParse(Text, out var publicKeyWithSignedMeterValue))
                return publicKeyWithSignedMeterValue;

            return null;

        }

        #endregion

        #region (static) TryParse(Text, out PublicKeyWithSignedMeterValue)

        /// <summary>
        /// Try to parse the given text as a PublicKeyWithSignedMeterValue.
        /// </summary>
        /// <param name="Text">A text representation of a PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue">The parsed PublicKeyWithSignedMeterValue.</param>
        public static Boolean TryParse(String Text, out PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue)
        {

            // Only the three values of the enumeration, in any case: nothing new is registered.
            if (Text is not null &&
                lookup.TryGetValue(Text.Trim(), out PublicKeyWithSignedMeterValue))
            {
                return true;
            }

            PublicKeyWithSignedMeterValue = default;
            return false;

        }

        #endregion

        #region Clone()

        /// <summary>
        /// Clone this PublicKeyWithSignedMeterValue.
        /// </summary>
        public PublicKeyWithSignedMeterValue Clone()

            => new (
                   InternalId.CloneString()
               );

        #endregion


        #region Static definitions

        /// <summary>
        /// The public key is never sent with a signed meter value.
        /// </summary>
        public static PublicKeyWithSignedMeterValue  Never                 { get; }
            = Register("Never");

        /// <summary>
        /// The public key is sent with the first signed meter value of a transaction.
        /// </summary>
        public static PublicKeyWithSignedMeterValue  OncePerTransaction    { get; }
            = Register("OncePerTransaction");

        /// <summary>
        /// The public key is sent with every signed meter value.
        /// </summary>
        public static PublicKeyWithSignedMeterValue  EveryMeterValue       { get; }
            = Register("EveryMeterValue");

        #endregion


        #region Operator overloading

        #region Operator == (PublicKeyWithSignedMeterValue1, PublicKeyWithSignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue1">A PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue2">Another PublicKeyWithSignedMeterValue.</param>
        /// <returns>true|false</returns>
        public static Boolean operator == (PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue1,
                                           PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue2)

            => PublicKeyWithSignedMeterValue1.Equals(PublicKeyWithSignedMeterValue2);

        #endregion

        #region Operator != (PublicKeyWithSignedMeterValue1, PublicKeyWithSignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue1">A PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue2">Another PublicKeyWithSignedMeterValue.</param>
        /// <returns>true|false</returns>
        public static Boolean operator != (PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue1,
                                           PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue2)

            => !PublicKeyWithSignedMeterValue1.Equals(PublicKeyWithSignedMeterValue2);

        #endregion

        #region Operator <  (PublicKeyWithSignedMeterValue1, PublicKeyWithSignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue1">A PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue2">Another PublicKeyWithSignedMeterValue.</param>
        /// <returns>true|false</returns>
        public static Boolean operator < (PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue1,
                                          PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue2)

            => PublicKeyWithSignedMeterValue1.CompareTo(PublicKeyWithSignedMeterValue2) < 0;

        #endregion

        #region Operator <= (PublicKeyWithSignedMeterValue1, PublicKeyWithSignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue1">A PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue2">Another PublicKeyWithSignedMeterValue.</param>
        /// <returns>true|false</returns>
        public static Boolean operator <= (PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue1,
                                           PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue2)

            => PublicKeyWithSignedMeterValue1.CompareTo(PublicKeyWithSignedMeterValue2) <= 0;

        #endregion

        #region Operator >  (PublicKeyWithSignedMeterValue1, PublicKeyWithSignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue1">A PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue2">Another PublicKeyWithSignedMeterValue.</param>
        /// <returns>true|false</returns>
        public static Boolean operator > (PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue1,
                                          PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue2)

            => PublicKeyWithSignedMeterValue1.CompareTo(PublicKeyWithSignedMeterValue2) > 0;

        #endregion

        #region Operator >= (PublicKeyWithSignedMeterValue1, PublicKeyWithSignedMeterValue2)

        /// <summary>
        /// Compares two instances of this object.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue1">A PublicKeyWithSignedMeterValue.</param>
        /// <param name="PublicKeyWithSignedMeterValue2">Another PublicKeyWithSignedMeterValue.</param>
        /// <returns>true|false</returns>
        public static Boolean operator >= (PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue1,
                                           PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue2)

            => PublicKeyWithSignedMeterValue1.CompareTo(PublicKeyWithSignedMeterValue2) >= 0;

        #endregion

        #endregion

        #region IComparable<PublicKeyWithSignedMeterValue> Members

        #region CompareTo(Object)

        /// <summary>
        /// Compares two PublicKeyWithSignedMeterValue.
        /// </summary>
        /// <param name="Object">A PublicKeyWithSignedMeterValue to compare with.</param>
        public Int32 CompareTo(Object? Object)

            => Object is PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue
                   ? CompareTo(PublicKeyWithSignedMeterValue)
                   : throw new ArgumentException("The given object is not a PublicKeyWithSignedMeterValue!",
                                                 nameof(Object));

        #endregion

        #region CompareTo(PublicKeyWithSignedMeterValue)

        /// <summary>
        /// Compares two PublicKeyWithSignedMeterValue.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue">A PublicKeyWithSignedMeterValue to compare with.</param>
        public Int32 CompareTo(PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue)

            => String.Compare(InternalId,
                              PublicKeyWithSignedMeterValue.InternalId,
                              StringComparison.OrdinalIgnoreCase);

        #endregion

        #endregion

        #region IEquatable<PublicKeyWithSignedMeterValue> Members

        #region Equals(Object)

        /// <summary>
        /// Compares two PublicKeyWithSignedMeterValue for equality.
        /// </summary>
        /// <param name="Object">A PublicKeyWithSignedMeterValue to compare with.</param>
        public override Boolean Equals(Object? Object)

            => Object is PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue &&
                   Equals(PublicKeyWithSignedMeterValue);

        #endregion

        #region Equals(PublicKeyWithSignedMeterValue)

        /// <summary>
        /// Compares two PublicKeyWithSignedMeterValue for equality.
        /// </summary>
        /// <param name="PublicKeyWithSignedMeterValue">A PublicKeyWithSignedMeterValue to compare with.</param>
        public Boolean Equals(PublicKeyWithSignedMeterValue PublicKeyWithSignedMeterValue)

            => String.Equals(InternalId,
                             PublicKeyWithSignedMeterValue.InternalId,
                             StringComparison.OrdinalIgnoreCase);

        #endregion

        #endregion

        #region (override) GetHashCode()

        /// <summary>
        /// Return the hash code of this object.
        /// </summary>
        public override Int32 GetHashCode()

            => InternalId?.ToLower().GetHashCode() ?? 0;

        #endregion

        #region (override) ToString()

        /// <summary>
        /// Return a text representation of this object.
        /// </summary>
        public override String ToString()

            => InternalId ?? "";

        #endregion

    }

}
