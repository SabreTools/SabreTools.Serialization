using System.IO;
using SabreTools.Data.Models.XDVDFS;

namespace SabreTools.Wrappers
{
    public partial class XDVDFSDiscImage : XDVDFS
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "Xbox DVD Filesystem Disc Image";

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public XDVDFSDiscImage(Volume model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public XDVDFSDiscImage(Volume model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public XDVDFSDiscImage(Volume model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public XDVDFSDiscImage(Volume model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public XDVDFSDiscImage(Volume model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public XDVDFSDiscImage(Volume model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create an XDVDFS disc image from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the XDVDFS disc image</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>An XDVDFS disc image wrapper on success, null on failure</returns>
        public static new XDVDFSDiscImage? Create(byte[]? data, int offset)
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
        /// Create an XDVDFS disc image from a Stream
        /// </summary>
        /// <param name="data">Seekable Stream representing the XDVDFS disc image</param>
        /// <returns>An XDVDFS disc image wrapper on success, null on failure</returns>
        public static new XDVDFSDiscImage? Create(Stream? data)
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
                var model = new Serialization.Readers.XDVDFS().Deserialize(userData);
                if (model is null)
                    return null;

                return new XDVDFSDiscImage(model, userData, currentOffset);
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
