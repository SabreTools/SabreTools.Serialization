namespace SabreTools.Data.Models.ApplePartitionMap
{
    /// <summary>
    /// Partition map entry (Partition), one block each
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Devices/Devices-121.html"/>
    public sealed class PartitionMapEntry
    {
        /// <summary>
        /// Partition signature (pmSig), "PM"
        /// </summary>
        public ushort Signature { get; set; }

        /// <summary>
        /// Reserved (pmSigPad)
        /// </summary>
        public ushort SignaturePad { get; set; }

        /// <summary>
        /// Number of blocks in the partition map (pmMapBlkCnt)
        /// </summary>
        public uint MapBlockCount { get; set; }

        /// <summary>
        /// First block of the partition (pmPyPartStart)
        /// </summary>
        public uint PartitionStart { get; set; }

        /// <summary>
        /// Number of blocks in the partition (pmPartBlkCnt)
        /// </summary>
        public uint PartitionBlockCount { get; set; }

        /// <summary>
        /// Partition name (pmPartName), 32 bytes padded with zeros
        /// </summary>
        public byte[] PartitionName { get; set; } = new byte[32];

        /// <summary>
        /// Partition type (pmParType), 32 bytes padded with zeros
        /// </summary>
        public byte[] PartitionType { get; set; } = new byte[32];

        /// <summary>
        /// First logical block of the data area (pmLgDataStart)
        /// </summary>
        public uint LogicalDataStart { get; set; }

        /// <summary>
        /// Number of blocks in the data area (pmDataCnt)
        /// </summary>
        public uint DataCount { get; set; }

        /// <summary>
        /// Partition status information (pmPartStatus)
        /// </summary>
        public uint PartitionStatus { get; set; }

        /// <summary>
        /// First logical block of the boot code (pmLgBootStart)
        /// </summary>
        public uint LogicalBootStart { get; set; }

        /// <summary>
        /// Size of the boot code in bytes (pmBootSize)
        /// </summary>
        public uint BootSize { get; set; }

        /// <summary>
        /// Boot code load address (pmBootAddr)
        /// </summary>
        public uint BootAddress { get; set; }

        /// <summary>
        /// Reserved (pmBootAddr2)
        /// </summary>
        public uint BootAddress2 { get; set; }

        /// <summary>
        /// Boot code entry point (pmBootEntry)
        /// </summary>
        public uint BootEntry { get; set; }

        /// <summary>
        /// Reserved (pmBootEntry2)
        /// </summary>
        public uint BootEntry2 { get; set; }

        /// <summary>
        /// Boot code checksum (pmBootCksum)
        /// </summary>
        public uint BootChecksum { get; set; }

        /// <summary>
        /// Processor type (pmProcessor), 16 bytes padded with zeros
        /// </summary>
        public byte[] Processor { get; set; } = new byte[16];

        /// <summary>
        /// Reserved (pmPad), 376 bytes
        /// </summary>
        public byte[] Padding { get; set; } = new byte[376];

        /// <summary>
        /// Rest of the block after the entry, empty for blocks of 512 bytes
        /// </summary>
        /// <remarks>The block size is the one of the partition map, the rest ends early at the end of the data</remarks>
        public byte[] BlockPadding { get; set; } = [];
    }
}
