using System.Collections.Generic;
using System.IO;
using System.Linq;
using SabreTools.Data.Models.XboxISO;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class XboxISOTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = XboxISO.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = XboxISO.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var actual = XboxISO.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = XboxISO.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = XboxISO.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var actual = XboxISO.Create(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public void Extract_FailedPartition_IsReported(bool video, bool game)
        {
            // A file with an extent after the end of the image cannot be extracted
            const int xgdType = 3;
            long length = Constants.XisoOffsets[xgdType] + Constants.XisoLengths[xgdType];
            var model = new DiscImage
            {
                VideoPartition = CreateVideoPartition(video ? 20 : int.MaxValue),
                XGDType = xgdType,
                GamePartition = CreateGamePartition(game ? 40 : uint.MaxValue),
            };

            var wrapper = new XboxISO(model, new SparseStream(length, 0, []));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(output);
            Assert.Equal(video && game, wrapper.Extract(output, false));
            Assert.Equal(video, File.Exists(Path.Combine(output, "VIDEO.BIN")));
            Assert.Equal(game, File.Exists(Path.Combine(output, "GAME.BIN")));
            Directory.Delete(output, true);
        }

        #region Helpers

        /// <summary>
        /// Create a video partition with one file at the given sector
        /// </summary>
        private static Data.Models.ISO9660.Volume CreateVideoPartition(int sector)
        {
            return new Data.Models.ISO9660.Volume
            {
                VolumeDescriptorSet =
                [
                    new Data.Models.ISO9660.PrimaryVolumeDescriptor
                    {
                        LogicalBlockSize = ISO9660ModelBuilder.BlockLength,
                        RootDirectoryRecord = ISO9660ModelBuilder.DirectoryEntry(Data.Models.ISO9660.Constants.CurrentDirectory, 19),
                    },
                ],
                DirectoryDescriptors = new Dictionary<int, Data.Models.ISO9660.FileExtent>
                {
                    [19] = ISO9660ModelBuilder.Listing(19, 19, ISO9660ModelBuilder.FileEntry("VIDEO.BIN", sector)),
                },
            };
        }

        /// <summary>
        /// Create a game partition with one file at the given sector
        /// </summary>
        private static Data.Models.XDVDFS.Volume CreateGamePartition(uint sector)
        {
            return new Data.Models.XDVDFS.Volume
            {
                VolumeDescriptor = new Data.Models.XDVDFS.VolumeDescriptor { RootOffset = 33 },
                DirectoryDescriptors = new Dictionary<uint, Data.Models.XDVDFS.DirectoryDescriptor>
                {
                    [33] = new Data.Models.XDVDFS.DirectoryDescriptor { DirectoryRecords = [XDVDFSTests.FileRecord("GAME.BIN", sector, 10)] },
                },
            };
        }

        #endregion
    }
}
