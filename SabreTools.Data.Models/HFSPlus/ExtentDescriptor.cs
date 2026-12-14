namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Extent descriptor (HFSPlusExtentDescriptor), a run of allocation blocks
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#ForkDataStructure"/>
    public sealed class ExtentDescriptor
    {
        /// <summary>
        /// First allocation block (startBlock)
        /// </summary>
        public uint StartBlock { get; set; }

        /// <summary>
        /// Number of allocation blocks (blockCount)
        /// </summary>
        public uint BlockCount { get; set; }
    }
}
