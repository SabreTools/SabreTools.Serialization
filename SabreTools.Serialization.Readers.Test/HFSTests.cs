using System;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFS;
using SabreTools.Numerics.Extensions;
using Xunit;

namespace SabreTools.Serialization.Readers.Test
{
    public class HFSTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var deserializer = new HFS();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var deserializer = new HFS();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 2048)];
            int offset = 0;
            var deserializer = new HFS();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var deserializer = new HFS();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var deserializer = new HFS();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 2048)]);
            var deserializer = new HFS();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void Volume_AllRecordsRead()
        {
            var volume = new HFS().Deserialize(new MemoryStream(HFSImageBuilder.Build()));

            Assert.NotNull(volume);
            Assert.Equal(0, volume.VolumeOffset);
            Assert.Equal((uint)HFSImageBuilder.AllocationBlockSize, volume.MasterDirectoryBlock.AllocationBlockSize);
            Assert.Equal(3u, volume.MasterDirectoryBlock.FileCount);

            var extentsRecord = Assert.Single(volume.GetExtentsRecords());
            Assert.Equal(HFSImageBuilder.BigID, extentsRecord.FileID);
            Assert.Equal(3, extentsRecord.StartBlock);

            // The records of both leaf nodes, in key order
            Assert.Equal(7, volume.GetCatalogRecords().Length);
            Assert.Equal(new[] { "Volume", "", "README.TXT", "Sub", "", "BIG.BIN", "DATA.BIN" }, volume.GetCatalogRecords().Select(GetName));
            Assert.Equal(new[] { HFSImageBuilder.ReadmeID, HFSImageBuilder.BigID, HFSImageBuilder.DataID }, volume.GetCatalogRecords().OfType<FileRecord>().Select(f => f.FileID));
            Assert.Equal(new[] { Constants.RootDirectoryID, HFSImageBuilder.SubID }, volume.GetCatalogRecords().OfType<DirectoryRecord>().Select(d => d.DirectoryID));
        }

        [Fact]
        public void VolumeAfterStreamPosition_Read()
        {
            // The volume starts 512 bytes into the stream
            var data = new byte[512 + HFSImageBuilder.VolumeSize];
            HFSImageBuilder.Build().CopyTo(data, 512);
            var stream = new MemoryStream(data);
            stream.Position = 512;

            var volume = new HFS().Deserialize(stream);

            Assert.NotNull(volume);
            Assert.Equal(512, volume.VolumeOffset);
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void HFSPlusSignature_Null()
        {
            // The signature of an HFS Plus volume header, "H+"
            byte[] image = HFSImageBuilder.Build();
            int offset = Constants.MasterDirectoryBlockOffset;
            image.WriteBigEndian(ref offset, (ushort)0x482B);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.Null(volume);
        }

        [Fact]
        public void CatalogHeaderNodeNotHeader_Null()
        {
            byte[] image = HFSImageBuilder.Build();
            image[HFSImageBuilder.CatalogNodeOffset(0) + 8] = (byte)NodeType.INDEX;

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.Null(volume);
        }

        [Fact]
        public void ExtentsFileUnreadable_CatalogRead()
        {
            // The extents overflow file has no allocation blocks
            byte[] image = HFSImageBuilder.Build();
            int offset = Constants.MasterDirectoryBlockOffset + 136;
            image.WriteBigEndian(ref offset, (ushort)0);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Null(volume.ExtentsHeaderNode);
            Assert.Empty(volume.GetExtentsRecords());
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void ExtentsFileWithoutLeafNodes_NoExtentsRecords()
        {
            // The header record of the extents overflow file has no first leaf node, as on a volume without extents in the extents overflow file
            byte[] image = HFSImageBuilder.Build();
            int offset = HFSImageBuilder.AllocationBlockOffset(0) + Constants.NodeDescriptorSize + 10;
            image.WriteBigEndian(ref offset, 0u);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.NotNull(volume.ExtentsHeaderNode);
            Assert.Empty(volume.ExtentsLeafNodes);
            Assert.Empty(volume.GetExtentsRecords());
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void ExtentsRecordTooShort_NodeNotParsed()
        {
            // The only record of the leaf node of the extents overflow file ends one byte early
            byte[] image = HFSImageBuilder.Build();
            int offset = HFSImageBuilder.AllocationBlockOffset(0) + (2 * Constants.NodeSize) - 4;
            image.WriteBigEndian(ref offset, (ushort)(Constants.NodeDescriptorSize + 19));

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(Assert.Single(volume.ExtentsLeafNodes));
            Assert.Empty(volume.GetExtentsRecords());
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void LeafNodeLoop_Stops()
        {
            // The second leaf node links back to the first one
            var volume = new HFS().Deserialize(new MemoryStream(HFSImageBuilder.Build(secondLeafForwardLink: 1)));

            Assert.NotNull(volume);
            Assert.Equal(7, volume.GetCatalogRecords().Length);
            Assert.Contains(volume.GetCatalogRecords(), r => GetName(r) == "DATA.BIN");
        }

        [Fact]
        public void LeafNodeBeyondCatalogFile_NotRead()
        {
            // Node 3 is a copy of the second leaf node and in the extents of the catalog file, but the catalog file ends before it
            byte[] image = HFSImageBuilder.Build(secondLeafForwardLink: 3);
            Array.Copy(image, HFSImageBuilder.CatalogNodeOffset(2), image, HFSImageBuilder.CatalogNodeOffset(3), Constants.NodeSize);
            int offset = Constants.MasterDirectoryBlockOffset + 146;
            image.WriteBigEndian(ref offset, (uint)(3 * Constants.NodeSize));

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void CatalogExtentsInOverflowFile_Read()
        {
            // The second extent of the catalog file is only in the extents overflow file, with the leaf nodes 2 and 3 in it
            var volume = new HFS().Deserialize(new MemoryStream(HFSImageBuilder.Build(catalogExtentInOverflow: true)));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.GetExtentsRecords().Length);
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void InvalidRecordOffset_NodeNotParsed()
        {
            // The offset of the third record of the first leaf node is in the node descriptor, so the second record ends before it starts
            byte[] image = HFSImageBuilder.Build();
            int offset = HFSImageBuilder.CatalogNodeOffset(1) + Constants.NodeSize - 6;
            image.WriteBigEndian(ref offset, (ushort)4);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Equal(new[] { "", "BIG.BIN", "DATA.BIN" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void RecordEndBeyondNode_NodeNotParsed()
        {
            // The free space of the first leaf node starts beyond the node, where its last record "Sub" would end
            byte[] image = HFSImageBuilder.Build();
            int offset = HFSImageBuilder.CatalogNodeOffset(1) + Constants.NodeSize - 10;
            image.WriteBigEndian(ref offset, ushort.MaxValue);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Equal(new[] { "", "BIG.BIN", "DATA.BIN" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void RecordCountBeyondNode_NodeNotParsed()
        {
            // The second leaf node has more record offsets than fit in a node
            byte[] image = HFSImageBuilder.Build();
            int offset = HFSImageBuilder.CatalogNodeOffset(2) + 10;
            image.WriteBigEndian(ref offset, ushort.MaxValue);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(volume.CatalogLeafNodes[1]);
            Assert.Equal(new[] { "Volume", "", "README.TXT", "Sub" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void NameLongerThanKey_NodeNotParsed()
        {
            // The name of "README.TXT" claims 40 bytes
            byte[] image = HFSImageBuilder.Build();
            byte[] node = image.AsSpan(HFSImageBuilder.CatalogNodeOffset(1), Constants.NodeSize).ToArray();
            int recordOffset = node.AsSpan().IndexOf(Encoding.ASCII.GetBytes("\nREADME.TXT"));
            image[HFSImageBuilder.CatalogNodeOffset(1) + recordOffset] = 40;

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Equal(new[] { "", "BIG.BIN", "DATA.BIN" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void CatalogCutOff_FirstLeafNodeRead()
        {
            // The data ends after the first leaf node of the catalog file
            byte[] image = HFSImageBuilder.Build()[..HFSImageBuilder.CatalogNodeOffset(2)];

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(new[] { "Volume", "", "README.TXT", "Sub" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void ParseCatalogRecord_TooShort_Null()
        {
            var record = HFS.ParseCatalogRecord(new byte[6]);

            Assert.Null(record);
        }

        [Theory]
        [InlineData(7, 1, 8)]
        [InlineData(37, 31, 20)]
        public void ParseCatalogRecord_NoData_Null(byte keyLength, byte nameLength, int recordLength)
        {
            // The record ends with the key or in it
            var data = new byte[recordLength];
            data[0] = keyLength;
            data[6] = nameLength;

            var record = HFS.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Theory]
        [InlineData(CatalogRecordType.DIRECTORY, 70, typeof(DirectoryRecord))]
        [InlineData(CatalogRecordType.FILE, 102, typeof(FileRecord))]
        [InlineData(CatalogRecordType.DIRECTORY_THREAD, 46, typeof(ThreadRecord))]
        [InlineData(CatalogRecordType.FILE_THREAD, 46, typeof(ThreadRecord))]
        public void ParseCatalogRecord_Data_Read(CatalogRecordType type, int dataLength, Type recordType)
        {
            // The key with an empty name has 6 bytes, the data starts at 8
            var data = new byte[8 + dataLength];
            data[0] = 6;
            data[8] = (byte)type;

            var record = HFS.ParseCatalogRecord(data);

            Assert.IsType(recordType, record);
        }

        [Fact]
        public void CatalogKeyPadding_Kept()
        {
            // The key claims 2 bytes after the name "AB", and the data starts at the even offset after them
            var data = new byte[12 + 102];
            data[0] = 6 + 2 + 2;
            data[6] = 2;
            data[7] = (byte)'A';
            data[8] = (byte)'B';
            data[9] = 0xAA;
            data[10] = 0xBB;
            data[11] = 0xCC;
            data[12] = (byte)CatalogRecordType.FILE;
            int offset = 12 + 20;
            data.WriteBigEndian(ref offset, 1234u);

            var record = HFS.ParseCatalogRecord(data);

            var file = Assert.IsType<FileRecord>(record);
            Assert.Equal(1234u, file.FileID);
            Assert.Equal("AB", Encoding.ASCII.GetString(file.Key.Name));
            Assert.Equal(new byte[] { 0xAA, 0xBB, 0xCC }, file.Key.Padding);
        }

        [Theory]
        [InlineData(CatalogRecordType.DIRECTORY, 69)]
        [InlineData(CatalogRecordType.DIRECTORY, 71)]
        [InlineData(CatalogRecordType.FILE, 101)]
        [InlineData(CatalogRecordType.FILE, 103)]
        [InlineData(CatalogRecordType.DIRECTORY_THREAD, 45)]
        [InlineData(CatalogRecordType.DIRECTORY_THREAD, 47)]
        [InlineData(CatalogRecordType.FILE_THREAD, 45)]
        [InlineData(CatalogRecordType.FILE_THREAD, 47)]
        public void ParseCatalogRecord_DataNotTypeLength_Null(CatalogRecordType type, int dataLength)
        {
            var data = new byte[8 + dataLength];
            data[0] = 6;
            data[8] = (byte)type;

            var record = HFS.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Theory]
        [InlineData(19)]
        [InlineData(21)]
        public void ParseExtentsRecord_NotRecordLength_Null(int length)
        {
            var record = HFS.ParseExtentsRecord(new byte[length]);

            Assert.Null(record);
        }

        [Fact]
        public void BootBlocks_Read()
        {
            // The boot blocks before the Master Directory Block are not zero
            byte[] image = HFSImageBuilder.Build();
            for (int i = 0; i < 1024; i++)
            {
                image[i] = (byte)(i % 251);
            }

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(image[..1024], volume.BootBlocks);
        }

        [Fact]
        public void HeaderNodes_AllBytesRead()
        {
            // The reserved record and the map record of the header nodes of the catalog file and the extents overflow file are not zero
            byte[] image = HFSImageBuilder.Build();
            int[] nodeOffsets = [HFSImageBuilder.CatalogNodeOffset(0), HFSImageBuilder.AllocationBlockOffset(0)];
            foreach (int nodeOffset in nodeOffsets)
            {
                image.AsSpan(nodeOffset + 120, 128).Fill(0xA5);
                for (int i = 0; i < 256; i++)
                {
                    image[nodeOffset + 248 + i] = (byte)i;
                }
            }

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            HeaderNode?[] headerNodes = [volume.CatalogHeaderNode, volume.ExtentsHeaderNode];
            for (int i = 0; i < headerNodes.Length; i++)
            {
                var headerNode = headerNodes[i];
                Assert.NotNull(headerNode);
                Assert.Equal(NodeType.HEADER, headerNode.Descriptor.Type);
                Assert.Equal(3, headerNode.Descriptor.RecordCount);
                Assert.Equal(512, headerNode.HeaderRecord.NodeSize);
                Assert.Equal(image[(nodeOffsets[i] + 120)..(nodeOffsets[i] + 248)], headerNode.ReservedRecord);
                Assert.Equal(image[(nodeOffsets[i] + 248)..(nodeOffsets[i] + 504)], headerNode.MapRecord);
                Assert.Equal(new ushort[] { 14, 120, 248, 504 }, headerNode.RecordOffsets);
            }
        }

        [Fact]
        public void LeafNodes_AllBytesRead()
        {
            // The free space of the leaf nodes is not zero: the two leaf nodes of the catalog file and the one of the extents overflow file, with their numbers of records
            byte[] image = HFSImageBuilder.Build();
            (int Offset, int Records)[] leafNodes =
            [
                (HFSImageBuilder.CatalogNodeOffset(1), 4),
                (HFSImageBuilder.CatalogNodeOffset(2), 3),
                (HFSImageBuilder.AllocationBlockOffset(0) + Constants.NodeSize, 1),
            ];
            foreach (var (nodeOffset, records) in leafNodes)
            {
                // The free space starts at the last of the record offsets and ends where they begin
                int offsetTable = Constants.NodeSize - ((records + 1) * 2);
                int offset = nodeOffset + offsetTable;
                int freeSpace = image.ReadUInt16BigEndian(ref offset);
                image.AsSpan(nodeOffset + freeSpace, offsetTable - freeSpace).Fill(0xA5);
            }

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.Single(volume.ExtentsLeafNodes);
            Node[] nodes = [.. volume.CatalogLeafNodes, .. volume.ExtentsLeafNodes];
            for (int i = 0; i < nodes.Length; i++)
            {
                Assert.Equal(NodeType.LEAF, nodes[i].Descriptor.Type);
                Assert.Equal(leafNodes[i].Records, nodes[i].Descriptor.RecordCount);
                Assert.Equal(nodes[i].Descriptor.RecordCount + 1, nodes[i].RecordOffsets.Length);
                Assert.Equal(14, nodes[i].RecordOffsets[0]);

                // The free space starts at the last of the record offsets and ends where they begin
                int nodeOffset = leafNodes[i].Offset;
                int offsetTable = Constants.NodeSize - (nodes[i].RecordOffsets.Length * 2);
                byte[] freeSpace = image[(nodeOffset + nodes[i].RecordOffsets[^1])..(nodeOffset + offsetTable)];
                Assert.NotEmpty(freeSpace);
                if (nodes[i] is CatalogLeafNode catalogNode)
                {
                    Assert.Equal(leafNodes[i].Records, catalogNode.Records.Length);
                    Assert.Equal(freeSpace, catalogNode.FreeSpace);
                }
                else
                {
                    var extentsNode = Assert.IsType<ExtentsLeafNode>(nodes[i]);
                    Assert.Equal(leafNodes[i].Records, extentsNode.Records.Length);
                    Assert.Equal(freeSpace, extentsNode.FreeSpace);
                }
            }
        }

        [Fact]
        public void RecordsAfterGap_NodeNotParsed()
        {
            // The records of the first leaf node of the catalog file and their offsets are moved by 2 bytes, so that the 2 bytes after the node descriptor belong to no record
            byte[] image = HFSImageBuilder.Build();
            int nodeOffset = HFSImageBuilder.CatalogNodeOffset(1);
            byte[] node = image[nodeOffset..(nodeOffset + Constants.NodeSize)];
            int offsetTable = Constants.NodeSize - (5 * 2);
            int offset = offsetTable;
            var recordOffsets = new ushort[5];
            for (int i = 4; i >= 0; i--)
            {
                recordOffsets[i] = node.ReadUInt16BigEndian(ref offset);
            }

            Array.Copy(node, 14, node, 16, recordOffsets[4] - 14);
            node[14] = 0;
            node[15] = 0;
            offset = offsetTable;
            for (int i = 4; i >= 0; i--)
            {
                node.WriteBigEndian(ref offset, (ushort)(recordOffsets[i] + 2));
            }

            var actual = HFS.ParseCatalogLeafNode(node);

            var genericNode = Assert.IsType<GenericNode>(actual);
            Assert.Equal(node[14..offsetTable], genericNode.Data);
        }

        [Fact]
        public void LeafNodeOffsetsBeyondNode_AllBytesRead()
        {
            // The first leaf node of the catalog file claims 300 records, whose offsets would not fit in the node
            byte[] image = HFSImageBuilder.Build();
            int nodeOffset = HFSImageBuilder.CatalogNodeOffset(1);
            int offset = nodeOffset + 10;
            image.WriteBigEndian(ref offset, (ushort)300);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var node = Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Empty(node.RecordOffsets);
            Assert.Equal(498, node.Data.Length);
            Assert.Equal(image[nodeOffset..(nodeOffset + Constants.NodeSize)], NodeBytes(node));

            // The 4 records of this node are not read
            Assert.Equal(7 - 4, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void OverlappingRecords_NodeNotParsed()
        {
            // The offsets of the third and fourth records of the first leaf node are those of the first and second, so that the third record is the first one again
            byte[] image = HFSImageBuilder.Build();
            int nodeOffset = HFSImageBuilder.CatalogNodeOffset(1);
            int offsets = nodeOffset + Constants.NodeSize - 8;
            Array.Copy(image, offsets + 4, image, offsets, 4);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var node = Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Equal(image[nodeOffset..(nodeOffset + Constants.NodeSize)], NodeBytes(node));
            Assert.Equal(new[] { "", "BIG.BIN", "DATA.BIN" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void AllocationBlockSizeNotMultipleOf512_Null()
        {
            // The allocation blocks have 1028 bytes, and the catalog file is moved by 4 bytes so that it would be read with them
            byte[] image = HFSImageBuilder.Build();
            int offset = Constants.MasterDirectoryBlockOffset + 20;
            image.WriteBigEndian(ref offset, 1028u);
            Array.Copy(image, HFSImageBuilder.AllocationBlockOffset(1), image, HFSImageBuilder.AllocationBlockOffset(1) + 4, 2 * HFSImageBuilder.AllocationBlockSize);

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.Null(volume);
        }

        [Fact]
        public void ExtentsHeaderNodeNotHeader_NodeKept()
        {
            // Node 0 of the extents overflow file is an index node, so the leaf nodes of the file are not read
            byte[] image = HFSImageBuilder.Build();
            image[HFSImageBuilder.AllocationBlockOffset(0) + 8] = (byte)NodeType.INDEX;

            var volume = new HFS().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.NotNull(volume.ExtentsHeaderNode);
            Assert.Equal(NodeType.INDEX, volume.ExtentsHeaderNode.Descriptor.Type);
            Assert.Empty(volume.ExtentsLeafNodes);
            Assert.Empty(volume.GetExtentsRecords());
            Assert.Equal(7, volume.GetCatalogRecords().Length);
        }

        private static string GetName(CatalogRecord record) => Encoding.ASCII.GetString(record.Key.Name);

        /// <summary>
        /// Build the bytes of a node that is not parsed from its parts: the node descriptor, the data and the record offsets from the last to the first
        /// </summary>
        private static byte[] NodeBytes(GenericNode node)
        {
            var bytes = new byte[Constants.NodeSize];
            int offset = 0;
            bytes.WriteBigEndian(ref offset, node.Descriptor.ForwardLink);
            bytes.WriteBigEndian(ref offset, node.Descriptor.BackwardLink);
            bytes[offset++] = (byte)node.Descriptor.Type;
            bytes[offset++] = node.Descriptor.Height;
            bytes.WriteBigEndian(ref offset, node.Descriptor.RecordCount);
            bytes.WriteBigEndian(ref offset, node.Descriptor.Reserved);

            node.Data.CopyTo(bytes, offset);
            offset += node.Data.Length;
            for (int i = node.RecordOffsets.Length - 1; i >= 0; i--)
            {
                bytes.WriteBigEndian(ref offset, node.RecordOffsets[i]);
            }

            return bytes;
        }
    }
}
