namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Catalog folder or file thread record (HFSPlusCatalogThread)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogThreadRecord"/>
    public sealed class ThreadRecord : CatalogRecord
    {
        /// <summary>
        /// Reserved (reserved)
        /// </summary>
        public short Reserved { get; set; }

        /// <summary>
        /// Catalog node ID of the parent folder (parentID)
        /// </summary>
        public uint ParentID { get; set; }

        /// <summary>
        /// Name of the folder or file without its length field (nodeName)
        /// </summary>
        /// <remarks>UTF-16 code units in big-endian byte order</remarks>
        public byte[] Name { get; set; } = [];
    }
}
