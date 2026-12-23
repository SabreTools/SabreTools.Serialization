using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Models.XDVDFS;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class XDVDFSTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = XDVDFS.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = XDVDFS.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = XDVDFS.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = XDVDFS.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = XDVDFS.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = XDVDFS.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyFile_Extract()
        {
            var wrapper = CreateWrapper(FileRecord("DATA.BIN", 40, 10), FileRecord("EMPTY.TXT", 41, 0));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(SectorData(40, 10), File.ReadAllBytes(Path.Combine(output, "DATA.BIN")));
                Assert.Empty(File.ReadAllBytes(Path.Combine(output, "EMPTY.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void EmptyFileBeforeFileAtSameSector_Extract()
        {
            var wrapper = CreateWrapper(FileRecord("A.TXT", 40, 0), FileRecord("B.BIN", 40, 10));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                Assert.True(wrapper.Extract(output, false));
                Assert.Empty(File.ReadAllBytes(Path.Combine(output, "A.TXT")));
                Assert.Equal(SectorData(40, 10), File.ReadAllBytes(Path.Combine(output, "B.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void EmptyFileAfterFileAtSameSector_Extract()
        {
            var wrapper = CreateWrapper(FileRecord("A.BIN", 40, 10), FileRecord("B.TXT", 40, 0));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(SectorData(40, 10), File.ReadAllBytes(Path.Combine(output, "A.BIN")));
                Assert.Empty(File.ReadAllBytes(Path.Combine(output, "B.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void EmptyDirectory_Extract()
        {
            // An empty directory has a size of 0 and no directory descriptor
            var wrapper = CreateWrapper(DirectoryEntry("EMPTY", 34, 0), FileRecord("Z.BIN", 40, 10));

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["EMPTY", "Z.BIN"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void DirectoryOfSizeZeroWithDescriptor_Extract()
        {
            // SUB is recorded with its size as SUB2, so its directory descriptor is known
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 34, 0), DirectoryEntry("SUB2", 34, 2048));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("A.TXT", 40, 0)] };

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["SUB", "SUB/A.TXT", "SUB2", "SUB2/A.TXT"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void FileBeyondEndOfImage_Extract()
        {
            var wrapper = CreateWrapper(FileRecord("A.BIN", 64, 10), FileRecord("Z.BIN", 40, 10));

            string output = Extract(wrapper, expected: false);
            Assert.Equal(["Z.BIN"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void EmptyFileBeyondEndOfImage_Extract()
        {
            var wrapper = CreateWrapper(FileRecord("A.TXT", 65, 0), FileRecord("Z.BIN", 40, 10));

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["A.TXT", "Z.BIN"], Entries(output));
            Directory.Delete(output, true);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(10, false)]
        public void EmptyFilename_Extract(uint size, bool expected)
        {
            var wrapper = CreateWrapper(FileRecord("", 41, size), FileRecord("Z.BIN", 40, 10));

            string output = Extract(wrapper, expected);
            Assert.Equal(["Z.BIN"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void FileBeyondEndOfImageInSubdirectory_Extract()
        {
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 34, 2048), FileRecord("Z.BIN", 40, 10));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("A.BIN", 64, 10), FileRecord("B.BIN", 41, 10)] };

            string output = Extract(wrapper, expected: false);
            Assert.Equal(["SUB", "SUB/B.BIN", "Z.BIN"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void DirectoryWithoutDescriptor_Extract()
        {
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 64, 2048), FileRecord("Z.BIN", 40, 10));

            string output = Extract(wrapper, expected: false);
            Assert.Equal(["SUB", "Z.BIN"], Entries(output));
            Directory.Delete(output, true);
        }

        [Theory]
        [InlineData(34)]
        [InlineData(RootDirectory)]
        public void DirectoryLoop_Extract(uint sector)
        {
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 34, 2048), FileRecord("Z.BIN", 40, 10));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("B.BIN", 41, 10), DirectoryEntry("LOOP", sector, 2048)] };

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["SUB", "SUB/B.BIN", "SUB/LOOP", "Z.BIN"], Entries(output));
            Assert.Equal(SectorData(41, 10), File.ReadAllBytes(Path.Combine(output, "SUB", "B.BIN")));
            Directory.Delete(output, true);
        }

        [Fact]
        public void DirectoryRecordedTwice_Extract()
        {
            // SUB and SUB2 are the same directory
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 34, 2048), DirectoryEntry("SUB2", 34, 2048));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("A.TXT", 40, 0), DirectoryEntry("INNER", 35, 2048)] };
            wrapper.DirectoryDescriptors[35] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("B.TXT", 40, 0)] };

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["SUB", "SUB/A.TXT", "SUB/INNER", "SUB/INNER/B.TXT", "SUB2", "SUB2/A.TXT", "SUB2/INNER", "SUB2/INNER/B.TXT"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void DirectoryRecordedTwiceWithUnreadableFile_ExtractDescriptor()
        {
            // SUB and SUB2 are the same directory, and B.BIN is after the end of the image if the volume starts at sector 1
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 34, 2048), DirectoryEntry("SUB2", 34, 2048));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("A.TXT", 40, 0), FileRecord("B.BIN", 63, 10)] };

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(output);
            Assert.False(wrapper.ExtractDescriptor(output, false, Constants.SectorSize, RootDirectory));
            Assert.Equal(["SUB", "SUB/A.TXT", "SUB2", "SUB2/A.TXT"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void DirectoriesRecordingEachOther_Extract()
        {
            // BGM and SFX are recorded in the root directory and in each other
            var wrapper = CreateWrapper(DirectoryEntry("BGM", 34, 2048), DirectoryEntry("SFX", 35, 2048));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [DirectoryEntry("SFX", 35, 2048), FileRecord("THEME.WMA", 40, 10)] };
            wrapper.DirectoryDescriptors[35] = new DirectoryDescriptor { DirectoryRecords = [DirectoryEntry("BGM", 34, 2048), FileRecord("JUMP.WMA", 41, 10)] };

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["BGM", "BGM/SFX", "BGM/SFX/BGM", "BGM/SFX/JUMP.WMA", "BGM/THEME.WMA", "SFX"], Entries(output));
            Directory.Delete(output, true);
        }

        [Fact]
        public void DirectoryLoopTwice_ExtractsTheSameEntries()
        {
            // BGM and MUSIC are the same directory, SFX records itself as LOOP
            var wrapper = CreateWrapper(DirectoryEntry("BGM", 34, 2048), DirectoryEntry("MUSIC", 34, 2048), DirectoryEntry("SFX", 35, 2048), DirectoryEntry("VIDEO", 36, 2048));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("A.TXT", 40, 0)] };
            wrapper.DirectoryDescriptors[35] = new DirectoryDescriptor { DirectoryRecords = [DirectoryEntry("LOOP", 35, 2048)] };
            wrapper.DirectoryDescriptors[36] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("B.TXT", 40, 0)] };

            for (int i = 0; i < 2; i++)
            {
                string output = Extract(wrapper, expected: true);
                Assert.Equal(["BGM", "BGM/A.TXT", "MUSIC", "MUSIC/A.TXT", "SFX", "SFX/LOOP", "VIDEO", "VIDEO/B.TXT"], Entries(output));
                Directory.Delete(output, true);
            }
        }

        [Fact]
        public void AfterException_ExtractsAllEntries()
        {
            var wrapper = CreateWrapper(DirectoryEntry("SUB", 34, 2048));
            wrapper.DirectoryDescriptors[34] = new DirectoryDescriptor { DirectoryRecords = [FileRecord("A.TXT", 40, 0)] };

            // SUB cannot be created, as there is a file of the same name
            string blocked = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(blocked);
            File.WriteAllText(Path.Combine(blocked, "SUB"), string.Empty);
            Assert.Throws<IOException>(() => wrapper.Extract(blocked, false));
            Directory.Delete(blocked, true);

            string output = Extract(wrapper, expected: true);
            Assert.Equal(["SUB", "SUB/A.TXT"], Entries(output));
            Directory.Delete(output, true);
        }

        #region Helpers

        /// <summary>
        /// Extract a wrapper into a new directory
        /// </summary>
        private static string Extract(XDVDFS wrapper, bool expected)
        {
            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(output);
            Assert.Equal(expected, wrapper.Extract(output, false));
            return output;
        }

        /// <summary>
        /// Paths of all extracted files and directories, relative to the output directory and sorted
        /// </summary>
        private static string[] Entries(string output)
            => ISO9660ModelBuilder.Entries(output);

        /// <summary>
        /// Sector of the root directory
        /// </summary>
        private const uint RootDirectory = 33;

        /// <summary>
        /// Create a wrapper for a volume with the given root directory records, whose sectors are filled with the low byte of their sector number
        /// </summary>
        private static XDVDFS CreateWrapper(params DirectoryRecord[] records)
        {
            byte[] data = new byte[64 * Constants.SectorSize];
            for (int sector = 0; sector < 64; sector++)
            {
                data.AsSpan(sector * Constants.SectorSize, Constants.SectorSize).Fill((byte)sector);
            }

            var volume = new Volume
            {
                VolumeDescriptor = new VolumeDescriptor { RootOffset = RootDirectory },
                DirectoryDescriptors = new Dictionary<uint, DirectoryDescriptor>
                {
                    [RootDirectory] = new DirectoryDescriptor { DirectoryRecords = records },
                },
            };

            return new XDVDFS(volume, data);
        }

        /// <summary>
        /// Directory record of a file with no other attributes
        /// </summary>
        internal static DirectoryRecord FileRecord(string name, uint sector, uint size)
        {
            byte[] filename = Encoding.ASCII.GetBytes(name);
            return new DirectoryRecord
            {
                ExtentOffset = sector,
                ExtentSize = size,
                FileFlags = FileFlags.NORMAL,
                FilenameLength = (byte)filename.Length,
                Filename = filename,
            };
        }

        /// <summary>
        /// Directory record of a subdirectory
        /// </summary>
        private static DirectoryRecord DirectoryEntry(string name, uint sector, uint size)
        {
            var record = FileRecord(name, sector, size);
            record.FileFlags = FileFlags.DIRECTORY;
            return record;
        }

        /// <summary>
        /// Data of a file recorded at the given sector
        /// </summary>
        private static byte[] SectorData(int sector, int size)
            => [.. Enumerable.Repeat((byte)sector, size)];

        #endregion
    }
}
