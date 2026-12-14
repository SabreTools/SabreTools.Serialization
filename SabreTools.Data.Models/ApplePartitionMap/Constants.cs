namespace SabreTools.Data.Models.ApplePartitionMap
{
    /// <summary>
    /// Apple Partition Map constant values
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Devices/Devices-121.html"/>
    public static class Constants
    {
        /// <summary>
        /// Size of a partition map entry and of the Driver Descriptor Record, the smallest block size of a partition map
        /// </summary>
        public const int BlockSize = 512;

        /// <summary>
        /// Block size of a disc, used also without a Driver Descriptor Record, but not if there is an entry at byte 512
        /// </summary>
        /// <remarks>
        /// Many CD-ROMs give a block size of 2048 bytes but have the partition map entries and partition locations
        /// in 512-byte blocks
        /// </remarks>
        /// <see href="https://github.com/apple-oss-distributions/IOStorageFamily/blob/main/IOApplePartitionScheme.cpp"/>
        public const int OldSchoolBlockSize = 2048;

        /// <summary>
        /// Driver Descriptor Record signature (sbSIGWord), "ER"
        /// </summary>
        public const ushort DriverDescriptorSignature = 0x4552;

        /// <summary>
        /// Partition Map Entry signature (pMapSIG), "PM"
        /// </summary>
        public const ushort PartitionMapEntrySignature = 0x504D;

        /// <summary>
        /// Maximum number of driver descriptors in the Driver Descriptor Record
        /// </summary>
        public const int MaximumDriverDescriptors = 61;

        /// <summary>
        /// Partition type of the partition map itself
        /// </summary>
        public const string PartitionMapType = "Apple_partition_map";

        /// <summary>
        /// Partition type of the partition map itself with capital letters, which macOS also reads
        /// </summary>
        /// <see href="https://github.com/apple-oss-distributions/IOStorageFamily/blob/main/IOApplePartitionScheme.cpp"/>
        public const string PartitionMapTypeCapitalized = "Apple_Partition_Map";

        /// <summary>
        /// Misspelled partition type of the partition map itself, which macOS also reads
        /// </summary>
        /// <see href="https://github.com/apple-oss-distributions/IOStorageFamily/blob/main/IOApplePartitionScheme.cpp"/>
        public const string PartitionMapTypeMisspelled = "Apple_patition_map";

        /// <summary>
        /// Partition type of an HFS or HFS Plus volume
        /// </summary>
        public const string HFSType = "Apple_HFS";

        /// <summary>
        /// Partition type of an HFSX volume
        /// </summary>
        /// <see href="https://github.com/apple-oss-distributions/hfs/blob/main/fs/Info.plist"/>
        public const string HFSXType = "Apple_HFSX";
    }
}
