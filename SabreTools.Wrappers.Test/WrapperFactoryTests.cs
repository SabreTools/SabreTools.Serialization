using System;
using System.IO;
using System.Linq;
using SabreTools.Data.Models.XDVDFS;
using SabreTools.Serialization.Readers.Test;
using Xunit;

namespace SabreTools.Wrappers.Test
{
    public class WrapperFactoryTests
    {
        [Fact]
        public void ISO9660_XDVDFSImage_XDVDFS()
        {
            Stream data = new MemoryStream(CreateXDVDFSImage());
            var actual = WrapperFactory.CreateWrapper(WrapperType.ISO9660, data);
            Assert.IsType<XDVDFS>(actual);
        }

        [Fact]
        public void ISO9660_XDVDFSImageWithISO9660Descriptor_XDVDFS()
        {
            byte[] image = CreateXDVDFSImage();
            WriteISO9660DescriptorsWithoutRoot(image);

            Stream data = new MemoryStream(image);
            var actual = WrapperFactory.CreateWrapper(WrapperType.ISO9660, data);
            Assert.IsType<XDVDFS>(actual);
        }

        [Fact]
        public void ISO9660_XDVDFSImageStartingWithGameCubeTitleType_XDVDFS()
        {
            byte[] image = CreateXDVDFSImage();

            // The reserved area of a game partition is filler, whose first byte can be read as a GameCube game ID
            image[0] = (byte)'D';

            Stream data = new MemoryStream(image);
            var actual = WrapperFactory.CreateWrapper(WrapperType.ISO9660, data);
            Assert.IsType<XDVDFS>(actual);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void DiscImage_HFSPlusImage_HFSPlus(bool hfsx)
        {
            // An HFS Plus or HFSX volume without an Apple Partition Map
            Stream data = new MemoryStream(HFSPlusImageBuilder.Build(hfsx));
            var actual = WrapperFactory.CreateDiscImageWrapper(data);
            Assert.IsType<HFSPlus>(actual);
        }

        [Fact]
        public void DiscImage_HFSWrapperImage_HFS()
        {
            // An HFS volume with an HFS Plus volume embedded in it is an HFS volume
            Stream data = new MemoryStream(HFSPlusImageBuilder.BuildWrapped(HFSPlusImageBuilder.Build()));
            var actual = WrapperFactory.CreateDiscImageWrapper(data);
            Assert.IsType<HFS>(actual);
        }

        [Fact]
        public void DiscImage_ISO9660AndHFSPlusImage_ISO9660()
        {
            // A disc with an ISO9660 file system and an HFS Plus volume, whose 22528 bytes end before the block 16 of the volume descriptor
            byte[] image = ISO9660ImageBuilder.BuildImage(ISO9660ImageBuilder.RootDirectory + 1);
            HFSPlusImageBuilder.Build().CopyTo(image, 0);
            Assert.NotNull(HFSPlus.Create(new MemoryStream(image)));

            var actual = WrapperFactory.CreateDiscImageWrapper(new MemoryStream(image));

            Assert.IsType<ISO9660>(actual);
        }

        [Fact]
        public void CDROM_XDVDFSImageWithISO9660Descriptor_XDVDFSDiscImage()
        {
            // The data of the only file is recorded after the root directory and ends in its second sector
            byte[] fileData = [.. Enumerable.Range(0, 3000).Select(i => (byte)(i % 251))];
            byte[] image = [.. CreateXDVDFSImage(), .. fileData, .. new byte[(2 * Constants.SectorSize) - fileData.Length]];
            WriteISO9660DescriptorsWithoutRoot(image);

            var stream = new MemoryStream(image);
            stream.Position = RootDirectory * Constants.SectorSize;
            Serialization.Writers.XDVDFS.SerializeDirectoryRecord(stream, XDVDFSTests.FileRecord("DATA.BIN", RootDirectory + 1, (uint)fileData.Length));

            Stream data = new MemoryStream(HFSImageBuilder.ToRawSectors(image));
            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, data);
            var xdvdfsDiscImage = Assert.IsType<XDVDFSDiscImage>(actual);

            string output = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
            try
            {
                Directory.CreateDirectory(output);
                Assert.True(xdvdfsDiscImage.Extract(output, false));
                Assert.Equal(fileData, File.ReadAllBytes(Path.Combine(output, "DATA.BIN")));
            }
            finally
            {
                if (Directory.Exists(output))
                    Directory.Delete(output, true);
            }
        }

