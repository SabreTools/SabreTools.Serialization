using System;
using System.IO;
using SabreTools.Data.Models.CDROM;
using Xunit;

namespace SabreTools.Data.Extensions.Test
{
    public class CDROMExtensionsTests
    {
        [Theory]
        [InlineData(new byte[0], SectorMode.UNKNOWN)]
        [InlineData(new byte[] { 0x00 }, SectorMode.MODE0)]
        [InlineData(new byte[] { 0x01 }, SectorMode.MODE1)]
        [InlineData(new byte[] { 0x02 }, SectorMode.UNKNOWN)]
        [InlineData(new byte[] { 0x02, 0x00, 0x00, 0x00 }, SectorMode.MODE2_FORM1)]
        [InlineData(new byte[] { 0x02, 0x00, 0x00, 0x20 }, SectorMode.MODE2_FORM2)]
        [InlineData(new byte[] { 0x03 }, SectorMode.UNKNOWN)]
        public void GetSectorModeTest(byte[] bytes, SectorMode expected)
        {
            var stream = new MemoryStream(bytes);
            SectorMode actual = stream.GetSectorMode();
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData(SectorMode.UNKNOWN, 2336)]
        [InlineData(SectorMode.MODE0, 2336)]
        [InlineData(SectorMode.MODE1, 2048)]
        [InlineData(SectorMode.MODE2, 2336)]
        [InlineData(SectorMode.MODE2_FORM1, 2048)]
        [InlineData(SectorMode.MODE2_FORM2, 2324)]
        public void GetUserDataSizeTest(SectorMode mode, long expected)
        {
            long actual = mode.GetUserDataSize();
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData(SectorMode.UNKNOWN, 2064)]
        [InlineData(SectorMode.MODE0, 2064)]
        [InlineData(SectorMode.MODE1, 2064)]
        [InlineData(SectorMode.MODE2, 2064)]
        [InlineData(SectorMode.MODE2_FORM1, 2072)]
        [InlineData(SectorMode.MODE2_FORM2, 2072)]
        public void GetUserDataEndTest(SectorMode mode, long expected)
        {
            long actual = mode.GetUserDataEnd();
            Assert.Equal(expected, actual);
        }

