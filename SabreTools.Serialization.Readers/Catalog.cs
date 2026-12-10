using System.IO;
using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
#endif

namespace SabreTools.Serialization.Readers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    /// <summary>
    /// Generic serialization context
    /// </summary>
    [JsonSerializable(typeof(Data.Models.Xbox.Catalog))]
    [JsonSourceGenerationOptions(WriteIndented = true)]
    internal partial class DataModelsXboxCatalogReaderContext : JsonSerializerContext { }
#endif

    public class Catalog : JsonFile<Data.Models.Xbox.Catalog>
    {
        #region Serialization Context

#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
        /// <summary>
        /// Type info for the serializing type
        /// </summary>
        internal override JsonTypeInfo<Data.Models.Xbox.Catalog> GetTypeInfo()
            => DataModelsXboxCatalogReaderContext.Default.Catalog;
#endif

        #endregion

        #region IByteReader

        /// <remarks>Catalog.js file is encoded as UTF-16 LE</remarks>
        public override Data.Models.Xbox.Catalog? Deserialize(byte[]? data, int offset)
            => Deserialize(data, offset, new UnicodeEncoding());

        #endregion

        #region IFileReader

        /// <remarks>Catalog.js file is encoded as UTF-16 LE</remarks>
        public override Data.Models.Xbox.Catalog? Deserialize(string? path)
            => Deserialize(path, new UnicodeEncoding());

        #endregion

        #region IStreamReader

        /// <remarks>Catalog.js file is encoded as UTF-16 LE</remarks>
        public override Data.Models.Xbox.Catalog? Deserialize(Stream? data)
            => Deserialize(data, new UnicodeEncoding());

        #endregion
    }
}
