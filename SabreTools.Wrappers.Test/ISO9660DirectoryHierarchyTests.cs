using System.Collections.Generic;
using System.IO;
using System.Text;
using SabreTools.Data.Models.ISO9660;
using SabreTools.Numerics;
using Xunit;
using static SabreTools.Wrappers.Test.ISO9660ModelBuilder;

namespace SabreTools.Wrappers.Test
{
    public class ISO9660DirectoryHierarchyTests
    {
        /// <summary>
        /// Block of the root directory of the primary volume descriptor
        /// </summary>
        private const int PrimaryRootDirectory = 20;

        /// <summary>
        /// Block of the root directory of the supplementary volume descriptor
        /// </summary>
        private const int SupplementaryRootDirectory = 21;

        /// <summary>
        /// Encoding of the identifiers in the supplementary volume descriptor
        /// </summary>
        private static readonly Encoding Unicode = Encoding.BigEndianUnicode;

        [Fact]
        public void Extract_DirectoryWithFilesOfEarlierHierarchy_IsNotCreated()
        {
            // The supplementary volume descriptor is extracted first, it records BGM as Background music and INTRO as Intro
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30)),
                [30] = Listing(30, PrimaryRootDirectory, DirectoryEntry("INTRO", 31)),
                [31] = Listing(31, 30, FileEntry("START.WAV", 41)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Background music", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, DirectoryEntry("Intro", 33, Unicode)),
                [33] = Listing(33, 32, FileEntry("Start.wav", 41, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "Background music", "Background music/Intro", "Background music/Intro/Start.wav" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithOtherFile_IsCreated()
        {
            // EXTRA.TXT is only recorded in the primary volume descriptor
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("EXTRA.TXT", 42), FileEntry("THEME.WAV", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Background music", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Theme.wav", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/EXTRA.TXT", "Background music", "Background music/Theme.wav" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyDirectory_IsCreated()
        {
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("EMPTY", 30)),
                [30] = Listing(30, PrimaryRootDirectory),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Empty folder", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "EMPTY", "Empty folder" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoriesSharingFilesInOneHierarchy_CreatesEach()
        {
            // A and B list the same files
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("A", 30), DirectoryEntry("B", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("FILE.TXT", 40)),
            };

            var volume = CreateVolume(directories);
            volume.VolumeDescriptorSet = [volume.VolumeDescriptorSet[0]];

            string outputDirectory = Extract(new ISO9660(volume, CreateData()));

            Assert.Equal(new[] { "A", "A/FILE.TXT", "B", "B/FILE.TXT" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyFileSharingLocationInOneHierarchy_ExtractsEach()
        {
            // EMPTY.TXT is recorded with the location of README.TXT
            var emptyFile = FileEntry("EMPTY.TXT", 40);
            emptyFile.ExtentLength = 0;
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, emptyFile, FileEntry("README.TXT", 40)),
            };

            var volume = CreateVolume(directories);
            volume.VolumeDescriptorSet = [volume.VolumeDescriptorSet[0]];

            string outputDirectory = Extract(new ISO9660(volume, CreateData()));

            Assert.Equal(new[] { "EMPTY.TXT", "README.TXT" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileRecordedTwiceInOneHierarchy_IsExtractedOnce()
        {
            // The root directory lists README.TXT twice
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, FileEntry("README.TXT", 40), FileEntry("README.TXT", 40)),
            };

            var volume = CreateVolume(directories);
            volume.VolumeDescriptorSet = [volume.VolumeDescriptorSet[0]];

            string outputDirectory = Extract(new ISO9660(volume, CreateData()));

            Assert.Equal(new[] { "README.TXT" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyFileSharingLocationInEarlierHierarchy_IsNotExtractedAgain()
        {
            // Both volume descriptors record an empty file with the location of the file after it
            var emptyFile = FileEntry("EMPTY.TXT", 40);
            emptyFile.ExtentLength = 0;
            var unicodeEmptyFile = FileEntry("Empty file.txt", 40, Unicode);
            unicodeEmptyFile.ExtentLength = 0;
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, emptyFile, FileEntry("README.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, unicodeEmptyFile, FileEntry("Read me.txt", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "Empty file.txt", "Read me.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyFileSharingLocationWithInterleavedFile_IsExtracted()
        {
            // EMPTY.TXT is recorded with the location of MOVIE.STR
            var emptyFile = FileEntry("EMPTY.TXT", 40);
            emptyFile.ExtentLength = 0;
            var interleavedFile = FileEntry("MOVIE.STR", 40);
            interleavedFile.FileUnitSize = 1;
            interleavedFile.InterleaveGapSize = 1;
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MOVIES", 30)),
                [30] = Listing(30, PrimaryRootDirectory, emptyFile, interleavedFile),
            };

            var volume = CreateVolume(directories);
            volume.VolumeDescriptorSet = [volume.VolumeDescriptorSet[0]];

            string outputDirectory = Extract(new ISO9660(volume, CreateData()));

            Assert.True(File.Exists(Path.Combine(outputDirectory, "MOVIES", "EMPTY.TXT")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileSharingLocationWithEmptyFileOfEarlierHierarchy_IsExtracted()
        {
            // As genisoimage records a file hidden from the Joliet directories, HIDDEN.TXT is only recorded in the
            // primary volume descriptor and the empty file before it has its location
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("DOCS", 30)),
                [30] = Listing(30, PrimaryRootDirectory, EmptyFileEntry("EMPTY.TXT", 40), FileEntry("HIDDEN.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Documents", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, EmptyFileEntry("Empty file.txt", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "DOCS", "DOCS/HIDDEN.TXT", "Documents", "Documents/Empty file.txt" }, Entries(outputDirectory));
            Assert.Equal(ExpectedData(40), File.ReadAllBytes(Path.Combine(outputDirectory, "DOCS", "HIDDEN.TXT")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_FileBeforeEmptyFileOfSameLocationInEarlierHierarchy_IsNotExtractedAgain()
        {
            // As genisoimage records them, the empty file a.txt has the location of B.txt, which comes first in the
            // supplementary volume descriptor
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, EmptyFileEntry("A.TXT", 40), FileEntry("B.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, FileEntry("B.txt", 40, Unicode), EmptyFileEntry("a.txt", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "B.txt", "a.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyFileSharingLocationWithFileOfEarlierHierarchy_IsExtracted()
        {
            // As genisoimage records an empty file hidden from the Joliet directories, A.TXT is only recorded in the
            // primary volume descriptor and has the location of the file after it
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, EmptyFileEntry("A.TXT", 40), FileEntry("B.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, FileEntry("b.txt", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "A.TXT", "b.txt" }, Entries(outputDirectory));
            Assert.Empty(File.ReadAllBytes(Path.Combine(outputDirectory, "A.TXT")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithEmptyFileSharingLocationWithFileOfEarlierHierarchy_IsCreated()
        {
            // As genisoimage records an empty file hidden from the Joliet directories, EMPTY.TXT is only recorded in
            // the primary volume descriptor and has the location of the file after it
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("DOCS", 30)),
                [30] = Listing(30, PrimaryRootDirectory, EmptyFileEntry("EMPTY.TXT", 40), FileEntry("README.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Documents", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Read me.txt", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "DOCS", "DOCS/EMPTY.TXT", "Documents", "Documents/Read me.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_AssociatedFileOfFileSharingLocationWithEmptyFileOfEarlierHierarchy_IsExtracted()
        {
            // HIDDEN is only recorded in the primary volume descriptor, the empty files and empty associated files
            // have its location
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory,
                    EmptyFileEntry("EMPTY", 40, flags: FileFlags.ASSOCIATED_FILE), EmptyFileEntry("EMPTY", 40),
                    EmptyFileEntry("HIDDEN", 40, flags: FileFlags.ASSOCIATED_FILE), FileEntry("HIDDEN", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory,
                    EmptyFileEntry("Empty file", 40, Unicode, FileFlags.ASSOCIATED_FILE), EmptyFileEntry("Empty file", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "Empty file", "Empty file.associated", "HIDDEN", "HIDDEN.associated" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_InterleavedFileWithoutFileUnitSizeSharingLocationWithEmptyFileOfEarlierHierarchy_IsNotExtracted()
        {
            // MOVIE.STR is only recorded in the primary volume descriptor, the empty file before it has its location
            var interleavedFile = FileEntry("MOVIE.STR", 40);
            interleavedFile.InterleaveGapSize = 1;
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, EmptyFileEntry("EMPTY.TXT", 40), interleavedFile),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, EmptyFileEntry("Empty file.txt", 40, Unicode)),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);

            Assert.False(iso.Extract(outputDirectory, includeDebug: false));
            Assert.Equal(new[] { "Empty file.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithInterleavedFileWithoutFileUnitSizeOfEarlierHierarchy_IsNotCreated()
        {
            // Both volume descriptors record an empty file with the location of the interleaved file after it
            var interleavedFile = FileEntry("MOVIE.STR", 40);
            interleavedFile.InterleaveGapSize = 1;
            var unicodeInterleavedFile = FileEntry("Movie.str", 40, Unicode);
            unicodeInterleavedFile.InterleaveGapSize = 1;
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MOVIES", 30)),
                [30] = Listing(30, PrimaryRootDirectory, EmptyFileEntry("EMPTY.TXT", 40), interleavedFile),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Movies", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, EmptyFileEntry("Empty file.txt", 40, Unicode), unicodeInterleavedFile),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);

            Assert.False(iso.Extract(outputDirectory, includeDebug: false));
            Assert.Equal(new[] { "Movies", "Movies/Empty file.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_EmptyFileAfterInterleavedFileWithoutFileUnitSizeSharingLocationWithEmptyFileOfEarlierHierarchy_IsNotExtractedAgain()
        {
            // Both volume descriptors record the empty file, the primary volume descriptor records it after the
            // interleaved file of its location
            var interleavedFile = FileEntry("A.STR", 40);
            interleavedFile.InterleaveGapSize = 1;
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, interleavedFile, EmptyFileEntry("EMPTY.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, EmptyFileEntry("Empty file.txt", 40, Unicode)),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);

            Assert.False(iso.Extract(outputDirectory, includeDebug: false));
            Assert.Equal(new[] { "Empty file.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_AmbiguousDirectoryLocation_IsCreated()
        {
            // The big-endian location of BGM points to block 31, which holds EXTRA.WAV
            var bgm = DirectoryEntry("BGM", 30);
            bgm.ExtentLocation = new BothInt32(30, 31);
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, bgm),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40)),
                [31] = Listing(31, PrimaryRootDirectory, FileEntry("EXTRA.WAV", 41)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Background music", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Theme.wav", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/EXTRA.WAV", "Background music", "Background music/Theme.wav" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData(30, 50)]
        [InlineData(50, 30)]
        public void Extract_AmbiguousDirectoryLocationWithOneDirectory_ReturnsTrue(int littleEndian, int bigEndian)
        {
            // Block 50 holds no directory
            var bgm = DirectoryEntry("BGM", 30);
            bgm.ExtentLocation = new BothInt32(littleEndian, bigEndian);
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, bgm),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/THEME.WAV" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData(50, 50)]
        [InlineData(50, 51)]
        public void Extract_DirectoryLocationWithoutDirectory_ReturnsFalse(int littleEndian, int bigEndian)
        {
            // Blocks 50 and 51 hold no directory
            var bgm = DirectoryEntry("BGM", 50);
            bgm.ExtentLocation = new BothInt32(littleEndian, bigEndian);
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, bgm, FileEntry("THEME.WAV", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);

            Assert.False(iso.Extract(outputDirectory, includeDebug: false));
            Assert.Equal(new[] { "BGM", "THEME.WAV" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryOnlyInPathTableWithFilesOfEarlierHierarchy_IsNotCreated()
        {
            // The root directory of the primary volume descriptor does not hold HIDDEN at block 30
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("FILE.TXT", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Hidden files", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("File.txt", 40, Unicode)),
            };

            var volume = CreateVolume(directories);
            volume.PathTableGroups = [new PathTableGroup { PathTableL = [PathTableEntry(PrimaryRootDirectory, 1, "\0"), PathTableEntry(30, 1, "HIDDEN")] }];

            string outputDirectory = Extract(new ISO9660(volume, CreateData()));

            Assert.Equal(new[] { "Hidden files", "Hidden files/File.txt" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithAssociatedFileOfEarlierHierarchy_IsCreated()
        {
            // The supplementary volume descriptor records the associated file of README as the file Read me in resource.frk
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MACAPP", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("README", 41, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Mac application", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Read me", 40, Unicode), DirectoryEntry("resource.frk", 33, Unicode)),
                [33] = Listing(33, 32, FileEntry("Read me", 41, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.True(Directory.Exists(Path.Combine(outputDirectory, "MACAPP")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithFileBeforeAssociatedFileOfEarlierHierarchy_IsCreated()
        {
            // ICON comes before the associated file of README, the supplementary volume descriptor records all three
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MACAPP", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("ICON", 42), FileEntry("README", 41, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Mac application", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Icon", 42, Unicode), FileEntry("Read me", 40, Unicode), DirectoryEntry("resource.frk", 33, Unicode)),
                [33] = Listing(33, 32, FileEntry("Read me", 41, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.True(Directory.Exists(Path.Combine(outputDirectory, "MACAPP")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithAssociatedFileWrittenFromEarlierHierarchy_IsNotCreated()
        {
            // The supplementary volume descriptor records the associated file of README as the associated file of Read me
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MACAPP", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("README", 41, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Mac application", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Read me", 41, Unicode, flags: FileFlags.ASSOCIATED_FILE), FileEntry("Read me", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "Mac application", "Mac application/Read me", "Mac application/Read me.associated" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithAssociatedFileRecordedTwice_IsCreated()
        {
            // The primary volume descriptor records the associated file of README twice
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MACAPP", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("README", 41, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 41, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Mac application", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Read me", 41, Unicode, flags: FileFlags.ASSOCIATED_FILE), FileEntry("Read me", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.True(Directory.Exists(Path.Combine(outputDirectory, "MACAPP")));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryWithAssociatedFilesWithoutTheirFiles_IsNotCreated()
        {
            // ICON and TRASH only have an associated file, the associated file of README follows ICON and TRASH is the last record
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("MACAPP", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("ICON", 42, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 41, flags: FileFlags.ASSOCIATED_FILE), FileEntry("README", 40), FileEntry("TRASH", 43, flags: FileFlags.ASSOCIATED_FILE)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Mac application", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Icon", 42, Unicode, flags: FileFlags.ASSOCIATED_FILE), FileEntry("Read me", 41, Unicode, flags: FileFlags.ASSOCIATED_FILE), FileEntry("Read me", 40, Unicode), FileEntry("Trash", 43, Unicode, flags: FileFlags.ASSOCIATED_FILE)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "Mac application", "Mac application/Icon.associated", "Mac application/Read me", "Mac application/Read me.associated", "Mac application/Trash.associated" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryRecordingItself_IsCreated()
        {
            // BGM records itself as LOOP_BACK_TO_BGM
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40), DirectoryEntry("LOOP_BACK_TO_BGM", 30)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Background music", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Theme.wav", 40, Unicode)),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/LOOP_BACK_TO_BGM", "Background music", "Background music/Theme.wav" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Theory]
        [InlineData(31, 31)]
        [InlineData(30, 30)]
        [InlineData(PrimaryRootDirectory, PrimaryRootDirectory)]
        [InlineData(30, 50)]
        [InlineData(50, 30)]
        [InlineData(31, 30)]
        public void Extract_DirectoryRecordingOpenDirectory_IsExtractedOnce(int littleEndian, int bigEndian)
        {
            // INTRO records itself, BGM or the root directory as LOOP, block 50 holds no directory
            var loop = DirectoryEntry("LOOP", 30);
            loop.ExtentLocation = new BothInt32(littleEndian, bigEndian);
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30), FileEntry("README.TXT", 40)),
                [30] = Listing(30, PrimaryRootDirectory, DirectoryEntry("INTRO", 31), FileEntry("THEME.WAV", 41)),
                [31] = Listing(31, 30, FileEntry("A.WAV", 42), loop, FileEntry("Z.WAV", 43)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/INTRO", "BGM/INTRO/A.WAV", "BGM/INTRO/LOOP", "BGM/INTRO/Z.WAV", "BGM/THEME.WAV", "README.TXT" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoriesRecordingEachOther_ExtractsEachOnce()
        {
            // BGM and SFX are recorded in the root directory and in each other
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30), DirectoryEntry("SFX", 31)),
                [30] = Listing(30, PrimaryRootDirectory, DirectoryEntry("SFX", 31), FileEntry("THEME.WAV", 40)),
                [31] = Listing(31, PrimaryRootDirectory, DirectoryEntry("BGM", 30), FileEntry("JUMP.WAV", 41)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/SFX", "BGM/SFX/BGM", "BGM/SFX/JUMP.WAV", "BGM/THEME.WAV", "SFX" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_LoopAgain_CreatesTheSameEntries()
        {
            // BGM and MUSIC are the same directory, SFX records itself as LOOP
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30), DirectoryEntry("MUSIC", 30), DirectoryEntry("SFX", 31)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40)),
                [31] = Listing(31, PrimaryRootDirectory, DirectoryEntry("LOOP", 31)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());
            string firstOutputDirectory = Extract(iso);
            string secondOutputDirectory = Extract(iso);

            Assert.Equal(new[] { "BGM", "BGM/THEME.WAV", "MUSIC", "MUSIC/THEME.WAV", "SFX", "SFX/LOOP" }, Entries(firstOutputDirectory));
            Assert.Equal(Entries(firstOutputDirectory), Entries(secondOutputDirectory));
            Directory.Delete(firstOutputDirectory, recursive: true);
            Directory.Delete(secondOutputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_DirectoryRecordedTwice_IsExtractedTwice()
        {
            // BGM and MUSIC are the same directory, and neither is recorded in the other
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30), DirectoryEntry("MUSIC", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            string outputDirectory = Extract(new ISO9660(CreateVolume(directories), CreateData()));

            Assert.Equal(new[] { "BGM", "BGM/THEME.WAV", "MUSIC", "MUSIC/THEME.WAV" }, Entries(outputDirectory));
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_AfterException_ExtractsAllDirectories()
        {
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());

            // The directory BGM cannot be created, as a file has its name
            string blockedOutputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(blockedOutputDirectory);
            File.WriteAllText(Path.Combine(blockedOutputDirectory, "BGM"), string.Empty);
            Assert.ThrowsAny<IOException>(() => iso.Extract(blockedOutputDirectory, includeDebug: false));

            string outputDirectory = Extract(iso);

            Assert.Equal(new[] { "BGM", "BGM/THEME.WAV" }, Entries(outputDirectory));
            Directory.Delete(blockedOutputDirectory, recursive: true);
            Directory.Delete(outputDirectory, recursive: true);
        }

        [Fact]
        public void Extract_Again_CreatesTheSameDirectories()
        {
            var directories = new Dictionary<int, FileExtent>
            {
                [PrimaryRootDirectory] = Listing(PrimaryRootDirectory, PrimaryRootDirectory, DirectoryEntry("BGM", 30)),
                [30] = Listing(30, PrimaryRootDirectory, FileEntry("THEME.WAV", 40)),
                [SupplementaryRootDirectory] = Listing(SupplementaryRootDirectory, SupplementaryRootDirectory, DirectoryEntry("Background music", 32, Unicode)),
                [32] = Listing(32, SupplementaryRootDirectory, FileEntry("Theme.wav", 40, Unicode)),
            };

            var iso = new ISO9660(CreateVolume(directories), CreateData());
            string firstOutputDirectory = Extract(iso);
            string secondOutputDirectory = Extract(iso);

            Assert.Equal(new[] { "Background music", "Background music/Theme.wav" }, Entries(firstOutputDirectory));
            Assert.Equal(Entries(firstOutputDirectory), Entries(secondOutputDirectory));
            Directory.Delete(firstOutputDirectory, recursive: true);
            Directory.Delete(secondOutputDirectory, recursive: true);
        }

        #region Helpers

        /// <summary>
        /// Extract a volume into a new directory
        /// </summary>
        private static string Extract(ISO9660 iso)
        {
            string outputDirectory = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            Directory.CreateDirectory(outputDirectory);
            Assert.True(iso.Extract(outputDirectory, includeDebug: false));
            return outputDirectory;
        }

        /// <summary>
        /// Create a volume with a primary and a supplementary volume descriptor and their directories
        /// </summary>
        private static Volume CreateVolume(Dictionary<int, FileExtent> directories)
        {
            return new Volume
            {
                VolumeDescriptorSet =
                [
                    new PrimaryVolumeDescriptor
                    {
                        LogicalBlockSize = BlockLength,
                        RootDirectoryRecord = DirectoryEntry(Constants.CurrentDirectory, PrimaryRootDirectory),
                    },
                    new SupplementaryVolumeDescriptor
                    {
                        LogicalBlockSize = BlockLength,
                        RootDirectoryRecord = DirectoryEntry(Constants.CurrentDirectory, SupplementaryRootDirectory),
                    },
                ],
                PathTableGroups = [],
                DirectoryDescriptors = directories,
            };
        }

        /// <summary>
        /// Directory record of an empty file
        /// </summary>
        private static DirectoryRecord EmptyFileEntry(string name, int location, Encoding? encoding = null, FileFlags flags = 0)
        {
            var record = FileEntry(name, location, encoding, flags);
            record.ExtentLength = 0;
            return record;
        }

        #endregion
    }
}
