using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.SecuROM;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(MatroshkaPackage))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class SecuROMMatroshkaPackagePrinterContext : JsonSerializerContext { }
#endif

    public partial class SecuROMMatroschkaPackage : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = SecuROMMatroshkaPackagePrinterContext.Default.MatroshkaPackage;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("SecuROM Matroschka Package Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();
            builder.AppendLine(Model.Signature, "Signature");
            builder.AppendLine(Model.EntryCount, "Entry count");
            builder.AppendLine(Model.UnknownRCValue1, "Unknown RC value 1");
            builder.AppendLine(Model.UnknownRCValue2, "Unknown RC value 2");
            builder.AppendLine(Model.UnknownRCValue3, "Unknown RC value 3");
            builder.AppendLine(Model.KeyHexString, "Key hex string");
            builder.AppendLine(Model.Padding, "Padding");
            builder.AppendLine();

            Print(builder, Model.Entries);
        }

        private static void Print(StringBuilder builder, MatroshkaEntry[] entries)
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
                var file = entries[i];

                builder.AppendLine($"  File {i}");
                builder.AppendLine(file.Path, "    Path");
                builder.AppendLine($"Entry type: {file.EntryType} (0x{(uint)file.EntryType:X8})");
                builder.AppendLine(file.Size, "    Size");
                builder.AppendLine(file.Offset, "    Offset");
                builder.AppendLine(file.Unknown, "    Unknown");
                builder.AppendLine(file.ModifiedTime, "    Modified time");
                builder.AppendLine(file.CreatedTime, "    Created time");
                builder.AppendLine(file.AccessedTime, "    Accessed time");
                builder.AppendLine(file.MD5, "    MD5");
                // builder.AppendLine(file.FileData, "    File data");
            }

            builder.AppendLine();
        }
    }
}
