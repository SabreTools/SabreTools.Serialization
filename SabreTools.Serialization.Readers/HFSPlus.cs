using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFSPlus;
using SabreTools.IO.Extensions;
using SabreTools.Numerics.Extensions;
using ForkType = SabreTools.Data.Models.HFS.ForkType;
using Node = SabreTools.Data.Models.HFS.Node;
using NodeType = SabreTools.Data.Models.HFS.NodeType;

#pragma warning disable IDE0017 // Simplify object initialization
namespace SabreTools.Serialization.Readers
{
    public class HFSPlus : BaseBinaryReader<Volume>
    {
        /// <inheritdoc/>
        /// <remarks>The volume is read from the position of the stream</remarks>
        public override Volume? Deserialize(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            // Simple check for a valid stream length
            if (data.Length - data.Position < Constants.VolumeHeaderOffset + Constants.VolumeHeaderSize)
                return null;

            try
            {
                // Cache the current offset
                long initialOffset = data.Position;

                // Create a new Volume to fill
                var volume = new Volume();
                volume.VolumeOffset = initialOffset;

                // Read the boot blocks and the volume header
                volume.BootBlocks = data.ReadBytes(Constants.VolumeHeaderOffset);

                // The version and the size of the allocation blocks are not checked, values that are not valid end in the checks of the lengths
                var header = ParseVolumeHeader(data);
                if (header.Signature != Constants.Signature && header.Signature != Constants.HFSXSignature)
                    return null;

                volume.VolumeHeader = header;

                // Read the extents overflow file, which has all of its extents in the volume header
                List<Node> extentsLeafNodes = [];
                volume.ExtentsHeaderNode = ParseTree(data, volume, header.ExtentsFile.Extents, header.ExtentsFile.LogicalSize, extentsLeafNodes, ParseExtentsLeafNode);
                volume.ExtentsLeafNodes = [.. extentsLeafNodes];

                // Read the catalog file, whose extents can continue in the extents overflow file
                var catalogExtents = volume.GetForkExtents(Constants.CatalogFileID, ForkType.DATA, header.CatalogFile.Extents);
                List<Node> catalogLeafNodes = [];
                volume.CatalogHeaderNode = ParseTree(data, volume, catalogExtents, header.CatalogFile.LogicalSize, catalogLeafNodes, ParseCatalogLeafNode);
                if (volume.CatalogHeaderNode?.Descriptor.Type != NodeType.HEADER)
                    return null;

                volume.CatalogLeafNodes = [.. catalogLeafNodes];

                return volume;
            }
            catch
            {
                // Ignore the actual error
                return null;
            }
        }

        #region B-trees

        /// <summary>
        /// Parse the header node and the leaf nodes of a B-tree file
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="volume">Volume with the volume header</param>
        /// <param name="extents">Extents of the file</param>
        /// <param name="fileSize">Size of the file in bytes</param>
        /// <param name="leafNodes">Filled with the leaf nodes, from the first leaf node on</param>
        /// <param name="parseLeafNode">Parses the bytes of a leaf node</param>
        /// <returns>Node 0 on success, also if it is no header node or its node size is not valid, null if it cannot be read</returns>
        public static HeaderNode? ParseTree(Stream data, Volume volume, ExtentDescriptor[] extents, ulong fileSize, List<Node> leafNodes, Func<byte[], Node> parseLeafNode)
        {
            // Node 0 has at least the minimum size of a node, its size is in its header record
            var headerBytes = ReadForkBytes(data, volume, extents, 0, Constants.MinimumNodeSize);
            if (headerBytes is null)
                return null;

            // Node 0 is kept even if it is no header node, but then no leaf nodes are read
            var header = ParseHeaderNode(headerBytes);
            if (header.Descriptor.Type != NodeType.HEADER)
                return header;

            // The node size is a power of 2 from 512 bytes, the field holds none above 32768 bytes
            int nodeSize = header.HeaderRecord.NodeSize;
            if (nodeSize < Constants.MinimumNodeSize || (nodeSize & (nodeSize - 1)) != 0)
                return header;

            // The map record of a larger node reaches past the first 512 bytes
            if (nodeSize > Constants.MinimumNodeSize)
            {
                headerBytes = ReadForkBytes(data, volume, extents, 0, nodeSize);
                if (headerBytes is null)
                    return header;

                header = ParseHeaderNode(headerBytes);
            }

            // Follow the leaf nodes from the first one, each node once, so that a loop of forward links ends
            ulong nodeCount = fileSize / (ulong)nodeSize;
            uint current = header.HeaderRecord.FirstLeafNode;
            var visited = new HashSet<uint>();
            while (current != 0 && current < nodeCount && visited.Add(current))
            {
                var nodeBytes = ReadForkBytes(data, volume, extents, current * nodeSize, nodeSize);
                if (nodeBytes is null)
                    break;

                var leafNode = parseLeafNode(nodeBytes);
                leafNodes.Add(leafNode);
                current = leafNode.Descriptor.ForwardLink;
            }

            return header;
        }

