namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Size and first extents of a fork (HFSPlusForkData), 80 bytes
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#ForkDataStructure"/>
    public sealed class ForkData
    {
        /// <summary>
        /// Size of the fork in bytes (logicalSize)
        /// </summary>
        public ulong LogicalSize { get; set; }

        /// <summary>
        /// Clump size of the fork (clumpSize)
        /// </summary>
        public uint ClumpSize { get; set; }

        /// <summary>
        /// Number of allocation blocks of the fork (totalBlocks)
        /// </summary>
        public uint TotalBlocks { get; set; }

        /// <summary>
        /// First extent record of the fork, 8 extent descriptors (extents)
        /// </summary>
        public ExtentDescriptor[] Extents { get; set; } = [];
    }
}
