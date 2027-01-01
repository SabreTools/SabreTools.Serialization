using System.Collections.Generic;
using System.IO;
using SabreTools.Data.Models.CDI;

namespace SabreTools.Wrappers
{
    public partial class CDI : WrapperBase<Volume>
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "CD-i Volume";

        #endregion

        #region Extension Properties

        /// <inheritdoc cref="Volume.DiscLabel"/>
        public Data.Models.ISO9660.VolumeDescriptor[] DiscLabel => Model.DiscLabel;

        /// <inheritdoc cref="Volume.PathTables"/>
        public Data.Models.ISO9660.PathTableRecord[][] PathTables => Model.PathTables;

        /// <inheritdoc cref="Volume.Directories"/>
        public Dictionary<uint, DirectoryBlock[]> Directories => Model.Directories;

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public CDI(Volume model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public CDI(Volume model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public CDI(Volume model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public CDI(Volume model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public CDI(Volume model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public CDI(Volume model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create a CD-i volume from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the CD-i volume</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>A CD-i volume wrapper on success, null on failure</returns>
        public static CDI? Create(byte[]? data, int offset)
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
        /// Create a CD-i volume from a Stream
        /// </summary>
        /// <param name="data">Stream representing the CD-i volume</param>
        /// <returns>A CD-i volume wrapper on success, null on failure</returns>
        public static CDI? Create(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            try
            {
                // Cache the current offset
                long currentOffset = data.Position;

                var model = new Serialization.Readers.CDI().Deserialize(data);
                if (model is null)
                    return null;

                return new CDI(model, data, currentOffset);
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