        /// <summary>
        /// Read bytes of a fork
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="volume">Volume with the volume header</param>
        /// <param name="extents">Extents of the fork</param>
        /// <param name="forkOffset">Offset in the fork</param>
        /// <param name="length">Number of bytes to read</param>
        /// <returns>Bytes read on success, null if they are not all in the extents and the data</returns>
        /// <remarks>A node can be larger than an allocation block and reach over more than one extent</remarks>
        public static byte[]? ReadForkBytes(Stream data, Volume volume, ExtentDescriptor[] extents, long forkOffset, int length)
        {
            var bytes = new byte[length];
            int read = 0;
            while (read < length)
            {
                long dataOffset = volume.GetDataOffset(extents, forkOffset + read, out long available);
                int count = available < length - read ? (int)available : length - read;
                if (dataOffset < 0 || dataOffset + count > data.Length)
                    return null;

                data.SeekIfPossible(dataOffset, SeekOrigin.Begin);
                byte[] chunk = data.ReadBytes(count);
                Array.Copy(chunk, 0, bytes, read, count);
                read += count;
            }

            return bytes;
        }

        /// <summary>
        /// Parse a byte array into a leaf node of the extents overflow file
        /// </summary>
        /// <param name="data">Bytes of the node to parse</param>
        /// <returns>Filled Extents Leaf Node, or a Generic Node if its records cannot be read</returns>
        public static Node ParseExtentsLeafNode(byte[] data)
        {
            int offset = 0;
            var descriptor = HFS.ParseNodeDescriptor(data, ref offset);
            var recordOffsets = HFS.ParseRecordOffsets(data, descriptor);
            var records = HFS.ParseRecords(data, recordOffsets, ParseExtentsRecord, out byte[] freeSpace);
            if (records is null)
                return HFS.ParseGenericNode(data, descriptor, recordOffsets);

            var obj = new ExtentsLeafNode();

            obj.Descriptor = descriptor;
            obj.RecordOffsets = recordOffsets;
            obj.Records = records;
            obj.FreeSpace = freeSpace;

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a leaf node of the catalog file
        /// </summary>
        /// <param name="data">Bytes of the node to parse</param>
        /// <returns>Filled Catalog Leaf Node, or a Generic Node if its records cannot be read</returns>
        public static Node ParseCatalogLeafNode(byte[] data)
        {
            int offset = 0;
            var descriptor = HFS.ParseNodeDescriptor(data, ref offset);
            var recordOffsets = HFS.ParseRecordOffsets(data, descriptor);
            var records = HFS.ParseRecords(data, recordOffsets, ParseCatalogRecord, out byte[] freeSpace);
            if (records is null)
                return HFS.ParseGenericNode(data, descriptor, recordOffsets);

            var obj = new CatalogLeafNode();

            obj.Descriptor = descriptor;
            obj.RecordOffsets = recordOffsets;
            obj.Records = records;
            obj.FreeSpace = freeSpace;

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Header Node
        /// </summary>
        /// <param name="data">Bytes of the node to parse, at least 512</param>
        /// <returns>Filled Header Node</returns>
        public static HeaderNode ParseHeaderNode(byte[] data)
        {
            var obj = new HeaderNode();

            int offset = 0;
            obj.Descriptor = HFS.ParseNodeDescriptor(data, ref offset);
            obj.HeaderRecord = ParseHeaderRecord(data, ref offset);
            obj.UserDataRecord = data.ReadBytes(ref offset, 128);
            obj.MapRecord = data.ReadBytes(ref offset, data.Length - offset - (obj.RecordOffsets.Length * 2));

            // The offset of the first record is the last one in the node
            for (int i = obj.RecordOffsets.Length - 1; i >= 0; i--)
            {
                obj.RecordOffsets[i] = data.ReadUInt16BigEndian(ref offset);
            }

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Header Record
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Header Record</returns>
        public static HeaderRecord ParseHeaderRecord(byte[] data, ref int offset)
        {
            var obj = new HeaderRecord();

            obj.Depth = data.ReadUInt16BigEndian(ref offset);
            obj.RootNode = data.ReadUInt32BigEndian(ref offset);
            obj.LeafRecordCount = data.ReadUInt32BigEndian(ref offset);
            obj.FirstLeafNode = data.ReadUInt32BigEndian(ref offset);
            obj.LastLeafNode = data.ReadUInt32BigEndian(ref offset);
            obj.NodeSize = data.ReadUInt16BigEndian(ref offset);
            obj.MaximumKeyLength = data.ReadUInt16BigEndian(ref offset);
            obj.NodeCount = data.ReadUInt32BigEndian(ref offset);
            obj.FreeNodeCount = data.ReadUInt32BigEndian(ref offset);
            obj.Reserved1 = data.ReadUInt16BigEndian(ref offset);
            obj.ClumpSize = data.ReadUInt32BigEndian(ref offset);
            obj.BTreeType = (BTreeType)data.ReadByteValue(ref offset);
            obj.KeyCompareType = (KeyCompareType)data.ReadByteValue(ref offset);
            obj.Attributes = (BTreeAttributes)data.ReadUInt32BigEndian(ref offset);
            for (int i = 0; i < obj.Reserved3.Length; i++)
            {
                obj.Reserved3[i] = data.ReadUInt32BigEndian(ref offset);
            }

            return obj;
        }

        #endregion

        #region Records

        /// <summary>
        /// Parse a leaf record of the extents overflow file
        /// </summary>
        /// <param name="data">Leaf record to parse</param>
        /// <returns>Filled Extents Record, null if the record does not have the length of an extents record</returns>
        public static ExtentsRecord? ParseExtentsRecord(byte[] data)
        {
            // The key is 12 bytes, the data an extent record
            if (data.Length != 12 + (Constants.ExtentRecordLength * 8))
                return null;

            int offset = 0;
            var obj = new ExtentsRecord();

            obj.KeyLength = data.ReadUInt16BigEndian(ref offset);
            obj.ForkType = (ForkType)data.ReadByteValue(ref offset);
            obj.Pad = data.ReadByteValue(ref offset);
            obj.FileID = data.ReadUInt32BigEndian(ref offset);
            obj.StartBlock = data.ReadUInt32BigEndian(ref offset);
            obj.Extents = ParseExtentRecord(data, ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a leaf record of the catalog file
        /// </summary>
        /// <param name="data">Leaf record to parse</param>
        /// <returns>Filled Catalog Record, null if the record has an unknown type or does not have the length of its type</returns>
        public static CatalogRecord? ParseCatalogRecord(byte[] data)
        {
            if (data.Length < 8)
                return null;

            // The name is a length and UTF-16 code units in the rest of the key, the record data starts at the next
            // even offset after the key
            int keyLength = (data[0] << 8) | data[1];
            int nameLength = (data[6] << 8) | data[7];
            int dataOffset = (keyLength + 3) & ~1;
            if (6 + (nameLength * 2) > keyLength || dataOffset + 2 > data.Length)
                return null;

            int offset = 0;
            var key = ParseCatalogKey(data, ref offset);
            key.Padding = data.ReadBytes(ref offset, dataOffset - offset);

            // The size of a thread record depends on the length of its name, as it stores only the characters in use
            int remaining = data.Length - offset;
            CatalogRecord? obj = (CatalogRecordType)((data[offset] << 8) | data[offset + 1]) switch
            {
                CatalogRecordType.FOLDER when remaining == Constants.FolderRecordSize => ParseFolderRecord(data, ref offset),
                CatalogRecordType.FILE when remaining == Constants.FileRecordSize => ParseFileRecord(data, ref offset),
                CatalogRecordType.FOLDER_THREAD when remaining == GetThreadRecordSize(data, offset) => ParseThreadRecord(data, ref offset),
                CatalogRecordType.FILE_THREAD when remaining == GetThreadRecordSize(data, offset) => ParseThreadRecord(data, ref offset),
                _ => null,
            };

            if (obj is not null)
                obj.Key = key;

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Catalog Key
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Catalog Key</returns>
        public static CatalogKey ParseCatalogKey(byte[] data, ref int offset)
        {
            var obj = new CatalogKey();

            obj.KeyLength = data.ReadUInt16BigEndian(ref offset);
            obj.ParentID = data.ReadUInt32BigEndian(ref offset);
            int nameLength = data.ReadUInt16BigEndian(ref offset);
            obj.Name = data.ReadBytes(ref offset, nameLength * 2);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Folder Record
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset of the record type in the byte array</param>
        /// <returns>Filled Folder Record</returns>
        public static FolderRecord ParseFolderRecord(byte[] data, ref int offset)
        {
            var obj = new FolderRecord();

            obj.RecordType = (CatalogRecordType)data.ReadInt16BigEndian(ref offset);
            obj.Flags = (CatalogRecordFlags)data.ReadUInt16BigEndian(ref offset);
            obj.Valence = data.ReadUInt32BigEndian(ref offset);
            obj.FolderID = data.ReadUInt32BigEndian(ref offset);
            obj.CreationDate = data.ReadUInt32BigEndian(ref offset);
            obj.ContentModificationDate = data.ReadUInt32BigEndian(ref offset);
            obj.AttributeModificationDate = data.ReadUInt32BigEndian(ref offset);
            obj.AccessDate = data.ReadUInt32BigEndian(ref offset);
            obj.BackupDate = data.ReadUInt32BigEndian(ref offset);
            obj.Permissions = ParseBSDInfo(data, ref offset);
            obj.FinderInfo = HFS.ParseDirectoryInfo(data, ref offset);
            obj.ExtendedFinderInfo = HFS.ParseExtendedDirectoryInfo(data, ref offset);
            obj.TextEncoding = data.ReadUInt32BigEndian(ref offset);
            obj.Reserved = data.ReadUInt32BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a File Record
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset of the record type in the byte array</param>
        /// <returns>Filled File Record</returns>
        public static FileRecord ParseFileRecord(byte[] data, ref int offset)
        {
            var obj = new FileRecord();

            obj.RecordType = (CatalogRecordType)data.ReadInt16BigEndian(ref offset);
            obj.Flags = (CatalogRecordFlags)data.ReadUInt16BigEndian(ref offset);
            obj.Reserved1 = data.ReadUInt32BigEndian(ref offset);
            obj.FileID = data.ReadUInt32BigEndian(ref offset);
            obj.CreationDate = data.ReadUInt32BigEndian(ref offset);
            obj.ContentModificationDate = data.ReadUInt32BigEndian(ref offset);
            obj.AttributeModificationDate = data.ReadUInt32BigEndian(ref offset);
            obj.AccessDate = data.ReadUInt32BigEndian(ref offset);
            obj.BackupDate = data.ReadUInt32BigEndian(ref offset);
            obj.Permissions = ParseBSDInfo(data, ref offset);
            obj.FinderInfo = HFS.ParseFileInfo(data, ref offset);
            obj.ExtendedFinderInfo = HFS.ParseExtendedFileInfo(data, ref offset);
            obj.TextEncoding = data.ReadUInt32BigEndian(ref offset);
            obj.Reserved2 = data.ReadUInt32BigEndian(ref offset);
            obj.DataFork = ParseForkData(data, ref offset);
            obj.ResourceFork = ParseForkData(data, ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a folder or file Thread Record
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset of the record type in the byte array</param>
        /// <returns>Filled Thread Record</returns>
        public static ThreadRecord ParseThreadRecord(byte[] data, ref int offset)
        {
            var obj = new ThreadRecord();

            obj.RecordType = (CatalogRecordType)data.ReadInt16BigEndian(ref offset);
            obj.Reserved = data.ReadInt16BigEndian(ref offset);
            obj.ParentID = data.ReadUInt32BigEndian(ref offset);
            int nameLength = data.ReadUInt16BigEndian(ref offset);
            obj.Name = data.ReadBytes(ref offset, nameLength * 2);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into BSD Info
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled BSD Info</returns>
        public static BSDInfo ParseBSDInfo(byte[] data, ref int offset)
        {
            var obj = new BSDInfo();

            obj.OwnerID = data.ReadUInt32BigEndian(ref offset);
            obj.GroupID = data.ReadUInt32BigEndian(ref offset);
            obj.AdminFlags = data.ReadByteValue(ref offset);
            obj.OwnerFlags = data.ReadByteValue(ref offset);
            obj.FileMode = data.ReadUInt16BigEndian(ref offset);
            obj.Special = data.ReadUInt32BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into Fork Data
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Fork Data</returns>
        public static ForkData ParseForkData(byte[] data, ref int offset)
        {
            var obj = new ForkData();

            obj.LogicalSize = data.ReadUInt64BigEndian(ref offset);
            obj.ClumpSize = data.ReadUInt32BigEndian(ref offset);
            obj.TotalBlocks = data.ReadUInt32BigEndian(ref offset);
            obj.Extents = ParseExtentRecord(data, ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into an extent record of eight Extent Descriptors
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Extent Descriptors</returns>
        public static ExtentDescriptor[] ParseExtentRecord(byte[] data, ref int offset)
        {
            var extents = new ExtentDescriptor[Constants.ExtentRecordLength];
            for (int i = 0; i < extents.Length; i++)
            {
                extents[i] = ParseExtentDescriptor(data, ref offset);
            }

            return extents;
        }

        /// <summary>
        /// Parse a byte array into an Extent Descriptor
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Extent Descriptor</returns>
        public static ExtentDescriptor ParseExtentDescriptor(byte[] data, ref int offset)
        {
            var obj = new ExtentDescriptor();

            obj.StartBlock = data.ReadUInt32BigEndian(ref offset);
            obj.BlockCount = data.ReadUInt32BigEndian(ref offset);

            return obj;
        }

        #endregion

        #region Volume Header

        /// <summary>
        /// Parse a Stream into a Volume Header
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled Volume Header</returns>
        public static VolumeHeader ParseVolumeHeader(Stream data)
        {
            byte[] bytes = data.ReadBytes(Constants.VolumeHeaderSize);
            int offset = 0;

            var obj = new VolumeHeader();

            obj.Signature = bytes.ReadUInt16BigEndian(ref offset);
            obj.Version = bytes.ReadUInt16BigEndian(ref offset);
            obj.Attributes = (VolumeAttributes)bytes.ReadUInt32BigEndian(ref offset);
            obj.LastMountedVersion = bytes.ReadBytes(ref offset, 4);
            obj.JournalInfoBlock = bytes.ReadUInt32BigEndian(ref offset);
            obj.CreationDate = bytes.ReadUInt32BigEndian(ref offset);
            obj.ModificationDate = bytes.ReadUInt32BigEndian(ref offset);
            obj.BackupDate = bytes.ReadUInt32BigEndian(ref offset);
            obj.CheckedDate = bytes.ReadUInt32BigEndian(ref offset);
            obj.FileCount = bytes.ReadUInt32BigEndian(ref offset);
            obj.FolderCount = bytes.ReadUInt32BigEndian(ref offset);
            obj.BlockSize = bytes.ReadUInt32BigEndian(ref offset);
            obj.TotalBlocks = bytes.ReadUInt32BigEndian(ref offset);
            obj.FreeBlocks = bytes.ReadUInt32BigEndian(ref offset);
            obj.NextAllocation = bytes.ReadUInt32BigEndian(ref offset);
            obj.ResourceClumpSize = bytes.ReadUInt32BigEndian(ref offset);
            obj.DataClumpSize = bytes.ReadUInt32BigEndian(ref offset);
            obj.NextCatalogID = bytes.ReadUInt32BigEndian(ref offset);
            obj.WriteCount = bytes.ReadUInt32BigEndian(ref offset);
            obj.EncodingsBitmap = bytes.ReadUInt64BigEndian(ref offset);
            for (int i = 0; i < obj.FinderInfo.Length; i++)
            {
                obj.FinderInfo[i] = bytes.ReadUInt32BigEndian(ref offset);
            }

            obj.AllocationFile = ParseForkData(bytes, ref offset);
            obj.ExtentsFile = ParseForkData(bytes, ref offset);
            obj.CatalogFile = ParseForkData(bytes, ref offset);
            obj.AttributesFile = ParseForkData(bytes, ref offset);
            obj.StartupFile = ParseForkData(bytes, ref offset);

            return obj;
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Get the size of a thread record for the length of its name
        /// </summary>
        /// <param name="data">Bytes of the catalog record</param>
        /// <param name="offset">Offset of the record type in the bytes</param>
        /// <returns>Size of the thread record in bytes, -1 if the name length is not in the bytes</returns>
        private static int GetThreadRecordSize(byte[] data, int offset)
        {
            // The record type, the reserved field, the parent ID and the length of the name are 10 bytes
            if (data.Length - offset < Constants.ThreadRecordMinimumSize)
                return -1;

            return Constants.ThreadRecordMinimumSize + (((data[offset + 8] << 8) | data[offset + 9]) * 2);
        }

        #endregion
    }
}
