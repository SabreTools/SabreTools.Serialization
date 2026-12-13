using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.HFSPlus;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(Data.Models.HFS.CatalogKey), TypeInfoPropertyName = "HFSCatalogKey")]
    [JsonSerializable(typeof(Data.Models.HFS.CatalogLeafNode), TypeInfoPropertyName = "HFSCatalogLeafNode")]
    [JsonSerializable(typeof(Data.Models.HFS.CatalogRecord), TypeInfoPropertyName = "HFSCatalogRecord")]
    [JsonSerializable(typeof(Data.Models.HFS.CatalogRecord[]), TypeInfoPropertyName = "HFSCatalogRecordArray")]
    [JsonSerializable(typeof(Data.Models.HFS.CatalogRecordType), TypeInfoPropertyName = "HFSCatalogRecordType")]
    [JsonSerializable(typeof(Data.Models.HFS.ExtentDescriptor), TypeInfoPropertyName = "HFSExtentDescriptor")]
    [JsonSerializable(typeof(Data.Models.HFS.ExtentDescriptor[]), TypeInfoPropertyName = "HFSExtentDescriptorArray")]
    [JsonSerializable(typeof(Data.Models.HFS.ExtentsLeafNode), TypeInfoPropertyName = "HFSExtentsLeafNode")]
    [JsonSerializable(typeof(Data.Models.HFS.ExtentsRecord), TypeInfoPropertyName = "HFSExtentsRecord")]
    [JsonSerializable(typeof(Data.Models.HFS.ExtentsRecord[]), TypeInfoPropertyName = "HFSExtentsRecordArray")]
    [JsonSerializable(typeof(Data.Models.HFS.FileRecord), TypeInfoPropertyName = "HFSFileRecord")]
    [JsonSerializable(typeof(Data.Models.HFS.ThreadRecord), TypeInfoPropertyName = "HFSThreadRecord")]
    [JsonSerializable(typeof(Volume))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class HFSPlusVolumePrinterContext : JsonSerializerContext { }
#endif

    public partial class HFSPlus : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => JsonSerializer.Serialize(Model, HFSPlusVolumePrinterContext.Default.Volume);
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("HFS Plus Volume Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            Print(builder, VolumeHeader, VolumeName);
            Print(builder, "Extents Overflow File Header", Model.ExtentsHeaderNode?.HeaderRecord);
            Print(builder, ExtentsRecords);
            Print(builder, "Catalog File Header", Model.CatalogHeaderNode?.HeaderRecord);
            Print(builder, CatalogRecords);
        }

        internal static void Print(StringBuilder builder, VolumeHeader header, string volumeName)
        {
            builder.AppendLine("  Volume Header:");
            builder.AppendLine("  -------------------------");

            builder.AppendLine(header.Signature, "  Signature");
            builder.AppendLine(header.Version, "  Version");
            builder.AppendLine((uint)header.Attributes, "  Attributes");
            builder.AppendLine(header.LastMountedVersion, "  Last Mounted Version");
            builder.AppendLine(header.JournalInfoBlock, "  Journal Info Block");
            builder.AppendLine(header.CreationDate, "  Creation Date");
            builder.AppendLine(header.ModificationDate, "  Modification Date");
            builder.AppendLine(header.BackupDate, "  Backup Date");
            builder.AppendLine(header.CheckedDate, "  Checked Date");
            builder.AppendLine(header.FileCount, "  File Count");
            builder.AppendLine(header.FolderCount, "  Folder Count");
            builder.AppendLine(header.BlockSize, "  Block Size");
            builder.AppendLine(header.TotalBlocks, "  Total Blocks");
            builder.AppendLine(header.FreeBlocks, "  Free Blocks");
            builder.AppendLine(header.NextAllocation, "  Next Allocation");
            builder.AppendLine(header.ResourceClumpSize, "  Resource Fork Clump Size");
            builder.AppendLine(header.DataClumpSize, "  Data Fork Clump Size");
            builder.AppendLine(header.NextCatalogID, "  Next Catalog ID");
            builder.AppendLine(header.WriteCount, "  Write Count");
            builder.AppendLine(header.EncodingsBitmap, "  Encodings Bitmap");
            builder.AppendLine(header.FinderInfo, "  Finder Info");
            builder.AppendLine(volumeName, "  Volume Name");
            Print(builder, "  Allocation File", header.AllocationFile);
            Print(builder, "  Extents Overflow File", header.ExtentsFile);
            Print(builder, "  Catalog File", header.CatalogFile);
            Print(builder, "  Attributes File", header.AttributesFile);
            Print(builder, "  Startup File", header.StartupFile);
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
            builder.AppendLine((byte)header.BTreeType, "  B-tree Type");
            builder.AppendLine((byte)header.KeyCompareType, "  Key Compare Type");
            builder.AppendLine((uint)header.Attributes, "  Attributes");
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

        internal static void Print(StringBuilder builder, CatalogRecord[] records)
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
                builder.AppendLine(GetName(record.Key.Name), "    Name");
                builder.AppendLine((short)record.RecordType, "    Record Type");

                if (record is FolderRecord folder)
                {
                    builder.AppendLine((ushort)folder.Flags, "    Flags");
                    builder.AppendLine(folder.Valence, "    Valence");
                    builder.AppendLine(folder.FolderID, "    Folder ID");
                    builder.AppendLine(folder.CreationDate, "    Creation Date");
                    builder.AppendLine(folder.ContentModificationDate, "    Content Modification Date");
                    builder.AppendLine(folder.BackupDate, "    Backup Date");
                    builder.AppendLine(folder.Permissions.FileMode, "    File Mode");
                    builder.AppendLine(folder.TextEncoding, "    Text Encoding");
                }
                else if (record is FileRecord file)
                {
                    builder.AppendLine((ushort)file.Flags, "    Flags");
                    builder.AppendLine(file.FileID, "    File ID");
                    builder.AppendLine(file.FinderInfo.FileType, "    Finder Type");
                    builder.AppendLine(file.FinderInfo.Creator, "    Finder Creator");
                    builder.AppendLine((ushort)file.FinderInfo.Flags, "    Finder Flags");
                    builder.AppendLine(file.CreationDate, "    Creation Date");
                    builder.AppendLine(file.ContentModificationDate, "    Content Modification Date");
                    builder.AppendLine(file.BackupDate, "    Backup Date");
                    builder.AppendLine(file.Permissions.OwnerFlags, "    Owner Flags");
                    builder.AppendLine(file.Permissions.FileMode, "    File Mode");
                    builder.AppendLine(file.Permissions.Special, "    Special");
                    builder.AppendLine(file.TextEncoding, "    Text Encoding");
                    Print(builder, "    Data Fork", file.DataFork);
                    Print(builder, "    Resource Fork", file.ResourceFork);
                }
                else if (record is ThreadRecord thread)
                {
                    builder.AppendLine(thread.ParentID, "    Thread Parent ID");
                    builder.AppendLine(GetName(thread.Name), "    Thread Name");
                }
            }

            builder.AppendLine();
        }

        internal static void Print(StringBuilder builder, string title, ForkData fork)
        {
            builder.AppendLine(fork.LogicalSize, $"{title} Logical Size");
            builder.AppendLine(fork.TotalBlocks, $"{title} Total Blocks");
            Print(builder, $"{title} Extents", fork.Extents);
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
