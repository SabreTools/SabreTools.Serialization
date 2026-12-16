using System;
using System.Collections.Generic;
using System.Text;
using SabreTools.Data.Models.HFSPlus;
using SabreTools.Numerics.Extensions;
using ForkType = SabreTools.Data.Models.HFS.ForkType;
using NodeType = SabreTools.Data.Models.HFS.NodeType;

namespace SabreTools.Serialization.Readers.Test
{
    /// <summary>
    /// Builds a minimal HFS Plus volume in memory
    /// </summary>
    /// <remarks>
    /// The default layout, with allocation blocks of 512 bytes, nodes of 512 bytes in the extents overflow file and
    /// nodes of 4096 bytes in the catalog file:
    ///  0-1 boot blocks
    ///  2 volume header
    ///  3 allocation file
    ///  4-5 extents overflow file: header node, leaf node with the last extent of the catalog file and the ninth
    ///  extent of the data fork of "BIG.BIN"
    ///  6-21 first extent of the catalog file: header node, leaf node 1
    ///  22 data fork of "README.TXT"
    ///  23, 25, 24, 26-30 data fork of "BIG.BIN" in its first extent record, 31 in the extents overflow file
    ///  32 data fork of "DATA.BIN"
    ///  33 data fork of the indirect node file "iNode21" of the hard link file "LINK", with nodeInOverflow
    ///  33-41 in nine extents, the ninth one in the extents overflow file
    ///  34-41 last extent of the catalog file, only in the extents overflow file: leaf node 2
    ///  42-43 alternate volume header
    ///
    /// With resource forks, the volume has more allocation blocks from 42 on, the alternate volume header follows
    /// them: the resource fork of "README.TXT", with readmeResourceFork, then the resource fork of "iNode21", with
    /// nodeResourceFork.
    ///
    /// Catalog leaf records:
    ///  node 1: root folder, root folder thread, "LINK", "README.TXT", "Sub"
    ///  node 2: metadata folder, "Sub" thread, "BIG.BIN", "DATA.BIN", metadata folder thread, "iNode21"
    ///
    /// The offsets and sizes of this class are those of the default layout. With other sizes of the allocation blocks
    /// or the nodes, or with other extents of the catalog file, the files move. The records stay in the two leaf
    /// nodes of the catalog file for allocation blocks up to 4096 bytes and nodes of the catalog file from 2048 bytes.
    /// </remarks>
    internal static class HFSPlusImageBuilder
    {
        public const int BlockSize = 512;
        public const int ExtentsNodeSize = 512;
        public const int CatalogNodeSize = 4096;
        public const int NodeDescriptorSize = Data.Models.HFS.Constants.NodeDescriptorSize;

        /// <summary>
        /// Offset of the Finder information and the extended Finder information in the data of a file record or a folder record
        /// </summary>
        private const int FinderInfoOffset = 48;

        /// <summary>
        /// Offset of the resource fork in the data of a file record
        /// </summary>
        private const int ResourceForkOffset = 168;

        /// <summary>
        /// Size of the volume of the default layout
        /// </summary>
        public const int VolumeSize = 44 * BlockSize;

        public const uint SubID = 16;
        public const uint ReadmeID = 17;
        public const uint BigID = 18;
        public const uint DataID = 19;
        public const uint MetadataID = 20;
        public const uint NodeID = 21;
        public const uint LinkID = 22;
        public const uint DuplicateID = 23;

        /// <summary>
        /// Size of the data fork of "BIG.BIN" in the default layout, the ninth extent holds the last bytes
        /// </summary>
        public const int BigSize = (8 * BlockSize) + 10;

        /// <summary>
        /// Offset of an allocation block in the volume of the default layout
        /// </summary>
        public static int BlockOffset(int block) => block * BlockSize;

        /// <summary>
        /// Offset of a node of the catalog file in the volume of the default layout
        /// </summary>
        public static int CatalogNodeOffset(int node) => node < 2 ? BlockOffset(6) + (node * CatalogNodeSize) : BlockOffset(34);

        /// <summary>
        /// Get the data fork of "BIG.BIN", the blocks "a" to "h" in the order of the fork and the last bytes "i"
        /// </summary>
        /// <param name="blockSize">Size of the allocation blocks</param>
        public static string GetBigText(int blockSize = BlockSize)
        {
            string blocks = string.Empty;
            foreach (char letter in "abcdefgh")
            {
                blocks += new string(letter, blockSize);
            }

            return blocks + new string('i', 10);
        }

