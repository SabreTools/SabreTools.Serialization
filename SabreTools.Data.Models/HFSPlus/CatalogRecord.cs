#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Catalog leaf record with its key
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogFile"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonDerivedType(typeof(FileRecord))]
    [JsonDerivedType(typeof(FolderRecord))]
    [JsonDerivedType(typeof(ThreadRecord))]
#endif
    public abstract class CatalogRecord
    {
        /// <summary>
        /// Key of the record
        /// </summary>
        public CatalogKey Key { get; set; } = new();

        /// <summary>
        /// Type of the record (recordType)
        /// </summary>
        public CatalogRecordType RecordType { get; set; }
    }
}
