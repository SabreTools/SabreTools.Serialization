namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Leaf node of the catalog file
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-105.html"/>
    public sealed class CatalogLeafNode : Node
    {
        /// <summary>
        /// Leaf records, in key order
        /// </summary>
        public CatalogRecord[] Records { get; set; } = [];

        /// <summary>
        /// Free space, the bytes between the last record and the record offsets
        /// </summary>
        public byte[] FreeSpace { get; set; } = [];
    }
}