        /// <summary>
        /// Build the volume
        /// </summary>
        /// <param name="hfsx">True for an HFSX volume with case-sensitive names, false for an HFS Plus volume</param>
        /// <param name="volumeName">Name of the volume and of its root folder</param>
        /// <param name="readmeName">Name of the file "README.TXT"</param>
        /// <param name="subName">Name of the folder "Sub"</param>
        /// <param name="subParentId">Parent ID of the folder "Sub"</param>
        /// <param name="readmeParentId">Parent ID of the file "README.TXT"</param>
        /// <param name="readmeType">File type of the file "README.TXT"</param>
        /// <param name="readmeCreator">Creator of the file "README.TXT"</param>
        /// <param name="secondLeafForwardLink">Forward link of the second leaf node of the catalog file</param>
        /// <param name="linkType">File type of the hard link file "LINK"</param>
        /// <param name="nodeName">Name of the indirect node file "iNode21"</param>
        /// <param name="blockSize">Size of the allocation blocks, up to 4096</param>
        /// <param name="catalogNodeSize">Size of the nodes of the catalog file, from 2048</param>
        /// <param name="extentsNodeSize">Size of the nodes of the extents overflow file</param>
        /// <param name="catalogExtentBlocks">Numbers of blocks of the extents of the catalog file in the order of the file, null for one extent of its first two nodes and one of its last node. All extents but the last one are in the volume header, the last one only in the extents overflow file.</param>
        /// <param name="metadataParentId">Parent ID of the metadata folder</param>
        /// <param name="metadataName">Name of the metadata folder</param>
        /// <param name="nodeParentId">Parent ID of the indirect node file "iNode21", the ID of the metadata folder for null</param>
        /// <param name="nodeInOverflow">True to have the data fork of the indirect node file in nine extents, the ninth one only in the extents overflow file, with the text of <see cref="GetBigText"/></param>
        /// <param name="duplicateNode">True to add a second file of the name of the indirect node file in its folder, with the data fork "data"</param>
        /// <param name="linkCreator">Creator of the hard link file "LINK"</param>
        /// <param name="readmeFinderInfo">Finder information followed by the extended Finder information of the file "README.TXT", 32 bytes as they are recorded, null for its file type and creator</param>
        /// <param name="subFinderInfo">Finder information followed by the extended Finder information of the folder "Sub", 32 bytes as they are recorded, null for zeros</param>
        /// <param name="rootFinderInfo">Finder information followed by the extended Finder information of the root folder, 32 bytes as they are recorded, null for zeros</param>
        /// <param name="readmeResourceFork">Resource fork of the file "README.TXT", null for none</param>
        /// <param name="resourceForkInOverflow">True to have the resource fork of the file "README.TXT" in extents of one allocation block, the ninth one and those after it only in the extents overflow file, with a resource fork of more than eight allocation blocks</param>
        /// <param name="nodeFinderInfo">Finder information followed by the extended Finder information of the indirect node file "iNode21", 32 bytes as they are recorded, null for its file type and creator</param>
        /// <param name="nodeResourceFork">Resource fork of the indirect node file "iNode21", null for none</param>
        public static byte[] Build(bool hfsx = false,
            string volumeName = "Volume",
            string readmeName = "README.TXT",
            string subName = "Sub",
            uint subParentId = Constants.RootFolderID,
            uint readmeParentId = Constants.RootFolderID,
            string readmeType = "TEXT",
            string readmeCreator = "ttxt",
            uint secondLeafForwardLink = 0,
            string linkType = "hlnk",
            string nodeName = "iNode21",
            int blockSize = BlockSize,
            int catalogNodeSize = CatalogNodeSize,
            int extentsNodeSize = ExtentsNodeSize,
            int[]? catalogExtentBlocks = null,
            uint metadataParentId = Constants.RootFolderID,
            string metadataName = Constants.MetadataFolderName,
            uint? nodeParentId = null,
            bool nodeInOverflow = false,
            bool duplicateNode = false,
            string linkCreator = "hfs+",
            byte[]? readmeFinderInfo = null,
            byte[]? subFinderInfo = null,
            byte[]? rootFinderInfo = null,
            byte[]? readmeResourceFork = null,
            bool resourceForkInOverflow = false,
            byte[]? nodeFinderInfo = null,
            byte[]? nodeResourceFork = null)
        {
            int Blocks(int bytes) => (bytes + blockSize - 1) / blockSize;

            // The allocation blocks in the order of the volume, the last extents of the catalog file after the data forks
            int[] catalogBlocks = catalogExtentBlocks ?? [Blocks(2 * catalogNodeSize), Blocks(catalogNodeSize)];
            int extentsBlocks = Blocks(2 * extentsNodeSize);
            int block = Blocks(Constants.VolumeHeaderOffset + Constants.VolumeHeaderSize);
            int allocationFile = block++;
            int extentsFile = block;
            block += extentsBlocks;

            var catalogStarts = new int[catalogBlocks.Length];
            catalogStarts[0] = block;
            block += catalogBlocks[0];
            int readme = block++;
            int big = block;
            block += 9;
            int data = block++;
            int node = block;
            block += nodeInOverflow ? 9 : 1;
            for (int i = 1; i < catalogBlocks.Length; i++)
            {
                catalogStarts[i] = block;
                block += catalogBlocks[i];
            }

            // The resource forks are in the allocation blocks after the last extent of the catalog file
            int readmeForkBlocks = readmeResourceFork is null ? 0 : Blocks(readmeResourceFork.Length);
            if (resourceForkInOverflow && readmeForkBlocks <= 8)
                throw new ArgumentException("A resource fork in the extents overflow file has more than eight allocation blocks", nameof(readmeResourceFork));

            int readmeFork = block;
            block += readmeForkBlocks;
            int nodeForkBlocks = nodeResourceFork is null ? 0 : Blocks(nodeResourceFork.Length);
            int nodeFork = block;
            block += nodeForkBlocks;

            // The alternate volume header is 1024 bytes before the end, the size is a multiple of 1024 bytes
            int totalBlocks = block + Blocks(Constants.VolumeHeaderOffset);
            int volumeSize = totalBlocks * blockSize;
            if (volumeSize % 1024 != 0)
                totalBlocks++;

            // All extents but the last one of the catalog file are in the volume header
            int headerExtents = catalogBlocks.Length == 1 ? 1 : catalogBlocks.Length - 1;
            int[] catalogHeaderExtents = GetExtents(catalogStarts, catalogBlocks, 0, headerExtents);
            int[] catalogOverflowExtents = GetExtents(catalogStarts, catalogBlocks, headerExtents, catalogBlocks.Length - headerExtents);
            int catalogOverflowStart = 0;
            for (int i = 0; i < headerExtents; i++)
            {
                catalogOverflowStart += catalogBlocks[i];
            }

            var volume = new byte[totalBlocks * blockSize];

            // Volume header
            var header = new byte[Constants.VolumeHeaderSize];
            int offset = 0;
            header.WriteBigEndian(ref offset, hfsx ? Constants.HFSXSignature : Constants.Signature);
            header.WriteBigEndian(ref offset, hfsx ? Constants.HFSXVersion : Constants.Version);
            header.WriteBigEndian(ref offset, (uint)VolumeAttributes.UNMOUNTED);
            WriteAscii(header, offset, "10.0");
            offset = 32;
            header.WriteBigEndian(ref offset, 5u);
            header.WriteBigEndian(ref offset, 2u);
            header.WriteBigEndian(ref offset, (uint)blockSize);
            header.WriteBigEndian(ref offset, (uint)totalBlocks);
            offset = 64;
            header.WriteBigEndian(ref offset, LinkID + 1);
            offset = 112;
            WriteForkData(header, ref offset, (ulong)blockSize, 1, allocationFile, 1);
            WriteForkData(header, ref offset, (ulong)(2 * extentsNodeSize), (uint)extentsBlocks, extentsFile, extentsBlocks);
            WriteForkData(header, ref offset, (ulong)(3 * catalogNodeSize), (uint)Sum(catalogBlocks), catalogHeaderExtents);
            Array.Copy(header, 0, volume, Constants.VolumeHeaderOffset, header.Length);
            Array.Copy(header, 0, volume, volume.Length - Constants.VolumeHeaderOffset, header.Length);

            // Extents overflow file
            byte[][] extentsRecords = [ExtentsRecord(BigID, 8, big + 8, 1)];
            if (resourceForkInOverflow)
                extentsRecords = [ExtentsRecord(ForkType.RESOURCE, ReadmeID, 8, readmeFork + 8, readmeForkBlocks - 8), .. extentsRecords];

            if (catalogBlocks.Length > 1)
                extentsRecords = [ExtentsRecord(Constants.CatalogFileID, (uint)catalogOverflowStart, catalogOverflowExtents), .. extentsRecords];

            if (nodeInOverflow)
                extentsRecords = [.. extentsRecords, ExtentsRecord(NodeID, 8, node + 8, 1)];

            var extentsBytes = new byte[2 * extentsNodeSize];
            WriteHeaderNode(extentsBytes, 0, extentsNodeSize, (uint)extentsRecords.Length, 1, 1, 2, 10, 0);
            WriteLeafNode(extentsBytes, extentsNodeSize, extentsNodeSize, 0, extentsRecords);
            Array.Copy(extentsBytes, 0, volume, extentsFile * blockSize, extentsBytes.Length);

            // Catalog file, copied to its extents in the order of the file
            var catalogBytes = new byte[3 * catalogNodeSize];
            WriteHeaderNode(catalogBytes, 0, catalogNodeSize, duplicateNode ? 12u : 11u, 1, 2, 3, 516, hfsx ? (byte)KeyCompareType.BINARY_COMPARE : (byte)0);
            byte[] rootRecord = FolderRecord(Constants.RootFolderID, 4);
            rootFinderInfo?.CopyTo(rootRecord, FinderInfoOffset);

            byte[] readmeRecord = FileRecord(ReadmeID, 11, readmeType, readmeCreator, 0, readme, 1);
            readmeFinderInfo?.CopyTo(readmeRecord, FinderInfoOffset);
            if (readmeResourceFork is not null)
            {
                // One extent, or the first eight extents of one allocation block and the rest in the extents overflow file
                int[] resourceExtents = resourceForkInOverflow
                    ? [readmeFork, 1, readmeFork + 1, 1, readmeFork + 2, 1, readmeFork + 3, 1, readmeFork + 4, 1, readmeFork + 5, 1, readmeFork + 6, 1, readmeFork + 7, 1]
                    : [readmeFork, readmeForkBlocks];
                SetResourceFork(readmeRecord, readmeResourceFork.Length, readmeForkBlocks, resourceExtents);
            }

            byte[] subRecord = FolderRecord(SubID, 2);
            subFinderInfo?.CopyTo(subRecord, FinderInfoOffset);

            WriteLeafNode(catalogBytes, catalogNodeSize, catalogNodeSize, 2,
                CatalogRecord(Constants.RootParentID, volumeName, rootRecord),
                CatalogRecord(Constants.RootFolderID, string.Empty, ThreadRecord(CatalogRecordType.FOLDER_THREAD, Constants.RootParentID, volumeName)),
                CatalogRecord(Constants.RootFolderID, "LINK", FileRecord(LinkID, 0, linkType, linkCreator, NodeID)),
                CatalogRecord(readmeParentId, readmeName, readmeRecord),
                CatalogRecord(subParentId, subName, subRecord));

            // The indirect node file has one block, or nine extents of one block with the last bytes in the ninth one
            byte[] nodeRecord = nodeInOverflow
                ? FileRecord(NodeID, (ulong)((8 * blockSize) + 10), "TEXT", "ttxt", 0, node, 1, node + 1, 1, node + 2, 1, node + 3, 1, node + 4, 1, node + 5, 1, node + 6, 1, node + 7, 1)
                : FileRecord(NodeID, 11, "TEXT", "ttxt", 0, node, 1);
            nodeFinderInfo?.CopyTo(nodeRecord, FinderInfoOffset);
            if (nodeResourceFork is not null)
                SetResourceFork(nodeRecord, nodeResourceFork.Length, nodeForkBlocks, [nodeFork, nodeForkBlocks]);

            var secondLeaf = new List<byte[]>
            {
                CatalogRecord(metadataParentId, metadataName, FolderRecord(MetadataID, 1)),
                CatalogRecord(SubID, string.Empty, ThreadRecord(CatalogRecordType.FOLDER_THREAD, subParentId, subName)),
                CatalogRecord(SubID, "BIG.BIN", FileRecord(BigID, (ulong)((8 * blockSize) + 10), "TEXT", "ttxt", 0, big, 1, big + 2, 1, big + 1, 1, big + 3, 1, big + 4, 1, big + 5, 1, big + 6, 1, big + 7, 1)),
                CatalogRecord(SubID, "DATA.BIN", FileRecord(DataID, 4, "TEXT", "ttxt", 0, data, 1)),
                CatalogRecord(MetadataID, string.Empty, ThreadRecord(CatalogRecordType.FOLDER_THREAD, metadataParentId, metadataName)),
                CatalogRecord(nodeParentId ?? MetadataID, nodeName, nodeRecord),
            };

            if (duplicateNode)
                secondLeaf.Add(CatalogRecord(nodeParentId ?? MetadataID, nodeName, FileRecord(DuplicateID, 4, "TEXT", "ttxt", 0, data, 1)));

            WriteLeafNode(catalogBytes, 2 * catalogNodeSize, catalogNodeSize, secondLeafForwardLink, secondLeaf.ToArray());

            int position = 0;
            for (int i = 0; i < catalogBlocks.Length; i++)
            {
                int length = Math.Min(catalogBlocks[i] * blockSize, catalogBytes.Length - position);
                Array.Copy(catalogBytes, position, volume, catalogStarts[i] * blockSize, length);
                position += length;
            }

            // Data forks, the blocks of "BIG.BIN" hold "a" to "h" in the order of the fork, its ninth extent "i"
            WriteAscii(volume, readme * blockSize, "hello world");
            int[] bigBlocks = [big, big + 2, big + 1, big + 3, big + 4, big + 5, big + 6, big + 7];
            for (int i = 0; i < bigBlocks.Length; i++)
            {
                volume.AsSpan(bigBlocks[i] * blockSize, blockSize).Fill((byte)('a' + i));
            }

            volume.AsSpan((big + 8) * blockSize, 10).Fill((byte)'i');
            WriteAscii(volume, data * blockSize, "data");
            if (nodeInOverflow)
            {
                for (int i = 0; i < 8; i++)
                {
                    volume.AsSpan((node + i) * blockSize, blockSize).Fill((byte)('a' + i));
                }

                volume.AsSpan((node + 8) * blockSize, 10).Fill((byte)'i');
            }
            else
            {
                WriteAscii(volume, node * blockSize, "linked file");
            }

            readmeResourceFork?.CopyTo(volume, readmeFork * blockSize);
            nodeResourceFork?.CopyTo(volume, nodeFork * blockSize);

            return volume;
        }

