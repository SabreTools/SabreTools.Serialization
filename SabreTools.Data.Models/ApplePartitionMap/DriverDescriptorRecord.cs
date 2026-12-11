namespace SabreTools.Data.Models.ApplePartitionMap
{
    /// <summary>
    /// Driver Descriptor Record (Block0), in the first block of the device
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Devices/Devices-121.html"/>
    public sealed class DriverDescriptorRecord
    {
        /// <summary>
        /// Device signature (sbSig), "ER"
        /// </summary>
        public ushort Signature { get; set; }

        /// <summary>
        /// Block size of the device (sbBlkSize)
        /// </summary>
        public ushort BlockSize { get; set; }

        /// <summary>
        /// Number of blocks on the device (sbBlkCount)
        /// </summary>
        public uint BlockCount { get; set; }

        /// <summary>
        /// Reserved (sbDevType)
        /// </summary>
        public ushort DeviceType { get; set; }

        /// <summary>
        /// Reserved (sbDevId)
        /// </summary>
        public ushort DeviceId { get; set; }

        /// <summary>
        /// Reserved (sbData)
        /// </summary>
        public uint Data { get; set; }

        /// <summary>
        /// Number of driver descriptors (sbDrvrCount)
        /// </summary>
        public ushort DriverCount { get; set; }

        /// <summary>
        /// Driver descriptors (ddBlock, ddSize, ddType and ddPad), DriverCount entries
        /// </summary>
        public DriverDescriptor[] DriverDescriptors { get; set; } = [];

        /// <summary>
        /// Rest of the first 512 bytes after the driver descriptors
        /// </summary>
        public byte[] Padding { get; set; } = [];

        /// <summary>
        /// Rest of block 0 after the first 512 bytes, empty for blocks of 512 bytes
        /// </summary>
        /// <remarks>The block size is the one of the partition map</remarks>
        public byte[] BlockPadding { get; set; } = [];
    }
}
