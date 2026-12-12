using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.MicrosoftCabinet;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Cabinet))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class MicrosoftCabinetCabinetPrinterContext : JsonSerializerContext { }
#endif

    public partial class MicrosoftCabinet : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = MicrosoftCabinetCabinetPrinterContext.Default.Cabinet;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Microsoft Cabinet Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, Model.Header);
            Print(builder, Model.Folders);
            Print(builder, Model.Files);
        }

        private static void Print(StringBuilder builder, CFHEADER header)
        {
            builder.AppendLine("  Header Information:");
            builder.AppendLine("  -------------------------");
            builder.AppendLine(header.Signature, "  Signature");
            builder.AppendLine(header.Reserved1, "  Reserved 1");
            builder.AppendLine(header.CabinetSize, "  Cabinet size");
            builder.AppendLine(header.Reserved2, "  Reserved 2");
            builder.AppendLine(header.FilesOffset, "  Files offset");
            builder.AppendLine(header.Reserved3, "  Reserved 3");
            builder.AppendLine(header.VersionMinor, "  Minor version");
            builder.AppendLine(header.VersionMajor, "  Major version");
            builder.AppendLine(header.FolderCount, "  Folder count");
            builder.AppendLine(header.FileCount, "  File count");
            builder.AppendLine($"  Flags: {header.Flags} (0x{header.Flags:X})");
            builder.AppendLine(header.SetID, "  Set ID");
            builder.AppendLine(header.CabinetIndex, "  Cabinet index");

#if NET20 || NET35
            if ((header.Flags & HeaderFlags.RESERVE_PRESENT) != 0)
#else
            if (header.Flags.HasFlag(HeaderFlags.RESERVE_PRESENT))
#endif
            {
                builder.AppendLine(header.HeaderReservedSize, "  Header reserved size");
                builder.AppendLine(header.FolderReservedSize, "  Folder reserved size");
                builder.AppendLine(header.DataReservedSize, "  Data reserved size");
                builder.AppendLine(header.ReservedData, "  Reserved data");
            }

#if NET20 || NET35
            if ((header.Flags & HeaderFlags.PREV_CABINET) != 0)
#else
            if (header.Flags.HasFlag(HeaderFlags.PREV_CABINET))
#endif
            {
                builder.AppendLine(header.CabinetPrev, "  Previous cabinet");
                builder.AppendLine(header.DiskPrev, "  Previous disk");
            }

#if NET20 || NET35
            if ((header.Flags & HeaderFlags.NEXT_CABINET) != 0)
#else
            if (header.Flags.HasFlag(HeaderFlags.NEXT_CABINET))
#endif
            {
                builder.AppendLine(header.CabinetNext, "  Next cabinet");
                builder.AppendLine(header.DiskNext, "  Next disk");
            }

            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, CFFOLDER[] entries)
        {
            builder.AppendLine("  Folders:");
            builder.AppendLine("  -------------------------");
            if (entries.Length == 0)
            {
                builder.AppendLine("  No folders");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];

                builder.AppendLine($"  Folder {i}");
                builder.AppendLine(entry.CabStartOffset, "    Cab start offset");
                builder.AppendLine(entry.DataCount, "    Data count");
                builder.AppendLine($"    Compression type: {entry.CompressionType} (0x{entry.CompressionType:X})");
                builder.AppendLine($"    Masked compression type: {entry.CompressionType & CompressionType.MASK_TYPE}");
                builder.AppendLine(entry.ReservedData, "    Reserved data");
                builder.AppendLine();

                builder.AppendLine("    Data Blocks");
                builder.AppendLine("    -------------------------");
                if (entry.DataBlocks.Length == 0)
                {
                    builder.AppendLine("    No data blocks");
                    continue;
                }

                for (int j = 0; j < entry.DataBlocks.Length; j++)
                {
                    var dataBlock = entry.DataBlocks[j];

                    builder.AppendLine($"    Data Block {j}");
                    builder.AppendLine(dataBlock.Checksum, "      Checksum");
                    builder.AppendLine(dataBlock.CompressedSize, "      Compressed size");
                    builder.AppendLine(dataBlock.UncompressedSize, "      Uncompressed size");
                    builder.AppendLine(dataBlock.ReservedData, "      Reserved data");
                    //builder.AppendLine(dataBlock.CompressedData, "      Compressed data");
                }
            }

            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, CFFILE[] entries)
        {
            builder.AppendLine("  Files:");
            builder.AppendLine("  -------------------------");
            if (entries.Length == 0)
            {
                builder.AppendLine("  No files");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];

                builder.AppendLine($"  File {i}");
                builder.AppendLine(entry.FileSize, "    File size");
                builder.AppendLine(entry.FolderStartOffset, "    Folder start offset");
                builder.AppendLine($"    Folder index: {entry.FolderIndex} (0x{entry.FolderIndex:X})");
                builder.AppendLine(entry.Date, "    Date");
                builder.AppendLine(entry.Time, "    Time");
                builder.AppendLine($"    Attributes: {entry.Attributes} (0x{entry.Attributes:X})");
                builder.AppendLine(entry.Name, "    Name");
            }

            builder.AppendLine();
        }
    }
}
