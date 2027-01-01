using System;
using System.IO;
using SabreTools.Data.Models.CDROM;
using SabreTools.IO.Extensions;
using SabreTools.Matching;
using SabreTools.Numerics.Extensions;

namespace SabreTools.Data.Extensions
{
    /// <summary>
    /// Creates a stream that provides the sectors of a CDROM stream with the scrambled ones descrambled
    /// </summary>
    /// <remarks>
    /// The data sectors on a disc are scrambled, and a drive descrambles them in a data track only. In a dump of
    /// an audio track they are still scrambled. Sectors before the address 00:02:00 are left out, so that the
    /// stream starts with the first block of the volume.
    /// </remarks>
    public class DescrambledStream : Stream
    {
        /// <summary>
        /// Base CDROM stream (2352-byte sector)
        /// </summary>
        private readonly Stream _baseStream;

        /// <summary>
        /// Location of the first provided sector in the base stream
        /// </summary>
        private readonly long _start = 0;

        /// <summary>
        /// Position in this stream
        /// </summary>
        private long _position = 0;

        /// <summary>
        /// Index of the sector in <see cref="_sectorData"/>, -1 if none was read
        /// </summary>
        private long _currentSector = -1;

        /// <summary>
        /// Descrambled data of the current sector
        /// </summary>
        private byte[] _sectorData = [];

        /// <summary>
        /// Bytes that the sectors are scrambled with
        /// </summary>
        private static readonly byte[] _scrambleTable = CreateScrambleTable();

        public DescrambledStream(Stream inputStream)
        {
            if (!inputStream.CanSeek || !inputStream.CanRead)
                throw new ArgumentException("Stream must be readable and seekable.", nameof(inputStream));

            _baseStream = inputStream;

            // Leave out the sectors before the address 00:02:00
            byte[] header = ReadSector(0, 16);
            if (header.Length == 16 && header.StartsWith(Constants.SyncPattern) && header[12] == 0x00)
            {
                int frames = ((header[14] >> 4) * 10) + (header[14] & 0x0F);
                _start = Math.Max(0, ((2 - header[13]) * 75) - frames) * Constants.CDROMSectorSize;
            }
        }

        /// <inheritdoc/>
        public override bool CanRead => _baseStream.CanRead;

        /// <inheritdoc/>
        public override bool CanSeek => _baseStream.CanSeek;

        /// <inheritdoc/>
        public override bool CanWrite => false;

        /// <inheritdoc/>
        public override void Flush() => _baseStream.Flush();

        /// <inheritdoc/>
        public override long Length => Math.Max(0, _baseStream.Length - _start);

        /// <inheritdoc/>
        public override void SetLength(long value)
            => throw new NotSupportedException("Setting the length of this stream is not supported.");

        /// <inheritdoc/>
        public override void Write(byte[] buffer, int offset, int count)
            => throw new NotSupportedException("Writing to this stream is not supported.");

        /// <inheritdoc/>
        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _baseStream.Dispose();

            base.Dispose(disposing);
        }

        /// <inheritdoc/>
        public override long Position
        {
            get => _position;
            set => Seek(value, SeekOrigin.Begin);
        }

        /// <inheritdoc/>
        public override int Read(byte[] buffer, int offset, int count)
        {
            int totalRead = 0;
            while (totalRead < count)
            {
                // Read the current sector, and a sector that was cut off again as the base stream can grow
                long sector = _position / Constants.CDROMSectorSize;
                if (sector != _currentSector || _sectorData.Length < Constants.CDROMSectorSize)
                {
                    // Finish reading if no more bytes to be read
                    if (_position >= Length)
                        break;

                    _sectorData = ReadSector(sector, Constants.CDROMSectorSize);
                    _currentSector = sector;
                }

                int sectorOffset = (int)(_position % Constants.CDROMSectorSize);
                int bytesToCopy = Math.Min(count - totalRead, _sectorData.Length - sectorOffset);
                Array.Copy(_sectorData, sectorOffset, buffer, offset + totalRead, bytesToCopy);
                _position += bytesToCopy;
                totalRead += bytesToCopy;
            }

            return totalRead;
        }

        /// <inheritdoc/>
        public override long Seek(long offset, SeekOrigin origin)
        {
            long targetPosition = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => _position + offset,
                SeekOrigin.End => Length + offset,
                _ => throw new ArgumentException("Invalid SeekOrigin.", nameof(origin)),
            };

            if (targetPosition < 0)
                throw new ArgumentOutOfRangeException(nameof(offset), "Attempted to seek outside the stream boundaries.");

            _position = targetPosition;
            return _position;
        }

        /// <summary>
        /// Read a sector from the base stream and descramble it if needed
        /// </summary>
        /// <param name="sector">Index of the sector in this stream</param>
        /// <param name="length">Number of bytes to read from the start of the sector</param>
        /// <returns>Data of the sector, less than requested if the base stream ends in it</returns>
        private byte[] ReadSector(long sector, long length)
        {
            long location = _start + (sector * Constants.CDROMSectorSize);
            _baseStream.SeekIfPossible(location, SeekOrigin.Begin);
            byte[] data = _baseStream.ReadBytes((int)Math.Min(length, _baseStream.Length - location));

            if (data.IsScrambledSector())
            {
                for (int i = 0; i < data.Length; i++)
                {
                    data[i] ^= _scrambleTable[i];
                }
            }

            return data;
        }

        /// <summary>
        /// Create the bytes that the sectors are scrambled with
        /// </summary>
        /// <returns>One byte for each byte of a sector, zero for the sync pattern</returns>
        /// <remarks>ECMA-130, annex B: output of a 15-bit shift register with the polynomial x^15 + x + 1</remarks>
        private static byte[] CreateScrambleTable()
        {
            var table = new byte[Constants.CDROMSectorSize];

            int register = 1;
            for (int i = Constants.SyncPattern.Length; i < table.Length; i++)
            {
                table[i] = (byte)register;
                for (int j = 0; j < 8; j++)
                {
                    int bit = (register ^ (register >> 1)) & 1;
                    register = (register >> 1) | (bit << 14);
                }
            }

            return table;
        }
    }
}
