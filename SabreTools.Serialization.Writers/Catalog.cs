using System.IO;
using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
#endif

namespace SabreTools.Serialization.Writers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    /// <summary>
    /// Generic serialization context
    /// </summary>
    [JsonSerializable(typeof(Data.Models.Xbox.Catalog))]
    [JsonSourceGenerationOptions(WriteIndented = true)]
    internal partial class DataModelsXboxCatalogWriterContext : JsonSerializerContext { }
#endif

    public class Catalog : JsonFile<Data.Models.Xbox.Catalog>
    {
        #region Serialization Context

#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
        /// <summary>
        /// Type info for the serializing type
        /// </summary>
        internal override JsonTypeInfo<Data.Models.Xbox.Catalog> GetTypeInfo()
            => DataModelsXboxCatalogWriterContext.Default.Catalog;
#endif

        #endregion

        /// <remarks>Catalog.js file is encoded as UTF-16 LE</remarks>
        public override Stream? SerializeStream(Data.Models.Xbox.Catalog? obj)
            => Serialize(obj, new UnicodeEncoding());
    }
}
