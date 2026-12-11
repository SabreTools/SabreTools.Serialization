using System;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.ApplePartitionMap;
using SabreTools.Numerics.Extensions;
using Xunit;

namespace SabreTools.Serialization.Readers.Test
{
    public class ApplePartitionMapTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var deserializer = new ApplePartitionMap();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var deserializer = new ApplePartitionMap();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 2048)];
            int offset = 0;
            var deserializer = new ApplePartitionMap();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var deserializer = new ApplePartitionMap();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var deserializer = new ApplePartitionMap();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 2048)]);
            var deserializer = new ApplePartitionMap();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData(512, 512)]
        [InlineData(2048, 512)]
        [InlineData(2048, 2048)]
        public void PartitionMap_AllEntriesRead(int blockSize, int mapBlockSize)
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(blockSize, mapBlockSize, HFSImageBuilder.Build(), HFSImageBuilder.Build());

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(blockSize, partitionMap.DriverDescriptorRecord.BlockSize);
            Assert.Equal(mapBlockSize - 512, partitionMap.DriverDescriptorRecord.BlockPadding.Length);
            Assert.Equal(new[] { Constants.PartitionMapType, Constants.HFSType, Constants.HFSType }, partitionMap.Entries.Select(e => e.GetPartitionType()));
            Assert.Equal(new[] { "Apple", "Volume 1", "Volume 2" }, partitionMap.Entries.Select(e => e.GetPartitionName()));
        }

        [Fact]
        public void PartitionMapAfterStreamPosition_Read()
        {
            // The partition map starts 512 bytes into the stream
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            var data = new byte[512 + image.Length];
            image.CopyTo(data, 512);
            var stream = new MemoryStream(data);
            stream.Position = 512;

            var partitionMap = new ApplePartitionMap().Deserialize(stream);

            Assert.NotNull(partitionMap);
            Assert.Equal(2, partitionMap.Entries.Length);
        }

        [Fact]
        public void EntriesBeyondMapBlockCount_NotRead()
        {
            // The first entry gives a partition map of one block
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            int offset = 512 + 4;
            image.WriteBigEndian(ref offset, 1u);

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Single(partitionMap.Entries);
        }

        [Fact]
        public void EntryWithoutSignature_Stops()
        {
            // The partition map has three blocks, the second one has no signature
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build(), HFSImageBuilder.Build());
            image[1024] = 0;

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Single(partitionMap.Entries);
        }

        [Fact]
        public void NoEntries_Null()
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            image[512] = 0;

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.Null(partitionMap);
        }

        [Fact]
        public void PartitionMapCutOff_EntriesRead()
        {
            // The data ends after the second of three entries
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build(), HFSImageBuilder.Build())[..(3 * 512)];

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(2, partitionMap.Entries.Length);
        }

        [Fact]
        public void DriverCountBeyondBlock_DriverDescriptorsInBlockRead()
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            int offset = 16;
            image.WriteBigEndian(ref offset, ushort.MaxValue);

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(ushort.MaxValue, partitionMap.DriverDescriptorRecord.DriverCount);
            Assert.Equal(Constants.MaximumDriverDescriptors, partitionMap.DriverDescriptorRecord.DriverDescriptors.Length);
            Assert.Equal(2, partitionMap.Entries.Length);
        }

        [Fact]
        public void DriverDescriptorWithoutSignature_Read()
        {
            // The signature "ER" of the Driver Descriptor Record is missing, the entries are in 512-byte blocks
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            image[0] = 0;
            image[1] = 0;

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Empty(partitionMap.DriverDescriptorRecord.BlockPadding);
            Assert.Equal(2, partitionMap.Entries.Length);
        }

        [Fact]
        public void NoDriverDescriptorRecord_MapOf2048ByteBlocksRead()
        {
            // Block 0 is empty, the entries are in 2048-byte blocks as on a disc
            byte[] image = HFSImageBuilder.BuildPartitioned(2048, 2048, HFSImageBuilder.Build());
            image.AsSpan(0, 512).Clear();

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(1536, partitionMap.DriverDescriptorRecord.BlockPadding.Length);
            Assert.Equal(2, partitionMap.Entries.Length);
        }

        [Fact]
        public void NoDriverDescriptorRecordNoMapEntry_Null()
        {
            // Block 0 is empty and the first entry is no entry of the partition map itself
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            image.AsSpan(0, 512).Clear();
            WriteType(image, 512, "Apple_Free");

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.Null(partitionMap);
        }

        [Theory]
        [InlineData(512, 512)]
        [InlineData(2048, 512)]
        [InlineData(2048, 2048)]
        public void BlockPadding_Read(int blockSize, int mapBlockSize)
        {
            // The rest of each of the blocks 0 to 3 after its first 512 bytes is filled with a value of its own
            byte[] image = HFSImageBuilder.BuildPartitioned(blockSize, mapBlockSize, HFSImageBuilder.Build(), HFSImageBuilder.Build());
            for (int block = 0; block < 4; block++)
            {
                image.AsSpan((block * mapBlockSize) + 512, mapBlockSize - 512).Fill((byte)(0x10 + block));
            }

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(image[512..mapBlockSize], partitionMap.DriverDescriptorRecord.BlockPadding);
            Assert.Equal(3, partitionMap.Entries.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.Equal(image[(((i + 1) * mapBlockSize) + 512)..((i + 2) * mapBlockSize)], partitionMap.Entries[i].BlockPadding);
            }
        }

        [Fact]
        public void Padding_Read()
        {
            // The first 512 bytes of the blocks 0 to 3 are filled after their fields with a value of their own
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build(), HFSImageBuilder.Build());
            image.AsSpan(18, 512 - 18).Fill(0x20);
            for (int block = 1; block < 4; block++)
            {
                image.AsSpan((block * 512) + 136, 512 - 136).Fill((byte)(0x20 + block));
            }

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(image[18..512], partitionMap.DriverDescriptorRecord.Padding);
            Assert.Equal(3, partitionMap.Entries.Length);
            for (int i = 0; i < 3; i++)
            {
                Assert.Equal(image[(((i + 1) * 512) + 136)..((i + 2) * 512)], partitionMap.Entries[i].Padding);
            }
        }

        [Fact]
        public void BlockPaddingCutOff_ReadToEndOfData()
        {
            // The data ends 100 bytes into the rest of the second block of 2048 bytes with an entry
            byte[] image = HFSImageBuilder.BuildPartitioned(2048, 2048, HFSImageBuilder.Build())[..((2 * 2048) + 512 + 100)];

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(2, partitionMap.Entries.Length);
            Assert.Equal(1536, partitionMap.Entries[0].BlockPadding.Length);
            Assert.Equal(100, partitionMap.Entries[1].BlockPadding.Length);
        }

        [Fact]
        public void BlockZeroCutOff_Null()
        {
            // The data ends in the rest of block 0 of 2048 bytes, before the first entry
            byte[] image = HFSImageBuilder.BuildPartitioned(2048, 2048, HFSImageBuilder.Build())[..(2 * 512)];

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.Null(partitionMap);
        }

        [Fact]
        public void BlockSizeBelow512_Read512ByteBlocks()
        {
            // The block size of the Driver Descriptor Record is 4
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build());
            int offset = 2;
            image.WriteBigEndian(ref offset, (ushort)4);

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Empty(partitionMap.DriverDescriptorRecord.BlockPadding);
            Assert.Equal(4, partitionMap.DriverDescriptorRecord.BlockSize);
            Assert.Equal(2, partitionMap.Entries.Length);
        }

        [Fact]
        public void BlockSizeBelow512_EntriesNotOverlapping()
        {
            // Every 4 bytes are a partition map entry signature, the first 4 bytes are a Driver Descriptor Record with a block size of 4
            byte[] image = new byte[4096];
            for (int i = 0; i < image.Length; i += 4)
            {
                image[i] = 0x50;
                image[i + 1] = 0x4D;
            }

            image[0] = 0x45;
            image[1] = 0x52;
            image[2] = 0x00;
            image[3] = 0x04;

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Empty(partitionMap.DriverDescriptorRecord.BlockPadding);
            Assert.Equal(7, partitionMap.Entries.Length);
        }

        [Fact]
        public void MapEntryAfterFirstEntry_CountOfMapEntryUsed()
        {
            // The first entry is a driver that gives 2 entries, the second one is the entry of the partition map itself and gives 3
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build(), HFSImageBuilder.Build());
            WriteType(image, 512, "Apple_Driver43");
            int offset = 512 + 4;
            image.WriteBigEndian(ref offset, 2u);
            WriteType(image, 1024, Constants.PartitionMapType);

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(3, partitionMap.Entries.Length);
        }

        [Fact]
        public void MapEntryWithLowerCount_CountOfFirstEntryUsed()
        {
            // The first entry is a driver that gives 5 entries, the second one is the entry of the partition map itself and gives 3
            byte[] volume = HFSImageBuilder.Build();
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, volume, volume, volume, volume);
            WriteType(image, 512, "Apple_Driver43");
            WriteType(image, 1024, Constants.PartitionMapType);
            int offset = 1024 + 4;
            image.WriteBigEndian(ref offset, 3u);

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(5, partitionMap.Entries.Length);
        }

        [Fact]
        public void NoMapEntry_CountOfFirstEntryUsed()
        {
            // The first entry is a driver that gives 3 entries, there is no entry of the partition map itself
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build(), HFSImageBuilder.Build());
            WriteType(image, 512, "Apple_Driver43");

            var partitionMap = new ApplePartitionMap().Deserialize(new MemoryStream(image));

            Assert.NotNull(partitionMap);
            Assert.Equal(3, partitionMap.Entries.Length);
        }

        /// <summary>
        /// Write the partition type of the partition map entry at a position
        /// </summary>
        private static void WriteType(byte[] image, int position, string type)
        {
            image.AsSpan(position + 48, 32).Clear();
            Encoding.ASCII.GetBytes(type).CopyTo(image, position + 48);
        }
    }
}
