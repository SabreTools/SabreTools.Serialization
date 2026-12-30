#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Xbox
{
    /// <summary>
    /// List of image files associated with a package in catalog.js
    /// </summary>
    public class Image
    {
        /// <summary>
        /// "size":
        /// String representing image size
        /// Known values: "100x100", "208x208", "480x480"
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("size", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("size")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Size { get; set; }

        /// <summary>
        /// "image":
        /// File name of image within MSXC/Metadata/<PackageName>/
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("image", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("image")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Name { get; set; }
    }
}
