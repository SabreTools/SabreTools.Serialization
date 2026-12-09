using System;
using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#endif

namespace SabreTools.Data.Models.Metadata
{
#if NET20 || NET35 || NET40 || NET452
    [JsonObject("blank")]
#endif
    [XmlRoot("blank")]
    public class Blank : DatItem, ICloneable, IEquatable<Blank>
    {
        public Blank() => ItemType = ItemType.Blank;

        /// <inheritdoc/>
        public object Clone() => new Blank();

        /// <inheritdoc/>
        public bool Equals(Blank? other) => other is not null;
    }
}
