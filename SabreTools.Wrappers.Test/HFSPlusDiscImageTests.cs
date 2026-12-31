using System.IO;
using System.Linq;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class HFSPlusDiscImageTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = HFSPlusDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = HFSPlusDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = HFSPlusDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = HFSPlusDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = HFSPlusDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = HFSPlusDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void WrapperFactory_HFSPlusDiscImage(bool hfsx)
        {
            byte[] image = HFSImageBuilder.ToRawSectors(HFSPlusImageBuilder.Build(hfsx));
            var wrapper = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(image));
            var hfsPlusDiscImage = Assert.IsType<HFSPlusDiscImage>(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(hfsPlusDiscImage.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal(HFSPlusImageBuilder.GetBigText(), File.ReadAllText(Path.Combine(output, "Sub", "BIG.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void WrapperFactory_ISO9660AndHFSPlusImage_CDROM()
        {
            // The 22528 bytes of the HFS Plus volume end before the block 16 of the ISO9660 volume descriptor
            byte[] image = ISO9660ImageBuilder.BuildImage(ISO9660ImageBuilder.RootDirectory + 1);
            HFSPlusImageBuilder.Build().CopyTo(image, 0);
            byte[] rawSectors = HFSImageBuilder.ToRawSectors(image);
            Assert.NotNull(HFSPlusDiscImage.Create(new MemoryStream(rawSectors)));

            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(rawSectors));
            Assert.IsType<CDROM>(actual);
        }
    }
}
