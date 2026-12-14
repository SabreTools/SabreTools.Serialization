namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// HFS Plus (Mac OS Extended) constant values
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html"/>
    public static class Constants
    {
        /// <summary>
        /// Offset of the volume header from the start of the volume
        /// </summary>
        public const int VolumeHeaderOffset = 1024;

        /// <summary>
        /// Size of the volume header
        /// </summary>
        public const int VolumeHeaderSize = 512;

        /// <summary>
        /// Volume header signature of an HFS Plus volume (kHFSPlusSigWord), "H+"
        /// </summary>
        public const ushort Signature = 0x482B;

        /// <summary>
        /// Volume header signature of an HFSX volume (kHFSXSigWord), "HX"
        /// </summary>
        public const ushort HFSXSignature = 0x4858;

        /// <summary>
        /// Volume format version of an HFS Plus volume (kHFSPlusVersion)
        /// </summary>
        public const ushort Version = 4;

        /// <summary>
        /// Volume format version of an HFSX volume (kHFSXVersion)
        /// </summary>
        public const ushort HFSXVersion = 5;

        /// <summary>
        /// Smallest size of a B-tree node
        /// </summary>
        public const int MinimumNodeSize = 512;

        /// <summary>
        /// Largest size of a B-tree node
        /// </summary>
        public const int MaximumNodeSize = 32768;

        /// <summary>
        /// Number of extent descriptors in an extent record
        /// </summary>
        public const int ExtentRecordLength = 8;

        /// <summary>
        /// Maximum length of a file or folder name in UTF-16 code units
        /// </summary>
        public const int MaximumNameLength = 255;

        /// <summary>
        /// Size of the data of a folder record (HFSPlusCatalogFolder)
        /// </summary>
        public const int FolderRecordSize = 88;

        /// <summary>
        /// Size of the data of a file record (HFSPlusCatalogFile)
        /// </summary>
        public const int FileRecordSize = 248;

        /// <summary>
        /// Size of the data of a thread record with an empty name (HFSPlusCatalogThread), as the record stores only
        /// the characters of the name in use
        /// </summary>
        public const int ThreadRecordMinimumSize = 10;

        /// <summary>
        /// Catalog node ID of the parent of the root folder (kHFSRootParentID)
        /// </summary>
        public const uint RootParentID = 1;

        /// <summary>
        /// Catalog node ID of the root folder (kHFSRootFolderID)
        /// </summary>
        public const uint RootFolderID = 2;

        /// <summary>
        /// Catalog node ID of the extents overflow file (kHFSExtentsFileID)
        /// </summary>
        public const uint ExtentsFileID = 3;

        /// <summary>
        /// Catalog node ID of the catalog file (kHFSCatalogFileID)
        /// </summary>
        public const uint CatalogFileID = 4;

        /// <summary>
        /// Catalog node ID of the bad block file (kHFSBadBlockFileID)
        /// </summary>
        public const uint BadBlockFileID = 5;

        /// <summary>
        /// Catalog node ID of the allocation file (kHFSAllocationFileID)
        /// </summary>
        public const uint AllocationFileID = 6;

        /// <summary>
        /// Catalog node ID of the startup file (kHFSStartupFileID)
        /// </summary>
        public const uint StartupFileID = 7;

        /// <summary>
        /// Catalog node ID of the attributes file (kHFSAttributesFileID)
        /// </summary>
        public const uint AttributesFileID = 8;

        /// <summary>
        /// Owner flag of a compressed file (UF_COMPRESSED), whose contents are in its attributes or its resource fork
        /// </summary>
        /// <see href="https://github.com/apple-oss-distributions/xnu/blob/main/bsd/sys/stat.h"/>
        public const byte CompressedOwnerFlag = 0x20;

        /// <summary>
        /// File type of a hard link file (kHardLinkFileType), "hlnk"
        /// </summary>
        public const uint HardLinkFileType = 0x686C6E6B;

        /// <summary>
        /// Creator of a hard link file (kHFSPlusCreator), "hfs+"
        /// </summary>
        public const uint HardLinkCreator = 0x6866732B;

        /// <summary>
        /// Prefix of the name of an indirect node file in the metadata folder
        /// </summary>
        public const string IndirectNodePrefix = "iNode";

        /// <summary>
        /// Name of the metadata folder for hard links in the root folder, four null characters and "HFS+ Private Data"
        /// </summary>
        public const string MetadataFolderName = "\0\0\0\0HFS+ Private Data";
    }
}
