using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.LZ;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(KWAJFile))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class LZKWAJFilePrinterContext : JsonSerializerContext { }
#endif

    public partial class LZKWAJ : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = LZKWAJFilePrinterContext.Default.KWAJFile;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("LZ-compressed File, KWAJ Variant Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, Model.Header);
            Print(builder, Model.HeaderExtensions ?? new());
        }

        private static void Print(StringBuilder builder, KWAJHeader header)
        {
            builder.AppendLine("  Header Information:");
            builder.AppendLine("  -------------------------");
            builder.AppendLine(header.Magic, "  Magic number");
            builder.AppendLine($"  Compression type: {header.CompressionType} (0x{header.CompressionType:X})");
            builder.AppendLine(header.DataOffset, "  Data offset");
            builder.AppendLine($"  Header flags: {header.HeaderFlags} (0x{header.HeaderFlags:X})");
            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, KWAJHeaderExtensions header)
        {
            builder.AppendLine("  Header Extensions Information:");
            builder.AppendLine("  -------------------------");
            builder.AppendLine(header.DecompressedLength, "  Decompressed length");
            builder.AppendLine(header.UnknownPurpose, "  Unknown purpose");
            builder.AppendLine(header.UnknownDataLength, "  Unknown data length");
            builder.AppendLine(header.UnknownData, "  Unknown data");
            builder.AppendLine(header.FileName, "  File name");
            builder.AppendLine(header.FileExtension, "  File extension");
            builder.AppendLine(header.ArbitraryTextLength, "  Arbitrary text length");
            builder.AppendLine(header.ArbitraryText, "  Arbitrary text");
            builder.AppendLine();
        }
    }
}
