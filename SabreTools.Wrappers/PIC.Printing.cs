using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.PIC;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(DiscInformation))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class PICDiscInformationPrinterContext : JsonSerializerContext { }
#endif

    public partial class PIC : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = PICDiscInformationPrinterContext.Default.DiscInformation;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("PIC Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine(Model.DataStructureLength, "Data structure length");
            builder.AppendLine(Model.Reserved0, "Reserved");
            builder.AppendLine(Model.Reserved1, "Reserved");
            builder.AppendLine();

            Print(builder, Model.Units);
        }

        private static void Print(StringBuilder builder, DiscInformationUnit[] entries)
        {
            builder.AppendLine("  Disc Information Units:");
            builder.AppendLine("  -------------------------");
            if (entries.Length == 0)
            {
                builder.AppendLine("  No disc information units");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < entries.Length; i++)
            {
                var entry = entries[i];

                builder.AppendLine($"  Disc Information Unit {i}");

                var header = entry.Header;
                builder.AppendLine(header.DiscInformationIdentifier, "    Disc information identifier");
                builder.AppendLine(header.DiscInformationFormat, "    Disc information format");
                builder.AppendLine(header.Reserved0, "    Reserved");
                builder.AppendLine(header.SequenceNumber, "    Sequence number");
                builder.AppendLine(header.BytesInUse, "    Bytes in use");
                builder.AppendLine(header.Reserved1, "    Reserved");

                var body = entry.Body;
                builder.AppendLine(body.DiscTypeIdentifier, "    Disc type identifer");
                builder.AppendLine(body.DiscSizeClassVersion, "    Disc size class version");
                builder.AppendLine(body.FormatDependentContents, "    Format-dependent contents");

                if (entry.Trailer is null)
                {
                    builder.AppendLine("    No trailer");
                }
                else
                {
                    var trailer = entry.Trailer;

                    builder.AppendLine(trailer.DiscManufacturerID, "    Disc manufacturer ID");
                    builder.AppendLine(trailer.MediaTypeID, "    Media type ID");
                    builder.AppendLine(trailer.TimeStamp, "    Timestamp");
                    builder.AppendLine(trailer.ProductRevisionNumber, "    Product revision number");
                }
            }

            builder.AppendLine();
        }
    }
}
