using System.IO;
using SabreTools.Data.Models.HFS;
using SabreTools.IO;

namespace SabreTools.Wrappers
{
    public partial class HFSDiscImage : HFS
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "HFS Disc Image";

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public HFSDiscImage(Volume model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public HFSDiscImage(Volume model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public HFSDiscImage(Volume model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public HFSDiscImage(Volume model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public HFSDiscImage(Volume model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public HFSDiscImage(Volume model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create an HFS disc image from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the HFS disc image</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>An HFS disc image wrapper on success, null on failure</returns>
        public static new HFSDiscImage? Create(byte[]? data, int offset)
        {
            // If the data is invalid
            if (data is null || data.Length == 0)
                return null;

            // If the offset is out of bounds
            if (offset < 0 || offset >= data.Length)
                return null;

            // Create a memory stream and use that
            var dataStream = new MemoryStream(data, offset, data.Length - offset);
            return Create(dataStream);
        }

        /// <summary>
        /// Create an HFS disc image from a Stream
        /// </summary>
        /// <param name="data">Seekable Stream representing the HFS disc image</param>
        /// <returns>An HFS disc image wrapper on success, null on failure</returns>
        public static new HFSDiscImage? Create(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead || !data.CanSeek)
                return null;

            try
            {
                // Create user data sub-stream
                var userData = new Data.Extensions.CDROMExtensions.UserDataStream(data);

                // Cache the current offset
                long currentOffset = userData.Position;

                // The wrapper reads the volume from here, so the reader reads a view that starts here and the offsets in the model are relative to it
                var model = new Serialization.Readers.HFS().Deserialize(new ReadOnlyViewStream(userData, currentOffset));
                if (model is null)
                    return null;

                return new HFSDiscImage(model, userData, currentOffset);
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