        /// <summary>
        /// Build an HFS wrapper, a volume of <see cref="HFSImageBuilder"/> with an HFS Plus volume embedded in
        /// allocation block 10 on
        /// </summary>
        /// <param name="embedded">HFS Plus volume to embed, a multiple of the allocation block size of the wrapper</param>
        /// <param name="wrapper">HFS volume of <see cref="HFSImageBuilder"/>, null for the default one</param>
        public static byte[] BuildWrapped(byte[] embedded, byte[]? wrapper = null)
        {
            const int embeddedStart = 10;
            int embeddedOffset = HFSImageBuilder.AllocationBlockOffset(embeddedStart);

            var image = new byte[embeddedOffset + embedded.Length];
            (wrapper ?? HFSImageBuilder.Build()).CopyTo(image, 0);
            embedded.CopyTo(image, embeddedOffset);

            // The signature and the extent of the embedded volume
            int offset = Data.Models.HFS.Constants.MasterDirectoryBlockOffset + 124;
            image.WriteBigEndian(ref offset, Data.Models.HFS.Constants.EmbeddedHFSPlusSignature);
            image.WriteBigEndian(ref offset, (ushort)embeddedStart);
            image.WriteBigEndian(ref offset, (ushort)(embedded.Length / HFSImageBuilder.AllocationBlockSize));
            return image;
        }

