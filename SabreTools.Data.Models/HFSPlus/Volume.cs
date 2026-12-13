namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// HFS Plus (Mac OS Extended) or HFSX volume
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html"/>
    public sealed class Volume
    {
        /// <summary>
        /// Offset of the volume in the data, in bytes
        /// </summary>
        /// <remarks>This is not stored in the volume, it is the position of the data when the volume was read</remarks>
        public long VolumeOffset { get; set; }

        /// <summary>
        /// Boot blocks, the first 1024 bytes of the volume
        /// </summary>
        public byte[] BootBlocks { get; set; } = new byte[1024];

        /// <summary>
        /// Volume header
        /// </summary>
        public VolumeHeader VolumeHeader { get; set; } = new();

        /// <summary>
        /// Header node of the extents overflow file
        /// </summary>
        /// <remarks>Node 0 of the file, kept even if it is no header node, then no leaf nodes are read</remarks>
        public HeaderNode? ExtentsHeaderNode { get; set; }

        /// <summary>
        /// Leaf nodes of the extents overflow file, from the first leaf node on
        /// </summary>
        /// <remarks>Each node is an <see cref="ExtentsLeafNode"/>, or a <see cref="HFS.GenericNode"/> if its records cannot be read</remarks>
        public HFS.Node[] ExtentsLeafNodes { get; set; } = [];

        /// <summary>
        /// Header node of the catalog file
        /// </summary>
        public HeaderNode? CatalogHeaderNode { get; set; }

        /// <summary>
        /// Leaf nodes of the catalog file, from the first leaf node on
        /// </summary>
        /// <remarks>Each node is a <see cref="CatalogLeafNode"/>, or a <see cref="HFS.GenericNode"/> if its records cannot be read</remarks>
        public HFS.Node[] CatalogLeafNodes { get; set; } = [];
    }
}
