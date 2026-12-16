using System;
using System.Text;
using SabreTools.Data.Models.HFS;
using SabreTools.Numerics.Extensions;

namespace SabreTools.Serialization.Readers.Test
{
    /// <summary>
    /// Builds a minimal HFS volume and Apple Partition Maps in memory
    /// </summary>
    /// <remarks>
    /// Logical blocks of 512 bytes:
    ///  0-1 boot blocks
    ///  2 Master Directory Block
    ///  3 volume bitmap
    ///  5 allocation block 0, allocation blocks of 1024 bytes
    ///
    /// Allocation blocks:
    ///  0 extents overflow file: header node, leaf node with the fourth extent of the data fork of "BIG.BIN"
    ///  1-2 catalog file in two extents: header node, leaf nodes 1 and 2, unused node 3
    ///  3 data fork of "README.TXT"
    ///  4 data fork of "DATA.BIN"
    ///  5, 7, 6 data fork of "BIG.BIN" in its first extent record, 8 in the extents overflow file
    ///  9 on resource fork of "README.TXT", only with a resource fork
    ///
    /// Catalog leaf records:
    ///  node 1: root directory, root directory thread, "README.TXT", "Sub"
    ///  node 2: "Sub" thread, "BIG.BIN", "DATA.BIN"
    /// </remarks>
    internal static class HFSImageBuilder
    {
        public const int AllocationBlockSize = 1024;
        public const int AllocationBlockStart = 5;
        public const int AllocationBlockCount = 9;

        /// <summary>
        /// Size of the volume, with the alternate Master Directory Block and a spare block at the end
        /// </summary>
        public const int VolumeSize = (AllocationBlockStart * Constants.LogicalBlockSize) + (AllocationBlockCount * AllocationBlockSize) + (2 * Constants.LogicalBlockSize);

        public const uint SubID = 17;
        public const uint ReadmeID = 16;
        public const uint BigID = 18;
        public const uint DataID = 19;

        /// <summary>
        /// Size of the data fork of "BIG.BIN", the fourth extent holds the last bytes
        /// </summary>
        public const int BigSize = (3 * AllocationBlockSize) + 10;

        /// <summary>
        /// Offset of an allocation block in the volume
        /// </summary>
        public static int AllocationBlockOffset(int block) => (AllocationBlockStart * Constants.LogicalBlockSize) + (block * AllocationBlockSize);

        /// <summary>
        /// Offset of a node of the catalog file in the volume
        /// </summary>
        public static int CatalogNodeOffset(int node) => AllocationBlockOffset(1) + (node * Constants.NodeSize);

