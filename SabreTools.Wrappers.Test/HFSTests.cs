using System;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Models.HFS;
using SabreTools.Numerics.Extensions;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class HFSTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = HFS.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = HFS.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 2048)];
            int offset = 0;
            var actual = HFS.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = HFS.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = HFS.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 2048)]);
            var actual = HFS.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void Volume_Extract()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build()));
            Assert.NotNull(wrapper);
            Assert.Equal("Volume", wrapper.VolumeName);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));

                // Each of the three files with its AppleDouble file for its Finder information, the directory has none
                Assert.Equal(6, Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length);
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));

                // The data fork of "BIG.BIN" is in four extents, the last one in the extents overflow file
                string big = new string('a', 1024) + new string('b', 1024) + new string('c', 1024) + new string('d', 10);
                Assert.Equal(big, File.ReadAllText(Path.Combine(output, "Sub", "BIG.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void VolumeAfterStreamPosition_Extract()
        {
            // The volume starts 512 bytes into the stream
            var data = new byte[512 + HFSImageBuilder.VolumeSize];
            HFSImageBuilder.Build().CopyTo(data, 512);
            var stream = new MemoryStream(data);
            stream.Position = 512;

            var wrapper = HFS.Create(stream);
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void ContentsBeforeDirectory_Extract()
        {
            // The leaf node with the contents of "Sub" comes first, as in a catalog where a directory has a lower ID than the directory it is in
            byte[] image = HFSImageBuilder.BuildContentsBeforeDirectory();

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void EmptyDirectory_Created()
        {
            // The files of "Sub" are in the root directory, so "Sub" is empty
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(subFilesParentId: Constants.RootDirectoryID)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.True(Directory.Exists(Path.Combine(output, "Sub")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void FileAtDirectoryPath_OthersExtracted()
        {
            // The contents of "Sub" come first, as in the test above
            byte[] image = HFSImageBuilder.BuildContentsBeforeDirectory();

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            // A file is already in the output directory where the directory "Sub" would be created
            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, "Sub"), []);

                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(HFSImageBuilder.SubID)]
        [InlineData(99u)]
        public void DirectoryNotReachable_NotExtracted(uint subParentId)
        {
            // "Sub" is in itself or in a directory that does not exist
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(subParentId: subParentId)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));

                // The file with its AppleDouble file
                Assert.Equal(new[] { "._README.TXT", "README.TXT" }, GetNames(Directory.GetFileSystemEntries(output, "*", SearchOption.AllDirectories)));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void FileInMissingDirectory_NotExtracted()
        {
            // "README.TXT" is in a directory that does not exist
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(readmeParentId: 99)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.False(File.Exists(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData("README.TXT", 99u)]
        [InlineData("Sub", Constants.RootDirectoryID)]
        public void EmptyDirectoryNotExtracted_ResultFalse(string readmeName, uint subParentId)
        {
            // "Sub" holds no files, and it is in a directory that does not exist or comes after a file of the same name
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(readmeName: readmeName, subParentId: subParentId, subFilesParentId: Constants.RootDirectoryID)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));

                // Each of the three files with its AppleDouble file
                Assert.Equal(6, Directory.GetFiles(output).Length);
                Assert.Empty(Directory.GetDirectories(output));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData("a/b", "Sub", "a_b", "Sub")]
        [InlineData("README.TXT", "c/d", "README.TXT", "c_d")]
        [InlineData(".", "Sub", "_", "Sub")]
        [InlineData("..", "Sub", "__", "Sub")]
        public void NameWithPathSeparator_Replaced(string readmeName, string subName, string readmePath, string subPath)
        {
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(readmeName: readmeName, subName: subName)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, readmePath)));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, subPath, "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void FileBeforeDirectoryOfSameName_DirectoryNotExtracted()
        {
            // The file "Sub" comes before the directory "Sub", as two names that are the same once invalid characters are replaced
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(readmeName: "Sub")));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Sub")));

                // The file "Sub" with its AppleDouble file
                Assert.Equal(new[] { "._Sub", "Sub" }, GetNames(Directory.GetFileSystemEntries(output, "*", SearchOption.AllDirectories)));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void FilesWithSameFileID_BothExtracted()
        {
            // "DATA.BIN" has the file ID of "README.TXT", as two files in the catalog of a real volume do
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(dataId: HFSImageBuilder.ReadmeID)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));

                // Each of the three files with its AppleDouble file
                Assert.Equal(6, Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length);
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void ExistingOutput_NotOverwritten()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build()));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // A directory of the name of a file, and a file that exists
                Directory.CreateDirectory(Path.Combine(output, "README.TXT"));
                Directory.CreateDirectory(Path.Combine(output, "Sub"));
                File.WriteAllText(Path.Combine(output, "Sub", "DATA.BIN"), "old");

                Assert.False(wrapper.Extract(output, false));
                Assert.True(Directory.Exists(Path.Combine(output, "README.TXT")));
                Assert.Equal("old", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.Equal((3 * 1024) + 10, new FileInfo(Path.Combine(output, "Sub", "BIG.BIN")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void DataBeyondImage_NotExtracted()
        {
            // The image ends before the last extent of "BIG.BIN"
            byte[] image = HFSImageBuilder.Build()[..HFSImageBuilder.AllocationBlockOffset(8)];
            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "Sub", "BIG.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void DataForkBeyondExtents_NotExtracted()
        {
            // "README.TXT" claims 2000 bytes in one allocation block of 1024 bytes
            byte[] image = HFSImageBuilder.Build();
            int node = HFSImageBuilder.CatalogNodeOffset(1);
            int record = node + image.AsSpan(node, Constants.NodeSize).IndexOf(Encoding.ASCII.GetBytes("\nREADME.TXT")) - 6;
            int offset = record + 18 + 26;
            image.WriteBigEndian(ref offset, 2000u);

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ResourceFork_AppleDoubleFileExtracted(bool resourceForkInOverflow)
        {
            // "README.TXT" has a resource fork of four allocation blocks, the fourth one in the extents overflow file or not
            byte[] resourceFork = HFSImageBuilder.GetResourceFork((3 * HFSImageBuilder.AllocationBlockSize) + 10);
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(readmeResourceFork: resourceFork, resourceForkInOverflow: resourceForkInOverflow)));
            Assert.NotNull(wrapper);
            Assert.Equal(resourceForkInOverflow, wrapper.ExtentsRecords.Any(record => record.FileID == HFSImageBuilder.ReadmeID && record.ForkType == ForkType.RESOURCE));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // The Finder information is the file type and the creator of "README.TXT"
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(Encoding.ASCII.GetBytes("TEXTttxt"), resourceFork), File.ReadAllBytes(Path.Combine(output, "._README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void FinderInfo_AppleDoubleFilesHoldRecordedBytes()
        {
            // The Finder information and the extended Finder information of "README.TXT" and of "Sub" are 32 different bytes each
            byte[] fileInfo = HFSImageBuilder.GetFinderInfo(0x01);
            byte[] directoryInfo = HFSImageBuilder.GetFinderInfo(0x81);
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(readmeFinderInfo: fileInfo, subFinderInfo: directoryInfo)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(fileInfo, []), File.ReadAllBytes(Path.Combine(output, "._README.TXT")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(directoryInfo, []), File.ReadAllBytes(Path.Combine(output, "._Sub")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void RootDirectoryFinderInfo_NoAppleDoubleFileOutside()
        {
            // The root directory is the output directory, its AppleDouble file would be next to it
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(rootFinderInfo: HFSImageBuilder.GetFinderInfo(0x01))));
            Assert.NotNull(wrapper);

            string parent = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                string output = Path.Combine(parent, "out");
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Single(Directory.GetFileSystemEntries(parent));
            }
            finally
            {
                if (Directory.Exists(parent))
                    Directory.Delete(parent, true);
            }
        }

        [Fact]
        public void DirectoryWithoutName_AppleDoubleFileInOutputDirectory()
        {
            // "Sub" has no name, so its output path is the output directory and its AppleDouble file is named "._"
            byte[] finderInfo = HFSImageBuilder.GetFinderInfo(0x01);
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(subName: string.Empty, subFinderInfo: finderInfo)));
            Assert.NotNull(wrapper);

            string parent = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                string output = Path.Combine(parent, "out");
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "DATA.BIN")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(finderInfo, []), File.ReadAllBytes(Path.Combine(output, "._")));
                Assert.Single(Directory.GetFileSystemEntries(parent));
            }
            finally
            {
                if (Directory.Exists(parent))
                    Directory.Delete(parent, true);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void NoFinderInfo_AppleDoubleFileOnlyWithResourceFork(bool hasResourceFork)
        {
            // "README.TXT" has no Finder information, like macOS an AppleDouble file is written only for a resource fork
            byte[] resourceFork = HFSImageBuilder.GetResourceFork(100);
            byte[] image = HFSImageBuilder.Build(readmeFinderInfo: new byte[32], readmeResourceFork: hasResourceFork ? resourceFork : null);
            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));

                string appleDoublePath = Path.Combine(output, "._README.TXT");
                if (hasResourceFork)
                    Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(new byte[32], resourceFork), File.ReadAllBytes(appleDoublePath));
                else
                    Assert.False(File.Exists(appleDoublePath));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ResourceForkBeyondExtentsOrData_AppleDoubleFileWithoutResourceFork(bool imageCutOff)
        {
            // "README.TXT" claims 2000 bytes of resource fork in one allocation block, or the image ends before that block
            byte[] image = HFSImageBuilder.Build(readmeResourceFork: HFSImageBuilder.GetResourceFork(100));
            if (imageCutOff)
                image = image[..HFSImageBuilder.AllocationBlockOffset(HFSImageBuilder.AllocationBlockCount)];

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            if (!imageCutOff)
            {
                foreach (var record in wrapper.CatalogRecords)
                {
                    if (record is FileRecord file && file.FileID == HFSImageBuilder.ReadmeID)
                        file.ResourceLogicalLength = 2000;
                }
            }

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // The AppleDouble file holds the Finder information, the file type and the creator of "README.TXT"
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(Encoding.ASCII.GetBytes("TEXTttxt"), []), File.ReadAllBytes(Path.Combine(output, "._README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void FileNamedLikeAppleDoubleFile_IsKept(bool comesBefore)
        {
            // The file "._README.TXT" with the data fork "data" comes before or after "README.TXT"
            byte[] image = comesBefore
                ? HFSImageBuilder.BuildContentsBeforeDirectory(Constants.RootDirectoryID, "._README.TXT")
                : HFSImageBuilder.Build(subFilesParentId: Constants.RootDirectoryID, dataName: "._README.TXT");
            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string[] order = comesBefore ? ["BIG.BIN", "._README.TXT", "README.TXT"] : ["README.TXT", "BIG.BIN", "._README.TXT"];
            Assert.Equal(order, wrapper.CatalogRecords.OfType<FileRecord>().Select(f => Encoding.ASCII.GetString(f.Key.Name)));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // The AppleDouble file of "README.TXT" is not written over the file, which has its own AppleDouble file
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "._README.TXT")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(Encoding.ASCII.GetBytes("TEXTttxt"), []), File.ReadAllBytes(Path.Combine(output, "._._README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void DirectoryNamedLikeAppleDoubleFile_IsKept()
        {
            // The directory "._README.TXT" with the file "DATA.BIN" comes after "README.TXT"
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build(subName: "._README.TXT")));
            Assert.NotNull(wrapper);
            Assert.Equal(new[] { "Volume", "README.TXT", "._README.TXT", "BIG.BIN", "DATA.BIN" }, wrapper.CatalogRecords.Where(r => r is not ThreadRecord).Select(r => Encoding.ASCII.GetString(r.Key.Name)));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // The AppleDouble file of "README.TXT" cannot be written over the directory
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "._README.TXT", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void CatalogRecordsNotAllRead_ResultFalse()
        {
            // The first leaf node of the catalog file does not link to the second one, which holds 3 of the 7 leaf records
            byte[] image = HFSImageBuilder.Build();
            int offset = HFSImageBuilder.CatalogNodeOffset(1);
            image.WriteBigEndian(ref offset, 0u);

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal(4, wrapper.CatalogRecords.Length);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.True(Directory.Exists(Path.Combine(output, "Sub")));
                Assert.False(File.Exists(Path.Combine(output, "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void CatalogHeaderNodeNull_ResultTrue()
        {
            // A model without the header node of the catalog file, as a caller can build it
            var wrapper = new HFS(new Volume(), new MemoryStream(new byte[1]));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Assert.True(wrapper.Extract(output, false));
            Assert.False(Directory.Exists(output));
        }

        [Fact]
        public void VolumeNameLongerThanField_Clamped()
        {
            // The volume name claims 40 bytes, the field has 27
            byte[] image = HFSImageBuilder.Build();
            image[Constants.MasterDirectoryBlockOffset + 36] = 40;

            var wrapper = HFS.Create(new MemoryStream(image));

            Assert.NotNull(wrapper);
            Assert.Equal("Volume".PadRight(27, '\0'), wrapper.VolumeName);
        }

        [Fact]
        public void NameEncodingDefault_MacRoman()
        {
            // The Mac OS Japanese names "日本", "日本語.TXT" and "資料" are read as Mac OS Roman
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.BuildJapanese()));
            Assert.NotNull(wrapper);
            Assert.Equal("ì˙ñ{", wrapper.VolumeName);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "ì˙ñ{åÍ.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "éëóø", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void NameEncodingDefault_OmegaOfApple()
        {
            // Mac OS Roman 0xBD in the names of the volume, the file "README.TXT" and the directory "Sub"
            byte[] image = HFSImageBuilder.Build(volumeName: "Ohm", readmeName: "Ohm.TXT", subName: "Ohm");
            HFSImageBuilder.Replace(image, "Ohm", [0xBD, (byte)'h', (byte)'m']);

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal("\u03A9hm", wrapper.VolumeName);

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            Assert.Contains("\u03A9hm.TXT", builder.ToString(), StringComparison.Ordinal);
            Assert.DoesNotContain("\u2126", builder.ToString(), StringComparison.Ordinal);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "\u03A9hm.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "\u03A9hm", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void NameEncodingSet_OhmKept()
        {
            // OHM SIGN in UTF-8
            byte[] image = HFSImageBuilder.Build(volumeName: "Ohm");
            HFSImageBuilder.Replace(image, "Ohm", [0xE2, 0x84, 0xA6]);

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            wrapper.NameEncoding = Encoding.UTF8;
            Assert.Equal("\u2126", wrapper.VolumeName);
        }

        [Fact]
        public void NameEncodingSet_NamesDecoded()
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.BuildJapanese()));
            Assert.NotNull(wrapper);

            wrapper.NameEncoding = Encoding.GetEncoding(10001);
            Assert.Equal("日本", wrapper.VolumeName);

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            Assert.Contains("日本語.TXT", builder.ToString(), StringComparison.Ordinal);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "日本語.TXT")));
                Assert.True(File.Exists(Path.Combine(output, "._日本語.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "資料", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void WrapperFactory_HFS()
        {
            var wrapper = WrapperFactory.CreateDiscImageWrapper(new MemoryStream(HFSImageBuilder.Build()));
            Assert.IsType<HFS>(wrapper);
        }

        [Fact]
        public void VolumeWithoutEmbeddedVolume_ExtractedToOutput()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSImageBuilder.Build()));
            Assert.NotNull(wrapper);
            Assert.Null(wrapper.GetEmbeddedVolume());

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            Assert.DoesNotContain("HFS Plus Volume Information:", builder.ToString(), StringComparison.Ordinal);

            // The files are in the output directory, not in directories named after the volume
            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(new[] { "Sub" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)));
                Assert.Equal(new[] { "._README.TXT", "README.TXT" }, GetNames(Directory.GetFiles(output)));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapper_EmbeddedVolumeAndWrapperExtracted()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(volumeName: "Embedded"))));
            Assert.NotNull(wrapper);
            Assert.Equal("Embedded", wrapper.GetEmbeddedVolume()?.VolumeName);

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            Assert.Contains("HFS Volume Information:", builder.ToString(), StringComparison.Ordinal);
            Assert.Contains("HFS Plus Volume Information:", builder.ToString(), StringComparison.Ordinal);

            // The HFS Plus volume is extracted to a directory named after the volume of the wrapper, the files of the wrapper to another one
            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(new[] { "Volume", "Volume (HFS wrapper)" }, Directory.GetDirectories(output).Select(d => Path.GetFileName(d)).OrderBy(n => n, StringComparer.Ordinal));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "Volume", "LINK")));
                Assert.Equal(HFSPlusImageBuilder.BigSize, new FileInfo(Path.Combine(output, "Volume", "Sub", "BIG.BIN")).Length);
                Assert.False(File.Exists(Path.Combine(output, "Volume (HFS wrapper)", "LINK")));
                Assert.Equal(HFSImageBuilder.BigSize, new FileInfo(Path.Combine(output, "Volume (HFS wrapper)", "Sub", "BIG.BIN")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperVolumeNameWithSeparator_SafeDirectoryNames()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(), HFSImageBuilder.Build("a/b"))));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "a_b", "LINK")));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "a_b (HFS wrapper)", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperEmbeddedFileNotReachable_WrapperExtracted()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(readmeParentId: 99))));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Volume (HFS wrapper)", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperFileNotReachable_EmbeddedVolumeExtracted()
        {
            var wrapper = HFS.Create(new MemoryStream(HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(), HFSImageBuilder.Build(readmeParentId: 99))));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Volume", "README.TXT")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperWithoutSignature_HFSVolumeExtracted()
        {
            // The extent of the embedded volume is set, its signature is not
            byte[] image = HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build());
            int offset = Constants.MasterDirectoryBlockOffset + 124;
            image.WriteBigEndian(ref offset, (ushort)0);

            var wrapper = HFS.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Null(wrapper.GetEmbeddedVolume());

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.False(File.Exists(Path.Combine(output, "LINK")));
                Assert.Equal(HFSImageBuilder.BigSize, new FileInfo(Path.Combine(output, "Sub", "BIG.BIN")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperCutOff_EmbeddedVolumeRead()
        {
            // The data ends before the last allocation block of the embedded volume
            byte[] image = HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build());
            image = image[..(image.Length - HFSPlusImageBuilder.BlockSize)];

            var wrapper = HFS.Create(new MemoryStream(image));

            Assert.NotNull(wrapper);
            Assert.Equal(11, wrapper.GetEmbeddedVolume()?.CatalogRecords.Length);
        }

        [Fact]
        public void HFSWrapperEmbeddedBeyondData_Null()
        {
            // The embedded volume starts after the data
            byte[] image = HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build());
            int offset = Constants.MasterDirectoryBlockOffset + 126;
            image.WriteBigEndian(ref offset, (ushort)1000);

            var wrapper = HFS.Create(new MemoryStream(image));

            Assert.NotNull(wrapper);
            Assert.Null(wrapper.GetEmbeddedVolume());
        }

        [Fact]
        public void HFSWrapperEmbeddedVolumeEndsBeforeFiles_FilesNotRead()
        {
            // The catalog file is in one extent, "DATA.BIN" and the indirect node file are in the allocation blocks after the 20 of the wrapper that the embedded volume has, but still in the data
            byte[] image = HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build(catalogExtentBlocks: [24]));
            int offset = Constants.MasterDirectoryBlockOffset + 128;
            image.WriteBigEndian(ref offset, (ushort)20);

            var embeddedVolume = HFS.Create(new MemoryStream(image))?.GetEmbeddedVolume();
            Assert.NotNull(embeddedVolume);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(embeddedVolume.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal(HFSPlusImageBuilder.GetBigText(), File.ReadAllText(Path.Combine(output, "Sub", "BIG.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.False(File.Exists(Path.Combine(output, "LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HFSWrapperEmbeddedVolumeAbove4GiB_Extract()
        {
            // The embedded volume starts at 40000 allocation blocks of 128 KiB after the first logical blocks, and its 32768 allocation blocks are 4 GiB, in a stream of zeros but for the volume
            byte[] embedded = HFSPlusImageBuilder.Build();
            long embeddedOffset = (5 * Constants.LogicalBlockSize) + (40000L * 131072);
            var mdb = new MasterDirectoryBlock
            {
                VolumeCacheSize = Constants.EmbeddedHFSPlusSignature,
                AllocationBlockSize = 131072,
                AllocationBlockStart = 5,
                VolumeBitmapCacheSize = 40000,
                CommonVolumeCacheSize = 32768,
            };

            var wrapper = new HFS(new Volume { MasterDirectoryBlock = mdb }, new SparseStream(embeddedOffset + embedded.Length, embeddedOffset, embedded));

            var embeddedVolume = wrapper.GetEmbeddedVolume();
            Assert.NotNull(embeddedVolume);
            Assert.Equal("Volume", embeddedVolume.VolumeName);
            Assert.Equal(11, embeddedVolume.CatalogRecords.Length);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(embeddedVolume.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal(HFSPlusImageBuilder.GetBigText(), File.ReadAllText(Path.Combine(output, "Sub", "BIG.BIN")));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        /// <summary>
        /// Get the names of paths in order, as <see cref="Directory.GetFiles(string)"/> does not return them in one
        /// </summary>
        private static string[] GetNames(string[] paths)
            => [.. paths.Select(p => Path.GetFileName(p)).OrderBy(n => n, StringComparer.Ordinal)];
    }
}
