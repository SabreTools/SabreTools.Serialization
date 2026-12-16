using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using SabreTools.Data.Models.ISO9660;
using Xunit;
using static SabreTools.Wrappers.Test.ISO9660ModelBuilder;

namespace SabreTools.Wrappers.Test
{
    public class ISO9660NameEncodingTests
    {
        /// <summary>
        /// Block of the root directory of the primary volume descriptor
        /// </summary>
        private const int RootDirectory = 20;

        /// <summary>
        /// Encoding that writes each character below U+0100 as the byte of the same value
        /// </summary>
        private static readonly Encoding Latin1 = Encoding.Latin1;

        [Theory]
        [InlineData(new byte[] { 0x4A, 0xC3, 0xB6, 0x52, 0x47 }, "JöRG")]
        [InlineData(new byte[] { 0xE3, 0x81, 0x8A }, "お")]
        [InlineData(new byte[] { 0x4A, 0xF6, 0x52, 0x47 }, "JöRG")]
        [InlineData(new byte[] { 0x4A, 0x94, 0x52, 0x47 }, "J\u0094RG")]
        [InlineData(new byte[] { 0x4A, 0xE3, 0x81, 0x52 }, "Jã\u0081R")]
        [InlineData(new byte[] { 0x82, 0xA8, 0x93, 0xC7, 0x82, 0xDD }, "\u0082¨\u0093Ç\u0082Ý")]
        [InlineData(new byte[] { 0xC3, 0xB6, 0xF6 }, "Ã¶ö")]
        public void Extract_FileName_DecodedAsUtf8OrLatin1(byte[] name, string expected)
        {
            // The Latin-1 round trip records the name bytes as they are
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, FileEntry($"{Latin1.GetString(name)}.TXT", 25, Latin1)),
            };

            string outputDirectory = Extract(CreateVolume(directories, [PathTableEntry(RootDirectory, 1, "\0")]));

