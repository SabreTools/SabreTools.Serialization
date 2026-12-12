using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.IRD.File))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class IRDFilePrinterContext : JsonSerializerContext { }
#endif

    public partial class IRD : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = IRDFilePrinterContext.Default.File;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("IRD Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine(Model.Magic, "Magic", Encoding.ASCII);
            builder.AppendLine(Model.Version, "Version");
            builder.AppendLine(Model.TitleID, "Title ID");
            builder.AppendLine(Model.TitleLength, "Title length");
            builder.AppendLine(Model.Title, "Title");
            builder.AppendLine(Model.SystemVersion, "System version");
            builder.AppendLine(Model.GameVersion, "Game version");
            builder.AppendLine(Model.AppVersion, "App version");
            builder.AppendLine(Model.HeaderLength, "Header length");
            builder.AppendLine(Model.Header, "Header");
            builder.AppendLine(Model.FooterLength, "Footer length");
            builder.AppendLine(Model.Footer, "Footer");

            builder.AppendLine(Model.RegionCount, "Region count");
            if (Model.RegionCount != 0 && Model.RegionHashes.Length != 0)
            {
                for (int i = 0; i < Model.RegionCount; i++)
                {
                    builder.AppendLine(Model.RegionHashes[i], $"Region {i} hash");
                }
            }

            builder.AppendLine(Model.FileCount, "File count");
            for (int i = 0; i < Model.FileCount; i++)
            {
                builder.AppendLine(Model.FileKeys[i], $"File {i} key");
                builder.AppendLine(Model.FileHashes[i], $"File {i} hash");
            }

            builder.AppendLine(Model.ExtraConfig, "Extra config");
            builder.AppendLine(Model.Attachments, "Attachments");
            builder.AppendLine(Model.Data1Key, "Data 1 key");
            builder.AppendLine(Model.Data2Key, "Data 2 key");
            builder.AppendLine(Model.PIC, "PIC");
            builder.AppendLine(Model.UID, "UID");
            builder.AppendLine(Model.CRC, "CRC");
            builder.AppendLine();
        }
    }
}
