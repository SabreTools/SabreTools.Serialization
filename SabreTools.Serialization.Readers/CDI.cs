using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Models.CDI;
using SabreTools.Data.Models.ISO9660;
using SabreTools.IO.Extensions;
using SabreTools.Matching;
using SabreTools.Numerics.Extensions;
using DirectoryRecord = SabreTools.Data.Models.CDI.DirectoryRecord;
using FileFlags = SabreTools.Data.Models.CDI.FileFlags;
using Volume = SabreTools.Data.Models.CDI.Volume;

#pragma warning disable IDE0017
namespace SabreTools.Serialization.Readers
{
    public class CDI : BaseBinaryReader<Volume>
    {
        /// <inheritdoc/>
        public override Volume? Deserialize(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            // Simple check for a valid stream length
            if (data.Length - data.Position < (Constants.SystemAreaSectors + 1) * Constants.MinimumSectorSize)
                return null;

            try
            {
                // Cache the current offset
                long initialOffset = data.Position;

                // Create a new Volume to fill
                var volume = new Volume();

                volume.SystemArea = data.ReadBytes(Constants.SystemAreaSectors * Constants.MinimumSectorSize);

                volume.DiscLabel = ParseDiscLabel(data);

                List<PathTableRecord[]> pathTables = [];
                foreach (var record in volume.DiscLabel)
                {
                    if (record is not FileStructureVolumeDescriptor descriptor)
                        continue;

                    var pathTable = ParsePathTable(data, descriptor, initialOffset);
                    pathTables.Add(pathTable);

                    foreach (var pathTableRecord in pathTable)
                    {
                        ParseDirectories(data, (uint)pathTableRecord.ExtentLocation, initialOffset, volume.Directories);
                    }
                }

                volume.PathTables = [.. pathTables];

                // Without a directory there is no file system
                if (volume.Directories.Count == 0)
                    return null;

                return volume;
            }
            catch
            {
                // Ignore the actual error
                return null;
            }
        }

        /// <summary>
        /// Parse a Stream into the records of a disc label
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled array of VolumeDescriptor, empty if the first record is not one of a CD-i disc</returns>
        public static VolumeDescriptor[] ParseDiscLabel(Stream data)
        {
            List<VolumeDescriptor> obj = [];

            bool terminated = false;
            while (data.Length - data.Position >= Constants.MinimumSectorSize)
            {
                var record = ParseDiscLabelRecord(data);
                if (record is null)
                    break;

                // Only more terminators can follow a terminator
                if (terminated && record.Type != VolumeDescriptorType.VOLUME_DESCRIPTOR_SET_TERMINATOR)
                    break;

                obj.Add(record);
                terminated = record.Type == VolumeDescriptorType.VOLUME_DESCRIPTOR_SET_TERMINATOR;
            }

            return [.. obj];
        }

        /// <summary>
        /// Parse a Stream into a record of a disc label
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled VolumeDescriptor on success, null on error</returns>
        public static VolumeDescriptor? ParseDiscLabelRecord(Stream data)
        {
            var type = (VolumeDescriptorType)data.ReadByteValue();
            byte[] identifier = data.ReadBytes(5);
            if (!identifier.EqualsExactly(Constants.StandardIdentifierCDI) && !identifier.EqualsExactly(Constants.PrototypeIdentifierCDI))
                return null;

            byte version = data.ReadByteValue();

            VolumeDescriptor obj = type switch
            {
                VolumeDescriptorType.PRIMARY_VOLUME_DESCRIPTOR => ParseFileStructureVolumeDescriptor(data),
                VolumeDescriptorType.SUPPLEMENTARY_VOLUME_DESCRIPTOR => ParseFileStructureVolumeDescriptor(data),
                VolumeDescriptorType.VOLUME_DESCRIPTOR_SET_TERMINATOR => new VolumeDescriptorSetTerminator { Reserved2041Bytes = data.ReadBytes(2041) },
                _ => new GenericVolumeDescriptor { Data = data.ReadBytes(2041) },
            };

            obj.Type = type;
            obj.Identifier = identifier;
            obj.Version = version;

            return obj;
        }