        [Fact]
        public void CDROM_ISO9660AndXDVDFSImage_CDROM()
        {
            // The volume descriptors and the root directory of ISO9660 are in the reserved area of the XDVDFS volume
            byte[] image = CreateXDVDFSImage();
            ISO9660ImageBuilder.BuildImage(Constants.ReservedSectors).CopyTo(image, 0);
            byte[] rawSectors = HFSImageBuilder.ToRawSectors(image);
            Assert.NotNull(XDVDFSDiscImage.Create(new MemoryStream(rawSectors)));

            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(rawSectors));
            Assert.IsType<CDROM>(actual);
        }

        [Fact]
        public void CDROM_PCEngineAndXDVDFSImage_PCEngineCDROM()
        {
            // The header of a PC Engine disc is in the reserved area of the XDVDFS volume
            byte[] image = CreateXDVDFSImage();
            Data.Models.PCEngineCDROM.Constants.MagicBytes.CopyTo(image, 0);
            byte[] rawSectors = HFSImageBuilder.ToRawSectors(image);
            Assert.NotNull(XDVDFSDiscImage.Create(new MemoryStream(rawSectors)));

            var actual = WrapperFactory.CreateWrapper(WrapperType.CDROM, new MemoryStream(rawSectors));
            Assert.IsType<PCEngineCDROM>(actual);
        }

        #region Helpers

        /// <summary>
        /// Sector of the root directory
        /// </summary>
        private const uint RootDirectory = 33;

        /// <summary>
        /// Create an XDVDFS image with an empty reserved area and an empty root directory
        /// </summary>
        private static byte[] CreateXDVDFSImage()
        {
            byte[] image = new byte[(RootDirectory + 1) * Constants.SectorSize];

            var stream = new MemoryStream(image);
            stream.Position = Constants.ReservedSectors * Constants.SectorSize;
            Serialization.Writers.XDVDFS.SerializeVolumeDescriptor(stream, new VolumeDescriptor
            {
                StartSignature = Constants.VolumeDescriptorMagic,
                RootOffset = RootDirectory,
                RootSize = Constants.SectorSize,
                EndSignature = Constants.VolumeDescriptorMagic,
            });

            image.AsSpan((int)RootDirectory * Constants.SectorSize, Constants.SectorSize).Fill(0xFF);
            return image;
        }

        /// <summary>
        /// Write a primary volume descriptor with a logical block size of 2048 but without a root directory,
        /// followed by the set terminator, as extract-xiso writes them
        /// </summary>
        private static void WriteISO9660DescriptorsWithoutRoot(byte[] image)
        {
            WriteISO9660Descriptor(image, 16, 0x01);
            image[(16 * Constants.SectorSize) + 129] = 0x08;
            image[(16 * Constants.SectorSize) + 130] = 0x08;
            WriteISO9660Descriptor(image, 17, 0xFF);
        }

        /// <summary>
        /// Write the type, standard identifier and version of an ISO9660 volume descriptor to a sector
        /// </summary>
        private static void WriteISO9660Descriptor(byte[] image, int sector, byte type)
        {
            int offset = sector * Constants.SectorSize;
            image[offset] = type;
            Data.Models.ISO9660.Constants.StandardIdentifier.CopyTo(image, offset + 1);
            image[offset + 6] = 0x01;
        }

        #endregion
    }
}
