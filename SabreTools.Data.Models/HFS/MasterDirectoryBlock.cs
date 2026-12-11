namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Master Directory Block (MDB), in logical block 2 of the volume
    /// </summary>
    /// <remarks>Dates are seconds since midnight, January 1, 1904, local time</remarks>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-102.html"/>
    public sealed class MasterDirectoryBlock
    {
        /// <summary>
        /// Volume signature (drSigWord), "BD"
        /// </summary>
        public ushort Signature { get; set; }

        /// <summary>
        /// Date and time of volume creation (drCrDate)
        /// </summary>
        public uint CreationDate { get; set; }

        /// <summary>
        /// Date and time of last modification (drLsMod)
        /// </summary>
        public uint ModificationDate { get; set; }

        /// <summary>
        /// Volume attributes (drAtrb)
        /// </summary>
        public ushort Attributes { get; set; }

        /// <summary>
        /// Number of files in the root directory (drNmFls)
        /// </summary>
        public ushort RootFileCount { get; set; }

        /// <summary>
        /// First logical block of the volume bitmap (drVBMSt)
        /// </summary>
        public ushort VolumeBitmapStart { get; set; }

        /// <summary>
        /// Start of the next allocation search (drAllocPtr)
        /// </summary>
        public ushort AllocationPointer { get; set; }

        /// <summary>
        /// Number of allocation blocks in the volume (drNmAlBlks)
        /// </summary>
        public ushort AllocationBlockCount { get; set; }

        /// <summary>
        /// Size of an allocation block in bytes, a multiple of 512 (drAlBlkSiz)
        /// </summary>
        public uint AllocationBlockSize { get; set; }

        /// <summary>
        /// Default clump size (drClpSiz)
        /// </summary>
        public uint ClumpSize { get; set; }

        /// <summary>
        /// Logical block of the first allocation block (drAlBlSt)
        /// </summary>
        public ushort AllocationBlockStart { get; set; }

        /// <summary>
        /// Next unused catalog node ID (drNxtCNID)
        /// </summary>
        public uint NextCatalogNodeID { get; set; }

        /// <summary>
        /// Number of unused allocation blocks (drFreeBks)
        /// </summary>
        public ushort FreeBlockCount { get; set; }

        /// <summary>
        /// Volume name (drVN), a length byte and up to 27 characters, 28 bytes
        /// </summary>
        public byte[] VolumeName { get; set; } = new byte[28];

        /// <summary>
        /// Date and time of last backup (drVolBkUp)
        /// </summary>
        public uint BackupDate { get; set; }

        /// <summary>
        /// Volume backup sequence number (drVSeqNum)
        /// </summary>
        public ushort BackupSequenceNumber { get; set; }

        /// <summary>
        /// Volume write count (drWrCnt)
        /// </summary>
        public uint WriteCount { get; set; }

        /// <summary>
        /// Clump size of the extents overflow file (drXTClpSiz)
        /// </summary>
        public uint ExtentsClumpSize { get; set; }

        /// <summary>
        /// Clump size of the catalog file (drCTClpSiz)
        /// </summary>
        public uint CatalogClumpSize { get; set; }

        /// <summary>
        /// Number of directories in the root directory (drNmRtDirs)
        /// </summary>
        public ushort RootDirectoryCount { get; set; }

        /// <summary>
        /// Number of files in the volume (drFilCnt)
        /// </summary>
        public uint FileCount { get; set; }

        /// <summary>
        /// Number of directories in the volume (drDirCnt)
        /// </summary>
        public uint DirectoryCount { get; set; }

        /// <summary>
        /// Information used by the Finder (drFndrInfo), 8 values
        /// </summary>
        public uint[] FinderInfo { get; set; } = new uint[8];

        /// <summary>
        /// Size of the volume cache (drVCSize)
        /// </summary>
        /// <remarks>Signature of an embedded HFS Plus volume (drEmbedSigWord) in an HFS wrapper</remarks>
        public ushort VolumeCacheSize { get; set; }

        /// <summary>
        /// Size of the volume bitmap cache (drVBMCSize)
        /// </summary>
        /// <remarks>First allocation block of an embedded HFS Plus volume (drEmbedExtent) in an HFS wrapper</remarks>
        public ushort VolumeBitmapCacheSize { get; set; }

        /// <summary>
        /// Size of the common volume cache (drCtlCSize)
        /// </summary>
        /// <remarks>Number of allocation blocks of an embedded HFS Plus volume (drEmbedExtent) in an HFS wrapper</remarks>
        public ushort CommonVolumeCacheSize { get; set; }

        /// <summary>
        /// Size of the extents overflow file in bytes (drXTFlSize)
        /// </summary>
        public uint ExtentsFileSize { get; set; }

        /// <summary>
        /// First extent record of the extents overflow file (drXTExtRec)
        /// </summary>
        public ExtentDescriptor[] ExtentsFileExtents { get; set; } = [];

        /// <summary>
        /// Size of the catalog file in bytes (drCTFlSize)
        /// </summary>
        public uint CatalogFileSize { get; set; }

        /// <summary>
        /// First extent record of the catalog file (drCTExtRec)
        /// </summary>
        public ExtentDescriptor[] CatalogFileExtents { get; set; } = [];
    }
}