        /// <summary>
        /// Build a leaf node with its records and the offsets of the records at the end
        /// </summary>
        /// <param name="nodeSize">Size of the node</param>
        /// <param name="forwardLink">Forward link of the node</param>
        /// <param name="records">Bytes of the records</param>
        public static byte[] LeafNode(int nodeSize, uint forwardLink, params byte[][] records)
        {
            var node = new byte[nodeSize];
            WriteLeafNode(node, 0, nodeSize, forwardLink, records);
            return node;
        }

        /// <summary>
        /// Build a leaf record of the catalog file, the record data follows the key, whose length is always even
        /// </summary>
        public static byte[] CatalogRecord(uint parentId, string name, byte[] data)
        {
            int keyLength = 6 + (name.Length * 2);

            var record = new byte[2 + keyLength + data.Length];
            int offset = 0;
            record.WriteBigEndian(ref offset, (ushort)keyLength);
            record.WriteBigEndian(ref offset, parentId);
            WriteName(record, ref offset, name);
            Array.Copy(data, 0, record, offset, data.Length);
            return record;
        }

        public static byte[] FolderRecord(uint folderId, uint valence)
        {
            var data = new byte[88];
            int offset = 0;
            data.WriteBigEndian(ref offset, (ushort)CatalogRecordType.FOLDER);
            offset += 2;
            data.WriteBigEndian(ref offset, valence);
            data.WriteBigEndian(ref offset, folderId);
            return data;
        }

