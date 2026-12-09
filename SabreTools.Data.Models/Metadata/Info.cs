using System;
using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#endif

namespace SabreTools.Data.Models.Metadata
{
#if NET20 || NET35 || NET40 || NET452
    [JsonObject("info")]
#endif
    [XmlRoot("info")]
    public class Info : DatItem, ICloneable, IEquatable<Info>
    {
        #region Properties

        public string? Name { get; set; }

        public string? Value { get; set; }

        #endregion

        public Info() => ItemType = ItemType.Info;

        /// <inheritdoc/>
        public object Clone()
        {
            var obj = new Info();

            obj.Name = Name;
            obj.Value = Value;

            return obj;
        }

        /// <inheritdoc/>
        public bool Equals(Info? other)
        {
            // Null never matches
            if (other is null)
                return false;

            // Properties
            if ((Name is null) ^ (other.Name is null))
                return false;
            else if (Name is not null && !Name.Equals(other.Name, StringComparison.OrdinalIgnoreCase))
                return false;

            if ((Value is null) ^ (other.Value is null))
                return false;
            else if (Value is not null && !Value.Equals(other.Value, StringComparison.OrdinalIgnoreCase))
                return false;

            return true;
        }
    }
}
