#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Xbox
{
    /// <summary>
    /// Package rating for each rating system, in catalog.js
    /// </summary>
    public class Rating
    {
        /// <summary>
        /// "system":
        /// Name of rating system
        /// Known values: COB-AU, PEGI, PCBP, USK, China, CERO, ESRB, GCAM, CSRR,
        ///     COB, DJCTQ, GRB, OFLC, OFLC-NZ, PEGIPortugal, FPB, Microsoft
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("system", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("system")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? System { get; set; }

        /// <summary>
        /// "value":
        /// String representing rating value, depends on rating system
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("value", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("value")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Value { get; set; }
    }
}
