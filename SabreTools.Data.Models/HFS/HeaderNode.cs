namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Header node, node 0 of a B*-tree file
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-104.html"/>
    public sealed class HeaderNode
    {
        /// <summary>
        /// Node descriptor
        /// </summary>
        public NodeDescriptor Descriptor { get; set; } = new();

        /// <summary>
        /// Header record, the first record
        /// </summary>
        public HeaderRecord HeaderRecord { get; set; } = new();

        /// <summary>
        /// Second record, reserved for use by the File Manager
        /// </summary>
        /// <remarks>128 bytes</remarks>
        public byte[] ReservedRecord { get; set; } = new byte[128];

        /// <summary>
        /// Map record, the third record, a bitmap of the nodes in use
        /// </summary>
        /// <remarks>256 bytes</remarks>
        public byte[] MapRecord { get; set; } = new byte[256];

        /// <summary>
        /// Offsets of the three records and of the free space, in record order
        /// </summary>
        /// <remarks>Stored from the end of the node backwards</remarks>
        public ushort[] RecordOffsets { get; set; } = new ushort[4];
    }
}
