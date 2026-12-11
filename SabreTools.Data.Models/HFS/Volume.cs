namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Hierarchical File System (HFS, Mac OS Standard) volume
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-99.html"/>
    public sealed class Volume
    {
        /// <summary>
        /// Offset of the volume in the data, in bytes
        /// </summary>
        /// <remarks>This is not stored in the volume, it is the position of the data when the volume was read</remarks>
        public long VolumeOffset { get; set; }

        /// <summary>
        /// Boot blocks, logical blocks 0 and 1
        /// </summary>
        /// <remarks>1024 bytes</remarks>
        public byte[] BootBlocks { get; set; } = new byte[1024];

        /// <summary>
        /// Master Directory Block
        /// </summary>
        public MasterDirectoryBlock MasterDirectoryBlock { get; set; } = new();

        /// <summary>
        /// Header node of the extents overflow file
        /// </summary>
        /// <remarks>Node 0 of the file, kept even if it is no header node, then no leaf nodes are read</remarks>
        public HeaderNode? ExtentsHeaderNode { get; set; }

        /// <summary>
        /// Leaf nodes of the extents overflow file, from the first leaf node on
        /// </summary>
        /// <remarks>Each node is an <see cref="ExtentsLeafNode"/>, or a <see cref="GenericNode"/> if its records cannot be read</remarks>
        public Node[] ExtentsLeafNodes { get; set; } = [];

        /// <summary>
        /// Header node of the catalog file
        /// </summary>
        public HeaderNode? CatalogHeaderNode { get; set; }

        /// <summary>
        /// Leaf nodes of the catalog file, from the first leaf node on
        /// </summary>
        /// <remarks>Each node is a <see cref="CatalogLeafNode"/>, or a <see cref="GenericNode"/> if its records cannot be read</remarks>
        public Node[] CatalogLeafNodes { get; set; } = [];
    }
}
