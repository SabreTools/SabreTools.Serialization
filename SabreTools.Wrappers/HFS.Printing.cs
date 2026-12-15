using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.HFS;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.HFSPlus.CatalogKey), TypeInfoPropertyName = "HFSPlusCatalogKey")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.CatalogLeafNode), TypeInfoPropertyName = "HFSPlusCatalogLeafNode")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.CatalogRecord), TypeInfoPropertyName = "HFSPlusCatalogRecord")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.CatalogRecord[]), TypeInfoPropertyName = "HFSPlusCatalogRecordArray")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.CatalogRecordType), TypeInfoPropertyName = "HFSPlusCatalogRecordType")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.ExtentDescriptor), TypeInfoPropertyName = "HFSPlusExtentDescriptor")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.ExtentDescriptor[]), TypeInfoPropertyName = "HFSPlusExtentDescriptorArray")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.ExtentsLeafNode), TypeInfoPropertyName = "HFSPlusExtentsLeafNode")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.ExtentsRecord), TypeInfoPropertyName = "HFSPlusExtentsRecord")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.ExtentsRecord[]), TypeInfoPropertyName = "HFSPlusExtentsRecordArray")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.FileRecord), TypeInfoPropertyName = "HFSPlusFileRecord")]
    [JsonSerializable(typeof(Data.Models.HFSPlus.ThreadRecord), TypeInfoPropertyName = "HFSPlusThreadRecord")]
    [JsonSerializable(typeof(Volume))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class HFSVolumePrinterContext : JsonSerializerContext { }
#endif

    public partial class HFS : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => JsonSerializer.Serialize(Model, HFSVolumePrinterContext.Default.Volume);
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("HFS Volume Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, MasterDirectoryBlock, VolumeName);
            Print(builder, "Extents Overflow File Header", Model.ExtentsHeaderNode?.HeaderRecord);
            Print(builder, ExtentsRecords);
            Print(builder, "Catalog File Header", Model.CatalogHeaderNode?.HeaderRecord);
            Print(builder, CatalogRecords, NameEncoding);

            // The HFS Plus volume embedded in an HFS wrapper
            GetEmbeddedVolume()?.PrintInformation(builder, recursive);
        }

        internal static void Print(StringBuilder builder, MasterDirectoryBlock mdb, string volumeName)
        {
            builder.AppendLine("  Master Directory Block:");
            builder.AppendLine("  -------------------------");

            builder.AppendLine(mdb.Signature, "  Signature");
            builder.AppendLine(mdb.CreationDate, "  Creation Date");
            builder.AppendLine(mdb.ModificationDate, "  Modification Date");
            builder.AppendLine(mdb.Attributes, "  Attributes");
            builder.AppendLine(mdb.RootFileCount, "  Root File Count");
            builder.AppendLine(mdb.VolumeBitmapStart, "  Volume Bitmap Start");
            builder.AppendLine(mdb.AllocationPointer, "  Allocation Pointer");
            builder.AppendLine(mdb.AllocationBlockCount, "  Allocation Block Count");
            builder.AppendLine(mdb.AllocationBlockSize, "  Allocation Block Size");
            builder.AppendLine(mdb.ClumpSize, "  Clump Size");
            builder.AppendLine(mdb.AllocationBlockStart, "  Allocation Block Start");
            builder.AppendLine(mdb.NextCatalogNodeID, "  Next Catalog Node ID");
            builder.AppendLine(mdb.FreeBlockCount, "  Free Block Count");
            builder.AppendLine(volumeName, "  Volume Name");
            builder.AppendLine(mdb.BackupDate, "  Backup Date");
            builder.AppendLine(mdb.BackupSequenceNumber, "  Backup Sequence Number");
            builder.AppendLine(mdb.WriteCount, "  Write Count");
            builder.AppendLine(mdb.ExtentsClumpSize, "  Extents Overflow File Clump Size");
            builder.AppendLine(mdb.CatalogClumpSize, "  Catalog File Clump Size");
            builder.AppendLine(mdb.RootDirectoryCount, "  Root Directory Count");
            builder.AppendLine(mdb.FileCount, "  File Count");
            builder.AppendLine(mdb.DirectoryCount, "  Directory Count");
            builder.AppendLine(mdb.FinderInfo, "  Finder Info");
            builder.AppendLine(mdb.VolumeCacheSize, "  Volume Cache Size");
            builder.AppendLine(mdb.VolumeBitmapCacheSize, "  Volume Bitmap Cache Size");
            builder.AppendLine(mdb.CommonVolumeCacheSize, "  Common Volume Cache Size");
            builder.AppendLine(mdb.ExtentsFileSize, "  Extents Overflow File Size");
            Print(builder, "  Extents Overflow File Extents", mdb.ExtentsFileExtents);
            builder.AppendLine(mdb.CatalogFileSize, "  Catalog File Size");
            Print(builder, "  Catalog File Extents", mdb.CatalogFileExtents);
            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, string title, HeaderRecord? header)
        {
            builder.AppendLine($"  {title}:");
            builder.AppendLine("  -------------------------");
            if (header is null)
            {
                builder.AppendLine("  No header record");
                builder.AppendLine();
                return;
            }

            builder.AppendLine(header.Depth, "  Depth");
            builder.AppendLine(header.RootNode, "  Root Node");
            builder.AppendLine(header.LeafRecordCount, "  Leaf Record Count");
            builder.AppendLine(header.FirstLeafNode, "  First Leaf Node");
            builder.AppendLine(header.LastLeafNode, "  Last Leaf Node");
            builder.AppendLine(header.NodeSize, "  Node Size");
            builder.AppendLine(header.MaximumKeyLength, "  Maximum Key Length");
            builder.AppendLine(header.NodeCount, "  Node Count");
            builder.AppendLine(header.FreeNodeCount, "  Free Node Count");
            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, ExtentsRecord[] records)
        {
            builder.AppendLine("  Extents Overflow File Records:");
            builder.AppendLine("  -------------------------");
            if (records.Length == 0)
            {
                builder.AppendLine("  No records");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < records.Length; i++)
            {
                var record = records[i];
                builder.AppendLine($"  Record {i}");
                builder.AppendLine(record.FileID, "    File ID");
                builder.AppendLine((byte)record.ForkType, "    Fork Type");
                builder.AppendLine(record.StartBlock, "    Start Block");
                Print(builder, "    Extents", record.Extents);
            }

            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, CatalogRecord[] records, Encoding encoding)
        {
            builder.AppendLine("  Catalog File Records:");
            builder.AppendLine("  -------------------------");
            if (records.Length == 0)
            {
                builder.AppendLine("  No records");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < records.Length; i++)
            {
                var record = records[i];
                builder.AppendLine($"  Record {i}");
                builder.AppendLine(record.Key.ParentID, "    Parent ID");
                builder.AppendLine(GetName(record.Key.Name, encoding), "    Name");
                builder.AppendLine((byte)record.RecordType, "    Record Type");

                if (record is DirectoryRecord directory)
                {
                    builder.AppendLine(directory.Flags, "    Flags");
                    builder.AppendLine(directory.Valence, "    Valence");
                    builder.AppendLine(directory.DirectoryID, "    Directory ID");
                    builder.AppendLine(directory.CreationDate, "    Creation Date");
                    builder.AppendLine(directory.ModificationDate, "    Modification Date");
                    builder.AppendLine(directory.BackupDate, "    Backup Date");
                }
                else if (record is FileRecord file)
                {
                    builder.AppendLine(file.Flags, "    Flags");
                    builder.AppendLine(file.FileType, "    File Type");
                    builder.AppendLine(file.FinderInfo.FileType, "    Finder Type");
                    builder.AppendLine(file.FinderInfo.Creator, "    Finder Creator");
                    builder.AppendLine((ushort)file.FinderInfo.Flags, "    Finder Flags");
                    builder.AppendLine(file.FileID, "    File ID");
                    builder.AppendLine(file.DataLogicalLength, "    Data Fork Logical Length");
                    builder.AppendLine(file.DataPhysicalLength, "    Data Fork Physical Length");
                    Print(builder, "    Data Fork Extents", file.DataExtents);
                    builder.AppendLine(file.ResourceLogicalLength, "    Resource Fork Logical Length");
                    builder.AppendLine(file.ResourcePhysicalLength, "    Resource Fork Physical Length");
                    Print(builder, "    Resource Fork Extents", file.ResourceExtents);
                    builder.AppendLine(file.CreationDate, "    Creation Date");
                    builder.AppendLine(file.ModificationDate, "    Modification Date");
                    builder.AppendLine(file.BackupDate, "    Backup Date");
                }
                else if (record is ThreadRecord thread)
                {
                    builder.AppendLine(thread.ParentID, "    Thread Parent ID");
                    builder.AppendLine(GetPascalString(thread.Name, encoding), "    Thread Name");
                }
            }

            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, string title, ExtentDescriptor[] extents)
        {
            builder.Append($"{title}:");
            foreach (var extent in extents)
            {
                builder.Append($" {extent.StartBlock}+{extent.BlockCount}");
            }

            builder.AppendLine();
        }
    }
}