        /// <summary>
        /// Build the data of a file record, with the data fork in extents of pairs of start block and block count
        /// </summary>
        public static byte[] FileRecord(uint fileId, ulong dataLength, string fileType, string creator, uint special, params int[] extents)
        {
            var data = new byte[248];
            int offset = 0;
            data.WriteBigEndian(ref offset, (ushort)CatalogRecordType.FILE);
            offset = 8;
            data.WriteBigEndian(ref offset, fileId);
            offset = 44;
            data.WriteBigEndian(ref offset, special);
            WriteAscii(data, 48, fileType + creator);

            uint totalBlocks = 0;
            for (int i = 1; i < extents.Length; i += 2)
            {
                totalBlocks += (uint)extents[i];
            }

            offset = 88;
            WriteForkData(data, ref offset, dataLength, totalBlocks, extents);
            return data;
        }

        /// <summary>
        /// Build the data of a thread record, whose name has only the characters in use
        /// </summary>
        public static byte[] ThreadRecord(CatalogRecordType type, uint parentId, string name)
        {
            var data = new byte[10 + (name.Length * 2)];
            int offset = 0;
            data.WriteBigEndian(ref offset, (ushort)type);
            offset += 2;
            data.WriteBigEndian(ref offset, parentId);
            WriteName(data, ref offset, name);
            return data;
        }

