namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Leaf node of the catalog file
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogFile"/>
    public sealed class CatalogLeafNode : HFS.Node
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
