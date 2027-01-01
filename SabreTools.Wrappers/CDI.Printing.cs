using System;
using System.Text;
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
using System.Text.Json;
using System.Text.Json.Serialization;
#endif
using SabreTools.Data.Models.CDI;
using SabreTools.Text.Extensions;

namespace SabreTools.Wrappers
{
#if NET462_OR_GREATER || NETCOREAPP || NETSTANDARD2_0_OR_GREATER
    [JsonSerializable(typeof(DirectoryRecord), TypeInfoPropertyName = "CDIDirectoryRecord")]
    [JsonSerializable(typeof(DirectoryRecord[]), TypeInfoPropertyName = "CDIDirectoryRecordArray")]
    [JsonSerializable(typeof(FileFlags), TypeInfoPropertyName = "CDIFileFlags")]
    [JsonSerializable(typeof(Volume))]
    [JsonSourceGenerationOptions(IncludeFields = true, WriteIndented = true)]
    internal partial class CDIVolumePrinterContext : JsonSerializerContext { }
#endif

    public partial class CDI : IPrintable
    {
#if NET20 || NET35 || NET40 || NET452
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => Newtonsoft.Json.JsonConvert.SerializeObject(Model, _jsonSerializerOptions);
#else
        /// <inheritdoc/>
        public string ExportJSON(bool recursive) => JsonSerializer.Serialize(Model, CDIVolumePrinterContext.Default.Volume);
#endif

        /// <inheritdoc/>
        public void PrintInformation(StringBuilder builder, bool recursive)
        {
            builder.AppendLine("CD-i Volume Information:");
            builder.AppendLine("-------------------------");
            builder.AppendLine();

            PrintBytes(builder, Model.SystemArea, "  System Area");
            builder.AppendLine();

            foreach (var record in DiscLabel)
            {
                Print(builder, record);
            }

            foreach (var pathTable in PathTables)
            {
                Print(builder, pathTable);
            }

            foreach (var kvp in Directories)
            {
                Print(builder, kvp.Key, kvp.Value);
            }
        }

        /// <summary>
        /// Print a record of the disc label
        /// </summary>
        internal static void Print(StringBuilder builder, Data.Models.ISO9660.VolumeDescriptor record)
        {
            builder.AppendLine("  Disc Label Record:");
            builder.AppendLine("  -------------------------");

            builder.AppendLine((byte)record.Type, "  Type");
            builder.AppendLine(GetText(record.Identifier), "  Identifier");
            builder.AppendLine(record.Version, "  Version");

            if (record is FileStructureVolumeDescriptor fsvd)
                Print(builder, fsvd);
            else if (record is Data.Models.ISO9660.VolumeDescriptorSetTerminator terminator)
                PrintBytes(builder, terminator.Reserved2041Bytes, "  Reserved 2041 Bytes");
            else if (record is Data.Models.ISO9660.GenericVolumeDescriptor generic)
                PrintBytes(builder, generic.Data, "  Data");

            builder.AppendLine();
        }

