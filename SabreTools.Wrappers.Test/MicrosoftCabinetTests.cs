using System;
using System.IO;
using System.Linq;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class MicrosoftCabinetTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = MicrosoftCabinet.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = MicrosoftCabinet.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = MicrosoftCabinet.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = MicrosoftCabinet.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = MicrosoftCabinet.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = MicrosoftCabinet.Create(data);
            Assert.Null(actual);
        }

        #region Extract

        [Fact]
        public void Extract_LastBlockEndsTwoFiles()
        {
            // One MS-ZIP block that holds both files
            string path = Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "mszip.cab");
            var cabinet = MicrosoftCabinet.Create(File.ReadAllBytes(path), 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            bool actual = cabinet.Extract(outputDirectory, includeDebug: true);

            Assert.True(actual);
            Assert.Equal("Hello, ", File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            Assert.Equal("World!", File.ReadAllText(Path.Combine(outputDirectory, "b.txt")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData("single.cab", null, true)]
        [InlineData("part1.cab", null, true)]
        [InlineData("part2.cab", null, false)] // Only the first cabinet of a set is extracted
        [InlineData("part1.cab", "part2.cab", false)]
        [InlineData("part1.cab", "part3.cab", false)]
        [InlineData("part2.cab", "part1.cab", false)]
        [InlineData("part3.cab", "part2.cab", false)]
        public void Extract_CabinetSet(string filename, string? missingPart, bool expected)
        {
            // Copy of the test cabinets without the missing part
            string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(directory);
            foreach (string file in Directory.GetFiles(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet")))
            {
                if (Path.GetFileName(file) != missingPart)
                    File.Copy(file, Path.Combine(directory, Path.GetFileName(file)));
            }

            try
            {
                using var stream = File.Open(Path.Combine(directory, filename), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var cabinet = MicrosoftCabinet.Create(stream);
                Assert.NotNull(cabinet);

                bool actual = cabinet.Extract(Path.Combine(directory, "output"), includeDebug: false);
                Assert.Equal(expected, actual);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Theory]
        [InlineData(0x78, true)]
        [InlineData(0x77, false)] // Last block ends past the end of the cabinet
        public void Extract_FileInThreeCabinets(int length, bool expected)
        {
            string testData = Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet");
            string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(directory);

            // The block continues in the next cabinet, "a.txt" is 18 bytes long
            byte[] part1 = File.ReadAllBytes(Path.Combine(testData, "part1.cab"));
            part1[0x3C] = 0x12;
            part1[0x44] = 0xFE;
            part1[0x45] = 0xFF;
            part1[0x58] = 0x00;
            File.WriteAllBytes(Path.Combine(directory, "part1.cab"), part1);

            // The end of the first block, and a second block that continues in the next cabinet
            byte[] part2 = File.ReadAllBytes(Path.Combine(testData, "part2.cab"));
            part2[0x48] = 0x02;
            part2[0x54] = 0xFF;
            part2[0x55] = 0xFF;
            part2[0x68] = 0x0A;
            part2 = [.. part2, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, (byte)'-'];
            File.WriteAllBytes(Path.Combine(directory, "part2.cab"), [.. part2.Take(length)]);

            // The end of the second block
            byte[] part3 = File.ReadAllBytes(Path.Combine(testData, "part3.cab"));
            part3[0x44] = 0xFD;
            part3[0x45] = 0xFF;
            part3[0x58] = 0x08;
            File.WriteAllBytes(Path.Combine(directory, "part3.cab"), part3);

            try
            {
                using var stream = File.Open(Path.Combine(directory, "part1.cab"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var cabinet = MicrosoftCabinet.Create(stream);
                Assert.NotNull(cabinet);

                string outputDirectory = Path.Combine(directory, "output");
                bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

                Assert.Equal(expected, actual);
                Assert.Equal(expected ? "alphabravo-charlie" : "alphabravo", File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void Extract_SetInsideAnotherFile()
        {
            string testData = Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet");
            string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(directory);

            // The first cabinet is not at the start of the file, "a.txt" is 12 bytes long and continues in the next cabinet
            byte[] part1 = File.ReadAllBytes(Path.Combine(testData, "part1.cab"));
            part1[0x3C] = 0x0C;
            part1[0x44] = 0xFE;
            part1[0x45] = 0xFF;
            part1[0x58] = 0x00;
            File.WriteAllBytes(Path.Combine(directory, "setup.bin"), [.. new byte[0x10], .. part1]);

            // The last cabinet only has the end of the file
            byte[] part2 = File.ReadAllBytes(Path.Combine(testData, "part3.cab"));
            part2[0x44] = 0xFD;
            part2[0x45] = 0xFF;
            part2[0x58] = 0x0C;
            File.WriteAllBytes(Path.Combine(directory, "part2.cab"), part2);

            try
            {
                using var stream = File.Open(Path.Combine(directory, "setup.bin"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                stream.Position = 0x10;
                var cabinet = MicrosoftCabinet.Create(stream);
                Assert.NotNull(cabinet);

                string outputDirectory = Path.Combine(directory, "output");
                bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

                Assert.True(actual);
                Assert.Equal("alphacharlie", File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void Extract_FolderWithoutFiles()
        {
            // "single.cab" with an empty folder before the folder of the file
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "single.cab"));
            data[0x10] = 0x34;
            data[0x1A] = 0x02;
            data[0x24] = 0x4A;
            data[0x34] = 0x01;
            byte[] emptyFolder = [0x4A, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00];
            var cabinet = MicrosoftCabinet.Create([.. data.Take(0x24), .. emptyFolder, .. data.Skip(0x24)], 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.True(actual);
            Assert.Equal("alpha", File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyFile()
        {
            // The offset of the empty file "a.txt" does not matter, "b.txt" has all the data
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "mszip.cab"));
            data[0x2C] = 0x00;
            data[0x30] = 0x05;
            data[0x42] = 0x0D;
            data[0x46] = 0x00;
            var cabinet = MicrosoftCabinet.Create(data, 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.True(actual);
            Assert.Empty(File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            Assert.Equal("Hello, World!", File.ReadAllText(Path.Combine(outputDirectory, "b.txt")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileLargerThanData_False()
        {
            // Two uncompressed blocks, "a.txt" has the data of the first one, "b.txt" is 2 GiB large and starts with the second one
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "mszip.cab"));
            data[0x28] = 0x02;
            data[0x2A] = 0x00;
            data[0x2C] = 0x11;
            data[0x42] = 0x00;
            data[0x45] = 0x80;
            data[0x46] = 0x11;
            data[0x5E] = 0x11;
            var cabinet = MicrosoftCabinet.Create([.. data, .. data.Skip(0x58)], 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.False(actual);
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_InvalidBlockBeforeValidBlock_False()
        {
            // The first block cannot be decompressed, the second one has enough data for both files
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "mszip.cab"));
            byte[] block = [.. data.Skip(0x58)];
            data[0x28] = 0x02;
            data[0x62] = 0xFF;
            var cabinet = MicrosoftCabinet.Create([.. data, .. block], 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.False(actual);
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileCannotBeCreated_False()
        {
            string path = Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "single.cab");
            var cabinet = MicrosoftCabinet.Create(File.ReadAllBytes(path), 0);
            Assert.NotNull(cabinet);

            // A directory with the name of the file
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(Path.Combine(outputDirectory, "a.txt"));
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.False(actual);
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileCannotBeWritten_OtherFolders()
        {
            // Writing to "/dev/full" always fails
            if (!OperatingSystem.IsLinux())
                return;

            // "single.cab" with a second folder that has the file "b.txt"
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "single.cab"));
            data[0x10] = 0x34;
            data[0x1A] = 0x02;
            data[0x1C] = 0x02;
            data[0x24] = 0x60;
            byte[] folder = [0x6D, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00];
            byte[] file = [.. data.Skip(0x2C).Take(0x16)];
            byte[] block = [.. data.Skip(0x42)];
            byte[] secondFile = [.. file];
            secondFile[0x08] = 0x01;
            secondFile[0x10] = (byte)'b';
            var cabinet = MicrosoftCabinet.Create([.. data.Take(0x2C), .. folder, .. file, .. secondFile, .. block, .. block], 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);
            File.CreateSymbolicLink(Path.Combine(outputDirectory, "a.txt"), "/dev/full");
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.False(actual);
            Assert.Equal("alpha", File.ReadAllText(Path.Combine(outputDirectory, "b.txt")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData(0x2A, 0x02, 0x71)] // Quantum compression
        [InlineData(0x2A, 0x03, 0x71)] // LZX compression
        [InlineData(0x46, 0x06, 0x71)] // Second file does not start at the end of the first one
        [InlineData(0x4A, 0x05, 0x71)] // Folder of the second file does not exist
        [InlineData(0x58, 0x01, 0x71)] // Wrong checksum
        [InlineData(0x62, 0xFF, 0x71)] // Block cannot be decompressed
        [InlineData(0x5C, 0x00, 0x71)] // Block has no compressed data
        [InlineData(0x5F, 0x81, 0x71)] // Block is shorter than its size
        [InlineData(0x00, 0x4D, 0x68)] // Block ends past the end of the cabinet
        [InlineData(0x00, 0x4D, 0x5A)] // Block header ends past the end of the cabinet
        public void Extract_InvalidFolder_False(int offset, byte value, int length)
        {
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "mszip.cab"));
            data[offset] = value;
            var cabinet = MicrosoftCabinet.Create([.. data.Take(length)], 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.False(actual);

            // Opening a file exclusively fails while another handle to it is still open
            foreach (string file in Directory.GetFiles(outputDirectory))
            {
                using var exclusive = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None);
                Assert.True(exclusive.CanRead);
            }

            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData(1, 0x00010060u)]
        [InlineData(2, 0x00026160u)]
        [InlineData(3, 0x00626260u)]
        [InlineData(4, 0x64676265u)]
        [InlineData(300, 0x7F517D47u)]
        public void Extract_Checksum(ushort size, uint checksum)
        {
            // "single.cab" with a file of the given size and the checksum of the block
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "single.cab"));
            string content = new([.. Enumerable.Range(0, size).Select(i => (char)('a' + (i % 26)))]);
            data[0x2C] = data[0x46] = data[0x48] = (byte)size;
            data[0x2D] = data[0x47] = data[0x49] = (byte)(size >> 8);
            for (int i = 0; i < 4; i++)
            {
                data[0x42 + i] = (byte)(checksum >> (8 * i));
            }

            var cabinet = MicrosoftCabinet.Create([.. data.Take(0x4A), .. content.Select(c => (byte)c)], 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.True(actual);
            Assert.Equal(content, File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_ChecksumOfCompressedData()
        {
            // The compressed size is 17 bytes and the uncompressed size is 13 bytes
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "mszip.cab"));
            byte[] checksum = [0x04, 0xC3, 0xA9, 0xB4];
            Array.Copy(checksum, 0, data, 0x58, checksum.Length);
            var cabinet = MicrosoftCabinet.Create(data, 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.True(actual);
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileNotContinued_False()
        {
            string testData = Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet");
            string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(directory);

            // "a.txt" continues in the next cabinet, but the next cabinet does not list it
            byte[] part1 = File.ReadAllBytes(Path.Combine(testData, "part1.cab"));
            part1[0x3C] = 0x0C;
            part1[0x44] = 0xFE;
            part1[0x45] = 0xFF;
            part1[0x58] = 0x00;
            File.WriteAllBytes(Path.Combine(directory, "part1.cab"), part1);

            File.Copy(Path.Combine(testData, "part3.cab"), Path.Combine(directory, "part2.cab"));

            try
            {
                using var stream = File.Open(Path.Combine(directory, "part1.cab"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                var cabinet = MicrosoftCabinet.Create(stream);
                Assert.NotNull(cabinet);

                bool actual = cabinet.Extract(Path.Combine(directory, "output"), includeDebug: false);
                Assert.False(actual);
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        [Fact]
        public void Extract_ChecksumWithReservedData()
        {
            // "single.cab" with 3 reserved bytes in the data block, they are part of the checksum
            byte[] data = File.ReadAllBytes(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet", "single.cab"));
            data[0x10] = 0x30;
            data[0x1E] = 0x04;
            data[0x24] = 0x46;
            byte[] reservedSizes = [0x00, 0x00, 0x00, 0x03];
            byte[] checksum = [0x06, 0x6E, 0x74, 0x68];
            byte[] reservedData = [0x01, 0x02, 0x03];
            data = [.. data.Take(0x24), .. reservedSizes, .. data.Skip(0x24).Take(0x1E), .. checksum, .. data.Skip(0x46).Take(4), .. reservedData, .. data.Skip(0x4A)];
            var cabinet = MicrosoftCabinet.Create(data, 0);
            Assert.NotNull(cabinet);

            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            bool actual = cabinet.Extract(outputDirectory, includeDebug: false);

            Assert.True(actual);
            Assert.Equal("alpha", File.ReadAllText(Path.Combine(outputDirectory, "a.txt")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData("single.cab", null)]
        [InlineData("part1.cab", null)]
        [InlineData("part2.cab", null)]
        [InlineData("part1.cab", "part2.cab")]
        public void Extract_FilesNotKeptOpen(string filename, string? invalidPart)
        {
            // Copy of the test cabinets, so they can be checked and deleted afterwards
            string directory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string outputDirectory = Path.Combine(directory, "output");
            Directory.CreateDirectory(directory);
            foreach (string file in Directory.GetFiles(Path.Combine(Environment.CurrentDirectory, "TestData", "MicrosoftCabinet")))
            {
                File.Copy(file, Path.Combine(directory, Path.GetFileName(file)));
            }

            if (invalidPart is not null)
                File.WriteAllBytes(Path.Combine(directory, invalidPart), [.. Enumerable.Repeat<byte>(0xFF, 1024)]);

            try
            {
                using (var stream = File.Open(Path.Combine(directory, filename), FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    var cabinet = MicrosoftCabinet.Create(stream);
                    Assert.NotNull(cabinet);
                    cabinet.Extract(outputDirectory, includeDebug: false);
                }

                // Opening a file exclusively fails while another handle to it is still open
                foreach (string file in Directory.GetFiles(directory))
                {
                    using var exclusive = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.None);
                    Assert.True(exclusive.CanRead);
                }
            }
            finally
            {
                Directory.Delete(directory, recursive: true);
            }
        }

        #endregion
    }
}
