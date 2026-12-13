using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.ApplePartitionMap;
using SabreTools.Numerics.Extensions;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class ApplePartitionMapTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = ApplePartitionMap.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = ApplePartitionMap.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 2048)];
            int offset = 0;
            var actual = ApplePartitionMap.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = ApplePartitionMap.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = ApplePartitionMap.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 2048)]);
            var actual = ApplePartitionMap.Create(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData(512, 512)]
        [InlineData(2048, 512)]
        [InlineData(2048, 2048)]
        public void Partitions_ExtractedToVolumeDirectories(int blockSize, int mapBlockSize)
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(blockSize, mapBlockSize, HFSImageBuilder.Build("One"), HFSImageBuilder.Build("Tw/o"));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(new[] { "One", "Tw_o" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)).OrderBy(n => n, System.StringComparer.Ordinal));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "One", "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Tw_o", "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void StreamAtOffset_Extracted()
        {
            // The partition map starts after 3 blocks of other data
            byte[] partitioned = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build("One"), HFSImageBuilder.Build("Tw/o"));
            byte[] image = new byte[(3 * 512) + partitioned.Length];
            System.Array.Copy(partitioned, 0, image, 3 * 512, partitioned.Length);

            var stream = new MemoryStream(image);
            stream.Position = 3 * 512;
            var wrapper = ApplePartitionMap.Create(stream);
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(new[] { "One", "Tw_o" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)).OrderBy(n => n, System.StringComparer.Ordinal));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "One", "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Tw_o", "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSEntryBeforeMapEntry_Extracted()
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build("One"));

            // The entry of the Apple_HFS partition comes before the entry of the partition map, as on a real hard disk
            byte[] block1 = image[512..1024];
            System.Array.Copy(image, 1024, image, 512, 512);
            System.Array.Copy(block1, 0, image, 1024, 512);

            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal(new[] { Constants.HFSType, Constants.PartitionMapType }, wrapper.Entries.Select(e => e.GetPartitionType()));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "One", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData("Volume", "Volume", "Volume", "Volume (3)")]
        [InlineData("", "One", "(2)", "One")]
        public void VolumeNameEmptyOrUsed_PartitionNumberAdded(string firstName, string secondName, string firstDirectory, string secondDirectory)
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build(firstName), HFSImageBuilder.Build(secondName));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, firstDirectory, "README.TXT")));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, secondDirectory, "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(0)]
        [InlineData(512)]
        public void PartitionBeyondData_NotExtracted(int beyond)
        {
            // The data ends with the first volume or before its end
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build("One"), HFSImageBuilder.Build("Two"));
            image = image[..(image.Length - HFSImageBuilder.VolumeSize - beyond)];
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "One", "README.TXT")));
                Assert.False(Directory.Exists(Path.Combine(output, "Two")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void PartitionWithoutHFSVolume_NotExtracted()
        {
            // The first Apple_HFS partition holds no HFS volume
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, new byte[HFSImageBuilder.VolumeSize], HFSImageBuilder.Build("Two"));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Null(wrapper.GetHFSVolume(wrapper.Entries[1]));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal(new[] { "Two" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Two", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void PartitionCutOff_ReadToEndOfData()
        {
            // The data ends before the last extent of "BIG.BIN" in the second volume
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build("One"), HFSImageBuilder.Build("Two"));
            image = image[..(image.Length - HFSImageBuilder.VolumeSize + HFSImageBuilder.AllocationBlockOffset(8))];
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Two", "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "Two", "Sub", "BIG.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void NameEncodingDefault_MacRoman()
        {
            // The Mac OS Japanese names "日本", "日本語.TXT" and "資料" are read as Mac OS Roman
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.BuildJapanese());
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "ì˙ñ{", "ì˙ñ{åÍ.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "ì˙ñ{", "éëóø", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void NameEncodingSet_SetOnVolumes()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.BuildJapanese());
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            wrapper.NameEncoding = Encoding.GetEncoding(10001);
            Assert.Equal("日本", wrapper.GetHFSVolume(wrapper.Entries[1])?.VolumeName);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "日本", "日本語.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "日本", "資料", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void WrapperFactory_ApplePartitionMap()
        {
            var wrapper = WrapperFactory.CreateDiscImageWrapper(new MemoryStream(HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build())));
            Assert.IsType<ApplePartitionMap>(wrapper);
        }

        [Fact]
        public void HFSPlusPartitions_Extracted()
        {
            // An HFS Plus volume, an HFS wrapper with an embedded HFS Plus volume and an HFS volume
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSPlusImageBuilder.Build(volumeName: "Plus"), HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(volumeName: "Embedded")), HFSImageBuilder.Build("Old"));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal("Plus", wrapper.GetHFSPlusVolume(wrapper.Entries[1])?.VolumeName);
            Assert.Null(wrapper.GetHFSPlusVolume(wrapper.Entries[2]));
            Assert.Null(wrapper.GetHFSVolume(wrapper.Entries[1]));
            Assert.Equal("Embedded", wrapper.GetHFSVolume(wrapper.Entries[2])?.GetEmbeddedVolume()?.VolumeName);

            // The HFS Plus volume and the embedded one, the HFS wrapper and the HFS volume
            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            Assert.Equal(2, builder.ToString().Split(["HFS Plus Volume Information:"], System.StringSplitOptions.None).Length - 1);
            Assert.Equal(2, builder.ToString().Split(["HFS Volume Information:"], System.StringSplitOptions.None).Length - 1);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(new[] { "Old", "Plus", "Volume", "Volume (HFS wrapper)" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)).OrderBy(n => n, System.StringComparer.Ordinal));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "Plus", "LINK")));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "Volume", "LINK")));
                Assert.Equal(HFSImageBuilder.BigSize, new FileInfo(Path.Combine(output, "Volume (HFS wrapper)", "Sub", "BIG.BIN")).Length);
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Old", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSXPartition_Extracted()
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSPlusImageBuilder.Build(hfsx: true));
            Encoding.ASCII.GetBytes(Constants.HFSXType).CopyTo(image, (2 * 512) + 48);
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal(Constants.HFSXType, wrapper.Entries[1].GetPartitionType());

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Volume", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSPlusVolumeNameUsed_PartitionNumberAdded()
        {
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSPlusImageBuilder.Build(volumeName: "Same"), HFSPlusImageBuilder.Build(volumeName: "Same"));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Same", "README.TXT")));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Same (3)", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void PartitionWithoutHFSPlusOrHFSVolume_NotExtracted()
        {
            // The Apple_HFSX partition holds no volume, the Apple_HFS partition holds an HFS Plus volume
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, new byte[HFSPlusImageBuilder.VolumeSize], HFSPlusImageBuilder.Build(volumeName: "Plus"));
            Encoding.ASCII.GetBytes(Constants.HFSXType).CopyTo(image, (2 * 512) + 48);
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Null(wrapper.GetHFSPlusVolume(wrapper.Entries[1]));
            Assert.Null(wrapper.GetHFSVolume(wrapper.Entries[1]));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal(new[] { "Plus" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Plus", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSPlusPartitionNotExtracted_ResultFalse()
        {
            // The file "README.TXT" of the HFS Plus volume is in a folder that does not exist
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSPlusImageBuilder.Build(volumeName: "Plus", readmeParentId: 99));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Plus", "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "Plus", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperPartitionNotExtracted_ResultFalse()
        {
            // The file "README.TXT" of the HFS Plus volume embedded in the HFS volume is in a folder that does not exist
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(volumeName: "Embedded", readmeParentId: 99)));
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Volume (HFS wrapper)", "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Volume", "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "Volume", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void PartitionEndsBeforeFile_FileNotRead()
        {
            // The first partition has 15 blocks, "BIG.BIN" starts in its allocation block 5 after them, which is still in the data of the partition after it
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSImageBuilder.Build("One"), HFSImageBuilder.Build("Two"));
            int offset = (2 * 512) + 12;
            image.WriteBigEndian(ref offset, 15u);

            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "One", "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "One", "Sub", "BIG.BIN")));
                Assert.Equal(HFSImageBuilder.BigSize, new FileInfo(Path.Combine(output, "Two", "Sub", "BIG.BIN")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void PartitionOfOtherType_NotPrintedNotExtracted()
        {
            // The partition holds an HFS Plus volume and is of the type Apple_Free
            byte[] image = HFSImageBuilder.BuildPartitioned(512, 512, HFSPlusImageBuilder.Build(volumeName: "Plus"));
            Encoding.ASCII.GetBytes("Apple_Free").CopyTo(image, (2 * 512) + 48);
            var wrapper = ApplePartitionMap.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal("Apple_Free", wrapper.Entries[1].GetPartitionType());

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            Assert.DoesNotContain("HFS Plus Volume Information:", builder.ToString());

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.False(Directory.Exists(output));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }
    }
}
