using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.WiseInstaller.SectionHeader))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class WiseInstallerSectionHeaderPrinterContext : JsonSerializerContext { }
#endif

    public partial class WiseSectionHeader : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = WiseInstallerSectionHeaderPrinterContext.Default.SectionHeader;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Wise Section Header Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine(Model.UnknownDataSize, "Unknown data size");
            builder.AppendLine(Model.SecondExecutableFileEntryLength, "Second executable file entry length");
            builder.AppendLine(Model.UnknownValue2, "Unknown value 2");
            builder.AppendLine(Model.UnknownValue3, "Unknown value 3");
            builder.AppendLine(Model.UnknownValue4, "Unknown value 4");
            builder.AppendLine(Model.FirstExecutableFileEntryLength, "First executable file entry length");
            builder.AppendLine(Model.MsiFileEntryLength, "MSI file entry length");
            builder.AppendLine(Model.UnknownValue7, "Unknown value 7");
            builder.AppendLine(Model.UnknownValue8, "Unknown value 8");
            builder.AppendLine(Model.ThirdExecutableFileEntryLength, "Third executable file entry length");
            builder.AppendLine(Model.UnknownValue10, "Unknown value 10");
            builder.AppendLine(Model.UnknownValue11, "Unknown value 11");
            builder.AppendLine(Model.UnknownValue12, "Unknown value 12");
            builder.AppendLine(Model.UnknownValue13, "Unknown value 13");
            builder.AppendLine(Model.UnknownValue14, "Unknown value 14");
            builder.AppendLine(Model.UnknownValue15, "Unknown value 15");
            builder.AppendLine(Model.UnknownValue16, "Unknown value 16");
            builder.AppendLine(Model.UnknownValue17, "Unknown value 17");
            builder.AppendLine(Model.UnknownValue18, "Unknown value 18");
            builder.AppendLine(Model.Version, "Version");
            builder.AppendLine(Model.TmpString, "TMP string");
            builder.AppendLine(Model.GuidString, "GUID string");
            builder.AppendLine(Model.NonWiseVersion, "Non-Wise version");
            builder.AppendLine(Model.PreFontValue, "Pre-font value");
            builder.AppendLine(Model.FontSize, "Font size");
            builder.AppendLine(Model.PreStringValues, "Pre-string values");
            builder.AppendLine();
            builder.AppendLine("Strings:");
            if (Model.Strings.Length == 0)
            {
                builder.AppendLine("  No strings");
            }
            else
            {
                for (int i = 0; i < Model.Strings.Length; i++)
                {
                    var entry = Model.Strings[i];
                    builder.AppendLine($"  String {i}: {entry}");
                }
            }

            builder.AppendLine();
        }
    }
}