        /// <summary>
        /// Build the volume
        /// </summary>
        /// <param name="volumeName">Name of the volume and of its root directory</param>
        /// <param name="readmeName">Name of the file "README.TXT"</param>
        /// <param name="subName">Name of the directory "Sub"</param>
        /// <param name="subParentId">Parent ID of the directory "Sub"</param>
        /// <param name="secondLeafForwardLink">Forward link of the second leaf node of the catalog file</param>
        /// <param name="readmeParentId">Parent ID of the file "README.TXT"</param>
        /// <param name="subFilesParentId">Parent ID of the files "BIG.BIN" and "DATA.BIN"</param>
        /// <param name="dataId">File ID of the file "DATA.BIN"</param>
        /// <param name="catalogExtentInOverflow">True to have the second extent of the catalog file only in the extents overflow file, false to have both in the Master Directory Block</param>
        /// <param name="readmeFinderInfo">Finder information followed by the extended Finder information of the file "README.TXT", 32 bytes as they are recorded, null for the file type "TEXT" and the creator "ttxt"</param>
        /// <param name="subFinderInfo">Finder information followed by the extended Finder information of the directory "Sub", 32 bytes as they are recorded, null for zeros</param>
        /// <param name="rootFinderInfo">Finder information followed by the extended Finder information of the root directory, 32 bytes as they are recorded, null for zeros</param>
        /// <param name="readmeResourceFork">Resource fork of the file "README.TXT", in the allocation blocks after those of the data forks, null for none</param>
        /// <param name="resourceForkInOverflow">True to have the resource fork in four extents, the fourth one only in the extents overflow file, with a resource fork of more than three allocation blocks</param>
        /// <param name="dataName">Name of the file "DATA.BIN"</param>
        public static byte[] Build(string volumeName = "Volume",
            string readmeName = "README.TXT",
            string subName = "Sub",
            uint subParentId = Constants.RootDirectoryID,
            uint secondLeafForwardLink = 0,
            uint readmeParentId = Constants.RootDirectoryID,
            uint subFilesParentId = SubID,
            uint dataId = DataID,
            bool catalogExtentInOverflow = false,
            byte[]? readmeFinderInfo = null,
            byte[]? subFinderInfo = null,
            byte[]? rootFinderInfo = null,
            byte[]? readmeResourceFork = null,
            bool resourceForkInOverflow = false,
            string dataName = "DATA.BIN")
        {
            // The resource fork is in the allocation blocks after those of the data forks
            int forkBlocks = readmeResourceFork is null ? 0 : (readmeResourceFork.Length + AllocationBlockSize - 1) / AllocationBlockSize;
            int blockCount = AllocationBlockCount + forkBlocks;
            int volumeSize = VolumeSize + (forkBlocks * AllocationBlockSize);
            if (resourceForkInOverflow && forkBlocks <= 3)
                throw new ArgumentException("A resource fork in the extents overflow file has more than three allocation blocks", nameof(readmeResourceFork));

            var volume = new byte[volumeSize];

            // Master Directory Block
            var mdb = new byte[Constants.MasterDirectoryBlockSize];
            int offset = 0;
            mdb.WriteBigEndian(ref offset, Constants.Signature);
            offset = 12;
            mdb.WriteBigEndian(ref offset, (ushort)1);
            mdb.WriteBigEndian(ref offset, (ushort)3);
            offset = 18;
            mdb.WriteBigEndian(ref offset, (ushort)blockCount);
            mdb.WriteBigEndian(ref offset, (uint)AllocationBlockSize);
            mdb.WriteBigEndian(ref offset, (uint)AllocationBlockSize);
            mdb.WriteBigEndian(ref offset, (ushort)AllocationBlockStart);
            mdb.WriteBigEndian(ref offset, DataID + 1);
            offset = 36;
            WritePascal(mdb, offset, volumeName);
            offset = 82;
            mdb.WriteBigEndian(ref offset, (ushort)1);
            mdb.WriteBigEndian(ref offset, 3u);
            mdb.WriteBigEndian(ref offset, 1u);
            offset = 130;
            mdb.WriteBigEndian(ref offset, (uint)AllocationBlockSize);
            WriteExtents(mdb, ref offset, 0, 1);
            mdb.WriteBigEndian(ref offset, (uint)(2 * AllocationBlockSize));
            if (catalogExtentInOverflow)
                WriteExtents(mdb, ref offset, 1, 1);
            else
                WriteExtents(mdb, ref offset, 1, 1, 2, 1);

            Array.Copy(mdb, 0, volume, Constants.MasterDirectoryBlockOffset, mdb.Length);
            Array.Copy(mdb, 0, volume, volumeSize - (2 * Constants.LogicalBlockSize), mdb.Length);

            // Extents overflow file
            int extentsFile = AllocationBlockOffset(0);
            byte[][] extentsRecords = [ExtentsRecord(BigID, ForkType.DATA, 3, 8, 1)];
            if (resourceForkInOverflow)
                extentsRecords = [ExtentsRecord(ReadmeID, ForkType.RESOURCE, 3, AllocationBlockCount + 3, (ushort)(forkBlocks - 3)), .. extentsRecords];

            if (catalogExtentInOverflow)
                extentsRecords = [ExtentsRecord(Constants.CatalogFileID, ForkType.DATA, 1, 2, 1), .. extentsRecords];

            WriteHeaderNode(volume, extentsFile, (uint)extentsRecords.Length, 2, 7);
            WriteLeafNode(volume, extentsFile + Constants.NodeSize, 0, extentsRecords);

            // Catalog file
            byte[] readmeRecord = FileRecord(ReadmeID, 11, 3, 1);
            if (readmeFinderInfo is not null)
                SetFinderInfo(readmeRecord, 4, 56, readmeFinderInfo);

            if (readmeResourceFork is not null)
            {
                // One extent, or three extents of one allocation block and the rest in the extents overflow file
                ushort[] resourceExtents = resourceForkInOverflow
                    ? [AllocationBlockCount, 1, AllocationBlockCount + 1, 1, AllocationBlockCount + 2, 1]
                    : [AllocationBlockCount, (ushort)forkBlocks];
                SetResourceFork(readmeRecord, readmeResourceFork.Length, forkBlocks, resourceExtents);
            }

            byte[] rootRecord = DirectoryRecord(Constants.RootDirectoryID, 2);
            if (rootFinderInfo is not null)
                SetFinderInfo(rootRecord, 22, 38, rootFinderInfo);

            byte[] subRecord = DirectoryRecord(SubID, 2);
            if (subFinderInfo is not null)
                SetFinderInfo(subRecord, 22, 38, subFinderInfo);

            WriteHeaderNode(volume, CatalogNodeOffset(0), 7, 4, 37);
            WriteLeafNode(volume, CatalogNodeOffset(1), 2,
                CatalogRecord(Constants.RootParentID, volumeName, rootRecord),
                CatalogRecord(Constants.RootDirectoryID, string.Empty, ThreadRecord(CatalogRecordType.DIRECTORY_THREAD, Constants.RootParentID, volumeName)),
                CatalogRecord(readmeParentId, readmeName, readmeRecord),
                CatalogRecord(subParentId, subName, subRecord));
            WriteLeafNode(volume, CatalogNodeOffset(2), secondLeafForwardLink,
                CatalogRecord(SubID, string.Empty, ThreadRecord(CatalogRecordType.DIRECTORY_THREAD, subParentId, subName)),
                CatalogRecord(subFilesParentId, "BIG.BIN", FileRecord(BigID, BigSize, 5, 1, 7, 1, 6, 1)),
                CatalogRecord(subFilesParentId, dataName, FileRecord(dataId, 4, 4, 1)));

            // Data forks
            WriteAscii(volume, AllocationBlockOffset(3), "hello world");
            WriteAscii(volume, AllocationBlockOffset(4), "data");
            volume.AsSpan(AllocationBlockOffset(5), AllocationBlockSize).Fill((byte)'a');
            volume.AsSpan(AllocationBlockOffset(7), AllocationBlockSize).Fill((byte)'b');
            volume.AsSpan(AllocationBlockOffset(6), AllocationBlockSize).Fill((byte)'c');
            volume.AsSpan(AllocationBlockOffset(8), 10).Fill((byte)'d');
            readmeResourceFork?.CopyTo(volume, AllocationBlockOffset(AllocationBlockCount));

            return volume;
        }

