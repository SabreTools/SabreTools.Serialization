using System;
using System.IO;
using System.Linq;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class UDFDiscImageTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = UDFDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = UDFDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = UDFDiscImage.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = UDFDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = UDFDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = UDFDiscImage.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void WrapperFactory_UDFDiscImage()
        {
            byte[] image = HFSImageBuilder.ToRawSectors(UDFImageBuilder.Build());
            var wrapper = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(image));
            var udfDiscImage = Assert.IsType<UDFDiscImage>(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                Assert.True(udfDiscImage.Extract(output, false));

                // The file ends in its second sector
                Assert.Equal(UDFImageBuilder.Contents(UDFImageBuilder.DataBinLength, UDFImageBuilder.DataBinByte), File.ReadAllBytes(Path.Combine(output, "Sub", "data.bin")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void WrapperFactory_ISO9660AndUDFImage_CDROM()
        {
            // An ISO9660 volume in the reserved area of the UDF volume, its path tables and root directory are moved
            // to blocks 24 to 26, as the descriptors of UDF follow those of ISO9660
            byte[] image = UDFImageBuilder.Build();
            byte[] recognitionSequence = image.AsSpan(16 * 2048, 3 * 2048).ToArray();
            ISO9660ImageBuilder.WriteVolume(image, 0);
            image.AsSpan(18 * 2048, 3 * 2048).CopyTo(image.AsSpan(24 * 2048));
            recognitionSequence.CopyTo(image, 18 * 2048);
            image[(16 * 2048) + 140] = 24;
            image[(16 * 2048) + 151] = 25;
            image[(16 * 2048) + 158] = 26;
            image[(16 * 2048) + 165] = 26;
            byte[] rawSectors = HFSImageBuilder.ToRawSectors(image);
            Assert.NotNull(UDFDiscImage.Create(new MemoryStream(rawSectors)));

            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(rawSectors));
            Assert.IsType<CDROM>(actual);
        }

        [Fact]
        public void WrapperFactory_OperaFSAndUDFImage_UDFDiscImage()
        {
            // The volume header of the 3DO file system is in the system area of the UDF volume
            byte[] image = UDFImageBuilder.Build();
            OperaFSImageBuilder.Build().AsSpan(0, 2048).CopyTo(image);
            byte[] rawSectors = HFSImageBuilder.ToRawSectors(image);
            Assert.NotNull(OperaDiscImage.Create(new MemoryStream(rawSectors)));

            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(rawSectors));
            Assert.IsType<UDFDiscImage>(actual);
        }

        [Fact]
        public void WrapperFactory_ApplePartitionMapAndUDFImage_UDFDiscImage()
        {
            // The partition map is in the system area of the UDF volume
            byte[] image = UDFImageBuilder.Build();
            byte[] partitionedImage = HFSImageBuilder.BuildPartitioned(2048, 512, HFSImageBuilder.Build());
            partitionedImage.AsSpan(0, 3 * 512).CopyTo(image);
            byte[] rawSectors = HFSImageBuilder.ToRawSectors(image);
            Assert.NotNull(ApplePartitionMapDiscImage.Create(new MemoryStream(rawSectors)));

            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(rawSectors));
            Assert.IsType<UDFDiscImage>(actual);
        }
    }
}
