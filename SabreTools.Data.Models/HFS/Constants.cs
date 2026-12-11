namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Hierarchical File System (HFS) constant values
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-99.html"/>
    public static class Constants
    {
        /// <summary>
        /// Size of a logical block
        /// </summary>
        public const int LogicalBlockSize = 512;

        /// <summary>
        /// Offset of the Master Directory Block from the start of the volume (logical block 2)
        /// </summary>
        public const int MasterDirectoryBlockOffset = 1024;

        /// <summary>
        /// Size of the Master Directory Block
        /// </summary>
        public const int MasterDirectoryBlockSize = 162;

        /// <summary>
        /// Master Directory Block signature (drSigWord), "BD"
        /// </summary>
        public const ushort Signature = 0x4244;

        /// <summary>
        /// Signature of an HFS Plus volume embedded in an HFS volume (drEmbedSigWord), "H+"
        /// </summary>
        public const ushort EmbeddedHFSPlusSignature = 0x482B;

        /// <summary>
        /// Size of a B*-tree node
        /// </summary>
        public const int NodeSize = 512;

        /// <summary>
        /// Size of a node descriptor
        /// </summary>
        public const int NodeDescriptorSize = 14;

        /// <summary>
        /// Maximum length of a file or directory name
        /// </summary>
        public const int MaximumNameLength = 31;

        /// <summary>
        /// Number of extent descriptors in an extent record
        /// </summary>
        public const int ExtentRecordLength = 3;

        /// <summary>
        /// Catalog node ID of the parent of the root directory (fsRtParID)
        /// </summary>
        public const uint RootParentID = 1;

        /// <summary>
        /// Catalog node ID of the root directory (fsRtDirID)
        /// </summary>
        public const uint RootDirectoryID = 2;

        /// <summary>
        /// File number of the extents overflow file
        /// </summary>
        public const uint ExtentsFileID = 3;

        /// <summary>
        /// File number of the catalog file
        /// </summary>
        public const uint CatalogFileID = 4;

        /// <summary>
        /// File number of the bad block file
        /// </summary>
        public const uint BadBlockFileID = 5;
    }
}
