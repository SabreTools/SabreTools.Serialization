using System.IO;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFSPlus;
using SabreTools.IO;

namespace SabreTools.Wrappers
{
    public partial class HFSPlus : WrapperBase<Volume>
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "HFS Plus (Mac OS Extended) Volume";

        #endregion

        #region Extension Properties

        /// <inheritdoc cref="Volume.VolumeHeader"/>
        public VolumeHeader VolumeHeader => Model.VolumeHeader;

        /// <summary>
        /// Leaf records of the extents overflow file, in key order
        /// </summary>
        public ExtentsRecord[] ExtentsRecords => Model.GetExtentsRecords();

        /// <summary>
        /// Leaf records of the catalog file, in key order
        /// </summary>
        public CatalogRecord[] CatalogRecords => Model.GetCatalogRecords();

        /// <summary>
        /// Name of the volume, the name in the thread record of the root folder
        /// </summary>
        public string VolumeName
        {
            get
            {
                foreach (var record in CatalogRecords)
                {
                    if (record is ThreadRecord thread && thread.Key.ParentID == Constants.RootFolderID)
                        return GetName(thread.Name);
                }

                return string.Empty;
            }
        }

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public HFSPlus(Volume model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public HFSPlus(Volume model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public HFSPlus(Volume model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public HFSPlus(Volume model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public HFSPlus(Volume model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public HFSPlus(Volume model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create an HFS Plus Volume from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the HFS Plus Volume</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>An HFS Plus Volume wrapper on success, null on failure</returns>
        public static HFSPlus? Create(byte[]? data, int offset)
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
        /// Create an HFS Plus Volume from a Stream
        /// </summary>
        /// <param name="data">Stream representing the HFS Plus Volume</param>
        /// <returns>An HFS Plus Volume wrapper on success, null on failure</returns>
        public static HFSPlus? Create(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            try
            {
                // Cache the current offset
                long currentOffset = data.Position;

                // The wrapper reads the volume from here, so the reader reads a view that starts here and the offsets in the model are relative to it
                var model = new Serialization.Readers.HFSPlus().Deserialize(new ReadOnlyViewStream(data, currentOffset));
                if (model is null)
                    return null;

                return new HFSPlus(model, data, currentOffset);
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region Helpers

        /// <summary>
        /// Get a name from its UTF-16 code units in big-endian byte order
        /// </summary>
        /// <param name="name">Characters of the name</param>
        internal static string GetName(byte[] name) => Encoding.BigEndianUnicode.GetString(name);

        #endregion
    }
}
