using System.IO;
using System.Linq;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class ApplePartitionMapDiscImageTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = ApplePartitionMapDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = ApplePartitionMapDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = ApplePartitionMapDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = ApplePartitionMapDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = ApplePartitionMapDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = ApplePartitionMapDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void WrapperFactory_ApplePartitionMapDiscImage()
        {
            byte[] image = HFSImageBuilder.ToRawSectors(HFSImageBuilder.BuildPartitioned(2048, 512, HFSImageBuilder.Build("One")));
            var wrapper = WrapperFactory.CreateCDROMImageWrapper(new MemoryStream(image));
            var discImage = Assert.IsType<ApplePartitionMapDiscImage>(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(discImage.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "One", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }
    }
}