        /// <summary>
        /// Get the Finder information followed by the extended Finder information, 32 bytes that differ from each other and are not 0
        /// </summary>
        /// <param name="first">First byte, each of the others is one more than the one before it</param>
        public static byte[] GetFinderInfo(byte first)
        {
            var finderInfo = new byte[32];
            for (int i = 0; i < finderInfo.Length; i++)
            {
                finderInfo[i] = (byte)(first + i);
            }

            return finderInfo;
        }

        /// <summary>
        /// Get the bytes of a resource fork, which differ from the bytes next to them and from those of the data forks
        /// </summary>
        /// <param name="length">Length of the resource fork</param>
        public static byte[] GetResourceFork(int length)
        {
            var resourceFork = new byte[length];
            for (int i = 0; i < length; i++)
            {
                resourceFork[i] = (byte)(0x80 + (i % 0x7F));
            }

            return resourceFork;
        }

        /// <summary>
        /// Build the volume with the names "日本" of the volume, "日本語.TXT" of the file "README.TXT" and "資料" of the
        /// directory "Sub" in Mac OS Japanese
        /// </summary>
        /// <remarks>The names are built from placeholders of the same length, replaced by their Shift JIS bytes, which Mac OS Japanese shares</remarks>
        public static byte[] BuildJapanese()
        {
            byte[] volume = Build(volumeName: "JJJJ", readmeName: "JJJJJJ.TXT", subName: "KKKK");
            Replace(volume, "JJJJJJ", [0x93, 0xFA, 0x96, 0x7B, 0x8C, 0xEA]);
            Replace(volume, "JJJJ", [0x93, 0xFA, 0x96, 0x7B]);
            Replace(volume, "KKKK", [0x8E, 0x91, 0x97, 0xBF]);
            return volume;
        }

