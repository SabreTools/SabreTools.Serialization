namespace SabreTools.Data.Models.HFSPlus
{
    /// <summary>
    /// Extents overflow leaf record: key (HFSPlusExtentKey) and extent record (HFSPlusExtentRecord)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/technotes/tn/tn1150.html#ExtentsOverflowFile"/>
    public sealed class ExtentsRecord
    {
        /// <summary>
        /// Length of the key after this field (keyLength)
        /// </summary>
        public ushort KeyLength { get; set; }

        /// <summary>
        /// Fork of the extents (forkType)
        /// </summary>
        public HFS.ForkType ForkType { get; set; }

        /// <summary>
        /// Padding (pad)
        /// </summary>
        public byte Pad { get; set; }

        /// <summary>
        /// Catalog node ID of the file (fileID)
        /// </summary>
        public uint FileID { get; set; }

        /// <summary>
        /// Index of the first allocation block of the extents in the fork (startBlock)
        /// </summary>
        public uint StartBlock { get; set; }

        /// <summary>
        /// Extent record, 8 extent descriptors
        /// </summary>
        public ExtentDescriptor[] Extents { get; set; } = [];
    }
}
