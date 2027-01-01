using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Models.CDI;
using SabreTools.Data.Models.ISO9660;
using Xunit;
using static SabreTools.Serialization.Readers.Test.CDIImageBuilder;

namespace SabreTools.Serialization.Readers.Test
{
    public class CDITests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var deserializer = new CDI();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var deserializer = new CDI();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 65536)];
            int offset = 0;
            var deserializer = new CDI();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var deserializer = new CDI();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var deserializer = new CDI();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 65536)]);
            var deserializer = new CDI();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void Deserialize_Volume_ReadsEveryField()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("CMDS", 21)
                .Directory(RootBlock, [Record("CMDS", 21, BlockSize, FileAttributeFlags.DIRECTORY), Record("DATA.BIN", 22, 100)])
                .Directory(21, [Record("APP", 23, 200, FileAttributeFlags.WORLD_EXECUTE)])
                .Build();
            image[(17 * BlockSize) + 2047] = 0xAB;

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Equal(16 * BlockSize, volume.SystemArea.Length);
            Assert.Equal(3, volume.DiscLabel.Length);

            var descriptor = Assert.IsType<FileStructureVolumeDescriptor>(volume.DiscLabel[0]);
            Assert.Equal(VolumeDescriptorType.PRIMARY_VOLUME_DESCRIPTOR, descriptor.Type);
            Assert.Equal("CD-I ", Encoding.ASCII.GetString(descriptor.Identifier));
            Assert.Equal(1, descriptor.Version);
            Assert.Equal("CD-RTOS", GetText(descriptor.SystemIdentifier));
            Assert.Equal("TEST DISC", GetText(descriptor.VolumeIdentifier));
            Assert.Equal(25u, descriptor.VolumeSpaceSize);
            Assert.Equal(2, descriptor.NumberOfVolumes);
            Assert.Equal(1, descriptor.AlbumSetSequenceNumber);
            Assert.Equal(BlockSize, descriptor.LogicalBlockSize);
            Assert.Equal(22u, descriptor.PathTableSize);
            Assert.Equal((uint)PathTableBlock, descriptor.PathTableAddress);
            Assert.Equal("ALBUM", GetText(descriptor.AlbumIdentifier));
            Assert.Equal("PUBLISHER", GetText(descriptor.PublisherIdentifier));
            Assert.Equal("PREPARER", GetText(descriptor.DataPreparerIdentifier));
            Assert.Equal("CMDS/APP", GetText(descriptor.ApplicationIdentifier));
            Assert.Equal("COPYRIGHT", GetText(descriptor.CopyrightFileName));
            Assert.Equal("ABSTRACT", GetText(descriptor.AbstractFileName));
            Assert.Equal("BIBLIO", GetText(descriptor.BibliographicFileName));
            Assert.Equal("1994", Encoding.ASCII.GetString(descriptor.CreationDateTime.Year));
            Assert.Equal("99", Encoding.ASCII.GetString(descriptor.CreationDateTime.Centisecond));
            Assert.Equal("0000", Encoding.ASCII.GetString(descriptor.EffectiveDateTime.Year));
            Assert.Equal(1, descriptor.FileStructureVersion);
            Assert.Equal(653, descriptor.Reserved653Bytes.Length);

            var terminator = Assert.IsType<VolumeDescriptorSetTerminator>(volume.DiscLabel[1]);
            Assert.Equal(VolumeDescriptorType.VOLUME_DESCRIPTOR_SET_TERMINATOR, terminator.Type);
            Assert.Equal(0xAB, terminator.Reserved2041Bytes[2040]);

            var pathTable = Assert.Single(volume.PathTables);
            Assert.Equal(2, pathTable.Length);
            Assert.Equal(1, pathTable[0].DirectoryIdentifierLength);
            Assert.Equal((byte)0, pathTable[0].PaddingField);
            Assert.Equal("CMDS", Encoding.ASCII.GetString(pathTable[1].DirectoryIdentifier));
            Assert.Equal(21, pathTable[1].ExtentLocation);
            Assert.Equal(1, pathTable[1].ParentDirectoryNumber);
            Assert.Null(pathTable[1].PaddingField);

            Assert.Equal([RootBlock, 21u], volume.Directories.Keys);
            var root = Assert.Single(volume.Directories[RootBlock]);
            Assert.Equal(4, root.DirectoryRecords.Length);
            Assert.Equal(BlockSize, root.DirectoryRecords.Sum(r => r.RecordLength) + root.UnusedBytes.Length);

            var file = root.DirectoryRecords[3];
            Assert.Equal("DATA.BIN", Encoding.ASCII.GetString(file.FileName));
            Assert.Equal(52, file.RecordLength);
            Assert.Equal(22u, file.FileBlockAddress);
            Assert.Equal(100u, file.FileSize);
            Assert.Equal(94, file.CreationDateTime.YearsSince1990);
            Assert.Equal(45, file.CreationDateTime.Second);
            Assert.Equal((byte)0, file.PaddingByte);
            Assert.Equal(0x0102, file.OwnerGroupID);
            Assert.Equal(0x0304, file.OwnerUserID);
            Assert.Equal((FileAttributeFlags)0x0111, file.Attributes);
            Assert.Equal(5, file.FileNumber);
            Assert.Single(file.ReservedAfterFileNumber);

            var app = Assert.Single(volume.Directories[21]).DirectoryRecords[2];
            Assert.Null(app.PaddingByte);
            Assert.Equal((FileAttributeFlags)0x0511, app.Attributes);
        }

        [Fact]
        public void Deserialize_DirectoryOfTwoBlocks_ReadsBothBlocks()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("ONE.BIN", 23, 1)], 2 * BlockSize)
                .Directory(21, [Record("TWO.BIN", 24, 1)], 0)
                .Build();

            Assert.Equal(["ONE.BIN", "TWO.BIN"], GetFileNames(image, RootBlock));
        }

        [Fact]
        public void Deserialize_DirectoryPastItsLastBlock_StopsAtNextDirectory()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("SUB", 21)
                .Directory(RootBlock, [Record("ONE.BIN", 23, 1)], uint.MaxValue)
                .Directory(21, [Record("TWO.BIN", 24, 1)])
                .Build();

            Assert.Equal(["ONE.BIN"], GetFileNames(image, RootBlock));
            Assert.Equal(["TWO.BIN"], GetFileNames(image, 21));
        }

        [Fact]
        public void Deserialize_DirectoryWithoutPathTableEntry_IsRead()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("SUB", 21, BlockSize, FileAttributeFlags.DIRECTORY)])
                .Directory(21, [Record("DEEP", 22, BlockSize, FileAttributeFlags.DIRECTORY)])
                .Directory(22, [Record("DATA.BIN", 23, 1)])
                .Build();

            Assert.Equal(["DATA.BIN"], GetFileNames(image, 22));
        }

        [Fact]
        public void Deserialize_DirectoryOutsideOfImage_IsLeftOut()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("LOST", uint.MaxValue)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1), Record("GONE", 25, BlockSize, FileAttributeFlags.DIRECTORY)])
                .Build();

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Equal([RootBlock], volume.Directories.Keys);
        }

        [Fact]
        public void Deserialize_DamagedRecord_KeepsItsBytes()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1), Record("BAD.BIN", 24, 1)])
                .Build();

            // Record length too small for the name
            int offset = ((int)RootBlock * BlockSize) + 44 + 44 + 52;
            image[offset] = 44;

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            var block = Assert.Single(volume.Directories[RootBlock]);
            Assert.Equal(3, block.DirectoryRecords.Length);
            Assert.Equal(image[offset..((int)(RootBlock + 1) * BlockSize)], block.UnusedBytes);
        }

        [Theory]
        [InlineData(2)]
        [InlineData(7)]
        public void Deserialize_OtherRecordInDiscLabel_IsRead(byte recordType)
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Build(recordType);

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Equal(3, volume.DiscLabel.Length);
            Assert.Equal((VolumeDescriptorType)recordType, volume.DiscLabel[1].Type);
            Assert.Equal(recordType == 2 ? 2 : 1, volume.PathTables.Length);
            if (recordType == 2)
                Assert.IsType<FileStructureVolumeDescriptor>(volume.DiscLabel[1]);
            else
                Assert.Equal(image[((17 * BlockSize) + 7)..(18 * BlockSize)], Assert.IsType<GenericVolumeDescriptor>(volume.DiscLabel[1]).Data);
        }

        [Fact]
        public void Deserialize_PrototypeIdentifier_IsRead()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Build(identifier: "CD_I ");

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Equal(3, volume.DiscLabel.Length);
            Assert.All(volume.DiscLabel, record => Assert.Equal("CD_I ", Encoding.ASCII.GetString(record.Identifier)));
            Assert.Equal(3, Assert.Single(volume.Directories[RootBlock]).DirectoryRecords.Length);
        }

        [Fact]
        public void Deserialize_VolumeInsideOfStream_UsesItsOffset()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Build();

            var data = new MemoryStream([.. new byte[100], .. image]);
            data.Seek(100, SeekOrigin.Begin);
            var volume = new CDI().Deserialize(data);

            Assert.NotNull(volume);
            Assert.Single(volume.PathTables[0]);
            Assert.Equal([RootBlock], volume.Directories.Keys);
        }

        [Fact]
        public void Deserialize_BytesBehindPathTable_AreNotRead()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("SUB", 21)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Directory(21, [Record("DATA.BIN", 23, 1)])
                .Build();

            // Leave the second entry out of the size, or cut it off in its name
            foreach (byte size in new byte[] { 10, 21 })
            {
                image[(16 * BlockSize) + 139] = size;
                var volume = new CDI().Deserialize(image, 0);
                Assert.NotNull(volume);
                Assert.Single(volume.PathTables[0]);
            }
        }

        [Fact]
        public void Deserialize_PathTableWithDamagedSize_IsReadUpToLargestSize()
        {
            byte[] image = new CDIImageBuilder(1200)
                .PathTableEntry("\0", 1190)
                .Directory(1190, [])
                .Build();

            // Zeroes after the path table are read as records of 8 bytes
            image[(16 * BlockSize) + 136] = 0x01;
            Array.Clear(image, 20 * BlockSize, 1170 * BlockSize);

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Equal(294907, volume.PathTables[0].Length);
        }

        [Fact]
        public void Deserialize_PathTableUpToEndOfImage_ReadsItsEntries()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Build();

            // Move the path table to the last 2 blocks, filled with entries of the root directory, with a size past the end
            byte[] entry = image[(PathTableBlock * BlockSize)..((PathTableBlock * BlockSize) + 10)];
            byte[] table = [.. Enumerable.Range(0, 409).SelectMany(_ => entry), 1, 0, 0, 0, 0, 0];
            image[(16 * BlockSize) + 138] = 0xFF;
            image[(16 * BlockSize) + 151] = 25;

            var volume = new CDI().Deserialize([.. image, .. table], 0);

            Assert.NotNull(volume);
            Assert.Equal(409, volume.PathTables[0].Length);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void Deserialize_PathTableOutsideOfImage_IsEmpty(bool both)
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Build(2);
            image[(16 * BlockSize) + 148] = 0x01;
            if (both)
                image[(17 * BlockSize) + 148] = 0x01;

            var volume = new CDI().Deserialize(new Data.Extensions.CDROMExtensions.UserDataStream(new MemoryStream(ToRawSectors(image))));

            Assert.Equal(both, volume is null);
            if (volume is not null)
            {
                Assert.Empty(volume.PathTables[0]);
                Assert.Single(volume.PathTables[1]);
            }
        }

        [Fact]
        public void Deserialize_PathTableWithoutSize_IsEmpty()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Build(2);
            image[(16 * BlockSize) + 139] = 0;

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Empty(volume.PathTables[0]);
            Assert.Single(volume.PathTables[1]);
        }

        [Fact]
        public void Deserialize_DirectoryWithoutRecords_IsLeftOut()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("EMPTY", 21)
                .PathTableEntry("DATA", 22)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1)])
                .Directory(21, [], 0)
                .Directory(22, [Record("DATA.BIN", 23, 1)], 0)
                .Build();

            var volume = new CDI().Deserialize(image, 0);

            // The second directory does not start with the record of itself
            Assert.NotNull(volume);
            Assert.Equal([RootBlock], volume.Directories.Keys);
        }

        [Fact]
        public void Deserialize_VolumeWithoutDirectories_Null()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [], 0)
                .Build();

            Assert.Null(new CDI().Deserialize(image, 0));
        }

        [Fact]
        public void Deserialize_RecordWithoutName_EndsDirectoryBlock()
        {
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 23, 1), Record("", 24, 1)])
                .Build();

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            Assert.Equal(3, volume.Directories[RootBlock][0].DirectoryRecords.Length);
        }

        [Fact]
        public void Deserialize_RecordPastEndOfBlock_IsLeftOut()
        {
            // 2012 bytes in 39 records, the next one has 52 bytes
            byte[] image = new CDIImageBuilder(25)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [.. Enumerable.Repeat(Record("DATA.BIN", 23, 1), 38)])
                .Build();

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            var block = Assert.Single(volume.Directories[RootBlock]);
            Assert.Equal(39, block.DirectoryRecords.Length);
            Assert.Equal(36, block.UnusedBytes.Length);
        }

        [Fact]
        public void Deserialize_FullDirectoryAtEndOfImage_ReadsItsRecords()
        {
            // 28 bytes are left behind the last record, less than the header of a record
            byte[] image = new CDIImageBuilder((int)RootBlock + 1)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [.. Enumerable.Repeat(Record("A.BIN", 18, 1), 39), Record("SEVENTEEN_CHR.BIN", 18, 1)])
                .Build();

            var volume = new CDI().Deserialize(image, 0);

            Assert.NotNull(volume);
            var block = Assert.Single(volume.Directories[RootBlock]);
            Assert.Equal(42, block.DirectoryRecords.Length);
            Assert.Equal(28, block.UnusedBytes.Length);
        }

        [Fact]
        public void ParseDiscLabel_RecordBehindTerminator_IsLeftOut()
        {
            byte[] label = new CDIImageBuilder(25).Build(7)[(16 * BlockSize)..(19 * BlockSize)];

            Assert.Equal(3, CDI.ParseDiscLabel(new MemoryStream([.. label, .. label])).Length);
        }

        [Fact]
        public void Deserialize_DiscLabelUpToEndOfImage_ReadsItsRecords()
        {
            // The last record starts in front of the end, but does not fit
            byte[] label = new CDIImageBuilder(25).Build(7)[(17 * BlockSize)..(18 * BlockSize)];
            Assert.Equal(2, CDI.ParseDiscLabel(new MemoryStream([.. label, .. label, .. label[..100]])).Length);
        }

        private static List<string> GetFileNames(byte[] image, uint directory)
        {
            var volume = new CDI().Deserialize(image, 0);
            Assert.NotNull(volume);
            return [.. volume.Directories[directory]
                .SelectMany(b => b.DirectoryRecords)
                .Where(r => (r.Attributes & FileAttributeFlags.DIRECTORY) == 0)
                .Select(r => Encoding.ASCII.GetString(r.FileName))];
        }

        private static string GetText(byte[] value) => Encoding.ASCII.GetString(value).TrimEnd();
    }
}
