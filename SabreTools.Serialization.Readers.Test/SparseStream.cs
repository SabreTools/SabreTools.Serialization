using System;
using System.IO;

namespace SabreTools.Serialization.Readers.Test
{
    /// <summary>
    /// Read-only stream that holds data at an offset and zeroes everywhere else, without allocating its length
    /// </summary>
    internal sealed class SparseStream(long length, long dataOffset, byte[] data) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get; set; }

        public override int Read(byte[] buffer, int offset, int count)
        {
            int read = (int)Math.Min(count, length - Position);
            for (int i = 0; i < read; i++)
            {
                long index = Position + i - dataOffset;
                buffer[offset + i] = index >= 0 && index < data.Length ? data[index] : (byte)0;
            }

            Position += read;
            return read;
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                SeekOrigin.Begin => offset,
                SeekOrigin.Current => Position + offset,
                SeekOrigin.End => length + offset,
                _ => throw new ArgumentOutOfRangeException(nameof(origin)),
            };

            return Position;
        }

        public override void Flush() { }

        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
