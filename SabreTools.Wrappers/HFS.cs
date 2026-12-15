using System.IO;
using System.Text;
using SabreTools.Data.Extensions;
using SabreTools.Data.Models.HFS;
using SabreTools.IO;

namespace SabreTools.Wrappers
{
    public partial class HFS : WrapperBase<Volume>
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "Hierarchical File System (HFS) Volume";

        #endregion

        #region Extension Properties

        /// <inheritdoc cref="Volume.MasterDirectoryBlock"/>
        public MasterDirectoryBlock MasterDirectoryBlock => Model.MasterDirectoryBlock;

        /// <summary>
        /// Leaf records of the extents overflow file, in key order
        /// </summary>
        public ExtentsRecord[] ExtentsRecords => Model.GetExtentsRecords();

        /// <summary>
        /// Leaf records of the catalog file, in key order
        /// </summary>
        public CatalogRecord[] CatalogRecords => Model.GetCatalogRecords();

        /// <summary>
        /// Encoding of the names of the volume, the directories and the files
        /// </summary>
        /// <remarks>
        /// HFS does not record the encoding of the names, the default is Mac OS Roman, the encoding of the Roman
        /// script. The names of a volume that was written in another script can be read with the encoding of that
        /// script, such as Mac OS Japanese (code page 10001).
        /// </remarks>
        public Encoding NameEncoding { get; set; } = GetDefaultEncoding();

        /// <summary>
        /// Name of the volume
        /// </summary>
        public string VolumeName => GetPascalString(MasterDirectoryBlock.VolumeName, NameEncoding);

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public HFS(Volume model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public HFS(Volume model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public HFS(Volume model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public HFS(Volume model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public HFS(Volume model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public HFS(Volume model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create an HFS Volume from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the HFS Volume</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>An HFS Volume wrapper on success, null on failure</returns>
        public static HFS? Create(byte[]? data, int offset)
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
        /// Create an HFS Volume from a Stream
        /// </summary>
        /// <param name="data">Stream representing the HFS Volume</param>
        /// <returns>An HFS Volume wrapper on success, null on failure</returns>
        public static HFS? Create(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            try
            {
                // Cache the current offset
                long currentOffset = data.Position;

                // The wrapper reads the volume from here, so the reader reads a view that starts here and the offsets in the model are relative to it
                var model = new Serialization.Readers.HFS().Deserialize(new ReadOnlyViewStream(data, currentOffset));
                if (model is null)
                    return null;

                return new HFS(model, data, currentOffset);
            }
            catch
            {
                return null;
            }
        }

        #endregion

        #region Embedded Volume

        /// <summary>
        /// Get the HFS Plus volume that is embedded in this volume
        /// </summary>
        /// <returns>Embedded HFS Plus volume on success, null if the volume holds none that can be read</returns>
        /// <remarks>
        /// An HFS Plus volume can be embedded in an HFS volume, the HFS wrapper, whose Master Directory Block holds the
        /// signature and the allocation blocks of the embedded volume
        /// </remarks>
        public HFSPlus? GetEmbeddedVolume()
        {
            var mdb = MasterDirectoryBlock;
            if (mdb.VolumeCacheSize != Constants.EmbeddedHFSPlusSignature)
                return null;

            // The embedded volume ends with the data if it is cut off
            long offset = ((long)mdb.AllocationBlockStart * Constants.LogicalBlockSize) + ((long)mdb.VolumeBitmapCacheSize * mdb.AllocationBlockSize);
            long length = (long)mdb.CommonVolumeCacheSize * mdb.AllocationBlockSize;
            if (offset >= _dataSource.Length)
                return null;
            if (length > _dataSource.Length - offset)
                length = _dataSource.Length - offset;

            return HFSPlus.Create(new ReadOnlyViewStream(_dataSource, offset, length));
        }

        #endregion
    }
}
