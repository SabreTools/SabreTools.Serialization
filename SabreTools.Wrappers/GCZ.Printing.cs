using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.GCZ;
using SabreTools.Data.Models.NintendoDisc;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(DiscImage))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class GCZDiscImagePrinterContext : JsonSerializerContext { }
#endif

    public partial class GCZ : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = GCZDiscImagePrinterContext.Default.DiscImage;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("GCZ Information:");
            builder.AppendLine("-------------------------");

            Print(builder, Header);
            Print(builder, DiscHeader);
        }

        private static void Print(StringBuilder builder, GczHeader header)
        {
            builder.AppendLine("  Header:");
            builder.AppendLine("  -------------------------");

            builder.AppendLine(header.MagicCookie, "Magic Cookie");
            builder.AppendLine(header.SubType, "Sub-Type");
            builder.AppendLine(header.CompressedDataSize, "Compressed Data Size");
            builder.AppendLine(header.DataSize, "Uncompressed Data Size");
            builder.AppendLine(header.BlockSize, "Block Size");
            builder.AppendLine(header.NumBlocks, "Block Count");
            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, DiscHeader? header)
        {
            builder.AppendLine("  Embedded Disc Header:");
            builder.AppendLine("  -------------------------");
            if (header is null)
            {
                builder.AppendLine("  No embedded disc header");
                builder.AppendLine();
                return;
            }

            builder.AppendLine(header.GameId, "  Game ID");
            builder.AppendLine(header.DiscNumber, "  Disc Number");
            builder.AppendLine(header.DiscVersion, "  Disc Version");
            builder.AppendLine(header.GameTitle, "  Game Title");
            builder.AppendLine();
        }
    }
}
