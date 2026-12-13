namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Header node, node 0 of a B-tree file
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#HeaderNode"/>
    public sealed class HeaderNode
    {
        /// <summary>
        /// Node descriptor
        /// </summary>
        public HFS.NodeDescriptor Descriptor { get; set; } = new();

        /// <summary>
        /// Header record, the first record
        /// </summary>
        public HeaderRecord HeaderRecord { get; set; } = new();

        /// <summary>
        /// User data record, the second record, unused in the catalog and extents overflow files
        /// </summary>
        /// <remarks>128 bytes</remarks>
        public byte[] UserDataRecord { get; set; } = new byte[128];

        /// <summary>
        /// Map record, the third record, a bitmap of the nodes in use
        /// </summary>
        /// <remarks>The rest of the node before the record offsets, 256 bytes less than the size of the node</remarks>
        public byte[] MapRecord { get; set; } = [];

        /// <summary>
        /// Offsets of the three records and of the free space, in record order
        /// </summary>
        /// <remarks>Stored from the end of the node backwards</remarks>
        public ushort[] RecordOffsets { get; set; } = new ushort[4];
    }
}
