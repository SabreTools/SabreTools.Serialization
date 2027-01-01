using System.IO;
using SabreTools.Data.Models.CDI;

namespace SabreTools.Wrappers
{
    public partial class CDIDiscImage : CDI
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "CD-i Disc Image";

        #endregion

        #region Extraction State

        /// <summary>
        /// Raw 2352-byte sectors the user data was read from, if created from them
        /// </summary>
        private Stream? _rawSectorSource;

        /// <inheritdoc/>
        protected override Stream? RawSectorSource => _rawSectorSource;

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public CDIDiscImage(Volume model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public CDIDiscImage(Volume model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public CDIDiscImage(Volume model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public CDIDiscImage(Volume model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public CDIDiscImage(Volume model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public CDIDiscImage(Volume model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create a CD-i disc image from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the CD-i disc image</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>A CD-i disc image wrapper on success, null on failure</returns>
        public static new CDIDiscImage? Create(byte[]? data, int offset)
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
        /// Create a CD-i disc image from a Stream
        /// </summary>
        /// <param name="data">Seekable Stream representing the CD-i disc image</param>
        /// <returns>A CD-i disc image wrapper on success, null on failure</returns>
        public static new CDIDiscImage? Create(Stream? data)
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

                // Deserialize just the sub-stream
                var model = new Serialization.Readers.CDI().Deserialize(userData);
                if (model is null)
                    return null;

                // Reset stream
                userData.Seek(currentOffset, SeekOrigin.Begin);

                return new CDIDiscImage(model, userData, userData.Position) { _rawSectorSource = data };
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
