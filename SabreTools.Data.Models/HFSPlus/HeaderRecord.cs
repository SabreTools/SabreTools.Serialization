namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// B-tree header record (BTHeaderRec), the first record of the header node, 106 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#HeaderRecord"/>
    public sealed class HeaderRecord
    {
        /// <summary>
        /// Depth of the tree (treeDepth)
        /// </summary>
        public ushort Depth { get; set; }

        /// <summary>
        /// Node number of the root node (rootNode)
        /// </summary>
        public uint RootNode { get; set; }

        /// <summary>
        /// Number of leaf records (leafRecords)
        /// </summary>
        public uint LeafRecordCount { get; set; }

        /// <summary>
        /// Node number of the first leaf node (firstLeafNode)
        /// </summary>
        public uint FirstLeafNode { get; set; }

        /// <summary>
        /// Node number of the last leaf node (lastLeafNode)
        /// </summary>
        public uint LastLeafNode { get; set; }

        /// <summary>
        /// Size of a node in bytes (nodeSize)
        /// </summary>
        public ushort NodeSize { get; set; }

        /// <summary>
        /// Maximum length of a key (maxKeyLength)
        /// </summary>
        public ushort MaximumKeyLength { get; set; }

        /// <summary>
        /// Total number of nodes (totalNodes)
        /// </summary>
        public uint NodeCount { get; set; }

        /// <summary>
        /// Number of free nodes (freeNodes)
        /// </summary>
        public uint FreeNodeCount { get; set; }

        /// <summary>
        /// Reserved (reserved1)
        /// </summary>
        public ushort Reserved1 { get; set; }

        /// <summary>
        /// Clump size of the B-tree file, ignored (clumpSize)
        /// </summary>
        public uint ClumpSize { get; set; }

        /// <summary>
        /// Type of the B-tree (btreeType)
        /// </summary>
        public BTreeType BTreeType { get; set; }

        /// <summary>
        /// Comparison of the keys of the catalog of an HFSX volume (keyCompareType)
        /// </summary>
        public KeyCompareType KeyCompareType { get; set; }

        /// <summary>
        /// Attributes of the B-tree (attributes)
        /// </summary>
        public BTreeAttributes Attributes { get; set; }

        /// <summary>
        /// Reserved (reserved3), 16 values
        /// </summary>
        public uint[] Reserved3 { get; set; } = new uint[16];
    }
}