        /// <summary>
        /// Parse a Stream into a FileStructureVolumeDescriptor
        /// </summary>
        /// <param name="data">Stream to parse, after the header of the record</param>
        /// <returns>Filled FileStructureVolumeDescriptor</returns>
        public static FileStructureVolumeDescriptor ParseFileStructureVolumeDescriptor(Stream data)
        {
            var obj = new FileStructureVolumeDescriptor();

            obj.VolumeFlags = (VolumeFlags)data.ReadByteValue();
            obj.SystemIdentifier = data.ReadBytes(32);
            obj.VolumeIdentifier = data.ReadBytes(32);
            obj.Reserved12Bytes = data.ReadBytes(12);
            obj.VolumeSpaceSize = data.ReadUInt32BigEndian();
            obj.CodedCharacterSetIdentifier = data.ReadBytes(32);
            obj.ReservedBeforeNumberOfVolumes = data.ReadBytes(2);
            obj.NumberOfVolumes = data.ReadUInt16BigEndian();
            obj.ReservedBeforeAlbumSetSequenceNumber = data.ReadBytes(2);
            obj.AlbumSetSequenceNumber = data.ReadUInt16BigEndian();
            obj.ReservedBeforeLogicalBlockSize = data.ReadBytes(2);
            obj.LogicalBlockSize = data.ReadUInt16BigEndian();
            obj.ReservedBeforePathTableSize = data.ReadBytes(4);
            obj.PathTableSize = data.ReadUInt32BigEndian();
            obj.ReservedBeforePathTableAddress = data.ReadBytes(8);
            obj.PathTableAddress = data.ReadUInt32BigEndian();
            obj.Reserved38Bytes = data.ReadBytes(38);
            obj.AlbumIdentifier = data.ReadBytes(128);
            obj.PublisherIdentifier = data.ReadBytes(128);
            obj.DataPreparerIdentifier = data.ReadBytes(128);
            obj.ApplicationIdentifier = data.ReadBytes(128);
            obj.CopyrightFileName = data.ReadBytes(32);
            obj.ReservedAfterCopyrightFileName = data.ReadBytes(5);
            obj.AbstractFileName = data.ReadBytes(32);
            obj.ReservedAfterAbstractFileName = data.ReadBytes(5);
            obj.BibliographicFileName = data.ReadBytes(32);
            obj.ReservedAfterBibliographicFileName = data.ReadBytes(5);
            obj.CreationDateTime = ISO9660.ParseDecDateTime(data);
            obj.ModificationDateTime = ISO9660.ParseDecDateTime(data);
            obj.ExpirationDateTime = ISO9660.ParseDecDateTime(data);
            obj.EffectiveDateTime = ISO9660.ParseDecDateTime(data);
            obj.FileStructureVersion = data.ReadByteValue();
            obj.ReservedByte = data.ReadByteValue();
            obj.ApplicationUse = data.ReadBytes(512);
            obj.Reserved653Bytes = data.ReadBytes(653);

            return obj;
        }

        /// <summary>
        /// Parse a Stream into the path table of a File Structure Volume Descriptor
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="descriptor">File Structure Volume Descriptor to read the path table of</param>
        /// <param name="initialOffset">Offset of the volume in the stream</param>
        /// <returns>Filled array of PathTableRecord, empty if it cannot be read</returns>
        public static PathTableRecord[] ParsePathTable(Stream data, FileStructureVolumeDescriptor descriptor, long initialOffset)
        {
            long tableOffset = initialOffset + ((long)descriptor.PathTableAddress * Constants.MinimumSectorSize);
            if (tableOffset >= data.Length)
                return [];

            data.SeekIfPossible(tableOffset, SeekOrigin.Begin);

            // Only read the records that are in the stream
            // A directory number has 16 bits, and a record has 8 bytes and a name of up to 28 characters
            const int maxTableSize = ushort.MaxValue * (8 + 28);
            int tableSize = (int)Math.Min(Math.Min(descriptor.PathTableSize, data.Length - tableOffset), maxTableSize);
            return ISO9660.ParsePathTable(data, tableSize, littleEndian: false) ?? [];
        }

        /// <summary>
        /// Parse a Stream into a directory and all directories below it
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="blockAddress">First block of the directory</param>
        /// <param name="initialOffset">Offset of the volume in the stream</param>
        /// <param name="directories">Map of directories to add to, directories already in it are not read again</param>
        public static void ParseDirectories(Stream data, uint blockAddress, long initialOffset, Dictionary<uint, DirectoryBlock[]> directories)
        {
            var pending = new Queue<uint>();
            pending.Enqueue(blockAddress);
            while (pending.Count > 0)
            {
                uint address = pending.Dequeue();
                if (directories.ContainsKey(address))
                    continue;

                var directory = ParseDirectory(data, address, initialOffset);
                if (directory is null)
                    continue;

                directories.Add(address, directory);

                // The path table can miss directories
                foreach (var block in directory)
                {
                    foreach (var dr in block.DirectoryRecords)
                    {
                        if ((dr.Attributes & FileAttributeFlags.DIRECTORY) != 0)
                            pending.Enqueue(dr.FileBlockAddress);
                    }
                }
            }
        }