        /// <summary>
        /// Print the fields of a File Structure Volume Descriptor
        /// </summary>
        private static void Print(StringBuilder builder, FileStructureVolumeDescriptor fsvd)
        {
            builder.AppendLine((byte)fsvd.VolumeFlags, "  Volume Flags");
            builder.AppendLine(GetText(fsvd.SystemIdentifier), "  System Identifier");
            builder.AppendLine(GetText(fsvd.VolumeIdentifier), "  Volume Identifier");
            builder.AppendLine(fsvd.Reserved12Bytes, "  Reserved 12 Bytes");
            builder.AppendLine(fsvd.VolumeSpaceSize, "  Volume Space Size");
            builder.AppendLine(fsvd.CodedCharacterSetIdentifier, "  Coded Character Set Identifier");
            builder.AppendLine(fsvd.ReservedBeforeNumberOfVolumes, "  Reserved Before Number Of Volumes");
            builder.AppendLine(fsvd.NumberOfVolumes, "  Number Of Volumes");
            builder.AppendLine(fsvd.ReservedBeforeAlbumSetSequenceNumber, "  Reserved Before Album Set Sequence Number");
            builder.AppendLine(fsvd.AlbumSetSequenceNumber, "  Album Set Sequence Number");
            builder.AppendLine(fsvd.ReservedBeforeLogicalBlockSize, "  Reserved Before Logical Block Size");
            builder.AppendLine(fsvd.LogicalBlockSize, "  Logical Block Size");
            builder.AppendLine(fsvd.ReservedBeforePathTableSize, "  Reserved Before Path Table Size");
            builder.AppendLine(fsvd.PathTableSize, "  Path Table Size");
            builder.AppendLine(fsvd.ReservedBeforePathTableAddress, "  Reserved Before Path Table Address");
            builder.AppendLine(fsvd.PathTableAddress, "  Path Table Address");
            builder.AppendLine(fsvd.Reserved38Bytes, "  Reserved 38 Bytes");
            builder.AppendLine(GetText(fsvd.AlbumIdentifier), "  Album Identifier");
            builder.AppendLine(GetText(fsvd.PublisherIdentifier), "  Publisher Identifier");
            builder.AppendLine(GetText(fsvd.DataPreparerIdentifier), "  Data Preparer Identifier");
            builder.AppendLine(GetText(fsvd.ApplicationIdentifier), "  Application Identifier");
            builder.AppendLine(GetText(fsvd.CopyrightFileName), "  Copyright File Name");
            builder.AppendLine(fsvd.ReservedAfterCopyrightFileName, "  Reserved After Copyright File Name");
            builder.AppendLine(GetText(fsvd.AbstractFileName), "  Abstract File Name");
            builder.AppendLine(fsvd.ReservedAfterAbstractFileName, "  Reserved After Abstract File Name");
            builder.AppendLine(GetText(fsvd.BibliographicFileName), "  Bibliographic File Name");
            builder.AppendLine(fsvd.ReservedAfterBibliographicFileName, "  Reserved After Bibliographic File Name");
            builder.AppendLine(Format(fsvd.CreationDateTime), "  Creation Date Time");
            builder.AppendLine(Format(fsvd.ModificationDateTime), "  Modification Date Time");
            builder.AppendLine(Format(fsvd.ExpirationDateTime), "  Expiration Date Time");
            builder.AppendLine(Format(fsvd.EffectiveDateTime), "  Effective Date Time");
            builder.AppendLine(fsvd.FileStructureVersion, "  File Structure Version");
            builder.AppendLine(fsvd.ReservedByte, "  Reserved Byte");
            PrintBytes(builder, fsvd.ApplicationUse, "  Application Use");
            PrintBytes(builder, fsvd.Reserved653Bytes, "  Reserved 653 Bytes");
        }

        /// <summary>
        /// Print a path table
        /// </summary>
        internal static void Print(StringBuilder builder, Data.Models.ISO9660.PathTableRecord[] pathTable)
        {
            builder.AppendLine("  Path Table:");
            builder.AppendLine("  -------------------------");
            if (pathTable.Length == 0)
            {
                builder.AppendLine("  No path table records");
                builder.AppendLine();
                return;
            }

            for (int i = 0; i < pathTable.Length; i++)
            {
                var record = pathTable[i];
                builder.AppendLine($"  Path Table Record {i + 1}");
                builder.AppendLine(record.DirectoryIdentifierLength, "    Directory Identifier Length");
                builder.AppendLine(record.ExtendedAttributeRecordLength, "    Extended Attribute Record Length");
                builder.AppendLine(record.ExtentLocation, "    Extent Location");
                builder.AppendLine(record.ParentDirectoryNumber, "    Parent Directory Number");
                builder.AppendLine(GetText(record.DirectoryIdentifier), "    Directory Identifier");
                builder.AppendLine(record.PaddingField, "    Padding Field");
            }

            builder.AppendLine();
        }

        /// <summary>
        /// Print all records of a directory
        /// </summary>
        internal static void Print(StringBuilder builder, uint blockAddress, DirectoryBlock[] blocks)
        {
            builder.AppendLine($"  Directory (Block {blockAddress}):");
            builder.AppendLine("  -------------------------");

            foreach (var block in blocks)
            {
                foreach (var dr in block.DirectoryRecords)
                {
                    Print(builder, dr);
                }

                PrintBytes(builder, block.UnusedBytes, "    Unused Bytes");
            }

            builder.AppendLine();
        }

