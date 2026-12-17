using System.Text;
using SabreTools.Data.Models.ISO9660;
using SabreTools.Numerics;
using Xunit;

namespace SabreTools.Data.Extensions.Test
{
    public class ISO9660ExtensionsTests
    {
        [Fact]
        public void GetLogicalBlockSize_Generic_SectorLength()
        {
            VolumeDescriptor vd = new GenericVolumeDescriptor();
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(sectorLength, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_PVD_ValidBothEndian_ValidBlockSize_BlockSize()
        {
            VolumeDescriptor vd = new PrimaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2048, 2048)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_PVD_ValidBothEndian_InvalidBlockSize_SectorLength()
        {
            VolumeDescriptor vd = new PrimaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2352, 2352)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(4096, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_PVD_InvalidBothEndian_ValidLE_LEValue()
        {
            VolumeDescriptor vd = new PrimaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2048, -1)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_PVD_InvalidBothEndian_ValidBE_BEValue()
        {
            VolumeDescriptor vd = new PrimaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(-1, 2048)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_PVD_InvalidBothEndian_BothInvalid_SectorLength()
        {
            VolumeDescriptor vd = new PrimaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(-1, -2)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(sectorLength, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_HighSierraPVD_ValidBothEndian_ValidBlockSize_BlockSize()
        {
            VolumeDescriptor vd = new HighSierraPrimaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2048, 2048)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_HighSierraTerminator_SectorLength()
        {
            VolumeDescriptor vd = new HighSierraVolumeDescriptorSetTerminator();
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(sectorLength, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_SVD_ValidBothEndian_ValidBlockSize_BlockSize()
        {
            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2048, 2048)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_SVD_ValidBothEndian_InvalidBlockSize_SectorLength()
        {
            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2352, 2352)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(4096, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_SVD_InvalidBothEndian_ValidLE_LEValue()
        {
            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(2048, -1)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_SVD_InvalidBothEndian_ValidBE_BEValue()
        {
            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(-1, 2048)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(2048, actual);
        }

        [Fact]
        public void GetLogicalBlockSize_SVD_InvalidBothEndian_BothInvalid_SectorLength()
        {
            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                LogicalBlockSize = new BothInt16(-1, -2)
            };
            short sectorLength = 4096;
            short actual = vd.GetLogicalBlockSize(sectorLength);
            Assert.Equal(sectorLength, actual);
        }

        [Theory]
        [InlineData("0000000041115841000000000000", true)]
        [InlineData("000000004111584100000000000041410E0254455854747478740000", true)]
        [InlineData("0000000040005841000000000000", true)]
        [InlineData("000000000D555841000000000000", false)]
        [InlineData("00000000BF005841000000000000", false)]
        [InlineData("0000000041115858000000000000", false)]
        [InlineData("0000000041110041000000000000", false)]
        [InlineData("00000000411158410000000000", false)]
        [InlineData("00", false)]
        [InlineData("", false)]
        public void IsCDDA_SystemUse_ReadsCDDAAttribute(string systemUse, bool expected)
        {
            var dr = new DirectoryRecord
            {
                SystemUse = System.Convert.FromHexString(systemUse)
            };

            bool actual = dr.IsCDDA();
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void GetEncoding_PrimaryVolumeDescriptor_ReturnsFallback()
        {
            VolumeDescriptor vd = new PrimaryVolumeDescriptor();

            Encoding actual = vd.GetEncoding(Encoding.UTF8);
            Assert.Same(Encoding.UTF8, actual);
        }

        [Theory]
        // Joliet escape sequences designate UCS-2, whatever the volume identifier
        [InlineData("252F40", 1, "4344524F4D202020", true)]
        [InlineData("252F43", 1, "4344524F4D202020", true)]
        [InlineData("252F450000000000000000000000000000000000000000000000000000000000", 1, "4344524F4D202020", true)]
        // Other, incomplete or no escape sequences with a space-padded single-byte volume identifier
        [InlineData("252F46", 1, "4344524F4D202020", false)]
        [InlineData("252E45", 1, "4344524F4D202020", false)]
        [InlineData("242F45", 1, "4344524F4D202020", false)]
        [InlineData("252F", 1, "4344524F4D202020", false)]
        [InlineData("", 1, "4344524F4D202020", false)]
        // Zeroed escape sequences: the volume identifier and the version decide
        [InlineData("000000", 1, "004300440052004F004D0020", true)]
        [InlineData("000000", 1, "20200043", true)]
        [InlineData("000000", 1, "4E414D4520200000", false)]
        [InlineData("000000", 1, "4100432020202020", false)]
        [InlineData("000000", 1, "4120204100000000", true)]
        [InlineData("000000", 1, "4142434445464748", true)]
        [InlineData("000000", 2, "4142434445464748", false)]
        [InlineData("000000", 2, "004300440052004F004D0020", true)]
        [InlineData("000000", 1, "4344202020", false)]
        public void GetEncoding_SupplementaryVolumeDescriptor_DetectsUcs2(string escapeSequences, byte version, string volumeIdentifier, bool expected)
        {
            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                Version = version,
                EscapeSequences = System.Convert.FromHexString(escapeSequences),
                VolumeIdentifier = System.Convert.FromHexString(volumeIdentifier),
            };

            Encoding actual = vd.GetEncoding(Encoding.UTF8);
            Assert.Same(expected ? Encoding.BigEndianUnicode : Encoding.UTF8, actual);
        }

        [Theory]
        // A UCS-2 character in any of the six identifiers designates UCS-2
        [InlineData(0, "4142432020202020", true)]
        [InlineData(1, "4142432020202020", true)]
        [InlineData(2, "4142432020202020", true)]
        [InlineData(3, "4142432020202020", true)]
        [InlineData(4, "4142432020202020", true)]
        [InlineData(5, "4142432020202020", true)]
        // Single-byte spaces outside the volume identifier designate single-byte identifiers
        [InlineData(-1, "4142434445464748", false)]
        public void GetEncoding_SupplementaryVolumeDescriptor_ChecksEveryIdentifier(int ucs2Index, string volumeIdentifier, bool expected)
        {
            byte[][] identifiers = new byte[6][];
            for (int i = 0; i < identifiers.Length; i++)
            {
                if (i == ucs2Index)
                    identifiers[i] = System.Convert.FromHexString("0041004200430020");
                else if (i == 1)
                    identifiers[i] = System.Convert.FromHexString(volumeIdentifier);
                else
                    identifiers[i] = System.Convert.FromHexString("4142432020202020");
            }

            VolumeDescriptor vd = new SupplementaryVolumeDescriptor
            {
                Version = 1,
                EscapeSequences = new byte[32],
                SystemIdentifier = identifiers[0],
                VolumeIdentifier = identifiers[1],
                VolumeSetIdentifier = identifiers[2],
                PublisherIdentifier = identifiers[3],
                DataPreparerIdentifier = identifiers[4],
                ApplicationIdentifier = identifiers[5],
            };

            Encoding actual = vd.GetEncoding(Encoding.UTF8);
            Assert.Same(expected ? Encoding.BigEndianUnicode : Encoding.UTF8, actual);
        }
    }
}
