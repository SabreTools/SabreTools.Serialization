namespace SabreTools.Data.Models.ApplePartitionMap
{
    /// <summary>
    /// Apple Partition Map: the Driver Descriptor Record in block 0 and the partition map entries from block 1
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Devices/Devices-121.html"/>
    public sealed class PartitionMap
    {
        /// <summary>
        /// Driver Descriptor Record
        /// </summary>
        /// <remarks>Block 0 is read as a Driver Descriptor Record also if its signature is missing</remarks>
        public DriverDescriptorRecord DriverDescriptorRecord { get; set; } = new();

        /// <summary>
        /// Partition map entries, in block order
        /// </summary>
        public PartitionMapEntry[] Entries { get; set; } = [];
    }
}