        /// <summary>
        /// Print a directory record
        /// </summary>
        private static void Print(StringBuilder builder, DirectoryRecord dr)
        {
            builder.AppendLine("    Directory Record:");
            builder.AppendLine("    -------------------------");

            builder.AppendLine(dr.RecordLength, "    Record Length");
            builder.AppendLine(dr.ExtendedAttributeRecordLength, "    Extended Attribute Record Length");
            builder.AppendLine(dr.ReservedBeforeFileBlockAddress, "    Reserved Before File Block Address");
            builder.AppendLine(dr.FileBlockAddress, "    File Block Address");
            builder.AppendLine(dr.ReservedBeforeFileSize, "    Reserved Before File Size");
            builder.AppendLine(dr.FileSize, "    File Size");
            builder.AppendLine(Format(dr.CreationDateTime), "    Creation Date Time");
            builder.AppendLine((byte)dr.FileFlags, "    File Flags");
            builder.AppendLine(dr.FileUnitSize, "    File Unit Size");
            builder.AppendLine(dr.InterleaveGapSize, "    Interleave Gap Size");
            builder.AppendLine(dr.ReservedBeforeAlbumSetSequenceNumber, "    Reserved Before Album Set Sequence Number");
            builder.AppendLine(dr.AlbumSetSequenceNumber, "    Album Set Sequence Number");
            builder.AppendLine(dr.FileNameSize, "    File Name Size");
            builder.AppendLine(GetText(dr.FileName), "    File Name");
            builder.AppendLine(dr.PaddingByte, "    Padding Byte");
            builder.AppendLine(dr.OwnerGroupID, "    Owner Group ID");
            builder.AppendLine(dr.OwnerUserID, "    Owner User ID");
            builder.AppendLine((ushort)dr.Attributes, "    Attributes");
            builder.AppendLine("    Attributes (Parsed)");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.OWNER_READ) != 0, "      Owner Read");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.OWNER_EXECUTE) != 0, "      Owner Execute");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.GROUP_READ) != 0, "      Group Read");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.GROUP_EXECUTE) != 0, "      Group Execute");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.WORLD_READ) != 0, "      World Read");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.WORLD_EXECUTE) != 0, "      World Execute");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.CDDA) != 0, "      CD-DA");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.DIRECTORY) != 0, "      Directory");
            builder.AppendLine((dr.Attributes & FileAttributeFlags.RESERVED_MASK) != 0, "      Reserved Bits Set");
            builder.AppendLine(dr.ReservedBeforeFileNumber, "    Reserved Before File Number");
            builder.AppendLine(dr.FileNumber, "    File Number");
            builder.AppendLine(dr.ReservedAfterFileNumber, "    Reserved After File Number");
            builder.AppendLine();
        }

        #region Helpers

        /// <summary>
        /// Get a date and time without a time zone offset, as CD-i volumes do not record one
        /// </summary>
        private static string Format(Data.Models.ISO9660.DecDateTime dt)
            => $"{GetText(dt.Year)}-{GetText(dt.Month)}-{GetText(dt.Day)} {GetText(dt.Hour)}:{GetText(dt.Minute)}:{GetText(dt.Second)}.{GetText(dt.Centisecond)} (Reserved 0x{dt.TimezoneOffset:X2})";

        /// <inheritdoc cref="Format(Data.Models.ISO9660.DecDateTime)"/>
        private static string Format(Data.Models.ISO9660.DirectoryRecordDateTime drdt)
            => $"{1900 + drdt.YearsSince1990:0000}-{drdt.Month:00}-{drdt.Day:00} {drdt.Hour:00}:{drdt.Minute:00}:{drdt.Second:00} (Reserved 0x{drdt.TimezoneOffset:X2})";

        /// <summary>
        /// Get the text of a field, or its bytes if it does not hold text
        /// </summary>
        private static string GetText(byte[] value)
            => Array.Exists(value, b => b < 0x20) ? BitConverter.ToString(value).Replace('-', ' ') : ISO9660.UTF8OrLatin1.GetString(value);

        /// <summary>
        /// Print if a long field is zeroed
        /// </summary>
        private static void PrintBytes(StringBuilder builder, byte[] value, string prefix)
            => builder.AppendLine(Array.TrueForAll(value, b => b == 0) ? "Zeroed" : "Not Zeroed", prefix);

        #endregion
    }
}