        /// <summary>
        /// Build a volume whose leaf node with the contents of "Sub" comes first
        /// </summary>
        /// <param name="subFilesParentId">Parent ID of the files "BIG.BIN" and "DATA.BIN"</param>
        /// <param name="dataName">Name of the file "DATA.BIN"</param>
        public static byte[] BuildContentsBeforeDirectory(uint subFilesParentId = SubID, string dataName = "DATA.BIN")
        {
            byte[] image = Build(secondLeafForwardLink: 1, subFilesParentId: subFilesParentId, dataName: dataName);
            int offset = CatalogNodeOffset(0) + Constants.NodeDescriptorSize + 10;
            image.WriteBigEndian(ref offset, 2u);
            offset = CatalogNodeOffset(1);
            image.WriteBigEndian(ref offset, 0u);

            return image;
        }

        /// <summary>
        /// Pack user data into raw Mode 1 sectors of 2352 bytes, with the sync bytes, the header and 2048 bytes of user data, filled up with zeros to full sectors
        /// </summary>
        public static byte[] ToRawSectors(byte[] userData)
        {
            int sectors = (userData.Length + 2047) / 2048;
            byte[] raw = new byte[sectors * 2352];
            for (int i = 0; i < sectors; i++)
            {
                int sector = i * 2352;
                for (int j = 1; j <= 10; j++)
                {
                    raw[sector + j] = 0xFF;
                }

                raw[sector + 15] = 1;
                Array.Copy(userData, i * 2048, raw, sector + 16, Math.Min(2048, userData.Length - (i * 2048)));
            }

            return raw;
        }

        /// <summary>
        /// Build an Apple Partition Map with a partition for each volume, followed by the volumes
        /// </summary>
        /// <param name="blockSize">Block size in the Driver Descriptor Record</param>
        /// <param name="mapBlockSize">Size of the blocks of the partition map, the entries are in blocks 1 and on, the partitions start at blocks</param>
        /// <param name="volumes">Volumes of the Apple_HFS partitions</param>
        public static byte[] BuildPartitioned(int blockSize, int mapBlockSize, params byte[][] volumes)
        {
            // Block 0 holds the Driver Descriptor Record, the partition map follows
            int mapBlocks = volumes.Length + 1;

            var partitionBlocks = new int[volumes.Length];
            int blocks = mapBlocks + 1;
            for (int i = 0; i < volumes.Length; i++)
            {
                partitionBlocks[i] = blocks;
                blocks += (volumes[i].Length + mapBlockSize - 1) / mapBlockSize;
            }

            var image = new byte[blocks * mapBlockSize];
            int offset = 0;
            image.WriteBigEndian(ref offset, Data.Models.ApplePartitionMap.Constants.DriverDescriptorSignature);
            image.WriteBigEndian(ref offset, (ushort)blockSize);
            image.WriteBigEndian(ref offset, (uint)(image.Length / blockSize));

            WritePartitionMapEntry(image, mapBlockSize, mapBlocks, 1, (uint)mapBlocks, "Apple", Data.Models.ApplePartitionMap.Constants.PartitionMapType);
            for (int i = 0; i < volumes.Length; i++)
            {
                Array.Copy(volumes[i], 0, image, partitionBlocks[i] * mapBlockSize, volumes[i].Length);
                uint blockCount = (uint)((volumes[i].Length + mapBlockSize - 1) / mapBlockSize);
                WritePartitionMapEntry(image, mapBlockSize * (i + 2), mapBlocks, (uint)partitionBlocks[i], blockCount, $"Volume {i + 1}", Data.Models.ApplePartitionMap.Constants.HFSType);
            }

            return image;
        }

