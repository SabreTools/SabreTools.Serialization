using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.BDPlus.SVM))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class BDPlusSVMPrinterContext : JsonSerializerContext { }
#endif

    public partial class BDPlusSVM : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive)
        {
            var typeInfo = BDPlusSVMPrinterContext.Default.SVM;
            return JsonSerializer.Serialize(Model, typeInfo);
        }
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("BD+ SVM Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine(Model.Signature, "Signature");
            builder.AppendLine(Model.Unknown1, "Unknown 1");
            builder.AppendLine(Model.Year, "Year");
            builder.AppendLine(Model.Month, "Month");
            builder.AppendLine(Model.Day, "Day");
            builder.AppendLine(Model.Unknown2, "Unknown 2");
            builder.AppendLine(Model.Length, "Length");
            builder.AppendLine(Model.Length, "Data skipped...");
            builder.AppendLine();
        }
    }
}
