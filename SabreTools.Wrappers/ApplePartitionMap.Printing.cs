using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.ApplePartitionMap;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(PartitionMap))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class ApplePartitionMapPartitionMapPrinterContext : JsonSerializerContext { }
#endif

    public partial class ApplePartitionMap : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => JsonSerializer.Serialize(Model, ApplePartitionMapPartitionMapPrinterContext.Default.PartitionMap);
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Apple Partition Map Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            builder.AppendLine(BlockSize, "Block Size");
            builder.AppendLine();

            Print(builder, DriverDescriptorRecord);
            for (int i = 0; i < Entries.Length; i++)
            {
                Print(builder, i + 1, Entries[i]);
            }

            // Print the HFS or HFS Plus volume in every Apple_HFS or Apple_HFSX partition
            foreach (var entry in Entries)
            {
                if (!IsHFSPartition(entry))
                    continue;

                GetHFSVolume(entry)?.PrintInformation(builder, recursive);
                GetHFSPlusVolume(entry)?.PrintInformation(builder, recursive);
            }
        }

        internal static void Print(StringBuilder builder, DriverDescriptorRecord ddr)
        {
            builder.AppendLine("  Driver Descriptor Record:");
            builder.AppendLine("  -------------------------");
            builder.AppendLine(ddr.Signature, "  Signature");
            builder.AppendLine(ddr.BlockSize, "  Block Size");
            builder.AppendLine(ddr.BlockCount, "  Block Count");
            builder.AppendLine(ddr.DeviceType, "  Device Type");
            builder.AppendLine(ddr.DeviceId, "  Device ID");
            builder.AppendLine(ddr.Data, "  Data");
            builder.AppendLine(ddr.DriverCount, "  Driver Count");
            for (int i = 0; i < ddr.DriverDescriptors.Length; i++)
            {
                var descriptor = ddr.DriverDescriptors[i];
                builder.AppendLine($"  Driver Descriptor {i}");
                builder.AppendLine(descriptor.Block, "    Block");
                builder.AppendLine(descriptor.Size, "    Size");
                builder.AppendLine(descriptor.Type, "    Type");
            }

            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, int number, PartitionMapEntry entry)
        {
            builder.AppendLine($"  Partition Map Entry {number}:");
            builder.AppendLine("  -------------------------");
            builder.AppendLine(entry.Signature, "  Signature");
            builder.AppendLine(entry.MapBlockCount, "  Map Block Count");
            builder.AppendLine(entry.PartitionStart, "  Partition Start");
            builder.AppendLine(entry.PartitionBlockCount, "  Partition Block Count");
            builder.AppendLine(entry.GetPartitionName(), "  Partition Name");
            builder.AppendLine(entry.GetPartitionType(), "  Partition Type");
            builder.AppendLine(entry.LogicalDataStart, "  Logical Data Start");
            builder.AppendLine(entry.DataCount, "  Data Count");
            builder.AppendLine(entry.PartitionStatus, "  Partition Status");
            builder.AppendLine(entry.LogicalBootStart, "  Logical Boot Start");
            builder.AppendLine(entry.BootSize, "  Boot Size");
            builder.AppendLine(entry.BootAddress, "  Boot Address");
            builder.AppendLine(entry.BootAddress2, "  Boot Address 2");
            builder.AppendLine(entry.BootEntry, "  Boot Entry");
            builder.AppendLine(entry.BootEntry2, "  Boot Entry 2");
            builder.AppendLine(entry.BootChecksum, "  Boot Checksum");
            builder.AppendLine(entry.GetProcessor(), "  Processor");
            builder.AppendLine();
        }
    }
}
