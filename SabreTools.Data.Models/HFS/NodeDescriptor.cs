namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Node descriptor (NodeDescriptor), at the start of every B*-tree node
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-104.html"/>
    public sealed class NodeDescriptor
    {
        /// <summary>
        /// Next node of the same type and level (ndFLink)
        /// </summary>
        public uint ForwardLink { get; set; }

        /// <summary>
        /// Previous node of the same type and level (ndBLink)
        /// </summary>
        public uint BackwardLink { get; set; }

        /// <summary>
        /// Type of the node (ndType)
        /// </summary>
        public NodeType Type { get; set; }

        /// <summary>
        /// Level of the node, 1 for leaf nodes (ndNHeight)
        /// </summary>
        public byte Height { get; set; }

        /// <summary>
        /// Number of records in the node (ndNRecs)
        /// </summary>
        public ushort RecordCount { get; set; }

        /// <summary>
        /// Reserved (ndResv2)
        /// </summary>
        public ushort Reserved { get; set; }
    }
}
