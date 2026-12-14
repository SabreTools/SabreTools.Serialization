namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// B*-tree header record (BTHdrRec), the first record of the header node
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-104.html"/>
    public sealed class HeaderRecord
    {
        /// <summary>
        /// Depth of the tree (bthDepth)
        /// </summary>
        public ushort Depth { get; set; }

        /// <summary>
        /// Node number of the root node (bthRoot)
        /// </summary>
        public uint RootNode { get; set; }

        /// <summary>
        /// Number of leaf records (bthNRecs)
        /// </summary>
        public uint LeafRecordCount { get; set; }

        /// <summary>
        /// Node number of the first leaf node (bthFNode)
        /// </summary>
        public uint FirstLeafNode { get; set; }

        /// <summary>
        /// Node number of the last leaf node (bthLNode)
        /// </summary>
        public uint LastLeafNode { get; set; }

        /// <summary>
        /// Size of a node in bytes (bthNodeSize)
        /// </summary>
        public ushort NodeSize { get; set; }

        /// <summary>
        /// Maximum length of a key (bthKeyLen)
        /// </summary>
        public ushort MaximumKeyLength { get; set; }

        /// <summary>
        /// Total number of nodes (bthNNodes)
        /// </summary>
        public uint NodeCount { get; set; }

        /// <summary>
        /// Number of free nodes (bthFree)
        /// </summary>
        public uint FreeNodeCount { get; set; }

        /// <summary>
        /// Reserved (bthResv), 76 bytes
        /// </summary>
        public byte[] Reserved { get; set; } = new byte[76];
    }
}