        /// <summary>
        /// Build a leaf record of the extents overflow file for a data fork
        /// </summary>
        public static byte[] ExtentsRecord(uint fileId, uint startBlock, params int[] extents)
            => ExtentsRecord(ForkType.DATA, fileId, startBlock, extents);

        /// <summary>
        /// Build a leaf record of the extents overflow file for a fork
        /// </summary>
        public static byte[] ExtentsRecord(ForkType forkType, uint fileId, uint startBlock, params int[] extents)
        {
            var record = new byte[12 + (Constants.ExtentRecordLength * 8)];
            int offset = 0;
            record.WriteBigEndian(ref offset, (ushort)10);
            record[offset++] = (byte)forkType;
            offset++;
            record.WriteBigEndian(ref offset, fileId);
            record.WriteBigEndian(ref offset, startBlock);
            WriteExtents(record, ref offset, extents);
            return record;
        }

        /// <summary>
        /// Write the resource fork of a file record, with its first extent record from pairs of start block and block count
        /// </summary>
        private static void SetResourceFork(byte[] record, int length, int blocks, int[] extents)
        {
            int offset = ResourceForkOffset;
            WriteForkData(record, ref offset, (ulong)length, (uint)blocks, extents);
        }

        /// <summary>
        /// Get the extents of some of the extents of a file as pairs of start block and block count
        /// </summary>
        private static int[] GetExtents(int[] starts, int[] counts, int first, int count)
        {
            var extents = new int[count * 2];
            for (int i = 0; i < count; i++)
            {
                extents[i * 2] = starts[first + i];
                extents[(i * 2) + 1] = counts[first + i];
            }

            return extents;
        }

        private static int Sum(int[] values)
        {
            int sum = 0;
            foreach (int value in values)
            {
                sum += value;
            }

            return sum;
        }

