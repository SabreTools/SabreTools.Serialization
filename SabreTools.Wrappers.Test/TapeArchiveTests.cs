using System;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Models.TAR;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class TapeArchiveTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = TapeArchive.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = TapeArchive.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = TapeArchive.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = TapeArchive.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = TapeArchive.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = TapeArchive.Create(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData("d/", TypeFlag.DIRTYPE, "d")]
        [InlineData("/d", TypeFlag.DIRTYPE, "d")]
        [InlineData("../d", TypeFlag.DIRTYPE, "__/d")]
        [InlineData("d/", TypeFlag.REGTYPE, "d")]
        [InlineData("d/", TypeFlag.AREGTYPE, "d")]
        [InlineData("d/", TypeFlag.CONTTYPE, "d")]
        public void Directory_CreatedInOutputDirectory(string name, TypeFlag typeFlag, string expected)
        {
            var wrapper = TapeArchive.Create(new MemoryStream(BuildArchive(name, typeFlag, [])));
            Assert.NotNull(wrapper);

            string parent = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string output = Path.Combine(parent, "output");
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.True(Directory.Exists(Path.Combine(output, expected.Replace('/', Path.DirectorySeparatorChar))));
                Assert.Equal(new[] { output }, Directory.GetFileSystemEntries(parent));
                Assert.Equal("after", File.ReadAllText(Path.Combine(output, "after.txt")));
            }
            finally
            {
                if (Directory.Exists(parent))
                    Directory.Delete(parent, true);
            }
        }

        [Theory]
        [InlineData("f.txt", "f.txt")]
        [InlineData("./f.txt", "f.txt")]
        [InlineData("/f.txt", "f.txt")]
        [InlineData("../f.txt", "__/f.txt")]
        [InlineData("x\\..\\..\\f.txt", "x/__/__/f.txt")]
        [InlineData("d/\u007F", "d/\u007F")]
        [InlineData("..", "__")]
        [InlineData(".", "entry_0")]
        [InlineData("", "entry_0")]
        public void File_ExtractedToOutputDirectory(string name, string expected)
        {
            var wrapper = TapeArchive.Create(new MemoryStream(BuildArchive(name, TypeFlag.REGTYPE, Encoding.ASCII.GetBytes("data"))));
            Assert.NotNull(wrapper);

            string parent = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string output = Path.Combine(parent, "output");
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, expected.Replace('/', Path.DirectorySeparatorChar))));
                Assert.Equal(new[] { output }, Directory.GetFileSystemEntries(parent));
                Assert.Equal("after", File.ReadAllText(Path.Combine(output, "after.txt")));
            }
            finally
            {
                if (Directory.Exists(parent))
                    Directory.Delete(parent, true);
            }
        }

        [Theory]
        [InlineData("C:\\f.txt")]
        [InlineData("C:f.txt")]
        public void DriveName_ExtractedToOutputDirectory(string name)
        {
            var wrapper = TapeArchive.Create(new MemoryStream(BuildArchive(name, TypeFlag.REGTYPE, Encoding.ASCII.GetBytes("data"))));
            Assert.NotNull(wrapper);

            string parent = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            string output = Path.Combine(parent, "output");
            try
            {
                Assert.True(wrapper.Extract(output, false));
                string[] files = Directory.GetFiles(output, "*", SearchOption.AllDirectories);
                Assert.Equal(new[] { "after", "data" }, files.Select(file => File.ReadAllText(file)).OrderBy(text => text, StringComparer.Ordinal));
                Assert.Equal(new[] { output }, Directory.GetFileSystemEntries(parent));
            }
            finally
            {
                if (Directory.Exists(parent))
                    Directory.Delete(parent, true);
            }
        }

        #region Helpers

        /// <summary>
        /// Build a tape archive with an entry of the given name, type and data, followed by the file "after.txt"
        /// </summary>
        private static byte[] BuildArchive(string name, TypeFlag typeFlag, byte[] data)
        {
            byte[] entry = BuildEntry(name, typeFlag, data);
            byte[] after = BuildEntry("after.txt", TypeFlag.REGTYPE, Encoding.ASCII.GetBytes("after"));

            // The archive ends with two empty blocks
            return [.. entry, .. after, .. new byte[1024]];
        }

        /// <summary>
        /// Build the header and data blocks of an entry, the header only with the name, size and type
        /// </summary>
        private static byte[] BuildEntry(string name, TypeFlag typeFlag, byte[] data)
        {
            byte[] header = new byte[512];
            Encoding.ASCII.GetBytes(name).CopyTo(header, 0);
            Encoding.ASCII.GetBytes(Convert.ToString(data.Length, 8).PadLeft(11, '0')).CopyTo(header, 124);
            header[156] = (byte)typeFlag;

            // The data is padded to a full block
            return [.. header, .. data, .. new byte[(512 - (data.Length % 512)) % 512]];
        }

        #endregion
    }
}
