using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Text.Extensions;
using static SabreTools.Data.Models.Xbox.Constants;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.Xbox.XMID))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class XboxXMIDPrinterContext : JsonSerializerContext { }
#endif

    public partial class XMID : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = XboxXMIDPrinterContext.Default.XMID;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Xbox Media Identifier Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine(Model.PublisherIdentifier, "Publisher identifier");
            if (Publishers.TryGetValue(Model.PublisherIdentifier, out var publisher))
                builder.AppendLine(publisher, "Publisher");
            builder.AppendLine(Model.GameID, "Game ID");
            builder.AppendLine(Model.VersionNumber, "Version number");
            builder.AppendLine(Model.RegionIdentifier, "Region identifier");
            if (Regions.TryGetValue(Model.RegionIdentifier, out var region))
                builder.AppendLine(region, "Region");
            builder.AppendLine();
        }
    }
}
