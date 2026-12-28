using System;
using System.Buffers.Binary;
using System.IO;
using System.Linq;
using System.Text;
using SabreTools.Data.Models.XDVDFS;
using Xunit;

namespace SabreTools.Serialization.Readers.Test
{
    public class XDVDFSTests
    {
        [Fact]
        public void NullArray_Null()
        {
            byte[]? data = null;
            int offset = 0;
            var deserializer = new XDVDFS();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyArray_Null()
        {
            byte[]? data = [];
            int offset = 0;
            var deserializer = new XDVDFS();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidArray_Null()
        {
            byte[]? data = [.. Enumerable.Repeat<byte>(0xFF, 1024)];
            int offset = 0;
            var deserializer = new XDVDFS();

            var actual = deserializer.Deserialize(data, offset);
            Assert.Null(actual);
        }

        [Fact]
        public void NullStream_Null()
        {
            Stream? data = null;
            var deserializer = new XDVDFS();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyStream_Null()
        {
            Stream? data = new MemoryStream([]);
            var deserializer = new XDVDFS();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void InvalidStream_Null()
        {
            Stream? data = new MemoryStream([.. Enumerable.Repeat<byte>(0xFF, 1024)]);
            var deserializer = new XDVDFS();

            var actual = deserializer.Deserialize(data);
            Assert.Null(actual);
        }

        [Fact]
        public void EmptyRootDirectory_Null()
        {
            var actual = new XDVDFS().Deserialize(new MemoryStream(CreateImage(rootSize: 0)));
            Assert.Null(actual);
        }

        [Fact]
        public void DirectoryLoop_ParsesEachDirectoryOnce()
        {
            var actual = new XDVDFS().Deserialize(new MemoryStream(CreateImage(rootSize: 20)));

            Assert.NotNull(actual);
            Assert.Equal([34u, 35u], actual.DirectoryDescriptors.Keys.Order());
            Assert.Equal(35u, Assert.Single(actual.DirectoryDescriptors[34].DirectoryRecords).ExtentOffset);
            Assert.Equal(34u, Assert.Single(actual.DirectoryDescriptors[35].DirectoryRecords).ExtentOffset);
        }

        /// <summary>
        /// Create an image whose root directory is also recorded in its subdirectory
        /// </summary>
        private static byte[] CreateImage(uint rootSize)
        {
            byte[] data = new byte[36 * Constants.SectorSize];
            Encoding.ASCII.GetBytes(Constants.VolumeDescriptorSignature).CopyTo(data, 32 * Constants.SectorSize);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan((32 * Constants.SectorSize) + 20), 34);
            BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan((32 * Constants.SectorSize) + 24), rootSize);
            WriteDirectory(data, 34, "SUB", 35);
            WriteDirectory(data, 35, "LOOP", 34);
            return data;
        }

        /// <summary>
        /// Write a 20-byte directory with one subdirectory to the given sector
        /// </summary>
        private static void WriteDirectory(byte[] data, int sector, string name, uint subdirectory)
        {
            var directory = data.AsSpan(sector * Constants.SectorSize, Constants.SectorSize);
            directory.Fill(0xFF);
            directory[..4].Clear();
            BinaryPrimitives.WriteUInt32LittleEndian(directory[4..], subdirectory);
            BinaryPrimitives.WriteUInt32LittleEndian(directory[8..], 20);
            directory[12] = (byte)FileFlags.DIRECTORY;
            directory[13] = (byte)name.Length;
            Encoding.ASCII.GetBytes(name).CopyTo(directory[14..]);
        }
    }
}
