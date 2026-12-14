namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Extent descriptor (ExtDescriptor), a run of allocation blocks
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-106.html"/>
    public sealed class ExtentDescriptor
    {
        /// <summary>
        /// First allocation block (xdrStABN)
        /// </summary>
        public ushort StartBlock { get; set; }

        /// <summary>
        /// Number of allocation blocks (xdrNumABlks)
        /// </summary>
        public ushort BlockCount { get; set; }
    }
}
