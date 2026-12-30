#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Xbox
{
    /// <summary>
    /// Package Title for each locale, for catalog.js
    /// </summary>
    public class Title
    {
        /// <summary>
        /// "locale":
        /// String representing locale that this title is in
        /// Known values: "default", "en", "de", "fr", "ar", "zh-hans",
        ///     "zh-hant", "zh-TW", "zh-HK", "zh-CN", "zh-SG", etc
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("locale", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("locale")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Locale { get; set; }

        /// <summary>
        /// "title":
        /// Package title
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("title", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("title")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Name { get; set; }
    }
}