        private static void WritePartitionMapEntry(byte[] image, int position, int mapBlocks, uint start, uint blockCount, string name, string type)
        {
            int offset = position;
            image.WriteBigEndian(ref offset, Data.Models.ApplePartitionMap.Constants.PartitionMapEntrySignature);
            offset += 2;
            image.WriteBigEndian(ref offset, (uint)mapBlocks);
            image.WriteBigEndian(ref offset, start);
            image.WriteBigEndian(ref offset, blockCount);
            WriteAscii(image, offset, name);
            WriteAscii(image, offset + 32, type);
        }

        /// <summary>
        /// Write a header node with the header record
        /// </summary>
        private static void WriteHeaderNode(byte[] volume, int nodeOffset, uint leafRecords, uint nodeCount, ushort maximumKeyLength)
        {
            int offset = nodeOffset;
            WriteNodeDescriptor(volume, ref offset, 0, NodeType.HEADER, 0, 3);
            volume.WriteBigEndian(ref offset, (ushort)1);
            volume.WriteBigEndian(ref offset, 1u);
            volume.WriteBigEndian(ref offset, leafRecords);
            volume.WriteBigEndian(ref offset, 1u);
            volume.WriteBigEndian(ref offset, nodeCount > 2 ? 2u : 1u);
            volume.WriteBigEndian(ref offset, (ushort)Constants.NodeSize);
            volume.WriteBigEndian(ref offset, maximumKeyLength);
            volume.WriteBigEndian(ref offset, nodeCount);
            volume.WriteBigEndian(ref offset, 1u);

            // The offsets of the header record, the reserved record, the map record and the free space
            ushort[] recordOffsets = [Constants.NodeDescriptorSize, 120, 248, 504];
            for (int i = 0; i < recordOffsets.Length; i++)
            {
                offset = nodeOffset + Constants.NodeSize - ((i + 1) * 2);
                volume.WriteBigEndian(ref offset, recordOffsets[i]);
            }
        }

        /// <summary>
        /// Write a leaf node with its records and the offsets of the records at the end
        /// </summary>
        private static void WriteLeafNode(byte[] volume, int nodeOffset, uint forwardLink, params byte[][] records)
        {
            int offset = nodeOffset;
            WriteNodeDescriptor(volume, ref offset, forwardLink, NodeType.LEAF, 1, (ushort)records.Length);

            int recordOffset = Constants.NodeDescriptorSize;
            for (int i = 0; i <= records.Length; i++)
            {
                int offsetPosition = nodeOffset + Constants.NodeSize - ((i + 1) * 2);
                volume.WriteBigEndian(ref offsetPosition, (ushort)recordOffset);
                if (i == records.Length)
                    break;

                Array.Copy(records[i], 0, volume, nodeOffset + recordOffset, records[i].Length);
                recordOffset += records[i].Length;
            }
        }

        private static void WriteNodeDescriptor(byte[] volume, ref int offset, uint forwardLink, NodeType type, byte height, ushort recordCount)
        {
            volume.WriteBigEndian(ref offset, forwardLink);
            volume.WriteBigEndian(ref offset, 0u);
            volume[offset++] = (byte)type;
            volume[offset++] = height;
            volume.WriteBigEndian(ref offset, recordCount);
            offset += 2;
        }

        /// <summary>
        /// Build a leaf record of the extents overflow file for a fork
        /// </summary>
        private static byte[] ExtentsRecord(uint fileId, ForkType forkType, ushort startBlock, params ushort[] extents)
        {
            var record = new byte[8 + (Constants.ExtentRecordLength * 4)];
            int offset = 0;
            record[offset++] = 7;
            record[offset++] = (byte)forkType;
            record.WriteBigEndian(ref offset, fileId);
            record.WriteBigEndian(ref offset, startBlock);
            WriteExtents(record, ref offset, extents);
            return record;
        }

