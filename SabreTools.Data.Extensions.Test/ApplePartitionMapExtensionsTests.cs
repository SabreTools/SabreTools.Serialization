using System.Text;
using SabreTools.Data.Models.ApplePartitionMap;
using Xunit;

namespace SabreTools.Data.Extensions.Test
{
    public class ApplePartitionMapExtensionsTests
    {
        [Theory]
        [InlineData("", "")]
        [InlineData("Apple_HFS", "Apple_HFS")]
        [InlineData("Apple_HFS\0Apple_Free", "Apple_HFS")]
        [InlineData("Apple_partition_map_with_32_char", "Apple_partition_map_with_32_char")]
        public void GetPartitionType_UpToFirstNull(string field, string expected)
        {
            var entry = new PartitionMapEntry();
            Encoding.ASCII.GetBytes(field).CopyTo(entry.PartitionType, 0);
            string actual = entry.GetPartitionType();
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData("", "")]
        [InlineData("Macintosh", "Macintosh")]
        [InlineData("Macintosh\0Apple", "Macintosh")]
        [InlineData("Partition name with 32 character", "Partition name with 32 character")]
        public void GetPartitionName_UpToFirstNull(string field, string expected)
        {
            var entry = new PartitionMapEntry();
            Encoding.ASCII.GetBytes(field).CopyTo(entry.PartitionName, 0);
            string actual = entry.GetPartitionName();
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData("", "")]
        [InlineData("68000", "68000")]
        [InlineData("68000\0PowerPC", "68000")]
        [InlineData("Processor with16", "Processor with16")]
        public void GetProcessor_UpToFirstNull(string field, string expected)
        {
            var entry = new PartitionMapEntry();
            Encoding.ASCII.GetBytes(field).CopyTo(entry.Processor, 0);
            string actual = entry.GetProcessor();
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void GetPartitionType_EmptyField_Empty()
        {
            var entry = new PartitionMapEntry { PartitionType = [] };
            string actual = entry.GetPartitionType();
            Assert.Equal(string.Empty, actual);
        }

        [Fact]
        public void GetPartitionName_EmptyField_Empty()
        {
            var entry = new PartitionMapEntry { PartitionName = [] };
            string actual = entry.GetPartitionName();
            Assert.Equal(string.Empty, actual);
        }

        [Fact]
        public void GetProcessor_EmptyField_Empty()
        {
            var entry = new PartitionMapEntry { Processor = [] };
            string actual = entry.GetProcessor();
            Assert.Equal(string.Empty, actual);
        }

        [Theory]
        [InlineData("Apple_partition_map", true)]
        [InlineData("Apple_Partition_Map", true)]
        [InlineData("Apple_patition_map", true)]
        [InlineData("Apple_HFS", false)]
        [InlineData("", false)]
        public void IsPartitionMap_SpellingsOfMacOS(string field, bool expected)
        {
            var entry = new PartitionMapEntry();
            Encoding.ASCII.GetBytes(field).CopyTo(entry.PartitionType, 0);
            bool actual = entry.IsPartitionMap();
            Assert.Equal(expected, actual);
        }
    }
}
