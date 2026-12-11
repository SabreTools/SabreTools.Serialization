namespace SabreTools.Data.Models.ApplePartitionMap
{
    /// <summary>
    /// Driver descriptor of the Driver Descriptor Record
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Devices/Devices-121.html"/>
    public sealed class DriverDescriptor
    {
        /// <summary>
        /// First block of the driver (ddBlock)
        /// </summary>
        public uint Block { get; set; }

        /// <summary>
        /// Size of the driver in 512-byte blocks (ddSize)
        /// </summary>
        public ushort Size { get; set; }

        /// <summary>
        /// Operating system type (ddType), 1 for Mac OS
        /// </summary>
        public ushort Type { get; set; }
    }
}