        /// <summary>
        /// Build a leaf record of the catalog file, the record data starts at an even offset after the key
        /// </summary>
        private static byte[] CatalogRecord(uint parentId, string name, byte[] data)
        {
            int keyLength = 6 + name.Length;
            int dataOffset = (keyLength | 1) + 1;

            var record = new byte[dataOffset + data.Length];
            int offset = 0;
            record[offset++] = (byte)keyLength;
            offset++;
            record.WriteBigEndian(ref offset, parentId);
            WritePascal(record, offset, name);
            Array.Copy(data, 0, record, dataOffset, data.Length);
            return record;
        }

        private static byte[] DirectoryRecord(uint directoryId, ushort valence)
        {
            var data = new byte[70];
            data[0] = (byte)CatalogRecordType.DIRECTORY;
            int offset = 4;
            data.WriteBigEndian(ref offset, valence);
            data.WriteBigEndian(ref offset, directoryId);
            return data;
        }

        private static byte[] FileRecord(uint fileId, int dataLength, params ushort[] extents)
        {
            var data = new byte[102];
            data[0] = (byte)CatalogRecordType.FILE;
            WriteAscii(data, 4, "TEXTttxt");
            int offset = 20;
            data.WriteBigEndian(ref offset, fileId);
            offset += 2;
            data.WriteBigEndian(ref offset, (uint)dataLength);
            data.WriteBigEndian(ref offset, (uint)((dataLength + AllocationBlockSize - 1) / AllocationBlockSize * AllocationBlockSize));
            offset = 74;
            WriteExtents(data, ref offset, extents);
            return data;
        }

        /// <summary>
        /// Write 32 bytes of Finder information and extended Finder information to a catalog record
        /// </summary>
        /// <param name="record">Data of the catalog record</param>
        /// <param name="infoOffset">Offset of the Finder information in the record</param>
        /// <param name="extendedInfoOffset">Offset of the extended Finder information in the record</param>
        /// <param name="finderInfo">Finder information followed by the extended Finder information</param>
        private static void SetFinderInfo(byte[] record, int infoOffset, int extendedInfoOffset, byte[] finderInfo)
        {
            Array.Copy(finderInfo, 0, record, infoOffset, 16);
            Array.Copy(finderInfo, 16, record, extendedInfoOffset, 16);
        }

        /// <summary>
        /// Write the resource fork of a file record, its first extent record from pairs of start block and block count
        /// </summary>
        private static void SetResourceFork(byte[] record, int length, int blocks, params ushort[] extents)
        {
            int offset = 34;
            record.WriteBigEndian(ref offset, extents[0]);
            record.WriteBigEndian(ref offset, (uint)length);
            record.WriteBigEndian(ref offset, (uint)(blocks * AllocationBlockSize));
            offset = 86;
            WriteExtents(record, ref offset, extents);
        }

        private static byte[] ThreadRecord(CatalogRecordType type, uint parentId, string name)
        {
            var data = new byte[46];
            data[0] = (byte)type;
            int offset = 10;
            data.WriteBigEndian(ref offset, parentId);
            WritePascal(data, offset, name);
            return data;
        }

        /// <summary>
        /// Write an extent record of three extents from pairs of start block and block count
        /// </summary>
        private static void WriteExtents(byte[] data, ref int offset, params ushort[] extents)
        {
            for (int i = 0; i < Constants.ExtentRecordLength * 2; i++)
            {
                data.WriteBigEndian(ref offset, i < extents.Length ? extents[i] : (ushort)0);
            }
        }

        private static void WritePascal(byte[] data, int offset, string value)
        {
            data[offset] = (byte)value.Length;
            WriteAscii(data, offset + 1, value);
        }

        private static void WriteAscii(byte[] data, int offset, string value)
            => Encoding.ASCII.GetBytes(value).CopyTo(data, offset);

        /// <summary>
        /// Replace every occurrence of a placeholder with bytes of the same length
        /// </summary>
        public static void Replace(byte[] data, string placeholder, byte[] value)
        {
            byte[] pattern = Encoding.ASCII.GetBytes(placeholder);
            for (int index = data.AsSpan().IndexOf(pattern); index >= 0; index = data.AsSpan().IndexOf(pattern))
            {
                value.CopyTo(data, index);
            }
        }
    }
}
