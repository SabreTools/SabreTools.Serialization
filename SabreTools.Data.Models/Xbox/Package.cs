#if NET20 || NET35 || NET40 || NET452
using Newtonsoft.Json;
#else
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.Xbox
{
    /// <summary>
    /// Metadata about each package on disc, in catalog.js
    /// Packages are stored within /MSXC/
    /// </summary>
    public class Package
    {
        /// <summary>
        /// "packageName":
        /// Package name of variant
        /// Matches MSXC/<PackageName> and MSXC/Metdata/<PackageName>
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("packageName", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("packageName")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? PackageName { get; set; }

        /// <summary>
        /// "productId":
        /// Hex identifier for package Product ID
        /// Known Versions Present: 2.0, 2.1
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("productId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("productId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? ProductID { get; set; }

        /// <summary>
        /// "contentId":
        /// Hex content identifier
        /// Known Versions present: 2.0, 2.1
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("contentId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("contentId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? ContentID { get; set; }

        /// <summary>
        /// "xboxProductId":
        /// Hex product identifier
        /// Known Versions Present: 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("xboxProductId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("xboxProductId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? XboxProductID { get; set; }

        /// <summary>
        /// "oneStoreProductId":
        /// Partner Center Product ID
        /// 12 character uppercase alphanumeric
        /// Known Versions Present: 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("oneStoreProductId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("oneStoreProductId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? OneStoreProductID { get; set; }

        /// <summary>
        /// "allowedOneStoreProductIds":
        /// List of OneStoreProductID that this package is associated with
        /// Used for DLC packages only (Type = "Durable")
        /// Known Versions Present: 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("allowedOneStoreProductIds", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("allowedOneStoreProductIds")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string[]? AllowedOneStoreProductIDs { get; set; }

        /// <summary>
        /// "franchiseGameHubId":
        /// Hex identifier
        /// Optionally used to mark package as game hub
        /// Known Versions Present: 4.1
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("franchiseGameHubId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("franchiseGameHubId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? FranchiseGameHubID { get; set; }

        /// <summary>
        /// "associatedFranchiseGameHubId":
        /// Hex identifier
        /// Marks corresponding FranchiseGameHubID that this package is launched with
        /// Known Versions Present: 4.1
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("associatedFranchiseGameHubId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("associatedFranchiseGameHubId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? AssociatedFranchiseGameHubID { get; set; }

        /// <summary>
        /// "titleId":
        /// 8 hex character package Title ID
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("titleId", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("titleId")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? TitleID { get; set; }

        /// <summary>
        /// "titles"
        /// List of name of package for each locale
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("titles", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("titles")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Title[]? Titles { get; set; }

        /// <summary>
        /// "vui":
        /// List of Voice User Interface packages titles for each locale
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("vui", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("vui")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Title[]? VUI { get; set; }

        /// <summary>
        /// "images":
        /// List of paths to each image in MSXC/Metadata/<PackageName>/
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("images", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("images")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Image[]? Images { get; set; }

        /// <summary>
        /// "ratings":
        /// List of package age ratings for each relevant rating system
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("ratings", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("ratings")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Rating[]? Ratings { get; set; }

        /// <summary>
        /// "attributes":
        /// Extra attributes associated with this package
        /// Known Versions Present: 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("attributes", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("attributes")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Attribute[]? Attributes { get; set; }

        /// <summary>
        /// "variants":
        /// Alternative packages
        /// Known Versions Present: 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("variants", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("variants")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public Package[]? Variants { get; set; }

        /// <summary>
        /// "generation":
        /// Console generation the package is for
        /// Known values: "8" (XboxOne), "9" (Xbox Series X|S)
        /// Known Versions Present: 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("generation", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("generation")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Generation { get; set; }

        /// <summary>
        /// "size":
        /// Size of package in bytes
        /// Known Versions Present: 2.0, 2.1
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("size", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("size")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
#endif
        public long? Size { get; set; }

        /// <summary>
        /// "type":
        /// Package Type
        /// Known values: "Game" (Game package), "Durable" (DLC package)
        /// Known Versions Present: 2.0, 2.1, 4.0
        /// </summary>
#if NET20 || NET35 || NET40 || NET452
        [JsonProperty("type", NullValueHandling = NullValueHandling.Ignore)]
#else
        [JsonPropertyName("type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
#endif
        public string? Type { get; set; }
    }
}