        /// <summary>
        /// Write a header node with the header record
        /// </summary>
        private static void WriteHeaderNode(byte[] file, int nodeOffset, int nodeSize, uint leafRecords, uint firstLeafNode, uint lastLeafNode, uint nodeCount, ushort maximumKeyLength, byte keyCompareType)
        {
            int offset = nodeOffset;
            WriteNodeDescriptor(file, ref offset, 0, NodeType.HEADER, 0, 3);
            file.WriteBigEndian(ref offset, (ushort)1);
            file.WriteBigEndian(ref offset, firstLeafNode);
            file.WriteBigEndian(ref offset, leafRecords);
            file.WriteBigEndian(ref offset, firstLeafNode);
            file.WriteBigEndian(ref offset, lastLeafNode);
            file.WriteBigEndian(ref offset, (ushort)nodeSize);
            file.WriteBigEndian(ref offset, maximumKeyLength);
            file.WriteBigEndian(ref offset, nodeCount);
            offset += 4 + 2 + 4 + 1;
            file[offset++] = keyCompareType;
            file.WriteBigEndian(ref offset, (uint)(BTreeAttributes.BIG_KEYS | BTreeAttributes.VARIABLE_INDEX_KEYS));

            // The offsets of the header record, the user data record, the map record and the free space
            ushort[] recordOffsets = [NodeDescriptorSize, 120, 248, (ushort)(nodeSize - 8)];
            for (int i = 0; i < recordOffsets.Length; i++)
            {
                offset = nodeOffset + nodeSize - ((i + 1) * 2);
                file.WriteBigEndian(ref offset, recordOffsets[i]);
            }
        }

        /// <summary>
        /// Write a leaf node with its records and the offsets of the records at the end
        /// </summary>
        private static void WriteLeafNode(byte[] file, int nodeOffset, int nodeSize, uint forwardLink, params byte[][] records)
        {
            int offset = nodeOffset;
            WriteNodeDescriptor(file, ref offset, forwardLink, NodeType.LEAF, 1, (ushort)records.Length);

            int recordOffset = NodeDescriptorSize;
            for (int i = 0; i <= records.Length; i++)
            {
                int offsetPosition = nodeOffset + nodeSize - ((i + 1) * 2);
                file.WriteBigEndian(ref offsetPosition, (ushort)recordOffset);
                if (i == records.Length)
                    break;

                Array.Copy(records[i], 0, file, nodeOffset + recordOffset, records[i].Length);
                recordOffset += records[i].Length;
            }
        }

        private static void WriteNodeDescriptor(byte[] file, ref int offset, uint forwardLink, NodeType type, byte height, ushort recordCount)
        {
            file.WriteBigEndian(ref offset, forwardLink);
            file.WriteBigEndian(ref offset, 0u);
            file[offset++] = (byte)type;
            file[offset++] = height;
            file.WriteBigEndian(ref offset, recordCount);
            offset += 2;
        }

        /// <summary>
        /// Write fork data with an extent record from pairs of start block and block count
        /// </summary>
        private static void WriteForkData(byte[] data, ref int offset, ulong logicalSize, uint totalBlocks, params int[] extents)
        {
            data.WriteBigEndian(ref offset, logicalSize);
            offset += 4;
            data.WriteBigEndian(ref offset, totalBlocks);
            WriteExtents(data, ref offset, extents);
        }

        /// <summary>
        /// Write an extent record of eight extents from pairs of start block and block count
        /// </summary>
        private static void WriteExtents(byte[] data, ref int offset, params int[] extents)
        {
            for (int i = 0; i < Constants.ExtentRecordLength * 2; i++)
            {
                data.WriteBigEndian(ref offset, i < extents.Length ? (uint)extents[i] : 0u);
            }
        }

        /// <summary>
        /// Write a name, its length and its UTF-16 code units
        /// </summary>
        private static void WriteName(byte[] data, ref int offset, string name)
        {
            data.WriteBigEndian(ref offset, (ushort)name.Length);
            byte[] bytes = Encoding.BigEndianUnicode.GetBytes(name);
            bytes.CopyTo(data, offset);
            offset += bytes.Length;
        }

        private static void WriteAscii(byte[] data, int offset, string value)
            => Encoding.ASCII.GetBytes(value).CopyTo(data, offset);
    }
}
