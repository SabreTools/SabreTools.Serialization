using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
using JsonPropertyNameAttribute = Newtonsoft.Json.JsonPropertyAttribute;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Metadata.DatItems.Formats
{
    /// <summary>
    /// Represents the OpenMSX original value
    /// </summary>
#if NET20 || NET35 || NET40 || NET452
    [JsonObject("original")]
#endif
    [XmlRoot("original")]
    public sealed class Original
    {
        #region Properties

        [JsonPropertyName("content"), XmlElement("content")]
        public string? Content
        {
            get => _internal.Content;
            set => _internal.Content = value;
        }

        /// <inheritdoc cref="DatItem.ItemType">/>
        public Data.Models.Metadata.ItemType ItemType
            => Data.Models.Metadata.ItemType.Original;

        [JsonPropertyName("value"), XmlElement("value")]
        public bool? Value
        {
            get => _internal.Value;
            set => _internal.Value = value;
        }

        #endregion

        /// <summary>
        /// Internal Original model
        /// </summary>
        [JsonIgnore]
        private readonly Data.Models.Metadata.Original _internal = new();
    }
}