            Assert.Equal(new[] { $"{expected}.TXT" }, Entries(outputDirectory));
            Assert.Equal(ExpectedData(25), File.ReadAllBytes(Path.Combine(outputDirectory, $"{expected}.TXT")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_NamesDifferingInBytesThatAreNotUtf8_ExtractsEach()
        {
            // Both names read J�R1.TXT if each byte that is not UTF-8 is replaced
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, FileEntry("JöR1.TXT", 25, Latin1), FileEntry("JüR1.TXT", 26, Latin1)),
            };

            string outputDirectory = Extract(CreateVolume(directories, [PathTableEntry(RootDirectory, 1, "\0")]));

            Assert.Equal(new[] { "JöR1.TXT", "JüR1.TXT" }, Entries(outputDirectory));
            Assert.Equal(ExpectedData(25), File.ReadAllBytes(Path.Combine(outputDirectory, "JöR1.TXT")));
            Assert.Equal(ExpectedData(26), File.ReadAllBytes(Path.Combine(outputDirectory, "JüR1.TXT")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryNamesNotUtf8_DecodedAsLatin1()
        {
            // The root directory holds MÜNU at block 30, VERSTEÇT at block 31 is only recorded in the path table
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, DirectoryEntry(Latin1.GetBytes("MÜNU"), 30)),
                [30] = Listing(30, RootDirectory, FileEntry("INNER.TXT", 25)),
                [31] = Listing(31, RootDirectory, FileEntry("HIDDEN.TXT", 26)),
            };

            PathTableRecord[] pathTable = [PathTableEntry(RootDirectory, 1, "\0"), PathTableEntry(30, 1, "MÜNU", Latin1), PathTableEntry(31, 1, "VERSTEÇT", Latin1)];

            string outputDirectory = Extract(CreateVolume(directories, pathTable));

            Assert.Equal(new[] { "MÜNU", "MÜNU/INNER.TXT", "VERSTEÇT", "VERSTEÇT/HIDDEN.TXT" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_SupplementaryVolumeDescriptorWithoutJolietEscapeSequence_NamesDecodedAsPrimary()
        {
            // The enhanced volume descriptor shares the root directory of the primary volume descriptor
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, DirectoryEntry("SUB", 30), FileEntry("a_data.bin", 25)),
                [30] = Listing(30, RootDirectory, FileEntry("b_data.bin", 26)),
            };

            var volume = CreateVolume(directories, [PathTableEntry(RootDirectory, 1, "\0"), PathTableEntry(30, 1, "SUB")]);
            volume.VolumeDescriptorSet = [.. volume.VolumeDescriptorSet, EnhancedVolumeDescriptor()];

            string outputDirectory = Extract(volume);

            Assert.Equal(new[] { "SUB", "SUB/b_data.bin", "a_data.bin" }, Entries(outputDirectory));
            Assert.Equal(ExpectedData(25), File.ReadAllBytes(Path.Combine(outputDirectory, "a_data.bin")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void PrintInformation_NamesNotUtf8_PrintsLatin1Characters()
        {
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, FileEntry("JöR1.TXT", 25, Latin1)),
            };

            var volume = CreateVolume(directories, [PathTableEntry(RootDirectory, 1, "\0")]);
            var pvd = (PrimaryVolumeDescriptor)volume.VolumeDescriptorSet[0];
            pvd.VolumeIdentifier = Latin1.GetBytes("FÜR");

            var builder = new StringBuilder();
            new ISO9660(volume, CreateData()).PrintInformation(builder, recursive: false);
            string printed = builder.ToString();

            Assert.Contains("JöR1.TXT;1", printed);
            Assert.Contains("FÜR", printed);
            Assert.DoesNotContain("�", printed);
        }

        [Fact]
        public void PrintInformation_HighSierraIdentifierNotUtf8_PrintsLatin1Characters()
        {
            var volume = CreateVolume([], [PathTableEntry(RootDirectory, 1, "\0")]);
            volume.VolumeDescriptorSet = [new HighSierraPrimaryVolumeDescriptor { VolumeIdentifier = Latin1.GetBytes("FÜR") }];

            var builder = new StringBuilder();
            new ISO9660(volume, CreateData()).PrintInformation(builder, recursive: false);
            string printed = builder.ToString();

            Assert.Contains("FÜR", printed);
            Assert.DoesNotContain("�", printed);
        }

        [Fact]
        public void PrintInformation_SkeletonNamesNotUtf8_PrintsLatin1Characters()
        {
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, FileEntry("JöR1.TXT", 25, Latin1)),
            };

            var builder = new StringBuilder();
            new Skeleton(CreateVolume(directories, [PathTableEntry(RootDirectory, 1, "\0")]), CreateData()).PrintInformation(builder, recursive: false);
            string printed = builder.ToString();

            Assert.Contains("JöR1.TXT;1", printed);
            Assert.DoesNotContain("�", printed);
        }

        [Fact]
        public void PrintInformation_SupplementaryVolumeDescriptorWithoutJolietEscapeSequence_PrintsNamesAsPrimary()
        {
            var directories = new Dictionary<int, FileExtent>
            {
                [RootDirectory] = Listing(RootDirectory, RootDirectory, FileEntry("a_data.bin", 25)),
            };

            var volume = CreateVolume(directories, [PathTableEntry(RootDirectory, 1, "\0")]);
            var evd = EnhancedVolumeDescriptor();
            evd.VolumeIdentifier = Encoding.ASCII.GetBytes("ENHANCED");
            volume.VolumeDescriptorSet = [.. volume.VolumeDescriptorSet, evd];

            // The file holds a BFPK archive without files, which is printed with the path of the file
            byte[] data = CreateData();
            data.AsSpan(25 * BlockLength, BlockLength).Clear();
            Encoding.ASCII.GetBytes("BFPK").CopyTo(data, 25 * BlockLength);

            var builder = new StringBuilder();
            new ISO9660(volume, data).PrintInformation(builder, recursive: true);
            string printed = builder.ToString();

            Assert.Contains("ENHANCED", printed);
            Assert.Contains("Information for", printed);
            Assert.Equal(2, printed.Split("a_data.bin;1").Length - 1);
        }

        #region Helpers

        /// <summary>
        /// Extract a volume whose blocks are filled with the low byte of their block number into a new directory
        /// </summary>
        private static string Extract(Volume volume)
        {
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);
            new ISO9660(volume, CreateData()).Extract(outputDirectory, includeDebug: false);
            return outputDirectory;
        }

        /// <summary>
        /// Create a volume with a primary volume descriptor, its directories and one path table
        /// </summary>
        private static Volume CreateVolume(Dictionary<int, FileExtent> directories, PathTableRecord[] pathTable)
        {
            return new Volume
            {
                VolumeDescriptorSet =
                [
                    new PrimaryVolumeDescriptor
                    {
                        LogicalBlockSize = BlockLength,
                        RootDirectoryRecord = DirectoryEntry(Constants.CurrentDirectory, RootDirectory),
                    },
                ],
                PathTableGroups = [new PathTableGroup { PathTableL = pathTable }],
                DirectoryDescriptors = directories,
            };
        }

        /// <summary>
        /// Create an enhanced volume descriptor without escape sequences that shares the root directory of the primary volume descriptor
        /// </summary>
        private static SupplementaryVolumeDescriptor EnhancedVolumeDescriptor()
        {
            return new SupplementaryVolumeDescriptor
            {
                Version = 2,
                LogicalBlockSize = BlockLength,
                RootDirectoryRecord = DirectoryEntry(Constants.CurrentDirectory, RootDirectory),
            };
        }

        #endregion
    }
}
