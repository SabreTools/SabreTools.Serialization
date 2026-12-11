using System.IO;
using System.Text;
using SabreTools.Data.Models.ApplePartitionMap;

namespace SabreTools.Wrappers
{
    public partial class ApplePartitionMap : WrapperBase<PartitionMap>
    {
        #region Descriptive Properties

        /// <inheritdoc/>
        public override string DescriptionString => "Apple Partition Map";

        #endregion

        #region Extension Properties

        /// <inheritdoc cref="PartitionMap.DriverDescriptorRecord"/>
        public DriverDescriptorRecord DriverDescriptorRecord => Model.DriverDescriptorRecord;

        /// <summary>
        /// Size of the blocks in which the entries and the partitions are located, in bytes
        /// </summary>
        /// <remarks>The rest of block 0 after the Driver Descriptor Record fills up the first block</remarks>
        public int BlockSize => Constants.BlockSize + Model.DriverDescriptorRecord.BlockPadding.Length;

        /// <inheritdoc cref="PartitionMap.Entries"/>
        public PartitionMapEntry[] Entries => Model.Entries;

        /// <summary>
        /// Encoding of the names in the HFS volumes of the partitions
        /// </summary>
        /// <remarks>Set as <see cref="HFS.NameEncoding"/> of every HFS volume that is read from a partition</remarks>
        public Encoding NameEncoding { get; set; } = HFS.GetDefaultEncoding();

        #endregion

        #region Constructors

        /// <inheritdoc/>
        public ApplePartitionMap(PartitionMap model, byte[] data) : base(model, data) { }

        /// <inheritdoc/>
        public ApplePartitionMap(PartitionMap model, byte[] data, int offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public ApplePartitionMap(PartitionMap model, byte[] data, int offset, int length) : base(model, data, offset, length) { }

        /// <inheritdoc/>
        public ApplePartitionMap(PartitionMap model, Stream data) : base(model, data) { }

        /// <inheritdoc/>
        public ApplePartitionMap(PartitionMap model, Stream data, long offset) : base(model, data, offset) { }

        /// <inheritdoc/>
        public ApplePartitionMap(PartitionMap model, Stream data, long offset, long length) : base(model, data, offset, length) { }

        #endregion

        #region Static Constructors

        /// <summary>
        /// Create an Apple Partition Map from a byte array and offset
        /// </summary>
        /// <param name="data">Byte array representing the Apple Partition Map</param>
        /// <param name="offset">Offset within the array to parse</param>
        /// <returns>An Apple Partition Map wrapper on success, null on failure</returns>
        public static ApplePartitionMap? Create(byte[]? data, int offset)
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
        /// Create an Apple Partition Map from a Stream
        /// </summary>
        /// <param name="data">Stream representing the Apple Partition Map</param>
        /// <returns>An Apple Partition Map wrapper on success, null on failure</returns>
        public static ApplePartitionMap? Create(Stream? data)
        {
            // If the data is invalid
            if (data is null || !data.CanRead)
                return null;

            try
            {
                // Cache the current offset
                long currentOffset = data.Position;

                var model = new Serialization.Readers.ApplePartitionMap().Deserialize(data);
                if (model is null)
                    return null;

                return new ApplePartitionMap(model, data, currentOffset);
            }
            catch
            {
                return null;
            }
        }

        #endregion
    }
}
