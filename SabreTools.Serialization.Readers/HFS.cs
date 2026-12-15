using System;
using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFS;
using SabreTools.IO.Extensions;
using SabreTools.Numerics.Extensions;

#pragma warning disable IDE0017 // Simplify object initialization
namespace SabreTools.Serialization.Readers
{
    public class HFS : BaseBinaryReader<Volume>
    {
        /// <inheritdoc/>
        /// <remarks>The volume is read from the position of the stream</remarks>
        public override Volume? Deserialize(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            // Simple check for a valid stream length
            if (data.Length - data.Position < Constants.MasterDirectoryBlockOffset + Constants.MasterDirectoryBlockSize)
                return null;

            try
            {
                // Cache the current offset
                long initialOffset = data.Position;

                // Create a new Volume to fill
                var volume = new Volume();
                volume.VolumeOffset = initialOffset;

                // Read the boot blocks and the Master Directory Block
                volume.BootBlocks = data.ReadBytes(Constants.MasterDirectoryBlockOffset);

                // Allocation blocks of a size that is no multiple of 512 bytes could put a node together from any bytes
                var mdb = ParseMasterDirectoryBlock(data);
                if (mdb.Signature != Constants.Signature || mdb.AllocationBlockSize % Constants.LogicalBlockSize != 0)
                    return null;

                volume.MasterDirectoryBlock = mdb;

                // Read the extents overflow file, which has all of its extents in the Master Directory Block
                List<Node> extentsLeafNodes = [];
                volume.ExtentsHeaderNode = ParseTree(data, volume, mdb.ExtentsFileExtents, mdb.ExtentsFileSize, extentsLeafNodes, ParseExtentsLeafNode);
                volume.ExtentsLeafNodes = [.. extentsLeafNodes];

                // Read the catalog file, whose extents can continue in the extents overflow file
                var catalogExtents = volume.GetForkExtents(Constants.CatalogFileID, ForkType.DATA, mdb.CatalogFileExtents);
                List<Node> catalogLeafNodes = [];
                volume.CatalogHeaderNode = ParseTree(data, volume, catalogExtents, mdb.CatalogFileSize, catalogLeafNodes, ParseCatalogLeafNode);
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

        #region B*-trees

        /// <summary>
        /// Parse the header node and the leaf nodes of a B*-tree file
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="volume">Volume with the Master Directory Block</param>
        /// <param name="extents">Extents of the file</param>
        /// <param name="fileSize">Size of the file in bytes</param>
        /// <param name="leafNodes">Filled with the leaf nodes, from the first leaf node on</param>
        /// <param name="parseLeafNode">Parses the bytes of a leaf node</param>
        /// <returns>Node 0 on success, also if it is no header node, null if it cannot be read</returns>
        public static HeaderNode? ParseTree(Stream data, Volume volume, ExtentDescriptor[] extents, uint fileSize, List<Node> leafNodes, Func<byte[], Node> parseLeafNode)
        {
            // The header node is node 0, its first record is the header record
            var headerNode = ReadNode(data, volume, extents, 0);
            if (headerNode is null)
                return null;

            // Node 0 is kept even if it is no header node, but then no leaf nodes are read
            var header = ParseHeaderNode(headerNode);
            if (header.Descriptor.Type != NodeType.HEADER)
                return header;

            // Follow the leaf nodes from the first one, each node once, so that a loop of forward links ends
            uint nodeCount = fileSize / Constants.NodeSize;
            uint current = header.HeaderRecord.FirstLeafNode;
            var visited = new HashSet<uint>();
            while (current != 0 && current < nodeCount && visited.Add(current))
            {
                var node = ReadNode(data, volume, extents, current);
                if (node is null)
                    break;

                var leafNode = parseLeafNode(node);
                leafNodes.Add(leafNode);
                current = leafNode.Descriptor.ForwardLink;
            }

            return header;
        }

        /// <summary>
        /// Read a node of a B*-tree file
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <param name="volume">Volume with the Master Directory Block</param>
        /// <param name="extents">Extents of the file</param>
        /// <param name="nodeNumber">Number of the node in the file</param>
        /// <returns>Bytes of the node on success, null if they are not in the extents and the data</returns>
        /// <remarks>A node is always in one extent, as the size of the allocation blocks is a multiple of the node size</remarks>
        public static byte[]? ReadNode(Stream data, Volume volume, ExtentDescriptor[] extents, uint nodeNumber)
        {
            long dataOffset = volume.GetDataOffset(extents, (long)nodeNumber * Constants.NodeSize, out _);
            if (dataOffset < 0 || dataOffset + Constants.NodeSize > data.Length)
                return null;

            data.SeekIfPossible(dataOffset, SeekOrigin.Begin);
            return data.ReadBytes(Constants.NodeSize);
        }

        /// <summary>
        /// Parse a byte array into a leaf node of the extents overflow file
        /// </summary>
        /// <param name="data">Bytes of the node to parse</param>
        /// <returns>Filled Extents Leaf Node, or a Generic Node if its records cannot be read</returns>
        public static Node ParseExtentsLeafNode(byte[] data)
        {
            int offset = 0;
            var descriptor = ParseNodeDescriptor(data, ref offset);
            var recordOffsets = ParseRecordOffsets(data, descriptor);
            var records = ParseRecords(data, recordOffsets, ParseExtentsRecord, out byte[] freeSpace);
            if (records is null)
                return ParseGenericNode(data, descriptor, recordOffsets);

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
            var descriptor = ParseNodeDescriptor(data, ref offset);
            var recordOffsets = ParseRecordOffsets(data, descriptor);
            var records = ParseRecords(data, recordOffsets, ParseCatalogRecord, out byte[] freeSpace);
            if (records is null)
                return ParseGenericNode(data, descriptor, recordOffsets);

            var obj = new CatalogLeafNode();

            obj.Descriptor = descriptor;
            obj.RecordOffsets = recordOffsets;
            obj.Records = records;
            obj.FreeSpace = freeSpace;

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Node Descriptor
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Node Descriptor</returns>
        public static NodeDescriptor ParseNodeDescriptor(byte[] data, ref int offset)
        {
            var obj = new NodeDescriptor();

            obj.ForwardLink = data.ReadUInt32BigEndian(ref offset);
            obj.BackwardLink = data.ReadUInt32BigEndian(ref offset);
            obj.Type = (NodeType)data.ReadSByte(ref offset);
            obj.Height = data.ReadByteValue(ref offset);
            obj.RecordCount = data.ReadUInt16BigEndian(ref offset);
            obj.Reserved = data.ReadUInt16BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Header Node
        /// </summary>
        /// <param name="data">Bytes of the node to parse</param>
        /// <returns>Filled Header Node</returns>
        public static HeaderNode ParseHeaderNode(byte[] data)
        {
            var obj = new HeaderNode();

            int offset = 0;
            obj.Descriptor = ParseNodeDescriptor(data, ref offset);
            obj.HeaderRecord = ParseHeaderRecord(data, ref offset);
            obj.ReservedRecord = data.ReadBytes(ref offset, 128);
            obj.MapRecord = data.ReadBytes(ref offset, 256);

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
            obj.Reserved = data.ReadBytes(ref offset, 76);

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
            // The key is 8 bytes, the data an extent record
            if (data.Length != 8 + (Constants.ExtentRecordLength * 4))
                return null;

            int offset = 0;
            var obj = new ExtentsRecord();

            obj.KeyLength = data.ReadByteValue(ref offset);
            obj.ForkType = (ForkType)data.ReadByteValue(ref offset);
            obj.FileID = data.ReadUInt32BigEndian(ref offset);
            obj.StartBlock = data.ReadUInt16BigEndian(ref offset);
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
            if (data.Length < 7)
                return null;

            // The name is a Pascal string in the rest of the key, the record data starts at the next even offset after the key
            int keyLength = data[0];
            int nameLength = data[6];
            int dataOffset = (keyLength | 1) + 1;
            if (nameLength > keyLength - 6 || dataOffset >= data.Length)
                return null;

            int offset = 0;
            var key = ParseCatalogKey(data, ref offset);

            key.Padding = data.ReadBytes(ref offset, dataOffset - offset);
            CatalogRecord? obj = (CatalogRecordType)data[offset] switch
            {
                CatalogRecordType.DIRECTORY when data.Length - offset == Constants.DirectoryRecordSize => ParseDirectoryRecord(data, ref offset),
                CatalogRecordType.FILE when data.Length - offset == Constants.FileRecordSize => ParseFileRecord(data, ref offset),
                CatalogRecordType.DIRECTORY_THREAD when data.Length - offset == Constants.ThreadRecordSize => ParseThreadRecord(data, ref offset),
                CatalogRecordType.FILE_THREAD when data.Length - offset == Constants.ThreadRecordSize => ParseThreadRecord(data, ref offset),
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

            obj.KeyLength = data.ReadByteValue(ref offset);
            obj.Reserved = data.ReadByteValue(ref offset);
            obj.ParentID = data.ReadUInt32BigEndian(ref offset);
            int nameLength = data.ReadByteValue(ref offset);
            obj.Name = data.ReadBytes(ref offset, nameLength);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a Directory Record
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset of the record type in the byte array</param>
        /// <returns>Filled Directory Record</returns>
        public static DirectoryRecord ParseDirectoryRecord(byte[] data, ref int offset)
        {
            var obj = new DirectoryRecord();

            obj.RecordType = (CatalogRecordType)data.ReadByteValue(ref offset);
            obj.Reserved = data.ReadByteValue(ref offset);
            obj.Flags = data.ReadUInt16BigEndian(ref offset);
            obj.Valence = data.ReadUInt16BigEndian(ref offset);
            obj.DirectoryID = data.ReadUInt32BigEndian(ref offset);
            obj.CreationDate = data.ReadUInt32BigEndian(ref offset);
            obj.ModificationDate = data.ReadUInt32BigEndian(ref offset);
            obj.BackupDate = data.ReadUInt32BigEndian(ref offset);
            obj.FinderInfo = ParseDirectoryInfo(data, ref offset);
            obj.ExtendedFinderInfo = ParseExtendedDirectoryInfo(data, ref offset);
            obj.Reserved2 = data.ReadBytes(ref offset, 16);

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

            obj.RecordType = (CatalogRecordType)data.ReadByteValue(ref offset);
            obj.Reserved = data.ReadByteValue(ref offset);
            obj.Flags = data.ReadByteValue(ref offset);
            obj.FileType = data.ReadByteValue(ref offset);
            obj.FinderInfo = ParseFileInfo(data, ref offset);
            obj.FileID = data.ReadUInt32BigEndian(ref offset);
            obj.DataStartBlock = data.ReadUInt16BigEndian(ref offset);
            obj.DataLogicalLength = data.ReadUInt32BigEndian(ref offset);
            obj.DataPhysicalLength = data.ReadUInt32BigEndian(ref offset);
            obj.ResourceStartBlock = data.ReadUInt16BigEndian(ref offset);
            obj.ResourceLogicalLength = data.ReadUInt32BigEndian(ref offset);
            obj.ResourcePhysicalLength = data.ReadUInt32BigEndian(ref offset);
            obj.CreationDate = data.ReadUInt32BigEndian(ref offset);
            obj.ModificationDate = data.ReadUInt32BigEndian(ref offset);
            obj.BackupDate = data.ReadUInt32BigEndian(ref offset);
            obj.ExtendedFinderInfo = ParseExtendedFileInfo(data, ref offset);
            obj.ClumpSize = data.ReadUInt16BigEndian(ref offset);
            obj.DataExtents = ParseExtentRecord(data, ref offset);
            obj.ResourceExtents = ParseExtentRecord(data, ref offset);
            obj.Reserved2 = data.ReadUInt32BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a directory or file Thread Record
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset of the record type in the byte array</param>
        /// <returns>Filled Thread Record</returns>
        public static ThreadRecord ParseThreadRecord(byte[] data, ref int offset)
        {
            var obj = new ThreadRecord();

            obj.RecordType = (CatalogRecordType)data.ReadByteValue(ref offset);
            obj.Reserved = data.ReadByteValue(ref offset);
            obj.Reserved2 = data.ReadBytes(ref offset, 8);
            obj.ParentID = data.ReadUInt32BigEndian(ref offset);
            obj.Name = data.ReadBytes(ref offset, 32);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into an extent record of three Extent Descriptors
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

            obj.StartBlock = data.ReadUInt16BigEndian(ref offset);
            obj.BlockCount = data.ReadUInt16BigEndian(ref offset);

            return obj;
        }

        #endregion

        #region Finder information

        /// <summary>
        /// Parse a byte array into Finder information of a file
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled File Info</returns>
        public static FileFinderInfo ParseFileInfo(byte[] data, ref int offset)
        {
            var obj = new FileFinderInfo();

            obj.FileType = data.ReadBytes(ref offset, 4);
            obj.Creator = data.ReadBytes(ref offset, 4);
            obj.Flags = (FinderFlags)data.ReadUInt16BigEndian(ref offset);
            obj.Location = ParsePoint(data, ref offset);
            obj.Folder = data.ReadInt16BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into extended Finder information of a file
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Extended File Info</returns>
        public static ExtendedFileFinderInfo ParseExtendedFileInfo(byte[] data, ref int offset)
        {
            var obj = new ExtendedFileFinderInfo();

            obj.IconID = data.ReadInt16BigEndian(ref offset);
            obj.Reserved = data.ReadBytes(ref offset, 6);
            obj.Script = data.ReadByteValue(ref offset);
            obj.ExtendedFlags = data.ReadByteValue(ref offset);
            obj.CommentID = data.ReadInt16BigEndian(ref offset);
            obj.PutAway = data.ReadUInt32BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into Finder information of a directory
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Directory Info</returns>
        public static DirectoryFinderInfo ParseDirectoryInfo(byte[] data, ref int offset)
        {
            var obj = new DirectoryFinderInfo();

            obj.Rect = ParseRect(data, ref offset);
            obj.Flags = (FinderFlags)data.ReadUInt16BigEndian(ref offset);
            obj.Location = ParsePoint(data, ref offset);
            obj.View = data.ReadInt16BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into extended Finder information of a directory
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Extended Directory Info</returns>
        public static ExtendedDirectoryFinderInfo ParseExtendedDirectoryInfo(byte[] data, ref int offset)
        {
            var obj = new ExtendedDirectoryFinderInfo();

            obj.ScrollPosition = ParsePoint(data, ref offset);
            obj.OpenChain = data.ReadInt32BigEndian(ref offset);
            obj.Script = data.ReadByteValue(ref offset);
            obj.ExtendedFlags = data.ReadByteValue(ref offset);
            obj.CommentID = data.ReadInt16BigEndian(ref offset);
            obj.PutAway = data.ReadUInt32BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a QuickDraw Point
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Point</returns>
        public static Point ParsePoint(byte[] data, ref int offset)
        {
            var obj = new Point();

            obj.V = data.ReadInt16BigEndian(ref offset);
            obj.H = data.ReadInt16BigEndian(ref offset);

            return obj;
        }

        /// <summary>
        /// Parse a byte array into a QuickDraw Rect
        /// </summary>
        /// <param name="data">Byte array to parse</param>
        /// <param name="offset">Offset into the byte array</param>
        /// <returns>Filled Rect</returns>
        public static Rect ParseRect(byte[] data, ref int offset)
        {
            var obj = new Rect();

            obj.Top = data.ReadInt16BigEndian(ref offset);
            obj.Left = data.ReadInt16BigEndian(ref offset);
            obj.Bottom = data.ReadInt16BigEndian(ref offset);
            obj.Right = data.ReadInt16BigEndian(ref offset);

            return obj;
        }

        #endregion

        #region Master Directory Block

        /// <summary>
        /// Parse a Stream into a Master Directory Block
        /// </summary>
        /// <param name="data">Stream to parse</param>
        /// <returns>Filled Master Directory Block</returns>
        public static MasterDirectoryBlock ParseMasterDirectoryBlock(Stream data)
        {
            var obj = new MasterDirectoryBlock();

            obj.Signature = data.ReadUInt16BigEndian();
            obj.CreationDate = data.ReadUInt32BigEndian();
            obj.ModificationDate = data.ReadUInt32BigEndian();
            obj.Attributes = data.ReadUInt16BigEndian();
            obj.RootFileCount = data.ReadUInt16BigEndian();
            obj.VolumeBitmapStart = data.ReadUInt16BigEndian();
            obj.AllocationPointer = data.ReadUInt16BigEndian();
            obj.AllocationBlockCount = data.ReadUInt16BigEndian();
            obj.AllocationBlockSize = data.ReadUInt32BigEndian();
            obj.ClumpSize = data.ReadUInt32BigEndian();
            obj.AllocationBlockStart = data.ReadUInt16BigEndian();
            obj.NextCatalogNodeID = data.ReadUInt32BigEndian();
            obj.FreeBlockCount = data.ReadUInt16BigEndian();
            obj.VolumeName = data.ReadBytes(28);
            obj.BackupDate = data.ReadUInt32BigEndian();
            obj.BackupSequenceNumber = data.ReadUInt16BigEndian();
            obj.WriteCount = data.ReadUInt32BigEndian();
            obj.ExtentsClumpSize = data.ReadUInt32BigEndian();
            obj.CatalogClumpSize = data.ReadUInt32BigEndian();
            obj.RootDirectoryCount = data.ReadUInt16BigEndian();
            obj.FileCount = data.ReadUInt32BigEndian();
            obj.DirectoryCount = data.ReadUInt32BigEndian();
            for (int i = 0; i < obj.FinderInfo.Length; i++)
            {
                obj.FinderInfo[i] = data.ReadUInt32BigEndian();
            }

            obj.VolumeCacheSize = data.ReadUInt16BigEndian();
            obj.VolumeBitmapCacheSize = data.ReadUInt16BigEndian();
            obj.CommonVolumeCacheSize = data.ReadUInt16BigEndian();
            obj.ExtentsFileSize = data.ReadUInt32BigEndian();
            obj.ExtentsFileExtents = ParseExtentRecord(data.ReadBytes(Constants.ExtentRecordLength * 4));
            obj.CatalogFileSize = data.ReadUInt32BigEndian();
            obj.CatalogFileExtents = ParseExtentRecord(data.ReadBytes(Constants.ExtentRecordLength * 4));

            return obj;
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Parse an extent record of three Extent Descriptors
        /// </summary>
        private static ExtentDescriptor[] ParseExtentRecord(byte[] data)
        {
            int offset = 0;
            return ParseExtentRecord(data, ref offset);
        }

        /// <summary>
        /// Parse a node whose records are not parsed
        /// </summary>
        /// <param name="data">Bytes of the node</param>
        /// <param name="descriptor">Node descriptor of the node</param>
        /// <param name="recordOffsets">Offsets of the records and of the free space, empty if they do not fit in the node</param>
        /// <returns>Filled Generic Node</returns>
        internal static GenericNode ParseGenericNode(byte[] data, NodeDescriptor descriptor, ushort[] recordOffsets)
        {
            var obj = new GenericNode();

            obj.Descriptor = descriptor;
            obj.RecordOffsets = recordOffsets;

            int offset = Constants.NodeDescriptorSize;
            obj.Data = data.ReadBytes(ref offset, data.Length - (recordOffsets.Length * 2) - offset);

            return obj;
        }

        /// <summary>
        /// Parse the record offsets at the end of a node
        /// </summary>
        /// <param name="data">Bytes of the node</param>
        /// <param name="descriptor">Node descriptor of the node</param>
        /// <returns>Offsets of the records and of the free space in record order, empty if more than fit after the node descriptor</returns>
        internal static ushort[] ParseRecordOffsets(byte[] data, NodeDescriptor descriptor)
        {
            int offsetCount = descriptor.RecordCount + 1;
            int offset = data.Length - (offsetCount * 2);
            if (offset < Constants.NodeDescriptorSize)
                return [];

            // The offset of the first record is the last one in the node
            var recordOffsets = new ushort[offsetCount];
            for (int i = offsetCount - 1; i >= 0; i--)
            {
                recordOffsets[i] = data.ReadUInt16BigEndian(ref offset);
            }

            return recordOffsets;
        }

        /// <summary>
        /// Parse the records and the free space of a leaf node
        /// </summary>
        /// <param name="data">Bytes of the node</param>
        /// <param name="recordOffsets">Offsets of the records and of the free space</param>
        /// <param name="parseRecord">Parses the bytes of a record, null if the record cannot be read</param>
        /// <param name="freeSpace">Free space, the bytes between the last record and the record offsets</param>
        /// <returns>Records on success, null if a record cannot be read or the records do not follow each other from the node descriptor to the free space</returns>
        internal static T[]? ParseRecords<T>(byte[] data, ushort[] recordOffsets, Func<byte[], T?> parseRecord, out byte[] freeSpace) where T : class
        {
            freeSpace = [];
            if (recordOffsets.Length == 0 || recordOffsets[0] != Constants.NodeDescriptorSize)
                return null;

            // The last offset is the offset of the free space, which ends where the record offsets start
            int offsetTable = data.Length - (recordOffsets.Length * 2);
            var records = new T[recordOffsets.Length - 1];
            int offset = recordOffsets[0];
            for (int i = 0; i < records.Length; i++)
            {
                int end = recordOffsets[i + 1];
                if (end <= offset || end > offsetTable)
                    return null;

                var record = parseRecord(data.ReadBytes(ref offset, end - offset));
                if (record is null)
                    return null;

                records[i] = record;
            }

            freeSpace = data.ReadBytes(ref offset, offsetTable - offset);
            return records;
        }

        #endregion
    }
}
