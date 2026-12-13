using System;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFSPlus;
using SabreTools.Numerics.Extensions;
using Xunit;
using FinderFlags = SabreTools.Data.Models.HFS.FinderFlags;
using ForkType = SabreTools.Data.Models.HFS.ForkType;
using GenericNode = SabreTools.Data.Models.HFS.GenericNode;
using Node = SabreTools.Data.Models.HFS.Node;
using NodeType = SabreTools.Data.Models.HFS.NodeType;

namespace SabreTools.Serialization.Readers.Test
{
    public class HFSPlusTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var deserializer = new HFSPlus();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var deserializer = new HFSPlus();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 2048)];
            int offset = 0;
            var deserializer = new HFSPlus();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var deserializer = new HFSPlus();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var deserializer = new HFSPlus();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 2048)]);
            var deserializer = new HFSPlus();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void Volume_AllRecordsRead()
        {
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build()));

            Assert.NotNull(volume);
            Assert.Equal(0, volume.VolumeOffset);
            Assert.Equal(Constants.Signature, volume.VolumeHeader.Signature);
            Assert.Equal((uint)HFSPlusImageBuilder.BlockSize, volume.VolumeHeader.BlockSize);
            Assert.Equal(5u, volume.VolumeHeader.FileCount);
            Assert.Equal((ushort)HFSPlusImageBuilder.ExtentsNodeSize, volume.ExtentsHeaderNode?.HeaderRecord.NodeSize);
            Assert.Equal((ushort)HFSPlusImageBuilder.CatalogNodeSize, volume.CatalogHeaderNode?.HeaderRecord.NodeSize);

            Assert.Equal(new[] { Constants.CatalogFileID, HFSPlusImageBuilder.BigID }, volume.GetExtentsRecords().Select(r => r.FileID));

            // The records of both leaf nodes in key order, the second one in the extent of the catalog file in the extents overflow file
            Assert.Equal(11, volume.GetCatalogRecords().Length);
            Assert.Equal(new[] { "Volume", "", "LINK", "README.TXT", "Sub", Constants.MetadataFolderName, "", "BIG.BIN", "DATA.BIN", "", "iNode21" }, volume.GetCatalogRecords().Select(GetName));
            Assert.Equal(new[] { HFSPlusImageBuilder.LinkID, HFSPlusImageBuilder.ReadmeID, HFSPlusImageBuilder.BigID, HFSPlusImageBuilder.DataID, HFSPlusImageBuilder.NodeID }, volume.GetCatalogRecords().OfType<FileRecord>().Select(f => f.FileID));
            Assert.Equal(new[] { Constants.RootFolderID, HFSPlusImageBuilder.SubID, HFSPlusImageBuilder.MetadataID }, volume.GetCatalogRecords().OfType<FolderRecord>().Select(f => f.FolderID));

            var big = volume.GetCatalogRecords().OfType<FileRecord>().Single(f => f.FileID == HFSPlusImageBuilder.BigID);
            Assert.Equal((ulong)HFSPlusImageBuilder.BigSize, big.DataFork.LogicalSize);
            Assert.Equal(new uint[] { 23, 25, 24, 26, 27, 28, 29, 30 }, big.DataFork.Extents.Select(e => e.StartBlock));

            // The keys have no bytes after their names
            Assert.All(volume.GetCatalogRecords(), r => Assert.Empty(r.Key.Padding));
        }

        [Fact]
        public void LeafNodes_ParsedNodes()
        {
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build()));

            Assert.NotNull(volume);
            Assert.All(volume.CatalogLeafNodes, node => Assert.IsType<CatalogLeafNode>(node));
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.IsType<ExtentsLeafNode>(Assert.Single(volume.ExtentsLeafNodes));
        }

        [Fact]
        public void HFSXVolume_Read()
        {
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build(hfsx: true)));

            Assert.NotNull(volume);
            Assert.Equal(Constants.HFSXSignature, volume.VolumeHeader.Signature);
            Assert.Equal(Constants.HFSXVersion, volume.VolumeHeader.Version);
            Assert.Equal(KeyCompareType.BINARY_COMPARE, volume.CatalogHeaderNode?.HeaderRecord.KeyCompareType);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Theory]
        [InlineData(0x4244)]
        [InlineData(0x0000)]
        [InlineData(0x482C)]
        public void OtherSignature_Null(ushort signature)
        {
            // The signature of an HFS Master Directory Block, "BD", of no volume, and one that is none of the two of HFS Plus and HFSX
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = Constants.VolumeHeaderOffset;
            image.WriteBigEndian(ref offset, signature);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.Null(volume);
        }

        [Fact]
        public void VersionNotChecked_Read()
        {
            // The version is none of 4 and 5
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = Constants.VolumeHeaderOffset + 2;
            image.WriteBigEndian(ref offset, (ushort)9);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(9, volume.VolumeHeader.Version);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void BlockSizeZero_Null()
        {
            // The block size is not checked, the nodes are not in the extents of the files of a volume without allocation blocks
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = Constants.VolumeHeaderOffset + 40;
            image.WriteBigEndian(ref offset, 0u);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.Null(volume);
        }

        [Fact]
        public void VolumeAfterStreamPosition_Read()
        {
            // The volume starts 512 bytes into the stream
            var data = new byte[512 + HFSPlusImageBuilder.VolumeSize];
            HFSPlusImageBuilder.Build().CopyTo(data, 512);
            var stream = new MemoryStream(data);
            stream.Position = 512;

            var volume = new HFSPlus().Deserialize(stream);

            Assert.NotNull(volume);
            Assert.Equal(512, volume.VolumeOffset);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
            Assert.Equal(2, volume.GetExtentsRecords().Length);
        }

        [Fact]
        public void LeafNodeInTwoExtents_Read()
        {
            // The nodes of 4096 bytes are in allocation blocks of 512 bytes: the first extent has the first node and the first 1536 bytes of the second one, which continues in the second extent that is not next to it
            byte[] image = HFSPlusImageBuilder.Build(catalogExtentBlocks: [11, 5, 8]);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.VolumeHeader.CatalogFile.Extents.Count(e => e.BlockCount != 0));
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Theory]
        [InlineData(1024, 4096, 512)]
        [InlineData(4096, 4096, 512)]
        [InlineData(4096, 2048, 1024)]
        [InlineData(512, 8192, 4096)]
        public void BlockSizeAndNodeSize_Read(int blockSize, int catalogNodeSize, int extentsNodeSize)
        {
            byte[] image = HFSPlusImageBuilder.Build(blockSize: blockSize, catalogNodeSize: catalogNodeSize, extentsNodeSize: extentsNodeSize);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal((uint)blockSize, volume.VolumeHeader.BlockSize);
            Assert.Equal((ushort)catalogNodeSize, volume.CatalogHeaderNode?.HeaderRecord.NodeSize);
            Assert.Equal((ushort)extentsNodeSize, volume.ExtentsHeaderNode?.HeaderRecord.NodeSize);
            Assert.Equal(2, volume.GetExtentsRecords().Length);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void CatalogHeaderNodeNotHeader_Null()
        {
            byte[] image = HFSPlusImageBuilder.Build();
            image[HFSPlusImageBuilder.CatalogNodeOffset(0) + 8] = (byte)NodeType.INDEX;

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.Null(volume);
        }

        [Fact]
        public void ExtentsHeaderNodeNotHeader_NodeKept()
        {
            // Node 0 of the extents overflow file is an index node, so the leaf nodes of the file are not read
            byte[] image = HFSPlusImageBuilder.Build();
            image[HFSPlusImageBuilder.BlockOffset(4) + 8] = (byte)NodeType.INDEX;

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.NotNull(volume.ExtentsHeaderNode);
            Assert.Equal(NodeType.INDEX, volume.ExtentsHeaderNode.Descriptor.Type);
            Assert.Empty(volume.ExtentsLeafNodes);
            Assert.Empty(volume.GetExtentsRecords());

            // The second leaf node of the catalog file is in its last extent that is only in the extents overflow file
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(256)]
        [InlineData(1000)]
        [InlineData(3072)]
        [InlineData(65535)]
        public void CatalogNodeSizeInvalid_HeaderNodeKept(ushort nodeSize)
        {
            // The node size is below 512 bytes or no power of 2
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.CatalogNodeOffset(0) + HFSPlusImageBuilder.NodeDescriptorSize + 18;
            image.WriteBigEndian(ref offset, nodeSize);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var headerNode = volume.CatalogHeaderNode;
            Assert.NotNull(headerNode);
            Assert.Equal(NodeType.HEADER, headerNode.Descriptor.Type);
            Assert.Equal(nodeSize, headerNode.HeaderRecord.NodeSize);
            Assert.Equal(256, headerNode.MapRecord.Length);
            Assert.Equal(4, headerNode.RecordOffsets.Length);
            Assert.Empty(volume.CatalogLeafNodes);
            Assert.Empty(volume.GetCatalogRecords());
        }

        [Theory]
        [InlineData(0)]
        [InlineData(256)]
        [InlineData(1000)]
        public void ExtentsNodeSizeInvalid_HeaderNodeKept(ushort nodeSize)
        {
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.BlockOffset(4) + HFSPlusImageBuilder.NodeDescriptorSize + 18;
            image.WriteBigEndian(ref offset, nodeSize);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var headerNode = volume.ExtentsHeaderNode;
            Assert.NotNull(headerNode);
            Assert.Equal(nodeSize, headerNode.HeaderRecord.NodeSize);
            Assert.Equal(256, headerNode.MapRecord.Length);
            Assert.Empty(volume.ExtentsLeafNodes);

            // The first leaf node of the catalog file is read, the second one is in an extent that is only in the extents overflow file
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void NodeSize4096_HeaderNodeComplete()
        {
            // The user data record and the map record of the header node of the catalog file are not zero
            byte[] image = HFSPlusImageBuilder.Build();
            int nodeOffset = HFSPlusImageBuilder.CatalogNodeOffset(0);
            image.AsSpan(nodeOffset + 120, 128).Fill(0xA5);
            for (int i = 0; i < 3840; i++)
            {
                image[nodeOffset + 248 + i] = (byte)i;
            }

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var headerNode = volume.CatalogHeaderNode;
            Assert.NotNull(headerNode);
            Assert.Equal(3, headerNode.Descriptor.RecordCount);
            Assert.Equal(image[(nodeOffset + 120)..(nodeOffset + 248)], headerNode.UserDataRecord);
            Assert.Equal(3840, headerNode.MapRecord.Length);
            Assert.Equal(image[(nodeOffset + 248)..(nodeOffset + 4088)], headerNode.MapRecord);
            Assert.Equal(4, headerNode.RecordOffsets.Length);
            Assert.Equal(new ushort[] { 14, 120, 248, 4088 }, headerNode.RecordOffsets);
        }

        [Fact]
        public void HeaderNodes_AllBytesRead()
        {
            // The reserved fields of the header record, the user data record and the map record of both header nodes are not zero
            byte[] image = HFSPlusImageBuilder.Build();
            (int Offset, int Size)[] headerNodes =
            [
                (HFSPlusImageBuilder.CatalogNodeOffset(0), HFSPlusImageBuilder.CatalogNodeSize),
                (HFSPlusImageBuilder.BlockOffset(4), HFSPlusImageBuilder.ExtentsNodeSize),
            ];

            foreach (var (nodeOffset, size) in headerNodes)
            {
                image.AsSpan(nodeOffset + 14 + 30, 2).Fill(0x5A);
                image.AsSpan(nodeOffset + 14 + 42, 64).Fill(0xA5);
                image.AsSpan(nodeOffset + 120, 128).Fill(0xA5);
                image.AsSpan(nodeOffset + 248, size - 256).Fill(0x3C);
            }

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            HeaderNode?[] nodes = [volume.CatalogHeaderNode, volume.ExtentsHeaderNode];
            for (int i = 0; i < nodes.Length; i++)
            {
                var headerNode = nodes[i];
                Assert.NotNull(headerNode);
                Assert.Equal(NodeType.HEADER, headerNode.Descriptor.Type);
                Assert.Equal(0x5A5A, headerNode.HeaderRecord.Reserved1);
                Assert.All(headerNode.HeaderRecord.Reserved3, value => Assert.Equal(0xA5A5A5A5, value));
                Assert.All(headerNode.UserDataRecord, value => Assert.Equal(0xA5, value));
                Assert.All(headerNode.MapRecord, value => Assert.Equal(0x3C, value));

                // The node descriptor, the three records and the four record offsets are the whole node
                Assert.Equal(headerNodes[i].Size, 14 + 106 + headerNode.UserDataRecord.Length + headerNode.MapRecord.Length + (headerNode.RecordOffsets.Length * 2));
            }
        }

        [Fact]
        public void HeaderNodeCutOff_NoLeafNodes()
        {
            // The data ends 512 bytes into node 0 of the catalog file, whose 4096 bytes are not all there
            byte[] image = HFSPlusImageBuilder.Build()[..(HFSPlusImageBuilder.CatalogNodeOffset(0) + 512)];

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var headerNode = volume.CatalogHeaderNode;
            Assert.NotNull(headerNode);
            Assert.Equal(NodeType.HEADER, headerNode.Descriptor.Type);
            Assert.Equal((ushort)HFSPlusImageBuilder.CatalogNodeSize, headerNode.HeaderRecord.NodeSize);
            Assert.Equal(256, headerNode.MapRecord.Length);
            Assert.Empty(volume.CatalogLeafNodes);
            Assert.Empty(volume.GetCatalogRecords());
        }

        [Fact]
        public void HeaderNodeInUnreadableExtent_NoLeafNodes()
        {
            // The 4096 bytes of node 0 are in the first two extents of 1 and 7 blocks, and the leaf nodes are in the third one
            byte[] image = HFSPlusImageBuilder.Build(catalogExtentBlocks: [1, 7, 16]);
            var control = new HFSPlus().Deserialize(new MemoryStream(image));
            Assert.NotNull(control);
            Assert.Equal(11, control.GetCatalogRecords().Length);

            // The second extent starts after the end of the data, so that node 0 is read up to 512 bytes
            int offset = Constants.VolumeHeaderOffset + 288 + 8;
            image.WriteBigEndian(ref offset, 1000u);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var headerNode = volume.CatalogHeaderNode;
            Assert.NotNull(headerNode);
            Assert.Equal(256, headerNode.MapRecord.Length);
            Assert.Empty(volume.CatalogLeafNodes);
        }

        [Fact]
        public void ExtentsFileUnreadable_CatalogRead()
        {
            // The extents overflow file has no allocation blocks
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = Constants.VolumeHeaderOffset + 192 + 16;
            image.WriteBigEndian(ref offset, 0u);
            image.WriteBigEndian(ref offset, 0u);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Null(volume.ExtentsHeaderNode);
            Assert.Empty(volume.GetExtentsRecords());
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void ExtentsFileWithoutLeafNodes_NoExtentsRecords()
        {
            // The header record of the extents overflow file has no first leaf node, as on a volume without extents in the extents overflow file
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.BlockOffset(4) + HFSPlusImageBuilder.NodeDescriptorSize + 10;
            image.WriteBigEndian(ref offset, 0u);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.NotNull(volume.ExtentsHeaderNode);
            Assert.Empty(volume.ExtentsLeafNodes);
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void ExtentsRecordWrongLength_GenericNode()
        {
            // The second record of the leaf node of the extents overflow file, the one of "BIG.BIN", ends one byte early
            byte[] image = HFSPlusImageBuilder.Build();
            int nodeOffset = HFSPlusImageBuilder.BlockOffset(5);
            int offset = nodeOffset + HFSPlusImageBuilder.ExtentsNodeSize - 6;
            image.WriteBigEndian(ref offset, (ushort)(HFSPlusImageBuilder.NodeDescriptorSize + 76 + 75));

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var node = Assert.IsType<GenericNode>(Assert.Single(volume.ExtentsLeafNodes));
            Assert.Equal(3, node.RecordOffsets.Length);
            Assert.Equal(image[(nodeOffset + 14)..(nodeOffset + HFSPlusImageBuilder.ExtentsNodeSize - 6)], node.Data);
            Assert.Empty(volume.GetExtentsRecords());

            // The first leaf node of the catalog file is read, the second one is in an extent that is only in the extents overflow file
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void CatalogRecordWrongLength_GenericNode()
        {
            // The last record of the first leaf node, the one of "Sub", ends one byte early
            byte[] image = HFSPlusImageBuilder.Build();
            int nodeOffset = HFSPlusImageBuilder.CatalogNodeOffset(1);
            int offsetTable = nodeOffset + HFSPlusImageBuilder.CatalogNodeSize - 12;
            int offset = offsetTable;
            ushort freeSpace = image.ReadUInt16BigEndian(ref offset);
            offset = offsetTable;
            image.WriteBigEndian(ref offset, (ushort)(freeSpace - 1));

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var node = Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Equal(6, node.RecordOffsets.Length);
            Assert.Equal(image[(nodeOffset + 14)..(nodeOffset + HFSPlusImageBuilder.CatalogNodeSize - 12)], node.Data);
            Assert.IsType<CatalogLeafNode>(volume.CatalogLeafNodes[1]);
            Assert.Equal(new[] { Constants.MetadataFolderName, "", "BIG.BIN", "DATA.BIN", "", "iNode21" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void LeafNodeLoop_EachNodeOnce()
        {
            // The second leaf node links back to the first one
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build(secondLeafForwardLink: 1)));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
            Assert.Contains(volume.GetCatalogRecords(), r => GetName(r) == "iNode21");
        }

        [Fact]
        public void LeafNodeLinkToItself_EachNodeOnce()
        {
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build(secondLeafForwardLink: 2)));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Theory]
        [InlineData(3u)]
        [InlineData(99u)]
        [InlineData(uint.MaxValue)]
        public void LeafNodeLinkBeyondNodeCount_Ends(uint forwardLink)
        {
            // The catalog file has 3 nodes, the second leaf node links to a node that is not in it
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build(secondLeafForwardLink: forwardLink)));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void FirstLeafNodeLinkBeyondNodeCount_OneLeafNode()
        {
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.CatalogNodeOffset(1);
            image.WriteBigEndian(ref offset, 3u);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Single(volume.CatalogLeafNodes);
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void LeafNodeBeyondCatalogFile_NotRead()
        {
            // The catalog file ends with node 1, node 2 is still in its extents
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = Constants.VolumeHeaderOffset + 272;
            image.WriteBigEndian(ref offset, (ulong)(2 * HFSPlusImageBuilder.CatalogNodeSize));

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Single(volume.CatalogLeafNodes);
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void CatalogExtentsInOverflowFile_Read()
        {
            // The last extent of the catalog file is only in the extents overflow file, with the second leaf node in it
            var volume = new HFSPlus().Deserialize(new MemoryStream(HFSPlusImageBuilder.Build()));

            Assert.NotNull(volume);
            Assert.Equal(Constants.CatalogFileID, volume.GetExtentsRecords()[0].FileID);
            Assert.Equal(16u, volume.GetExtentsRecords()[0].StartBlock);
            Assert.Equal(2, volume.CatalogLeafNodes.Length);
            Assert.Equal(11, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void CatalogExtentsRecordNotFollowing_NotAppended()
        {
            // The record of the extents overflow file for the catalog file starts at block 17, after its first extent of 16 blocks there is a block that is in no extent
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.BlockOffset(5) + HFSPlusImageBuilder.NodeDescriptorSize + 8;
            image.WriteBigEndian(ref offset, 17u);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(2, volume.GetExtentsRecords().Length);
            Assert.Single(volume.CatalogLeafNodes);
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void InvalidRecordOffset_NodeNotParsed()
        {
            // The offset of the third record of the first leaf node is in the node descriptor, so the second record ends before it starts
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.CatalogNodeOffset(1) + HFSPlusImageBuilder.CatalogNodeSize - 6;
            image.WriteBigEndian(ref offset, (ushort)4);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.Equal(new[] { Constants.MetadataFolderName, "", "BIG.BIN", "DATA.BIN", "", "iNode21" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void RecordCountBeyondNode_NodeNotParsed()
        {
            // The second leaf node has more record offsets than fit in a node
            byte[] image = HFSPlusImageBuilder.Build();
            int nodeOffset = HFSPlusImageBuilder.CatalogNodeOffset(2);
            int offset = nodeOffset + 10;
            image.WriteBigEndian(ref offset, ushort.MaxValue);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            var node = Assert.IsType<GenericNode>(volume.CatalogLeafNodes[1]);
            Assert.Empty(node.RecordOffsets);
            Assert.Equal(HFSPlusImageBuilder.CatalogNodeSize - 14, node.Data.Length);
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void NameLongerThanKey_NodeNotParsed()
        {
            // The name of "README.TXT" claims 11 code units
            byte[] image = HFSPlusImageBuilder.Build();
            int node = HFSPlusImageBuilder.CatalogNodeOffset(1);
            int name = node + image.AsSpan(node, HFSPlusImageBuilder.CatalogNodeSize).IndexOf(Encoding.BigEndianUnicode.GetBytes("README.TXT"));
            image[name - 1] = 11;

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.IsType<GenericNode>(volume.CatalogLeafNodes[0]);
            Assert.DoesNotContain(volume.GetCatalogRecords(), r => r is FileRecord file && file.FileID == HFSPlusImageBuilder.ReadmeID);
            Assert.Equal(6, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void CatalogCutOff_FirstLeafNodeRead()
        {
            // The data ends before the second leaf node of the catalog file
            byte[] image = HFSPlusImageBuilder.Build()[..HFSPlusImageBuilder.CatalogNodeOffset(2)];

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(new[] { "Volume", "", "LINK", "README.TXT", "Sub" }, volume.GetCatalogRecords().Select(GetName));
        }

        [Fact]
        public void BootBlocks_Read()
        {
            // The boot blocks before the volume header are not zero
            byte[] image = HFSPlusImageBuilder.Build();
            for (int i = 0; i < 1024; i++)
            {
                image[i] = (byte)(i % 251);
            }

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.Equal(image[..1024], volume.BootBlocks);
        }

        [Fact]
        public void LeafNodes_AllBytesRead()
        {
            // The free space of the leaf nodes is not zero: the two leaf nodes of the catalog file and the one of the extents overflow file
            byte[] image = HFSPlusImageBuilder.Build();
            (int Offset, int Size, int Records)[] leafNodes =
            [
                (HFSPlusImageBuilder.CatalogNodeOffset(1), HFSPlusImageBuilder.CatalogNodeSize, 5),
                (HFSPlusImageBuilder.CatalogNodeOffset(2), HFSPlusImageBuilder.CatalogNodeSize, 6),
                (HFSPlusImageBuilder.BlockOffset(5), HFSPlusImageBuilder.ExtentsNodeSize, 2),
            ];

            foreach (var (nodeOffset, size, records) in leafNodes)
            {
                // The free space starts at the last of the record offsets and ends where they begin
                int offsetTable = size - ((records + 1) * 2);
                int offset = nodeOffset + offsetTable;
                int freeSpace = image.ReadUInt16BigEndian(ref offset);
                image.AsSpan(nodeOffset + freeSpace, offsetTable - freeSpace).Fill(0xA5);
            }

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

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
                int size = leafNodes[i].Size;
                int offsetTable = size - (nodes[i].RecordOffsets.Length * 2);
                byte[] expectedFreeSpace = image[(nodeOffset + nodes[i].RecordOffsets[^1])..(nodeOffset + offsetTable)];
                Assert.NotEmpty(expectedFreeSpace);

                // The node descriptor, the records, the free space and the record offsets are the whole node
                int length = 14 + (nodes[i].RecordOffsets.Length * 2);
                if (nodes[i] is CatalogLeafNode catalogNode)
                {
                    Assert.Equal(leafNodes[i].Records, catalogNode.Records.Length);
                    Assert.Equal(expectedFreeSpace, catalogNode.FreeSpace);
                    length += catalogNode.Records.Sum(GetLength) + catalogNode.FreeSpace.Length;
                }
                else
                {
                    var extentsNode = Assert.IsType<ExtentsLeafNode>(nodes[i]);
                    Assert.Equal(leafNodes[i].Records, extentsNode.Records.Length);
                    Assert.Equal(expectedFreeSpace, extentsNode.FreeSpace);
                    length += (extentsNode.Records.Length * 76) + extentsNode.FreeSpace.Length;
                }

                Assert.Equal(size, length);
            }
        }

        [Fact]
        public void ParseCatalogLeafNode_ThreadRecordSize()
        {
            // The thread record of the name "AB" has 14 bytes, and the one of the next node has 1 byte more
            byte[] thread = HFSPlusImageBuilder.ThreadRecord(CatalogRecordType.FOLDER_THREAD, 2, "AB");
            Assert.Equal(14, thread.Length);

            var exact = HFSPlus.ParseCatalogLeafNode(HFSPlusImageBuilder.LeafNode(512, 0, HFSPlusImageBuilder.CatalogRecord(5, string.Empty, thread)));
            var tooLong = HFSPlus.ParseCatalogLeafNode(HFSPlusImageBuilder.LeafNode(512, 0, HFSPlusImageBuilder.CatalogRecord(5, string.Empty, [.. thread, 0])));

            var leafNode = Assert.IsType<CatalogLeafNode>(exact);
            var record = Assert.IsType<ThreadRecord>(Assert.Single(leafNode.Records));
            Assert.Equal(2u, record.ParentID);
            Assert.Equal("AB", Encoding.BigEndianUnicode.GetString(record.Name));

            var genericNode = Assert.IsType<GenericNode>(tooLong);
            Assert.Equal(512 - 14 - 4, genericNode.Data.Length);
        }

        [Theory]
        [InlineData(CatalogRecordType.FOLDER_THREAD)]
        [InlineData(CatalogRecordType.FILE_THREAD)]
        public void ParseCatalogRecord_ThreadRecordSize(CatalogRecordType type)
        {
            // The key with an empty name has 8 bytes, the thread record has the name length at its offset 8
            byte[] thread = HFSPlusImageBuilder.ThreadRecord(type, 2, "ABC");
            byte[] key = [0, 6, 0, 0, 0, 7, 0, 0];

            var exact = HFSPlus.ParseCatalogRecord([.. key, .. thread]);
            var tooLong = HFSPlus.ParseCatalogRecord([.. key, .. thread, 0]);
            var tooShort = HFSPlus.ParseCatalogRecord([.. key, .. thread[..^1]]);

            var record = Assert.IsType<ThreadRecord>(exact);
            Assert.Equal(type, record.RecordType);
            Assert.Equal(7u, record.Key.ParentID);
            Assert.Equal("ABC", Encoding.BigEndianUnicode.GetString(record.Name));
            Assert.Null(tooLong);
            Assert.Null(tooShort);
        }

        [Fact]
        public void CatalogKeyPadding_Kept()
        {
            // The key claims 1 byte after the name "AB", and the data starts at the even offset after it
            var data = new byte[14 + 248];
            data[1] = 6 + 4 + 1;
            data[7] = 2;
            data[9] = (byte)'A';
            data[11] = (byte)'B';
            data[12] = 0xAA;
            data[13] = 0xBB;
            data[15] = (byte)CatalogRecordType.FILE;
            int offset = 14 + 8;
            data.WriteBigEndian(ref offset, 1234u);

            var record = HFSPlus.ParseCatalogRecord(data);

            var file = Assert.IsType<FileRecord>(record);
            Assert.Equal(1234u, file.FileID);
            Assert.Equal(11, file.Key.KeyLength);
            Assert.Equal("AB", Encoding.BigEndianUnicode.GetString(file.Key.Name));
            Assert.Equal(new byte[] { 0xAA, 0xBB }, file.Key.Padding);
        }

        [Fact]
        public void CatalogKeyPaddingInNode_RecordRead()
        {
            // The key of the first record has the byte after its name and a pad byte, the data of the second one follows its key
            byte[] first = HFSPlusImageBuilder.CatalogRecord(2, "AB", HFSPlusImageBuilder.FolderRecord(30, 0));
            byte[] withPadding = [.. first[..2], .. first[2..12], 0xAA, 0xBB, .. first[12..]];
            withPadding[1] = 11;
            byte[] second = HFSPlusImageBuilder.CatalogRecord(2, "CD", HFSPlusImageBuilder.FolderRecord(31, 0));

            var node = HFSPlus.ParseCatalogLeafNode(HFSPlusImageBuilder.LeafNode(512, 0, withPadding, second));

            var leafNode = Assert.IsType<CatalogLeafNode>(node);
            Assert.Equal(2, leafNode.Records.Length);
            Assert.Equal(30u, Assert.IsType<FolderRecord>(leafNode.Records[0]).FolderID);
            Assert.Equal(new byte[] { 0xAA, 0xBB }, leafNode.Records[0].Key.Padding);
            Assert.Equal(31u, Assert.IsType<FolderRecord>(leafNode.Records[1]).FolderID);
            Assert.Empty(leafNode.Records[1].Key.Padding);
        }

        [Fact]
        public void ParseCatalogRecord_TooShort_Null()
        {
            var record = HFSPlus.ParseCatalogRecord(new byte[7]);

            Assert.Null(record);
        }

        [Fact]
        public void ParseCatalogRecord_NoRecordType_Null()
        {
            // The record ends in the record type
            var data = new byte[9];
            data[1] = 6;

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Fact]
        public void ParseCatalogRecord_NameLongerThanKey_Null()
        {
            // The name claims 2 code units in a key of 8 bytes, the bytes after the key are a thread record
            var data = new byte[20];
            data[1] = 8;
            data[7] = 2;
            data[11] = (byte)CatalogRecordType.FOLDER_THREAD;

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Theory]
        [InlineData(CatalogRecordType.FOLDER, 88, typeof(FolderRecord))]
        [InlineData(CatalogRecordType.FILE, 248, typeof(FileRecord))]
        [InlineData(CatalogRecordType.FOLDER_THREAD, 10, typeof(ThreadRecord))]
        [InlineData(CatalogRecordType.FILE_THREAD, 10, typeof(ThreadRecord))]
        public void ParseCatalogRecord_Data_Read(CatalogRecordType type, int dataLength, Type recordType)
        {
            // The key with an empty name has 8 bytes, the data starts at 8
            var data = new byte[8 + dataLength];
            data[1] = 6;
            data[9] = (byte)type;

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.IsType(recordType, record);
        }

        [Theory]
        [InlineData(CatalogRecordType.FOLDER, 87)]
        [InlineData(CatalogRecordType.FOLDER, 89)]
        [InlineData(CatalogRecordType.FILE, 247)]
        [InlineData(CatalogRecordType.FILE, 249)]
        [InlineData(CatalogRecordType.FOLDER_THREAD, 9)]
        [InlineData(CatalogRecordType.FOLDER_THREAD, 11)]
        [InlineData(CatalogRecordType.FILE_THREAD, 9)]
        [InlineData(CatalogRecordType.FILE_THREAD, 11)]
        public void ParseCatalogRecord_DataNotTypeLength_Null(CatalogRecordType type, int dataLength)
        {
            var data = new byte[8 + dataLength];
            data[1] = 6;
            data[9] = (byte)type;

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Fact]
        public void ParseCatalogRecord_UnknownType_Null()
        {
            var data = new byte[8 + 88];
            data[1] = 6;
            data[9] = 5;

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Theory]
        [InlineData(75)]
        [InlineData(77)]
        public void ParseExtentsRecord_NotRecordLength_Null(int length)
        {
            var record = HFSPlus.ParseExtentsRecord(new byte[length]);

            Assert.Null(record);
        }

        [Fact]
        public void ExtentsFileSize_LeafNodeBeyondFile_NotRead()
        {
            // The extents overflow file ends with node 0, node 1 is still in its extents
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = Constants.VolumeHeaderOffset + 192;
            image.WriteBigEndian(ref offset, (ulong)HFSPlusImageBuilder.ExtentsNodeSize);

            var volume = new HFSPlus().Deserialize(new MemoryStream(image));

            Assert.NotNull(volume);
            Assert.NotNull(volume.ExtentsHeaderNode);
            Assert.Empty(volume.ExtentsLeafNodes);
            Assert.Empty(volume.GetExtentsRecords());

            // The second leaf node of the catalog file is in its last extent that is only in the extents overflow file
            Assert.Equal(5, volume.GetCatalogRecords().Length);
        }

        [Fact]
        public void ParseHeaderRecord_AllFieldsRead()
        {
            // Every field has its own value at its offset in TN1150, the header record has 106 bytes
            var data = new byte[106];
            Put(data, 0, 0x0A01); // treeDepth
            Put(data, 2, 0x0B000002u); // rootNode
            Put(data, 6, 0x0C000003u); // leafRecords
            Put(data, 10, 0x0D000004u); // firstLeafNode
            Put(data, 14, 0x0E000005u); // lastLeafNode
            Put(data, 18, 0x0A06); // nodeSize
            Put(data, 20, 0x0A07); // maxKeyLength
            Put(data, 22, 0x0F000008u); // totalNodes
            Put(data, 26, 0x10000009u); // freeNodes
            Put(data, 30, 0x0A0A); // reserved1
            Put(data, 32, 0x1100000Bu); // clumpSize
            data[36] = 0x80; // btreeType
            data[37] = 0xCF; // keyCompareType
            Put(data, 38, 0x00000007u); // attributes
            for (int i = 0; i < 16; i++)
            {
                Put(data, 42 + (i * 4), 0x30000000u + (uint)i); // reserved3
            }

            int offset = 0;
            var header = HFSPlus.ParseHeaderRecord(data, ref offset);

            Assert.Equal(106, offset);
            Assert.Equal((ushort)0x0A01, header.Depth);
            Assert.Equal(0x0B000002u, header.RootNode);
            Assert.Equal(0x0C000003u, header.LeafRecordCount);
            Assert.Equal(0x0D000004u, header.FirstLeafNode);
            Assert.Equal(0x0E000005u, header.LastLeafNode);
            Assert.Equal((ushort)0x0A06, header.NodeSize);
            Assert.Equal((ushort)0x0A07, header.MaximumKeyLength);
            Assert.Equal(0x0F000008u, header.NodeCount);
            Assert.Equal(0x10000009u, header.FreeNodeCount);
            Assert.Equal((ushort)0x0A0A, header.Reserved1);
            Assert.Equal(0x1100000Bu, header.ClumpSize);
            Assert.Equal(BTreeType.USER, header.BTreeType);
            Assert.Equal(KeyCompareType.CASE_FOLDING, header.KeyCompareType);
            Assert.Equal(BTreeAttributes.BAD_CLOSE | BTreeAttributes.BIG_KEYS | BTreeAttributes.VARIABLE_INDEX_KEYS, header.Attributes);
            Assert.Equal(Enumerable.Range(0, 16).Select(i => 0x30000000u + (uint)i), header.Reserved3);
        }

        [Fact]
        public void ParseExtentsRecord_AllFieldsRead()
        {
            // Every field has its own value at its offset in TN1150, the key has 12 bytes and the extent record 64
            var data = new byte[76];
            Put(data, 0, 10); // keyLength
            data[2] = 0xFF; // forkType, the resource fork
            data[3] = 0x5A; // pad
            Put(data, 4, 0x11000001u); // fileID
            Put(data, 8, 0x12000002u); // startBlock
            PutExtents(data, 12, 0x13000000u);

            var record = HFSPlus.ParseExtentsRecord(data);

            Assert.NotNull(record);
            Assert.Equal((ushort)10, record.KeyLength);
            Assert.Equal(ForkType.RESOURCE, record.ForkType);
            Assert.Equal((byte)0x5A, record.Pad);
            Assert.Equal(0x11000001u, record.FileID);
            Assert.Equal(0x12000002u, record.StartBlock);
            AssertExtents(0x13000000u, record.Extents);
        }

        [Fact]
        public void ParseThreadRecord_AllFieldsRead()
        {
            // Every field has its own value at its offset in TN1150, the name "ABC" has 3 code units
            var data = new byte[16];
            Put(data, 0, (ushort)CatalogRecordType.FILE_THREAD); // recordType
            Put(data, 2, 0x0123); // reserved
            Put(data, 4, 0x14000004u); // parentID
            Put(data, 8, 3); // nodeName length
            Encoding.BigEndianUnicode.GetBytes("ABC").CopyTo(data, 10); // nodeName

            int offset = 0;
            var record = HFSPlus.ParseThreadRecord(data, ref offset);

            Assert.Equal(16, offset);
            Assert.Equal(CatalogRecordType.FILE_THREAD, record.RecordType);
            Assert.Equal((short)0x0123, record.Reserved);
            Assert.Equal(0x14000004u, record.ParentID);
            Assert.Equal("ABC", Encoding.BigEndianUnicode.GetString(record.Name));
        }

        [Fact]
        public void ParseFolderRecord_AllFieldsRead()
        {
            // Every field has its own value at its offset in TN1150, the folder record has 88 bytes
            var data = new byte[88];
            Put(data, 0, (ushort)CatalogRecordType.FOLDER); // recordType
            Put(data, 2, 0x0003); // flags
            Put(data, 4, 0x15000004u); // valence
            Put(data, 8, 0x15000008u); // folderID
            Put(data, 12, 0x1500000Cu); // createDate
            Put(data, 16, 0x15000010u); // contentModDate
            Put(data, 20, 0x15000014u); // attributeModDate
            Put(data, 24, 0x15000018u); // accessDate
            Put(data, 28, 0x1500001Cu); // backupDate
            PutBSDInfo(data, 32); // permissions
            Put(data, 48, 0x0101); // userInfo windowBounds top
            Put(data, 50, 0x0202); // left
            Put(data, 52, 0x0303); // bottom
            Put(data, 54, 0x0404); // right
            Put(data, 56, 0x2401); // finderFlags
            Put(data, 58, 0x0505); // location v
            Put(data, 60, 0x0606); // location h
            Put(data, 62, 0x0707); // reservedField
            Put(data, 64, 0x0808); // finderInfo scrollPosition v
            Put(data, 66, 0x0909); // scrollPosition h
            Put(data, 68, 0x0A0A0A0Au); // reserved1
            data[72] = 0x6B; // extendedFinderFlags high byte
            data[73] = 0x6C; // extendedFinderFlags low byte
            Put(data, 74, 0x0B0B); // reserved2
            Put(data, 76, 0x0C0C0C0Cu); // putAwayFolderID
            Put(data, 80, 0x15000050u); // textEncoding
            Put(data, 84, 0x15000054u); // reserved

            int offset = 0;
            var record = HFSPlus.ParseFolderRecord(data, ref offset);

            Assert.Equal(88, offset);
            Assert.Equal(CatalogRecordType.FOLDER, record.RecordType);
            Assert.Equal(CatalogRecordFlags.FILE_LOCKED | CatalogRecordFlags.THREAD_EXISTS, record.Flags);
            Assert.Equal(0x15000004u, record.Valence);
            Assert.Equal(0x15000008u, record.FolderID);
            Assert.Equal(0x1500000Cu, record.CreationDate);
            Assert.Equal(0x15000010u, record.ContentModificationDate);
            Assert.Equal(0x15000014u, record.AttributeModificationDate);
            Assert.Equal(0x15000018u, record.AccessDate);
            Assert.Equal(0x1500001Cu, record.BackupDate);
            AssertBSDInfo(record.Permissions);
            Assert.Equal((short)0x0101, record.FinderInfo.Rect.Top);
            Assert.Equal((short)0x0202, record.FinderInfo.Rect.Left);
            Assert.Equal((short)0x0303, record.FinderInfo.Rect.Bottom);
            Assert.Equal((short)0x0404, record.FinderInfo.Rect.Right);
            Assert.Equal((FinderFlags)0x2401, record.FinderInfo.Flags);
            Assert.Equal((short)0x0505, record.FinderInfo.Location.V);
            Assert.Equal((short)0x0606, record.FinderInfo.Location.H);
            Assert.Equal((short)0x0707, record.FinderInfo.View);
            Assert.Equal((short)0x0808, record.ExtendedFinderInfo.ScrollPosition.V);
            Assert.Equal((short)0x0909, record.ExtendedFinderInfo.ScrollPosition.H);
            Assert.Equal(0x0A0A0A0A, record.ExtendedFinderInfo.OpenChain);
            Assert.Equal((byte)0x6B, record.ExtendedFinderInfo.Script);
            Assert.Equal((byte)0x6C, record.ExtendedFinderInfo.ExtendedFlags);
            Assert.Equal((short)0x0B0B, record.ExtendedFinderInfo.CommentID);
            Assert.Equal(0x0C0C0C0Cu, record.ExtendedFinderInfo.PutAway);
            Assert.Equal(0x15000050u, record.TextEncoding);
            Assert.Equal(0x15000054u, record.Reserved);
        }

        [Fact]
        public void ParseFileRecord_AllFieldsRead()
        {
            // Every field has its own value at its offset in TN1150, the file record has 248 bytes
            var data = new byte[248];
            Put(data, 0, (ushort)CatalogRecordType.FILE); // recordType
            Put(data, 2, 0x0003); // flags
            Put(data, 4, 0x16000004u); // reserved1
            Put(data, 8, 0x16000008u); // fileID
            Put(data, 12, 0x1600000Cu); // createDate
            Put(data, 16, 0x16000010u); // contentModDate
            Put(data, 20, 0x16000014u); // attributeModDate
            Put(data, 24, 0x16000018u); // accessDate
            Put(data, 28, 0x1600001Cu); // backupDate
            PutBSDInfo(data, 32); // permissions
            Encoding.ASCII.GetBytes("ABCD").CopyTo(data, 48); // userInfo fileType
            Encoding.ASCII.GetBytes("EFGH").CopyTo(data, 52); // fileCreator
            Put(data, 56, 0x2401); // finderFlags
            Put(data, 58, 0x0505); // location v
            Put(data, 60, 0x0606); // location h
            Put(data, 62, 0x0707); // reservedField
            Put(data, 64, 0x0808); // finderInfo reserved1[0]
            for (int i = 0; i < 6; i++)
            {
                data[66 + i] = (byte)(0x71 + i); // reserved1[1] to reserved1[3]
            }

            data[72] = 0x6B; // extendedFinderFlags high byte
            data[73] = 0x6C; // extendedFinderFlags low byte
            Put(data, 74, 0x0B0B); // reserved2
            Put(data, 76, 0x0C0C0C0Cu); // putAwayFolderID
            Put(data, 80, 0x16000050u); // textEncoding
            Put(data, 84, 0x16000054u); // reserved2
            PutForkData(data, 88, 0x0000000100000058ul, 0x16000060u, 0x16000064u, 0x40000000u); // dataFork
            PutForkData(data, 168, 0x00000002000000A8ul, 0x16000070u, 0x16000074u, 0x50000000u); // resourceFork

            int offset = 0;
            var record = HFSPlus.ParseFileRecord(data, ref offset);

            Assert.Equal(248, offset);
            Assert.Equal(CatalogRecordType.FILE, record.RecordType);
            Assert.Equal(CatalogRecordFlags.FILE_LOCKED | CatalogRecordFlags.THREAD_EXISTS, record.Flags);
            Assert.Equal(0x16000004u, record.Reserved1);
            Assert.Equal(0x16000008u, record.FileID);
            Assert.Equal(0x1600000Cu, record.CreationDate);
            Assert.Equal(0x16000010u, record.ContentModificationDate);
            Assert.Equal(0x16000014u, record.AttributeModificationDate);
            Assert.Equal(0x16000018u, record.AccessDate);
            Assert.Equal(0x1600001Cu, record.BackupDate);
            AssertBSDInfo(record.Permissions);
            Assert.Equal("ABCD", Encoding.ASCII.GetString(record.FinderInfo.FileType));
            Assert.Equal("EFGH", Encoding.ASCII.GetString(record.FinderInfo.Creator));
            Assert.Equal((FinderFlags)0x2401, record.FinderInfo.Flags);
            Assert.Equal((short)0x0505, record.FinderInfo.Location.V);
            Assert.Equal((short)0x0606, record.FinderInfo.Location.H);
            Assert.Equal((short)0x0707, record.FinderInfo.Folder);
            Assert.Equal((short)0x0808, record.ExtendedFinderInfo.IconID);
            Assert.Equal(new byte[] { 0x71, 0x72, 0x73, 0x74, 0x75, 0x76 }, record.ExtendedFinderInfo.Reserved);
            Assert.Equal((byte)0x6B, record.ExtendedFinderInfo.Script);
            Assert.Equal((byte)0x6C, record.ExtendedFinderInfo.ExtendedFlags);
            Assert.Equal((short)0x0B0B, record.ExtendedFinderInfo.CommentID);
            Assert.Equal(0x0C0C0C0Cu, record.ExtendedFinderInfo.PutAway);
            Assert.Equal(0x16000050u, record.TextEncoding);
            Assert.Equal(0x16000054u, record.Reserved2);
            AssertForkData(record.DataFork, 0x0000000100000058ul, 0x16000060u, 0x16000064u, 0x40000000u);
            AssertForkData(record.ResourceFork, 0x00000002000000A8ul, 0x16000070u, 0x16000074u, 0x50000000u);
        }

        [Fact]
        public void ParseVolumeHeader_AllFieldsRead()
        {
            // Every field has its own value at its offset in TN1150, the volume header has 512 bytes
            var data = new byte[512];
            Put(data, 0, Constants.Signature); // signature
            Put(data, 2, 0x0A04); // version
            Put(data, 4, (uint)(VolumeAttributes.UNMOUNTED | VolumeAttributes.JOURNALED)); // attributes
            Encoding.ASCII.GetBytes("HFSJ").CopyTo(data, 8); // lastMountedVersion
            Put(data, 12, 0x17000012u); // journalInfoBlock
            Put(data, 16, 0x17000016u); // createDate
            Put(data, 20, 0x17000020u); // modifyDate
            Put(data, 24, 0x17000024u); // backupDate
            Put(data, 28, 0x17000028u); // checkedDate
            Put(data, 32, 0x17000032u); // fileCount
            Put(data, 36, 0x17000036u); // folderCount
            Put(data, 40, 0x17000040u); // blockSize
            Put(data, 44, 0x17000044u); // totalBlocks
            Put(data, 48, 0x17000048u); // freeBlocks
            Put(data, 52, 0x17000052u); // nextAllocation
            Put(data, 56, 0x17000056u); // rsrcClumpSize
            Put(data, 60, 0x17000060u); // dataClumpSize
            Put(data, 64, 0x17000064u); // nextCatalogID
            Put(data, 68, 0x17000068u); // writeCount
            Put(data, 72, 0x1700007200000072ul); // encodingsBitmap
            for (int i = 0; i < 8; i++)
            {
                Put(data, 80 + (i * 4), 0x18000000u + (uint)i); // finderInfo
            }

            PutForkData(data, 112, 0x0000000100000001ul, 0x19000001u, 0x19000002u, 0x20000000u); // allocationFile
            PutForkData(data, 192, 0x0000000200000002ul, 0x1A000001u, 0x1A000002u, 0x30000000u); // extentsFile
            PutForkData(data, 272, 0x0000000300000003ul, 0x1B000001u, 0x1B000002u, 0x40000000u); // catalogFile
            PutForkData(data, 352, 0x0000000400000004ul, 0x1C000001u, 0x1C000002u, 0x50000000u); // attributesFile
            PutForkData(data, 432, 0x0000000500000005ul, 0x1D000001u, 0x1D000002u, 0x60000000u); // startupFile

            var header = HFSPlus.ParseVolumeHeader(new MemoryStream(data));

            Assert.Equal(Constants.Signature, header.Signature);
            Assert.Equal((ushort)0x0A04, header.Version);
            Assert.Equal(VolumeAttributes.UNMOUNTED | VolumeAttributes.JOURNALED, header.Attributes);
            Assert.Equal("HFSJ", Encoding.ASCII.GetString(header.LastMountedVersion));
            Assert.Equal(0x17000012u, header.JournalInfoBlock);
            Assert.Equal(0x17000016u, header.CreationDate);
            Assert.Equal(0x17000020u, header.ModificationDate);
            Assert.Equal(0x17000024u, header.BackupDate);
            Assert.Equal(0x17000028u, header.CheckedDate);
            Assert.Equal(0x17000032u, header.FileCount);
            Assert.Equal(0x17000036u, header.FolderCount);
            Assert.Equal(0x17000040u, header.BlockSize);
            Assert.Equal(0x17000044u, header.TotalBlocks);
            Assert.Equal(0x17000048u, header.FreeBlocks);
            Assert.Equal(0x17000052u, header.NextAllocation);
            Assert.Equal(0x17000056u, header.ResourceClumpSize);
            Assert.Equal(0x17000060u, header.DataClumpSize);
            Assert.Equal(0x17000064u, header.NextCatalogID);
            Assert.Equal(0x17000068u, header.WriteCount);
            Assert.Equal(0x1700007200000072ul, header.EncodingsBitmap);
            Assert.Equal(Enumerable.Range(0, 8).Select(i => 0x18000000u + (uint)i), header.FinderInfo);
            AssertForkData(header.AllocationFile, 0x0000000100000001ul, 0x19000001u, 0x19000002u, 0x20000000u);
            AssertForkData(header.ExtentsFile, 0x0000000200000002ul, 0x1A000001u, 0x1A000002u, 0x30000000u);
            AssertForkData(header.CatalogFile, 0x0000000300000003ul, 0x1B000001u, 0x1B000002u, 0x40000000u);
            AssertForkData(header.AttributesFile, 0x0000000400000004ul, 0x1C000001u, 0x1C000002u, 0x50000000u);
            AssertForkData(header.StartupFile, 0x0000000500000005ul, 0x1D000001u, 0x1D000002u, 0x60000000u);
        }

        [Fact]
        public void ParseCatalogRecord_KeyLengthAbove255_Read()
        {
            // The name of 200 code units makes the key 406 bytes long, its length is in two bytes
            byte[] data = HFSPlusImageBuilder.CatalogRecord(5, new string('N', 200), HFSPlusImageBuilder.FolderRecord(30, 0));

            var record = HFSPlus.ParseCatalogRecord(data);

            var folder = Assert.IsType<FolderRecord>(record);
            Assert.Equal(30u, folder.FolderID);
            Assert.Equal(406, folder.Key.KeyLength);
            Assert.Equal(5u, folder.Key.ParentID);
            Assert.Equal(new string('N', 200), Encoding.BigEndianUnicode.GetString(folder.Key.Name));
            Assert.Empty(folder.Key.Padding);
        }

        [Fact]
        public void ParseCatalogRecord_NameLengthAbove255_Read()
        {
            // The name of 300 code units, more than the 255 of TN1150, is read with all of its characters, its length is in two bytes
            byte[] data = HFSPlusImageBuilder.CatalogRecord(5, new string('N', 300), HFSPlusImageBuilder.FolderRecord(31, 0));

            var record = HFSPlus.ParseCatalogRecord(data);

            var folder = Assert.IsType<FolderRecord>(record);
            Assert.Equal(31u, folder.FolderID);
            Assert.Equal(new string('N', 300), Encoding.BigEndianUnicode.GetString(folder.Key.Name));
        }

        [Fact]
        public void ParseCatalogRecord_NameLengthAbove255LongerThanKey_Null()
        {
            // The key of 100 bytes holds 47 code units, the name length 300 is longer, its low byte 44 alone would fit
            byte[] data = HFSPlusImageBuilder.CatalogRecord(5, new string('N', 47), HFSPlusImageBuilder.FolderRecord(31, 0));
            Put(data, 6, 300);

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        [Fact]
        public void ParseCatalogRecord_ThreadNameLengthAbove255_Read()
        {
            // The name of 300 code units in a thread record, its length is in two bytes
            byte[] thread = HFSPlusImageBuilder.ThreadRecord(CatalogRecordType.FOLDER_THREAD, 2, new string('T', 300));
            byte[] key = [0, 6, 0, 0, 0, 7, 0, 0];

            var record = HFSPlus.ParseCatalogRecord([.. key, .. thread]);

            var threadRecord = Assert.IsType<ThreadRecord>(record);
            Assert.Equal(2u, threadRecord.ParentID);
            Assert.Equal(new string('T', 300), Encoding.BigEndianUnicode.GetString(threadRecord.Name));
        }

        [Fact]
        public void ParseCatalogRecord_RecordTypeHighByte_Null()
        {
            // The record type 0x0101 is none of the four, its low byte is that of a folder record
            var data = new byte[8 + 88];
            data[1] = 6;
            data[8] = 0x01;
            data[9] = 0x01;

            var record = HFSPlus.ParseCatalogRecord(data);

            Assert.Null(record);
        }

        /// <summary>
        /// Write a value in big-endian byte order at an offset
        /// </summary>
        private static void Put(byte[] data, int offset, ushort value) => data.WriteBigEndian(ref offset, value);

        /// <inheritdoc cref="Put(byte[], int, ushort)"/>
        private static void Put(byte[] data, int offset, uint value) => data.WriteBigEndian(ref offset, value);

        /// <inheritdoc cref="Put(byte[], int, ushort)"/>
        private static void Put(byte[] data, int offset, ulong value) => data.WriteBigEndian(ref offset, value);

        /// <summary>
        /// Write the BSD info, 16 bytes, with its own value for each field
        /// </summary>
        private static void PutBSDInfo(byte[] data, int offset)
        {
            Put(data, offset, 0x21000001u); // ownerID
            Put(data, offset + 4, 0x22000002u); // groupID
            data[offset + 8] = 0x13; // adminFlags
            data[offset + 9] = 0x24; // ownerFlags
            Put(data, offset + 10, 0x81A4); // fileMode
            Put(data, offset + 12, 0x23000003u); // special
        }

        private static void AssertBSDInfo(BSDInfo info)
        {
            Assert.Equal(0x21000001u, info.OwnerID);
            Assert.Equal(0x22000002u, info.GroupID);
            Assert.Equal((byte)0x13, info.AdminFlags);
            Assert.Equal((byte)0x24, info.OwnerFlags);
            Assert.Equal((ushort)0x81A4, info.FileMode);
            Assert.Equal(0x23000003u, info.Special);
        }

        /// <summary>
        /// Write the fork data, 80 bytes, with the start blocks and the block counts of the extents as the numbers from <paramref name="first"/> on
        /// </summary>
        private static void PutForkData(byte[] data, int offset, ulong logicalSize, uint clumpSize, uint totalBlocks, uint first)
        {
            Put(data, offset, logicalSize);
            Put(data, offset + 8, clumpSize);
            Put(data, offset + 12, totalBlocks);
            PutExtents(data, offset + 16, first);
        }

        private static void AssertForkData(ForkData fork, ulong logicalSize, uint clumpSize, uint totalBlocks, uint first)
        {
            Assert.Equal(logicalSize, fork.LogicalSize);
            Assert.Equal(clumpSize, fork.ClumpSize);
            Assert.Equal(totalBlocks, fork.TotalBlocks);
            AssertExtents(first, fork.Extents);
        }

        /// <summary>
        /// Write the extent record, 64 bytes, with the start blocks and the block counts as the numbers from <paramref name="first"/> on
        /// </summary>
        private static void PutExtents(byte[] data, int offset, uint first)
        {
            for (int i = 0; i < 16; i++)
            {
                Put(data, offset + (i * 4), first + (uint)i);
            }
        }

        private static void AssertExtents(uint first, ExtentDescriptor[] extents)
        {
            Assert.Equal(8, extents.Length);
            for (int i = 0; i < extents.Length; i++)
            {
                Assert.Equal(first + (uint)(i * 2), extents[i].StartBlock);
                Assert.Equal(first + (uint)(i * 2) + 1, extents[i].BlockCount);
            }
        }

        private static string GetName(CatalogRecord record) => Encoding.BigEndianUnicode.GetString(record.Key.Name);

        /// <summary>
        /// Get the length of a leaf record of the catalog file from the fields of its model: the key and its record
        /// </summary>
        private static int GetLength(CatalogRecord record)
        {
            // The length of the key, the parent ID and the length of the name are 8 bytes
            int keyLength = 8 + record.Key.Name.Length + record.Key.Padding.Length;
            return record switch
            {
                FolderRecord => keyLength + 88,
                FileRecord => keyLength + 248,
                ThreadRecord thread => keyLength + 10 + thread.Name.Length,
                _ => throw new InvalidOperationException(),
            };
        }
    }
}
