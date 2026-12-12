using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.XenonExecutable;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Executable))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class XenonExecutableExecutablePrinterContext : JsonSerializerContext { }
#endif

    public partial class XenonExecutable : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = XenonExecutableExecutablePrinterContext.Default.Executable;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Xenon (Xbox 360) Executable Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, Model.Header);
            Print(builder, Model.Header.OptionalHeaders);
            Print(builder, Model.Certificate);
        }

        private static void Print(StringBuilder builder, Header? header)
        {
            builder.AppendLine("  Header Information:");
            builder.AppendLine("  -------------------------");
            if (header is null)
            {
                builder.AppendLine("  No header");
                builder.AppendLine();
                return;
            }

            builder.AppendLine(header.MagicNumber, "  Magic Number");
            builder.AppendLine(header.ModuleFlags, "  Module Flags");
            builder.AppendLine(header.PEDataOffset, "  PE Data Offset");
            builder.AppendLine(header.Reserved, "  Reserved");
            builder.AppendLine(header.CertificateOffset, "  Certificate Offset");
            builder.AppendLine(header.OptionalHeaderCount, "  Optional Header Count");

            builder.AppendLine();
        }

        private static void Print(StringBuilder builder, OptionalHeader[]? optionalHeaders)
        {
            builder.AppendLine("  Optional Headers:");
            builder.AppendLine("  -------------------------");
            if (optionalHeaders is null)
            {
                builder.AppendLine("  No optional headers");
                builder.AppendLine();
                return;
            }

            foreach (var optionalHeader in optionalHeaders)
            {
                builder.AppendLine(optionalHeader.HeaderID, "  Header ID");
                if (Constants.OptionalHeaderTypes.TryGetValue(optionalHeader.HeaderID, out string? headerType))
                    builder.AppendLine(headerType, "  Header Type (Parsed)");
                else
                    builder.AppendLine("[UNKNOWN]", "  Header Type (Parsed)");

                if (optionalHeader.HeaderData is not null)
                {
                    builder.AppendLine(optionalHeader.HeaderOffset, "  Header Offset");
                    builder.AppendLine(optionalHeader.HeaderData, "  Header Data");
                }
                else
                {
                    builder.AppendLine(optionalHeader.HeaderOffset, "  Header Data");
                }

                builder.AppendLine();
            }

            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, Certificate? certificate)
        {
            builder.AppendLine("  Certificate Information:");
            builder.AppendLine("  -------------------------");
            if (certificate is null)
            {
                builder.AppendLine("  No certificate");
                builder.AppendLine();
                return;
            }

            builder.AppendLine(certificate.Length, "  Length");
            builder.AppendLine(certificate.Signature, "  Signature");
            builder.AppendLine(certificate.BaseFileLoadAddress, "  Base File Load Address");
            builder.AppendLine(certificate.ImageFlags, "  Image Flags");
            builder.AppendLine(certificate.ImageBaseAddress, "  Image Base Address");
            builder.AppendLine(certificate.UnknownHash1, "  Unknown Hash 1");
            builder.AppendLine(certificate.Unknown0128, "  Unknown0128");
            builder.AppendLine(certificate.UnknownHash2, "  Unknown Hash 2");
            builder.AppendLine(certificate.MediaID, "  Media ID");
            builder.AppendLine(certificate.XEXFileKey, "  XEX File Key");
            builder.AppendLine(certificate.Unknown0160, "  Unknown0160");
            builder.AppendLine(certificate.UnknownHash3, "  Unknown Hash 3");
            builder.AppendLine(certificate.RegionFlags, "  Region Flags");
            builder.AppendLine(certificate.AllowedMediaTypeFlags, "  Allowed Media Type Flags");
            builder.AppendLine(certificate.TableCount, "  Certificate Table Count");

            if (certificate.Table.Length == 0)
                builder.AppendLine("  Empty Certificate Table");
            else
                builder.AppendLine("  Certificate Table:");

            for (int i = 0; i < certificate.Table.Length; i++)
            {
                builder.AppendLine(certificate.Table[i].ID, $"    Entry {i} ID");
                builder.AppendLine(certificate.Table[i].Data, $"    Entry {i} Data");
            }

            builder.AppendLine();
        }
    }
}
