using System;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json.Serialization;
#endif

namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Volume attributes (attributes)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#VolumeAttributes"/>
    [Flags]
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<VolumeAttributes>))]
#endif
    public enum VolumeAttributes : uint
    {
        /// <summary>
        /// No attributes
        /// </summary>
        NONE = 0x00000000,

        /// <summary>
        /// Write-protected by the hardware (kHFSVolumeHardwareLockBit)
        /// </summary>
        HARDWARE_LOCK = 0x00000080,

        /// <summary>
        /// Unmounted cleanly (kHFSVolumeUnmountedBit)
        /// </summary>
        UNMOUNTED = 0x00000100,

        /// <summary>
        /// Bad blocks are in the extents overflow file (kHFSVolumeSparedBlocksBit)
        /// </summary>
        SPARED_BLOCKS = 0x00000200,

        /// <summary>
        /// Blocks do not need to be cached (kHFSVolumeNoCacheRequiredBit)
        /// </summary>
        NO_CACHE_REQUIRED = 0x00000400,

        /// <summary>
        /// Mounted for writing, cleared when unmounted (kHFSBootVolumeInconsistentBit)
        /// </summary>
        BOOT_VOLUME_INCONSISTENT = 0x00000800,

        /// <summary>
        /// Catalog node IDs have wrapped around and are reused (kHFSCatalogNodeIDsReusedBit)
        /// </summary>
        CATALOG_NODE_IDS_REUSED = 0x00001000,

        /// <summary>
        /// Journaled, the journal is described by the journal info block (kHFSVolumeJournaledBit)
        /// </summary>
        JOURNALED = 0x00002000,

        /// <summary>
        /// Write-protected by software (kHFSVolumeSoftwareLockBit)
        /// </summary>
        SOFTWARE_LOCK = 0x00008000,
    }

    /// <summary>
    /// Type of a catalog record (recordType)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#CatalogFile"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<CatalogRecordType>))]
#endif
    public enum CatalogRecordType : short
    {
        /// <summary>
        /// Folder record (kHFSPlusFolderRecord)
        /// </summary>
        FOLDER = 0x0001,

        /// <summary>
        /// File record (kHFSPlusFileRecord)
        /// </summary>
        FILE = 0x0002,

        /// <summary>
        /// Folder thread record (kHFSPlusFolderThreadRecord)
        /// </summary>
        FOLDER_THREAD = 0x0003,

        /// <summary>
        /// File thread record (kHFSPlusFileThreadRecord)
        /// </summary>
        FILE_THREAD = 0x0004,
    }

    /// <summary>
    /// Flags of a file or folder record (flags)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#FileFlags"/>
    [Flags]
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<CatalogRecordFlags>))]
#endif
    public enum CatalogRecordFlags : ushort
    {
        /// <summary>
        /// No flags
        /// </summary>
        NONE = 0x0000,

        /// <summary>
        /// The file is locked and cannot be written (kHFSFileLockedMask)
        /// </summary>
        FILE_LOCKED = 0x0001,

        /// <summary>
        /// The file has a thread record, always set for HFS Plus files (kHFSThreadExistsMask)
        /// </summary>
        THREAD_EXISTS = 0x0002,
    }

    /// <summary>
    /// Type of a B-tree (btreeType)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#HeaderRecord"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<BTreeType>))]
#endif
    public enum BTreeType : byte
    {
        /// <summary>
        /// Control file of the volume, such as the catalog or the extents overflow file (kHFSBTreeType)
        /// </summary>
        HFS = 0,

        /// <summary>
        /// First user B-tree type (kUserBTreeType)
        /// </summary>
        USER = 128,

        /// <summary>
        /// Reserved (kReservedBTreeType)
        /// </summary>
        RESERVED = 255,
    }

    /// <summary>
    /// Attributes of a B-tree (attributes)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#HeaderRecord"/>
    [Flags]
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<BTreeAttributes>))]
#endif
    public enum BTreeAttributes : uint
    {
        /// <summary>
        /// No attributes
        /// </summary>
        NONE = 0x00000000,

        /// <summary>
        /// The B-tree was not closed properly, not used for HFS Plus (kBTBadCloseMask)
        /// </summary>
        BAD_CLOSE = 0x00000001,

        /// <summary>
        /// The key length of the records is a UInt16 (kBTBigKeysMask)
        /// </summary>
        BIG_KEYS = 0x00000002,

        /// <summary>
        /// The keys in index nodes have the length of their key length field (kBTVariableIndexKeysMask)
        /// </summary>
        VARIABLE_INDEX_KEYS = 0x00000004,
    }

    /// <summary>
    /// Comparison of the names in the catalog of an HFSX volume (keyCompareType)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#HFSX"/>
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonConverter(typeof(JsonStringEnumConverter<KeyCompareType>))]
#endif
    public enum KeyCompareType : byte
    {
        /// <summary>
        /// Not set, the field is reserved outside the catalog of an HFSX volume
        /// </summary>
        NONE = 0x00,

        /// <summary>
        /// Case-sensitive binary comparison (kHFSBinaryCompare)
        /// </summary>
        BINARY_COMPARE = 0xBC,

        /// <summary>
        /// Case-insensitive comparison with case folding (kHFSCaseFolding)
        /// </summary>
        CASE_FOLDING = 0xCF,
    }
}
