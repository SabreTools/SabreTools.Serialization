using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.TAR;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Archive))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class TARArchivePrinterContext : JsonSerializerContext { }
#endif

    public partial class TapeArchive : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = TARArchivePrinterContext.Default.Archive;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Tape Archive Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, Model.Entries);
        }

        private static void Print(StringBuilder builder, Entry[] entries)
        {
            builder.AppendLine("  Entries Information:");
            builder.AppendLine("  -------------------------");
            if (entries.Length == 0)
            {
                builder.AppendLine("  No entries");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];

                builder.AppendLine($"  Entry {i}:");

                Print(builder, entry.Header);
                Print(builder, entry.Blocks);
            }
        }

        private static void Print(StringBuilder builder, Header header)
        {
            builder.AppendLine("    Header:");
            builder.AppendLine("    -------------------------");
            builder.AppendLine(header.FileName?.TrimEnd('\0'), "    File name");
            builder.AppendLine(header.Mode, "    Mode");
            builder.AppendLine(header.UID, "    UID");
            builder.AppendLine(header.GID, "    GID");
            builder.AppendLine(header.Size, "    Size");
            builder.AppendLine(header.ModifiedTime, "    Modified time");
            builder.AppendLine(header.Checksum, "    Checksum");
            builder.AppendLine($"    Type flag: {header.TypeFlag} (0x{(byte)header.TypeFlag:X2})");
            builder.AppendLine(header.LinkName?.TrimEnd('\0'), "    Link name");
            builder.AppendLine(header.Magic, "    Magic");
            builder.AppendLine(header.Version?.TrimEnd('\0'), "    Version");
            builder.AppendLine(header.UserName?.TrimEnd('\0'), "    User name");
            builder.AppendLine(header.GroupName?.TrimEnd('\0'), "    Group name");
            builder.AppendLine(header.DevMajor?.TrimEnd('\0'), "    Device major");
            builder.AppendLine(header.DevMinor?.TrimEnd('\0'), "    Device minor");
            builder.AppendLine(header.Prefix?.TrimEnd('\0'), "    Prefix");
            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, Block[] entries)
        {
            builder.AppendLine("    Blocks:");
            builder.AppendLine("    -------------------------");
            if (entries.Length == 0)
            {
                builder.AppendLine("    No blocks");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                var block = entries[i];
                if (block.Data is null)
                    builder.AppendLine($"    Block {i} Length: 0");
                else
                    builder.AppendLine(block.Data.Length, $"    Block {i} Length");
            }

            builder.AppendLine();
        }
    }
}
