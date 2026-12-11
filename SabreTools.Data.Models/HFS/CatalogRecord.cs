#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Catalog leaf record (CatDataRec) with its key
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(DirectoryRecord))]
    [JsonDerivedType(typeof(FileRecord))]
    [JsonDerivedType(typeof(ThreadRecord))]
#endif
    public abstract class CatalogRecord
    {
        /// <summary>
        /// Key of the record
        /// </summary>
        public CatalogKey Key { get; set; } = new();

        /// <summary>
        /// Type of the record (cdrType)
        /// </summary>
        public CatalogRecordType RecordType { get; set; }

        /// <summary>
        /// Reserved (cdrResrv2)
        /// </summary>
        public byte Reserved { get; set; }
    }
}
