namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Key of a catalog record (HFSPlusCatalogKey)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogFile"/>
    public sealed class CatalogKey
    {
        /// <summary>
        /// Length of the key after this field (keyLength)
        /// </summary>
        public ushort KeyLength { get; set; }

        /// <summary>
        /// Catalog node ID of the parent folder, or of the file or folder itself for thread records (parentID)
        /// </summary>
        public uint ParentID { get; set; }

        /// <summary>
        /// Name of the file or folder without its length field (nodeName), empty for thread records
        /// </summary>
        /// <remarks>UTF-16 code units in big-endian byte order, fully decomposed and in canonical order</remarks>
        public byte[] Name { get; set; } = [];

        /// <summary>
        /// Bytes after the name up to the record data, the rest of the key and the pad byte to an even offset
        /// </summary>
        public byte[] Padding { get; set; } = [];
    }
}
