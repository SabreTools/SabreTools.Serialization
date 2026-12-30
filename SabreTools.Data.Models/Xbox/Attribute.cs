#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Xbox
{
    /// <summary>
    /// Extra attributes relating to package, in catalog.js
    /// </summary>
    public class Attribute
    {
        /// <summary>
        /// "supports4k":
        /// True if package supports 4K, false otherwise
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("supports4k", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("supports4k")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public bool? Supports4K { get; set; }

        /// <summary>
        /// "supportsHdr":
        /// True if package supports HDR, false otherwise
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("supportsHdr", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("supportsHdr")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public bool? SupportsHDR { get; set; }

        /// <summary>
        /// "isXboxOneXEnhanced":
        /// True if package is XboxOne X enhanced, false otherwise
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("isXboxOneXEnhanced", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("isXboxOneXEnhanced")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public bool? IsXboxOneXEnhanced { get; set; }
    }
}
