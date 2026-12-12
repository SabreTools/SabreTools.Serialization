using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.NintendoDisc;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Disc))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class NintendoDiscDiscPrinterContext : JsonSerializerContext { }
#endif

    public partial class NintendoDisc : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = NintendoDiscDiscPrinterContext.Default.Disc;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine($"{Platform} Disc Image Information:");
            builder.AppendLine("-------------------------");

            Print(builder, Header);
            Print(builder, PartitionTableEntries);
            Print(builder, RegionData);
        }

        private static void Print(StringBuilder builder, DiscHeader header)
        {
            builder.AppendLine("  Disc Header:");
            builder.AppendLine("  -------------------------");

            builder.AppendLine(header.GameId, "  Game ID");
            builder.AppendLine(header.DiscNumber, "  Disc Number");
            builder.AppendLine(header.DiscVersion, "  Disc Version");
            builder.AppendLine(header.AudioStreaming, "  Audio Streaming");
            builder.AppendLine(header.StreamingBufferSize, "  Streaming Buffer Size");
            builder.AppendLine(header.WiiMagic, "  Wii Magic");
            builder.AppendLine(header.GCMagic, "  GC Magic");
            builder.AppendLine(header.GameTitle, "  Game Title");
            builder.AppendLine(header.DisableHashVerification, "  Disable Hash Verification");
            builder.AppendLine(header.DisableDiscEncryption, "  Disable Disc Encryption");
            builder.AppendLine(header.DolOffset, "  DOL Offset");
            builder.AppendLine(header.FstOffset, "  FST Offset");
            builder.AppendLine(header.FstSize, "  FST Size");
            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, WiiPartitionTableEntry[]? entries)
        {
            builder.AppendLine("  Partition Table:");
            builder.AppendLine("  -------------------------");
            if (entries is null || entries.Length == 0)
            {
                builder.AppendLine("  No partition table entries");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];

                builder.AppendLine($"  Partition Table Entry {i}");
                builder.AppendLine(entry.Offset, "    Offset");
                builder.AppendLine(entry.Type, "    Type");
            }

            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, WiiRegionData? regionData)
        {
            builder.AppendLine("  Region Data:");
            builder.AppendLine("  -------------------------");
            if (regionData is null)
            {
                builder.AppendLine("  No region data");
                builder.AppendLine();
                return;
            }

            builder.AppendLine(regionData.RegionSetting, "  Region Setting");
            builder.AppendLine(regionData.AgeRatings, "  Age Ratings");
            builder.AppendLine();
        }
    }
}
