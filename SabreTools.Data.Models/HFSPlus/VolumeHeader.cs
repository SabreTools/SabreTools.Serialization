namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Volume header (HFSPlusVolumeHeader), 1024 bytes from the start of the volume
    /// </summary>
    /// <remarks>
    /// The creation date is in local time, the other dates are in GMT, all as seconds since midnight, January 1, 1904
    /// </remarks>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#VolumeHeader"/>
    public sealed class VolumeHeader
    {
        /// <summary>
        /// Volume signature (signature), "H+" for HFS Plus or "HX" for HFSX
        /// </summary>
        public ushort Signature { get; set; }

        /// <summary>
        /// Version of the volume format (version), 4 for HFS Plus or 5 for HFSX
        /// </summary>
        public ushort Version { get; set; }

        /// <summary>
        /// Volume attributes (attributes)
        /// </summary>
        public VolumeAttributes Attributes { get; set; }

        /// <summary>
        /// Signature of the implementation that last mounted the volume for writing (lastMountedVersion)
        /// </summary>
        /// <remarks>4 bytes, such as "8.10" for Mac OS 8.1 to 9.2.2, "10.0" for Mac OS X, or "HFSJ" for a journaled volume in Mac OS X</remarks>
        public byte[] LastMountedVersion { get; set; } = new byte[4];

        /// <summary>
        /// Allocation block of the journal info block (journalInfoBlock)
        /// </summary>
        public uint JournalInfoBlock { get; set; }

        /// <summary>
        /// Date and time of volume creation (createDate)
        /// </summary>
        public uint CreationDate { get; set; }

        /// <summary>
        /// Date and time of last modification (modifyDate)
        /// </summary>
        public uint ModificationDate { get; set; }

        /// <summary>
        /// Date and time of last backup (backupDate)
        /// </summary>
        public uint BackupDate { get; set; }

        /// <summary>
        /// Date and time of last consistency check (checkedDate)
        /// </summary>
        public uint CheckedDate { get; set; }

        /// <summary>
        /// Number of files on the volume, without the special files (fileCount)
        /// </summary>
        public uint FileCount { get; set; }

        /// <summary>
        /// Number of folders on the volume, without the root folder (folderCount)
        /// </summary>
        public uint FolderCount { get; set; }

        /// <summary>
        /// Size of an allocation block in bytes (blockSize)
        /// </summary>
        public uint BlockSize { get; set; }

        /// <summary>
        /// Number of allocation blocks on the volume (totalBlocks)
        /// </summary>
        public uint TotalBlocks { get; set; }

        /// <summary>
        /// Number of unused allocation blocks (freeBlocks)
        /// </summary>
        public uint FreeBlocks { get; set; }

        /// <summary>
        /// Allocation block to start the search for free blocks at (nextAllocation)
        /// </summary>
        public uint NextAllocation { get; set; }

        /// <summary>
        /// Default clump size of resource forks in bytes (rsrcClumpSize)
        /// </summary>
        public uint ResourceClumpSize { get; set; }

        /// <summary>
        /// Default clump size of data forks in bytes (dataClumpSize)
        /// </summary>
        public uint DataClumpSize { get; set; }

        /// <summary>
        /// Next unused catalog node ID (nextCatalogID)
        /// </summary>
        public uint NextCatalogID { get; set; }

        /// <summary>
        /// Number of times the volume was mounted for writing (writeCount)
        /// </summary>
        public uint WriteCount { get; set; }

        /// <summary>
        /// Text encodings used in the names of the volume, one bit per encoding (encodingsBitmap)
        /// </summary>
        public ulong EncodingsBitmap { get; set; }

        /// <summary>
        /// Information used by the Finder (finderInfo), 8 values
        /// </summary>
        public uint[] FinderInfo { get; set; } = new uint[8];

        /// <summary>
        /// Fork of the allocation file (allocationFile)
        /// </summary>
        public ForkData AllocationFile { get; set; } = new();

        /// <summary>
        /// Fork of the extents overflow file (extentsFile)
        /// </summary>
        public ForkData ExtentsFile { get; set; } = new();

        /// <summary>
        /// Fork of the catalog file (catalogFile)
        /// </summary>
        public ForkData CatalogFile { get; set; } = new();

        /// <summary>
        /// Fork of the attributes file (attributesFile)
        /// </summary>
        public ForkData AttributesFile { get; set; } = new();

        /// <summary>
        /// Fork of the startup file (startupFile)
        /// </summary>
        public ForkData StartupFile { get; set; } = new();
    }
}
