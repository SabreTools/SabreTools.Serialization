using System;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Models.HFSPlus;
using SabreTools.Numerics.Extensions;
using SabreTools.Serialization.Readers.Test;
using Xunit;
using ForkType = SabreTools.Data.Models.HFS.ForkType;

namespace SabreTools.Wrappers.Test
{
    public class HFSPlusTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var actual = HFSPlus.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var actual = HFSPlus.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 2048)];
            int offset = 0;
            var actual = HFSPlus.Create(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var actual = HFSPlus.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var actual = HFSPlus.Create(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 2048)]);
            var actual = HFSPlus.Create(data);
            Assert.Null(actual);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void Volume_Extract(bool hfsx)
        {
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(hfsx)));
            Assert.NotNull(wrapper);
            Assert.Equal("Volume", wrapper.VolumeName);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));

                // Each of the five files, "LINK" and the indirect node file among them, with its AppleDouble file for its Finder information, the folders have none
                Assert.Equal(10, Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length);
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));

                // The data fork of "BIG.BIN" is in nine extents, the last one in the extents overflow file
                Assert.Equal(HFSPlusImageBuilder.GetBigText(), File.ReadAllText(Path.Combine(output, "Sub", "BIG.BIN")));

                // The hard link file has the data fork of its indirect node file, which is extracted in the metadata folder
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "LINK")));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "____HFS+ Private Data", "iNode21")));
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
            var data = new byte[512 + HFSPlusImageBuilder.VolumeSize];
            HFSPlusImageBuilder.Build().CopyTo(data, 512);
            var stream = new MemoryStream(data);
            stream.Position = 512;

            var wrapper = HFSPlus.Create(stream);
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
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

        [Theory]
        [InlineData(1024, 4096, 512)]
        [InlineData(4096, 2048, 1024)]
        [InlineData(512, 8192, 4096)]
        public void BlockSizeAndNodeSize_Extract(int blockSize, int catalogNodeSize, int extentsNodeSize)
        {
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(blockSize: blockSize, catalogNodeSize: catalogNodeSize, extentsNodeSize: extentsNodeSize)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));

                // Each of the five files with its AppleDouble file
                Assert.Equal(10, Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length);
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.Equal(HFSPlusImageBuilder.GetBigText(blockSize), File.ReadAllText(Path.Combine(output, "Sub", "BIG.BIN")));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void CatalogLeafNodeInTwoExtents_Extract()
        {
            // The second node of the catalog file is in two extents that are not next to each other
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(catalogExtentBlocks: [11, 5, 8])));
            Assert.NotNull(wrapper);
            Assert.Equal(11, wrapper.CatalogRecords.Length);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));

                // Each of the five files with its AppleDouble file
                Assert.Equal(10, Directory.GetFiles(output, "*", SearchOption.AllDirectories).Length);
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void ContentsBeforeFolder_Extract()
        {
            // The leaf node with the contents of "Sub" comes first, as in a catalog where a folder has a lower ID than the folder it is in
            byte[] image = HFSPlusImageBuilder.Build(secondLeafForwardLink: 1);
            int offset = HFSPlusImageBuilder.CatalogNodeOffset(0) + HFSPlusImageBuilder.NodeDescriptorSize + 10;
            image.WriteBigEndian(ref offset, 2u);
            offset = HFSPlusImageBuilder.CatalogNodeOffset(1);
            image.WriteBigEndian(ref offset, 0u);

            var wrapper = HFSPlus.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData("TEXT", "iNode21", true)]
        [InlineData("hlnk", "inode21", false)]
        [InlineData("hlnk", "iNode021", false)]
        public void LinkNotResolved_OwnDataFork(string linkType, string nodeName, bool expected)
        {
            // "LINK" is no hard link file, or the metadata folder has no file "iNode21", whose name has the link reference 21 as decimal text without leading zeros
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(linkType: linkType, nodeName: nodeName)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.Equal(expected, wrapper.Extract(output, false));
                Assert.Equal(0, new FileInfo(Path.Combine(output, "LINK")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void SymbolicLink_ExtractedAsFile()
        {
            // "README.TXT" is a symbolic link file, its data fork holds the path of its target
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeType: "slnk", readmeCreator: "rhap")));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));

                // The file is written as it is stored, not as a link to the path
                string path = Path.Combine(output, "README.TXT");
                Assert.Null(new FileInfo(path).LinkTarget);
                Assert.Equal("hello world", File.ReadAllText(path));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(HFSPlusImageBuilder.ReadmeID, (byte)0x24, false)]
        [InlineData(HFSPlusImageBuilder.ReadmeID, (byte)0x04, true)]
        [InlineData(HFSPlusImageBuilder.LinkID, (byte)0x24, true)]
        public void CompressedFile_DataForkExtracted(uint fileId, byte ownerFlags, bool expected)
        {
            // The owner flags 0x24 have UF_COMPRESSED (0x20), the contents of "LINK" are those of the indirect node file "iNode21" with its owner flags
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build()));
            Assert.NotNull(wrapper);
            foreach (var record in wrapper.CatalogRecords)
            {
                if (record is FileRecord file && file.FileID == fileId)
                    file.Permissions.OwnerFlags = ownerFlags;
            }

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.Equal(expected, wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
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
            // "README.TXT" has a resource fork of nine allocation blocks, the ninth one in the extents overflow file or not
            byte[] resourceFork = HFSImageBuilder.GetResourceFork((8 * HFSPlusImageBuilder.BlockSize) + 10);
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeResourceFork: resourceFork, resourceForkInOverflow: resourceForkInOverflow)));
            Assert.NotNull(wrapper);
            Assert.Equal(resourceForkInOverflow, wrapper.ExtentsRecords.Any(record => record.FileID == HFSPlusImageBuilder.ReadmeID && record.ForkType == ForkType.RESOURCE));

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
            byte[] folderInfo = HFSImageBuilder.GetFinderInfo(0x81);
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeFinderInfo: fileInfo, subFinderInfo: folderInfo)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(fileInfo, []), File.ReadAllBytes(Path.Combine(output, "._README.TXT")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(folderInfo, []), File.ReadAllBytes(Path.Combine(output, "._Sub")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void RootFolderFinderInfo_NoAppleDoubleFileOutside()
        {
            // The root folder is the output directory, its AppleDouble file would be next to it
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(rootFinderInfo: HFSImageBuilder.GetFinderInfo(0x01))));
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
        public void FolderWithoutName_AppleDoubleFileInOutputDirectory()
        {
            // "Sub" has no name, so its output path is the output directory and its AppleDouble file is named "._"
            byte[] finderInfo = HFSImageBuilder.GetFinderInfo(0x01);
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(subName: string.Empty, subFinderInfo: finderInfo)));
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

        [Fact]
        public void FileNamedLikeAppleDoubleFile_IsKept()
        {
            // The file "._LINK" with the data fork "hello world" comes after the hard link file "LINK"
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeName: "._LINK")));
            Assert.NotNull(wrapper);
            Assert.Equal(new[] { "LINK", "._LINK" }, wrapper.CatalogRecords.OfType<FileRecord>().Select(f => HFSPlus.GetName(f.Key.Name)).Take(2));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // The AppleDouble file of "LINK" is not written over the file, which has its own AppleDouble file
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "LINK")));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "._LINK")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(Encoding.ASCII.GetBytes("TEXTttxt"), []), File.ReadAllBytes(Path.Combine(output, "._._LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void HardLink_AppleDoubleFileOfIndirectNode()
        {
            // The indirect node file "iNode21" has a resource fork and other Finder information than the hard link file "LINK"
            byte[] nodeInfo = HFSImageBuilder.GetFinderInfo(0x01);
            byte[] nodeFork = HFSImageBuilder.GetResourceFork(HFSPlusImageBuilder.BlockSize + 100);
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(nodeFinderInfo: nodeInfo, nodeResourceFork: nodeFork)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal("linked file", File.ReadAllText(Path.Combine(output, "LINK")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(nodeInfo, nodeFork), File.ReadAllBytes(Path.Combine(output, "._LINK")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(nodeInfo, nodeFork), File.ReadAllBytes(Path.Combine(output, "____HFS+ Private Data", "._iNode21")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void LinkNotResolved_AppleDoubleFileOfLink()
        {
            // The metadata folder has no file "iNode21", the AppleDouble file has the file type "hlnk" and the creator "hfs+" of "LINK"
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(nodeName: "inode21", nodeResourceFork: HFSImageBuilder.GetResourceFork(100))));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal(0, new FileInfo(Path.Combine(output, "LINK")).Length);
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(Encoding.ASCII.GetBytes("hlnkhfs+"), []), File.ReadAllBytes(Path.Combine(output, "._LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(HFSPlusImageBuilder.ReadmeID, "README.TXT")]
        [InlineData(HFSPlusImageBuilder.NodeID, "LINK")]
        public void CompressedFile_AppleDoubleFileWithoutResourceFork(uint fileId, string name)
        {
            // The owner flags 0x24 have UF_COMPRESSED (0x20), the resource fork of a compressed file holds its compressed contents,
            // and the contents of "LINK" are those of the indirect node file "iNode21" with its owner flags
            byte[] resourceFork = HFSImageBuilder.GetResourceFork(100);
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeResourceFork: resourceFork, nodeResourceFork: resourceFork)));
            Assert.NotNull(wrapper);
            foreach (var record in wrapper.CatalogRecords)
            {
                if (record is FileRecord file && file.FileID == fileId)
                    file.Permissions.OwnerFlags = 0x24;
            }

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(Encoding.ASCII.GetBytes("TEXTttxt"), []), File.ReadAllBytes(Path.Combine(output, $"._{name}")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(ulong.MaxValue)]
        [InlineData((ulong)long.MaxValue + 1)]
        public void ResourceForkAboveMaximum_AppleDoubleFileWithoutResourceFork(ulong logicalSize)
        {
            // "README.TXT" claims a resource fork of more than the largest signed size
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build()));
            Assert.NotNull(wrapper);
            foreach (var record in wrapper.CatalogRecords)
            {
                if (record is FileRecord file && file.FileID == HFSPlusImageBuilder.ReadmeID)
                    file.ResourceFork.LogicalSize = logicalSize;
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
        public void ResourceForkAbove4GiB_AppleDoubleFileWithoutResourceFork(bool hasFinderInfo)
        {
            // An AppleDouble file holds the length of the resource fork in 32 bits, a larger fork is not read even if the data is large enough
            byte[] finderInfo = hasFinderInfo ? HFSImageBuilder.GetFinderInfo(0x01) : new byte[32];
            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                bool written = HFS.ExtractAppleDouble(new SparseStream((long)uint.MaxValue + 1, 0, []), new object(), finderInfo, (long)uint.MaxValue + 1, (long forkOffset, out long available) =>
                {
                    available = long.MaxValue;
                    return 0;
                }, output, "README.TXT", false);

                // Without the resource fork and the Finder information, no AppleDouble file is needed
                Assert.False(written);
                if (hasFinderInfo)
                    Assert.Equal(ISO9660AssociatedFileTests.ExpectedAppleDouble(finderInfo, []), File.ReadAllBytes(Path.Combine(output, "._README.TXT")));
                else
                    Assert.Empty(Directory.GetFileSystemEntries(output));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData(HFSPlusImageBuilder.SubID)]
        [InlineData(99u)]
        public void FolderNotReachable_NotExtracted(uint subParentId)
        {
            // "Sub" is in itself or in a folder that does not exist
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(subParentId: subParentId)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "README.TXT")));
                Assert.False(Directory.Exists(Path.Combine(output, "Sub")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void FileInMissingFolder_NotExtracted()
        {
            // "README.TXT" is in a folder that does not exist
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeParentId: 99)));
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

        [Fact]
        public void FileBeforeFolderOfSameName_FolderNotExtracted()
        {
            // The file "Sub" comes before the folder "Sub"
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeName: "Sub")));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("hello world", File.ReadAllText(Path.Combine(output, "Sub")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData("a/b", "Sub", "a_b", "Sub")]
        [InlineData("日本語.TXT", "Cafe\u0301", "日本語.TXT", "Cafe\u0301")]
        public void Names_DecodedAndReplaced(string readmeName, string subName, string readmePath, string subPath)
        {
            // The names are UTF-16 as stored, decomposed characters stay decomposed
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(readmeName: readmeName, subName: subName)));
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
        public void ExistingOutput_NotOverwritten()
        {
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build()));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // A folder of the name of a file, and a file that exists
                Directory.CreateDirectory(Path.Combine(output, "README.TXT"));
                Directory.CreateDirectory(Path.Combine(output, "Sub"));
                File.WriteAllText(Path.Combine(output, "Sub", "DATA.BIN"), "old");

                Assert.False(wrapper.Extract(output, false));
                Assert.True(Directory.Exists(Path.Combine(output, "README.TXT")));
                Assert.Equal("old", File.ReadAllText(Path.Combine(output, "Sub", "DATA.BIN")));
                Assert.Equal(HFSPlusImageBuilder.BigSize, new FileInfo(Path.Combine(output, "Sub", "BIG.BIN")).Length);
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
            // The ninth extent of "BIG.BIN", in the extents overflow file, is after the end of the image
            byte[] image = HFSPlusImageBuilder.Build();
            int offset = HFSPlusImageBuilder.BlockOffset(5) + HFSPlusImageBuilder.NodeDescriptorSize + 76 + 12;
            image.WriteBigEndian(ref offset, 1000u);

            var wrapper = HFSPlus.Create(new MemoryStream(image));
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

        [Theory]
        [InlineData(2000ul)]
        [InlineData(ulong.MaxValue)]
        public void DataForkBeyondExtents_NotExtracted(ulong logicalSize)
        {
            // "README.TXT" claims more bytes than its one allocation block of 512 bytes holds, or more than a file can have
            byte[] image = HFSPlusImageBuilder.Build();
            int node = HFSPlusImageBuilder.CatalogNodeOffset(1);
            int name = node + image.AsSpan(node, HFSPlusImageBuilder.CatalogNodeSize).IndexOf(Encoding.BigEndianUnicode.GetBytes("README.TXT"));
            int offset = name + ("README.TXT".Length * 2) + 88;
            image.WriteBigEndian(ref offset, logicalSize);

            var wrapper = HFSPlus.Create(new MemoryStream(image));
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

        [Fact]
        public void CatalogRecordsNotAllRead_ResultFalse()
        {
            // The first leaf node of the catalog file does not link to the second one, which holds 6 of the 11 leaf records; "LINK" is no hard link file, whose indirect node file would be among them
            byte[] image = HFSPlusImageBuilder.Build(linkType: "TEXT");
            int offset = HFSPlusImageBuilder.CatalogNodeOffset(1);
            image.WriteBigEndian(ref offset, 0u);

            var wrapper = HFSPlus.Create(new MemoryStream(image));
            Assert.NotNull(wrapper);
            Assert.Equal(5, wrapper.CatalogRecords.Length);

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
            var wrapper = new HFSPlus(new Volume(), new MemoryStream(new byte[1]));
            Assert.Equal(string.Empty, wrapper.VolumeName);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Assert.True(wrapper.Extract(output, false));
            Assert.False(Directory.Exists(output));
        }

        [Fact]
        public void LinkCreatorOther_OwnDataFork()
        {
            // "LINK" has the file type "hlnk" but the creator "ttxt"
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(linkCreator: "ttxt")));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(0, new FileInfo(Path.Combine(output, "LINK")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void MetadataFolderNotInRoot_LinkNotResolved()
        {
            // The folder of the name of the metadata folder is in "Sub", not in the root folder
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(metadataParentId: HFSPlusImageBuilder.SubID)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal(0, new FileInfo(Path.Combine(output, "LINK")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Theory]
        [InlineData("Other", Constants.RootFolderID)]
        [InlineData(Constants.MetadataFolderName, HFSPlusImageBuilder.SubID)]
        public void IndirectNodeOutsideMetadataFolder_LinkNotResolved(string metadataName, uint nodeParentId)
        {
            // The volume has no metadata folder and the file "iNode21" is in the root folder, or the file is in "Sub" and not in the metadata folder
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(metadataName: metadataName, nodeParentId: nodeParentId)));
            Assert.NotNull(wrapper);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal(0, new FileInfo(Path.Combine(output, "LINK")).Length);
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void IndirectNodeNameTwice_LastRecordUsed()
        {
            // A damaged catalog has two files "iNode21" in the metadata folder, the second one has the data fork "data"
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(duplicateNode: true)));
            Assert.NotNull(wrapper);
            Assert.Equal(12, wrapper.CatalogRecords.Length);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                // The second file of the name cannot be written over the first one, the link has the contents of the second one
                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("data", File.ReadAllText(Path.Combine(output, "LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void IndirectNodeExtentsInOverflowFile_Extract()
        {
            // The ninth extent of the data fork of the indirect node file "iNode21" is in the extents overflow file, with its file ID and not that of "LINK"
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build(nodeInOverflow: true)));
            Assert.NotNull(wrapper);
            Assert.Equal(3, wrapper.ExtentsRecords.Length);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.True(wrapper.Extract(output, false));
                Assert.Equal(HFSPlusImageBuilder.GetBigText(), File.ReadAllText(Path.Combine(output, "LINK")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void VolumeNameWithoutRootThread_Empty()
        {
            // The catalog has the thread record of the folder 16, and none of the root folder
            var wrapper = new HFSPlus(CreateModel(CreateThread(16, Constants.RootFolderID, "Sub")), new MemoryStream(new byte[1]));

            Assert.Equal(string.Empty, wrapper.VolumeName);
        }

        [Fact]
        public void EmptyFolderNotReachable_NotExtracted()
        {
            // "Lost" is an empty folder in a folder that does not exist, "Other" is an empty folder in the root folder
            var wrapper = new HFSPlus(CreateModel(CreateFolder(Constants.RootFolderID, Constants.RootParentID, "Volume"), CreateFolder(16, 99, "Lost"), CreateFolder(17, Constants.RootFolderID, "Other")), new MemoryStream(new byte[1]));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Assert.False(wrapper.Extract(output, false));
                Assert.True(Directory.Exists(Path.Combine(output, "Other")));
                Assert.False(Directory.Exists(Path.Combine(output, "Lost")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void EmptyFolderNotCreated_ResultFalse()
        {
            // The output has a file of the name of the empty folder "Empty", "Other" is created after it
            var wrapper = new HFSPlus(CreateModel(CreateFolder(Constants.RootFolderID, Constants.RootParentID, "Volume"), CreateFolder(16, Constants.RootFolderID, "Empty"), CreateFolder(17, Constants.RootFolderID, "Other")), new MemoryStream(new byte[1]));

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                File.WriteAllText(Path.Combine(output, "Empty"), "old");

                Assert.False(wrapper.Extract(output, false));
                Assert.Equal("old", File.ReadAllText(Path.Combine(output, "Empty")));
                Assert.True(Directory.Exists(Path.Combine(output, "Other")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void Volume_Printed()
        {
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build()));
            Assert.NotNull(wrapper);

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            string text = builder.ToString();

            Assert.Contains("HFS Plus Volume Information:", text);
            Assert.Contains("Volume Header:", text);
            Assert.Contains("  Signature", text);
            Assert.Contains("  Block Size", text);
            Assert.Contains("  Volume Name", text);
            Assert.Contains("Extents Overflow File Header:", text);
            Assert.Contains("Catalog File Header:", text);
            Assert.Contains("  Node Size", text);
            Assert.Contains("iNode21", text);
            Assert.Contains("Data Fork Extents: 23+1 25+1 24+1", text);

            // The five forks of the volume header
            Assert.Contains("  Allocation File Extents:", text);
            Assert.Contains("  Extents Overflow File Extents:", text);
            Assert.Contains("  Catalog File Extents:", text);
            Assert.Contains("  Attributes File Extents:", text);
            Assert.Contains("  Startup File Extents:", text);

            // The records of the extents overflow file with their extents, and the three kinds of catalog records
            Assert.Contains("Extents Overflow File Records:", text);
            Assert.Contains("    Extents: 34+8 0+0", text);
            Assert.Contains("    Extents: 31+1 0+0", text);
            Assert.Contains("    Folder ID", text);
            Assert.Contains("    Thread Parent ID", text);
            Assert.Contains("    Thread Name", text);
            Assert.Contains($"    Owner Flags: 0 (0x00){Environment.NewLine}    File Mode", text);
            Assert.Contains("    Special", text);
            Assert.Contains("    Data Fork Logical Size", text);
            Assert.Contains("    Resource Fork Extents:", text);
        }

        [Fact]
        public void VolumeWithoutRecords_Printed()
        {
            // A model without the header nodes and the leaf nodes, as a caller can build it
            var wrapper = new HFSPlus(new Volume(), new MemoryStream(new byte[1]));

            var builder = new StringBuilder();
            wrapper.PrintInformation(builder, false);
            string text = builder.ToString();

            string rule = "  -------------------------";
            Assert.Contains(string.Join(Environment.NewLine, "  Extents Overflow File Header:", rule, "  No header record"), text);
            Assert.Contains(string.Join(Environment.NewLine, "  Catalog File Header:", rule, "  No header record"), text);
            Assert.Contains(string.Join(Environment.NewLine, "  Extents Overflow File Records:", rule, "  No records"), text);
            Assert.Contains(string.Join(Environment.NewLine, "  Catalog File Records:", rule, "  No records"), text);
        }

        [Fact]
        public void Volume_ExportedAsJson()
        {
            var wrapper = HFSPlus.Create(new MemoryStream(HFSPlusImageBuilder.Build()));
            Assert.NotNull(wrapper);

            string json = wrapper.ExportJSON(false);

            Assert.Contains("\"VolumeHeader\"", json);
            Assert.Contains("\"CatalogLeafNodes\"", json);
            Assert.Contains("\"FolderID\"", json);
            Assert.Contains("\"RecordType\": \"FOLDER\"", json);
        }

        /// <summary>
        /// Create a model with leaf records of the catalog file
        /// </summary>
        private static Volume CreateModel(params CatalogRecord[] records)
            => new() { CatalogLeafNodes = [new CatalogLeafNode { Records = records }] };

        private static FolderRecord CreateFolder(uint folderId, uint parentId, string name) => new()
        {
            RecordType = CatalogRecordType.FOLDER,
            FolderID = folderId,
            Key = new CatalogKey { ParentID = parentId, Name = Encoding.BigEndianUnicode.GetBytes(name) },
        };

        private static ThreadRecord CreateThread(uint keyParentId, uint parentId, string name) => new()
        {
            RecordType = CatalogRecordType.FOLDER_THREAD,
            ParentID = parentId,
            Name = Encoding.BigEndianUnicode.GetBytes(name),
            Key = new CatalogKey { ParentID = keyParentId },
        };
    }
}
