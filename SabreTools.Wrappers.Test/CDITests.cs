using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabreTools.Data.Models.CDI;
using SabreTools.Serialization.Readers.Test;
using Xunit;
using static SabreTools.Serialization.Readers.Test.CDIImageBuilder;

namespace SabreTools.Wrappers.Test
{
    public class CDITests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = CDI.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = CDI.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 65536)];
            int offset = 0;
            var actual = CDI.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = CDI.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = CDI.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 65536)]);
            var actual = CDI.Create(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void WrapperFactory_Extract_WritesFiles(bool raw)
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("CMDS", 21)
                .Directory(RootBlock, [Record("CMDS", 21, BlockSize, FileAttributeFlags.DIRECTORY), Record("DATA.BIN", 22, BlockSize + 100), Record("EMPTY", 30, 0)])
                .Directory(21, [Record("APP", 24, 3 * BlockSize)])
                .Build();

            var wrapper = raw
                ? WrapperFactory.CreateCDROMImageWrapper(new MemoryStream(ToRawSectors(image)))
                : WrapperFactory.CreateDiscImageWrapper(new MemoryStream(image));
            var cdi = Assert.IsAssignableFrom<CDI>(wrapper);
            Assert.Equal(raw, cdi is CDIDiscImage);

            var files = Extract(cdi, expected: true);
            Assert.Equal(["CMDS/", "CMDS/APP", "DATA.BIN", "EMPTY"], files.Keys);
            Assert.Equal(Blocks(image, 22, 2)[..(BlockSize + 100)], files["DATA.BIN"]);
            Assert.Equal(Blocks(image, 24, 3), files["CMDS/APP"]);
            Assert.Empty(files["EMPTY"]);
        }

        [Fact]
        public void Extract_Twice_WritesFilesTwice()
        {
            var cdi = CDI.Create(new MemoryStream(BuildWithFile(Record("DATA.BIN", 22, 10))));

            Assert.NotNull(cdi);
            Assert.Single(Extract(cdi, expected: true));
            Assert.Single(Extract(cdi, expected: true));
        }

        [Theory]
        [InlineData(22)]
        [InlineData(24)]
        public void Extract_FileWithForm2Sector_WritesCDXAFileOfRawSectors(int form2Sector)
        {
            byte[] raw = ToRawSectors(BuildWithFile(Record("VIDEO.RTF", 22, (2 * BlockSize) + 1)), form2Sector);

            var files = Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true);

            // Header of 3 sectors (7,056 bytes) with the owner, the attributes and the file number of the directory record
            byte[] header = Convert.FromHexString("52494646B41B000043445841666D7420100000000102030401115841050000000000000064617461901B0000");
            Assert.Equal([.. header, .. Sectors(raw, 22, 3)], files["VIDEO.RTF"]);
        }

        /// <summary>
        /// The size of the file is 6 sectors from sector 22 on
        /// </summary>
        [Theory]
        // The last sector is marked, the other mark is inside of the file
        [InlineData(30, new int[] { 23, 27 }, new int[0], 6, true)]
        // The size is too large, the last of two marks is the end
        [InlineData(30, new int[] { 23, 25 }, new int[0], 4, true)]
        [InlineData(30, new int[] { 22 }, new int[0], 1, true)]
        // No mark in the file, there is one before it and one after it
        [InlineData(30, new int[] { 21, 28 }, new int[0], 6, true)]
        // The image ends before the size does, only empty sectors follow the mark
        [InlineData(27, new int[] { 24 }, new int[] { 25, 26 }, 3, true)]
        // The image ends before the size does, a sector with data follows the mark
        [InlineData(27, new int[] { 24 }, new int[] { 26 }, 5, false)]
        public void Extract_FileWithForm2Sector_EndsAtLastEndOfFileMark(int blocks, int[] markedSectors, int[] emptySectors, int expectedSectors, bool expected)
        {
            byte[] raw = ToRawSectors(BuildWithFile(Record("VIDEO.RTF", 22, 6 * BlockSize), blocks), 22);
            Array.ForEach(emptySectors, s => raw[(s * SectorSize) + 18] = 0x20);
            Array.ForEach(markedSectors, s => raw[(s * SectorSize) + 18] |= 0x80);

            var files = Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected);

            Assert.Equal(Sectors(raw, 22, expectedSectors), files["VIDEO.RTF"][44..]);
            Assert.Equal(expectedSectors * SectorSize, BitConverter.ToInt32(files["VIDEO.RTF"], 40));
        }

        [Fact]
        public void Extract_FileWithForm2SectorAndDamagedLastSector_KeepsItsSize()
        {
            byte[] raw = ToRawSectors(BuildWithFile(Record("VIDEO.RTF", 22, 6 * BlockSize)), 22);
            raw[(24 * SectorSize) + 18] |= 0x80;
            raw.AsSpan(27 * SectorSize, SectorSize).Fill(0x55);

            Assert.Equal(Sectors(raw, 22, 6), Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true)["VIDEO.RTF"][44..]);
        }

        [Fact]
        public void Extract_InterleavedFileWithForm2Sector_EndsAtItsOwnEndOfFileMark()
        {
            var record = Record("VIDEO.RTF", 22, 4 * BlockSize);
            record.FileUnitSize = 1;
            record.InterleaveGapSize = 1;
            byte[] raw = ToRawSectors(BuildWithFile(record), 22);
            raw[(24 * SectorSize) + 18] |= 0x80;
            raw[(25 * SectorSize) + 18] |= 0x80;

            Assert.Equal([.. Sectors(raw, 22, 1), .. Sectors(raw, 24, 1)], Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true)["VIDEO.RTF"][44..]);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        public void WrapperFactory_ScrambledSectors_ExtractsSameFiles(int sectorsBeforeVolume)
        {
            byte[] image = new CDIImageBuilder(30)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 21, BlockSize + 100), Record("SONG.CDA", 26, BlockSize, FileAttributeFlags.CDDA), Record("VIDEO.RTF", 23, 2 * BlockSize)])
                .Build();
            byte[] raw = ToRawSectors([.. new byte[sectorsBeforeVolume * BlockSize], .. image], sectorsBeforeVolume + 24);
            byte[] scrambled = ToScrambledSectors(raw, 150 - sectorsBeforeVolume);

            // Audio samples are not scrambled
            byte[] audio = [.. Enumerable.Repeat<byte>(0xA5, SectorSize)];
            audio.CopyTo(scrambled, (sectorsBeforeVolume + 26) * SectorSize);

            var files = Extract(Assert.IsType<CDIDiscImage>(WrapperFactory.CreateCDROMImageWrapper(new MemoryStream(scrambled))), expected: true);

            Assert.Equal(Blocks(image, 21, 2)[..(BlockSize + 100)], files["DATA.BIN"]);
            Assert.Equal(audio, files["SONG.CDA"][44..]);

            // The sectors of a file are written descrambled
            byte[] video = files["VIDEO.RTF"][44..];
            Assert.Equal(Sectors(raw, sectorsBeforeVolume + 23, 1)[15..], video[15..SectorSize]);
            Assert.Equal(Sectors(raw, sectorsBeforeVolume + 24, 1)[15..], video[(SectorSize + 15)..]);
        }

        [Fact]
        public void Extract_FileBeforeForm2Sector_WritesUserData()
        {
            byte[] image = BuildWithFile(Record("DATA.BIN", 22, 2 * BlockSize));

            var files = Extract(CDIDiscImage.Create(new MemoryStream(ToRawSectors(image, 21, 24))), expected: true);

            Assert.Equal(Blocks(image, 22, 2), files["DATA.BIN"]);
        }

        [Fact]
        public void Extract_CDDAFile_WritesWaveFileOfRawSectors()
        {
            byte[] raw = ToRawSectors(BuildWithFile(Record("SONG.CDA", 22, 5 * BlockSize, FileAttributeFlags.CDDA)));

            // Audio has no subheader, so this is not an end of file mark
            raw[(24 * SectorSize) + 18] |= 0x80;

            var files = Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true);

            byte[] header = Convert.FromHexString("52494646142E000057415645666D7420100000000100020044AC000010B102000400100064617461F02D0000");
            Assert.Equal([.. header, .. Sectors(raw, 22, 5)], files["SONG.CDA"]);
        }

        [Fact]
        public void Extract_InterleavedFile_LeavesOutGaps()
        {
            var record = Record("DATA.BIN", 22, (3 * BlockSize) + 10);
            record.FileUnitSize = 2;
            record.InterleaveGapSize = 1;
            byte[] image = BuildWithFile(record);
            byte[] raw = ToRawSectors(image, 26);

            // The sector of the gap is a Form 2 sector, but not one of the file
            Assert.Equal([.. Blocks(image, 22, 2), .. Blocks(image, 25, 2)[..(BlockSize + 10)]], Extract(CDI.Create(new MemoryStream(image)), expected: true)["DATA.BIN"]);
            Assert.Equal([.. Sectors(raw, 22, 2), .. Sectors(raw, 25, 2)], Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true)["DATA.BIN"][44..]);
        }

        [Fact]
        public void Extract_FileWithExtendedAttributeRecord_StartsWithIt()
        {
            var record = Record("DATA.BIN", 22, BlockSize + 10);
            record.ExtendedAttributeRecordLength = 1;
            byte[] image = BuildWithFile(record);

            Assert.Equal(Blocks(image, 22, 2)[..(BlockSize + 10)], Extract(CDI.Create(new MemoryStream(image)), expected: true)["DATA.BIN"]);
        }

        [Fact]
        public void Extract_InterleavedFileWithExtendedAttributeRecord_StartsWithIt()
        {
            var record = Record("DATA.BIN", 21, 3 * BlockSize);
            record.ExtendedAttributeRecordLength = 1;
            record.FileUnitSize = 2;
            record.InterleaveGapSize = 1;
            byte[] image = BuildWithFile(record);

            Assert.Equal([.. Blocks(image, 21, 2), .. Blocks(image, 24, 1)], Extract(CDI.Create(new MemoryStream(image)), expected: true)["DATA.BIN"]);
        }

        [Fact]
        public void Extract_InterleavedFileWithoutFileUnitSize_IsReported()
        {
            var record = Record("DATA.BIN", 22, 10);
            record.InterleaveGapSize = 1;

            Assert.Empty(Extract(CDI.Create(new MemoryStream(BuildWithFile(record))), expected: false));
        }

        [Fact]
        public void Extract_LargeFile_WritesAllBlocks()
        {
            byte[] image = BuildWithFile(Record("DATA.BIN", 22, (2500 * BlockSize) - 1), 2600);

            Assert.Equal(Blocks(image, 22, 2500)[..^1], Extract(CDIDiscImage.Create(new MemoryStream(ToRawSectors(image))), expected: true)["DATA.BIN"]);
            byte[] raw = ToRawSectors(image, 2521);
            Assert.Equal(Sectors(raw, 22, 2500), Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true)["DATA.BIN"][44..]);
        }

        [Fact]
        public void Extract_FilesPastEndOfImage_ReportsThem()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock,
                [
                    Record("DATA.BIN", 26, BlockSize + 1),
                    Record("PART.CDA", 25, 3 * BlockSize, FileAttributeFlags.CDDA),
                    Record("GONE.CDA", 27, BlockSize, FileAttributeFlags.CDDA),
                    Record("LAST.BIN", 22, 10),
                ])
                .Build();
            byte[] raw = ToRawSectors(image);

            var files = Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: false);

            Assert.Equal(["LAST.BIN", "PART.CDA"], files.Keys);
            Assert.Equal(Sectors(raw, 25, 2), files["PART.CDA"][44..]);
            Assert.Equal(["LAST.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: false).Keys);
        }

        [Fact]
        public void Extract_DirectoryRecordedInItself_IsExtractedOnce()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("SUB", 21, BlockSize, FileAttributeFlags.DIRECTORY)])
                .Directory(21, [Record("LOOP", 21, BlockSize, FileAttributeFlags.DIRECTORY), Record("DATA.BIN", 22, 10)])
                .Build();

            Assert.Equal(["SUB/", "SUB/DATA.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: true).Keys);
        }

        [Fact]
        public void Extract_DirectoryOnlyInPathTable_IsExtracted()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("SUB", 21)
                .PathTableEntry("DEEP", 22, 2)
                .Directory(RootBlock, [Record("ONE.BIN", 24, 10)])
                .Directory(21, [Record("TWO.BIN", 24, 10)])
                .Directory(22, [Record("THREE.BIN", 24, 10)])
                .Build();

            Assert.Equal(["ONE.BIN", "SUB/", "SUB/DEEP/", "SUB/DEEP/THREE.BIN", "SUB/TWO.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: true).Keys);
        }

        [Fact]
        public void Extract_FirstPathTableIsEmpty_UsesNextPathTable()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 22, 10)])
                .Build(2);
            Array.Clear(image, (16 * BlockSize) + 136, 4);

            Assert.Equal(["DATA.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: true).Keys);
        }

        [Fact]
        public void Extract_ParentDirectoryNumberOver32767_IsUnsigned()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("SUB", 21)
                .Directory(RootBlock, [Record("ONE.BIN", 24, 10)])
                .Directory(21, [Record("TWO.BIN", 24, 10)])
                .Build();
            var cdi = CDI.Create(new MemoryStream(image));
            Assert.NotNull(cdi);

            // Directory 40,000 is the root directory, and the parent directory of the last one
            var root = cdi.PathTables[0][0];
            var sub = cdi.PathTables[0][1];
            sub.ParentDirectoryNumber = unchecked((short)40000);
            cdi.Model.PathTables = [[.. Enumerable.Repeat(root, 40000), sub]];

            Assert.Contains(Extract(cdi, expected: true).Keys, path => path.EndsWith("SUB/TWO.BIN", StringComparison.Ordinal));
        }

        [Theory]
        [InlineData(21, false)]
        [InlineData(20, true)]
        [InlineData(0, true)]
        public void Extract_PathTableEntryWithoutParent_IsReportedIfNotExtracted(uint block, bool expected)
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("SUB", block, 9)
                .Directory(RootBlock, [Record("ONE.BIN", 24, 10)])
                .Directory(21, [Record("TWO.BIN", 24, 10)])
                .Build();

            Assert.Equal(["ONE.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected).Keys);
        }

        [Theory]
        [InlineData(0x55)]
        [InlineData(0x00)]
        public void Extract_DirectoryWithDamagedBlock_IsReported(byte value)
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("ONE.BIN", 24, 10)], 2 * BlockSize)
                .Build();
            Array.Fill(image, value, 21 * BlockSize, BlockSize);

            Assert.Equal(["ONE.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: false).Keys);
        }

        [Fact]
        public void Extract_DirectoryWithDamagedRecord_IsReported()
        {
            byte[] image = BuildWithFile(Record("ONE.BIN", 24, 10));
            image[((int)RootBlock * BlockSize) + (2 * 44)] = 1;

            Assert.Empty(Extract(CDI.Create(new MemoryStream(image)), expected: false));
        }

        [Fact]
        public void Extract_DirectoryWithNameOfFile_DoesNotStopTheOthers()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("NAME", 22, 10), Record("NAME", 21, BlockSize, FileAttributeFlags.DIRECTORY), Record("LAST.BIN", 22, 10)])
                .Directory(21, [Record("DATA.BIN", 22, 10)])
                .Build();

            Assert.Equal(["LAST.BIN", "NAME"], Extract(CDI.Create(new MemoryStream(image)), expected: false).Keys);
        }

        [Fact]
        public void Extract_FileThatCannotBeRead_DoesNotStopTheOthers()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DAMAGED", 22, 10), Record("LAST.BIN", 23, 10)])
                .Build();

            Assert.Equal(Blocks(image, 23, 1)[..10], Extract(CDI.Create(new DamagedStream(image, 22 * BlockSize)), expected: false)["LAST.BIN"]);
        }

        [Fact]
        public void Extract_DirectoryOutsideOfImage_IsReported()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("GONE", 27, BlockSize, FileAttributeFlags.DIRECTORY), Record("DATA.BIN", 22, 10)])
                .Build();

            Assert.Equal(["DATA.BIN", "GONE/"], Extract(CDI.Create(new MemoryStream(image)), expected: false).Keys);
        }

        [Fact]
        public void Extract_FilesOfSameName_KeepsFirst()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("DATA.BIN", 22, 10), Record("DATA.BIN", 23, 10)])
                .Build();

            Assert.Equal(Blocks(image, 22, 1)[..10], Extract(CDI.Create(new MemoryStream(image)), expected: false)["DATA.BIN"]);
        }

        [Fact]
        public void Extract_NameWithPath_StaysInOutputDirectory()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .PathTableEntry("..", 21)
                .Directory(RootBlock, [Record("../UP.BIN", 22, 10)])
                .Directory(21, [Record("DATA.BIN", 22, 10)])
                .Build();

            Assert.Equal([".._UP.BIN", "__/", "__/DATA.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: true).Keys);
        }

        [Fact]
        public void Extract_VolumeInsideOfStream_UsesItsOffset()
        {
            byte[] image = BuildWithFile(Record("DATA.BIN", 22, 10));
            var data = new MemoryStream([.. new byte[100], .. image]);
            data.Seek(100, SeekOrigin.Begin);

            Assert.Equal(Blocks(image, 22, 1)[..10], Extract(CDI.Create(data), expected: true)["DATA.BIN"]);
        }

        [Fact]
        public void Extract_CDDAFilePastEndOfImage_ReturnsFalse()
        {
            byte[] raw = ToRawSectors(BuildWithFile(Record("SONG.CDA", 29, 2 * BlockSize, FileAttributeFlags.CDDA)));

            Assert.Equal(Sectors(raw, 29, 1), Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: false)["SONG.CDA"][44..]);
        }

        [Fact]
        public void Extract_EmptyCDDAFile_WritesEmptyFile()
        {
            byte[] raw = ToRawSectors(BuildWithFile(Record("SONG.CDA", 30, 0, FileAttributeFlags.CDDA)));

            Assert.Empty(Extract(CDIDiscImage.Create(new MemoryStream(raw)), expected: true)["SONG.CDA"]);
        }

        [Fact]
        public void Extract_FileWithNameOfDirectory_IsReported()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [Record("NAME", 21, BlockSize, FileAttributeFlags.DIRECTORY), Record("NAME", 22, 10), Record("DATA.BIN", 22, 10)])
                .Directory(21, [])
                .Build();

            Assert.Equal(["DATA.BIN", "NAME/"], Extract(CDI.Create(new MemoryStream(image)), expected: false).Keys);
        }

        [Fact]
        public void Extract_DamagedRecordsOfDirectoryAndParent_AreNotFollowed()
        {
            byte[] image = new CDIImageBuilder(27)
                .PathTableEntry("\0", RootBlock, 0)
                .Directory(RootBlock, [Record("SUB", 21, BlockSize, FileAttributeFlags.DIRECTORY)])
                .Directory(21, [Record("DATA.BIN", 22, 10)])
                .Build();

            // Both records of the subdirectory have an address outside of the image
            image[(21 * BlockSize) + 6] = 0x01;
            image[(21 * BlockSize) + 44 + 6] = 0x01;

            Assert.Equal(["SUB/", "SUB/DATA.BIN"], Extract(CDI.Create(new MemoryStream(image)), expected: true).Keys);
        }

        [Fact]
        public void Extract_VolumeWithoutPathTable_ExtractsNothing()
        {
            Assert.True(new CDI(new Volume(), new MemoryStream(new byte[1])).Extract(string.Empty, false));
        }

        /// <summary>
        /// Stream that cannot be read at one position
        /// </summary>
        private sealed class DamagedStream(byte[] data, long damagedPosition) : MemoryStream(data)
        {
            public override int Read(byte[] buffer, int offset, int count)
                => Position == damagedPosition ? throw new IOException() : base.Read(buffer, offset, count);
        }

        /// <summary>
        /// Build a volume with one file in the root directory
        /// </summary>
        private static byte[] BuildWithFile(DirectoryRecord record, int blocks = 30)
        {
            return new CDIImageBuilder(blocks)
                .PathTableEntry("\0", RootBlock)
                .Directory(RootBlock, [record])
                .Build();
        }

        private static byte[] Blocks(byte[] image, int block, int count) => image[(block * BlockSize)..((block + count) * BlockSize)];

        private static byte[] Sectors(byte[] raw, int sector, int count) => raw[(sector * SectorSize)..((sector + count) * SectorSize)];

        /// <summary>
        /// Extract a volume and read everything that was written
        /// </summary>
        /// <returns>Contents of the files by their path, directories end with a slash</returns>
        private static SortedDictionary<string, byte[]> Extract(CDI? cdi, bool expected)
        {
            Assert.NotNull(cdi);

            var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.Equal(expected, cdi.Extract(output, false));
                foreach (string path in Directory.GetFiles(output, "*", SearchOption.AllDirectories))
                {
                    files.Add(path[(output.Length + 1)..].Replace('\\', '/'), File.ReadAllBytes(path));
                }

                foreach (string path in Directory.GetDirectories(output, "*", SearchOption.AllDirectories))
                {
                    files.Add($"{path[(output.Length + 1)..].Replace('\\', '/')}/", []);
                }
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }

            return files;
        }
    }
}