        /// <summary>
        /// Parse a Stream into the blocks of a directory
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="blockAddress">First block of the directory</param>
        /// <param name="initialOffset">Offset of the volume in the stream</param>
        /// <returns>Filled array of DirectoryBlock on success, null on error</returns>
        public static DirectoryBlock[]? ParseDirectory(Stream data, uint blockAddress, long initialOffset)
        {
            List<DirectoryBlock> obj = [];

            // The first record describes the directory itself, with its size
            // A block that starts with such a record is the first block of a directory, so each block is only read once
            long blockOffset = initialOffset + ((long)blockAddress * Constants.MinimumSectorSize);
            long directoryEnd = blockOffset + Constants.MinimumSectorSize;
            while (blockOffset < directoryEnd && data.Length - blockOffset >= Constants.MinimumSectorSize)
            {
                data.SeekIfPossible(blockOffset, SeekOrigin.Begin);
                var block = ParseDirectoryBlock(data);
                if (block.DirectoryRecords.Length == 0)
                    break;

                bool firstBlock = block.DirectoryRecords[0].FileName.EqualsExactly(Constants.CurrentDirectory);
                if (firstBlock != (obj.Count == 0))
                    break;

                if (firstBlock)
                    directoryEnd = blockOffset + block.DirectoryRecords[0].FileSize;

                obj.Add(block);
                blockOffset += Constants.MinimumSectorSize;
            }

            // Return error (null) if there is no directory
            if (obj.Count == 0)
                return null;

            return [.. obj];
        }

        /// <summary>
        /// Parse a Stream into a DirectoryBlock
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled DirectoryBlock</returns>
        public static DirectoryBlock ParseDirectoryBlock(Stream data)
        {
            var obj = new DirectoryBlock();

            // Records that do not fit are left in the unused bytes
            List<DirectoryRecord> records = [];
            int remaining = Constants.MinimumSectorSize;
            while (remaining > 0)
            {
                byte recordLength = data.PeekByteValue();
                if (recordLength > remaining)
                    break;

                var record = ParseDirectoryRecord(data);
                if (record is null)
                    break;

                records.Add(record);
                remaining -= recordLength;
            }

            obj.DirectoryRecords = [.. records];
            obj.UnusedBytes = data.ReadBytes(remaining);

            return obj;
        }

        /// <summary>
        /// Parse a Stream into a DirectoryRecord
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled DirectoryRecord on success, null without moving the position on error</returns>
        public static DirectoryRecord? ParseDirectoryRecord(Stream data)
        {
            // A record has 42 bytes, its name and the padding byte
            if (data.PeekByteValue() < 43)
                return null;

            byte[] header = data.PeekBytes(33);
            int minimumLength = 42 + header[32] + (header[32] % 2 == 0 ? 1 : 0);
            if (header[32] == 0 || header[0] < minimumLength)
                return null;

            var obj = new DirectoryRecord();

            obj.RecordLength = data.ReadByteValue();
            obj.ExtendedAttributeRecordLength = data.ReadByteValue();
            obj.ReservedBeforeFileBlockAddress = data.ReadBytes(4);
            obj.FileBlockAddress = data.ReadUInt32BigEndian();
            obj.ReservedBeforeFileSize = data.ReadBytes(4);
            obj.FileSize = data.ReadUInt32BigEndian();
            obj.CreationDateTime = ISO9660.ParseDirectoryRecordDateTime(data);
            obj.FileFlags = (FileFlags)data.ReadByteValue();
            obj.FileUnitSize = data.ReadByteValue();
            obj.InterleaveGapSize = data.ReadByteValue();
            obj.ReservedBeforeAlbumSetSequenceNumber = data.ReadBytes(2);
            obj.AlbumSetSequenceNumber = data.ReadUInt16BigEndian();
            obj.FileNameSize = data.ReadByteValue();
            obj.FileName = data.ReadBytes(obj.FileNameSize);
            if (obj.FileNameSize % 2 == 0)
                obj.PaddingByte = data.ReadByteValue();

            obj.OwnerGroupID = data.ReadUInt16BigEndian();
            obj.OwnerUserID = data.ReadUInt16BigEndian();
            obj.Attributes = (FileAttributeFlags)data.ReadUInt16BigEndian();
            obj.ReservedBeforeFileNumber = data.ReadBytes(2);
            obj.FileNumber = data.ReadByteValue();
            obj.ReservedAfterFileNumber = data.ReadBytes(obj.RecordLength - minimumLength);

            return obj;
        }
    }
}
