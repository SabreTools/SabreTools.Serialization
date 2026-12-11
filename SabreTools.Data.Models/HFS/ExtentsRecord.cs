namespace SabreTools.Data.Models.HFS
{
    /// <summary>
    /// Extents overflow leaf record: key (XKrRec) and extent record (ExtDataRec)
    /// </summary>
    /// <see href="https://developer.apple.com/library/archive/documentation/mac/Files/Files-106.html"/>
    public sealed class ExtentsRecord
    {
        /// <summary>
        /// Length of the key after this byte (xkrKeyLen)
        /// </summary>
        public byte KeyLength { get; set; }

        /// <summary>
        /// Fork of the extents (xkrFkType)
        /// </summary>
        public ForkType ForkType { get; set; }

        /// <summary>
        /// File ID (xkrFNum)
        /// </summary>
        public uint FileID { get; set; }

        /// <summary>
        /// Index of the first allocation block of the extents in the fork (xkrFABN)
        /// </summary>
        public ushort StartBlock { get; set; }

        /// <summary>
        /// Extent record, 3 extent descriptors
        /// </summary>
        public ExtentDescriptor[] Extents { get; set; } = [];
    }
}
