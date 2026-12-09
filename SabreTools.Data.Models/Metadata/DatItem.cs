using System.Xml.Serialization;
#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Metadata
{
    /// <summary>
    /// Format-agnostic representation of item data
    /// </summary>
    public abstract class DatItem
    {
        /// <summary>
        /// Quick accessor to item type
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("itemtype", DefaultValueHandling = DefaultValueHandling.Ignore)]
#else
        [JsonPropertyName("itemtype"), JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
#endif
        [XmlElement("itemtype")]
        public ItemType ItemType { get; protected set; }
    }
}
