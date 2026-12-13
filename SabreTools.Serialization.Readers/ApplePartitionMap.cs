using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.ApplePartitionMap;
using SabreTools.IO.Extensions;
using SabreTools.Numerics.Extensions;

#pragma warning disable IDE0017 // Simplify object initialization
namespace SabreTools.Serialization.Readers
{
    public class ApplePartitionMap : BaseBinaryReader<PartitionMap>
    {
        /// <inheritdoc/>
        /// <remarks>The partition map is read from the position of the stream</remarks>
        public override PartitionMap? Deserialize(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            // Simple check for a valid stream length
            if (data.Length - data.Position < 2 * Constants.BlockSize)
                return null;

            try
            {
                // Create a new PartitionMap to fill
                var partitionMap = new PartitionMap();

                // Read the Driver Descriptor Record in block 0
                var ddr = ParseDriverDescriptorRecord(data);
                partitionMap.DriverDescriptorRecord = ddr;

                // Use the block size of the Driver Descriptor Record, or 2048 as macOS does for a disc without one
                // A map of 2048-byte blocks with an entry at byte 512 has 512-byte blocks, as does a block size below 512 bytes,
                // which would read the entries over each other
                bool hasDriverDescriptorRecord = ddr.Signature == Constants.DriverDescriptorSignature;
                int blockSize = hasDriverDescriptorRecord ? ddr.BlockSize : Constants.OldSchoolBlockSize;
                if (blockSize < Constants.BlockSize || (blockSize == Constants.OldSchoolBlockSize && data.PeekUInt16BigEndian() == Constants.PartitionMapEntrySignature))
                    blockSize = Constants.BlockSize;

                // The rest of block 0 follows the Driver Descriptor Record
                ddr.BlockPadding = data.ReadBytes(blockSize - Constants.BlockSize);

                // Read the partition map entries from block 1 as long as they have the signature
                // The number of entries is the largest one of the first entry, as Linux reads it, and of the entries of the partition map itself, as macOS reads it
                List<PartitionMapEntry> entries = [];
                uint mapBlockCount = 0;
                while (data.Length - data.Position >= Constants.BlockSize && data.PeekUInt16BigEndian() == Constants.PartitionMapEntrySignature)
                {
                    var entry = ParsePartitionMapEntry(data);
                    entry.BlockPadding = data.ReadBytes((int)Math.Min(blockSize - Constants.BlockSize, data.Length - data.Position));
                    entries.Add(entry);

                    if (entries.Count == 1 || entry.IsPartitionMap())
                        mapBlockCount = Math.Max(mapBlockCount, entry.MapBlockCount);

                    if (entries.Count >= mapBlockCount)
                        break;
                }

                // Without a Driver Descriptor Record only an entry of the partition map itself shows that this is a partition map
                if (entries.Count == 0 || (!hasDriverDescriptorRecord && !entries.Exists(ApplePartitionMapExtensions.IsPartitionMap)))
                    return null;

                partitionMap.Entries = [.. entries];
                return partitionMap;
            }
            catch
            {
                // Ignore the actual error
                return null;
            }
        }

        /// <summary>
        /// Parse a Stream into a Driver Descriptor Record
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled Driver Descriptor Record</returns>
        public static DriverDescriptorRecord ParseDriverDescriptorRecord(Stream data)
        {
            var obj = new DriverDescriptorRecord();

            obj.Signature = data.ReadUInt16BigEndian();
            obj.BlockSize = data.ReadUInt16BigEndian();
            obj.BlockCount = data.ReadUInt32BigEndian();
            obj.DeviceType = data.ReadUInt16BigEndian();
            obj.DeviceId = data.ReadUInt16BigEndian();
            obj.Data = data.ReadUInt32BigEndian();
            obj.DriverCount = data.ReadUInt16BigEndian();

            // The rest of the block holds the driver descriptors in use and the padding
            int driverCount = obj.DriverCount < Constants.MaximumDriverDescriptors ? obj.DriverCount : Constants.MaximumDriverDescriptors;
            obj.DriverDescriptors = new DriverDescriptor[driverCount];
            for (int i = 0; i < driverCount; i++)
            {
                obj.DriverDescriptors[i] = ParseDriverDescriptor(data);
            }

            obj.Padding = data.ReadBytes(Constants.BlockSize - 18 - (driverCount * 8));

            return obj;
        }

        /// <summary>
        /// Parse a Stream into a Driver Descriptor
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled Driver Descriptor</returns>
        public static DriverDescriptor ParseDriverDescriptor(Stream data)
        {
            var obj = new DriverDescriptor();

            obj.Block = data.ReadUInt32BigEndian();
            obj.Size = data.ReadUInt16BigEndian();
            obj.Type = data.ReadUInt16BigEndian();

            return obj;
        }

        /// <summary>
        /// Parse a Stream into a Partition Map Entry
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled Partition Map Entry</returns>
        public static PartitionMapEntry ParsePartitionMapEntry(Stream data)
        {
            var obj = new PartitionMapEntry();

            obj.Signature = data.ReadUInt16BigEndian();
            obj.SignaturePad = data.ReadUInt16BigEndian();
            obj.MapBlockCount = data.ReadUInt32BigEndian();
            obj.PartitionStart = data.ReadUInt32BigEndian();
            obj.PartitionBlockCount = data.ReadUInt32BigEndian();
            obj.PartitionName = data.ReadBytes(32);
            obj.PartitionType = data.ReadBytes(32);
            obj.LogicalDataStart = data.ReadUInt32BigEndian();
            obj.DataCount = data.ReadUInt32BigEndian();
            obj.PartitionStatus = data.ReadUInt32BigEndian();
            obj.LogicalBootStart = data.ReadUInt32BigEndian();
            obj.BootSize = data.ReadUInt32BigEndian();
            obj.BootAddress = data.ReadUInt32BigEndian();
            obj.BootAddress2 = data.ReadUInt32BigEndian();
            obj.BootEntry = data.ReadUInt32BigEndian();
            obj.BootEntry2 = data.ReadUInt32BigEndian();
            obj.BootChecksum = data.ReadUInt32BigEndian();
            obj.Processor = data.ReadBytes(16);
            obj.Padding = data.ReadBytes(376);

            return obj;
        }
    }
}
