using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.XboxISO;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.ISO9660.DirectoryRecord), TypeInfoPropertyName = "ISO9660DirectoryRecord")]
    [JsonSerializable(typeof(Data.Models.ISO9660.DirectoryRecord[]), TypeInfoPropertyName = "ISO9660DirectoryRecordArray")]
    [JsonSerializable(typeof(Data.Models.ISO9660.FileFlags), TypeInfoPropertyName = "ISO9660FileFlags")]
    [JsonSerializable(typeof(Data.Models.ISO9660.Volume), TypeInfoPropertyName = "ISO9660Volume")]
    [JsonSerializable(typeof(Data.Models.ISO9660.VolumeDescriptor), TypeInfoPropertyName = "ISO9660VolumeDescriptor")]
    [JsonSerializable(typeof(Data.Models.XDVDFS.DirectoryRecord), TypeInfoPropertyName = "XDVDFSDirectoryRecord")]
    [JsonSerializable(typeof(Data.Models.XDVDFS.DirectoryRecord[]), TypeInfoPropertyName = "XDVDFSDirectoryRecordArray")]
    [JsonSerializable(typeof(Data.Models.XDVDFS.FileFlags), TypeInfoPropertyName = "XDVDFSDFileFlags")]
    [JsonSerializable(typeof(Data.Models.XDVDFS.Volume), TypeInfoPropertyName = "XDVDFSVolume")]
    [JsonSerializable(typeof(Data.Models.XDVDFS.VolumeDescriptor), TypeInfoPropertyName = "XDVDFSVolumeDescriptor")]
    [JsonSerializable(typeof(DiscImage))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class XboxISODiscImagePrinterContext : JsonSerializerContext { }
#endif

    public partial class XboxISO : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => JsonSerializer.Serialize(Model, XboxISODiscImagePrinterContext.Default.DiscImage);
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("Xbox / Xbox 360 Disc Image Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            // Custom XGD type string
            string xgdType = "XGD?";
            if (XGDType == 0)
                xgdType = "XGD1 (Xbox)";
            else if (XGDType == 1)
                xgdType = "XGD2 (Xbox 360)";
            else if (XGDType == 2)
                xgdType = "XGD2 (Xbox 360 / DVD-Video Hybrid)";
            else if (XGDType == 3)
                xgdType = "XGD3 (Xbox 360)";

            builder.AppendLine(xgdType, "XGD Type");
            builder.AppendLine();

            long initialOffset = _dataSource.Position;

            // Print all information of video partition model
            var videoWrapper = new ISO9660(VideoPartition, _dataSource, initialOffset, _dataSource.Length);
            videoWrapper?.PrintInformation(builder, recursive);

            // Print all information of game partition model
            var gameWrapper = new XDVDFS(GamePartition, _dataSource, initialOffset + Constants.XisoOffsets[XGDType], Constants.XisoLengths[XGDType]);
            gameWrapper?.PrintInformation(builder, recursive);
        }
    }
}