        [Theory]
        [InlineData(SectorMode.UNKNOWN, 16)]
        [InlineData(SectorMode.MODE0, 16)]
        [InlineData(SectorMode.MODE1, 16)]
        [InlineData(SectorMode.MODE2, 16)]
        [InlineData(SectorMode.MODE2_FORM1, 24)]
        [InlineData(SectorMode.MODE2_FORM2, 24)]
        public void GetUserDataStart(SectorMode mode, long expected)
        {
            long actual = mode.GetUserDataStart();
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void UserDataStreamMode2ToMode1ReadTest()
        {
            byte[] data = CreateSectors(0x02, 0x01, 0x01);
            var stream = new CDROMExtensions.UserDataStream(new MemoryStream(data));

            byte[] actual = new byte[3 * 2048];
            int read = stream.Read(actual, 0, actual.Length);

            Assert.Equal(actual.Length, read);
            for (int i = 0; i < actual.Length; i++)
            {
                Assert.Equal((byte)(i / 2048), actual[i]);
            }
        }

        [Fact]
        public void UserDataStreamMode2ToMode1PositionTest()
        {
            byte[] data = CreateSectors(0x02, 0x01, 0x01);
            var stream = new CDROMExtensions.UserDataStream(new MemoryStream(data));

            byte[] actual = new byte[2048];
            _ = stream.Read(actual, 0, actual.Length);

            Assert.Equal(2048, stream.Position);
        }

        [Fact]
        public void HasScrambledSector_ScrambledSector_True()
        {
            var stream = new MemoryStream(CreateScrambledSector(0x00, 0x02, 0x00));
            Assert.True(stream.HasScrambledSector());
            Assert.Equal(0, stream.Position);
        }

        [Fact]
        public void HasScrambledSector_OtherData_False()
        {
            // A data sector that is not scrambled
            Assert.False(new MemoryStream(CreateSector(0x00, 0x59, 0x74)).HasScrambledSector());

            // Audio samples
            byte[] audio = CreateScrambledSector(0x00, 0x02, 0x00);
            audio[11] = 0x01;
            Assert.False(new MemoryStream(audio).HasScrambledSector());

            // A stream that ends in the sector header
            var stream = new MemoryStream(CreateScrambledSector(0x00, 0x02, 0x00)[..15]);
            Assert.False(stream.HasScrambledSector());
            Assert.Equal(0, stream.Position);
        }

        [Fact]
        public void HasScrambledSector_UnsupportedStream_False()
        {
            Assert.False(new LimitedStream(canRead: false, canSeek: true).HasScrambledSector());
            Assert.False(new LimitedStream(canRead: true, canSeek: false).HasScrambledSector());
        }

        [Fact]
        public void HasScrambledSector_ReadError_False()
        {
            Assert.False(new DamagedStream(readableBytes: 15).HasScrambledSector());
        }

        [Fact]
        public void DescrambledStreamUnsupportedStreamTest()
        {
            Assert.Throws<ArgumentException>(() => new DescrambledStream(new LimitedStream(canRead: false, canSeek: true)));
            Assert.Throws<ArgumentException>(() => new DescrambledStream(new LimitedStream(canRead: true, canSeek: false)));
        }

        [Fact]
        public void DescrambledStreamScrambledBytesTest()
        {
            // Start of an empty Mode 2 sector with the address 00:02:00, with the bytes of ECMA-130, annex B
            byte[] scrambled = Convert.FromHexString("00FFFFFFFFFFFFFFFFFFFF00018200620028001E80086006A802FE8180606028281E9E886866AEAAFC7F01E0");
            byte[] expected = CreateSector(0x00, 0x02, 0x00)[..scrambled.Length];
            Array.Clear(expected, 16, expected.Length - 16);

            var stream = new DescrambledStream(new MemoryStream(scrambled));

            Assert.Equal(expected, ReadAll(stream, scrambled.Length));
        }

        [Theory]
        [InlineData(1)]
        [InlineData(1000)]
        [InlineData(10000)]
        public void DescrambledStreamReadTest(int readSize)
        {
            // A scrambled sector, audio samples, a sector that is not scrambled and a scrambled sector that is cut off
            byte[] audio = [.. CreateScrambledSector(0x00, 0x02, 0x01)[1..], 0x00];
            byte[] data = [.. CreateScrambledSector(0x00, 0x02, 0x00), .. audio, .. CreateSector(0x00, 0x02, 0x02), .. CreateScrambledSector(0x00, 0x02, 0x03)[..1000]];
            byte[] expected = [.. CreateSector(0x00, 0x02, 0x00), .. audio, .. CreateSector(0x00, 0x02, 0x02), .. CreateSector(0x00, 0x02, 0x03)[..1000]];

            var stream = new DescrambledStream(new MemoryStream(data));

            Assert.Equal(expected.Length, stream.Length);
            Assert.Equal(expected, ReadAll(stream, readSize));
            Assert.Equal(expected.Length, stream.Position);
            Assert.Equal(0, stream.Read(new byte[1], 0, 1));
        }

        [Theory]
        [InlineData(0x00, 0x01, 0x74, 1)]
        [InlineData(0x00, 0x01, 0x73, 2)]
        [InlineData(0x00, 0x00, 0x74, 76)]
        [InlineData(0x00, 0x00, 0x00, 150)]
        [InlineData(0x00, 0x02, 0x00, 0)]
        [InlineData(0x01, 0x00, 0x00, 0)]
        [InlineData(0x00, 0x10, 0x00, 0)]
        [InlineData(0x00, 0x01, 0xFF, 0)]
        public void DescrambledStreamStartTest(byte minutes, byte seconds, byte frames, int sectorsBeforeStart)
        {
            byte[] data = new byte[152 * Constants.CDROMSectorSize];
            CreateScrambledSector(minutes, seconds, frames).CopyTo(data, 0);
            byte[] marked = CreateScrambledSector(0x00, 0x02, 0x10);
            marked.CopyTo(data, (sectorsBeforeStart + 1) * marked.Length);

            var stream = new DescrambledStream(new MemoryStream(data));
            stream.Seek(Constants.CDROMSectorSize, SeekOrigin.Begin);
            byte[] actual = new byte[Constants.CDROMSectorSize];
            _ = stream.Read(actual, 0, actual.Length);

            Assert.Equal((152 - sectorsBeforeStart) * Constants.CDROMSectorSize, stream.Length);
            Assert.Equal(stream.Length - 1, stream.Seek(-1, SeekOrigin.End));
            Assert.Equal(CreateSector(0x00, 0x02, 0x10), actual);
        }

        [Fact]
        public void DescrambledStreamAudioStartTest()
        {
            byte[] data = new byte[2 * Constants.CDROMSectorSize];
            var stream = new DescrambledStream(new MemoryStream(data));
            Assert.Equal(data.Length, stream.Length);
        }

        [Fact]
        public void DescrambledStreamShorterThanStartTest()
        {
            var stream = new DescrambledStream(new MemoryStream(CreateScrambledSector(0x00, 0x00, 0x00)));
            Assert.Equal(0, stream.Length);
            Assert.Equal(0, stream.Read(new byte[1], 0, 1));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(12)]
        [InlineData(13)]
        public void DescrambledStreamWithoutHeaderTest(int length)
        {
            byte[] data = CreateScrambledSector(0x00, 0x02, 0x00)[..length];
            var stream = new DescrambledStream(new MemoryStream(data));
            Assert.Equal(data, ReadAll(stream, 100));
        }

        [Theory]
        [InlineData(2352)]
        [InlineData(10000)]
        [InlineData(3000000000)]
        [InlineData(long.MaxValue)]
        public void DescrambledStreamReadPastEndTest(long position)
        {
            byte[] data = new byte[151 * Constants.CDROMSectorSize];
            CreateScrambledSector(0x00, 0x00, 0x00).CopyTo(data, 0);
            var stream = new DescrambledStream(new MemoryStream(data));
            Assert.Equal(position, stream.Seek(position, SeekOrigin.Begin));
            Assert.Equal(0, stream.Read(new byte[1], 0, 1));
        }

        [Fact]
        public void DescrambledStreamReadErrorTest()
        {
            // Only the sector header is needed to create the stream
            var stream = new DescrambledStream(new DamagedStream(readableBytes: 16));
            Assert.Throws<IOException>(() => stream.Read(new byte[1], 0, 1));
        }

        [Fact]
        public void DescrambledStreamGrowingStreamTest()
        {
            byte[] sector = CreateScrambledSector(0x00, 0x02, 0x00);
            var baseStream = new MemoryStream();
            baseStream.Write(sector, 0, 1000);
            var stream = new DescrambledStream(baseStream);
            byte[] start = ReadAll(stream, 5000);

            baseStream.Seek(0, SeekOrigin.End);
            baseStream.Write(sector, 1000, sector.Length - 1000);

            byte[] actual = [.. start, .. ReadAll(stream, 5000)];
            Assert.Equal(CreateSector(0x00, 0x02, 0x00), actual);
        }

        [Fact]
        public void DescrambledStreamDisposeTest()
        {
            var baseStream = new MemoryStream(CreateScrambledSector(0x00, 0x02, 0x00));
            new DescrambledStream(baseStream).Dispose();
            Assert.False(baseStream.CanRead);
        }

        [Fact]
        public void DescrambledStreamSeekTest()
        {
            byte[] data = [.. CreateScrambledSector(0x00, 0x02, 0x00), .. CreateScrambledSector(0x00, 0x02, 0x01)];
            var stream = new DescrambledStream(new MemoryStream(data));

            Assert.Equal(2366, stream.Seek(2366, SeekOrigin.Begin));
            Assert.Equal(0x01, stream.ReadByte());
            Assert.Equal(14, stream.Seek(-2353, SeekOrigin.Current));
            Assert.Equal(0x00, stream.ReadByte());
            Assert.Equal(2367, stream.Seek(-2337, SeekOrigin.End));
            Assert.Equal(0x02, stream.ReadByte());

            stream.Position = 13;
            Assert.Equal(0x02, stream.ReadByte());
            Assert.Throws<ArgumentOutOfRangeException>(() => stream.Seek(-1, SeekOrigin.Begin));
            Assert.Equal(14, stream.Position);
        }

        /// <summary>
        /// Stream that does not support reading or seeking
        /// </summary>
        private sealed class LimitedStream(bool canRead, bool canSeek) : MemoryStream(CreateScrambledSector(0x00, 0x02, 0x00))
        {
            public override bool CanRead => canRead;

            public override bool CanSeek => canSeek;
        }

        /// <summary>
        /// Stream with a scrambled sector that gives a read error after a number of bytes
        /// </summary>
        private sealed class DamagedStream(int readableBytes) : MemoryStream(CreateScrambledSector(0x00, 0x02, 0x00))
        {
            public override int Read(byte[] buffer, int offset, int count)
                => Position + count > readableBytes ? throw new IOException("Read error") : base.Read(buffer, offset, count);
        }

        /// <summary>
        /// Read a stream to the end
        /// </summary>
        private static byte[] ReadAll(Stream stream, int readSize)
        {
            var output = new MemoryStream();
            byte[] buffer = new byte[readSize + 2];
            int read;
            while ((read = stream.Read(buffer, 1, readSize)) > 0)
            {
                output.Write(buffer, 1, read);
            }

            return output.ToArray();
        }

        /// <summary>
        /// Create a Mode 2 sector with a sync pattern and an address, and different bytes after the header
        /// </summary>
        private static byte[] CreateSector(byte minutes, byte seconds, byte frames)
        {
            byte[] sector = new byte[Constants.CDROMSectorSize];
            Constants.SyncPattern.CopyTo(sector, 0);
            sector[12] = minutes;
            sector[13] = seconds;
            sector[14] = frames;
            sector[15] = 0x02;
            for (int i = 16; i < sector.Length; i++)
            {
                sector[i] = (byte)(i * 7);
            }

            return sector;
        }

        /// <summary>
        /// Create the same sector as it is recorded on the disc
        /// </summary>
        private static byte[] CreateScrambledSector(byte minutes, byte seconds, byte frames)
        {
            byte[] sector = CreateSector(minutes, seconds, frames);

            // Every bit is the exclusive or of the bits 15 and 14 places before it, starting with a one and 14 zeroes
            byte[] bits = new byte[(sector.Length - 12) * 8];
            bits[0] = 1;
            for (int i = 15; i < bits.Length; i++)
            {
                bits[i] = (byte)(bits[i - 15] ^ bits[i - 14]);
            }

            for (int i = 0; i < bits.Length; i++)
            {
                sector[12 + (i / 8)] ^= (byte)(bits[i] << (i % 8));
            }

            return sector;
        }

        /// <summary>
        /// Create raw sectors with the given modes, filling each user data area with the sector index
        /// </summary>
        private static byte[] CreateSectors(params byte[] modes)
        {
            byte[] data = new byte[modes.Length * Constants.CDROMSectorSize];
            for (int i = 0; i < modes.Length; i++)
            {
                long sectorStart = i * Constants.CDROMSectorSize;
                data[sectorStart + 15] = modes[i];

                long userDataStart = sectorStart + (modes[i] == 0x02 ? Constants.Mode2Form1UserDataStart : Constants.Mode1UserDataStart);
                for (long j = 0; j < 2048; j++)
                {
                    data[userDataStart + j] = (byte)i;
                }
            }

            return data;
        }
    }
}
